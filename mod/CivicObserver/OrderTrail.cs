using System;
using System.Collections.Generic;
using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Unity.Entities;
using SiteLease = Game.Buildings.PropertyRenter;
using Target = Game.Common.Target;

namespace CivicObserver
{
    // One resident, one request. Never move to a better-looking example after
    // the request clears. Direct components and paired account readings stay separate.
    internal sealed class OrderTrail
    {
        internal struct Event
        {
            internal uint Frame;
            internal string Phase, Text;
        }

        internal const uint WaitFrames = 16384, FollowFrames = 21846;
        internal readonly List<Event> Events = new List<Event>();
        internal readonly string Person, Identity;
        internal int Dropped;
        internal string EndStatus { get { return closed ? "Stopped / check outcome" :
            "Two hours observed / review the timeline"; } }
        internal string Request = "Waiting for the first request";
        internal string Destination = "No ready route";
        internal string Account = "No paired debit";
        internal string TargetCash = "Unknown", Stock = "Unknown", Resources = "Unknown";
        internal string Receipt = "No purchase record observed";
        internal string Outcome = "Waiting for a request";
        internal string Coverage
        {
            get { return "Sim " + ticks + "   Post " + posts + "   Gaps " + gaps + "   Records " + records; }
        }

        private readonly Entity actor, family;
        private readonly Entity[] roster;
        private readonly string[] previous;
        private Entity destination, site, lastAvatar;
        private readonly uint start;
        private uint opening, priorTick, pairFrame;
        private int ticks, posts, gaps, records;
        private Resource product;
        private int quantity;
        private bool started, removed, conflict, paired, reached, shopping, arrival, closed;
        private bool atCheckout;
        private string trip, journey, location, route;
        private bool online, arrived;

        internal OrderTrail(ResidentReader reader, Entity pin, Entity payer, Entity[] members, uint frame)
        {
            actor = pin;
            family = payer;
            roster = members;
            previous = new string[members.Length + 2];
            Person = reader.Label(actor);
            Identity = "Payer " + ResidentReader.Id(family);
            start = frame;
        }

        private void Add(uint frame, string phase, string text)
        {
            if (Events.Count < 96) Events.Add(new Event { Frame = frame, Phase = phase, Text = text });
            else Dropped++;
        }

        private void Changed(ref string prior, string value, uint frame, string phase, string empty)
        {
            if (prior != value && (prior != null || value != empty)) Add(frame, phase, value);
            prior = value;
        }

        private void Resolve(EntityManager em, ResidentReader reader, uint frame, string phase)
        {
            if (!em.HasComponent<PathInformation>(actor)) return;
            var path = ComponentReads.Read<PathInformation>(em, actor);
            if ((path.m_State & (PathFlags.Failed | PathFlags.Obsolete | PathFlags.Pending)) != 0)
            {
                Changed(ref route, "Route " + path.m_State, frame, phase, "");
                return;
            }
            Entity target = path.m_Destination;
            if (!reader.Valid(target) || !em.HasComponent<ResourceSeller>(target)) return;
            if (destination != Entity.Null && destination != target)
            {
                if (!conflict) Add(frame, phase, "Route changed / evidence split");
                conflict = true;
                return;
            }
            if (destination == Entity.Null)
            {
                destination = target;
                var s = ReceiptAudit.Read(em, reader, target, product);
                site = s.Leased ? s.Site : Entity.Null;
                Destination = reader.Counterparty(target) + " / " + s.Channel;
                Add(frame, phase, "Route to " + ResidentReader.Id(target) + " / " + s.Channel);
                if (site != Entity.Null) Add(frame, phase, "Leased site " + ResidentReader.Id(site));
            }
            route = "ready";
        }

        private void CheckRecord(EntityManager em, Entity owner, int index, uint frame, string phase)
        {
            if (!em.HasComponent<ResourceBought>(owner))
            {
                previous[index] = null;
                return;
            }
            var r = ComponentReads.Read<ResourceBought>(em, owner);
            string key = ResidentReader.Id(r.m_Payer) + "/" + ResidentReader.Id(r.m_Seller) +
                "/" + r.m_Resource + "/" + r.m_Amount;
            if (previous[index] == key) return;
            previous[index] = key;
            records++;
            bool related = (owner == actor || owner == lastAvatar) && r.m_Payer == family && r.m_Resource == product &&
                destination != Entity.Null && r.m_Seller == destination;
            string who = related ? "Actor + site + item" : "Other fields";
            Add(frame, phase, "Record on " + ResidentReader.Id(owner) + " / payer " + ResidentReader.Id(r.m_Payer));
            Add(frame, phase, r.m_Resource + " record x" + r.m_Amount + " / " + ResidentReader.Id(r.m_Seller));
            if (records == 1) Receipt = who + " / " + r.m_Resource + " x" + r.m_Amount + " at " + frame;
            if (!related || records > 1) conflict = true;
        }

