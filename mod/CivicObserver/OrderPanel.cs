using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private const int OrderEventsPerPage = 12;
        private OrderTrail viewedOrder;
        private int orderFirst;

        private void DrawOrderTrail()
        {
            var audit = Trace;
            var order = audit.Order;
            // Keep the page stable while events arrive, but start each new trace at the beginning.
            if (viewedOrder != order)
            {
                viewedOrder = order;
                orderFirst = 0;
            }

            GUI.Label(new Rect(16, 48, 300, 28), "Order timeline", title);
            if (Click(330, 84, audit.Complete ? "Close" : "Stop", 49)) audit.Stopping = true;
            GUI.Label(new Rect(16, 79, 398, 21), "READ ONLY    /    FRAMES    " +
                audit.Started + "  to  " + audit.Frame, accent);
            GUI.Label(new Rect(16, 101, 398, 32), audit.Status ?? "Status unavailable", prose);

            GUI.Label(new Rect(16, 135, 398, 21), order.Person ?? "Unknown resident", value);
            GUI.Label(new Rect(16, 156, 398, 21), order.Identity ?? "Identifiers unavailable", small);
            ReceiptNote(180, "Request", order.Request);
            ReceiptNote(212, "Destination", order.Destination);
            ReceiptNote(244, "Home cash", order.Account);
            ReceiptNote(276, "Target cash", order.TargetCash);
            ReceiptNote(308, "Target stock", order.Stock);
            ReceiptNote(340, "Resources", order.Resources);
            ReceiptNote(372, "Receipt", order.Receipt);
            ReceiptNote(404, "Outcome", order.Outcome);
            ReceiptNote(436, "Coverage", order.Coverage);

            Fill(new Rect(16, 470, 398, 1), Strip);
            GUI.Label(new Rect(16, 473, 94, 20), "Frame / phase", accent);
            GUI.Label(new Rect(114, 473, 300, 20), "Paired updates  " + audit.Paired +
                "    Dropped  " + order.Dropped, accent);
            int count = order.Events.Count;
            if (count == 0)
            {
                GUI.Label(new Rect(16, 501, 398, 24), "No order events recorded", label);
                return;
            }
            if (orderFirst > 0 && Click(16, 113, "Previous page", 932)) orderFirst -= OrderEventsPerPage;
            if (orderFirst + OrderEventsPerPage < count && Click(301, 113, "Next page", 932))
                orderFirst += OrderEventsPerPage;
            int end = System.Math.Min(orderFirst + OrderEventsPerPage, count);
            GUI.Label(new Rect(130, 932, 170, 28), (orderFirst + 1) + " - " + end + " of " + count, button);

            for (int i = orderFirst; i < end; ++i)
            {
                var e = order.Events[i];
                int y = 498 + (i - orderFirst) * 36;
                if (i % 2 == 0) Fill(new Rect(16, y, 398, 35), Strip);
                if (i > orderFirst) Fill(new Rect(23, y - 19, 2, 36), Gold);
                Fill(new Rect(21, y + 14, 6, 6), Gold);
                GUI.Label(new Rect(34, y, 77, 17), e.Frame.ToString(), small);
                GUI.Label(new Rect(34, y + 17, 77, 17), e.Phase ?? "?", accent);
                GUI.Label(new Rect(114, y + 2, 296, 32), e.Text ?? "?", prose);
            }
        }
    }
}
