using System;
using System.Collections.Generic;
using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Unity.Entities;
using Lease = Game.Buildings.PropertyRenter;
using Renter = Game.Buildings.Renter;
using Resident = Game.Creatures.Resident;

namespace CivicObserver
{
    // One first request per enrolled household. A gap, replacement, or another
    // shopper cannot silently splice a second purchase onto the first one.
    internal sealed class RefundAudit
    {
        private sealed class Seat
        {
            internal Entity Family;
            internal Entity[] People;
            internal RefundCase Case;
            internal bool Lost;
        }

        private readonly List<Seat> homes = new List<Seat>();
        internal readonly List<RefundCase> Cases = new List<RefundCase>();
        internal int Ticks, Gaps;
        private uint prior;

        internal int Full { get { return Count(c => c.Full); } }
        internal int Partial { get { return Count(c => c.Partial); } }
        internal int Visits { get { return Count(c => c.Visited ? 1 : 0); } }
        internal int Failures { get { return Count(c => c.Failed ? 1 : 0); } }
        internal int Switched { get { return Count(c => c.Changed ? 1 : 0); } }
        internal int Truncated { get { return Count(c => c.Truncated ? 1 : 0); } }
        internal int UnknownCash { get { return Count(c => c.Observable ? 0 : 1); } }

        private int Count(Func<RefundCase, int> read)
        {
            int n = 0;
            foreach (var c in Cases) n += read(c);
            return n;
        }

        internal void Enroll(Entity family, Entity[] members)
        {
            homes.Add(new Seat { Family = family, People = members });
        }

        internal void Retire(int index, uint frame)
        {
            var h = homes[index];
            h.Lost = true;
            if (h.Case != null) h.Case.Stop(frame, "Roster or lease lost");
        }

        internal void Sample(EntityManager em, ResidentReader reader, uint frame, string phase, bool enrolling)
        {
            if (phase == "Sim")
            {
                if (Ticks > 0 && frame != prior + 1) Gaps++;
                prior = frame;
                Ticks++;
            }
            for (int i = 0; i < homes.Count; ++i)
            {
                var h = homes[i];
                if (h.Lost || (h.Case != null && h.Case.Done) || (h.Case == null && !enrolling)) continue;
                Entity actor = Entity.Null;
                bool busy = false;
                foreach (var person in h.People)
                {
                    if (!reader.Valid(person) || !em.HasComponent<ResourceBuyer>(person)) continue;
                    var order = ComponentReads.Read<ResourceBuyer>(em, person);
                    if (order.m_Payer != h.Family || reader.Family(person) != h.Family) continue;
                    if (actor != Entity.Null) busy = true;
                    else actor = person;
                }
                if (h.Case == null)
                {
                    if (actor == Entity.Null) continue;
                    h.Case = new RefundCase(i + 1, em, reader, actor, h.Family, frame);
                    Cases.Add(h.Case);
                }
                if (!reader.Valid(h.Family) || !em.HasBuffer<HouseholdCitizen>(h.Family) ||
                    !Purchase.SameRoster(h.People, ComponentReads.People(em, h.Family)))
                {
                    Retire(i, frame);
                    continue;
                }
                h.Case.Observe(em, reader, actor, frame, phase, busy);
            }
        }

        internal void Pair(ReceiptAudit.Row row, ReceiptAudit.Snapshot after)
        {
            var trip = homes[row.Seat - 1].Case;
            if (trip == null || trip.Done) return;
            trip.Pair(row, after);
        }

        internal bool Finished { get { return !Cases.Exists(c => !c.Done); } }
    }

    internal sealed class RefundCase
    {
        internal const uint Window = 32768; // Three game hours.
        internal readonly int Seat;
        internal readonly string Product, Person;
        internal string Request, Route = "No ready target", Cash = "No paired debit", Stock = "Unknown";
        private uint? failedAt;
        private string failureKind;
        internal string Failure
        {
            get
            {
                if (!failedAt.HasValue) return "No failure signal";
                return failureKind + " at " + failedAt + (!paid.HasValue ? " / no debit" :
                    failedAt < paid ? " / before debit" : failedAt == paid ? " / debit frame" : " / after debit");
            }
        }
        internal string Visit = "No matching visit observed", End = "Following";
        internal bool Done, Truncated, Visited, Failed, Changed;
        internal long? Debit;
        private readonly Entity actor, family;
        private readonly Resource item;
        private readonly int amount;
        private readonly uint opened;
        private uint? paid, cleared, queued, shopping, ended, arrival, changed;
        private bool tripEnded, online, leftOrigin;
        private string exitPurpose;
        private bool eligible;
        private Entity target, site;
        private string channel, stopReason;
        private ReverseFlows flow;

