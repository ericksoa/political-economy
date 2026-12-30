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
        internal Purchase Pending { get { return pending; } }
        internal Entity Source { get { return holder; } }
        internal Entity Destination { get { return seller; } }
        internal Resource Item { get { return resource; } }
        internal bool RetainedRecord { get; private set; }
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
            RetainedRecord = false;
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

        private void NoteTarget(ResidentReader reader, Entity target)
        {
            if (target != family && reader.Valid(target)) pending.NoteCompetingTarget(ResidentReader.Id(target));
        }

        private void Record(EntityManager manager, ResidentReader reader, Entity subject, bool bought,
            Entity payer, Resource item, int amount, Entity target)
        {
            if (holder != Entity.Null)
            {
                if (!pending.Competing) NoteTarget(reader, seller);
                pending.Competing = true;
                NoteTarget(reader, target);
                if (pending.Bought || !bought) return;
            }
            holder = subject;
            pending.Bought = bought;
            pending.Holder = subject == family ? "Household " + pending.Payer : reader.Label(subject);
            pending.Online = manager.HasComponent<OnlineShopping>(subject);
            pending.Quantity = amount;
            resource = item;
            seller = target;
            if (payer != family || resource == Resource.NoResource || resource == Resource.Money)
            {
                pending.Incomplete = true;
                NoteTarget(reader, seller);
                seller = Entity.Null;
            }
            pending.Product = resource.ToString();
        }

        private void FindRecord(EntityManager manager, ResidentReader reader, Entity subject)
        {
            if (manager.HasComponent<ResourceBought>(subject))
            {
                var record = ComponentReads.Read<ResourceBought>(manager, subject);
                Record(manager, reader, subject, true, record.m_Payer, record.m_Resource, record.m_Amount, record.m_Seller);
            }
            if (manager.HasComponent<ResourceBuyer>(subject))
            {
                var wanted = ComponentReads.Read<ResourceBuyer>(manager, subject);
                Entity target = Entity.Null;
                // Even a successful route only supplies a possible counterparty.
                if (manager.HasComponent<PathInformation>(subject))
                {
                    var path = ComponentReads.Read<PathInformation>(manager, subject);
                    if ((path.m_State & (PathFlags.Pending | PathFlags.Failed | PathFlags.Obsolete)) == 0 &&
                        reader.Valid(path.m_Destination) && manager.HasComponent<ResourceSeller>(path.m_Destination))
                        target = path.m_Destination;
                }
                Record(manager, reader, subject, false, wanted.m_Payer, wanted.m_ResourceNeeded, wanted.m_AmountNeeded, target);
            }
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
            RetainedRecord = continuing;
            retainedHolder = Entity.Null;
            if (!SameEvidence(manager, family, result)) result.Competing = true;
            foreach (var member in current)
            {
                if (reader.Family(member) != family) result.Incomplete = true;
                else if (!SameEvidence(manager, member, result)) result.Competing = true;
            }
            result.After = ReadAccounts(manager, reader);
            if (result.Competing || result.SharedTarget)
                result.Before.Stock = result.Before.Seller = result.After.Stock = result.After.Seller = null;
            Lab.After(manager, index, result);
            samples++;
            Status = "Paired checks " + samples;
            if (holder != Entity.Null)
                Status += result.Bought ? "  /  purchase record" : "  /  request";
            if (!result.Show(continuing)) return;
            if (result.Competing)
            {
                sellerLabel = null;
                result.Online = false;
            }
            result.Clock = time == null ? "Frame " + index :
                Observation.Stamp(time.year, time.normalizedTime, index);
            SellerLabel = sellerLabel;
            Latest = result;
        }
    }
}
