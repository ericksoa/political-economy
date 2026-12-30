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
                r.Units == units && r.Credits == credits && r.Loss == loss && r.Shortfall == shortfall;
        }

        internal static void Run(Action<bool, string> check)
        {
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
