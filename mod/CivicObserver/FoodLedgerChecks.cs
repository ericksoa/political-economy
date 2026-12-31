using System;
using System.Linq;

namespace CivicObserver
{
    internal static class FoodLedgerChecks
    {
        private static int[] State(FoodLedger f)
        {
            return new[] { f.SellerCash, f.Available, f.Reserved, f.Transit, f.Escrow, f.Lost,
                f.Eaten, f.Unmet, f.Refunded, f.OrderCount, f.Cash(0), f.Pantry(0), f.Cash(1),
                f.Pantry(1), f.Journal.Count, f.Treasury, f.Taxed(0), f.Taxed(1), f.Aid(0), f.Aid(1),
                f.Bank, f.Owed(0), f.Owed(1), f.Borrowed(0), f.Borrowed(1), f.Repaid(0), f.Repaid(1),
                f.Wages(0), f.Wages(1), f.WrittenOff(0), f.WrittenOff(1), f.Till(0),
                f.Inputs, f.Dividend(0), f.Dividend(1), f.BridgePrincipal, f.BridgeDue,
                f.BridgeRepaid, f.BridgeLoss, f.Unlocked };
        }

        private static void Reject(Action<bool, string> check, FoodLedger f, Func<bool> attempt, string reason)
        {
            var before = State(f);
            check(!attempt() && before.SequenceEqual(State(f)) && f.Audit(), "reject without posting: " + reason);
        }

        // Count money in escrow once. Refunded credits and unmet demand are flows, not balances.
        private static bool Balanced(FoodLedger f, int events)
        {
            return f.Journal.Count == events && f.Audit() &&
                (long)f.Cash(0) + f.Cash(1) + f.Escrow + f.SellerCash + f.Treasury + f.Bank == 41 &&
                (long)f.Available + f.Reserved + f.Transit + f.Pantry(0) + f.Pantry(1) + f.Eaten + f.Lost == 6;
        }

        private static bool Matches(FoodLedger.Receipt r, string id, string kind, string order,
            int home, int units, int credits = 0, int loss = 0, int shortfall = 0)
        {
            return r.EventId == id && r.Kind == kind && (r.OrderId ?? "") == order && r.Home == home &&
                r.Seller == (kind == "Eat" ? -1 : 0) && r.Buyer == -1 &&
                r.Units == units && r.Credits == credits && r.Loss == loss && r.Shortfall == shortfall;
        }

        private static bool InvalidMerchants(int[] cash, int[] stock)
        {
            try { new FoodLedger(cash, stock, 9); }
            catch (ArgumentException) { return true; }
            return false;
        }

        private static void Competition(Action<bool, string> check)
        {
            var tills = new[] { 7, 3 };
            var stocks = new[] { 2, 4 };
            var f = new FoodLedger(tills, stocks, 22, 9);
            tills[0] = stocks[1] = 0;
            check(Balanced(f, 0) && f.Stock(1) == 4 && f.Till(0) == 7 && f.Held(null) == 0 &&
                f.Held("a") == 0, "opening seller balances are independent of caller arrays");
            Reject(check, f, () => f.Reserve("ra", "a", 0, 4, 5, -1), "negative seller");
            Reject(check, f, () => f.Reserve("ra", "a", 0, 4, 5, 2), "unknown seller");
            check(f.Reserve("ra", "a", 0, 4, 5, 1) && f.Stock(1) == 0 && f.Stock(0) == 2 &&
                f.Held("a") == 20 && Balanced(f, 1), "buyer takes the second seller's entire stock");
            Reject(check, f, () => f.Reserve("rb", "a", 1, 1, 4, 0), "move an existing order to another seller");
            Reject(check, f, () => f.Reserve("rb", "b", 1, 1, 4, 1), "another merchant cannot fill this order");
            check(f.Reserve("rb", "b", 1, 1, 4) && f.Stock(0) == 1 && f.Stock(1) == 0 &&
                f.Held("b") == 4 && Balanced(f, 2), "competing buyer diverts to the default seller");
            check(f.Dispatch("da", "a") && f.Deliver("pa", "a", 2) && f.Held("a") == 10 &&
                f.Till(0) == 7 && f.Till(1) == 13 && f.Fail("fa", "a", 1) && f.Lost == 1 &&
                f.Stock(0) == 1 && f.Stock(1) == 1 && f.Held("a") == 10 && Balanced(f, 5),
                "partial delivery pays the original seller and returns only the surviving remainder");
            Reject(check, f, () => f.Reserve("rc", "c", 0, 1, 3, 0), "spend pending refund at another seller");
            check(f.Refund("qa", "a") && f.Cash(0) == 12 && f.Cash(1) == 5 && f.Held("a") == 0 &&
                f.Held("b") == 4 && Balanced(f, 6), "refund follows the original payer across sellers");
            check(f.Reserve("rc", "c", 0, 1, 3, 0) && f.Dispatch("db", "b") && f.Dispatch("dc", "c") &&
                f.Deliver("pb", "b", 1) && f.Deliver("pc", "c", 1) && f.Till(0) == 14 && f.Till(1) == 13 &&
                f.Stock(0) == 0 && f.Stock(1) == 1 && f.Cash(0) == 9 && f.Pantry(0) == 3 && f.Pantry(1) == 1 &&
                f.Eat("meal", 0, 3) && f.Pantry(0) == 0 && f.Unmet == 0 && Balanced(f, 12),
                "one budget and pantry span sellers while tills and remaining stocks stay separate");
            check(f.Journal.All(r => r.Seller == (r.Kind == "Eat" ? -1 : r.OrderId == "a" ? 1 : 0)),
                "each order retains its seller through dispatch, delivery, failure and refund");

            check(InvalidMerchants(new int[0], new int[0]) && InvalidMerchants(tills, new[] { 1 }) &&
                InvalidMerchants(new[] { 3, -1 }, stocks) && InvalidMerchants(tills, new[] { 1, -1 }) &&
                InvalidMerchants(new[] { int.MaxValue, 1 }, stocks) && InvalidMerchants(tills, new[] { int.MaxValue, 1 }),
                "reject missing, mismatched, negative or overflowing merchant balances");
            f = new FoodLedger(new[] { int.MaxValue - 1, 0 }, new[] { 1, int.MaxValue - 1 }, int.MaxValue, 1);
            check(f.Reserve("r", "max", 0, 2, 1, 1) && f.Dispatch("d", "max") && f.Audit(),
                "multiple household balances can exceed the aggregate merchant limit");
            Reject(check, f, () => f.Deliver("p", "max", 2), "aggregate till overflow despite room in this till");
            check(f.Deliver("p", "max", 1) && f.Till(1) == 1 && f.SellerCash == int.MaxValue &&
                f.Held("max") == 1 && f.Audit(), "rejected delivery leaves its event and units available for retry");
        }

