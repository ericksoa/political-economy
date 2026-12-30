using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        // Rows append in capture order. Browsing never changes the sampled homes.
        private const int ReceiptsPerPage = 14;
        private int receiptIndex;
        private bool receiptDetail;

        private void DrawReceipts(Observation s)
        {
            var audit = Trace;
            int count = audit.Rows.Count;
            GUI.Label(new Rect(16, 48, 300, 28), "Native payment trace", title);
            if (Click(330, 84, audit.Complete ? "Close" : "Stop", 49)) audit.Stopping = true;
            GUI.Label(new Rect(16, 79, 398, 21),
                "READ ONLY    /    FRAMES    " + audit.Started + "  to  " + audit.Frame, accent);
            GUI.Label(new Rect(16, 104, 398, 32), audit.Status ?? s.Clock, prose);
            GUI.Label(new Rect(16, 136, 398, 20), "Homes  " + audit.Homes + "      Active  " +
                audit.Active + "      Rejected  " + audit.Rejected, value);
            GUI.Label(new Rect(16, 158, 398, 20), "Paired updates  " + audit.Paired +
                "      Rows  " + count + "      Dropped  " + audit.Dropped, value);

            if (receiptDetail && receiptIndex < count)
                DrawReceiptDetail(audit, count);
            else
                DrawReceiptList(audit);
        }

        private static string ReceiptCash(long? amount)
        {
            string text = Purchase.Signed(amount);
            return text.Length > 8 ? "See row" : text;
        }

        private void DrawReceiptList(ReceiptAudit audit)
        {
            int count = audit.Rows.Count;
            int first = receiptIndex / ReceiptsPerPage * ReceiptsPerPage;
            int end = System.Math.Min(first + ReceiptsPerPage, count);
            Section(186, "SELECT A ROW TO INSPECT THE EVIDENCE");
            GUI.Label(new Rect(24, 211, 48, 18), "Home", small);
            GUI.Label(new Rect(72, 211, 109, 18), "Item", small);
            GUI.Label(new Rect(181, 211, 67, 18), "Debit", small);
            GUI.Label(new Rect(248, 211, 67, 18), "Credit", small);
            GUI.Label(new Rect(315, 211, 99, 18), "Channel", small);
            if (count == 0)
                GUI.Label(new Rect(16, 250, 398, 24), "No payment observations recorded", label);
            for (int i = first; i < end; ++i)
            {
                var r = audit.Rows[i];
                int y = 234 + 43 * (i - first);
                var box = new Rect(16, y, 398, 40);
                bool hover = box.Contains(Event.current.mousePosition);
                Fill(box, hover ? new Color(0.12f, 0.46f, 0.43f) : Strip);
                if (r.Gap || r.Channel == "Conflict" || !r.Debit.HasValue || r.Debit != r.Credit || (r.Window != null && r.Window.Gap))
                    Fill(new Rect(16, y, 4, 40), Gold);
                GUI.Label(new Rect(24, y, 48, 21), "#" + r.Seat, accent);
                GUI.Label(new Rect(72, y, 109, 21), r.Product ?? "?", value);
                GUI.Label(new Rect(181, y, 67, 21), ReceiptCash(r.Debit), value);
                GUI.Label(new Rect(248, y, 67, 21), ReceiptCash(r.Credit), value);
                GUI.Label(new Rect(315, y, 99, 21), r.Channel ?? "?", value);
                GUI.Label(new Rect(24, y + 20, 386, 18), (r.Clock ?? "?") + "    " +
                    (r.Verdict ?? "Unresolved"), small);
                if (GUI.Button(box, "", empty))
                {
                    receiptIndex = i;
                    receiptDetail = true;
                }
            }
            if (first > 0 && Click(16, 113, "Previous page", 844)) receiptIndex = first - ReceiptsPerPage;
            if (end < count && Click(301, 113, "Next page", 844)) receiptIndex = end;
            if (count > 0)
                GUI.Label(new Rect(130, 844, 170, 28), (first + 1) + " - " + end + " of " + count, button);
            GUI.Label(new Rect(16, 881, 398, 21), "All measured debits  " + audit.TotalDebit +
                "    Missing cash pairs  " + audit.MissingCash, value);
            GUI.Label(new Rect(16, 902, 398, 21), "No holder  " + audit.Unlinked + " changes    /    " +
                audit.UnlinkedDebit + " debited   (omitted above)", small);
            GUI.Label(new Rect(16, 923, 398, 21), "Local record matches  " + audit.LocalMatches +
                "    Other debits  " + (audit.TotalDebit - audit.LocalMatches), value);
            GUI.Label(new Rect(16, 944, 398, 20), "Request-only cash matches  " + audit.RequestMatches +
                "    ? = unavailable", small);
        }

        private void ReceiptNote(int y, string field, string text)
        {
            GUI.Label(new Rect(16, y - 3, 82, 20), field, small);
            GUI.Label(new Rect(100, y, 314, 32), text ?? "?", prose);
        }

        private void DrawReceiptDetail(ReceiptAudit audit, int count)
        {
            if (Click(16, 114, "Back to list", 187)) receiptDetail = false;
            if (receiptIndex > 0 && Click(139, 84, "Previous", 187)) receiptIndex--;
            if (receiptIndex + 1 < count && Click(330, 84, "Next", 187)) receiptIndex++;
            GUI.Label(new Rect(223, 187, 107, 28), (receiptIndex + 1) + " of " + count, button);
            var r = audit.Rows[receiptIndex];

            GUI.Label(new Rect(16, 220, 398, 27), "Home " + r.Seat + "    /    " + (r.Product ?? "?"), title);
            GUI.Label(new Rect(16, 247, 398, 20), (r.Clock ?? "?") + "    Frame " + r.Frame +
                "    " + (r.Recorded ? "Recorded " : "Requested ") + r.Amount + "    " + (r.Channel ?? "Unclassified"), accent);
            if (r.Gap) Fill(new Rect(16, 271, 4, 32), Gold);
            GUI.Label(new Rect(25, 271, 389, 32), (r.Gap ? "Identity conflict or gap. " : "") +
                (r.Verdict ?? "Unresolved"), prose);
            Row(306, r.Recorded ? "Record holder" : "Request holder", r.Holder);
            Row(328, "Target", r.Target);

            Section(354, "BUYING UPDATE    /    BEFORE AND AFTER");
            Row(378, "Household cash", Observation.Amount(r.BeforeCash) + "  ->  " + Observation.Amount(r.AfterCash));
            Row(399, "Target cash", r.TargetCash);
            Row(420, "Target stock", r.TargetStock);
            Row(441, "Debit / credit", Purchase.Signed(r.Debit) + "    /    " + Purchase.Signed(r.Credit));
            Row(462, "Stock out", Purchase.Signed(r.StockOut));
            Row(483, "Shopping / goods", Purchase.Signed(r.Shopping) + "    /    " + Purchase.Signed(r.Goods));
            ReceiptNote(509, "Price", r.Price);

            Section(542, "RECORD AND LOCATION");
            ReceiptNote(570, "Online", r.Online);
            ReceiptNote(603, "Record", r.Record);
            ReceiptNote(636, "Timeline", r.Timeline);
            ReceiptNote(669, "Address", r.Address);
            ReceiptNote(702, "Other", r.Other);
            ReceiptNote(735, "Detail", r.Extra);

            Section(769, "TARGET CASH    /    NEXT TEN GAME MINUTES");
            var w = r.Window;
            if (w == null) Row(795, "Paired updates", "No target window");
            else
            {
                Row(795, "Paired updates", w.Pairs + " of " + ReceiptWindow.Steps +
                    (w.Done ? "    Closed" : "    Incomplete") + (w.Gap ? "    Gap" : ""));
                Row(816, "Rises / first lag", w.PositiveSteps + (w.FirstRise.HasValue ?
                    "    /    +" + (w.FirstRise.Value - r.Frame) + " frames" : "    /    None observed"));
                Row(837, "Rises / falls", w.Inflow + "    /    " + w.Outflow);
                Row(858, "Net change", Purchase.Signed(w.Net));
            }
            ReceiptNote(886, "Follow-up", r.Follow);
            GUI.Label(new Rect(16, 925, 398, 36),
                "A later rise in target cash cannot identify the payer. Gaps can hide intervening movements.", prose);
        }
    }
}
