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
                f.Pantry(1), f.Journal.Count };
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
                (long)f.Cash(0) + f.Cash(1) + f.Escrow + f.SellerCash == 41 &&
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

        internal static void Run(Action<bool, string> check)
        {
            Competition(check);
            Wholesale(check);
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