        private static void Wholesale(Action<bool, string> check)
        {
            var f = new FoodLedger(new[] { 2, 8 }, new[] { 6, 0 }, 22, 9);
            check(f.Reserve("ra", "a", 0, 1, 5) && f.Reserve("rb", "b", 1, 1, 4) &&
                f.Dispatch("db", "b") && Balanced(f, 3), "one reserved unit and one in transit before wholesale");
            Reject(check, f, () => f.Restock(" ", 0, 1, 1, 1), "blank wholesale event");
            Reject(check, f, () => f.Restock("db", 0, 1, 1, 1), "reuse retail event for wholesale");
            Reject(check, f, () => f.Restock("w", -1, 1, 1, 1), "negative source");
            Reject(check, f, () => f.Restock("w", 2, 1, 1, 1), "unknown source");
            Reject(check, f, () => f.Restock("w", 0, -1, 1, 1), "negative buyer");
            Reject(check, f, () => f.Restock("w", 0, 2, 1, 1), "unknown buyer");
            Reject(check, f, () => f.Restock("w", 0, 0, 1, 1), "trade with self");
            Reject(check, f, () => f.Restock("w", 0, 1, 0, 1), "zero wholesale units");
            Reject(check, f, () => f.Restock("w", 0, 1, -1, 1), "negative wholesale units");
            Reject(check, f, () => f.Restock("w", 0, 1, 1, 0), "zero wholesale price");
            Reject(check, f, () => f.Restock("w", 0, 1, 1, -1), "negative wholesale price");
            Reject(check, f, () => f.Restock("w", 0, 1, 5, 1), "take reserved or dispatched stock");
            Reject(check, f, () => f.Restock("w", 0, 1, 3, 3), "use funds beyond the buyer's till");
            check(f.Restock("w", 0, 1, 2, 2) && Balanced(f, 4) && f.Stock(0) == 2 && f.Stock(1) == 2 &&
                f.Till(0) == 6 && f.Till(1) == 4 && f.Available == 4 && f.SellerCash == 10 &&
                f.Reserved == 1 && f.Transit == 1 && f.Escrow == 9 && f.Held("a") == 5 && f.Held("b") == 4 &&
                f.OrderCount == 2 && f.Cash(0) == 17 && f.Cash(1) == 5,
                "wholesale exchanges only free units and till credits");
            var r = f.Journal[3];
            check(r.Kind == "Restock" && r.EventId == "w" && r.Seller == 0 && r.Buyer == 1 &&
                r.OrderId == null && r.Home == -1 && r.Units == 2 && r.Credits == 4 &&
                r.Loss == 0 && r.Shortfall == 0, "one wholesale receipt names both merchants and total payment");
            Reject(check, f, () => f.Restock("w", 0, 1, 2, 2), "otherwise affordable wholesale replay");
            Reject(check, f, () => f.Reserve("w", "c", 0, 2, 3, 1), "reuse wholesale event for retail");
            Reject(check, f, () => f.Restock("w2", 0, 1, 3, 1), "other merchants' free stock cannot cover a shortage");
            check(f.Restock("w2", 0, 1, 2, 2) && f.Stock(0) == 0 && f.Till(1) == 0 && Balanced(f, 5),
                "new wholesale event can exhaust free stock and buyer funds");
            check(f.Reserve("rc", "c", 0, 2, 3, 1) && f.Dispatch("dc", "c") && f.Deliver("pc", "c", 2) &&
                f.Stock(1) == 2 && f.Till(1) == 6 && f.Pantry(0) == 2 && f.Cash(0) == 11 && Balanced(f, 8),
                "the restocked shop resells at its own retail price");
            check(f.Fail("fa", "a", 0) && f.Refund("qa", "a") && f.Deliver("pb", "b", 1) &&
                f.Stock(0) == 1 && f.Till(0) == 14 && f.Cash(0) == 16 && f.Pantry(1) == 1 &&
                f.Escrow == 0 && Balanced(f, 11), "returns and in-flight sales still settle at the original shop");

            f = new FoodLedger(new[] { 0, int.MaxValue }, new[] { int.MaxValue, 0 }, 0, 0);
            Reject(check, f, () => f.Restock("w", 0, 1, 3, 1431655766), "wholesale cost wrapping to two credits");
            check(f.Restock("w", 0, 1, int.MaxValue, 1) && f.Audit() &&
                f.Restock("back", 1, 0, int.MaxValue, 1) && f.Audit() &&
                f.Stock(0) == int.MaxValue && f.Till(1) == int.MaxValue,
                "whole merchant balances can move in both directions at the integer limit");
        }

        private static void PublicPayments(Action<bool, string> check)
        {
            var f = new FoodLedger(new[] { 7, 3 }, new[] { 3, 3 }, 22, 9);
            check(f.Treasury == 0 && f.Reserve("r", "old", 1, 2, 4) && f.Dispatch("d", "old") &&
                f.Reserve("b", "block", 0, 1, 3) && Balanced(f, 3), "start with stock reserved and in transit");
            Reject(check, f, () => f.Levy(null, 0, 5), "missing tax event");
            Reject(check, f, () => f.Levy("d", 0, 5), "reuse dispatch event for tax");
            Reject(check, f, () => f.Levy("t", -1, 5), "negative taxpayer");
            Reject(check, f, () => f.Levy("t", 2, 5), "unknown taxpayer");
            Reject(check, f, () => f.Levy("t", 0, 0), "zero levy");
            Reject(check, f, () => f.Levy("t", 0, -1), "negative levy");
            Reject(check, f, () => f.Levy("t", 1, 2), "tax escrowed cash");
            Reject(check, f, () => f.SponsoredSale("s", "a", 1, 5, 1, 4), "empty treasury");
            check(f.Levy("t", 0, 5) && f.Levy("u", 0, 2) && f.Cash(0) == 12 && f.Taxed(0) == 7 &&
                f.Taxed(1) == 0 && f.Treasury == 7 && Balanced(f, 5), "levies accumulate from free cash only");
            var tax = f.Journal[3];
            check(tax.Kind == "Levy" && tax.EventId == "t" && tax.OrderId == null && tax.Home == 0 &&
                tax.Seller == -1 && tax.Buyer == -1 && tax.Units == 0 && tax.Credits == 5 &&
                tax.HouseholdPaid == 5 && tax.Aid == 0, "levy identifies the payer without inventing a sale");
            Reject(check, f, () => f.Levy("t", 0, 5), "repeated levy");
            Reject(check, f, () => f.SponsoredSale("t", "a", 1, 5, 1, 4), "reuse levy for sale");
            Reject(check, f, () => f.SponsoredSale(" ", "a", 1, 5, 1, 4), "blank sale event");
            Reject(check, f, () => f.SponsoredSale("s", null, 1, 5, 1, 4), "missing sale order");
            Reject(check, f, () => f.SponsoredSale("s", "old", 1, 5, 1, 4), "reuse pending order");
            Reject(check, f, () => f.SponsoredSale("s", "a", 2, 5, 1, 4), "unknown beneficiary");
            Reject(check, f, () => f.SponsoredSale("s", "a", 1, 5, -1, 4), "unknown shop");
            Reject(check, f, () => f.SponsoredSale("s", "a", 1, 5, 0, 4), "claim reserved or dispatched food");
            Reject(check, f, () => f.SponsoredSale("s", "a", 1, 0, 1, 0), "zero price");
            Reject(check, f, () => f.SponsoredSale("s", "a", 1, -1, 1, 0), "negative price");
            Reject(check, f, () => f.SponsoredSale("s", "a", 0, 5, 1, -1), "negative aid");
            Reject(check, f, () => f.SponsoredSale("s", "a", 1, 5, 1, 6), "aid above price");
            Reject(check, f, () => f.SponsoredSale("s", "a", 1, 9, 1, 8), "insufficient treasury");
            Reject(check, f, () => f.SponsoredSale("s", "a", 1, 5, 1, 3), "insufficient household contribution");
            check(f.SponsoredSale("s", "a", 1, 5, 1, 4) && f.Cash(1) == 0 && f.Aid(1) == 4 &&
                f.Treasury == 3 && f.Till(1) == 8 && f.Stock(1) == 2 && f.Pantry(1) == 1 &&
                f.OrderCount == 3 && f.Held("a") == 0 && f.Escrow == 11 && Balanced(f, 6),
                "one immediate handoff pays the full price without touching existing escrow");
            var sale = f.Journal[5];
            check(sale.Kind == "SponsoredSale" && sale.EventId == "s" && sale.OrderId == "a" && sale.Home == 1 &&
                sale.Seller == 1 && sale.Buyer == -1 && sale.Units == 1 && sale.Credits == 5 &&
                sale.HouseholdPaid == 1 && sale.Aid == 4, "one receipt separates household and public payment");
            Reject(check, f, () => f.SponsoredSale("s", "next", 0, 2, 1, 1), "repeat sale event");
            Reject(check, f, () => f.SponsoredSale("next", "a", 0, 2, 1, 1), "repeat sale order");
            Reject(check, f, () => f.Levy("s", 0, 1), "reuse sale event for tax");
            Reject(check, f, () => f.Reserve("next", "a", 0, 1, 1, 1), "reserve a settled order");
            Reject(check, f, () => f.Dispatch("next", "a"), "dispatch immediate sale");
            Reject(check, f, () => f.Deliver("next", "a", 1), "redeliver immediate sale");
            Reject(check, f, () => f.Fail("next", "a", 0), "fail immediate sale");
            Reject(check, f, () => f.Refund("next", "a"), "refund immediate sale");
            check(f.SponsoredSale("next", "full", 1, 3, 1, 3) && f.Treasury == 0 &&
                f.Journal[6].HouseholdPaid == 0 && f.Aid(1) == 7 && f.Pantry(1) == 2 && Balanced(f, 7),
                "fully funded sale to a cashless household exhausts the treasury");
            Reject(check, f, () => f.SponsoredSale("last", "c", 0, 2, 1, 1), "reuse spent subsidy");
            check(f.SponsoredSale("last", "c", 0, 2, 1, 0) && f.Journal[7].HouseholdPaid == 2 &&
                f.Cash(0) == 10 && f.Aid(0) == 0 && f.Available == 0 && f.Till(1) == 13 && Balanced(f, 8),
                "ordinary immediate payment can take the last unit without public funds");
            Reject(check, f, () => f.SponsoredSale("extra", "x", 0, 1, 1, 0), "exhausted inventory");
            check(f.Fail("fail", "old", 1) && f.Refund("refund", "old") && f.Cash(1) == 8 &&
                f.Dispatch("send", "block") && f.Deliver("pay", "block", 1) && f.Escrow == 0 &&
                f.Journal[11].HouseholdPaid == 0 && f.Till(0) == 10 && f.Stock(0) == 1 && f.Lost == 1 &&
                f.Eat("a0", 0, 3) && f.Eat("a1", 1, 3) && f.Eaten == 4 && f.Unmet == 2 && Balanced(f, 14),
                "legacy refunds and deliveries reconcile alongside three immediate meals");

            f = new FoodLedger(new[] { int.MaxValue - 1, 0 }, new[] { 0, 2 }, int.MaxValue, 2);
            check(f.Levy("t", 0, int.MaxValue) && f.Audit(), "treasury can reach its limit");
            Reject(check, f, () => f.Levy("u", 1, 1), "treasury overflow");
            Reject(check, f, () => f.SponsoredSale("s", "a", 1, 2, 1, 1), "full price exceeds aggregate till capacity");
            check(f.SponsoredSale("s", "a", 1, 1, 1, 1) && f.SellerCash == int.MaxValue &&
                f.Levy("u", 1, 1) && f.Treasury == int.MaxValue && f.Taxed(1) == 1 && f.Aid(1) == 1 &&
                f.Audit(), "credits collected across households can exceed the treasury's peak balance");
        }

