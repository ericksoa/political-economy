using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private enum SupplyView { Visit, Deny, Compare, Food }
        private SupplyStudy viewedSupply;
        private SupplyView supplyView;

        internal void ClearSupplyView()
        {
            viewedSupply = null;
            supplyView = SupplyView.Compare;
        }

        private void DrawSupplyStudy()
        {
            var audit = Trace;
            var study = audit.Supply;
            if (viewedSupply != study)
            {
                ClearSupplyView();
                viewedSupply = study;
                if (study.FoodMode) supplyView = SupplyView.Food;
            }

            GUI.Label(new Rect(16, 48, 300, 28), study.FoodMode ? "Food experiment" : "Household supplies", title);
            if (Click(330, 84, audit.Complete ? "Close" : "Stop", 49)) audit.Stopping = true;
            GUI.Label(new Rect(16, 79, 398, 21), "VIEW EVIDENCE    /    FRAMES    " +
                audit.Started + "  to  " + audit.Frame, accent);
            GUI.Label(new Rect(16, 101, 398, 32), audit.Status ?? "Status unavailable", prose);

            // Tabs only select evidence. Switching views never changes the trip or sampling.
            int width = study.FoodMode ? 94 : 126;
            int step = study.FoodMode ? 101 : 136;
            if (Click(16, width, "Visit", 137)) supplyView = SupplyView.Visit;
            if (Click(16 + step, width, "Deny", 137)) supplyView = SupplyView.Deny;
            if (Click(16 + 2 * step, width, "Compare", 137)) supplyView = SupplyView.Compare;
            if (study.FoodMode && Click(16 + 3 * step, width, "Food", 137)) supplyView = SupplyView.Food;
            Fill(new Rect(16 + (int)supplyView * step, 165, width, 3), Gold);

            if (supplyView == SupplyView.Food)
            {
                DrawFood(study);
                return;
            }

            ReceiptNote(176, "Cohort", study.Cohort);
            ReceiptNote(208, "Progress", study.Progress);
            ReceiptNote(240, "Pairing", study.Pairing);
            ReceiptNote(272, "Quality", study.Quality);
            string missing = audit.Complete ? "No case recorded" : "Waiting for a case";
            if (supplyView == SupplyView.Compare)
                DrawSupplyComparison(missing);
            else
                DrawSupplyDetail(supplyView == SupplyView.Visit ? study.Control : study.Treatment, missing);

            Fill(new Rect(16, 929, 4, 30), Gold);
            GUI.Label(new Rect(26, 929, 388, 32),
                "? = unavailable. A drop in the household pool cannot identify which item, if any, was consumed.", prose);
        }

        private void DrawSupplyDetail(SupplyCase trip, string missing)
        {
            Section(304, supplyView == SupplyView.Visit ? "VISIT    /    TRIP EVIDENCE" : "DENY    /    TRIP EVIDENCE");
            ReceiptNote(332, "Status", trip == null ? missing : trip.Status);
            if (trip == null) return;
            ReceiptNote(365, "Shopper", trip.Shopper);
            ReceiptNote(398, "Purchase", trip.Purchase);
            ReceiptNote(431, "Merchant", trip.Merchant);
            ReceiptNote(464, "Route", trip.Route);
            ReceiptNote(497, "Travel", trip.Travel);
            ReceiptNote(530, "Cash", trip.Cash);

            Section(563, "HOUSEHOLD POOL    /    FROM CHECKOUT");
            var ledger = trip.Ledger;
            if (ledger == null)
            {
                ReceiptNote(591, "Pool", "No checkout readings");
                return;
            }
            ReceiptNote(591, "Pool", ledger.Pool);
            ReceiptNote(624, "Behavior", ledger.Brackets);
            ReceiptNote(657, "Minutes", ledger.History);
            ReceiptNote(690, "Item", ledger.Items);
            ReceiptNote(723, "Checks", ledger.Quality);

            Section(756, "BEHAVIOR DROPS    /    AFTER VISIT OR FAILURE");
            ReceiptNote(784, "Mark", ledger.Outcome);
            for (int i = 0; i < 3; ++i)
                ReceiptNote(817 + 33 * i, "Drop " + (i + 1), ledger.Drop(i));
        }

        private void SupplyHeading(int y, string field)
        {
            Fill(new Rect(16, y, 398, 21), Strip);
            GUI.Label(new Rect(21, y, 176, 21), field, accent);
            GUI.Label(new Rect(200, y, 104, 21), "Visit", accent);
            GUI.Label(new Rect(307, y, 107, 21), "Deny", accent);
        }

        private void SupplyRow(int y, string field, System.Func<SupplyLedger, long?> read)
        {
            var study = viewedSupply;
            GUI.Label(new Rect(21, y, 176, 20), field, label);
            SupplyCell(200, y, study.Control, read);
            SupplyCell(307, y, study.Treatment, read);
        }

        private void SupplyCell(int x, int y, SupplyCase trip, System.Func<SupplyLedger, long?> read)
        {
            long? n = trip == null || trip.Ledger == null ? null : read(trip.Ledger);
            GUI.Label(new Rect(x, y, 104, 20), n.HasValue ? n.ToString() : "?", value);
        }

        private void DrawSupplyComparison(string missing)
        {
            var visit = viewedSupply.Control;
            var deny = viewedSupply.Treatment;
            ReceiptNote(304, "Visit", visit == null ? missing : visit.Status);
            ReceiptNote(336, "Deny", deny == null ? missing : deny.Status);
            if (visit == null && deny == null)
            {
                Section(368, "HOW TO READ THE COMPARISON");
                ReceiptNote(396, "Checkout", "Compare pool balances at 30, 60, 120 and 180 game minutes after each checkout.");
                ReceiptNote(430, "Mark", "A visit or trip failure starts a separate count of pool drops during behavior updates.");
                ReceiptNote(464, "Item", "A missing item reading stays unknown. Only a measured zero appears as 0.");
                return;
            }

            SupplyHeading(368, "HOUSEHOLD POOL");
            SupplyRow(390, "Before checkout", l => l.Opening);
            SupplyRow(410, "After checkout", l => l.Credited);
            SupplyRow(430, "Checkout gain", l => l.Gain);
            SupplyRow(450, "Later rises", l => l.Rises);
            SupplyRow(470, "Total decreases", l => l.Falls);
            SupplyRow(490, "During behavior updates", l => l.BehaviorFalls);
            SupplyRow(510, "Other decreases", l => l.OtherFalls);
            SupplyRow(530, "Latest balance", l => l.Closing);
            SupplyRow(550, "Gaps", l => l.Gaps);
            SupplyRow(570, "Daily use at checkout", l => l.InitialDaily);
            SupplyRow(590, "Latest daily use", l => l.Daily);

            SupplyHeading(612, "POOL FROM CHECKOUT");
            SupplyRow(634, "+30 game minutes", l => l.At30);
            SupplyRow(654, "+60 game minutes", l => l.At60);
            SupplyRow(674, "+120 game minutes", l => l.At120);
            SupplyRow(694, "+180 game minutes", l => l.At180);

            SupplyHeading(716, "VISIT OR FAILURE");
            SupplyRow(738, "Mark frame", l => l.MarkFrame);
            SupplyRow(758, "Pool at mark", l => l.MarkBalance);
            // A case waiting for its mark has no post-mark observation, even of zero.
            SupplyRow(778, "Later behavior decreases", l => l.MarkFrame.HasValue ? (long?)l.PostFalls : null);
            SupplyRow(798, "Number of those drops", l => l.MarkFrame.HasValue ? (long?)l.PostCount : null);
            SupplyRow(818, "Fits daily use / 256", l => l.MarkFrame.HasValue ? (long?)l.PostMatches : null);

            SupplyHeading(840, "HOUSEHOLD ITEM");
            SupplyRow(862, "Before checkout", l => l.ItemBefore);
            SupplyRow(882, "After checkout", l => l.ItemAfter);
            SupplyRow(902, "Latest reading", l => l.LatestItem);
        }
    }
}