        internal RefundCase(int seat, EntityManager em, ResidentReader reader, Entity resident, Entity home, uint frame)
        {
            Seat = seat;
            actor = resident;
            family = home;
            opened = frame;
            var order = ComponentReads.Read<ResourceBuyer>(em, actor);
            item = order.m_ResourceNeeded;
            amount = order.m_AmountNeeded;
            Product = item.ToString();
            Person = reader.Label(actor) + " / " + ResidentReader.Id(family);
            Request = Product + " x" + amount + " at " + frame;
            if (amount <= 0 || item == Resource.Money || item == Resource.NoResource) Stop(frame, "Invalid order");
        }

        private static string When(uint? frame) { return frame.HasValue ? frame.Value.ToString() : "-"; }
        internal bool Observable { get { return eligible && flow != null && flow.Samples > flow.Missing + flow.Gaps; } }
        internal int Full { get { return eligible ? flow.Full : 0; } }
        internal int Partial { get { return eligible ? flow.Partial : 0; } }
        internal string Result
        {
            get
            {
                if (Visited) return Failed ? "Visit + flag" : "Visited";
                if (Failed) return paid.HasValue ? "Path flag" : "No debit / flag";
                if (Changed) return "Route change";
                if (Truncated) return "Interrupted";
                if (!paid.HasValue) return Done ? "No debit seen" : "Waiting";
                if (tripEnded) return "Exit / no visit";
                if (channel == "Outside") return "Outside";
                return Done ? "No visit seen" : "Following";
            }
        }

        internal string Trip { get { return "Queue " + When(queued) + " / shopping " + When(shopping) +
            " / cleared request " + When(cleared); } }
        internal string Path { get { return "Arrival flag " + When(arrival) + " / purpose ended " +
            When(ended) + (exitPurpose == null ? "" : " to " + exitPurpose) + (online ? " / online" : "") + (Changed ? " / switch " + When(changed) : ""); } }
        internal string Evidence
        {
            get
            {
                if (flow == null) return stopReason ?? "No eligible paired debit";
                if (!eligible) return "Original credit missing or unequal / no pair test";
                if (flow.FullFrame.HasValue) return "Full reverse movement at " + flow.FullFrame.Value + " / unlinked";
                return flow.Partial > 0 ? "Partial movement only / unlinked" :
                    Observable ? "No reverse pair in readable samples" : "No comparable cash samples";
            }
        }
        internal string Coverage
        {
            get { return flow == null ? "No cash window" :
                "Steps " + flow.Samples + " / missing " + flow.Missing + " / gaps " + flow.Gaps; }
        }
        internal string Credits
        {
            get { return flow == null ? "Unknown" : "Home rises " + flow.HomeIn +
                " / equal to debit " + flow.HomeMatches + " times"; }
        }
        internal string Candidate
        {
            get { return !Observable ? "Unknown" : !flow.First.HasValue ? "None seen" :
                "First " + flow.FirstAmount + " at " + flow.First + " / stock " + Purchase.Signed(flow.StockChange); }
        }

        internal void Stop(uint frame, string why)
        {
            if (Done) return;
            stopReason = why;
            Truncated = Done = true;
            End = why + " at " + frame;
        }

        private void Flag(uint frame, string reason)
        {
            if (Failed) return;
            Failed = true;
            failureKind = reason;
            failedAt = frame;
        }

        private void Switch(uint frame)
        {
            if (Changed) return;
            Changed = true;
            changed = frame;
        }

        private void ReadRoute(EntityManager em, ResidentReader reader, uint frame)
        {
            if (!em.HasComponent<PathInformation>(actor)) return;
            var path = ComponentReads.Read<PathInformation>(em, actor);
            if ((path.m_State & PathFlags.Failed) != 0) Flag(frame, "Request path failed");
            if ((path.m_State & (PathFlags.Failed | PathFlags.Obsolete | PathFlags.Pending)) != 0) return;
            var dest = path.m_Destination;
            if (!reader.Valid(dest) || !em.HasComponent<ResourceSeller>(dest)) return;
            if (target != Entity.Null)
            {
                if (dest != target) Switch(frame);
                return;
            }
            target = dest;
            var s = ReceiptAudit.Read(em, reader, target, item);
            channel = s.Channel;
            site = s.Leased ? s.Site : Entity.Null;
            Route = reader.Counterparty(target) + " / " + channel;
        }

        internal void Pair(ReceiptAudit.Row r, ReceiptAudit.Snapshot after)
        {
            if (Done) return;
            if (r.Gap || r.Recorded || r.Source != actor || r.Item != item || r.Amount != amount ||
                r.Destination != target || target == Entity.Null || Changed || paid.HasValue)
            {
                Stop(r.Frame, "Mixed checkout evidence");
                return;
            }
            if (!(r.Debit > 0)) { Stop(r.Frame, "No measured positive debit"); return; }
            Debit = r.Debit;
            paid = r.Frame;
            Cash = "F " + r.Frame + " / debit " + r.Debit + " / credit " + Purchase.Signed(r.Credit);
            Stock = "Out " + Purchase.Signed(r.StockOut) + " / shopping " + Purchase.Signed(r.Shopping) +
                " / goods " + Purchase.Signed(r.Goods);
            eligible = r.Credit == Debit && r.AfterCash.HasValue && after.Money.Value.HasValue;
            flow = new ReverseFlows(r.Frame, Debit.Value, r.AfterCash, after.Money.Value, after.Stock.Value);
        }