        private static bool InvalidOpening(int treasury, int bank, int[] debt)
        {
            try { new FoodLedger(new[] { 0 }, new[] { 1 }, new[] { 0, 0 }, treasury, bank, debt); }
            catch (ArgumentException) { return true; }
            return false;
        }

        private static bool InvalidVariableDebt(int amount)
        {
            try { new FoodLedger(new[] { 0 }, new[] { 0 }, new[] { 0 }, 0, 0, new[] { amount }, true); }
            catch (ArgumentOutOfRangeException) { return true; }
            return false;
        }

        private static void VariableCredit(Action<bool, string> check)
        {
            var till = new[] { 10 };
            var stock = new[] { 6 };
            var wallets = new[] { 6, 9 };
            var f = new FoodLedger(till, stock, wallets, 0, 16, new[] { 0, 9 });
            check(InvalidVariableDebt(-1) && InvalidVariableDebt(10) && InvalidOpening(0, 16, new[] { 1, 0 }),
                "variable claims range from zero through nine only on opted-in books");
            Reject(check, f, () => f.Borrow("draw", 0, 8, 1), "variable loan API on fixed books");
            Reject(check, f, () => f.ResolveDebt("pay", 1, 0), "variable repayment API on fixed books");
            Reject(check, f, () => f.ResolveDebt("pay", 1, 8), "protect cash on fixed books");
            for (int amount = 1; amount <= 8; amount++)
                for (int fee = 0; fee <= 1; fee++)
                {
                    f = new FoodLedger(till, stock, wallets, 0, 16, new[] { 0, 0 }, true);
                    check(f.Borrow("draw", 0, amount, fee) && f.Bank == 16-amount && f.Cash(0) == 6+amount &&
                        f.Borrowed(0) == amount && f.Owed(0) == amount+fee && f.Journal[0].Fee == fee &&
                        f.Journal[0].Credits == amount && Balanced(f, 1), "only principal moves on each loan size");
                    f = new FoodLedger(till, stock, new[] { f.Cash(0), 9 }, 0, f.Bank, new[] { f.Owed(0), 0 }, true);
                    check(f.ResolveDebt("pay", 0) && f.Repaid(0) == amount+fee && f.Bank == 16+fee &&
                        f.Owed(0) == 0 && f.Cash(0) == 6-fee && Balanced(f, 1), "unprotected collection of each claim size");
                }

            f = new FoodLedger(till, stock, wallets, 0, 16, new[] { 0, 0 }, true);
            Reject(check, f, () => f.Borrow("draw", 0, 0, 1), "fee without principal");
            Reject(check, f, () => f.Borrow("draw", 0, 9, 0), "principal above eight");
            Reject(check, f, () => f.Borrow("draw", 0, 4, -1), "negative loan fee");
            Reject(check, f, () => f.Borrow("draw", 0, 4, 2), "excess loan fee");
            check(f.Borrow("draw", 0, 3, 1) && Balanced(f, 1), "retry valid advance after rejected offers");
            Reject(check, f, () => f.Borrow("draw", 1, 1, 0), "same event for another borrower");
            Reject(check, f, () => f.Borrow("twice", 0, 1, 0), "second variable advance");
            Reject(check, f, () => f.Borrow("fixed", 0), "second advance via fixed method");
            Reject(check, f, () => f.ResolveDebt("early", 0, 8), "prepay a new variable advance");
            var copy = f.Journal.ToArray();
            copy[0] = new FoodLedger.Receipt("draw", null, "Borrow", 0, 0, 3, 0, 0, -1, -1, fee: 0);
            check(!f.Audit(copy), "removing a fee changes the claim despite unchanged cash");
            copy[0] = new FoodLedger.Receipt("draw", null, "Borrow", 0, 0, 4, 0, 0, -1, -1, fee: 0);
            check(!f.Audit(copy), "turning a fee into principal changes cash despite unchanged claim");

            f = new FoodLedger(till, stock, new[] { 2, 13 }, 0, 16, new[] { 4, 3 }, true);
            Reject(check, f, () => f.ResolveDebt("due", 0, -1), "negative protection");
            Reject(check, f, () => f.ResolveDebt("due", 0, 7), "invalid protection level");
            check(f.PayWage("w", 0, 0, 9) && f.ResolveDebt("due", 0, 8) && f.Cash(0) == 8 &&
                f.Repaid(0) == 3 && f.WrittenOff(0) == 1 && f.Owed(0) == 0 && f.Bank == 19 &&
                f.Journal[1].ProtectedCash == 8 && f.Journal[1].Shortfall == 1 && Balanced(f, 2),
                "post-wage wallet pays three of four and protects the last eight");
            Reject(check, f, () => f.Borrow("renew", 0, 1, 0), "fee-only default bars variable renewal");
            Reject(check, f, () => f.Borrow("renew", 0), "fee-only default bars fixed renewal");
            Reject(check, f, () => f.ResolveDebt("again", 0, 0), "second collection after protected default");
            check(f.ResolveDebt("full", 1, 8) && f.Cash(1) == 10 && f.WrittenOff(1) == 0 &&
                f.Borrow("renew", 1) && f.Borrowed(1) == 8 && f.Owed(1) == 9 && Balanced(f, 4),
                "full protected repayment permits a standard eight-plus-one loan");
            copy = f.Journal.ToArray();
            copy[2] = new FoodLedger.Receipt("full", null, "Repay", 1, 0, 3, 0, 0, -1);
            check(!f.Audit(copy), "detect forged protection even when full repayment would be identical");
            copy[2] = f.Journal[2];
            copy[1] = new FoodLedger.Receipt("due", null, "Default", 0, 0, 2, 0, 2, -1, -1, protectedCash: 8);
            check(!f.Audit(copy) && f.Audit(), "reject optional undercollection from available wages");

            f = new FoodLedger(till, stock, wallets, 0, 16, new[] { 1, 2 }, true);
            check(f.ResolveDebt("zero", 0, 8) && f.Cash(0) == 6 && f.Repaid(0) == 0 && f.WrittenOff(0) == 1 &&
                f.ResolveDebt("two", 1, 0) && f.Cash(1) == 7 && Balanced(f, 2), "protection never tops up a wallet");
            Reject(check, f, () => f.Borrow("renew", 0, 5, 0), "zero recovery bars another loan");
            f = new FoodLedger(till, stock, new[] { int.MaxValue, 0 }, 0, 1, new[] { 0, 0 }, true);
            Reject(check, f, () => f.Borrow("limit", 0, 1, 0), "variable loan overflows wallet");
            Reject(check, f, () => f.Borrow("limit", 1, 2, 0), "bank cannot cover the full principal");
            check(f.Borrow("limit", 1, 1, 1) && f.Bank == 0 && f.Owed(1) == 2 && f.Audit(),
                "bank needs funding for principal only");
        }

