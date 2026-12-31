using System;
using System.Linq;

namespace CivicObserver
{
    internal static class MarginsChecks
    {
        private static string Pick(FirmRequest q, bool refuse)
        {
            switch (q.Stage)
            {
                case "prior": case "after": return "none";
                case "staff": return "one";
                case "offer": return "low";
                case "reply": return "accept";
                case "dock": return refuse ? "leave" : "accept";
                case "upgrade": return "invest";
                case "plan": return "one";
                case "price": return "four";
                case "forecast": return "two";
                case "order": return "regular";
                case "shop": case "retry": case "loan": return q.Labels.Contains("north") ? "north" : "south";
                default: throw new InvalidOperationException("Unexpected stage " + q.Stage);
            }
        }

        private static FirmBatch Play(bool refuse, bool stop)
        {
            var b = MarginsStudy.Create(1);
            while (!b.Done)
            {
                if (stop && b.Current.Stage == "upgrade") return b;
                b.Apply(new ModelAnswer { Selection = Pick(b.Current, refuse) });
            }
            if (stop || b.Failure != null) throw new InvalidOperationException("Margins rehearsal failed");
            return b;
        }

        internal static void Run(Action<bool, string> check)
        {
            var b = Play(false, false);
            check(b.Arm == 26 && Enumerable.Range(3, 5).All(k => b.Uses[k].Select(q => q.Call)
                .SequenceEqual(b.Uses[2].Select(q => q.Call))) &&
                b.Uses.Skip(8).SelectMany(x => x).Select(q => q.Call).Distinct().Count() ==
                    b.Uses.Skip(8).Sum(x => x.Count), "six common openings, fresh decisions thereafter");
            for (int i = 2; i < b.Arm; i++)
            {
                var m = b.Markets[i];
                var p = m.Plant;
                var f = m.Mill;
                int units = i < 8 ? 32 : b.Markets[i-6].Book.Available;
                check(m.History.Count == 8 && m.Book.Audit() && f.Lots.Sum(l => l.Left) == m.Book.Stock(2) &&
                    m.Book.Eaten + m.Book.Available == units + p.Output &&
                    m.History.All(d => d.Shops.Sum(s => s.Cash) + d.Homes.Sum(h => h.Cash) +
                        d.Wholesale + d.Bank + d.Treasury + m.Book.Till(3) == 376) &&
                    f.Margin2 == 6 * f.LocalSold - f.Cogs2 - 2 * f.PaidFee &&
                    m.Book.Journal.Count(r => r.Kind == "OperatingFee") == (p.Hires == 0 ? 0 : 1),
                    "no donated replacement stock, unpaid shifts, extra fees or created cash");
            }
            check(b.Markets[2].Mill.FreeSold == 28 && b.Markets[2].Mill.Margin2 == 0 &&
                b.Markets[8].Plant.Hires == 2 && b.Markets[9].Plant.Hires == 1 &&
                b.Markets[8].Mill.Margin2 == -16 && b.Markets[9].Mill.Margin2 == -16,
                "opening grants excluded and both manual lines cover variable costs only");
            var high = b.Markets[10];
            check(high.Mill.LocalSold == 8 && high.Book.Till(2) == 52 && high.Mill.Margin2 == -64 &&
                high.Mill.Failed && b.Markets[16].Mill.Failed && b.Markets[22].Mill.Failed &&
                b.Markets[16].Plant.Hires == 0 && b.Markets[22].Book.Till(2) == 52 &&
                !b.Uses[16].Any(q => q.Stage == "plan" || q.Stage == "dock"),
                "empty warehouse cannot fund the next batch and stays closed without losing its remaining cash");
            check(b.Markets[11].Mill.Capex == 16 && b.Markets[12].Mill.Capex == 16 &&
                b.Uses[11].Any(q => q.Stage == "upgrade") && !b.Uses[12].Any(q => q.Stage == "upgrade") &&
                b.Markets[11].Plant.Output == 16 && b.Markets[17].Mill.Capex == 0 && b.Markets[17].Mill.Machine,
                "optional and required press paid once before planning and retained");
            var empty = Play(true, false).Markets[8];
            check(empty.Plant.Slots == 2 && empty.Mill.PaidFee == 0 && empty.Book.Till(2) == 84 &&
                empty.Mill.Lots.Count == 0 && !empty.Mill.Failed, "idle but liquid after refusals");
            var bad = Play(false, true);
            var stopped = bad.Markets[bad.Arm];
            bad.Apply(new ModelAnswer { Selection = "one" });
            bad.Apply(new ModelAnswer { Selection = "invest" });
            check(bad.Failure != null && stopped.Mill.Capex == 0 && stopped.Book.Till(2) == 84 &&
                stopped.History.Count == 0, "invalid upgrade and late reply cannot install equipment");
            var mixed = new Processing { Price = 8 };
            mixed.Lots.Add(new Processing.Lot(1, -1, 1, 0));
            mixed.Lots.Add(new Processing.Lot(2, 0, 2, 6));
            mixed.Lots.Add(new Processing.Lot(3, 2, 16, 3));
            mixed.Sell(4);
            var later = new Processing();
            later.Open(4, "press", mixed);
            later.Sell(15);
            check(mixed.FreeSold == 1 && mixed.LocalSold == 3 && mixed.Cogs2 == 15 &&
                mixed.Stock2 == 45 && mixed.CanRestart(0) && later.Cogs2 == 45 && later.Stock2 == 0 &&
                !later.CanRestart(31) && later.CanRestart(32) && MarginsStudy.Credits(-3) == "-1.5",
                "FIFO uses the original lot cost, handles half credits and avoids mutating old books");
        }
    }
}
