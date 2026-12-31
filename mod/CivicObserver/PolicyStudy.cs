using System;
using System.Collections.Generic;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class PolicyStudy
    {
        internal const int Count = 10;
        private static readonly string[] policies = { "none", "reserve", "target", "universal" };

        // Each of the eight policy paths starts with the same two records.
        // A ballot is advisory and cannot select a path or amend its accounts.
        internal static FirmBatch Create(int run)
        {
            if (run < 1 || run > 6) throw new ArgumentOutOfRangeException("run");
            int rotation = run == 2 ? 1 : run == 3 ? 2 : 0;
            int offset = run == 4 ? 2 : 0;
            bool swap = run == 5;
            var markets = new FirmMarket[Count];
            markets[0] = new FirmMarket(1, "memory", null, rotation, offset, swap);
            markets[1] = new FirmMarket(2, "memory", markets[0], rotation, offset, swap);
            for (int i = 2; i < Count; ++i)
                markets[i] = new FirmMarket(3, policies[(i-2) % 4], markets[1], rotation, offset, swap, i >= 6);
            return new FirmBatch(markets);
        }
    }

    internal sealed partial class FirmMarket
    {
        private static readonly int[] endowments = { 32, 40, 48, 56 };
        private static readonly int[] levy = { 0, 4, 12, 16 };
        internal readonly string[] Prior = new string[4], Info = new string[4], After = new string[4];
        internal bool Fiscal
        {
            get { return Policy == "none" || Policy == "reserve" || Policy == "target" || Policy == "universal"; }
        }

        // All households can buy at most one meal per day. Eight days of the
        // maximum eligible claims cost 32 under either program, so posted
        // offers can be honored regardless of checkout order.
        private int Discount(int home)
        {
            return Work == null ? Rate(home) : Work.Tickets[home];
        }

        private int Rate(int home)
        {
            if (Policy == "target" && home == 0) return 4;
            return Policy == "universal" ? 1 : 0;
        }

        private string ProgramTerms
        {
            get
            {
                if (!Fiscal) return "";
                if (Work != null)
                    return " Food policy " + Policy + ". Shops receive the posted price.";
                string terms = Policy == "none" ? "No tax or aid." : Policy == "reserve" ?
                    "32 credits taxed and held. No aid." : Policy == "target" ?
                    "32 credits taxed. The lowest-budget home gets 4 off each meal." :
                    "32 credits taxed. All four homes get 1 off each meal.";
                return " " + terms + " Shops receive the full price.";
            }
        }

        private void Fund()
        {
            if (Policy == "none") return;
            int before = Book.Treasury;
            int collected = 0;
            for (int i = 0; i < levy.Length; ++i)
            {
                int due = Work == null ? levy[i] : System.Math.Min(levy[i], Book.Cash(i));
                if (due > 0) Post(Book.Levy("tax." + i, i, due));
                collected += due;
            }
            if (Book.Treasury - before != (Work == null ? 32 : collected)) throw new InvalidOperationException("Public budget mismatch");
        }

        internal int Served(int home)
        {
            int meals = 0;
            foreach (var day in History) meals += day.Homes[home].Ate;
            return meals;
        }

        internal int PrivateSpend(int home)
        {
            int spend = 0;
            foreach (var d in History) spend += d.Homes[home].Spent;
            return spend;
        }

        private FirmRequest Ballot(int home, string stage)
        {
            if (Work != null)
                return new FirmRequest(stage == "prior" ? 0 : Days, stage, home, rotation, Query.FoodVote,
                    JobsBallot(home, stage), "means no tax and no food aid",
                    "gives only home 1 up to 4 credits off each meal",
                    "gives every home up to 1 credit off each meal");
            string state = "Vote for the next eight-day market. You represent home " + (home + 1) +
                ". " + (Persistent && stage == "after" ? "Its income is " : "It starts with ") + endowments[home] + " credits and needs one meal per day. " +
                "Either aid plan collects 32 credits across four homes. Your tax would be " + levy[home] +
                ". Only purchases get aid. Unused funds stay public.";
            if (stage != "prior") state += " Current policy: " + Policy + ".";
            if (stage == "after")
                state += " Your results: meals " + Served(home) + " of 8, tax " + Book.Taxed(home) +
                    ", aid " + Book.Aid(home) + ", paid by you for food " + PrivateSpend(home) +
                    ", cash left " + Book.Cash(home) + ".";
            if (Persistent && stage == "after")
                state += " Next opening wallet after new income and repayment, before tax: " +
                    (endowments[home] + NetWorth(home)) + ". Debt due from you: " + Book.Owed(home) +
                    ". Treasury carried forward: " + Book.Treasury + ".";
            return new FirmRequest(stage == "prior" ? 0 : Days, stage, home, rotation, Query.FoodVote, state,
                "means no tax and no food aid", "gives only home 1 a 4-credit discount per meal",
                "gives every home a 1-credit discount per meal");
        }

        private IEnumerable<FirmRequest> PollBefore()
        {
            for (int h = 0; h < 4; ++h)
            {
                var q = Ballot(h, "prior");
                yield return q;
                Prior[h] = q.Pick;
            }
        }

        private IEnumerable<FirmRequest> PollAfter()
        {
            for (int h = 0; h < 4; ++h)
            {
                // Two independent prompts. Neither the prior vote nor the
                // label-only reply is disclosed to the receipt condition.
                var info = Ballot(h, "info");
                yield return info;
                Info[h] = info.Pick;
                var outcome = Ballot(h, "after");
                yield return outcome;
                After[h] = outcome.Pick;
            }
        }
    }
}
