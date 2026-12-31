using System;
using System.Linq;

namespace CivicObserver
{
    internal static class WealthChecks
    {
        private static readonly int[] income = { 32, 40, 48, 56 }, taxes = { 0, 4, 12, 16 };
        private static readonly string[] paths = { "reset", "save", "credit", "none", "target", "universal" };
        private static readonly string[] winners = { "none", "none", "target", "universal" };

        // Keep the elected credit path on its fixed control for two complete
        // terms. Then switch twice, with a rotating chair breaking each tie.
        private static FirmBatch Play(int run, bool interrupt = false)
        {
            var b = WealthStudy.Create(run);
            while (!b.Done && b.Calls.Count < 4000)
            {
                var m = b.Markets[b.Arm];
                var r = b.Current;
                string pick;
                if (r.Question == LocalModel.Question.FoodVote)
                {
                    if (m.Policy != "pending" || m.History.Count != 0 || m.Book.Journal.Count != 0)
                        throw new InvalidOperationException("Financial activity preceded a binding vote");
                    if (interrupt && b.Arm == 10 && r.Actor == 3) return b;
                    string winner = winners[m.TermNumber - 1];
                    pick = (r.Actor + 1) % 2 == m.TermNumber % 2 ? winner :
                        winner == "none" ? "target" : "none";
                }
                else if (r.Stage == "loan" && r.Actor == 1 && r.Day == 6) pick = "wait";
                else if (r.Stage == "shop" && m.TermNumber == 3 && r.Day == 1 && r.Actor == 0) pick = "wait";
                else if (r.Stage == "order" && m.TermNumber == 2 && r.Day == 1) pick = "none";
                else pick = PolicyChecks.Pick(b, run, true, false);
                b.Apply(new ModelAnswer { Selection = pick });
            }
            if (interrupt || !b.Done || b.Failure != null) throw new InvalidOperationException("Wealth run " + run);
            return b;
        }

        private static bool Ballots(FirmBatch b, int i, int run)
        {
            int path = (i - 2) % 6, term = (i - 2) / 6 + 1;
            var m = b.Markets[i];
            var e = m.Election;
            var trace = b.Uses[i];
            if (e.Path != paths[path] || e.Term != term || e.Elected != (path < 3) ||
                m.Persistent != (path != 0) || m.CreditEnabled != (path >= 2) || m.Shock != (term == 2) ||
                trace.Count(r => r.Question == LocalModel.Question.FoodVote) != (path < 3 ? 4 : 0))
                return false;
            if (path >= 3) return m.Policy == paths[path] && e.Votes.Length == 0;
            var prior = term == 1 ? null : b.Markets[i - 6];
            if (m.Policy != winners[term - 1] || !e.Tied || e.Incumbent != (prior == null ? "-" : prior.Policy))
                return false;
            for (int h = 0; h < 4; h++)
            {
                var r = trace[h];
                if (r.Actor != h || r.Pick != e.Votes[h] || r.Question != LocalModel.Question.FoodVote ||
                    r.Rotation != (run == 2 || run == 3 ? run - 1 : 0)) return false;
                if (prior == null)
                {
                    if (r.Stage != "prior" || r.Call != b.Uses[2][h].Call) return false;
                    continue;
                }
                var book = prior.Book;
                if (r.Stage != "after" || !r.Prompt.Contains("Current policy: " + prior.Policy + ".") ||
                    !r.Prompt.Contains("meals " + prior.Served(h) + " of 8, tax " + book.Taxed(h) +
                        ", aid " + book.Aid(h) + ", paid by you for food " + prior.History.Sum(d => d.Homes[h].Spent) +
                        ", cash left " + book.Cash(h) + ".")) return false;
                if (path != 0 && !r.Prompt.Contains("before tax: " + (income[h] + book.Cash(h) - book.Owed(h)) +
                    ". Debt due from you: " + book.Owed(h) + ". Treasury carried forward: " + book.Treasury + ".")) return false;
            }
            return true;
        }

