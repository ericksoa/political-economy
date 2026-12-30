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
using Target = Game.Common.Target;

namespace CivicObserver
{
    // No ECS writes. The only intervention is the first verified trip query
    // passed to AccessRoute, in a disposable lab world with autosave disabled.
    internal sealed class AccessTrial
    {
        internal readonly List<OrderTrail.Event> Events = new List<OrderTrail.Event>();
        internal readonly string Mode;
        internal string Person = "Waiting for paid local shopping";
        internal string Request = "-", Destination = "-", Payment = "-", Inventory = "-";
        internal string Question = "Waiting for a matching traveler";
        internal string Applied = "No intervention", Readback = "No query selected";
        internal string Travel = "No shopping purpose yet", Failure = "No path failure observed";
        internal string Visit = "No matching visit observed", End = "Waiting for checkout";
        internal int AppliedCount, EligibleCount, Dropped;
        internal bool Done;
        private readonly bool deny, refresh;
        private bool refreshed;
        private readonly uint start;
        private Entity actor, family, target, site, avatar;
        private Entity[] members;
        private Resource item;
        private uint paid, previous;
        private int ticks, gaps, probes, skipped, watches;
        private bool seenTrip, gone, ended, arrived, failed, stopped, left, enabled, hadPath;
        private uint? queryFrame;
        private ReverseFlows flows;
        private string guard = "Pending";
        private PathFlags lastState;
        private bool stateKnown;

        internal AccessTrial(bool treatment, uint frame, bool allowRefresh = false)
        {
            start = frame;
            deny = treatment;
            refresh = allowRefresh;
            Mode = deny ? "Deny route ends" : refresh ? "Route control" : "Unchanged";
        }

        internal string Coverage
        {
            get { return "Sim " + ticks + " / gaps " + gaps + " / skipped checkouts " + skipped +
                (flows == null ? "" : " / missing " + flows.Missing + " / cash gaps " + flows.Gaps); }
        }
        internal string Checks { get { return "Main " + watches + " / probes " + probes + " / " + guard; } }
        internal string Reversal { get { return flows == null ? "No cash window" :
            "Full " + flows.Full + " / partial " + flows.Partial + " / refund unverified"; } }
        internal string Credits { get { return flows == null ? "-" : "Home gains " + flows.HomeIn +
            " / equal to debit " + flows.HomeMatches + " / steps " + flows.Samples; } }
        internal bool FollowedToEnd { get; private set; }
        internal bool DenialFailed { get { return failed && AppliedCount == 1; } }
        internal bool Reached { get { return arrived; } }
        internal bool HadFailure { get { return failed; } }
        internal bool Watching { get { return flows != null && !Done; } }
        internal bool Seeking { get { return Watching && !stopped && !failed && !ended && !arrived &&
            EligibleCount == 0 && gaps == 0; } }

        private void Add(uint frame, string phase, string text)
        {
            if (Events.Count < 96) Events.Add(new OrderTrail.Event { Frame = frame, Phase = phase, Text = text });
            else Dropped++;
        }

        private static bool Leased(EntityManager em, ResidentReader reader, Entity seller, Entity building)
        {
            return reader.Valid(seller) && reader.Valid(building) && em.HasComponent<ResourceSeller>(seller) &&
                em.HasComponent<Lease>(seller) && ComponentReads.Read<Lease>(em, seller).m_Property == building &&
                em.HasBuffer<Renter>(building) && Array.IndexOf(ComponentReads.Renters(em, building), seller) >= 0;
        }

