using System;

namespace CivicObserver
{
    internal static class FoodShadowChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            // A and B overlap. A's first meal falls on the visit frame.
            var pair = new FoodShadow(100, 11023, 12000);
            var b = pair.Book;
            check(pair.Healthy && b.OrderCount == 2 && b.Available == 2 && b.Transit == 3 &&
                b.Cash(0) == 6 && b.Cash(1) == 6 && b.SellerCash == 6 && b.Escrow == 6 &&
                b.Pantry(0) == 3 && b.Pantry(1) == 0 && b.Unmet == 1 && b.Eaten == 0 &&
                b.Journal[2].Kind == "Eat" && b.Journal[3].Kind == "Deliver" &&
                pair.FrameAt(2) == pair.FrameAt(3) && pair.Outcome(1) == "Pending",
                "pair replay applies visit after same-frame demand");
            pair.Advance(11999, FoodShadow.Signal.Visit);
            pair.Advance(12001, FoodShadow.Signal.None);
            check(b.Escrow == 6 && b.Refunded == 0 && b.Transit == 3, "stale evidence and silence cannot settle");
            pair.Advance(12002, FoodShadow.Signal.RestrictedFailure);
            pair.Advance(12002, FoodShadow.Signal.RestrictedFailure);
            pair.Advance(12003, FoodShadow.Signal.Visit);
            pair.Advance(44768, FoodShadow.Signal.None);
            check(pair.Healthy && b.Journal.Count == 13 && pair.FrameAt(12) == 44768 &&
                b.Cash(1) == 12 && b.SellerCash == 6 && b.Refunded == 6 && b.Escrow == 0 &&
                b.Available == 5 && b.Transit == 0 && b.Eaten == 2 && b.Pantry(0) == 1 &&
                b.Pantry(1) == 0 && b.Unmet == 4 && pair.Outcome(1) == "Refunded",
                "a failed route returns stock, refunds once and cannot feed a second traveler");
            for (int i = 1; i < b.Journal.Count; i++)
                check(pair.FrameAt(i) >= pair.FrameAt(i - 1), "interleaved meal clocks run forward");

            pair = new FoodShadow(16, 18, 40000);
            b = pair.Book;
            check(b.Eaten == 3 && b.Unmet == 0 && b.Journal[6].OrderId == "B" && pair.FrameAt(5) == 32784,
                "an earlier closed trip is replayed before B");
            pair.Advance(40020, FoodShadow.Signal.Visit);
            pair.Advance(72768, FoodShadow.Signal.None);
            check(pair.Healthy && b.Eaten == 6 && b.Unmet == 0 && b.Available == 2 && b.SellerCash == 12 &&
                b.Refunded == 0 && b.Escrow == 0 && b.Journal.Count == 12, "two visits pay the seller twice");

            foreach (var reason in new[] { FoodShadow.Signal.None, FoodShadow.Signal.Unresolved })
            {
                pair = new FoodShadow(16, 18, 19);
                b = pair.Book;
                pair.Advance(20, reason);
                if (reason == FoodShadow.Signal.Unresolved) pair.Advance(21, FoodShadow.Signal.Visit);
                pair.Advance(32787, FoodShadow.Signal.None);
                pair.Advance(32788, FoodShadow.Signal.RestrictedFailure);
                check(pair.Healthy && pair.Outcome(1) == "Unresolved" && b.Escrow == 6 && b.Transit == 3 &&
                    b.Refunded == 0 && b.Cash(1) == 6 && b.Unmet == 3 && b.Journal.Count == 11,
                    "no synthetic failure or refund after interruption or timeout");
            }
        }
    }
}