        private void TrackTrip(EntityManager em, ResidentReader reader, uint frame)
        {
            if (tripEnded) return;
            if (em.HasComponent<OnlineShopping>(actor)) online = true;
            if (em.HasBuffer<TripNeeded>(actor))
                foreach (var t in ComponentReads.Elements<TripNeeded>(em, actor))
                {
                    if (t.m_Purpose != Purpose.Shopping || t.m_Resource != item || target == Entity.Null) continue;
                    if (t.m_TargetAgent == target || (site != Entity.Null && t.m_TargetAgent == site))
                    {
                        if (!queued.HasValue) queued = frame;
                    }
                    else if (t.m_TargetAgent != Entity.Null) Switch(frame);
                }
            var purpose = em.HasComponent<TravelPurpose>(actor)
                ? ComponentReads.Read<TravelPurpose>(em, actor) : new TravelPurpose();
            bool same = purpose.m_Purpose == Purpose.Shopping && purpose.m_Resource == item;
            if (same && !shopping.HasValue) shopping = frame;
            if (same && !Visited && em.HasComponent<CurrentTransport>(actor))
            {
                var avatar = ComponentReads.Read<CurrentTransport>(em, actor).m_CurrentTransport;
                if (reader.Valid(avatar) && em.HasComponent<Resident>(avatar) &&
                    ComponentReads.Read<Resident>(em, avatar).m_Citizen == actor && em.HasComponent<PathOwner>(avatar) &&
                    (ComponentReads.Read<PathOwner>(em, avatar).m_State & PathFlags.Failed) != 0)
                    Flag(frame, "Traveler path failed");
            }
            if (!Visited && shopping.HasValue && purpose.m_Purpose == Purpose.PathFailed) Flag(frame, "Trip path failed");
            // A later unrelated trip through this building is not a visit for the order.
            if (same && !em.HasComponent<CurrentBuilding>(actor)) leftOrigin = true;
            if (same && !Visited && !Changed && target != Entity.Null && em.HasComponent<CurrentBuilding>(actor))
            {
                var b = ComponentReads.Read<CurrentBuilding>(em, actor).m_CurrentBuilding;
                if (b != site && b != target) leftOrigin = true;
                if (reader.Valid(b) && (b == target || (site != Entity.Null && b == site)) &&
                    (leftOrigin || em.HasComponent<Arrived>(actor) && ComponentReads.Enabled<Arrived>(em, actor)))
                {
                    if (b == target || (reader.Valid(target) && em.HasComponent<Lease>(target) &&
                        ComponentReads.Read<Lease>(em, target).m_Property == b && em.HasBuffer<Renter>(b) &&
                        Array.IndexOf(ComponentReads.Renters(em, b), target) >= 0))
                    {
                        Visited = true;
                        Visit = "Target building at " + frame + (paid.HasValue ? " / +" + (frame - paid.Value) + " frames" : "");
                    }
                }
            }
            if (same && em.HasComponent<Arrived>(actor) && ComponentReads.Enabled<Arrived>(em, actor) && !arrival.HasValue)
                arrival = frame;
            if (shopping.HasValue && !same)
            {
                exitPurpose = purpose.m_Purpose.ToString();
                ended = frame;
                tripEnded = true;
            }
        }

        internal void Observe(EntityManager em, ResidentReader reader, Entity holder, uint frame, string phase, bool busy)
        {
            if (Done) return;
            if (!reader.Valid(family) || reader.Family(actor) != family)
            { Stop(frame, "Identity lost"); return; }
            if (busy || (holder != Entity.Null && (holder != actor || cleared.HasValue)))
            { Stop(frame, "New or competing order"); return; }
            if (holder == actor)
            {
                var order = ComponentReads.Read<ResourceBuyer>(em, actor);
                if (order.m_ResourceNeeded != item || order.m_AmountNeeded != amount)
                { Stop(frame, "Order replaced"); return; }
                ReadRoute(em, reader, frame);
            }
            else if (!cleared.HasValue) cleared = frame;
            if (target != Entity.Null && !reader.Valid(target)) { Stop(frame, "Target lost"); return; }
            TrackTrip(em, reader, frame);
            if (flow != null)
            {
                int? home = ComponentReads.ObservedAmount(em, family, Resource.Money);
                var cash = new Entry();
                var stock = new Entry();
                if (em.HasBuffer<Resources>(target))
                    foreach (var value in ComponentReads.Elements<Resources>(em, target))
                    {
                        if (value.m_Resource == Resource.Money) cash.Observe(value.m_Amount);
                        if (value.m_Resource == item) stock.Observe(value.m_Amount);
                    }
                flow.Sample(frame, home, cash.Value, stock.Value);
            }
            uint basis = paid ?? opened;
            if (phase == "Sim" && frame >= basis && frame - basis >= Window)
            {
                Done = true;
                End = "Window closed at " + frame;
            }
        }
    }
}
