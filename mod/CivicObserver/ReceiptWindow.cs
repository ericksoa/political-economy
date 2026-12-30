using System.Globalization;

namespace CivicObserver
{
    // Observe only rows for the resource of interest. An explicit zero is evidence.
    internal struct Entry
    {
        internal int Count;
        private int firstAmount;

        internal void Observe(int amount)
        {
            if (Count == 0) firstAmount = amount;
            Count++;
        }

        internal int? Value { get { return Count == 1 ? (int?)firstAmount : null; } }
        internal string Label
        {
            get
            {
                if (Count == 0) return "absent";
                return Count == 1 ? firstAmount.ToString(CultureInfo.InvariantCulture) : "duplicate";
            }
        }
    }

    // The first buying frame can fall anywhere in the next 16 frames after pinning.
    // Only complete pairs count. The optional tail cannot add to the collection count.
    internal sealed class ReceiptClock
    {
        internal const int Limit = 4096;
        internal readonly uint Start;
        internal uint Frame { get; private set; }
        internal int Pairs { get; private set; }
        internal bool Collecting { get { return Pairs < Limit; } }
        private bool waiting;

        internal ReceiptClock(uint start) { Frame = Start = start; }

        internal bool Accept(uint frame, bool before)
        {
            if (frame < Frame || before == waiting) return false;
            if (before)
            {
                uint delta = frame - Frame;
                if (Pairs == 0 ? delta > 16 : delta != 16) return false;
                Frame = frame;
            }
            else
            {
                if (frame != Frame) return false;
                if (Collecting) Pairs++;
            }
            waiting = before;
            return true;
        }
    }

    // Starts immediately after the original buying update. Later balance changes
    // alone cannot identify a payer or establish that a sale settled.
    internal sealed class ReceiptWindow
    {
        internal const int Steps = 115;
        private const uint Interval = 16;
        private readonly uint firstFrame;
        private readonly int? startingCash;
        private uint lastOffset;
        private int? previous;

        internal int Pairs { get; private set; }
        internal bool Done { get; private set; }
        internal bool Gap { get; private set; }
        internal long? Net { get { return (long?)previous - startingCash; } }
        internal long Inflow, Outflow;
        internal uint? FirstRise { get; private set; }
        internal int PositiveSteps { get; private set; }

        internal ReceiptWindow(uint firstFrame, int? startingCash)
        {
            this.firstFrame = firstFrame;
            this.startingCash = previous = startingCash;
            Gap = !startingCash.HasValue;
        }

        internal void Pair(uint frame, int? pre, int? post)
        {
            // The observer resets on frame rollback. Never cross a reload.
            if (Done || frame <= firstFrame) return;
            uint offset = frame - firstFrame;
            if (offset <= lastOffset) return;
            if (offset > Steps * Interval)
            {
                // A forward jump missed the closing balance.
                Gap = Done = true;
                previous = null;
                return;
            }
            if (offset % Interval != 0) return;
            if (offset - lastOffset != Interval)
            {
                Gap = true;
                previous = null;
            }
            Sample(frame, pre);
            Sample(frame, post);
            lastOffset = offset;
            Pairs++;
            Done = offset == Steps * Interval;
        }

        private void Sample(uint frame, int? cash)
        {
            if (!cash.HasValue) Gap = true;
            if (previous.HasValue && cash.HasValue)
            {
                long change = (long)cash.Value - previous.Value;
                if (change > 0)
                {
                    Inflow += change;
                    PositiveSteps++;
                    if (!FirstRise.HasValue) FirstRise = frame;
                }
                else Outflow -= change;
            }
            previous = cash;
        }
    }
}
