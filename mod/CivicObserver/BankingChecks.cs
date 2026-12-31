using System;
using System.Linq;

namespace CivicObserver
{
    internal static class BankingChecks
    {
        private static void Scenario(Action<bool, string> check, string path, int bank, bool accept)
        {
            var book = new FoodLedger(new[] { 46, 0, 20, 0, 70 }, new[] { 0, 1, 1, 0, 0 },
                new[] { 0, 0 }, 0, bank, new int[2]);
            var bill = new InvoiceBook { Restricted = 70 };
            var bridge = new BridgeBook();
            int choices = 0;
            bool floor = path == "floor" || path == "dual";
            bool late = path == "late" || path == "dual";
            bool eligible = bank >= (floor ? 18 : 10);
            bool funded = eligible && accept;
            for (int d = 1; d <= 8; d++)
            {
                foreach (var ask in bridge.Close(bill, book, 2, path, d, 0, 7))
                {
                    choices++;
                    check(eligible && d == 1 && ask.Stage == "bridge" &&
                        ask.Prompt.Contains(late ? "after savings return" : "before savings return") &&
                        book.Bank == bank && book.Till(0) == 8 && book.Till(2) == 58,
                        "feasible offer discloses collection order before bank funding");
                    ask.Pick = accept ? "take" : "pass";
                }
                if (d == 1 && bank == 18 && funded)
                    check(book.Borrow("household", 0) && book.Bank == 0, "floor remains spendable by homes");
                check(book.Audit() && book.Till(4) == (d < 8 ? 70 : 0), "savings timing and ledger replay");
            }
            string decision = bank < 10 ? "short" : !eligible ? "reserve" : accept ? "take" : "pass";
            int recovered = funded ? (late ? 11 : 8) : 0;
            check(bill.Decision == decision && choices == (eligible ? 1 : 0) &&
                book.Unlocked == 70 && bridge.Day8Cash == 8 && book.Till(0) == 78 - recovered &&
                book.BridgeRepaid == recovered && book.BridgeLoss == (funded ? 11 - recovered : 0) &&
                book.Bank == bank - (funded ? 10 : 0) - (bank == 18 && funded ? 8 : 0) + recovered &&
                bill.Loss == (funded ? 0 : 10) && bill.Blocked == (funded ? 0 : 7),
                "reserve boundary, default, operating cash and release order");
        }

        internal static void Run(Action<bool, string> check)
        {
            foreach (string path in BankingStudy.Paths)
            {
                foreach (int bank in new[] { 9, 10, 17, 18 }) Scenario(check, path, bank, true);
                Scenario(check, path, 18, false);
            }
            check(!BankingStudy.Includes("both") && !CreditStudy.Includes("both") &&
                BankingStudy.Includes("dual"), "keep the prior reliability study separate");
            var b = BankingStudy.Create(3);
            while (!b.Done)
            {
                var q = b.Current;
                b.Apply(new ModelAnswer { Selection = q.Stage == "bridge" ? "take" : LiquidityChecks.Pick(q, false) });
            }
            check(b.Failure == null && b.Arm == 18 &&
                Enumerable.Range(3, 3).All(i => b.Uses[i].Select(q => q.Call).SequenceEqual(b.Uses[2].Select(q => q.Call))) &&
                b.Uses.Skip(6).Sum(u => u.Count) == b.Uses.Skip(6).SelectMany(u => u).Select(q => q.Call).Distinct().Count(),
                "shared first term and fresh later decisions");
            for (int i = 2; i < 18; i++)
            {
                var m = b.Markets[i];
                var x = m.Invoices;
                check(m.Book.BridgeDue == 0 && x.Restricted == m.Book.Unlocked &&
                    x.Released == 0 && m.Book.Till(4) == 0 && m.Book.Audit() &&
                    (m.TermNumber == 1 || x.Carried == b.Markets[i-4].Book.Till(0)),
                    "next term cannot release the same funds again");
            }
        }
    }
}
