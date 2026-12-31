using System;
using System.Collections.Generic;

namespace CivicObserver
{
    internal static class WealthStudy
    {
        internal const int Paths = 6, Count = 2 + ElectionStudy.Terms * Paths;
        private static readonly string[] paths = { "reset", "save", "credit", "none", "target", "universal" };

        internal static FirmBatch Create(int run)
        {
            if (run < 1 || run > 6) throw new ArgumentOutOfRangeException("run");
            int rotation = run == 2 ? 1 : run == 3 ? 2 : 0;
            int offset = run == 4 ? 2 : 0;
            bool swap = run == 5;
            var markets = new FirmMarket[Count];
            markets[0] = new FirmMarket(1, "memory", null, rotation, offset, swap);
            markets[1] = new FirmMarket(2, "memory", markets[0], rotation, offset, swap);
            for (int i = 2; i < Count; i++)
            {
                int term = (i - 2) / Paths + 1;
                var election = new ElectionTerm(term, paths[(i - 2) % Paths]);
                var previous = term == 1 ? null : markets[i - Paths];
                markets[i] = new FirmMarket(election, previous, markets[1], rotation, offset, swap, true);
            }
            return new FirmBatch(markets);
        }
    }

    internal sealed partial class FirmMarket
    {
        internal readonly bool Wealth;
        internal bool Persistent { get { return Wealth && Election.Path != "reset"; } }
        internal bool CreditEnabled { get { return Persistent && Election.Path != "save"; } }
        private int Carried { get { return Persistent ? TermNumber - 1 : 0; } }
        private int PriorMeals { get { return Carried > 0 ? previousTerm.PriorMeals + previousTerm.Book.Eaten : 0; } }
        private int ExpectedStock { get { return Plant != null ? (Carried == 0 ? 4 : previousTerm.Book.Available) + Plant.Outside + Plant.Output
                : 32 + 32 * Carried - PriorMeals; } }
        private int ExpectedCash { get { return Work != null ? 376 : 200 + (Wealth ? 32 : 0) + 176 * Carried; } }

        // Money and claims are different. Net financial wealth deducts the
        // full contractual payoff, including the fee on a newly drawn loan.
        internal int NetWorth(int home) { return Book.Cash(home) - Book.Owed(home); }
        internal int Capital(int shop) { return Book.Till(shop) + Cost * Book.Stock(shop); }

        private void OpenBooks()
        {
            if (History.Count != 0 || Book.Journal.Count != 0)
                throw new InvalidOperationException("Term already opened");
            int[] tills = { 12, 12, 0 }, goods = { 2, 2, 28 };
            if (Plant != null)
            {
                int merchants = LiquidityStudy.Includes(Election.Path) ? 5 : 4;
                Array.Resize(ref tills, merchants);
                Array.Resize(ref goods, merchants);
            }
            var wallets = (int[])(Work == null ? endowments : OpeningWallets).Clone();
            if (Work != null) tills[0] = tills[1] = 144;
            if (Trade != null && QualityStudy.Includes(Election.Path))
            {
                for (int i = 0; i < tills.Length; i++) tills[i] = QualityStudy.Opening(i);
            }
            if (Trade != null && RefillStudy.Includes(Election.Path))
                for (int i = 0; i < 4; i++) tills[i] = RefillStudy.Opening(i);
            var due = new int[4];
            int treasury = 0, bank = 32;
            if (Carried > 0)
            {
                if (previousTerm == null || !previousTerm.Persistent || previousTerm.TermNumber != Carried ||
                    previousTerm.Election.Path != Election.Path || previousTerm.History.Count != Days ||
                    !previousTerm.Book.Audit())
                    throw new InvalidOperationException("Missing prior balance sheet");
                var old = previousTerm.Book;
                treasury = old.Treasury;
                bank = old.Bank;
                for (int home = 0; home < 4; home++)
                {
                    wallets[home] = old.Cash(home) + (Work == null ? endowments[home] : 0);
                    due[home] = old.Owed(home);
                }
                for (int shop = 0; shop < tills.Length; shop++)
                {
                    tills[shop] = old.Till(shop);
                    goods[shop] = old.Stock(shop);
                }
                // New outside supply goes to the warehouse, not directly to
                // retailers. The shops buy their opening refill after voting.
                goods[Dock] += Plant == null ? 32 : Plant.Outside;
            }
            if (tills.Length == 5)
            {
                Invoices = new InvoiceBook();
                Invoices.Allocate(tills, TermNumber, Election.Path);
                if (CreditStudy.Includes(Election.Path)) Bridge = new BridgeBook();
            }
            Book = new FoodLedger(tills, goods, wallets, treasury, bank, due, HouseholdStudy);
            if (!Book.Audit()) throw new InvalidOperationException("Invalid opening balances");
        }

        private void SettleLoans()
        {
            for (int h = 0; h < 4; h++)
                if (Book.Owed(h) != 0) Post(HouseholdStudy ?
                    Book.ResolveDebt("repay." + h, h, ProtectionAtOpening(h)) :
                    Work == null ? Book.Repay("repay." + h, h) :
                    Book.ResolveDebt("repay." + h, h));
        }

        // Ordinary cash purchases have priority. Offer a single loan only
        // for the remaining stock, after both first choices and retries.
        private IEnumerable<FirmRequest> OfferLoans(FirmDay day)
        {
            for (int k = 0; k < 4; k++)
            {
                int h = (day.Day - 1 + priorityOffset + k) % 4;
                var home = day.Homes[h];
                if ((home.First != "budget" && home.Retry != "budget") || home.Seller != "none" ||
                    Book.Owed(h) != 0 || Book.WrittenOff(h) > 0) continue;
                if (HouseholdStudy && DebtStudy.Active(TermNumber, day.Day))
                {
                    foreach (var request in HouseholdCredit(day, h)) yield return request;
                    continue;
                }
                if (Book.Bank < FoodLedger.LoanPrincipal) continue;
                var ask = Shop(day, h, false, true);
                if (ask == null) continue;
                yield return ask;
                home.Loan = Physical(ask.Pick);
                if (home.Loan == "wait") continue;
                Post(Book.Borrow("draw." + day.Day + "." + h, h));
                home.Borrowed = FoodLedger.LoanPrincipal;
                if (!Sell(day, h, home.Loan)) throw new InvalidOperationException("Missing financed stock");
            }
        }
    }
}
