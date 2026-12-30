using System;
using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Simulation;
using Unity.Entities;
using Lease = Game.Buildings.PropertyRenter;

namespace CivicObserver
{
    // The game thread owns each session. No global resident cache and no state across loads.
    internal sealed class HouseholdSession
    {
        internal sealed class Adult
        {
            internal Entity Person;
            internal string Label, Last;
            internal HouseholdFacts Facts;
            internal bool Strain, Shortage;
            internal readonly AdvanceChoice Plan = new AdvanceChoice();
        }

        internal readonly string Model;
        internal readonly Adult[] Adults;
        internal int Opportunities { get; private set; }
        internal int Answered { get; private set; }
        internal Decision Latest { get; private set; }
        internal string Request { get; private set; }
        internal string AnsweredAt { get; private set; }
        internal string Action { get; private set; }
        internal string Reason { get; private set; }
        internal string FollowUp { get; private set; }
        internal string Status { get; private set; }
        internal bool Finished { get; private set; }
        internal bool Neighborhood { get; set; }
        internal int AdvisoryTrust { get; set; }
        internal bool InCheckout { get { return shopper != null; } }
        private int positiveUse;
        private uint positiveFrame;
        internal Ballot Advice = Ballot.Abstain;
        internal Ballot AppliedAdvice { get; private set; }
        internal int Advised { get; private set; }
        internal int Deferred { get; private set; }
        private readonly Rotation planner = new Rotation();
        private readonly Entity household;
        private readonly Entity[] roster;
        private Adult shopper;
        private Entity destination;
        private uint lastFrame;
        private bool cleared;

        private HouseholdSession(string model, Entity family, Entity[] members, Adult[] adults, uint index)
        {
            Model = model;
            household = family;
            roster = members;
            Adults = adults;
            lastFrame = index;
            Status = "Waiting for household needs";
        }

        internal static HouseholdSession Create(EntityManager manager, ResidentReader reader, Entity family,
            Entity[] members, string approvedModel, uint index)
        {
            if (string.IsNullOrEmpty(approvedModel) || members == null || members.Length == 0) return null;
            var adults = new System.Collections.Generic.List<Adult>();
            foreach (var e in members)
            {
                if (reader.Family(e) != family) return null;
                var citizen = ComponentReads.Read<Citizen>(manager, e);
                if (Grown(citizen)) adults.Add(new Adult { Person = e, Label = reader.Label(e) });
            }
            if (adults.Count == 0) return null;
            return new HouseholdSession(approvedModel, family, (Entity[])members.Clone(), adults.ToArray(), index);
        }

        private static bool Grown(Citizen c)
        {
            return c.GetAge() == CitizenAge.Adult || c.GetAge() == CitizenAge.Elderly;
        }

        internal void Stop(string why)
        {
            if (Finished) return;
            Finished = true;
            Status = why;
            foreach (var adult in Adults) adult.Plan.Invalidate();
        }

        private HouseholdFacts Facts(EntityManager em, ResidentReader reader, Adult adult, uint frame)
        {
            if (!reader.Valid(household) || !em.HasComponent<Household>(household) ||
                !em.HasBuffer<Resources>(household) || !em.HasComponent<Lease>(household)) return null;
            int young = 0;
            foreach (var member in roster)
            {
                if (reader.Family(member) != household) return null;
                if (!Grown(ComponentReads.Read<Citizen>(em, member))) young++;
            }
            var person = adult.Person;
            var citizen = ComponentReads.Read<Citizen>(em, person);
            if (!Grown(citizen) || young + Adults.Length != roster.Length) return null;
            bool worker = em.HasComponent<Worker>(person), student = em.HasComponent<Student>(person);
            var h = ComponentReads.Read<Household>(em, household);
            var lease = ComponentReads.Read<Lease>(em, household);
            if (!reader.Valid(lease.m_Property)) return null;
            if (Neighborhood && h.m_ConsumptionPerDay > 0)
            {
                positiveFrame = frame;
                positiveUse = h.m_ConsumptionPerDay;
            }
            return new HouseholdFacts {
                Neighborhood = Neighborhood, AdvisoryTrust = AdvisoryTrust,
                RecentUse = Neighborhood && h.m_ConsumptionPerDay <= 0 && frame >= positiveFrame &&
                    frame - positiveFrame <= 1820 ? positiveUse : 0,
                Neighbors = Advice, Live = true, People = roster.Length, Dependents = young, Health = citizen.m_Health,
                Role = worker ? (student ? "student and worker" : "worker") : student ? "student" : "unobserved",
                Cash = ComponentReads.Money(em, household), Income = h.m_Income, Rent = lease.m_Rent,
                Shopping = h.m_ShoppedValueLastDay, Goods = h.m_Resources, DailyUse = h.m_ConsumptionPerDay,
                Traits = Disposition.FromCitizen(citizen.m_PseudoRandom, citizen.m_BirthDay),
                Memory = adult.Last, RecentStrain = adult.Strain, RecentShortage = adult.Shortage
            };
        }

