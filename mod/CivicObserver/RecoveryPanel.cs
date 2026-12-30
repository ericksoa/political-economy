using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        internal RecoveryBatch Recovery;
        internal bool StartRecovery, StopRecovery;
        private int branch;
        private bool receipts;

        internal static bool CanRecover(ReceiptAudit audit)
        {
            if (audit == null || !audit.Complete || audit.Stopping || audit.Supply == null ||
                !audit.Supply.Done || audit.Supply.Food == null || !audit.Supply.Food.Healthy ||
                audit.Supply.Food.Outcome(1) != "Refunded") return false;
            var trip = audit.Supply.Treatment;
            return trip.Trial.DenialFailed && !trip.Trial.Reached && trip.Trial.FollowedToEnd &&
                trip.Ledger.Gaps == 0 && trip.Ledger.MarkFrame.HasValue &&
                trip.Ledger.MarkFrame.Value - trip.Ledger.Paid < 10923;
        }

        internal void ClearRecovery()
        {
            Recovery = null;
            StartRecovery = StopRecovery = receipts = false;
            branch = 0;
        }

        internal void BeginRecovery(uint delay)
        {
            ClearRecovery();
            Recovery = new RecoveryBatch(false, delay);
        }

        private static string HomeName(int h) { return h == 0 ? "Buyer" : "Neighbor"; }

        private void RecoveryRow(int y, string field, string left, string right)
        {
            GUI.Label(new Rect(19, y, 144, 21), field, label);
            GUI.Label(new Rect(164, y, 124, 21), left, value);
            GUI.Label(new Rect(291, y, 123, 21), right, value);
        }

        private void DrawRecovery()
        {
            var batch = Recovery;
            GUI.Label(new Rect(16, 48, 300, 28), "After a failed order", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopRecovery = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    " +
                (Trace == null ? "RECORDED TRIP" : "THIS TRIP") + "    /    MODEL REPLAY", accent);
            Row(108, "Failure delay", batch.Delay + " frames from checkout");
            Row(131, "Markets", batch.Position + " / 8 closed    " + batch.Calls + " calls    " + batch.Invalid + " invalid");
            Row(154, "Model", batch.Done ? batch.Reused + " identical replies reused" :
                "Asking " + HomeName(batch.Current.NextHome) + (batch.Current.Retrying ? " again" : ""));
            Section(186, "BROWSE RESULTS    /    ONE PACK PER STORE");
            if (Click(16, 124, (branch & 2) == 0 ? "Refund" : "Held", 214)) branch ^= 2;
            if (Click(148, 122, (branch & 4) == 0 ? "Fast costs 9" : "Fast costs 6", 214)) branch ^= 4;
            if (Click(278, 136, HomeName(branch % 2) + " first", 214)) branch ^= 1;
            var m = batch.Markets[branch];
            var b = m.Book;
            GUI.Label(new Rect(17, 253, 398, 34),
                "Fast arrives in 20 minutes. Saver costs 3 and takes 70 minutes. Each pack contains three rations.", prose);
            if (!m.Done)
            {
                ReceiptNote(299, "Market", "Waiting for both choices and any retry.");
                return;
            }
            Fill(new Rect(16, 296, 398, 22), Strip);
            RecoveryRow(296, "Household", "Buyer", "Neighbor");
            RecoveryRow(320, "Spendable at start", m.Refund ? "12" : "6", "9");
            RecoveryRow(342, "First choice", m.First(0), m.First(1));
            RecoveryRow(364, "Retry", m.Retry(0) == "" ? "-" : m.Retry(0), m.Retry(1) == "" ? "-" : m.Retry(1));
            RecoveryRow(386, "Delivered by", m.Seller(0), m.Seller(1));
            RecoveryRow(408, "Cash left", b.Cash(0).ToString(), b.Cash(1).ToString());
            RecoveryRow(430, "Pantry", b.Pantry(0).ToString(), b.Pantry(1).ToString());
            RecoveryRow(452, "Meals met / missed", m.Eaten(0) + " / " + m.Missed(0), m.Eaten(1) + " / " + m.Missed(1));
            Section(482, "ACCOUNTS    /    FICTIONAL CREDITS AND RATIONS");
            Row(506, "Shop revenue", "Original 0    Fast " + b.Till(1) + "    Saver " + b.Till(2));
            Row(528, "Stock left", "Original " + b.Stock(0) + "    Fast " + b.Stock(1) + "    Saver " + b.Stock(2));
            Row(550, "Failed order", b.Refunded + " refunded    " + b.Held("original") + " still held");
            Row(572, "Reconciliation", m.Healthy ? "21 credits    9 rations    balanced" : "Check failed");
            if (Click(16, 190, "Choices", 605)) receipts = false;
            if (Click(214, 200, "Order receipts", 605)) receipts = true;
            if (receipts)
            {
                int y = 644;
                foreach (var r in b.Journal)
                {
                    if (r.Kind == "Eat") continue;
                    Row(y, r.OrderId, r.Kind + "    " + r.Units + " rations    " + r.Credits + " credits");
                    y += 22;
                }
            }
            else
            {
                Section(644, "MODEL SCORES    /    NOT HUMAN PROBABILITIES");
                int y = 671;
                for (int i = 0; i < 2; ++i)
                {
                    foreach (bool retry in new[] { false, true })
                    {
                        if (retry && m.Retry(i) == "") continue;
                        var a = m.Reply(i, retry);
                        string selection = retry ? m.Retry(i) : m.First(i);
                        string detail = selection == "error" || a == null ? "Unavailable / no purchase" :
                            "Fast " + Score(a, "fast") + "   Saver " + Score(a, "saver") + "   Wait " + Score(a, "wait");
                        ReceiptNote(y, HomeName(i) + (retry ? " retry" : ""), detail);
                        y += 38;
                    }
                }
                GUI.Label(new Rect(16, 801, 398, 96),
                    "Both households choose before stock moves. Priority breaks ties only. A losing household can choose again if it can afford the remaining pack. A dash means unavailable. Errors never spend money.", prose);
            }
            Fill(new Rect(16, 899, 4, 51), Gold);
            GUI.Label(new Rect(26, 899, 388, 55),
                "Only the failure timing comes from the city. Buyers, replacement stores and meal checks are simulated. No game accounts change.", prose);
        }

        private static string Score(ModelAnswer reply, string option)
        {
            double score;
            return reply.Scores != null && reply.Scores.TryGetValue(option, out score) ?
                score.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) : "-";
        }
    }
}
