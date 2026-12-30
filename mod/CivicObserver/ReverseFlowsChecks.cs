using System;

namespace CivicObserver
{
    internal static class ReverseFlowsChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            var f = new ReverseFlows(10, 20, 80, 120, 7);
            f.Sample(10, 80, 120, 7);
            f.Sample(11, 80, 120, 7);
            f.Sample(11, 100, 120, 7);
            f.Sample(11, 100, 120, 7);
            f.Sample(11, 100, 100, 7);
            check(f.Samples == 3 && f.HomeIn == 20 && f.HomeMatches == 1 &&
                f.Full == 0 && f.Partial == 0 && f.First == null && f.FullFrame == null,
                "equal income and a separate target loss never form a pair, even in one frame");
            f.Sample(12, 101, 98, 7);
            f.Sample(13, 122, 77, 7);
            check(f.HomeIn == 42 && f.HomeMatches == 1 && f.First == null &&
                f.Full == 0 && f.Partial == 0, "unequal changes and excess returns are excluded");

            f = new ReverseFlows(0, 20, 80, 120, 7);
            f.Sample(0, 80, 120, 8);
            f.Sample(0, 85, 115, 10);
            f.Sample(0, 85, 115, 10);
            f.Sample(1, 105, 95, 7);
            f.Sample(1, 105, 95, 7);
            f.Sample(2, 125, 75, 7);
            f.Sample(3, 80, 120, 7);
            check(f.First == 0 && f.FirstAmount == 5 && f.FirstHomeBefore == 80 &&
                f.FirstHomeAfter == 85 && f.FirstTargetBefore == 120 && f.FirstTargetAfter == 115 &&
                f.StockChange == 2, "the first partial pair retains its immediate stock and cash endpoints");
            check(f.Samples == 5 && f.Gaps == 0 && f.Missing == 0 && f.HomeIn == 45 &&
                f.HomeMatches == 2 && f.Partial == 1 && f.Full == 2 && f.FullFrame == 1,
                "net-zero endpoints preserve separate movements, each counted once");

            f = new ReverseFlows(30, 20, 80, 120, 7);
            f.Sample(31, null, 120, 7);
            f.Sample(31, null, 120, 7);
            f.Sample(32, 100, 100, 7);
            f.Sample(33, 100, null, 7);
            f.Sample(34, 120, 80, null);
            check(f.Missing == 4 && f.Samples == 4 && f.HomeIn == 20 && f.HomeMatches == 1 &&
                f.First == null, "unknown cash blocks both adjacent pairs but preserves known household gains");
            f.Sample(35, 140, 60, 8);
            check(f.First == 35 && f.FullFrame == 35 && f.StockChange == null && f.Missing == 4,
                "cash evidence resumes without inventing a missing stock endpoint");

            f = new ReverseFlows(50, 20, 80, 120, 7);
            f.Sample(52, 100, 100, 7);
            f.Sample(52, 100, 100, 7);
            f.Sample(40, 120, 80, 7);
            check(f.Gaps == 2 && f.Samples == 2 && f.HomeIn == 0 && f.First == null,
                "no movement across a missed frame or a clock rollback");
            f.Sample(41, 140, 60, 7);
            check(f.Full == 1 && f.First == 41 && f.StockChange == 0,
                "a fresh adjacent pair can show an explicit zero stock change");

            f = new ReverseFlows(uint.MaxValue - 1, 4294967295L, int.MinValue, int.MaxValue, int.MaxValue);
            f.Sample(uint.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
            f.Sample(0, int.MinValue, int.MaxValue, int.MaxValue);
            check(f.Gaps == 1 && f.HomeIn == 4294967295L && f.FirstAmount == 4294967295L &&
                f.StockChange == -4294967295L && f.FullFrame == uint.MaxValue && f.Full == 1,
                "widen signed levels before subtraction and treat frame wrap as a gap");
        }
    }
}
