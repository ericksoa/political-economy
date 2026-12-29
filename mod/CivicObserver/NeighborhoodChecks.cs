using System;

namespace CivicObserver
{
    internal static class NeighborhoodChecks
    {
        private static Election Round(int relief, int jobs, params Platform[] votes)
        {
            var poll = new Election(votes.Length, relief, jobs);
            for (int i = 0; i < votes.Length; i++) poll.Cast(i, votes[i]);
            return poll;
        }

        private static bool NoMandate(Election poll)
        {
            return poll.Winner == Platform.Abstain && poll.Leader == -1 && poll.Grant == 0 && poll.Wage == 0;
        }

        internal static void Run(Action<bool, string> check)
        {
            var poll = new Election(4, 2, 0);
            check(poll.ReliefSeat == 2 && poll.JobsSeat == 0 && poll.Pending == 4 &&
                poll.Vote(3) == Platform.Pending, "start with the entire enrolled roster");
            check(!poll.Cast(-1, Platform.Jobs) && !poll.Cast(4, Platform.Relief) &&
                !poll.Cast(0, Platform.Pending) && !poll.Cast(0, (Platform)99) && poll.Pending == 4,
                "reject unknown seats and invalid votes without consuming a ballot");
            check(poll.Cast(1, Platform.Relief) && poll.Cast(0, Platform.Jobs) &&
                poll.Cast(2, Platform.Relief) && !poll.Cast(2, Platform.Jobs) &&
                poll.Vote(2) == Platform.Relief, "votes are final regardless of arrival order");
            var ties = new Relationships(4);
            ties.Record(poll);
            check(poll.Pending == 1 && poll.Winner == Platform.Pending && poll.Leader == -1 &&
                poll.Grant == 0 && poll.Wage == 0 && ties.Trust(1, 2) == 0 && ties.Trust(0, 1) == 0,
                "no early mandate, spending or social effects");
            check(poll.Cast(3, Platform.Abstain) && !poll.Cast(3, Platform.Jobs) &&
                poll.Pending == 0 && poll.Relief == 2 && poll.Jobs == 1 && poll.Abstain == 1 &&
                poll.Winner == Platform.Relief && poll.Leader == 2 && poll.Grant == 40 && poll.Wage == 20,
                "three valid votes out of four suffice and relief wins two to one");
            ties.Record(poll);
            check(ties.Trust(1, 2) == 1 && ties.Trust(2, 1) == 1 &&
                ties.Trust(0, 1) == -1 && ties.Trust(1, 0) == -1 && ties.Trust(1, 1) == 0 &&
                ties.Trust(3, 1) == 0 && ties.Trust(1, 3) == 0, "only distinct voting peers affect each other");

            var next = Round(2, 0, Platform.Jobs, Platform.Jobs, Platform.Relief, Platform.Abstain);
            check(next.Winner == Platform.Jobs && next.Leader == 0 && next.Grant == 20 && next.Wage == 40,
                "jobs shifts the budget to wages");
            ties.Record(next);
            ties.Record(poll);
            ties.Record(next);
            check(ties.Trust(0, 2) == -2 && ties.Trust(0, 1) == 0 && ties.Trust(1, 2) == 0,
                "changed preferences accumulate and old elections cannot be recorded twice");

            check(NoMandate(Round(0, 1, Platform.Relief, Platform.Jobs)) &&
                NoMandate(Round(0, 1, Platform.Jobs, Platform.Jobs, Platform.Abstain, Platform.Abstain)) &&
                NoMandate(Round(0, 1)), "a tie, exactly half turnout or no electorate cannot authorize spending");
            check(NoMandate(Round(0, 0, Platform.Relief, Platform.Relief)) &&
                NoMandate(Round(-1, 1, Platform.Jobs, Platform.Jobs)) &&
                NoMandate(Round(0, 2, Platform.Relief, Platform.Relief)),
                "both candidates must occupy distinct enrolled seats");

            ties.Paid(1, 3, 2);
            check(ties.Trust(3, 1) == 2 && ties.Trust(3, 2) == 1 &&
                ties.Trust(1, 3) == 0 && ties.Trust(2, 3) == 0, "only the beneficiary credits donor and leader");
            ties.Paid(0, 3, 0);
            ties.Paid(1, 3, 3);
            check(ties.Trust(3, 0) == 3 && ties.Trust(3, 1) == 4 && ties.Trust(3, 3) == 0,
                "paying representative earns both credits but a beneficiary cannot gain self-trust");
            ties.Paid(1, 3, -1);
            check(ties.Trust(3, 1) == 5, "a payment without a leader still credits the donor up to the cap");
            for (int i = 0; i < 7; i++)
                ties.Record(Round(0, 1, Platform.Relief, Platform.Relief, Platform.Jobs, Platform.Jobs));
            check(ties.Trust(0, 1) == 5 && ties.Trust(0, 2) == -5 && ties.Trust(3, 1) == -2,
                "ties still reveal preferences, trust is bounded and a capped score can fall");
        }
    }
}
