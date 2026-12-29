using System;
using Game;
using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Game.Simulation;
using Unity.Entities;

namespace CivicObserver
{
    // In 1.7.0f1 ResourceBuyerSystem runs every 16 simulation frames.
    public partial class BeforeBuying : GameSystemBase
    {
        public override int GetUpdateInterval(SystemUpdatePhase phase) { return 16; }
        protected override void OnUpdate() { ResidentSystem.BuyingStep(World, true); }
    }

    public partial class AfterBuying : GameSystemBase
    {
        public override int GetUpdateInterval(SystemUpdatePhase phase) { return 16; }
        protected override void OnUpdate() { ResidentSystem.BuyingStep(World, false); }
    }

    // Bounded to the selected family. Never enumerate the city or consume a game event.
    internal sealed class PurchaseProbe
    {
        internal readonly LabChoice Lab = new LabChoice();
        private Entity family, holder, seller;
        private Entity retainedHolder;
        private Entity[] members;
        private Resource resource;
        private uint frame;
        private Purchase pending;
        private string sellerLabel;
        private int samples;
        internal Purchase Latest { get; private set; }
        internal string SellerLabel { get; private set; }
        internal string Status { get; private set; }

        internal void Clear(string status)
        {
            // A paused reload can be armed before the first buying update of the new city.
            // Never compare that update with the previous city's frame.
            frame = 0;
            pending = null;
            Latest = null;
            family = holder = seller = Entity.Null;
            retainedHolder = Entity.Null;
            SellerLabel = sellerLabel = null;
            members = null;
            samples = 0;
            Status = status;
        }

        private Accounts ReadAccounts(EntityManager manager, ResidentReader reader)
        {
            var state = ComponentReads.Read<Household>(manager, family);
            var data = new Accounts {
                Resources = state.m_Resources, Day = state.m_LastDayFrameIndex,
                Shopping = state.m_ShoppedValuePerDay
            };
            if (manager.HasBuffer<Resources>(family)) data.Payer = ComponentReads.Money(manager, family);
            if (seller != family && reader.Valid(seller) && manager.HasBuffer<Resources>(seller))
            {
                data.Seller = ComponentReads.Money(manager, seller);
                if (resource != Resource.NoResource && resource != Resource.Money)
                    data.Stock = ComponentReads.Amount(manager, seller, resource);
            }
            return data;
        }

        private void FindRecord(EntityManager manager, ResidentReader reader, Entity subject)
        {
            bool bought = manager.HasComponent<ResourceBought>(subject);
            bool request = manager.HasComponent<ResourceBuyer>(subject);
            if (!bought && !request) return;
            if (holder != Entity.Null || (bought && request)) pending.Competing = true;
            if (holder != Entity.Null && (pending.Bought || !bought)) return;

            holder = subject;
            pending.Bought = bought;
            pending.Holder = subject == family ? "Household " + pending.Payer : reader.Label(subject);
            pending.Online = manager.HasComponent<OnlineShopping>(subject);
            seller = Entity.Null;
            Entity payer;
            if (bought)
            {
                var record = ComponentReads.Read<ResourceBought>(manager, subject);
                payer = record.m_Payer;
                resource = record.m_Resource;
                pending.Quantity = record.m_Amount;
                seller = record.m_Seller;
            }
            else
            {
                var wanted = ComponentReads.Read<ResourceBuyer>(manager, subject);
                payer = wanted.m_Payer;
                resource = wanted.m_ResourceNeeded;
                pending.Quantity = wanted.m_AmountNeeded;
                // Even a successful route only supplies a possible counterparty.
                if (manager.HasComponent<PathInformation>(subject))
                {
                    var path = ComponentReads.Read<PathInformation>(manager, subject);
                    if ((path.m_State & (PathFlags.Pending | PathFlags.Failed | PathFlags.Obsolete)) == 0 &&
                        reader.Valid(path.m_Destination) && manager.HasComponent<ResourceSeller>(path.m_Destination))
                        seller = path.m_Destination;
                }
            }
            if (payer != family || resource == Resource.NoResource || resource == Resource.Money)
            {
                pending.Incomplete = true;
                seller = Entity.Null;
            }
            pending.Product = resource.ToString();
        }