        internal void Pair(EntityManager em, ResidentReader reader, ReceiptAudit.Row r,
            ReceiptAudit.Snapshot after, Entity payer, Entity[] roster)
        {
            if (Done || flows != null) return;
            skipped++;
            if (r.Gap || r.Recorded || r.Channel != "Local site" || !after.Leased || !after.Company ||
                r.Source == payer || !reader.Valid(r.Source) || reader.Family(r.Source) != payer ||
                Array.IndexOf(roster, r.Source) < 0 || !Leased(em, reader, r.Destination, after.Site) ||
                !(r.Debit > 0) || r.Debit != r.Credit || r.AfterCash == null || after.Money.Value == null ||
                r.Amount <= 0 || r.Item == Resource.Money || r.Item == Resource.NoResource ||
                !em.HasComponent<ResourceBuyer>(r.Source) || !em.HasComponent<PathInformation>(r.Source) ||
                em.HasComponent<OnlineShopping>(r.Source) || !em.HasBuffer<TripNeeded>(r.Source)) return;
            var path = ComponentReads.Read<PathInformation>(em, r.Source);
            var request = ComponentReads.Read<ResourceBuyer>(em, r.Source);
            if (request.m_Payer != payer || request.m_AmountNeeded != r.Amount || request.m_ResourceNeeded != r.Item ||
                path.m_Destination != r.Destination ||
                (path.m_State & (PathFlags.Failed | PathFlags.Obsolete | PathFlags.Pending)) != 0) return;
            int matches = 0;
            foreach (var t in ComponentReads.Elements<TripNeeded>(em, r.Source))
            {
                if (t.m_Purpose != Purpose.Shopping) continue;
                if (t.m_Resource != r.Item || t.m_TargetAgent != r.Destination) return;
                matches++;
            }
            if (matches != 1) return;
            skipped--;
            actor = r.Source;
            target = r.Destination;
            family = payer;
            site = after.Site;
            members = roster;
            paid = r.Frame;
            item = r.Item;
            Person = reader.Label(actor) + " / home " + r.Seat + " / " + ResidentReader.Id(family);
            Destination = reader.Counterparty(target) + " / lease " + ResidentReader.Id(site);
            Request = item + " x" + r.Amount + " / paid queue " + paid;
            Payment = "Debit " + r.Debit + " / credit " + r.Credit + " / shopping " + Purchase.Signed(r.Shopping);
            Inventory = "Stock out " + Purchase.Signed(r.StockOut) + " / resources " + Purchase.Signed(r.Goods);
            flows = new ReverseFlows(paid, r.Debit.Value, r.AfterCash, after.Money.Value, after.Stock.Value);
            End = "Following for three game hours";
            Add(paid, "After", "Cash match / shopping trip queued");
        }

        private bool Identity(EntityManager em, ResidentReader reader)
        {
            if (!reader.Valid(family) || !em.HasBuffer<HouseholdCitizen>(family) ||
                !Purchase.SameRoster(members, ComponentReads.People(em, family)) ||
                !Leased(em, reader, target, site)) return false;
            foreach (var person in members)
                if (reader.Family(person) != family) return false;
            return true;
        }

        private bool Shopping(EntityManager em)
        {
            if (!em.HasComponent<TravelPurpose>(actor)) return false;
            var trip = ComponentReads.Read<TravelPurpose>(em, actor);
            return trip.m_Purpose == Purpose.Shopping && trip.m_Resource == item;
        }

        private Entity Traveler(EntityManager em, ResidentReader reader)
        {
            if (!em.HasComponent<CurrentTransport>(actor)) return Entity.Null;
            Entity e = ComponentReads.Read<CurrentTransport>(em, actor).m_CurrentTransport;
            return reader.Valid(e) && em.HasComponent<Resident>(e) &&
                ComponentReads.Read<Resident>(em, e).m_Citizen == actor ? e : Entity.Null;
        }

        private void Flag(uint frame, string phase, string reason)
        {
            if (failed) return;
            failed = true;
            Failure = reason + " at " + frame + (queryFrame.HasValue ? " / after query" : " / no query");
            Add(frame, phase, reason);
        }

        private void Stop(uint frame, string reason)
        {
            Done = true;
            End = reason + " at " + frame;
            Add(frame, "Stop", reason);
        }

