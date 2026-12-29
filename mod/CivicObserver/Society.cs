using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Game.Citizens;
using Game.Simulation;
using Unity.Entities;
using Lease = Game.Buildings.PropertyRenter;
using Renter = Game.Buildings.Renter;

namespace CivicObserver
{
    // A fixed cohort from one building. The game thread owns every seat and all
    // game data. A worker receives only one immutable personal snapshot.
    internal sealed class Society
    {
        internal sealed class Seat
        {
            internal Entity Family, Anchor;
            internal string Label, Reason;
            internal HouseholdSession Session;
            internal readonly PurchaseProbe Probe = new PurchaseProbe();
            internal HouseholdSession.Adult Delegate;
            internal HouseholdFacts Snapshot;
        }

        internal const int Limit = 24;
        private const uint Period = 65536; // Six game hours at 262144 frames per day.
        internal readonly List<Seat> Seats = new List<Seat>();
        private readonly List<Seat> homes = new List<Seat>();
        private readonly List<HouseholdSession.Adult> adults = new List<HouseholdSession.Adult>();
        private readonly Rotation plans = new Rotation();
        private readonly List<Purchase> batch = new List<Purchase>();
        private readonly Entity building;
        private uint opened, last;
        private Task<ModelAnswer> ballot;
        private Stopwatch timer;
        private int voting;
        private bool preferVote = true;
        internal int Round, Eligible, Calls, Tokens;
        internal Council Poll;
        internal string StopReason;
        internal bool Stopping;

        private Society(Entity property) { building = property; }

        private bool Resident(EntityManager em, ResidentReader reader, Entity family)
        {
            return reader.Valid(family) && em.HasComponent<Household>(family) &&
                em.HasBuffer<HouseholdCitizen>(family) && em.HasComponent<Lease>(family) &&
                ComponentReads.Read<Lease>(em, family).m_Property == building;
        }

        internal static Society Start(EntityManager em, ResidentReader reader, Entity pinned, uint frame,
            out string note)
        {
            note = "Pin a tenant in a shared building";
            Entity origin = reader.Family(pinned);
            if (origin == Entity.Null || !em.HasComponent<Lease>(origin)) return null;
            var property = ComponentReads.Read<Lease>(em, origin).m_Property;
            if (!reader.Valid(property) || !em.HasBuffer<Renter>(property)) return null;
            var society = new Society(property);
            var renters = ComponentReads.Renters(em, property);
            int index = Array.IndexOf(renters, origin);
            if (index < 0) return null;
            renters[index] = renters[0];
            renters[0] = origin;
            var members = new Membership<Entity>();
            foreach (var family in renters)
            {
                if (!society.Resident(em, reader, family)) continue;
                var people = ComponentReads.People(em, family);
                if (family == origin && Array.IndexOf(people, pinned) < 0) return null;
                var session = HouseholdSession.Create(em, reader, family, people, LabChoice.HouseholdModel, frame);
                if (session == null || !members.Add(family, people)) continue;
                session.Refresh(em, reader, frame, false);
                if (session.Finished) continue;
                society.Eligible++;
                if (society.Seats.Count >= Limit || society.adults.Count + session.Adults.Length > 64) continue;
                var seat = new Seat { Family = family, Anchor = family == origin ? pinned : session.Adults[0].Person,
                    Session = session, Label = reader.Label(family) };
                seat.Probe.Lab.Join(seat.Anchor, family, people, session, frame);
                society.Seats.Add(seat);
                foreach (var adult in session.Adults)
                {
                    society.homes.Add(seat);
                    society.adults.Add(adult);
                }
            }
            note = "Need a valid pin and at least three eligible households";
            if (society.Seats.Count < 3 || society.Seats[0].Family != origin) return null;
            society.last = frame;
            society.Open(frame);
            note = null;
            return society;
        }

        private void Open(uint frame)
        {
            opened = frame;
            Poll = new Council(Seats.Count);
            foreach (var seat in Seats)
            {
                seat.Delegate = seat.Session.Adults[Round % seat.Session.Adults.Length];
                seat.Snapshot = seat.Delegate.Facts;
                seat.Reason = null;
            }
            Round++;
        }

        private void CloseSeat(int i, ModelAnswer answer)
        {
            var seat = Seats[i];
            bool valid = !seat.Session.Finished && answer != null && answer.Failure == null &&
                answer.ElapsedMs < LocalModel.DeadlineMs && timer.ElapsedMilliseconds < LocalModel.DeadlineMs &&
                (answer.Vote == Ballot.Reserve || answer.Vote == Ballot.Restock);
            if (!Poll.Cast(i, valid ? answer.Vote : Ballot.Abstain)) return;
            seat.Reason = valid ? answer.Reason : seat.Session.Finished ? seat.Session.Status : "No valid ballot in time";
            if (valid) Tokens += answer.Input + answer.Output;
            if (Poll.Pending == 0)
                for (int j = 0; j < Seats.Count; ++j)
                    Seats[j].Session.Advice = Poll.Advice(j);
        }

