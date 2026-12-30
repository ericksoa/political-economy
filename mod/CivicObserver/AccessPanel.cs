using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private const int AccessEventsPerPage = 6;
        private AccessTrial viewedAccess;
        private int accessFirst;

        internal void ClearAccessView()
        {
            viewedAccess = null;
            accessFirst = 0;
        }

        private void DrawAccessTrial()
        {
            var audit = Trace;
            var trial = audit.Access;
            // Keep the reader's place as events arrive. A new trial starts on page one.
            if (viewedAccess != trial)
            {
                viewedAccess = trial;
                accessFirst = 0;
            }

            GUI.Label(new Rect(16, 48, 300, 28), "Access experiment", title);
            if (Click(330, 84, audit.Complete ? "Close" : "Stop", 49)) audit.Stopping = true;
            GUI.Label(new Rect(16, 79, 132, 21), trial.Mode ?? "Unknown mode", accent);
            GUI.Label(new Rect(150, 79, 264, 21), "Frames  " + audit.Started + "  to  " + audit.Frame, small);
            GUI.Label(new Rect(16, 101, 398, 32), audit.Status ?? "Status unavailable", prose);

            ReceiptNote(136, "Resident", trial.Person);
            ReceiptNote(168, "Request", trial.Request);
            ReceiptNote(200, "Destination", trial.Destination);
            ReceiptNote(232, "Payment", trial.Payment);
            ReceiptNote(264, "Inventory", trial.Inventory);

            Section(296, "PATH QUERY");
            ReceiptNote(322, "Question", trial.Question);
            ReceiptNote(354, "Applied", trial.Applied);
            ReceiptNote(386, "Readback", trial.Readback);

            Fill(new Rect(16, 419, 398, 21), Strip);
            Fill(new Rect(16, 419, 4, 21), Gold);
            GUI.Label(new Rect(25, 419, 389, 21),
                "A restriction alone proves neither trip failure nor a refund.", label);
            ReceiptNote(446, "Travel", trial.Travel);
            ReceiptNote(478, "Failure", trial.Failure);
            ReceiptNote(510, "Visit", trial.Visit);
            ReceiptNote(542, "Trip end", trial.End);
            ReceiptNote(574, "Reversal", trial.Reversal);
            ReceiptNote(606, "Credits", trial.Credits);
            ReceiptNote(638, "Coverage", trial.Coverage);
            ReceiptNote(670, "Checks", trial.Checks);

            Fill(new Rect(16, 702, 398, 1), Strip);
            GUI.Label(new Rect(16, 703, 94, 20), "Frame / phase", accent);
            GUI.Label(new Rect(114, 703, 300, 20), "Timeline    /    Dropped  " + trial.Dropped, accent);
            int count = trial.Events.Count;
            if (count == 0)
            {
                GUI.Label(new Rect(16, 730, 398, 24), "No access events recorded", label);
                return;
            }
            if (accessFirst > 0 && Click(16, 113, "Previous page", 932)) accessFirst -= AccessEventsPerPage;
            if (accessFirst + AccessEventsPerPage < count && Click(301, 113, "Next page", 932))
                accessFirst += AccessEventsPerPage;
            int end = System.Math.Min(accessFirst + AccessEventsPerPage, count);
            GUI.Label(new Rect(130, 932, 170, 28), (accessFirst + 1) + " - " + end + " of " + count, button);

            for (int i = accessFirst; i < end; ++i)
            {
                var e = trial.Events[i];
                int y = 724 + (i - accessFirst) * 34;
                if (i % 2 == 0) Fill(new Rect(16, y, 398, 34), Strip);
                if (i > accessFirst) Fill(new Rect(23, y - 17, 2, 34), Gold);
                Fill(new Rect(21, y + 14, 6, 6), Gold);
                GUI.Label(new Rect(34, y, 77, 17), e.Frame.ToString(), small);
                GUI.Label(new Rect(34, y + 17, 77, 17), e.Phase ?? "?", accent);
                GUI.Label(new Rect(114, y + 1, 296, 32), e.Text ?? "?", prose);
            }
        }
    }
}