        private void CheckTrip(EntityManager em, ResidentReader reader, uint frame, string phase)
        {
            if (ended) return;
            bool shop = Shopping(em);
            if (shop && !seenTrip)
            {
                seenTrip = true;
                Travel = "Shopping at " + frame;
                Add(frame, phase, "Shopping purpose / " + item);
            }
            if (!seenTrip) return;
            if (!shop)
            {
                string why = "cleared";
                if (em.HasComponent<TravelPurpose>(actor))
                {
                    var purpose = ComponentReads.Read<TravelPurpose>(em, actor).m_Purpose;
                    why = purpose.ToString();
                    if (purpose == Purpose.PathFailed) Flag(frame, phase, "Failed travel purpose");
                }
                ended = true;
                End = "Purpose " + why + " at " + frame;
                Add(frame, phase, End);
                return;
            }

            Entity traveler = Traveler(em, reader);
            if (traveler != avatar)
            {
                avatar = traveler;
                stateKnown = false;
                Add(frame, phase, avatar == Entity.Null ? "Traveler absent" : "Traveler linked " + ResidentReader.Id(avatar));
            }
            if (avatar != Entity.Null && em.HasComponent<PathOwner>(avatar))
            {
                var state = ComponentReads.Read<PathOwner>(em, avatar).m_State;
                if (!stateKnown || state != lastState)
                {
                    if (hadPath && (state & PathFlags.Pending) != 0 && (lastState & PathFlags.Pending) == 0)
                        Add(frame, phase, "New pending path after first attempt");
                    stateKnown = hadPath = true;
                    lastState = state;
                    Add(frame, phase, "Traveler path " + state);
                }
                if ((state & PathFlags.Failed) != 0) Flag(frame, phase, "Traveler path failed");
            }
            bool marker = em.HasComponent<Arrived>(actor) && ComponentReads.Enabled<Arrived>(em, actor);
            if (marker && !enabled) Add(frame, phase, "Arrival marker enabled");
            enabled = marker;
            var building = em.HasComponent<CurrentBuilding>(actor) ?
                ComponentReads.Read<CurrentBuilding>(em, actor).m_CurrentBuilding : Entity.Null;
            if (building != site && building != target) left = true;
            else if (!arrived && (left || marker))
            {
                arrived = true;
                Visit = "Matched building at " + frame + " / +" + (frame - paid) + " frames";
                Add(frame, phase, Visit);
            }
        }

        internal void Sample(EntityManager em, ResidentReader reader, uint frame, string phase)
        {
            if (Done) return;
            if (frame < start || (flows != null && frame < paid)) { Stop(frame, "Clock reset"); return; }
            if (phase == "Sim")
            {
                if (ticks > 0 && frame != previous + 1) gaps++;
                previous = frame;
                ticks++;
            }
            if (flows == null)
            {
                if (frame - start >= 49152) Stop(frame, "No eligible checkout");
                return;
            }
            if (!Identity(em, reader)) { Stop(frame, "Lost roster or site"); return; }
            if (!em.HasComponent<ResourceBuyer>(actor))
            {
                if (!gone) Add(frame, phase, "Shopping request cleared");
                gone = true;
            }
            foreach (var person in members)
                if ((person != actor || gone) && em.HasComponent<ResourceBuyer>(person))
                { Stop(frame, "New household order"); return; }
            if (em.HasComponent<OnlineShopping>(actor)) stopped = true;

            CheckTrip(em, reader, frame, phase);
            var home = ComponentReads.ObservedAmount(em, family, Resource.Money);
            var dest = ReceiptAudit.Read(em, reader, target, item);
            int old = flows.Full + flows.Partial;
            flows.Sample(frame, home, dest.Money.Value, dest.Stock.Value);
            if (flows.Full + flows.Partial != old)
                Add(frame, phase, "Unlinked reverse " + flows.LastAmount + " / stock " +
                    Purchase.Signed(flows.LastStockChange));
            if (phase == "Sim" && frame - paid >= RefundCase.Window)
            {
                Done = true;
                FollowedToEnd = true;
                if (!ended) End = "Cutoff at " + frame;
                Add(frame, phase, "Cash window closed");
            }
        }

