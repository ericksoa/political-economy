namespace CivicObserver
{
    // The pool is a household balance. A drop inside a processor bracket
    // identifies neither the item used nor the cause of the change.
    internal sealed class SupplyLedger
    {
        internal sealed class Decline
        {
            internal readonly uint Frame;
            internal readonly int Before, After, DailyBefore, DailyAfter;
            internal readonly bool RateMatch;

            internal Decline(uint frame, int before, int after, int dailyBefore, int dailyAfter, bool match)
            {
                Frame = frame;
                Before = before;
                After = after;
                DailyBefore = dailyBefore;
                DailyAfter = dailyAfter;
                RateMatch = match;
            }
        }

        private readonly Decline[] first = new Decline[3];
        private uint previous;
        private bool interrupted;
        internal readonly uint Paid;
        internal readonly int Opening, Credited, InitialDaily;
        internal readonly int? ItemBefore, ItemAfter;
        internal int Closing { get; private set; }
        internal int Daily { get; private set; }
        internal int? LatestItem { get; private set; }
        internal bool ItemSeen { get; private set; }
        internal uint? MarkFrame { get; private set; }
        internal int? MarkBalance { get; private set; }
        internal int? At30 { get; private set; }
        internal int? At60 { get; private set; }
        internal int? At120 { get; private set; }
        internal int? At180 { get; private set; }

        internal long Gain { get { return (long)Credited - Opening; } }
        internal long Rises { get; private set; }
        internal long Falls { get; private set; }
        internal long BehaviorFalls { get; private set; }
        internal long OtherFalls { get { return Falls - BehaviorFalls; } }
        internal long Untracked { get { return Closing - (long)Credited - Rises + Falls; } }
        internal int BehaviorCount { get; private set; }
        internal int RateMatches { get; private set; }
        internal long PostFalls { get; private set; }
        internal int PostCount { get; private set; }
        internal int PostMatches { get; private set; }
        internal int Gaps { get; private set; }
        internal bool LargeDrop { get; private set; }
        // A return to the opening level can also result from many small steps.
        internal bool Rollback { get; private set; }
        internal bool Clean
        {
            get { return Gain > 0 && Gaps == 0 && Rises == 0 && !LargeDrop && !Rollback; }
        }

        internal SupplyLedger(uint paid, int opening, int credited, int daily, int? itemBefore, int? itemAfter)
        {
            Paid = previous = paid;
            Opening = opening;
            Credited = Closing = credited;
            InitialDaily = Daily = daily;
            ItemBefore = itemBefore;
            ItemAfter = LatestItem = itemAfter;
            ItemSeen = itemBefore.HasValue || itemAfter.HasValue;
        }

        internal void Gap()
        {
            if (!interrupted) Gaps++;
            interrupted = true;
        }

        internal void Mark(uint frame)
        {
            if (MarkFrame.HasValue) return;
            MarkFrame = frame;
            if (frame != previous || interrupted) Gap();
            else MarkBalance = Closing;
        }

        internal void Sample(uint frame, int balance, int daily, int? item, bool behaviorStep)
        {
            // The caller confirms the pre/post pair. Multiple readings in a
            // single frame, including identical pre-reads, retain call order.
            if (frame < previous || frame - previous > 1 || (behaviorStep && frame != previous)) Gap();
            if (!interrupted)
            {
                long delta = (long)balance - Closing;
                if (delta > 0) Rises += delta;
                if (delta < 0)
                {
                    Falls -= delta;
                    if (Gain > 0 && -delta >= Gain) LargeDrop = true;
                    if (behaviorStep) RecordFall(frame, balance, daily, -delta);
                }
            }
            if (Gain > 0 && balance <= Opening) Rollback = true;
            interrupted = false;
            previous = frame;
            Closing = balance;
            Daily = daily;
            LatestItem = item;
            if (item.HasValue) ItemSeen = true;
            // First reading at the exact frame. A skipped landmark stays unknown.
            if (frame < Paid) return;
            switch (frame - Paid)
            {
                case 5462: if (!At30.HasValue) At30 = balance; break;
                case 10923: if (!At60.HasValue) At60 = balance; break;
                case 21846: if (!At120.HasValue) At120 = balance; break;
                case 32768: if (!At180.HasValue) At180 = balance; break;
            }
        }

        private void RecordFall(uint frame, int balance, int daily, long amount)
        {
            // Exact agreement with the post reading at 256 nominal updates/day.
            // Integer division would incorrectly accept a fractional mismatch.
            bool match = amount * 256 == daily;
            BehaviorCount++;
            BehaviorFalls += amount;
            if (match) RateMatches++;
            if (!MarkFrame.HasValue) return;
            if (PostCount < first.Length)
                first[PostCount] = new Decline(frame, Closing, balance, Daily, daily, match);
            PostCount++;
            PostFalls += amount;
            if (match) PostMatches++;
        }

        internal Decline Detail(int index)
        {
            return index >= 0 && index < first.Length ? first[index] : null;
        }

        internal string Drop(int index)
        {
            var d = Detail(index);
            if (d == null) return "No such drop observed";
            return "F" + d.Frame + "  " + d.Before + " -> " + d.After +
                " / daily " + d.DailyBefore + " -> " + d.DailyAfter +
                (d.RateMatch ? " / fits" : " / differs");
        }

        private static string Level(int? value) { return value.HasValue ? value.ToString() : "?"; }

        internal string Pool { get { return Opening + " -> " + Credited + " -> " + Closing +
            " / later +" + Rises + " -" + Falls; } }
        internal string Brackets { get { return "Down " + BehaviorFalls + " in " + BehaviorCount +
            " / rate fits " + RateMatches + " / other down " + OtherFalls; } }
        internal string Outcome { get { return MarkFrame.HasValue ? "F" + MarkFrame + " at " + Level(MarkBalance) +
            " / down " + PostFalls + " in " + PostCount + " / rate fits " + PostMatches : "No outcome marked"; } }
        internal string History { get { return "+30m " + Level(At30) + " / 60m " + Level(At60) +
            " / 120m " + Level(At120) + " / 180m " + Level(At180); } }
        internal string Items { get { return Level(ItemBefore) + " -> " + Level(ItemAfter) +
            " -> " + Level(LatestItem) + (ItemSeen ? " / seen" : " / never measured"); } }
        internal string Quality { get { return "Gaps " + Gaps + " / rises +" + Rises +
            (Gain <= 0 ? " / no gain" : "") + (LargeDrop ? " / drop >= gain" : "") +
            (Rollback ? " / at or below start" : ""); } }
    }
}