        private static void Credit(Action<bool, string> check)
        {
            var debt = new[] { 0, 0 };
            check(InvalidOpening(-1, 8, debt) && InvalidOpening(0, -1, debt) &&
                InvalidOpening(0, 8, null) && InvalidOpening(0, 8, new[] { 9 }) &&
                InvalidOpening(0, 8, new[] { 0, 8 }) && InvalidOpening(0, 8, new[] { -9, 0 }),
                "require funded opening balances and one zero or full claim per home");
            var f = new FoodLedger(new[] { 1 }, new[] { 6 }, new[] { 12, 9 }, 3, 16, debt);
            debt[0] = 9;
            check(Balanced(f, 0) && f.Owed(0) == 0 && f.Bank == 16 && f.Treasury == 3 &&
                f.Taxed(0) == 0 && f.Aid(0) == 0, "opening balances are independent of current flows and caller edits");
            Reject(check, f, () => f.Borrow(null, 0), "missing loan event");
            Reject(check, f, () => f.Borrow("loan", -1), "unknown borrower");
            Reject(check, f, () => f.Repay("pay", 2), "unknown repayer");
            Reject(check, f, () => f.Repay("pay", 0), "no debt");
            check(f.Borrow("loan", 0) && f.Bank == 8 && f.Cash(0) == 20 && f.Owed(0) == 9 &&
                f.Borrowed(0) == 8 && f.Repaid(0) == 0 && Balanced(f, 1),
                "bank funds principal while the fee only increases the claim");
            var loan = f.Journal[0];
            check(loan.Kind == "Borrow" && loan.Home == 0 && loan.Credits == 8 && loan.HouseholdPaid == 0 &&
                loan.Seller == -1 && loan.Buyer == -1 && loan.OrderId == null && loan.Units == 0,
                "loan receipt has no sale or household payment");
            Reject(check, f, () => f.Borrow("loan", 1), "reuse loan event for another home");
            Reject(check, f, () => f.Levy("loan", 0, 1), "reuse loan event for tax");
            Reject(check, f, () => f.Borrow("again", 0), "second loan despite sufficient bank cash");
            Reject(check, f, () => f.Repay("pay", 0), "prepay a new loan");
            check(f.Levy("tax", 0, 1) && f.SponsoredSale("sale", "a", 0, 7, 0, 4) && f.Eat("meal", 0, 1) &&
                f.Cash(0) == 16 && f.Taxed(0) == 1 && f.Aid(0) == 4 && f.Treasury == 0 && Balanced(f, 4),
                "opening treasury and new taxes fund a sale alongside borrowed cash");

            // Carry all cash and outstanding claims into a fresh six-ration term.
            f = new FoodLedger(new[] { f.Till(0) }, new[] { 6 }, new[] { f.Cash(0), f.Cash(1) },
                f.Treasury, f.Bank, new[] { f.Owed(0), f.Owed(1) });
            check(Balanced(f, 0) && f.Owed(0) == 9 && f.Owed(1) == 0 && f.Borrowed(0) == 0 &&
                f.Repaid(0) == 0 && f.Taxed(0) == 0 && f.Aid(0) == 0, "only balances carry into a fresh term");
            Reject(check, f, () => f.Borrow("again", 0), "borrow against an unsettled claim");
            Reject(check, f, () => f.Repay(" ", 0), "blank repayment event");
            check(f.Borrow("other", 1) && f.Bank == 0 && Balanced(f, 1), "another home can exhaust bank cash");
            Reject(check, f, () => f.Repay("other", 0), "reuse borrowing event for repayment");
            check(f.Repay("pay", 0) && f.Bank == 9 && f.Cash(0) == 7 && f.Repaid(0) == 9 &&
                f.Owed(0) == 0 && Balanced(f, 2), "full repayment clears the opening claim");
            var payment = f.Journal[1];
            check(payment.Kind == "Repay" && payment.Home == 0 && payment.Credits == 9 &&
                payment.HouseholdPaid == 9 && payment.Seller == -1 && payment.Buyer == -1 &&
                payment.OrderId == null && payment.Units == 0, "repayment debits only the borrower");
            Reject(check, f, () => f.Borrow("pay", 0), "reuse repayment event for borrowing");
            check(f.Borrow("again", 0) && f.Bank == 1 && f.Cash(0) == 15 && f.Owed(0) == 9 &&
                f.Repaid(0) == 9 && f.Borrowed(0) == 8 && Balanced(f, 3),
                "settled cash can finance a fresh loan with one fee left in the bank");
            Reject(check, f, () => f.Repay("twice", 0), "settle the same opening claim twice after renewal");

            var shared = new[] { 9, 0 };
            f = new FoodLedger(new[] { 0 }, new[] { 1 }, shared, 0, 7, shared);
            shared[0] = 0;
            Reject(check, f, () => f.Borrow("short", 1), "outstanding claims cannot fund advances");
            check(f.Reserve("hold", "b", 0, 1, 1) && f.Owed(0) == 9 && f.Cash(0) == 8 && f.Audit(),
                "debt and wallet stay independent even with aliased opening arrays");
            Reject(check, f, () => f.Repay("pay", 0), "partial repayment or spending escrow");
            check(f.Fail("fail", "b", 0) && f.Refund("refund", "b") && f.Repay("pay", 0) &&
                f.Cash(0) == 0 && f.Bank == 16 && f.Owed(0) == 0 && f.Audit(),
                "retry succeeds when the full balance becomes available");

            f = new FoodLedger(new[] { 0 }, new[] { 1 }, new[] { int.MaxValue, 9 }, 0,
                int.MaxValue - 1, new[] { 0, 9 });
            Reject(check, f, () => f.Borrow("loan", 0), "wallet overflow");
            Reject(check, f, () => f.Repay("pay", 1), "bank overflow");
            check(f.Reserve("hold", "c", 0, 1, 8) && f.Borrow("loan", 0) && f.Fail("fail", "c", 0) &&
                f.Repay("pay", 1) && f.Bank == int.MaxValue && f.Cash(0) == int.MaxValue && f.Audit(),
                "bank and wallet may both reach their limits");
            Reject(check, f, () => f.Refund("refund", "c"), "loan filled the wallet before refund");
            check(f.Levy("tax", 0, 8) && f.Refund("refund", "c") && f.Levy("more", 0, int.MaxValue - 8) &&
                f.SponsoredSale("aid", "d", 1, 1, 0, 1) && f.Cash(0) == 8 && f.Audit(),
                "refund can retry once the wallet has room");
            Reject(check, f, () => f.Levy("extra", 0, 1), "cumulative tax overflow after borrowing");
        }