        private bool SamePlace(Entity e)
        {
            return e != Entity.Null && (e == destination || e == site);
        }

        // Snapshot levels only. This cannot establish another transfer.
        private void Levels(EntityManager em, ResidentReader reader, uint frame, string phase)
        {
            string payer = ReceiptAudit.Read(em, reader, family, product).Money.Label;
            string seller = reader.Valid(destination) ? ReceiptAudit.Read(em, reader, destination, product).Money.Label : "?";
            Add(frame, phase, "Cash levels " + payer + " / " + seller);
        }

        private void Travel(EntityManager em, ResidentReader reader, uint frame, string phase)
        {
            bool marked = em.HasComponent<OnlineShopping>(actor);
            if (marked != online)
            {
                online = marked;
                Add(frame, phase, online ? "Online marker present" : "Online marker cleared");
            }
            bool here = em.HasComponent<Arrived>(actor) && ComponentReads.Enabled<Arrived>(em, actor);
            if (here && !arrived)
            {
                arrival = true;
                Add(frame, phase, "Arrival marker enabled");
            }
            arrived = here;

            string queued = "Shopping queue cleared";
            if (em.HasBuffer<TripNeeded>(actor))
                foreach (var t in ComponentReads.Elements<TripNeeded>(em, actor))
                {
                    if (t.m_Purpose != Purpose.Shopping) continue;
                    queued = "Queued " + t.m_Resource + " / " + ResidentReader.Id(t.m_TargetAgent) +
                        (SamePlace(t.m_TargetAgent) ? " match" : "");
                    break;
                }
            Changed(ref trip, queued, frame, phase, "Shopping queue cleared");

            string purpose = "Trip purpose cleared";
            if (em.HasComponent<TravelPurpose>(actor))
            {
                var t = ComponentReads.Read<TravelPurpose>(em, actor);
                if (t.m_Purpose == Purpose.Shopping) shopping = true;
                purpose = "Trip " + t.m_Purpose;
                if (t.m_Purpose == Purpose.Shopping) purpose += " / " + t.m_Resource;
                if (em.HasComponent<Target>(actor))
                {
                    var target = ComponentReads.Read<Target>(em, actor).m_Target;
                    purpose += SamePlace(target) ? " / same target" :
                        target == Entity.Null ? "" : " / " + ResidentReader.Id(target);
                }
            }
            Changed(ref journey, purpose, frame, phase, "Trip purpose cleared");

            string place = "No building or linked traveler";
            if (em.HasComponent<CurrentBuilding>(actor))
            {
                var b = ComponentReads.Read<CurrentBuilding>(em, actor).m_CurrentBuilding;
                if (reader.Valid(b))
                {
                    bool matches = SamePlace(b) && reader.Valid(destination) &&
                        (b == destination || (em.HasComponent<SiteLease>(destination) &&
                        ComponentReads.Read<SiteLease>(em, destination).m_Property == b &&
                        em.HasBuffer<Game.Buildings.Renter>(b) && Array.IndexOf(ComponentReads.Renters(em, b), destination) >= 0));
                    if (matches && !reached)
                    {
                        Add(frame, phase, "Current building matches destination");
                        Levels(em, reader, frame, phase);
                        reached = true;
                    }
                    place = (matches ? "At target " : "Building ") + ResidentReader.Id(b);
                }
            }
            if (lastAvatar != Entity.Null && !em.HasComponent<Game.Objects.Unspawned>(lastAvatar))
                place = (em.HasComponent<Game.Creatures.CurrentVehicle>(lastAvatar) ? "In vehicle " : "On map ") +
                    ResidentReader.Id(lastAvatar);
            Changed(ref location, place, frame, phase, "");
        }

