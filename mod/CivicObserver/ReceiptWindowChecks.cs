using System;

namespace CivicObserver
{
    internal static class ReceiptWindowChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            var clock = new ReceiptClock(100);
            check(!clock.Accept(100, false) && !clock.Accept(99, true) && !clock.Accept(117, true),
                "reject orphan post, rollback and missed opening");
            check(clock.Accept(102, true) && !clock.Accept(102, true) && !clock.Accept(103, false) &&
                clock.Pairs == 0 && clock.Accept(102, false) && clock.Pairs == 1,
                "only a matched pair advances the count");
            check(!clock.Accept(102, true) && !clock.Accept(134, true) && !clock.Accept(103, true),
                "duplicate, skipped and off-cycle pairs are interruptions");
            bool consecutive = true;
            for (uint i = 1; i < 4096; ++i)
                consecutive &= clock.Collecting && clock.Accept(102 + 16 * i, true) && clock.Accept(102 + 16 * i, false);
            check(consecutive && clock.Pairs == 4096 && !clock.Collecting &&
                clock.Accept(65638, true) && clock.Accept(65638, false) && clock.Pairs == 4096,
                "six hours of paired readings exclude follow-up only updates");
            var entry = new Entry();
            check(entry.Count == 0 && entry.Value == null && entry.Label == "absent",
                "no resource row leaves the amount unknown");
            entry.Observe(0);
            check(entry.Count == 1 && entry.Value == 0 && entry.Label == "0",
                "one explicit zero remains measurable");
            entry.Observe(0);
            check(entry.Count == 2 && entry.Value == null && entry.Label == "duplicate",
                "even equal duplicates invalidate the amount");
            entry = new Entry();
            entry.Observe(-1234);
            check(entry.Value == -1234 && entry.Label == "-1234", "signed balance preserved");

            var w = new ReceiptWindow(100, 50);
            w.Pair(84, null, null);
            w.Pair(100, 0, 20);
            w.Pair(108, 10, 30);
            w.Pair(116, 40, 55);
            w.Pair(116, 80, 0);
            w.Pair(132, 57, 60);
            w.Pair(116, null, null);
            check(w.Pairs == 2 && !w.Done && !w.Gap && w.Net == 10 &&
                w.Inflow == 20 && w.Outflow == 10 && w.PositiveSteps == 3 && w.FirstRise == 116,
                "only consecutive transitions count, including two rises in one update");
            for (uint offset = 48; offset < 1840; offset += 16) w.Pair(100u + offset, 60, 60);
            check(w.Pairs == 114 && !w.Done, "opening post is outside the 115 follow-up pairs");
            w.Pair(1940, 60, 50);
            w.Pair(1956, 900, null);
            check(w.Pairs == ReceiptWindow.Steps && w.Done && !w.Gap && w.Net == 0 &&
                w.Inflow == 20 && w.Outflow == 20 && w.FirstRise == 116,
                "F+1840 closes the window and preserves offsetting movements");

            w = new ReceiptWindow(0, 10);
            w.Pair(32, 80, 77);
            check(w.Pairs == 1 && w.Gap && w.Net == 67 && w.Inflow == 0 && w.Outflow == 3 &&
                w.FirstRise == null && w.PositiveSteps == 0, "a skipped pair cannot explain a higher endpoint");
            w.Pair(48, 79, null);
            check(w.Net == null && w.Inflow == 2 && w.FirstRise == 48,
                "a missing post leaves the preceding transition observable");
            w.Pair(64, 100, 104);
            w.Pair(80, null, 200);
            w.Pair(1840, 300, 301);
            check(w.Done && w.Gap && w.Pairs == 5 && w.Net == 291 && w.Inflow == 7 &&
                w.Outflow == 3 && w.PositiveSteps == 3, "no movement bridges a null or a missed update");

            w = new ReceiptWindow(0, null);
            w.Pair(16, 0, 7);
            check(w.Gap && w.Net == null && w.Inflow == 7 && w.FirstRise == 16,
                "unknown opening cash allows only observed later changes");
            w = new ReceiptWindow(0, 0);
            w.Pair(16, null, 4);
            check(w.Gap && w.Net == 4 && w.Inflow == 0 && w.FirstRise == null,
                "missing pre breaks both adjacent transitions");
            w.Pair(uint.MaxValue, 5, 6);
            w.Pair(32, 4, 5);
            check(w.Done && w.Gap && w.Pairs == 1 && w.Net == null && w.Inflow == 0,
                "overshooting the horizon cannot supply a closing sample");

            w = new ReceiptWindow(0, int.MinValue);
            w.Pair(16, int.MaxValue, int.MinValue);
            check(w.Net == 0 && w.Inflow == 4294967295L && w.Outflow == 4294967295L,
                "widen before subtracting extreme balances");
            w = new ReceiptWindow(uint.MaxValue - 31, 7);
            w.Pair(uint.MaxValue - 15, 7, 8);
            w.Pair(0, 200, 300);
            check(!w.Done && !w.Gap && w.Pairs == 1 && w.Net == 1 && w.Inflow == 1,
                "no deadline overflow or movement across a frame rollback");
        }
    }
}