        private static void PayrollAndInvestment(Action<bool, string> check)
        {
            var f = new FoodLedger(new[] { 10, 0 }, new[] { 6, 0 }, 22, 9);
            Reject(check, f, () => f.PayWage(null, 0, 1, 3), "missing wage event");
            Reject(check, f, () => f.PayWage("w", -1, 1, 3), "unknown employer");
            Reject(check, f, () => f.PayWage("w", 0, 2, 3), "unknown worker household");
            Reject(check, f, () => f.PayWage("w", 0, 1, 0), "zero wage");
            Reject(check, f, () => f.PayWage("w", 1, 1, 3), "wage from another employer's till");
            check(f.PayWage("w", 0, 1, 3) && f.Till(0) == 7 && f.Cash(1) == 12 && f.Wages(1) == 3 &&
                f.Wages(0) == 0 && Balanced(f, 1), "wage transfers cash to one household");
            var wage = f.Journal[0];
            check(wage.Kind == "Wage" && wage.Home == 1 && wage.Seller == 0 && wage.Buyer == -1 &&
                wage.Credits == 3 && wage.HouseholdPaid == 0 && wage.Units == 0, "wage identifies payer and recipient");
            Reject(check, f, () => f.PayWage("w", 0, 1, 3), "replay wage");
            Reject(check, f, () => f.BuyMachine("w", 0, 1, 3), "reuse wage event for investment");
            Reject(check, f, () => f.BuyMachine("m", 0, 0, 3), "buy from self");
            Reject(check, f, () => f.BuyMachine("m", 0, 2, 3), "missing vendor");
            Reject(check, f, () => f.BuyMachine("m", 0, 1, -1), "negative purchase price");
            Reject(check, f, () => f.BuyMachine("m", 0, 1, 8), "reuse payroll funds");
            check(f.BuyMachine("m", 0, 1, 3) && f.Till(0) == 4 && f.Till(1) == 3 && f.SellerCash == 7 &&
                f.OrderCount == 0 && f.Stock(0) == 6 && f.Stock(1) == 0 && Balanced(f, 2),
                "investment transfers credits between tills without moving food");
            var machine = f.Journal[1];
            check(machine.Kind == "Machine" && machine.Home == -1 && machine.Seller == 1 && machine.Buyer == 0 &&
                machine.Credits == 3 && machine.HouseholdPaid == 0 && machine.Units == 0, "vendor receives machine payment");
            Reject(check, f, () => f.BuyMachine("m", 0, 1, 3), "replay purchase");
            Reject(check, f, () => f.PayWage("v", 0, 1, 5), "reuse investment funds for payroll");
            check(f.PayWage("v", 1, 1, 3) && f.Wages(1) == 6 && f.Cash(1) == 15 && Balanced(f, 3),
                "vendor can pay wages from investment proceeds");
            Reject(check, f, () => f.BuyMachine("next", 0, 1, 5), "spend future sale proceeds");
            check(f.SponsoredSale("sale", "a", 1, 5, 0, 0) && f.BuyMachine("next", 0, 1, 5) &&
                f.Till(0) == 4 && f.Till(1) == 5 && f.Cash(1) == 10 && Balanced(f, 5),
                "sale funded by wages permits a new purchase");

            f = new FoodLedger(new[] { int.MaxValue, 0 }, new[] { 1, 0 }, 0, int.MaxValue);
            Reject(check, f, () => f.PayWage("w", 0, 1, 1), "wage overflows wallet");
            check(f.BuyMachine("m", 0, 1, int.MaxValue) && f.PayWage("w", 1, 0, int.MaxValue) &&
                f.SponsoredSale("sale", "a", 0, 1, 0, 0) && f.Wages(0) == int.MaxValue && f.Audit(),
                "full till can fund investment and payroll up to the integer limit");
            Reject(check, f, () => f.PayWage("again", 0, 0, 1), "cumulative wage overflow with wallet room");

            f = new FoodLedger(new[] { 0 }, new[] { 2 }, new[] { 0, 0 }, int.MaxValue, 0, new[] { 0, 0 });
            check(f.SponsoredSale("sale", "a", 0, int.MaxValue, 0, int.MaxValue) &&
                f.PayWage("w", 0, 1, 1) && f.Levy("tax", 1, 1) && f.Audit(),
                "payroll frees till capacity and funds a new subsidy");
            Reject(check, f, () => f.SponsoredSale("more", "b", 0, 1, 0, 1), "cumulative aid overflow after payroll");
        }

        private static void Warehouse(Action<bool, string> check)
        {
            var f = new FoodLedger(new[] { 6, 0, 10, 0 }, new[] { 0, 0, 0, 1 }, 16, 9);
            Reject(check, f, () => f.BuyInputs("a", 2, 2, 1), "self-supply");
            Reject(check, f, () => f.BuyInputs("a", 2, 4, 1), "unknown supplier");
            Reject(check, f, () => f.BuyInputs("a", 2, 3, 0), "empty input order");
            Reject(check, f, () => f.BuyInputs("a", 2, 3, 11), "unfunded input order");
            check(f.BuyInputs("a", 2, 3, 2) && f.BuyInputs("b", 2, 3, 3) && f.Inputs == 5 &&
                f.Stock(2) == 5 && f.Stock(3) == 1 && f.Till(2) == 5 && f.Till(3) == 5 && Balanced(f, 2),
                "external inputs add five prepared units without taking supplier stock");
            Reject(check, f, () => f.BuyInputs("a", 2, 3, 2), "input replay");
            Reject(check, f, () => f.PayDividend("a", 2, 0, 1), "reuse input event for dividend");
            Reject(check, f, () => f.PayDividend("d", 2, 0, 6), "dividend from expected future sales");
            Reject(check, f, () => f.PayDividend("d", 2, 0, -1), "negative dividend");
            check(f.Restock("ship", 2, 0, 2, 3) && f.PayWage("w", 2, 0, 2) && f.PayDividend("d", 2, 0, 3) &&
                f.PayDividend("other", 2, 1, 1) && f.Till(2) == 5 && f.Wages(0) == 2 && f.Dividend(0) == 3 &&
                f.Cash(0) == 21 && f.Wages(1) == 0 && f.Dividend(1) == 1 && f.Cash(1) == 10 && Balanced(f, 6),
                "the warehouse can pay workers and nonworking owners from wholesale receipts");
            Reject(check, f, () => f.PayDividend("again", 3, 0, 1), "second dividend even from a different merchant");
            check(f.SponsoredSale("sale", "order", 0, 4, 0, 0) && f.Eat("eat", 0, 1) && f.Available == 5 &&
                f.Eaten == 1 && Balanced(f, 8), "input units reconcile through sale and consumption");

            var copy = f.Journal.ToArray();
            check(copy[0].Kind == "Inputs" && copy[0].Seller == 3 && copy[0].Buyer == 2 &&
                copy[0].Credits == 2 && copy[0].Units == 2 && copy[4].Kind == "Dividend" && copy[4].Home == 0 &&
                copy[4].Seller == 2 && copy[4].Credits == 3 && copy[4].HouseholdPaid == 0 && f.Audit(copy),
                "input and dividend receipts replay independently");
            copy[0] = new FoodLedger.Receipt("a", null, "Inputs", -1, 2, 1, 0, 0, 3, 2);
            copy[1] = new FoodLedger.Receipt("b", null, "Inputs", -1, 3, 4, 0, 0, 3, 2);
            check(!f.Audit(copy), "reject offsetting forged input prices even with unchanged total cost");
            copy = f.Journal.ToArray();
            copy[0] = f.Journal[2];
            copy[2] = f.Journal[0];
            check(!f.Audit(copy), "later purchases cannot supply an earlier shipment");
            copy = f.Journal.ToArray();
            copy[5] = new FoodLedger.Receipt("other", null, "Dividend", 0, 0, 1, 0, 0, 2);
            check(!f.Audit(copy) && f.Audit(), "reject a redirected second payout without mutating the journal");

            f = new FoodLedger(new[] { int.MaxValue, 0 }, new[] { 0, 1 }, int.MaxValue, 1);
            Reject(check, f, () => f.PayDividend("d", 0, 0, 1), "overflowing dividend wallet");
            check(f.BuyInputs("a", 0, 1, int.MaxValue - 1) && f.Reserve("hold", "x", 0, 1, 1) &&
                f.Audit(), "open reservation at the aggregate unit limit");
            Reject(check, f, () => f.BuyInputs("b", 0, 1, 1), "input overflow hidden by reserved stock");
            check(f.Fail("fail", "x", 0) && f.Refund("refund", "x") && f.Available == int.MaxValue &&
                f.Audit(), "return of reserved food still fits after a refused purchase");
        }

