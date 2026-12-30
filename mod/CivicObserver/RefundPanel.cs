using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private const int RefundsPerPage = 12;
        private RefundAudit viewedRefunds;
        private int refundIndex;
        private bool refundDetail;

        internal void ClearRefundView()
        {
            viewedRefunds = null;
            refundIndex = 0;
            refundDetail = false;
        }

        private void DrawRefunds()
        {
            var audit = Trace;
            var trips = audit.Refunds;
            if (viewedRefunds != trips)
            {
                ClearRefundView();
                viewedRefunds = trips;
            }

            GUI.Label(new Rect(16, 48, 300, 28), "Trip outcomes", title);
            if (Click(330, 84, audit.Complete ? "Close" : "Stop", 49)) audit.Stopping = true;
            GUI.Label(new Rect(16, 79, 398, 21), "READ ONLY    /    FRAMES    " +
                audit.Started + "  to  " + audit.Frame, accent);
            GUI.Label(new Rect(16, 104, 398, 32), audit.Status ?? "Status unavailable", prose);
            GUI.Label(new Rect(16, 136, 398, 20), "Homes  " + audit.Homes + "     Active  " +
                audit.Active + "     Paired updates  " + audit.Paired, value);
            GUI.Label(new Rect(16, 158, 398, 20), "Ticks  " + trips.Ticks + "     Gaps  " +
                trips.Gaps + "     Cases  " + trips.Cases.Count, value);

            if (refundDetail && refundIndex < trips.Cases.Count)
                DrawRefundDetail(trips);
            else
                DrawRefundList(trips);
        }

        private static string RefundPairs(RefundCase trip)
        {
            return trip.Observable ? trip.Full + " / " + trip.Partial : "? / ?";
        }

        private void DrawRefundList(RefundAudit trips)
        {
            int count = trips.Cases.Count;
            int first = refundIndex / RefundsPerPage * RefundsPerPage;
            int end = System.Math.Min(first + RefundsPerPage, count);
            Section(186, "SELECT A TRIP TO INSPECT THE EVIDENCE");
            GUI.Label(new Rect(24, 211, 44, 18), "Home", small);
            GUI.Label(new Rect(68, 211, 88, 18), "Item", small);
            GUI.Label(new Rect(156, 211, 65, 18), "Debit", small);
            GUI.Label(new Rect(221, 211, 111, 18), "Outcome", small);
            GUI.Label(new Rect(332, 211, 82, 18), "Full / partial", small);
            if (count == 0)
                GUI.Label(new Rect(16, 250, 398, 24), "No trips recorded", label);
            for (int i = first; i < end; ++i)
            {
                var trip = trips.Cases[i];
                int y = 234 + 43 * (i - first);
                var box = new Rect(16, y, 398, 40);
                bool hover = box.Contains(Event.current.mousePosition);
                Fill(box, hover ? new Color(0.12f, 0.46f, 0.43f) : Strip);
                if (!trip.Observable) Fill(new Rect(16, y, 4, 40), Gold);
                GUI.Label(new Rect(24, y, 44, 40), "#" + trip.Seat, accent);
                GUI.Label(new Rect(68, y, 88, 40), trip.Product ?? "?", value);
                GUI.Label(new Rect(156, y, 65, 40), ReceiptCash(trip.Debit), value);
                GUI.Label(new Rect(221, y, 111, 40), trip.Result ?? "?", value);
                GUI.Label(new Rect(332, y, 82, 40), RefundPairs(trip), value);
                if (GUI.Button(box, "", empty))
                {
                    refundIndex = i;
                    refundDetail = true;
                }
            }
            if (first > 0 && Click(16, 113, "Previous page", 758)) refundIndex = first - RefundsPerPage;
            if (end < count && Click(301, 113, "Next page", 758)) refundIndex = end;
            if (count > 0)
                GUI.Label(new Rect(130, 758, 170, 28), (first + 1) + " - " + end + " of " + count, button);

            Section(798, "OBSERVED TRIPS AND POSSIBLE CASH REVERSALS");
            GUI.Label(new Rect(16, 823, 398, 20), "Visits  " + trips.Visits + "     Failures  " +
                trips.Failures + "     Switched  " + trips.Switched, value);
            GUI.Label(new Rect(16, 844, 398, 20), "Paired movements    Full  " + trips.Full +
                "     Partial  " + trips.Partial, value);
            GUI.Label(new Rect(16, 865, 398, 20), "Unknown cash  " + trips.UnknownCash +
                "     Truncated  " + trips.Truncated, value);
            GUI.Label(new Rect(16, 890, 398, 21), "? = unavailable     0 = none observed", accent);
            GUI.Label(new Rect(16, 916, 398, 44),
                "A pair is an equal home gain and target loss for all or part of the debit. The two changes may be unrelated.", prose);
        }

        private void DrawRefundDetail(RefundAudit trips)
        {
            int count = trips.Cases.Count;
            if (Click(16, 114, "Back to list", 187)) refundDetail = false;
            if (refundIndex > 0 && Click(139, 84, "Previous", 187)) refundIndex--;
            if (refundIndex + 1 < count && Click(330, 84, "Next", 187)) refundIndex++;
            GUI.Label(new Rect(223, 187, 107, 28), (refundIndex + 1) + " of " + count, button);
            var trip = trips.Cases[refundIndex];
            GUI.Label(new Rect(16, 220, 398, 27), "Home " + trip.Seat + "    /    " + (trip.Product ?? "?"), title);
            GUI.Label(new Rect(16, 247, 398, 21), (trip.Result ?? "?") +
                "     Debit  " + Purchase.Signed(trip.Debit), accent);

            Section(275, "REQUEST AND ACCOUNTS");
            ReceiptNote(303, "Resident", trip.Person);
            ReceiptNote(337, "Request", trip.Request);
            ReceiptNote(371, "Route", trip.Route);
            ReceiptNote(405, "Cash", trip.Cash);
            ReceiptNote(439, "Stock", trip.Stock);

            Section(476, "TRIP EVIDENCE");
            ReceiptNote(504, "Trip", trip.Trip);
            ReceiptNote(538, "Path", trip.Path);
            ReceiptNote(572, "Failure", trip.Failure);
            ReceiptNote(606, "Visit", trip.Visit);
            ReceiptNote(640, "End", trip.End);

            Section(677, "FOLLOW-UP    /    POSSIBLE CASH REVERSALS");
            ReceiptNote(705, "Evidence", trip.Evidence);
            ReceiptNote(739, "Credits", trip.Credits);
            ReceiptNote(773, "Candidate", trip.Candidate);
            ReceiptNote(807, "Coverage", trip.Coverage);
            Row(842, "Full / partial pairs", RefundPairs(trip));
            Row(865, "Refund action", "Unverified");
            GUI.Label(new Rect(16, 891, 398, 21), "? = unavailable     0 = none observed", accent);
            GUI.Label(new Rect(16, 916, 398, 44),
                "A failed trip does not establish cancellation. Matching balance changes alone cannot tie a refund to this debit.", prose);
        }
    }
}