        internal void Sample(EntityManager em, ResidentReader reader, uint frame, string phase)
        {
            if (closed) return;
            if (frame < start) { Interrupt(frame, phase, "Clock reset"); return; }
            if (phase == "Sim")
            {
                if (ticks > 0 && frame != priorTick + 1) gaps++;
                priorTick = frame;
                ticks++;
            }
            if (phase == "Post") posts++;
            if (!reader.Valid(family) || !em.HasBuffer<HouseholdCitizen>(family) ||
                reader.Family(actor) != family || !Purchase.SameRoster(roster, ComponentReads.People(em, family)))
            {
                Interrupt(frame, phase, "Household changed");
                return;
            }
            bool present = em.HasComponent<ResourceBuyer>(actor);
            bool same = false;
            if (present)
            {
                var buyer = ComponentReads.Read<ResourceBuyer>(em, actor);
                if (!started && buyer.m_Payer == family)
                {
                    started = true;
                    product = buyer.m_ResourceNeeded;
                    quantity = buyer.m_AmountNeeded;
                    opening = frame;
                    Request = product + " x" + quantity + " at " + frame;
                    Add(frame, phase, "Request " + product + " x" + quantity);
                    if (quantity <= 0 || product == Resource.NoResource || product == Resource.Money) conflict = true;
                }
                same = started && buyer.m_Payer == family && buyer.m_ResourceNeeded == product &&
                    buyer.m_AmountNeeded == quantity;
            }
            if (!started) return;
            if (phase == "Pre")
            {
                atCheckout = same && !removed;
                pairFrame = frame;
            }
            if (removed && present)
            {
                Interrupt(frame, phase, "New request / earlier trace ended");
                return;
            }
            if (!removed && !same)
            {
                removed = true;
                Add(frame, phase, present ? "Request replaced" : "Request absent");
                if (present) { Interrupt(frame, phase, "Changed request"); return; }
            }
            if (same) Resolve(em, reader, frame, phase);
            int priorRecords = records;
            CheckRecord(em, family, roster.Length, frame, phase);
            for (int i = 0; i < roster.Length; ++i)
            {
                if (reader.Family(roster[i]) != family) { Interrupt(frame, phase, "Membership changed"); return; }
                CheckRecord(em, roster[i], i, frame, phase);
            }
            Entity avatar = em.HasComponent<CurrentTransport>(actor)
                ? ComponentReads.Read<CurrentTransport>(em, actor).m_CurrentTransport : Entity.Null;
            if (!reader.Valid(avatar) || !em.HasComponent<Game.Creatures.Resident>(avatar) ||
                ComponentReads.Read<Game.Creatures.Resident>(em, avatar).m_Citizen != actor) avatar = Entity.Null;
            if (avatar != lastAvatar) previous[roster.Length + 1] = null;
            lastAvatar = avatar;
            if (avatar != Entity.Null) CheckRecord(em, avatar, roster.Length + 1, frame, phase);
            if (priorRecords != records) Levels(em, reader, frame, phase);
            Travel(em, reader, frame, phase);
            Describe();
        }

        internal void Pair(ReceiptAudit.Row row)
        {
            if (closed || !started || row.Seat != 1 || row.Source != actor || row.Item != product) return;
            if (conflict || !atCheckout || pairFrame != row.Frame || row.Amount != quantity || row.Destination != destination ||
                row.Recorded || row.Gap || destination == Entity.Null || paired)
            {
                Add(row.Frame, "After", "Other or ambiguous account reading");
                conflict = true;
                Describe();
                return;
            }
            paired = true;
            Account = Purchase.Pair(row.BeforeCash, row.AfterCash);
            TargetCash = row.TargetCash + "  (" + Purchase.Signed(row.Credit) + ")";
            Stock = row.TargetStock + "  (out " + Purchase.Signed(row.StockOut) + ")";
            Resources = "Goods " + Purchase.Signed(row.Goods) + " / shopping " + Purchase.Signed(row.Shopping);
            Add(row.Frame, "After", "Debit " + Purchase.Signed(row.Debit) + " / credit " + Purchase.Signed(row.Credit));
            Describe();
        }

        private void Describe()
        {
            if (closed) return;
            Outcome = (removed ? "Cleared" : "Present") + (reached ? " / at target" : shopping ?
                " / shopping" : arrival ? " / arrival flag" : " / no shopping trip seen") +
                (conflict ? " / mixed evidence" : " / settlement unknown");
        }

        private void Interrupt(uint frame, string phase, string reason)
        {
            Add(frame, phase, reason);
            closed = true;
            Outcome = reason + " / settlement unknown";
        }

        internal bool Finished(uint frame)
        {
            if (closed) return true;
            if (started && frame >= opening && frame - opening >= FollowFrames) return true;
            if (!started && frame >= start && frame - start >= WaitFrames)
            {
                Interrupt(frame, "After", "No request in wait window");
                return true;
            }
            return false;
        }
    }
}