        private static void Processing(Action<bool, string> check)
        {
            var f = new FoodLedger(new[] { 24, 0, 96, 0 }, new[] { 0, 0, 0, 1 }, 0, 0);
            check(f.PayWage("shop", 0, 0, 16), "retail hiring precedes the first warehouse wage");
            Reject(check, f, () => f.PayOperatingFee("fee", 2, 3, 8), "another merchant's hire");
            check(f.PayWage("hire", 2, 1, 16), "warehouse hires a worker");
            Reject(check, f, () => f.PayOperatingFee("fee", 2, 3, 7), "incorrect operating fee");
            Reject(check, f, () => f.PayOperatingFee("hire", 2, 3, 8), "reuse payroll event");
            check(f.PayOperatingFee("fee", 2, 3, 8) && f.Till(2) == 72 && f.Till(3) == 8 &&
                f.Available == 1 && f.Inputs == 0 && f.Audit(), "one fee after hiring moves cash alone");
            Reject(check, f, () => f.PayOperatingFee("more", 2, 3, 8), "second operating fee");
            Reject(check, f, () => f.PayOperatingFee("more", 0, 3, 8), "second fee under another payer");
            Reject(check, f, () => f.ProcessBatch("fee", 2, 3, 8, 8), "reuse fee as processing");
            Reject(check, f, () => f.ProcessBatch("a", 2, 2, 8, 8), "self-funded inputs");
            Reject(check, f, () => f.ProcessBatch("a", 2, 3, 16, 32), "unsupported cost and yield pairing");
            Reject(check, f, () => f.ProcessBatch("a", 2, 3, 7, 8), "unsupported batch output");
            check(f.ProcessBatch("a", 2, 3, 8, 8) && f.ProcessBatch("b", 2, 3, 8, 32) &&
                f.ProcessBatch("c", 2, 3, 16, 8) && f.Till(2) == 24 && f.Till(3) == 56 && f.SellerCash == 88 &&
                f.Stock(2) == 32 && f.Stock(3) == 1 && f.Inputs == 32 && f.Available == 33 && f.Audit(),
                "three batches cost 48 and add exactly 32 finished units");
            Reject(check, f, () => f.ProcessBatch("c", 2, 3, 16, 8), "duplicate batch");
            Reject(check, f, () => f.ProcessBatch("d", 2, 3, 8, 32), "insufficient processing cash");

            var copy = f.Journal.ToArray();
            check(copy[2].Kind == "OperatingFee" && copy[2].Units == 0 && copy[2].Credits == 8 &&
                copy[5].Kind == "Batch" && copy[5].Buyer == 2 && copy[5].Seller == 3 &&
                copy[5].Units == 16 && copy[5].Credits == 8 && f.Audit(copy), "batch and fee receipts replay");
            copy[1] = f.Journal[2];
            copy[2] = f.Journal[1];
            check(!f.Audit(copy), "future hiring cannot justify an earlier fee");
            copy = f.Journal.ToArray();
            copy[2] = new FoodLedger.Receipt("fee", null, "Machine", -1, 0, 8, 0, 0, 3, 2);
            check(!f.Audit(copy), "reject a fee disguised as capital spending");
            copy[2] = f.Journal[2];
            copy[3] = new FoodLedger.Receipt("a", null, "Inputs", -1, 8, 8, 0, 0, 3, 2);
            check(!f.Audit(copy), "reject substituting a one-for-one input purchase for a batch");
            copy[3] = new FoodLedger.Receipt("a", null, "Batch", -1, 8, 16, 0, 0, 3, 2);
            copy[4] = new FoodLedger.Receipt("b", null, "Batch", -1, 8, 24, 0, 0, 3, 2);
            check(!f.Audit(copy) && f.Audit(), "reject offsetting batch prices with unchanged totals");

            f = new FoodLedger(new[] { 8, 0 }, new[] { 0, int.MaxValue - 8 }, 0, 0);
            Reject(check, f, () => f.ProcessBatch("cap", 0, 1, 16, 8), "output exceeds remaining unit capacity");
            check(f.ProcessBatch("cap", 0, 1, 8, 8) && f.Available == int.MaxValue && f.Audit(),
                "rejected batch leaves the cash and event available for a smaller yield");
        }

        private static void Invoices(Action<bool, string> check)
        {
            var f = new FoodLedger(new[] { 10, 0, 0 }, new[] { 3, 1, 2 }, 22, 9);
            Reject(check, f, () => f.PayInvoice(" ", 0, 2, 4), "blank invoice event");
            Reject(check, f, () => f.PayInvoice("early", -1, 2, 4), "invalid debtor");
            Reject(check, f, () => f.PayInvoice("early", 0, 3, 4), "invalid creditor");
            Reject(check, f, () => f.PayInvoice("early", 0, 0, 4), "self payment");
            Reject(check, f, () => f.PayInvoice("early", 0, 2, 0), "zero installment");
            Reject(check, f, () => f.PayInvoice("early", 0, 2, -4), "negative installment");
            check(f.PayInvoice("early", 0, 2, 4) && f.Till(0) == 6 && f.Till(2) == 4 &&
                f.Stock(0) == 3 && f.Stock(2) == 2 && f.OrderCount == 0 && f.SellerCash == 10 &&
                f.Cash(0) == 22 && Balanced(f, 1), "invoice transfers only merchant cash");
            Reject(check, f, () => f.PayInvoice("early", 0, 2, 4), "duplicate invoice installment");
            Reject(check, f, () => f.PayInvoice("due", 0, 2, 7), "collect before sales fund the installment");
            check(f.SponsoredSale("cash", "a", 0, 6, 0, 0) && f.PayInvoice("due", 0, 2, 7) &&
                f.PayInvoice("late", 0, 2, 5) && f.Till(0) == 0 && f.Till(2) == 16 &&
                f.Stock(0) == 2 && f.Stock(2) == 2 && Balanced(f, 4), "only realized receipts fund later payments");
            var copy = f.Journal.ToArray();
            check(copy[0].Kind == "Invoice" && copy[0].Buyer == 0 && copy[0].Seller == 2 &&
                copy[0].Credits == 4 && copy[0].HouseholdPaid == 0 && copy[0].Units == 0 &&
                copy[0].OrderId == null && copy[0].Home == -1 && f.Audit(copy), "invoice receipt identifies both tills");
            copy[0] = new FoodLedger.Receipt("early", null, "Machine", -1, 0, 4, 0, 0, 2, 0);
            check(!f.Audit(copy), "capital spending cannot replace an invoice payment");
            copy[0] = new FoodLedger.Receipt("early", null, "Invoice", -1, 1, 4, 0, 0, 2, 0);
            check(!f.Audit(copy), "invoice with fabricated goods");
            copy[0] = new FoodLedger.Receipt("early", null, "Invoice", -1, 0, 3, 0, 0, 2, 0);
            copy[2] = new FoodLedger.Receipt("due", null, "Invoice", -1, 0, 8, 0, 0, 2, 0);
            check(!f.Audit(copy) && f.Audit(), "shift between installments despite unchanged closing balances");
        }

        private static void Bridge(Action<bool, string> check)
        {
            var tills = new[] { 4, 1, 0, 0, 6 };
            var goods = new[] { 2, 2, 2, 0, 0 };
            var f = new FoodLedger(tills, goods, new[] { 8, 6 }, 0, 16, new[] { 0, 0 });
            check(f.BridgePrincipal == 0 && f.BridgeDue == 0 && f.BridgeRepaid == 0 &&
                f.BridgeLoss == 0 && Balanced(f, 0), "opening books contain no bridge claim");
            Reject(check, f, () => f.ResolveBridge("due", 0), "collect before funding");
            Reject(check, f, () => f.FundBridge(null, 0, 2, 8), "missing bridge event");
            Reject(check, f, () => f.FundBridge("loan", 4, 2, 8), "borrow against the reserve");
            Reject(check, f, () => f.FundBridge("loan", 0, 0, 8), "bridge paid to the borrower");
            Reject(check, f, () => f.FundBridge("loan", 0, 3, 8), "divert bridge to the supplier");
            Reject(check, f, () => f.FundBridge("loan", 0, 2, 0), "empty bridge principal");
            Reject(check, f, () => f.FundBridge("loan", 0, 2, 17), "partial bank funding");
            check(f.FundBridge("loan", 0, 2, 8) && f.BridgePrincipal == 8 && f.BridgeDue == 9 &&
                f.Bank == 8 && f.SellerCash == 19 && f.Till(0) == 4 && f.Till(2) == 8 &&
                f.Stock(0) == 2 && f.Stock(2) == 2 && f.OrderCount == 0 && Balanced(f, 1),
                "only principal goes directly from bank to warehouse, without a shipment");
            Reject(check, f, () => f.FundBridge("second", 1, 2, 8), "second borrower in the same term");
            Reject(check, f, () => f.ResolveBridge("loan", 0), "reuse disbursement event for collection");
            Reject(check, f, () => f.ResolveBridge("due", 1), "collect from the wrong retailer");
            check(f.Borrow("home", 1) && f.Bank == 0 && f.SponsoredSale("sale", "a", 0, 7, 0, 0) &&
                f.ResolveBridge("due", 0) && f.Bank == 9 && f.SellerCash == 17 && f.Till(0) == 2 &&
                f.Till(2) == 8 && f.BridgeRepaid == 9 && f.BridgeLoss == 0 && f.BridgeDue == 0 &&
                f.Owed(1) == 9 && f.Owed(0) == 0 && Balanced(f, 4),
                "a sale funds full collection without canceling a household's debt to the same bank");
            Reject(check, f, () => f.ResolveBridge("again", 0), "double collection");
            Reject(check, f, () => f.FundBridge("new", 0, 2, 8), "renew a settled bridge");

            f = new FoodLedger(tills, goods, new[] { 8, 6 }, 0, 16, new[] { 0, 0 });
            check(f.FundBridge("fund", 0, 2, 16) && f.ResolveBridge("end", 0) && f.Bank == 4 &&
                f.Till(0) == 0 && f.Till(2) == 16 && f.Till(4) == 6 && f.BridgeRepaid == 4 &&
                f.BridgeLoss == 13 && f.BridgeDue == 0 && Balanced(f, 2),
                "write off the shortfall without touching restricted cash or warehouse receipts");
            Reject(check, f, () => f.Borrow("home", 0), "lend a written-off bridge claim");
            var copy = f.Journal.ToArray();
            check(copy[0].Kind == "BridgeFund" && copy[0].Buyer == 0 && copy[0].Seller == 2 &&
                copy[0].Credits == 16 && copy[1].Kind == "BridgeResolve" && copy[1].Credits == 4 &&
                copy[1].Shortfall == 13 && copy.All(r => r.HouseholdPaid == 0 && r.Units == 0) && f.Audit(copy),
                "separate receipts distinguish cash collection and claim cancellation");
            copy[0] = new FoodLedger.Receipt("fund", null, "BridgeFund", -1, 0, 16, 0, 0, 2, 1);
            check(!f.Audit(copy), "different borrower on otherwise identical disbursement");
            copy[0] = f.Journal[0];
            copy[1] = new FoodLedger.Receipt("end", null, "BridgeResolve", -1, 0, 4, 0, 12, 2, 0);
            check(!f.Audit(copy) && f.Audit(), "altered loss with unchanged cash");

            f = new FoodLedger(new[] { 0, 0, 0 }, new[] { 0, 0, 0 }, new[] { 0, 0 }, 0, 49, new[] { 0, 0 });
            Reject(check, f, () => f.FundBridge("fund", 1, 2, 49), "exceed bridge cap despite bank cash");
            check(f.FundBridge("fund", 1, 2, 48) && f.ResolveBridge("due", 1) && f.Bank == 1 &&
                f.BridgeRepaid == 0 && f.BridgeLoss == 49 && f.BridgeDue == 0 && f.Audit(),
                "zero recovery closes the maximum bridge without creating bank funds");
            Reject(check, f, () => f.ResolveBridge("late", 1), "collect again after a total write-off");

            f = new FoodLedger(new[] { int.MaxValue-1, 0, 0 }, new[] { 0, 0, 0 }, new[] { 0, 0 },
                0, int.MaxValue, new[] { 0, 0 });
            Reject(check, f, () => f.FundBridge("fund", 0, 2, 2), "aggregate merchant cash overflow");
            check(f.FundBridge("fund", 0, 2, 1) && f.SellerCash == int.MaxValue && f.Audit(),
                "minimum bridge fits the last credit of merchant capacity");
            Reject(check, f, () => f.ResolveBridge("due", 0), "fee overflows bank");
            check(f.Borrow("home", 0) && f.ResolveBridge("due", 0) && f.Bank == int.MaxValue-7 &&
                f.BridgeRepaid == 2 && f.Audit(), "collection retries after bank capacity becomes available");
        }