        internal void RefreshRoute(EntityManager em, ResidentReader reader, uint frame, bool lab)
        {
            if (!lab || !refresh || !Seeking || refreshed || frame < paid ||
                frame - paid < 2048 || frame - paid >= 18432 || !gone || !seenTrip ||
                !Identity(em, reader) || !Shopping(em) || em.HasComponent<OnlineShopping>(actor) ||
                (em.HasComponent<Arrived>(actor) && ComponentReads.Enabled<Arrived>(em, actor))) return;
            foreach (var member in members)
                if (em.HasComponent<ResourceBuyer>(member)) return;
            var e = Traveler(em, reader);
            if (e == Entity.Null || e != avatar || !em.HasComponent<PathOwner>(e) ||
                !em.HasComponent<Target>(e) || em.HasComponent<Game.Creatures.CurrentVehicle>(e)) return;
            var to = ComponentReads.Read<Target>(em, e).m_Target;
            if (to != target && to != site) return;
            if (em.HasComponent<CurrentBuilding>(actor))
            {
                Entity b = ComponentReads.Read<CurrentBuilding>(em, actor).m_CurrentBuilding;
                if (b == target || b == site) return;
            }
            var owner = ComponentReads.Read<PathOwner>(em, e);
            if (owner.m_State != 0) return;
            refreshed = true;
            ComponentReads.Recalculate(em, e, owner);
            var check = ComponentReads.Read<PathOwner>(em, e);
            if (check.m_State != PathFlags.Obsolete)
                throw new InvalidOperationException("Route refresh not confirmed");
            Add(frame, "Gate", "Refresh requested / obsolete read back");
            Readback = "Refreshed at " + frame + " / awaiting query";
        }

        internal bool NeedsSetup(EntityManager em, ResidentReader reader)
        {
            watches++;
            if (!Seeking || !gone || !seenTrip || !reader.Valid(actor) || !Shopping(em)) return false;
            var e = Traveler(em, reader);
            if (e == Entity.Null || !em.HasComponent<PathOwner>(e)) return false;
            var state = ComponentReads.Read<PathOwner>(em, e).m_State;
            if ((state & PathFlags.Pending) != 0) return true;
            if (probes == 0) guard = "No pending path / " + state;
            return false;
        }

        internal void Route(EntityManager em, ResidentReader reader, uint frame, PathfindQueueSystem queue, bool lab)
        {
            if (!Seeking || !lab || queue == null || frame <= paid || frame - paid >= RefundCase.Window ||
                !Identity(em, reader) || !gone || !seenTrip || !Shopping(em) ||
                em.HasComponent<OnlineShopping>(actor)) return;
            foreach (var person in members)
                if (em.HasComponent<ResourceBuyer>(person)) return;
            if (em.HasComponent<Arrived>(actor) && ComponentReads.Enabled<Arrived>(em, actor)) return;
            if (em.HasComponent<CurrentBuilding>(actor))
            {
                Entity b = ComponentReads.Read<CurrentBuilding>(em, actor).m_CurrentBuilding;
                if (b == target || b == site) return;
            }
            probes++;
            Entity traveler = Traveler(em, reader);
            if (traveler == Entity.Null) { guard = "No linked traveler"; return; }
            if (!em.HasComponent<PathOwner>(traveler)) { guard = "No path owner"; return; }
            var state = ComponentReads.Read<PathOwner>(em, traveler).m_State;
            if ((state & PathFlags.Pending) == 0 || (state & PathFlags.Failed) != 0)
            { guard = "No pending traveler path"; return; }

            if (!em.HasComponent<Target>(traveler)) { guard = "Traveler target absent"; return; }
            Entity to = ComponentReads.Read<Target>(em, traveler).m_Target;
            if (to != target && to != site) { guard = "Different traveler target"; return; }
            guard = "Checking owner " + ResidentReader.Id(traveler);
            string message, result;
            if (!AccessRoute.Probe(queue, traveler, target, site, deny, out message, out result))
            {
                if (message != "No new route for this traveler") Question = message;
                else if (Question == "Waiting for a matching traveler") Question = message;
                return;
            }
            queryFrame = frame;
            EligibleCount++;
            if (deny) AppliedCount++;
            Question = message;
            Applied = (deny ? "Restricted once" : "Control / no change") + " at " + frame;
            Readback = result;
            guard = "Matched one unscheduled route";
            Add(frame, "Gate", Applied);
            Add(frame, "Gate", result);
        }
    }
}