        // Reconstruct the shelf just after cash retries. A loan cannot take
        // a unit already sold or turn an explicit wait into another choice.
        private static bool Offers(FirmBatch b, int i, FirmDay day, int run, int bank, int[] debt)
        {
            var trace = b.Uses[i].Where(r => r.Day == day.Day).ToArray();
            if (trace.SkipWhile(r => r.Stage != "loan").Any(r => r.Stage == "shop" || r.Stage == "retry")) return false;
            var offers = trace.Where(r => r.Stage == "loan").ToArray();
            int at = 0;
            int[] stock = day.Shops.Select(s => s.Stock).ToArray();
            foreach (var buyer in day.Homes)
                if (buyer.Borrowed != 0) stock[buyer.Seller == "north" ? 0 : 1]++;
            for (int k = 0; k < 4; k++)
            {
                int h = (day.Day - 1 + k + (run == 4 ? 2 : 0)) % 4;
                var x = day.Homes[h];
                if (!b.Markets[i].CreditEnabled || (x.First != "budget" && x.Retry != "budget") ||
                    debt[h] != 0 || bank < 8 || stock.Sum() == 0)
                {
                    if (x.Loan != "-" || x.Borrowed != 0) return false;
                    continue;
                }
                if (at >= offers.Length) return false;
                var r = offers[at++];
                string north = run == 5 ? "south" : "north", south = run == 5 ? "north" : "south";
                if (r.Actor != h || !r.Labels.Contains("wait") || r.Labels.Contains(north) != (stock[0] > 0) ||
                    r.Labels.Contains(south) != (stock[1] > 0) ||
                    x.Loan != (r.Pick == "wait" ? "wait" : r.Pick == north ? "north" : "south")) return false;
                if (x.Loan == "wait")
                {
                    if (x.Borrowed != 0 || x.Seller != "none") return false;
                    continue;
                }
                if (x.Borrowed != 8 || x.Seller != x.Loan || --stock[x.Seller == "north" ? 0 : 1] < 0) return false;
                bank -= 8;
            }
            return at == offers.Length;
        }

        private static bool Accounts(FirmBatch b, int i, int run)
        {
            var m = b.Markets[i];
            var book = m.Book;
            var old = i < 8 || !m.Persistent ? null : b.Markets[i - 6].Book;
            int bank = old == null ? 32 : old.Bank, treasury = old == null ? 0 : old.Treasury;
            int warehouse = old == null ? 28 : old.Stock(2) + 32, wholesale = old == null ? 0 : old.Till(2);
            int[] cash = new int[4], debt = new int[4], stock = { 2, 2 }, till = { 12, 12 };
            int payments = 0;
            for (int h = 0; h < 4; h++)
            {
                int due = old == null ? 0 : old.Owed(h), tax = m.Policy == "none" ? 0 : taxes[h];
                if (book.Repaid(h) != due || book.Taxed(h) != tax) return false;
                if (due != 0) payments++;
                cash[h] = income[h] + (old == null ? 0 : old.Cash(h)) - due - tax;
                treasury += tax;
                bank += due;
            }
            if (book.Journal.Take(payments).Any(r => r.Kind != "Repay") ||
                book.Journal.Skip(payments).Take(m.Policy == "none" ? 0 : 3).Any(r => r.Kind != "Levy")) return false;
            if (old != null)
                for (int s = 0; s < 2; s++) { stock[s] = old.Stock(s); till[s] = old.Till(s); }
            foreach (var d in m.History)
            {
                int cap = d.Day == 1 && old == null ? 0 : m.Shock && (d.Day == 4 || d.Day == 5) ? 1 : 4;
                if (d.Cap != cap || d.Arrivals > cap || !Offers(b, i, d, run, bank, debt)) return false;
                warehouse -= d.Arrivals;
                wholesale += 3 * d.Arrivals;
                for (int s = 0; s < 2; s++)
                {
                    var shop = d.Shops[s];
                    int fill = old == null ? 0 : Math.Min(till[s] / 3, Math.Max(0, 2 - stock[s]));
                    if (shop.Opening != stock[s] || d.Day == 1 && shop.Received != fill ||
                        shop.Revenue != shop.Price * shop.Sold) return false;
                    stock[s] += shop.Received - shop.Sold;
                    till[s] += shop.Revenue - 3 * shop.Received;
                    if (shop.Stock != stock[s] || shop.Cash != till[s]) return false;
                }
                for (int h = 0; h < 4; h++)
                {
                    var x = d.Homes[h];
                    int price = x.Seller == "none" ? 0 : d.Shops[x.Seller == "north" ? 0 : 1].Price;
                    int aid = price == 0 ? 0 : m.Policy == "target" && h == 0 ? 4 : m.Policy == "universal" ? 1 : 0;
                    if (x.Borrowed == 8) debt[h] += 9;
                    cash[h] += x.Borrowed - price + aid;
                    bank -= x.Borrowed;
                    treasury -= aid;
                    if (x.Debt != debt[h] || x.Ate != (price == 0 ? 0 : 1) || x.Aid != aid ||
                        x.Spent != price - aid || x.Cash != cash[h]) return false;
                }
                if (d.Bank != bank || d.Treasury != treasury || d.Warehouse != warehouse || d.Wholesale != wholesale ||
                    d.Sales != d.Homes.Sum(x => x.Ate) || cash.Sum() + treasury + bank + wholesale + till.Sum() !=
                        232 + (m.Persistent ? 176 * (m.TermNumber - 1) : 0)) return false;
            }
            return book.Audit() && book.Available + book.Eaten == 32 + (old == null ? 0 : old.Available) &&
                book.Bank == bank && book.Treasury == treasury && book.Stock(2) == warehouse && book.Till(2) == wholesale &&
                Enumerable.Range(0, 2).All(s => m.Capital(s) == till[s] + 3 * stock[s]) &&
                Enumerable.Range(0, 4).All(h => book.Owed(h) == debt[h] && m.NetWorth(h) == cash[h] - debt[h]);
        }

