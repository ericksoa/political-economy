using System;
using System.Collections.Generic;
using System.Linq;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class QualityChecks
    {
        private static ModelAnswer Ballot(double a, double b, double c)
        {
            return new ModelAnswer { Scored = true, Input = 90, Output = 0, ElapsedMs = 10,
                Selection = a >= b && a >= c ? "accept" : b >= c ? "counter" : "reject",
                Scores = new Dictionary<string, double> { { "accept", a }, { "counter", b }, { "reject", c } } };
        }

        private static string Pick(FirmRequest q)
        {
            switch (q.Stage)
            {
                case "prior": case "after": return "none";
                case "quote": return "seven";
                case "bid": return "counter";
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

        internal static void Run(Action<bool, string> check)
        {
            var parts = new[] { Ballot(.51, .49, 0), Ballot(.51, .49, 0), Ballot(.01, .99, 0) };
            var combined = QualityStudy.Combine(Query.CounterQuote, parts);
            check(combined.Selection == "counter" && combined.Input == 270 && combined.Output == 0 &&
                combined.Samples.Length == 3, "quality chooses mean probability, not the majority of picks");
            var stats = new SessionTiming();
            foreach (var part in combined.Samples) stats.Record(part);
            check(stats.Read()[3].Contains("3 completed"), "physical calls tracked separately");
            var tie = new[] { Ballot(.7, .1, .2), Ballot(.3, .3, .4), Ballot(.1, .7, .2) };
            check(QualityStudy.Combine(Query.CounterQuote, tie).Selection == "accept",
                "decimal equality resolves in original semantic order");
            parts[0].Input = -1;
            check(QualityStudy.Combine(Query.CounterQuote, parts).Input == -1, "no partial usage claim");
            parts[0].Failure = "Probe";
            check(QualityStudy.Combine(Query.CounterQuote, parts).Failure != null &&
                QualityStudy.Combine(Query.CounterQuote, parts.Skip(1).ToArray()).Failure != null,
                "incomplete and invalid choices cannot settle");
            var menus = Enumerable.Range(0, 6).Select(i => string.Join("/", LocalModel.Menu(Query.CounterQuote, i)));
            check(menus.Distinct().Count() == 6 && menus.Last() == "accept/reject/counter",
                "the reverse orbit contains only held-out permutations");
            var b = QualityStudy.Create(2);
            while (!b.Done)
            {
                var q = b.Current;
                b.Apply(new ModelAnswer { Selection = Pick(q) });
            }
            check(b.Failure == null && b.Arm == 18 && b.Markets[2].Plant.Opening == 21 &&
                b.Markets[2].Book.Till(2) == 105, "alternative cash distribution funds a real opening");
            for (int i = 2; i < b.Arm; i++)
            {
                var m = b.Markets[i];
                var asks = b.Uses[i].Where(q => q.Stage == "quote" || q.Stage == "bid" || q.Stage == "answer").ToArray();
                check(m.Book.Audit() && m.History.All(d => d.Shops.Sum(s => s.Cash) + d.Homes.Sum(h => h.Cash) +
                        d.Wholesale + d.Bank + d.Treasury + m.Book.Till(3) == 376) &&
                    asks.Length == (i < 6 ? 0 : 5) &&
                    asks.All(q => q.Balanced == ((i-2)%4 >= 2) &&
                        q.Prompt.Contains("Role = ") == ((i-2)%2 == 1)) &&
                    b.Uses[i].All(q => !q.Balanced || asks.Contains(q)), "only negotiation stages use the new policy");
                if (i < 6) continue;
                var old = b.Markets[i-4];
                var context = new QualityContext(old, 0);
                var bid = context.Bid(7, 0, (i-2)%2 == 1);
                check(context.Cash == old.Book.Till(0) && context.Stock == old.Book.Stock(0) &&
                    context.Revenue == old.History.Sum(d => d.Shops[0].Revenue) &&
                    asks[1].Prompt == bid.Render(1) && bid.Render(3).Contains("reject rejects") &&
                    bid.Render(3).Contains("counter offers 6") && bid.Render(3).Contains("accept accepts"),
                    "physical requests preserve the recorded information and label meanings");
            }
        }
    }
}
