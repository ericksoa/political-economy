using System;
using System.Linq;

namespace CivicObserver
{
    internal static class ReliabilityChecks
    {
        // Exercise matching and declining with identical proposals, and
        // an accepted quote for which the intervention must be a no-op.
        private static string Pick(FirmRequest q)
        {
            switch (q.Stage)
            {
                case "prior": case "after": return "none";
                case "quote": return "five";
                case "bid": return q.Actor == 0 ? "counter" : "accept";
                case "answer": return "match";
                case "staff": case "plan": return "one";
                case "offer": return "low";
                case "reply": case "dock": return "accept";
                case "price": return "four";
                case "forecast": return "two";
                case "order": return "regular";
                case "shop": case "retry": case "loan": return q.Labels.Contains("north") ? "north" : "south";
                default: throw new InvalidOperationException("Unexpected stage " + q.Stage);
            }
        }

        private static FirmBatch Play(bool stop)
        {
            var b = ReliabilityStudy.Create(1);
            while (!b.Done)
            {
                if (stop && b.Arm == 15 && b.Current.Stage == "answer") return b;
                b.Apply(new ModelAnswer { Selection = Pick(b.Current) });
            }
            if (stop || b.Failure != null) throw new InvalidOperationException("Reliability rehearsal failed");
            return b;
        }

        internal static void Run(Action<bool, string> check)
        {
            var b = Play(false);
            check(b.Arm == 34 && Enumerable.Range(3, 7).All(i =>
                b.Uses[i].Select(q => q.Call).SequenceEqual(b.Uses[2].Select(q => q.Call))) &&
                b.Uses.Skip(10).SelectMany(u => u).Select(q => q.Call).Distinct().Count() ==
                b.Uses.Skip(10).Sum(u => u.Count), "reliability study shares opening only");
            for (int i = 10; i < 34; i++)
            {
                var m = b.Markets[i];
                int p = (i-10) % 8;
                bool hold = m.TermNumber == 2 && (p == 4 || p == 6);
                var a = m.Trade.Shops[0];
                var z = m.Trade.Shops[1];
                check(m.Book.Audit() && a.Proposal == "match" && a.Answer == (hold ? "decline" : "match") &&
                    b.Uses[i].Single(q => q.Stage == "answer").Pick == "match" &&
                    a.Rate == (hold ? 0 : 4) && (!hold || (a.Paid == 0 && a.Requested == 0)) &&
                    z.Bid == "accept" && z.Rate == 5 && z.Proposal == "-" && z.Answer == "-",
                    "only a live counter can be held, no hold spills into a later term");
                bool oldBuy = p == 0 || p == 2 || p == 4 || p == 5;
                bool oldSell = p == 0 || p == 1 || p == 4 || p == 5;
                check(b.Uses[i].Where(q => q.Stage == "bid").All(q =>
                    q.Prompt.Contains("No minimum order.") == oldBuy &&
                    q.Prompt.Contains("automatically requests an opening refill") != oldBuy) &&
                    b.Uses[i].Where(q => q.Stage == "quote" || q.Stage == "answer").All(q =>
                    q.Prompt.Contains("16 wages and 8 inputs") == oldSell &&
                    q.Prompt.Contains("16 credits in wages and 8 credits for eight inputs") != oldSell),
                    "buyer and seller descriptions vary separately");
            }
            check(ReliabilityStudy.Applied("newyes", 2, "decline") == "match" &&
                ReliabilityStudy.Applied("oldyes", 3, "decline") == "decline" &&
                ReliabilityStudy.Applied("both", 2, "decline") == "decline",
                "mandatory acceptance expires and leaves natural decisions alone");
            var stop = Play(true);
            var market = stop.Markets[stop.Arm];
            stop.Apply(new ModelAnswer { Selection = "reject" });
            stop.Apply(new ModelAnswer { Selection = "decline" });
            check(stop.Failure != null && market.Trade.Shops[0].Proposal == "-" &&
                market.Trade.Shops[0].Answer == "-" && market.Book.Journal.Count == 0,
                "forced match cannot replace an invalid model response");
        }
    }
}