        internal void Refresh(EntityManager em, ResidentReader reader, uint frame, bool schedule = true)
        {
            if (Finished) return;
            if (!em.HasBuffer<HouseholdCitizen>(household) ||
                !Purchase.SameRoster(roster, ComponentReads.People(em, household)))
            {
                Stop("Roster changed");
                return;
            }
            foreach (var adult in Adults)
            {
                var facts = Facts(em, reader, adult, frame);
                if (facts == null) { Stop("Household facts unavailable"); return; }
                adult.Facts = facts;
                if (shopper == null) adult.Plan.Refresh(frame, facts, Model, false);
            }
            if (schedule) planner.Dispatch(Adults.Length, i => TryPlan(frame, Adults[i]));
        }

        internal bool TryPlan(uint frame, Adult adult)
        {
            if (Finished || shopper != null || adult.Facts == null) return false;
            int calls = adult.Plan.Attempts;
            adult.Plan.Refresh(frame, adult.Facts, Model);
            return adult.Plan.Attempts != calls;
        }

        internal bool Includes(Entity member)
        {
            foreach (var adult in Adults) if (adult.Person == member) return true;
            return false;
        }

        internal Choice Take(EntityManager em, ResidentReader reader, uint frame, Entity member, Entity seller, Purchase purchase, Decision decision)
        {
            if (Finished || shopper != null) return Choice.Unchanged;
            foreach (var adult in Adults) if (adult.Person == member) shopper = adult;
            if (shopper == null) return Choice.Unchanged;
            Latest = decision;
            Opportunities++;
            Request = purchase.Product + " x " + purchase.Quantity + "  /  " + reader.Counterparty(seller);
            cleared = false;
            destination = seller;
            FollowUp = null;
            var snapshot = Facts(em, reader, shopper, frame);
            var plan = shopper.Plan;
            Choice choice = Choice.Unchanged;
            AppliedAdvice = Ballot.Abstain;
            if (snapshot != null && plan.Ready(frame, snapshot))
            {
                choice = plan.Answer.Action;
                Answered++;
                AppliedAdvice = plan.Input.Neighbors;
                if (AppliedAdvice == Ballot.Reserve || AppliedAdvice == Ballot.Restock) Advised++;
                if (choice == Choice.Defer) Deferred++;
                Reason = plan.Answer.Evidence;
                Action = shopper.Label + "  " + choice + " / rule " + plan.Input.Rule;
                AnsweredAt = "F " + plan.AnswerFrame + "   " + plan.Answer.ElapsedMs + " ms";
                Status = "Decision received";
            }
            else
            {
                Action = shopper.Label + " / game decides";
                Reason = "No valid advance answer in time";
                AnsweredAt = null;
                Status = "No model action";
            }
            foreach (var adult in Adults) adult.Plan.Invalidate();
            return choice;
        }

        // Keep the existing request and retry as one opportunity. Track later net balances
        // separately from the credit around the buying update.
        internal bool Observe(EntityManager em, ResidentReader reader, uint frame, Decision trial)
        {
            if (Finished || shopper == null) return false;
            if (frame < lastFrame || trial.Stop != null) { Stop(trial.Stop ?? "Clock reset"); return false; }
            lastFrame = frame;
            if (!em.HasComponent<ResourceBuyer>(shopper.Person)) cleared = true;
            if (trial.Next == null || frame < trial.Frame + Decision.Interval + BuyingWindow.FollowUp) return false;
            if (FollowUp == null)
            {
                var h = Facts(em, reader, shopper, frame);
                if (h == null) { Stop("Missing follow-up"); return false; }
                int? companyCash = reader.Valid(destination) && em.HasBuffer<Resources>(destination)
                    ? (int?)ComponentReads.Money(em, destination) : null;
                long? net = trial.SharedTarget ? (long?)null : Purchase.Change(trial.First.Before.Seller, companyCash);
                FollowUp = "F " + frame + "  cash " + h.Cash + "  resources " + h.Goods + "  target net " + Purchase.Signed(net);
                string outcome = trial.Mode == Choice.Defer && !trial.DebitOnRetry ?
                    "requested delay, result unresolved" : trial.Mode == Choice.Unchanged ? "game decided" : trial.Mode.ToString();
                shopper.Last = outcome + ", cash " + h.Cash + ", resources " + h.Goods + " ten game minutes later";
                shopper.Strain = h.Cash < h.Rent;
                shopper.Shortage = h.Goods <= 0;
            }
            if (!BuyingWindow.ReadyForNext(frame, trial.Frame, cleared, Opportunities)) return false;
            shopper = null;
            Status = "Watching for the next purchase";
            return true;
        }
    }
}