        private void Collect(uint frame)
        {
            if (frame - opened >= Period) ballot = null;
            if (ballot != null && (ballot.IsCompleted || timer.ElapsedMilliseconds >= LocalModel.DeadlineMs))
            {
                CloseSeat(voting, ballot.Status == TaskStatus.RanToCompletion ? ballot.Result : null);
                ballot = null;
            }
            if (Poll.Pending == 0) return;
            bool expired = frame - opened >= Period;
            for (int i = 0; i < Seats.Count; ++i)
                if (Poll.Vote(i) == Ballot.Pending && (expired || Seats[i].Session.Finished))
                    CloseSeat(i, null);
        }

        private bool TryVote()
        {
            if (Poll.Pending == 0 || ballot != null) return false;
            for (int i = 0; i < Seats.Count; ++i)
            {
                if (Poll.Vote(i) != Ballot.Pending || Seats[i].Session.Finished) continue;
                HouseholdFacts facts = Seats[i].Snapshot;
                timer = Stopwatch.StartNew();
                ballot = Inference.TryStart(() => LocalModel.Ask(LabChoice.HouseholdModel, facts, true));
                if (ballot == null) return false;
                voting = i;
                Calls++;
                return true;
            }
            return false;
        }

        internal void Refresh(EntityManager em, ResidentReader reader, uint frame)
        {
            if (Stopping || StopReason != null) return;
            if (frame < last || !reader.Valid(building) || !em.HasBuffer<Renter>(building))
            {
                Stop("Building or clock changed");
                return;
            }
            last = frame;
            var residents = new HashSet<Entity>(ComponentReads.Renters(em, building));
            foreach (var seat in Seats)
            {
                if (seat.Session.Finished) continue;
                if (!residents.Contains(seat.Family) || !Resident(em, reader, seat.Family) ||
                    reader.Family(seat.Anchor) != seat.Family) seat.Session.Stop("Moved or left");
            }
            // Validate the roster and adult roles before accepting a ballot, even
            // while paused. Only a closed poll may change the current cue.
            foreach (var seat in Seats) seat.Session.Refresh(em, reader, frame, false);
            if (Seats[0].Session.Finished) { Stop("Pinned household changed"); return; }
            bool collecting = Poll.Pending > 0;
            Collect(frame);
            if (collecting && Poll.Pending == 0)
                foreach (var seat in Seats) seat.Session.Refresh(em, reader, frame, false);
            if (frame - opened >= Period)
            {
                Open(frame);
                Collect(frame);
            }
            // Alternate polls with shopping plans. Neither inspecting a household
            // nor changing the camera confers a place in the queue.
            if (preferVote && TryVote()) { preferVote = false; return; }
            if (plans.Dispatch(adults.Count, i => homes[i].Session.TryPlan(frame, adults[i])))
                preferVote = true;
            else if (!preferVote && TryVote()) preferVote = false;
        }

        internal bool Release(EntityManager em)
        {
            bool clear = true, verified = true;
            foreach (var seat in Seats)
            {
                if (!seat.Probe.Lab.Release(em)) verified = false;
                if (seat.Probe.Lab.Holding) clear = false;
            }
            if (!verified) Stop("Route release unverified");
            return clear;
        }

        internal void Stop(string why)
        {
            StopReason = why;
            ballot = null;
            foreach (var seat in Seats) seat.Session.Stop(why);
        }

        internal void Buying(World world, ResidentReader reader, uint frame, bool before)
        {
            if (Stopping || StopReason != null) return;
            var em = world.EntityManager;
            if (frame < last || !reader.Valid(building)) { Stop("Building or clock changed"); return; }
            last = frame;
            batch.Clear();
            var time = before ? null : world.GetExistingSystemManaged<TimeSystem>();
            foreach (var seat in Seats)
            {
                if (seat.Session.Finished) continue;
                var probe = seat.Probe;
                if (before)
                {
                    if (!Resident(em, reader, seat.Family) || reader.Family(seat.Anchor) != seat.Family)
                        seat.Session.Stop("Moved or left");
                    else
                    {
                        probe.Before(world, em, reader, seat.Anchor, frame, true);
                        batch.Add(probe.Pending);
                    }
                }
                else probe.After(em, reader, seat.Anchor, frame, time);
                if (probe.Lab.Session != seat.Session) seat.Session.Stop("Identity changed");
                if (probe.Lab.Trial.Stop != null) seat.Session.Stop(probe.Lab.Trial.Stop);
                if (seat == Seats[0] && seat.Session.Finished)
                {
                    Stop("Pinned household interrupted");
                    return;
                }
            }
            if (before) Purchase.MarkShared(batch);
        }
    }
}