        private static void Savings(Action<bool, string> check)
        {
            var tills = new[] { 4, 1, 0, 0, 6 };
            var goods = new[] { 2, 2, 2, 0, 0 };
            var early = new FoodLedger(tills, goods, new[] { 8, 6 }, 0, 16, new[] { 0, 0 });
            var late = new FoodLedger(tills, goods, new[] { 8, 6 }, 0, 16, new[] { 0, 0 });
            check(early.FundBridge("fund", 0, 2, 8) && late.FundBridge("fund", 0, 2, 8) &&
                Balanced(early, 1) && Balanced(late, 1), "same funded bridge before both collection sequences");
            Reject(check, early, () => early.ReleaseSavings(" "), "empty release ID");
            Reject(check, early, () => early.ReleaseSavings("fund"), "reuse bridge ID for savings");
            check(early.ResolveBridge("due", 0) && early.ReleaseSavings("unlock") &&
                early.BridgeRepaid == 4 && early.BridgeLoss == 5 && early.Bank == 12 &&
                early.Unlocked == 6 && early.Till(0) == 6 && early.Till(4) == 0 && Balanced(early, 3),
                "collection before release leaves all savings with North");
            check(late.ReleaseSavings("unlock") && late.Till(0) == 10 && late.Unlocked == 6 &&
                late.Till(4) == 0 && late.SellerCash == 19 && Balanced(late, 2) &&
                late.ResolveBridge("due", 0) && late.BridgeRepaid == 9 && late.BridgeLoss == 0 &&
                late.Bank == 17 && late.Till(0) == 1 && Balanced(late, 3),
                "collection after release recovers the full claim without creating cash");
            var copy = late.Journal.ToArray();
            check(copy[1].Kind == "ReleaseSavings" && copy[1].Buyer == 4 && copy[1].Seller == 0 &&
                copy[1].Units == 0 && copy[1].Credits == 6 && copy[1].HouseholdPaid == 0 && late.Audit(copy),
                "release receipt moves only cash from reserve to North");
            copy[1] = new FoodLedger.Receipt("unlock", null, "Machine", -1, 0, 6, 0, 0, 0, 4);
            check(!late.Audit(copy), "reject release disguised as an identical machine payment");
            copy[1] = new FoodLedger.Receipt("unlock", null, "ReleaseSavings", -1, 0, -1, 0, 0, 0, 4);
            check(!late.Audit(copy), "reject negative savings release");
            copy[1] = late.Journal[2];
            copy[2] = late.Journal[1];
            check(!late.Audit(copy) && late.Audit(), "reject collection moved ahead of the actual release");
            check(early.PayInvoice("refill", 0, 4, 1) && Balanced(early, 4), "replenish the reserve after release");
            Reject(check, early, () => early.ReleaseSavings("unlock"), "duplicate release event");
            Reject(check, early, () => early.ReleaseSavings("again"), "second release under another ID");

            var absent = new FoodLedger(1, 0, 0, 0);
            Reject(check, absent, () => absent.ReleaseSavings("x"), "missing reserve account");
            var empty = new FoodLedger(new int[5], goods, 0, 0);
            Reject(check, empty, () => empty.ReleaseSavings("x"), "empty reserve");
            check(InvalidMerchants(new[] { 1, 0, 0, 0, -1 }, goods) &&
                InvalidMerchants(new[] { 1, 0, 0, 0, int.MaxValue }, goods), "reject negative or overflowing reserves");
            var limit = new FoodLedger(new[] { 1, 0, 0, 0, int.MaxValue-1 }, goods, 0, 0);
            check(limit.ReleaseSavings("x") && limit.Till(0) == int.MaxValue && limit.Till(4) == 0 &&
                limit.SellerCash == int.MaxValue && limit.Audit(), "release exactly up to the aggregate till limit");
        }

        private static void Maturity(Action<bool, string> check)
        {
            var f = new FoodLedger(new[] { 13 }, new[] { 6 }, new[] { 12, 0 }, 0, 16, new[] { 9, 9 });
            check(f.Reserve("hold", "a", 0, 1, 8) && Balanced(f, 1), "escrow leaves only four credits collectible");
            Reject(check, f, () => f.ResolveDebt("hold", 0), "reuse reservation for recovery");
            Reject(check, f, () => f.Repay("partial", 0), "voluntary repayment still requires full cash");
            check(f.ResolveDebt("partial", 0) && f.Cash(0) == 0 && f.Repaid(0) == 4 && f.WrittenOff(0) == 5 &&
                f.Bank == 20 && f.Owed(0) == 0 && f.Escrow == 8 && Balanced(f, 2), "recover free cash and cancel the residual claim");
            var partial = f.Journal[1];
            check(partial.Kind == "Default" && partial.Home == 0 && partial.Seller == -1 && partial.Buyer == -1 &&
                partial.Credits == 4 && partial.HouseholdPaid == 4 && partial.Shortfall == 5 &&
                partial.Loss == 0 && f.Unmet == 0, "write-off is separate from cash recovery and food loss");
            Reject(check, f, () => f.ResolveDebt("partial", 1), "reuse recovery for another home");
            Reject(check, f, () => f.ResolveDebt("again", 0), "recover the residual twice");
            Reject(check, f, () => f.Borrow("loan", 0), "renew after partial default");
            check(f.ResolveDebt("zero", 1) && f.Bank == 20 && f.Repaid(1) == 0 && f.WrittenOff(1) == 9 &&
                f.Owed(1) == 0 && f.Journal[2].Kind == "Default" && f.Journal[2].Credits == 0 &&
                f.Journal[2].Shortfall == 9 && Balanced(f, 3), "zero recovery closes the claim without creating cash");
            check(f.Fail("fail", "a", 0) && f.Refund("refund", "a") && f.PayWage("late", 0, 1, 9) &&
                f.Cash(0) == 8 && f.Cash(1) == 9 && Balanced(f, 6), "later refunds and wages stay with households");
            Reject(check, f, () => f.ResolveDebt("again", 1), "collect zero recovery again after wages");
            Reject(check, f, () => f.Repay("pay", 1), "repay a canceled claim");
            Reject(check, f, () => f.Borrow("loan", 1), "renew after total default");

            f = new FoodLedger(new[] { 13 }, new[] { 6 }, new[] { 12, 0 }, 0, 16, new[] { 9, 0 });
            Reject(check, f, () => f.ResolveDebt("full", 1), "no inherited claim");
            check(f.ResolveDebt("full", 0) && f.Repaid(0) == 9 && f.WrittenOff(0) == 0 && f.Owed(0) == 0 &&
                f.Cash(0) == 3 && f.Bank == 25 && f.Journal[0].Kind == "Repay" && Balanced(f, 1),
                "full recovery leaves surplus cash and records an ordinary repayment");
            check(f.Borrow("renew", 0) && f.Borrow("new", 1) && Balanced(f, 3), "only full recovery permits renewal");
            Reject(check, f, () => f.ResolveDebt("early", 0), "resolve renewed loan this term");
            Reject(check, f, () => f.ResolveDebt("early", 1), "resolve first loan this term");

            f = new FoodLedger(new[] { 0 }, new[] { 0 }, new[] { 5, 0 }, 0, int.MaxValue - 1, new[] { 9, 0 });
            Reject(check, f, () => f.ResolveDebt("due", 0), "bank cannot accept the entire recovery");
            check(f.Borrow("loan", 1) && f.ResolveDebt("due", 0) && f.Bank == int.MaxValue - 4 &&
                f.Repaid(0) == 5 && f.WrittenOff(0) == 4 && f.Audit(), "retry after bank capacity is available");
        }

