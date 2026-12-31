using System;
using System.Linq;

namespace CivicObserver
{
    internal static class CreditChecks
    {
        private static FoodLedger Books(int cash, int bank)
        {
            return new FoodLedger(new[] { cash, 0, 20, 0, 90 }, new[] { 1, 0, 1, 0, 0 },
                new[] { 8, 5 }, 0, bank, new int[2]);
        }

        internal static void Run(Action<bool, string> check)
        {
            foreach (string path in CreditStudy.Paths)
            {
                var book = Books(47, 9);
                var x = new InvoiceBook();
                var bridge = new BridgeBook();
                int decisions = 0;
                for (int d = 1; d <= 8; d++)
                {
                    foreach (var ask in bridge.Close(x, book, 2, path, d, 1, 7))
                    {
                        check(ask.Prompt.Contains("collect up to 10") && ask.Labels[0] == "pass" &&
                            book.Bank == 9 && book.Till(2) == 59, "unsettled and rotated credit offer");
                        ask.Pick = "pass";
                        decisions++;
                    }
                    check(book.Audit() && book.Till(4) == 90, "daily loan replay protects reserves");
                }
                bool automatic = path == "line";
                bool blocked = path == "stop" || path == "offer";
                check(decisions == (path == "offer" ? 1 : 0) && x.Blocked == (blocked ? 7 : 0) &&
                    x.Loss == (path == "plain" || automatic ? 0 : 9) &&
                    book.BridgePrincipal == (automatic ? 9 : 0) && book.BridgeRepaid == (automatic ? 8 : 0) &&
                    book.BridgeLoss == (automatic ? 2 : 0) && book.BridgeDue == 0,
                    "waiver retains the claim, refusal preserves enforcement and line transfers risk");
            }
            var limited = Books(47, 16);
            var invoice = new InvoiceBook();
            var test = new BridgeBook();
            check(limited.Borrow("household", 0) && !test.Close(invoice, limited, 2, "offer", 1, 0, 7).Any() &&
                invoice.Decision == "short" && limited.Bank == 8 && invoice.Suspended && limited.Audit(),
                "a household can leave the lender one credit short before the offer");
            var b = CreditStudy.Create(1);
            while (!b.Done)
            {
                var q = b.Current;
                string pick = q.Stage == "bridge" ? "take" : LiquidityChecks.Pick(q, false);
                b.Apply(new ModelAnswer { Selection = pick });
            }
            check(b.Failure == null && b.Arm == 22 &&
                Enumerable.Range(3, 4).All(i => b.Uses[i].Select(q => q.Call).SequenceEqual(b.Uses[2].Select(q => q.Call))),
                "one common opening and four completed terms");
            for (int k = 2; k < b.Markets.Length; k++)
            {
                var m = b.Markets[k];
                var x = m.Invoices;
                check(m.Book.Audit() && m.Book.BridgeDue == 0 && x.Paid + m.Book.BridgePrincipal + x.Loss == x.Face &&
                    x.Face == (m.TermNumber == 2 && m.Election.Path != "plain" ? 48 : 0),
                    "bill never recurs and the claim balances");
                if (m.TermNumber == 3)
                    check(x.Released == b.Markets[k-5].Invoices.Restricted &&
                        x.Available == b.Markets[k-5].Book.Till(0) + x.Released, "release follows collection");
            }
            check(b.Markets[8].Trade.Shops[0].Rate == 7 && b.Markets[8].Invoices.Blocked == 7 &&
                b.Markets[8].History.Skip(1).All(d => d.Shops[0].Received == 0) &&
                b.Markets[9].History.Skip(1).Any(d => d.Shops[0].Received > 0),
                "only a waiver restores deliveries under the same unpaid contract without borrowing");
        }
    }
}
