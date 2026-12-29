namespace CivicObserver
{
    // Retain the two specific updates even when the normal purchase display has no new result.
    internal sealed class Decision
    {
        internal Choice Mode { get; private set; }
        internal uint Frame { get; private set; }
        internal Purchase First { get; private set; }
        internal Purchase Next { get; private set; }
        internal bool Started { get; private set; }
        internal bool Restored { get; private set; }
        internal bool DebitOnRetry { get; private set; }
        internal string Status { get; private set; }
        internal string Stop { get; private set; }

        internal const uint Interval = 16;
        internal bool CanArm { get { return !Started && Stop == null; } }
        internal bool SharedTarget
        {
            get { return (First != null && First.SharedTarget) || (Next != null && Next.SharedTarget); }
        }

        internal void Arm(Choice mode)
        {
            if (!CanArm) return;
            Mode = mode;
            Status = mode == Choice.Unchanged ? "Observation only" : mode + " next / armed";
        }

        internal static bool Eligible(Purchase p, bool pinnedHolder, bool validRoute)
        {
            return p != null && pinnedHolder && validRoute && !p.Bought && !p.Competing &&
                !p.Incomplete && p.Quantity > 0 && !string.IsNullOrEmpty(p.Holder) &&
                !string.IsNullOrEmpty(p.Payer) && !string.IsNullOrEmpty(p.Seller) &&
                !string.IsNullOrEmpty(p.Product) && p.Payer != p.Seller && p.Before.Payer.HasValue;
        }

        internal void Begin(uint frame)
        {
            if (!CanArm) return;
            Frame = frame;
            Started = true;
            Status = "Checking first update";
        }

        internal void Abort(string reason)
        {
            if (Stop == null) Stop = reason;
        }

        internal void Finish(uint frame, Purchase p, bool restored, bool retained)
        {
            if (!Started || Stop != null || Next != null) return;
            if (p == null || p.Competing || p.Incomplete) { Abort("Ambiguous sample"); return; }
            if (First == null)
            {
                if (frame != Frame) { Abort("Missed first sample"); return; }
                First = p;
                Restored = restored;
                if (Mode == Choice.Defer && !restored) Abort("Route release unverified");
                else if (Mode == Choice.Defer && !retained) Abort("Request changed during hold");
                else Status = "Checking next update";
                return;
            }
            if (frame <= Frame || frame - Frame != Interval)
            {
                Abort("Next update missing");
                return;
            }
            Next = p;
            if (Mode != Choice.Defer) { Status = "No route change"; return; }
            if (First.Debit != 0 || First.ShoppingChange != 0 || First.ResourceGain != 0)
                Status = "Hold inconclusive / first flow";
            else if (!retained) Status = "Different or missing retry";
            else if (Next.Before.Payer != First.After.Payer ||
                     Next.Before.Shopping != First.After.Shopping || Next.Before.Day != First.After.Day ||
                     Next.Before.Resources != First.After.Resources)
                Status = "Household changed before retry";
            else if (Next.Debit > 0 && Next.ShoppingChange > 0 && Next.ResourceGain > 0)
            {
                DebitOnRetry = true;
                Status = "Debit on next update";
            }
            else Status = "Retry payment unresolved";
        }

        // Credit and stock are unknown for a shared target. Household flows and the
        // deferral check above remain valid independently of the seller's accounts.
        internal static string Flows(Purchase p)
        {
            if (p == null) return "Waiting";
            return Purchase.Signed(-p.Debit) + "  /  " + Purchase.Signed(p.Credit) +
                "  /  " + Purchase.Signed(-p.StockOut) + "  /  " + Purchase.Signed(p.ShoppingChange);
        }
    }
}
