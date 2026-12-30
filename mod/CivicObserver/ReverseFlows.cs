namespace CivicObserver
{
    // A coincident balance change cannot identify the transaction that caused it.
    internal sealed class ReverseFlows
    {
        private readonly long debit;
        private uint previousFrame;
        private int? previousHome, previousTarget, previousStock;

        internal int Samples { get; private set; }
        internal int Missing { get; private set; }
        internal int Gaps { get; private set; }
        internal long HomeIn { get; private set; }
        internal int HomeMatches { get; private set; }
        internal int Full { get; private set; }
        internal int Partial { get; private set; }
        internal uint? FullFrame { get; private set; }
        internal uint? First { get; private set; }
        internal long FirstAmount { get; private set; }
        internal long LastAmount { get; private set; }
        internal long? LastStockChange { get; private set; }
        internal int? FirstHomeBefore { get; private set; }
        internal int? FirstHomeAfter { get; private set; }
        internal int? FirstTargetBefore { get; private set; }
        internal int? FirstTargetAfter { get; private set; }
        internal long? StockChange { get; private set; }

        internal ReverseFlows(uint frame, long debit, int? home, int? target, int? stock)
        {
            this.debit = debit;
            Remember(frame, home, target, stock);
        }

        private void Remember(uint frame, int? home, int? target, int? stock)
        {
            previousFrame = frame;
            previousHome = home;
            previousTarget = target;
            previousStock = stock;
        }

        internal void Sample(uint frame, int? home, int? target, int? stock)
        {
            // Distinct reads within a frame are ordered by invocation.
            if (frame == previousFrame && home == previousHome && target == previousTarget &&
                stock == previousStock) return;
            Samples++;
            if (frame < previousFrame || frame - previousFrame > 1) Gaps++;
            else
            {
                long? gain = (long?)home - previousHome;
                long? loss = (long?)previousTarget - target;
                if (!gain.HasValue || !loss.HasValue) Missing++;
                if (gain > 0)
                {
                    HomeIn += gain.Value;
                    if (gain == debit) HomeMatches++;
                    if (gain == loss && gain <= debit)
                        Candidate(frame, gain.Value, home, target, stock);
                }
            }
            // Even an incomplete read breaks continuity for the missing account.
            Remember(frame, home, target, stock);
        }

        private void Candidate(uint frame, long amount, int? home, int? target, int? stock)
        {
            if (amount == debit)
            {
                Full++;
                if (!FullFrame.HasValue) FullFrame = frame;
            }
            else Partial++;
            LastAmount = amount;
            LastStockChange = (long?)stock - previousStock;
            if (First.HasValue) return;
            First = frame;
            FirstAmount = amount;
            FirstHomeBefore = previousHome;
            FirstHomeAfter = home;
            FirstTargetBefore = previousTarget;
            FirstTargetAfter = target;
            StockChange = (long?)stock - previousStock;
        }
    }
}
