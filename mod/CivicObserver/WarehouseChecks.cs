using System;
using System.Linq;

namespace CivicObserver
{
    internal static class WarehouseChecks
    {
        private static string Script(FirmRequest request, bool decline)
        {
            switch (request.Stage)
            {
                case "prior": case "after": return "none";
                case "staff": return "one";
                case "offer": return "low";
                case "reply": return "accept";
                case "dock": return decline ? "leave" : "accept";
                case "price": return "four";
                case "forecast": return "two";
                case "order": return "regular";
                case "loan": case "shop": case "retry":
                    return request.Labels.Contains("north") ? "north" : "south";
                default: throw new InvalidOperationException("Unexpected stage " + request.Stage);
            }
        }

        private static FirmBatch Play(bool decline, bool stop)
        {
            var b = WarehouseStudy.Create(1);
            while (!b.Done)
            {
                if (stop && b.Current.Stage == "dock") return b;
                b.Apply(new ModelAnswer { Selection = Script(b.Current, decline) });
            }
            if (b.Failure != null || stop) throw new InvalidOperationException("Warehouse rehearsal failed");
            return b;
        }

        internal static void Run(Action<bool, string> check)
        {
            var b = Play(false, false);
            check(b.Markets.Length == 22 && b.Arm == 22 && Enumerable.Range(3, 4).All(i =>
                b.Uses[i].Select(q => q.Call).SequenceEqual(b.Uses[2].Select(q => q.Call))) &&
                b.Uses.Skip(7).SelectMany(u => u).Select(q => q.Call).Distinct().Count() ==
                b.Uses.Skip(7).Sum(u => u.Count), "five matched openings, fresh later decisions");
            for (int i = 2; i < b.Arm; i++)
            {
                var m = b.Markets[i];
                var p = m.Plant;
                var book = m.Book;
                var old = i < 7 ? null : b.Markets[i-5].Book;
                check(book.Audit() && m.History.Count == 8 && book.Available + book.Eaten ==
                    (old == null ? 4 : old.Available) + p.Outside + p.Output &&
                    m.History.All(d => d.Shops.Sum(s => s.Cash) + d.Homes.Sum(h => h.Cash) +
                        d.Bank + d.Treasury + d.Wholesale + book.Till(3) == 376) &&
                    Enumerable.Range(0, 4).All(h => book.Wages(h) == m.Work.Workers[h].Wage &&
                        book.Cash(h) == m.Work.Workers[h].Opening + book.Wages(h) + book.Dividend(h) +
                        book.Borrowed(h) - book.Repaid(h) - book.Taxed(h) - m.PrivateSpend(h)),
                    "warehouse path carries stock and settles all household accounts");
            }
            var work = b.Markets[9];
            var owner = b.Markets[10];
            var shared = b.Markets[11];
            check(b.Markets[7].Plant.Outside == 32 && b.Markets[8].Plant.Outside == 16 &&
                b.Markets[7].Plant.Hires == 0 && b.Markets[8].Plant.Hires == 0 &&
                !b.Uses[7].Concat(b.Uses[8]).Any(r => r.Stage == "dock"), "unpaid supply controls");
            check(work.Plant.Opening == 84 && work.Plant.Hires == 2 && work.Plant.Payroll == 32 &&
                work.Book.Inputs == 16 && work.Book.Till(3) == 16 && work.Plant.Dividends == 0 &&
                b.Uses[9].Where(q => q.Stage == "dock").Select(q => q.Actor).SequenceEqual(new[] { 3, 0 }) &&
                work.Work.Workers.Count(w => w.Cut && w.Employer == "dock") == 2,
                "only displaced workers take funded shifts after retail payroll");
            check(owner.Plant.Dividends == 12 && shared.Plant.Dividends == 12 && owner.Book.Dividend(3) == 12 &&
                Enumerable.Range(0, 4).All(h => shared.Book.Dividend(h) == 3) &&
                WarehouseBook.Distribution(0, 99, 0) == 0 && WarehouseBook.Distribution(99, 6, 0) == 0 &&
                WarehouseBook.Distribution(99, 56, 2) == 0 && WarehouseBook.Distribution(8, 84, 0) == 4,
                "no expected sales as funding, pay costs first, reserve eight, distribute in fours");
            var declined = Play(true, false).Markets[9];
            check(declined.Plant.Slots == 2 && declined.Plant.Hires == 0 && declined.Book.Inputs == 0 &&
                declined.Book.Till(3) == 0 && declined.Book.Till(2) == 84 + declined.WholesaleSales,
                "refusing shifts buys no inputs and earns no wages");
            var stopped = Play(false, true);
            var active = stopped.Markets[stopped.Arm];
            stopped.Apply(new ModelAnswer { Selection = "counter" });
            stopped.Apply(new ModelAnswer { Selection = "accept" });
            check(stopped.Failure != null && active.Book.Till(2) == 84 && active.Book.Inputs == 0 &&
                active.Plant.Hires == 0 && active.Book.Audit() && active.History.Count == 0,
                "bad reply and late acceptance cannot pay or produce");
        }
    }
}
