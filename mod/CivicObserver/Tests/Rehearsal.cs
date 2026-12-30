using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Entities;
using Question = CivicObserver.LocalModel.Question;

// Standalone only. In this world each home has one adult, identified by the
// same integer as its account. The two buildings have three tenants apiece.
namespace Game.Citizens { }
namespace Game.Economy { }
namespace Game.Buildings
{
    internal struct PropertyRenter { internal int m_Property; }
    internal struct Renter { }
}
namespace Unity.Entities
{
    internal sealed class EntityManager
    {
        internal readonly int[][] Tenants = { new[] { 0, 1, 2 }, new[] { 3, 4, 5 } };
        internal readonly int[] Cash = { 126, 770, 440, 135, 150, 30 };
        internal int Writes;
        internal bool HasBuffer<T>(int building) { return true; }
        internal bool HasComponent<T>(int family) { return true; }
    }
}

namespace CivicObserver
{
    internal static class ComponentReads
    {
        internal static T Read<T>(EntityManager em, int family)
        {
            return (T)(object)new Game.Buildings.PropertyRenter { m_Property = family / 3 };
        }
        internal static int[] Renters(EntityManager em, int building) { return em.Tenants[building]; }
        internal static int Money(EntityManager em, int family) { return em.Cash[family]; }
        internal static void SetMoney(EntityManager em, int family, int cash)
        {
            em.Cash[family] = cash;
            em.Writes++;
        }
    }

    internal sealed class ResidentReader
    {
        internal bool Valid(int entity) { return entity >= 0; }
        internal int Family(int person) { return person; }
    }

    internal sealed class HouseholdSession
    {
        internal sealed class Adult { internal int Person; internal string Label; internal HouseholdFacts Facts; }
        internal Adult[] Adults;
        internal bool Finished { get; set; }
        internal bool InCheckout { get; set; }
        internal Ballot Advice = Ballot.Abstain;
        internal int AdvisoryTrust;
        internal void Refresh(EntityManager em, ResidentReader reader, uint frame, bool schedule)
        {
            Adults[0].Facts.Cash = em.Cash[Adults[0].Person];
        }
    }

    internal static class Society
    {
        internal sealed class Seat
        {
            internal int Family, Building;
            internal string Reason;
            internal HouseholdSession Session;
            internal HouseholdSession.Adult Delegate;
            internal HouseholdFacts Snapshot;
        }
    }

    internal static class LabChoice { internal const string HouseholdModel = "script"; }
    internal sealed class ModelAnswer
    {
        internal string Selection, Reason, Failure;
        internal string Evidence { get { return Reason; } }
        internal int CountedTokens { get { return Input + Output; } }
        internal int Input, Output, ElapsedMs;
    }
    internal static class LocalModel
    {
        internal enum Question { Elect, Allocate, Offer, Report }
        internal const int DeadlineMs = 20000;
        internal static Question Expected;
        internal static string Reply;
        internal static ModelAnswer Ask(string model, string prompt, Question q)
        {
            if (q != Expected || string.IsNullOrEmpty(prompt)) throw new Exception("Unexpected prompt: " + q);
            return new ModelAnswer { Selection = Reply, Reason = "A scripted choice for this rehearsal",
                Input = 2, Output = 1, ElapsedMs = 1, Failure = null };
        }
    }
    internal static class Inference
    {
        internal static Task<ModelAnswer> TryStart(Func<ModelAnswer> ask) { return Task.FromResult(ask()); }
    }

    internal sealed class Rehearsal
    {
        private const uint Start = 100;
        private readonly EntityManager em = new EntityManager();
        private readonly ResidentReader reader = new ResidentReader();
        private readonly List<Society.Seat> seats = new List<Society.Seat>();
        private readonly Neighborhood district;
        private readonly int[] opening;

        private static void Check(bool ok, string why)
        {
            if (!ok) throw new Exception(why);
        }

        private void Answer(Question question, string choice)
        {
            LocalModel.Expected = question;
            LocalModel.Reply = choice;
            Check(district.Dispatch() && !district.Dispatch(), "One outstanding " + question);
            district.Refresh(Start);
            Check(em.Writes == 0 && district.Paid == 0, "A decision alone cannot move money");
        }

