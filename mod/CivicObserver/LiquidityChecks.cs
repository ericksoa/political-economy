using System;
using System.Linq;

namespace CivicObserver
{
    internal static class LiquidityChecks
    {
        internal static string Pick(FirmRequest q, bool pay)
        {
            switch (q.Stage)
            {
                case "prior": case "after": return "none";
                case "quote": return "seven";
                case "bid": return "accept";
                case "invoice": return pay ? "pay" : "wait";
                case "staff": case "plan": return "one";
                case "reply": case "dock": return "accept";
                case "offer": return "low";
                case "opening": return q.Labels.Last();
                case "price": return "four";
                case "forecast": return "two";
                case "order": return "regular";
                case "shop": case "retry": case "loan": return q.Labels.Contains("north") ? "north" : "south";
                default: throw new InvalidOperationException("Unexpected stage " + q.Stage);
            }
        }

        private static FirmBatch Play(bool pay, bool interrupt = false)
        {
            var b = LiquidityStudy.Create(1);
            while (!b.Done)
            {
                if (interrupt && b.Current.Stage == "invoice") return b;
                b.Apply(new ModelAnswer { Selection = Pick(b.Current, pay) });
            }
            if (interrupt || b.Failure != null) throw new InvalidOperationException("Liquidity rehearsal failed");
            return b;
        }

        internal static void Run(Action<bool, string> check)
        {
            var b = Play(true);
            check(b.Arm == 34 && Enumerable.Range(3, 7).All(i => b.Uses[i].Select(q => q.Call)
                .SequenceEqual(b.Uses[2].Select(q => q.Call))) && b.Uses.Skip(10).Sum(u => u.Count) ==
                b.Uses.Skip(10).SelectMany(u => u).Select(q => q.Call).Distinct().Count(),
                "liquidity common opening and separate treatments");
            for (int i = 2; i < 34; i++)
            {
                var m = b.Markets[i];
                var x = m.Invoices;
                check(m.Book.Audit() && x.Paid + x.Loss == x.Face &&
                    x.Carried + x.Released == x.Restricted + x.Available &&
                    x.Restricted == m.Book.Till(4) && m.History.All(day => day.Homes.Sum(h => h.Cash) +
                        day.Shops.Sum(s => s.Cash) + day.Wholesale + day.Bank + day.Treasury +
                        m.Book.Till(3) + x.Restricted == 376), "restricted cash, invoice and household accounts reconcile");
                if (m.TermNumber == 3)
                    check(x.Released == b.Markets[i-8].Invoices.Restricted &&
                        x.Available == b.Markets[i-8].Book.Till(0) + x.Released && !x.Suspended &&
                        x.Face == 0 && x.Restricted == 0, "release savings once and reset suspension");
            }
            var low = b.Markets[11];
            var high = b.Markets[13];
            check(low.Invoices.Available == 10 && low.Invoices.Decision == "short" &&
                low.Invoices.Early == 0 && !b.Uses[11].Any(q => q.Stage == "invoice") &&
                low.Work.Firms[0].Staff == 0 && low.Invoices.Loss > 0 && low.Invoices.Blocked == 7 &&
                low.History.Skip(1).All(d => d.Shops[0].Received == 0) &&
                low.History.Skip(1).Any(d => d.Shops[1].Received > 0),
                "cash shortage prevents an early promise and default suspends only North");
            check(high.Invoices.Available == 38 && high.Invoices.Early == 16 && high.Invoices.Paid == 16 &&
                high.Invoices.Blocked == 0 && high.Work.Firms[0].Staff == 0 && high.Refills[0].Postpay == 22 &&
                b.Markets[12].Work.Firms[0].Staff == 1 && b.Markets[12].Invoices.Paid == 0,
                "early payment reduces hiring capacity before payroll and does not recur");
            var floated = Play(false).Markets[13];
            check(floated.Invoices.Decision == "wait" && floated.Work.Firms[0].Staff == 1 &&
                floated.Invoices.Early == 0 && floated.Refills[0].Postpay == 14 &&
                floated.Invoices.Overdue > 0 && floated.Invoices.Paid + floated.Invoices.Loss == 16,
                "waiting leaves funds for hiring and forces collection from realized revenue");
            var old = new QualityContext(b.Markets[2], 0);
            var original = LiquidityStudy.Bid(old, 10, 16, false, 7, 0).Prompt;
            var alternate = LiquidityStudy.Bid(old, 10, 16, true, 7, 0).Prompt;
            check(original.Contains("Cash = 10.") && original.Contains("7 at the ask, 6 at a matched counter") &&
                alternate == original.Replace("profit without running out of cash", "profit and liquidity"),
                "the shop sees spendable cash and only the selected goal changes");
            var book = new FoodLedger(new[] { 12, 20, 0, 0, 0 }, new[] { 1, 0, 0, 0, 0 }, 20);
            var invoice = new InvoiceBook { Face = 16 };
            invoice.Collect(book, 1);
            check(invoice.Overdue == 4 && invoice.Suspended && book.Till(0) == 0,
                "arrears freeze new supply before day two");
            check(book.SponsoredSale("sale", "s", 0, 6, 0, 0), "old stock remains saleable");
            invoice.Collect(book, 2);
            check(invoice.Late == 4 && invoice.Loss == 0 && invoice.Blocked == 1 && !invoice.Suspended &&
                book.Till(0) == 2 && book.Till(2) == 16 && book.Audit(), "late cure resumes day-three deliveries");
            var bad = Play(true, true);
            var current = bad.Markets[bad.Arm];
            bad.Apply(new ModelAnswer { Selection = "skip" });
            bad.Apply(new ModelAnswer { Selection = "pay" });
            check(bad.Failure != null && current.Book.Journal.Count == 0 && current.Invoices.Paid == 0 &&
                current.Book.Till(0) == 38, "invalid or stale payment cannot fund an invoice");
        }
    }
}