        internal void Before(World world, EntityManager manager, ResidentReader reader, Entity person, uint index, bool pinned)
        {
            var household = reader.Family(person);
            if (household != family || index < frame)
            {
                if (family != Entity.Null || index < frame) Lab.Reset();
                Clear(null);
            }
            if (household == Entity.Null || !manager.HasComponent<Household>(household) ||
                !manager.HasBuffer<HouseholdCitizen>(household))
            {
                Lab.Reset();
                Clear("Household unavailable");
                return;
            }
            family = household;
            frame = index;
            seller = holder = Entity.Null;
            sellerLabel = null;
            pending = new Purchase { Payer = ResidentReader.Id(family) };
            members = ComponentReads.People(manager, family);
            bool found = false;
            FindRecord(manager, reader, family);
            foreach (var member in members)
            {
                if (reader.Family(member) != family) { pending.Incomplete = true; continue; }
                if (member == person) found = true;
                FindRecord(manager, reader, member);
            }
            if (!found) { Lab.Reset(); Clear("Resident missing from household"); return; }
            if (pending.Competing) seller = Entity.Null;
            if (reader.Valid(seller) && seller != family)
            {
                pending.Seller = ResidentReader.Id(seller);
                sellerLabel = reader.Counterparty(seller);
            }
            pending.Before = ReadAccounts(manager, reader);
            if (pinned) Lab.Before(world, reader, person, family, members, holder, seller, resource, frame, pending);
        }

        private bool SameEvidence(EntityManager manager, Entity subject, Purchase result)
        {
            if (manager.HasComponent<ResourceBought>(subject))
            {
                if (holder != subject || !result.Bought || manager.HasComponent<ResourceBuyer>(subject)) return false;
                var r = ComponentReads.Read<ResourceBought>(manager, subject);
                if (r.m_Payer != family || r.m_Seller != seller || r.m_Resource != resource ||
                    r.m_Amount != result.Quantity) return false;
                retainedHolder = subject;
            }
            else if (manager.HasComponent<ResourceBuyer>(subject))
            {
                if (holder != subject || result.Bought) return false;
                var r = ComponentReads.Read<ResourceBuyer>(manager, subject);
                if (r.m_Payer != family || r.m_ResourceNeeded != resource ||
                    r.m_AmountNeeded != result.Quantity) return false;
            }
            return true;
        }

        internal void After(EntityManager manager, ResidentReader reader, Entity person, uint index, TimeSystem time)
        {
            if (pending == null) return;
            var result = pending;
            pending = null;
            if (frame != index || family != reader.Family(person) || !manager.HasComponent<Household>(family) ||
                !manager.HasBuffer<HouseholdCitizen>(family))
            {
                Lab.Trial.Abort("Interrupted");
                Clear("Sample interrupted");
                return;
            }
            var current = ComponentReads.People(manager, family);
            if (!Purchase.SameRoster(members, current)) result.Incomplete = true;
            bool continuing = retainedHolder != Entity.Null && retainedHolder == holder &&
                Latest != null && Latest.Seller == result.Seller && Latest.Product == result.Product &&
                Latest.Quantity == result.Quantity && Latest.Bought && !Latest.Competing;
            retainedHolder = Entity.Null;
            if (!SameEvidence(manager, family, result)) result.Competing = true;
            foreach (var member in current)
            {
                if (reader.Family(member) != family) result.Incomplete = true;
                else if (!SameEvidence(manager, member, result)) result.Competing = true;
            }
            result.After = ReadAccounts(manager, reader);
            Lab.After(manager, index, result);
            samples++;
            Status = "Paired checks " + samples;
            if (holder != Entity.Null)
                Status += result.Bought ? "  /  purchase record" : "  /  request";
            if (!result.Show(continuing)) return;
            if (result.Competing)
            {
                sellerLabel = null;
                result.Before.Stock = result.Before.Seller = result.After.Stock = result.After.Seller = null;
                result.Online = false;
            }
            result.Clock = time == null ? "Frame " + index :
                Observation.Stamp(time.year, time.normalizedTime, index);
            SellerLabel = sellerLabel;
            Latest = result;
        }
    }
}
