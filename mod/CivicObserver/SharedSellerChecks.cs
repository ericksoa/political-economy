using System;

namespace CivicObserver
{
    internal static class SharedSellerChecks
    {
        private static Purchase Sample(string payer, string seller)
        {
            return new Purchase {
                Payer = payer, Holder = "Household " + payer, Seller = seller,
                Product = "Food", Quantity = 2, Bought = true,
                Before = new Accounts { Payer = 50, Seller = 40, Stock = 20 },
                After = new Accounts { Payer = 40, Seller = 50, Stock = 18, Resources = 2, Shopping = 10 }
            };
        }

        internal static void Run(Action<bool, string> check)
        {
            var sale = Sample("#1.2", "#9.1");
            var request = Sample("#2.2", "#9.1");
            request.Bought = false;
            request.Product = "Textiles";
            var third = Sample("#3.2", "#9.1");
            var recycled = Sample("#4.2", "#9.2");
            var unknown = Sample("#5.2", null);
            Purchase.MarkShared(new[] { sale, null, recycled, request, unknown, third, Sample("#6.2", null) });
            check(sale.SharedTarget && request.SharedTarget && third.SharedTarget, "same seller across products and records");
            check(!sale.CashMatched && !request.CashMatched && sale.Finding.Contains("shared") &&
                request.Finding.Contains("shared"), "coincidental equal flows cannot resolve a shared target");
            check(sale.Credit == null && sale.StockOut == null && Decision.Flows(sale) == "-10  /  ?  /  ?  /  +10",
                "retain only household changes in a shared update");
            check(!unknown.SharedTarget && !recycled.SharedTarget && recycled.CashMatched &&
                recycled.Finding == "Record, cash and stock agree", "missing sellers and different entity versions");

            var alone = Sample("#1.2", "#9.1");
            Purchase.MarkShared(new[] { alone });
            check(alone.CashMatched && sale.SharedTarget, "new buying update independent of prior collision");
            var competing = new Purchase { Competing = true };
            competing.NoteCompetingTarget("#9.1");
            competing.NoteCompetingTarget("#9.1");
            Purchase.MarkShared(new[] { competing });
            check(!competing.SharedTarget, "duplicate targets within one household are not a second household");
            competing.NoteCompetingTarget("#9.2");
            var other = Sample("#2.2", "#9.2");
            Purchase.MarkShared(new[] { competing, other });
            check(competing.Finding.Contains("competing") && other.SharedTarget && !other.CashMatched,
                "secondary target of competing records blocks a match");

            var idle = Sample("#2.2", "#9.1");
            idle.Bought = false;
            idle.Product = request.Product;
            idle.After = idle.Before;
            var trial = new Decision();
            trial.Arm(Choice.Defer);
            trial.Begin(100);
            trial.Finish(100, idle, true, true);
            check(!trial.SharedTarget, "first attempt has its own target evidence");
            trial.Finish(116, request, true, true);
            check(trial.SharedTarget && trial.DebitOnRetry && trial.Stop == null && !trial.Next.CashMatched,
                "retry debit remains visible without attributing a seller credit");
        }
    }
}