        internal static void Run(Action<bool, string> check)
        {
            Competition(check);
            Wholesale(check);
            PublicPayments(check);
            Credit(check);
            VariableCredit(check);
            PayrollAndInvestment(check);
            Warehouse(check);
            Processing(check);
            Invoices(check);
            Bridge(check);
            Savings(check);
            Maturity(check);
            var f = new FoodLedger(10, 6, 22, 9);
            check(Balanced(f, 0) && f.Reserve("ra", "a", 0, 4, 5) && Balanced(f, 1) &&
                f.Available == 2 && f.Reserved == 4 && f.Cash(0) == 2 && f.Cash(1) == 9 &&
                f.Escrow == 20 && f.SellerCash == 10, "only the buyer funds escrow before delivery");
            Reject(check, f, () => f.Reserve("ra", "a", 0, 4, 5), "reservation replay");
            Reject(check, f, () => f.Reserve("rb", "a", 1, 1, 1), "reassign open order");
            Reject(check, f, () => f.Reserve("rb", "b", 1, 3, 3), "competing buyer exceeds free stock");
            Reject(check, f, () => f.Reserve("rb", "b", 1, 2, 5), "second buyer lacks cash");
            check(f.Reserve("rb", "b", 1, 2, 4) && Balanced(f, 2) && f.Available == 0 &&
                f.Reserved == 6 && f.Escrow == 28 && f.Cash(1) == 1 && f.OrderCount == 2,
                "a corrected request may commit exactly the remaining stock");
            Reject(check, f, () => f.Deliver("pa", "a", 2), "receipt before dispatch");
            Reject(check, f, () => f.Fail("fa", "a", 1), "loss while reserved");
            Reject(check, f, () => f.Dispatch("rb", "a"), "event ID reused across orders and actions");
            check(f.Dispatch("da", "a") && Balanced(f, 3) && f.Transit == 4 && f.Reserved == 2 &&
                f.Eat("early", 0, 2) && Balanced(f, 4) && f.Unmet == 2 && f.Eaten == 0 &&
                f.Pantry(0) == 0, "food in transit cannot meet current demand");
            Reject(check, f, () => f.Dispatch("again", "a"), "second dispatch");
            check(f.Dispatch("db", "b") && Balanced(f, 5) && f.Transit == 6 &&
                f.Deliver("pa", "a", 2) && Balanced(f, 6) && f.SellerCash == 20 && f.Escrow == 18 &&
                f.Pantry(0) == 2 && f.Pantry(1) == 0, "only delivered units settle at the first buyer's price");
            Reject(check, f, () => f.Deliver("pa", "a", 2), "partial delivery replay");
            Reject(check, f, () => f.Deliver("extra", "a", 3), "delivery from another order's stock");
            Reject(check, f, () => f.Refund("refund", "a"), "refund before failure");
            Reject(check, f, () => f.Fail("fa", "a", 3), "loss exceeds order remainder");
            check(f.Fail("fa", "a", 1) && Balanced(f, 7) && f.Lost == 1 && f.Available == 1 &&
                f.Transit == 2 && f.Escrow == 18 && f.Refunded == 0 && f.Cash(0) == 2,
                "one unit lost, one returned, and both await a refund");
            Reject(check, f, () => f.Deliver("late", "a", 1), "delivery after failure");
            check(f.Refund("refund", "a") && Balanced(f, 8) && f.Cash(0) == 12 && f.Cash(1) == 1 &&
                f.Escrow == 8 && f.Refunded == 10 && f.SellerCash == 20, "refund only the failed balance to its payer");
            Reject(check, f, () => f.Refund("refund", "a"), "refund replay");
            Reject(check, f, () => f.Refund("more", "a"), "second refund with new ID");
            Reject(check, f, () => f.Reserve("new", "a", 0, 1, 1), "reuse closed order");
            check(f.Deliver("pb", "b", 2) && Balanced(f, 9) && f.SellerCash == 28 && f.Escrow == 0 &&
                f.Pantry(1) == 2 && f.Eat("meal", 1, 3) && Balanced(f, 10) && f.Pantry(0) == 2 &&
                f.Pantry(1) == 0 && f.Eaten == 2 && f.Unmet == 3, "second buyer eats only its own delivery");
            Reject(check, f, () => f.Eat("meal", 1, 3), "repeat demand");
            Reject(check, f, () => f.Fail("late", "b", 0), "failure after settlement");

            var j = f.Journal;
            bool blocked = false;
            try { j[0] = j[1]; }
            catch (NotSupportedException) { blocked = true; }
            check(blocked && j.IsReadOnly && Matches(j[0], "ra", "Reserve", "a", 0, 4, 20) &&
                Matches(j[1], "rb", "Reserve", "b", 1, 2, 8) && Matches(j[2], "da", "Dispatch", "a", 0, 4) &&
                Matches(j[3], "early", "Eat", "", 0, 0, 0, 0, 2) && Matches(j[4], "db", "Dispatch", "b", 1, 2) &&
                Matches(j[5], "pa", "Deliver", "a", 0, 2, 10) && Matches(j[6], "fa", "Fail", "a", 0, 2, 0, 1) &&
                Matches(j[7], "refund", "Refund", "a", 0, 0, 10) && Matches(j[8], "pb", "Deliver", "b", 1, 2, 8) &&
                Matches(j[9], "meal", "Eat", "", 1, 2, 0, 0, 1), "read-only journal preserves each accepted flow in order");

            f = new FoodLedger(int.MaxValue, 3, int.MaxValue, 1);
            Reject(check, f, () => f.Reserve("r", "c", 2, 1, 1), "unknown home");
            Reject(check, f, () => f.Reserve("r", "c", 0, 0, 5), "empty order");
            Reject(check, f, () => f.Reserve("r", "c", 0, 2, -1), "negative price");
            Reject(check, f, () => f.Reserve("r", "c", 0, 3, 1431655766), "cost wrapping to two credits");
            check(f.Reserve("r", "c", 0, 1, int.MaxValue) && f.Dispatch("d", "c") && f.Audit(),
                "a single payment can reach the escrow limit");
            Reject(check, f, () => f.Reserve("s", "d", 1, 1, 1), "escrow overflow");
            Reject(check, f, () => f.Deliver("p", "c", 0), "empty delivery");
            Reject(check, f, () => f.Deliver("p", "c", 1), "seller overflow");
            Reject(check, f, () => f.Fail("f", "c", -1), "negative loss");
            check(f.Fail("f", "c", 0) && f.Refund("q", "c") && f.Refunded == int.MaxValue &&
                f.Available == 3 && f.Reserve("s", "d", 1, 1, 1) && f.Fail("g", "d", 0) &&
                f.Available == 3 && f.Escrow == 1 && f.Audit(), "failed deliveries and cancellations return stock");
            Reject(check, f, () => f.Refund("t", "d"), "cumulative refunds overflow");
            Reject(check, f, () => f.Eat("e", 0, -1), "negative demand");
            check(f.Eat("e", 0, int.MaxValue) && f.Unmet == int.MaxValue, "largest unmet demand");
            Reject(check, f, () => f.Eat("u", 1, 1), "cumulative shortfall overflow");
        }
    }
}
