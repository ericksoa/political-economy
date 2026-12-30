using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Question = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // Only the game-facing firms and the inference dispatcher are stand-ins.
    internal static class FirmPool
    {
        internal sealed class Firm
        {
            internal int Cash, Payroll = 100, Profit = 80, MaxWorkers = 8, Workers = 5;
        }
    }

    internal static class LabChoice { internal const string HouseholdModel = "script"; }
    internal static class Inference
    {
        internal static Task<ModelAnswer> TryStart(Func<ModelAnswer> ask)
        {
            throw new InvalidOperationException("No live inference in this rehearsal");
        }
    }

    internal sealed class Labor
    {
        private readonly LaborMarket market;
        private readonly int[] cash = new int[26];
        private int writes;

        private static void Check(bool ok, string why)
        {
            if (!ok) throw new Exception(why);
        }

        private Labor(int a, int b, params int[] prior)
        {
            cash[24] = a;
            cash[25] = b;
            market = new LaborMarket(new List<FirmPool.Firm> {
                new FirmPool.Firm { Cash = a }, new FirmPool.Firm { Cash = b } }, prior.Length);
            market.Reset();
            for (int i = 0; i < prior.Length; ++i)
            {
                cash[i] = 100;
                var facts = new HouseholdFacts {
                    People = 1, Dependents = 0, Cash = cash[i], Income = 50, Rent = 20, Shopping = 10,
                    Goods = 1, DailyUse = 10, Health = 75, Role = "worker", Memory = null,
                    RecentStrain = false, RecentShortage = false, Traits = new Disposition(50, 50, 50, 50) };
                market.Observe(i % 2, facts);
                market.Bids.Add(new LaborMarket.Bid { Home = i, Facts = facts, Name = "Applicant " + i,
                    Role = facts.Role, History = null, Prior = prior[i], LastPay = prior[i] < 0 ? 0 : 40,
                    PreviouslyJoined = prior[i] >= 0 });
            }
            market.Start();
        }

        private void Answer(Question q, string selection, long elapsed = 1)
        {
            Check(market.Running && market.Stage == q && !string.IsNullOrEmpty(market.Prompt()),
                "Expected " + q + ", got " + market.Status);
            market.Complete(selection == null ? null : new ModelAnswer {
                Selection = selection, Reason = "A scripted answer for this rehearsal", ElapsedMs = elapsed });
        }

        private void Pay(Func<LaborMarket.Bid, bool> eligible)
        {
            for (uint frame = 1; frame <= 2; ++frame)
                Check(market.Settle(eligible, i => cash[i], (i, value) => { cash[i] = value; ++writes; },
                    frame) && !market.Ready, "Settlement consumes authorization");
        }

        private void Bargaining()
        {
            Answer(Question.Post, "regular");
            Answer(Question.Post, "regular");
            Check(market.Prompt().Contains("Last contract pay 40") && market.Prompt().Contains("joined before"),
                "Prior pay and membership reach the worker at opening");
            Answer(Question.Join, "join");
            Answer(Question.Join, "join");
            Answer(Question.Join, "solo");
            Answer(Question.Match, "match");
            Answer(Question.Match, "hold");
            var bids = market.Bids;
            Check(market.Organized && bids[0].A == 36 && bids[0].B == 0 && !market.Prompt().Contains("local ("),
                "Only the firm matching the group minimum is available to members");
            for (int i = 0; i < 2; ++i)
            {
                Answer(Question.LongOnly, "area");
                Answer(Question.Bargain, "request");
                // A stands first so it can still fund the second worker's raise.
                Answer(Question.Respond, i == 0 ? "stand" : "raise");
                Answer(Question.Final, "accept");
                Check(!market.Ready && market.Book.Hires(0) == i && bids[i].Wage == 0,
                    "Acceptance alone cannot reserve a wage");
                Answer(Question.Forecast, i == 0 ? "strong" : "weak");
            }
            Check(bids[2].B == 24, "The posted rate stays open to nonmembers");
            Answer(Question.ShortOnly, "leave");
            Check(bids[0].Choice == "Renew with A" && bids[1].Choice == "Switch to A" &&
                bids[2].Choice == "Left market" && market.Ready && !market.Running &&
                market.Book.Paid(0) == 0 && market.Book.Uncommitted(0) == 0, "Reports exhaust the opening budget");
            Pay(bid => true);
            Check(writes == 4 && cash[0] == 136 && cash[1] == 144 && cash[2] == 100 &&
                cash[24] == 2520 && cash[25] == 2000 && market.TotalPaid == 80 && market.Book.Paid(0) == 80,
                "The raise and the standing offer each transfer once");
            market.Reset();
            Check(market.History[0].Contains("paid 36") && market.History[1].Contains("paid 44") &&
                market.History[2].Contains("no wages"), "Only paid work becomes earnings history");
        }

        private void MissingReplies()
        {
            Answer(Question.Post, null);
            Answer(Question.Post, "regular");
            Answer(Question.Join, null);
            for (int i = 0; i < 3; ++i) Answer(Question.Join, "solo");
            Answer(Question.ShortOnly, "area");
            Answer(Question.ShortOnly, "local");
            Answer(Question.Bargain, "request");
            Answer(Question.Respond, "raise");
            Answer(Question.Final, "accept", LocalModel.DeadlineMs);
            Answer(Question.ShortOnly, "local");
            Answer(Question.Bargain, "settle");
            Answer(Question.Forecast, null);
            Pay(bid => true);
            Check(market.Failed == 5 && !market.Running && market.Posted[0] == 0 &&
                market.Bids[0].Membership == null && market.Bids[1].Firm == -1 &&
                market.Book.Hires(0) + market.Book.Hires(1) == 0 && writes == 0,
                "Silent, unavailable or late choices cannot create work");
        }

        private void Limits(bool available)
        {
            Answer(Question.Post, "regular");
            Answer(Question.Join, "solo");
            Answer(Question.Join, "solo");
            Answer(Question.LongOnly, "area");
            Answer(Question.Bargain, "request");
            Answer(Question.Final, "accept");
            Answer(Question.Forecast, "strong");
            var bid = market.Bids[0];
            Check(market.Ready && bid.Wage == 32 && market.Bids[1].Result == "No offer",
                "The opening budget excludes both a raise and a second hire");
            if (available) cash[24] = 1031;
            Pay(worker => available);
            Check(!bid.Paid && writes == 0 && market.TotalPaid == 0 &&
                bid.Result == (available ? "Account limit" : "Unavailable"),
                "A changed balance or ineligible participant prevents settlement");
        }

        private void Withdraw(bool joined)
        {
            Answer(Question.Post, "regular");
            Answer(Question.Post, "regular");
            Answer(Question.Join, "join");
            if (joined)
            {
                Answer(Question.Join, "join");
                Answer(Question.Match, "match");
                Answer(Question.Match, "match");
                Answer(Question.Compare, "area");
                Answer(Question.LongOnly, "area");
                Answer(Question.Bargain, "settle");
            }
            Check(!market.Validate(b => b.Home != 0), "Departed member voids an open round");
            market.Complete(new ModelAnswer { Selection = joined ? "strong" : "join" });
            Pay(b => true);
            Check(!market.Ready && !market.Running && writes == 0, "No late reply after withdrawal");
        }

        private void Compare()
        {
            Answer(Question.Post, "regular");
            Answer(Question.Post, "premium");
            Answer(Question.Join, "solo");
            Answer(Question.Join, "solo");
            Check(market.Prompt().Contains("no extra pay"), "Compare extra pay at identical prices");
            Answer(Question.Compare, "local");
            Check(market.Prompt().Contains("local (") && !market.Prompt().Contains("area ("),
                "Only the preferred job and refusal remain");
            Answer(Question.ShortOnly, "leave");
            Answer(Question.Compare, "area");
            Answer(Question.LongOnly, "area");
            Answer(Question.Bargain, "settle");
            Answer(Question.Forecast, "strong");
            Pay(bid => true);
            Check(writes == 2 && !market.Bids[0].Paid && market.Bids[1].Paid,
                "A ranking does not authorize acceptance or pay");
        }

        private static void Main()
        {
            new Labor(2600, 2000, 0, 1, 1).Bargaining();
            new Labor(2600, 2000, -1, -1).Compare();
            new Labor(2600, 2000, -1, -1).Withdraw(false);
            new Labor(2600, 2000, -1, -1).Withdraw(true);
            new Labor(2000, 2000, -1, -1, -1, -1).MissingReplies();
            new Labor(1640, 1000, -1, -1).Limits(false);
            new Labor(1640, 1000, -1, -1).Limits(true);
            Console.WriteLine("Labor rehearsal passed for bargaining, mobility, reports, missing replies and settlement.");
        }
    }
}