        private Rehearsal(bool refuse = false, bool jobs = false)
        {
            if (jobs) em.Cash[4] = 170;
            opening = (int[])em.Cash.Clone();
            for (int i = 0; i < opening.Length; i++)
            {
                var facts = new HouseholdFacts {
                    People = 1, Dependents = 0, Cash = opening[i], Income = 50, Rent = 20, Shopping = 10,
                    Goods = i == 1 ? 0 : 10, DailyUse = 10, Health = 80, Role = "worker", Memory = null,
                    RecentStrain = false, RecentShortage = false, Neighborhood = true, Live = true,
                    Traits = new Disposition(50, 50, i % 3 == 0 ? 90 : 50, 50) };
                var adult = new HouseholdSession.Adult { Person = i, Label = "Adult " + i, Facts = facts };
                seats.Add(new Society.Seat { Family = i, Building = i / 3, Delegate = adult, Snapshot = facts,
                    Session = new HouseholdSession { Adults = new[] { adult } } });
            }
            district = new Neighborhood(seats, 3);
            district.Open(1, Start);
            for (int i = 0; i < seats.Count; i++) Answer(Question.Elect, (i < 4) == jobs ? "jobs" : "relief");
            Check(district.Poll.Relief == (jobs ? 2 : 4) && district.Poll.Jobs == (jobs ? 4 : 2) &&
                district.Poll.Leader == (jobs ? 3 : 0), "Four votes elect the chosen representative");
            Answer(Question.Allocate, "supplies");
            // The richest home has no supplies. Its neighbor pays the grant.
            // The second payer has exactly the proposed wage above the 130 reserve.
            Check(district.Aid == 1 && district.Payers[0] == 2 && district.Payers[1] == 4,
                "Exclude the beneficiary and fund each line from the largest remaining surplus");
            if (refuse)
            {
                Answer(Question.Offer, "decline");
                Answer(Question.Offer, "decline");
                Check(district.Declined == 2 && district.Surveyor == -1, "All eligible workers refused");
            }
            else
            {
                Answer(Question.Offer, "accept");
                Check(!district.Ready && district.Surveyor == -1, "An acceptance is not a report");
                Answer(Question.Report, "restock");
                Check(district.Surveyor == 5, "The least liquid eligible worker delivered the report");
            }
            Check(district.Ready && !district.Dispatch() && district.Calls == 9 && district.Tokens == 27 &&
                seats[0].Session.Advice == Ballot.Abstain, "Prepared once, with advice withheld until paid");
        }

        private void Settle(int grant, int wage, uint frame = Start + 1)
        {
            Check(district.Settle(em, reader, frame) && !district.Ready, "Settlement consumed the mandate");
            Check(district.Settle(em, reader, frame + 1), "Repeated settlement is harmless");
            int[] change = { 0, grant, -grant, 0, -wage, wage };
            for (int i = 0; i < change.Length; i++)
            {
                Check(em.Cash[i] == opening[i] + change[i] && district.BalanceChange[i] == change[i] &&
                    district.TermChange[i] == change[i], "Cash and both ledgers agree at seat " + i);
                Check(seats[i].Session.Advice == (wage > 0 && i != 5 ? Ballot.Restock : Ballot.Abstain),
                    "Only a paid report informs other homes");
            }
            Check(em.Writes == (grant > 0 ? 2 : 0) + (wage > 0 ? 2 : 0) &&
                district.Paid == grant + wage && district.TotalPaid == grant + wage,
                "Each funded line debits and credits exactly once");
        }

        private static void Main()
        {
            var paid = new Rehearsal();
            paid.Settle(40, 20);
            Check(paid.district.Links.Trust(1, 2) == 3, "A shared vote and one grant build trust");
            paid.district.Refresh(Start + 1 + Neighborhood.Term);
            Check(paid.seats[0].Session.Advice == Ballot.Abstain, "Paid advice expires");
            paid.district.Open(2, Start + 1 + Neighborhood.Term);
            Check(paid.district.Poll.ReliefSeat == 3 && paid.district.Poll.JobsSeat == 0 &&
                paid.district.Paid == 0 && paid.district.TotalPaid == 60 &&
                paid.district.TermChange[1] == 0 && paid.district.BalanceChange[1] == 40 &&
                paid.district.JobsTrust[1] == 2, "Trust and cash carry forward, votes and authority reset");
            new Rehearsal(false, true).Settle(20, 40);
            var departed = new Rehearsal();
            departed.seats[0].Session.Finished = true;
            departed.Settle(0, 0);
            var moved = new Rehearsal();
            moved.em.Tenants[1][2] = -1;
            moved.Settle(40, 0);
            new Rehearsal(true).Settle(40, 0);
            new Rehearsal().Settle(0, 0, Start + Neighborhood.Term);
            Console.WriteLine("Neighborhood rehearsal passed for both platforms, rotation, absent leader, move, refusal and expiry.");
        }
    }
}
