using System;

namespace CivicObserver
{
    internal static class SupplyLedgerChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            var s = new SupplyLedger(40, 10, 110, 512, null, null);
            check(s.Gain == 100 && s.Closing == 110 && s.Rises == 0 && s.Falls == 0 &&
                s.Clean && !s.ItemSeen && s.Items.Contains("never measured") && s.MarkBalance == null,
                "the checkout gain is separate from subsequent flows and an unavailable item count");
            s.Sample(41, 109, 512, null, false);
            s.Sample(41, 109, 512, 0, false);
            check(s.ItemSeen && s.LatestItem == 0 && s.Items.Contains("? -> ? -> 0"),
                "a measured zero is distinct from a missing row");
            s.Sample(41, 107, 512, null, true);
            s.Mark(41);
            s.Sample(41, 106, 512, null, false);
            s.Sample(41, 103, 768, null, true);
            s.Sample(41, 103, 768, null, false);
            s.Sample(41, 103, 768, null, true);
            s.Sample(42, 103, 768, null, false);
            s.Sample(42, 100, 769, null, true);
            s.Mark(42);
            check(s.MarkFrame == 41 && s.MarkBalance == 107 && s.ItemSeen && s.LatestItem == null &&
                s.PostCount == 2 && s.PostFalls == 6 && s.PostMatches == 1 && s.Detail(2) == null,
                "first outcome fixes the boundary even within one frame and item history survives a missing row");
            var d = s.Detail(0);
            check(d != null && d.Frame == 41 && d.Before == 106 && d.After == 103 &&
                d.DailyBefore == 512 && d.DailyAfter == 768 && d.RateMatch &&
                s.Detail(1).Frame == 42 && !s.Detail(1).RateMatch,
                "exact post-rate comparison preserves both daily readings and rejects 769/256 for a fall of three");
            s.Sample(43, 100, 769, null, false);
            s.Sample(43, 98, 512, null, true);
            s.Sample(44, 98, 512, null, false);
            s.Sample(44, 97, 0, null, true);
            check(s.Falls == 13 && s.BehaviorFalls == 11 && s.OtherFalls == 2 && s.BehaviorCount == 5 &&
                s.RateMatches == 3 && s.PostFalls == 9 && s.PostCount == 4 && s.PostMatches == 2 &&
                s.Detail(2).Frame == 43 && s.Detail(3) == null && s.Drop(2).Contains("100 -> 98") &&
                s.Closing == s.Credited + s.Rises - s.Falls && s.Untracked == 0 && s.Clean,
                "only actual bracket decreases enter the first three details, later decreases still count");

            s = new SupplyLedger(0, 5, 15, 256, 0, 1);
            s.Mark(0);
            s.Sample(0, 17, 256, 1, false);
            s.Sample(0, 7, 256, 1, false);
            check(!s.Clean && s.Rises == 2 && s.OtherFalls == 10 && s.LargeDrop && !s.Rollback &&
                s.PostCount == 0 && s.ItemBefore == 0 && s.ItemAfter == 1,
                "one fall equal to the gain is flagged even when the balance remains above opening");
            s.Sample(1, 5, 256, 0, false);
            s.Sample(1, 15, 256, 1, false);
            check(s.Rollback && s.Rises == 12 && s.Falls == 12 && !s.Clean && s.Closing == 15,
                "a return to opening remains visible even if the final movement masks it");
            s = new SupplyLedger(0, 5, 15, 256, 0, null);
            s.Sample(1, 9, 256, null, false);
            s.Sample(2, 4, 256, null, false);
            check(!s.LargeDrop && s.Rollback && !s.Clean && s.ItemSeen && s.LatestItem == null,
                "gradual depletion past opening differs from a single large fall");
            s = new SupplyLedger(0, 1, 2, 0, null, 0);
            s.Sample(0, 3, 0, null, false);
            check(!s.Clean && s.ItemSeen && s.Rises == 1, "even one later unit added breaks the clean pool trace");
            s = new SupplyLedger(0, 1, 1, 0, null, null);
            check(!s.Clean && !s.LargeDrop && !s.Rollback, "no credited gain to compare against");

            s = new SupplyLedger(10, 0, 100, 256, null, null);
            s.Sample(12, 85, 256, null, false);
            s.Mark(12);
            s.Sample(12, 84, 256, null, true);
            s.Gap();
            s.Sample(12, 94, 256, null, false);
            s.Sample(13, 93, 256, null, true);
            check(s.Gaps == 3 && !s.Clean && s.PostFalls == 1 && s.Rises == 0 && s.Falls == 1 &&
                s.Untracked == -6 && s.Closing == 93,
                "no movement across skipped frames, missing reads or cross-frame brackets");
            s = new SupplyLedger(uint.MaxValue, int.MinValue, int.MaxValue, 0, null, null);
            s.Sample(uint.MaxValue, int.MinValue, 0, null, false);
            s.Sample(0, int.MaxValue, 0, null, false);
            check(s.Gain == 4294967295L && s.Falls == s.Gain && s.LargeDrop &&
                s.Gaps == 1 && s.Rises == 0 && s.Untracked == 4294967295L,
                "widen signed differences and never pair levels across a clock wrap");

            s = new SupplyLedger(200, 1, 40000, 0, null, null);
            for (uint i = 1; i <= 32768; i++) s.Sample(200 + i, 40000 - (int)i, 0, null, false);
            s.Sample(32968, 7000, 0, null, false);
            check(s.At30 == 34538 && s.At60 == 29077 && s.At120 == 18154 && s.At180 == 7232 &&
                s.Closing == 7000 && s.Clean && s.Gaps == 0 && s.History.Contains("7232"),
                "first reading at each exact checkout offset is retained even with a second reading in that frame");
            s = new SupplyLedger(200, 0, 10, 0, null, null);
            s.Sample(5663, 1, 0, null, false);
            s.Mark(5664);
            check(s.At30 == null && s.MarkBalance == null && !s.Clean,
                "a late landmark and a mark without a current reading cannot borrow stale levels");
        }
    }
}