        internal static void Run(Action<bool, string> check)
        {
            for (int run = 1; run <= 6; run++)
            {
                var b = Play(run);
                var arms = Enumerable.Range(2, 24);
                check(b.Markets.Length == 26 && b.Markets.Select(m => m.Book).Distinct().Count() == 26 &&
                    b.Markets.All(m => m.History.Count == 8) && arms.All(i => Ballots(b, i, run)),
                    "binding votes reflect this path's preceding receipts and opening obligations in run " + run);
                check(arms.All(i => Accounts(b, i, run)),
                    "reconcile income, capital, deliveries, grants, loans and daily wealth in run " + run);
                check(new[] { 4, 10 }.All(i => b.Uses[i].Skip(4).Select(r => r.Call)
                    .SequenceEqual(b.Uses[i + 1].Select(r => r.Call)) && b.Markets[i].Book.Journal
                    .Select(r => new { r.Kind, r.Home, r.Seller, r.Credits, r.Units, r.Aid }).SequenceEqual(
                        b.Markets[i + 1].Book.Journal.Select(r => new { r.Kind, r.Home, r.Seller, r.Credits, r.Units, r.Aid }))),
                    "identical elected and fixed paths share decisions and settle alike for two terms in run " + run);
                var a = b.Markets[4];
                var next = b.Markets[10];
                check(a.History[5].Homes[1].Loan == "wait" && a.History[6].Homes[1].Borrowed == 8 &&
                    a.History[7].Homes[3].Borrowed == 8 && a.Book.Bank == 0 &&
                    Enumerable.Range(0, 4).All(h => a.NetWorth(h) == -9 && next.Book.Repaid(h) == 9) &&
                    next.History[0].Bank == 36 && next.History[1].Sales < 4 &&
                    b.Markets[16].History[0].Homes[0].First == "wait",
                    "declined loan, final-day purchase, four fees, scarce stock and explicit cash wait in run " + run);
            }
            var bad = Play(1, true);
            var opening = bad.Markets[10].Book;
            int calls = bad.Calls.Count;
            bad.Apply(new ModelAnswer { Selection = "reserve" });
            bad.Apply(new ModelAnswer { Selection = "target" });
            check(bad.Done && bad.Failure != null && bad.Calls.Count == calls && bad.Uses[10].Count == 3 &&
                bad.Markets[10].Policy == "pending" && bad.Markets[10].Election.Votes[3] == null &&
                bad.Markets[10].Book == opening && opening.Bank == 0 && opening.Audit() &&
                Enumerable.Range(0, 4).All(h => opening.Owed(h) == 9 && opening.Cash(h) == income[h]) &&
                bad.Markets.Skip(10).All(m => m.History.Count == 0 && m.Book.Journal.Count == 0),
                "bad last vote and late reply leave inherited debt, cash, taxes and stock untouched");
        }
    }
}
