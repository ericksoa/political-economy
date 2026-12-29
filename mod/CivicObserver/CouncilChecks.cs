using System;

namespace CivicObserver
{
    internal static class CouncilChecks
    {
        private static Council Round(params Ballot[] votes)
        {
            var poll = new Council(votes.Length);
            for (int i = 0; i < votes.Length; i++) poll.Cast(i, votes[i]);
            return poll;
        }

        internal static void Run(Action<bool, string> check)
        {
            var members = new Membership<int>();
            check(!members.Add(1, new int[0]) && !members.Add(1, null), "no household without residents");
            check(!members.Add(1, new[] { 10, 10 }), "duplicate within a household");
            check(members.Add(1, new[] { 10, 11 }), "rejected rosters leave all seats and residents free");
            check(!members.Add(1, new[] { 12 }), "one seat per household");
            check(!members.Add(2, new[] { 12, 11 }), "resident already in a different household");
            check(members.Add(2, new[] { 12 }), "a late conflict leaves the rest of the roster free");

            var poll = new Council(3);
            check(poll.Count == 3 && poll.Pending == 3 && poll.Vote(0) == Ballot.Pending,
                "each household starts with an open seat");
            check(!poll.Cast(-1, Ballot.Reserve) && !poll.Cast(3, Ballot.Restock) &&
                !poll.Cast(0, Ballot.Pending) && !poll.Cast(0, (Ballot)99) && poll.Pending == 3,
                "reject unknown seats and invalid ballots without closing a seat");
            check(poll.Cast(2, Ballot.Restock) && poll.Cast(0, Ballot.Restock) &&
                !poll.Cast(0, Ballot.Reserve) && poll.Vote(0) == Ballot.Restock, "immutable ballot");
            check(poll.Pending == 1 && poll.Outcome == Ballot.Pending && poll.Advice(1) == Ballot.Abstain,
                "no early result or advice even with a decisive lead");
            check(poll.Cast(1, Ballot.Abstain) && !poll.Cast(1, Ballot.Reserve) &&
                poll.Pending == 0 && poll.Abstain == 1 && poll.Reserve == 0 && poll.Restock == 2 &&
                poll.Outcome == Ballot.Restock, "a failed response closes once as an abstention");
            check(poll.Advice(1) == Ballot.Restock && poll.Advice(0) == Ballot.Abstain,
                "advice needs two valid peers, even for an abstainer");
            check(Round(Ballot.Reserve, Ballot.Reserve).Advice(0) == Ballot.Abstain,
                "one other household alone cannot advise");

            poll = Round(Ballot.Reserve, Ballot.Restock, Ballot.Reserve);
            check(poll.Outcome == Ballot.Reserve && poll.Advice(1) == Ballot.Reserve &&
                poll.Advice(0) == Ballot.Abstain, "exclude the recipient before checking for a tie");
            poll = Round(Ballot.Reserve, Ballot.Restock, Ballot.Reserve, Ballot.Restock);
            check(poll.Outcome == Ballot.Abstain && poll.Advice(0) == Ballot.Restock &&
                poll.Advice(1) == Ballot.Reserve, "a tied poll can have a clear peer preference");
            poll = Round(Ballot.Reserve, Ballot.Reserve, Ballot.Abstain, Ballot.Abstain);
            check(poll.Outcome == Ballot.Abstain && poll.Advice(2) == Ballot.Reserve,
                "half of all seats fails quorum but two of three peers suffice");
            poll = Round(Ballot.Reserve, Ballot.Reserve, Ballot.Restock, Ballot.Abstain, Ballot.Abstain);
            check(poll.Outcome == Ballot.Reserve && poll.Advice(2) == Ballot.Abstain &&
                poll.Advice(3) == Ballot.Reserve, "two of four peers fail quorum even when unanimous");
        }
    }
}
