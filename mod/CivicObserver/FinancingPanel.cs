using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private int financeWallet, financePair, financeSwap, financeBand, financePreview;
        private static readonly string[] financingPairs = { "Aligned", "Conflict", "Same total", "Same price" };

        private static int FinancingProfile(int wallet, int pair, int swap, int band)
        {
            return 24*wallet + 6*pair + 3*swap + band;
        }

        // The panel contains only plain, original-order decisions. Count all six
        // matched pairs, including waits, under the same raw, high-cost condition.
        private void FinancingSummary(JudgmentBatch batch)
        {
            Section(155, "RAW    /    CASH + PAY 10    /    WAIT COST 10    /    6 PAIRS");
            RecoveryRow(180, "Original order", "Aligned", "Conflict");
            if (!batch.Done || batch.Failure != null)
            {
                Row(224, "Comparison", batch.Failure == null ? "Waiting for all profiles" : "Incomplete");
                return;
            }

            var aligned = new int[9];
            var conflict = new int[9];
            int up = 0, down = 0;
            for (int w = 0; w < 3; w++)
                for (int s = 0; s < 2; s++)
                {
                    int a = batch.Buy(FinancingProfile(w, 0, s, 1), 0, 0, 10).Spent;
                    int b = batch.Buy(FinancingProfile(w, 1, s, 1), 0, 0, 10).Spent;
                    aligned[a]++;
                    conflict[b]++;
                    if (a == 6 && b == 8) up++;
                    if (a == 8 && b == 6) down++;
                }
            RecoveryRow(202, "Bought at 6", aligned[6].ToString(), conflict[6].ToString());
            RecoveryRow(224, "Bought at 8", aligned[8].ToString(), conflict[8].ToString());
            RecoveryRow(246, "Waited", aligned[0].ToString(), conflict[0].ToString());
            Fill(new Rect(16, 268, 398, 22), Strip);
            Row(268, "Price switches", up + " from 6 to 8   /   " + down + " from 8 to 6");
        }

        private void DrawFinancing()
        {
            var batch = Judgment;
            GUI.Label(new Rect(16, 48, 310, 28), "Which meal costs less?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    FINANCING    /    FICTIONAL LOANS", accent);
            Row(106, "Model calls", batch.Count + " / " + batch.Limit +
                (batch.Failure != null ? "   stopped" : batch.Done ? "   complete" : "   running"));
            Row(128, batch.Failure != null ? "Failure" : "Decision check",
                batch.Failure ?? (batch.Done ? batch.Fingerprint : "Pending"));
            FinancingSummary(batch);

            // Only the view changes. These controls cannot enqueue or settle a trial.
            for (int i = 0; i < 3; i++)
            {
                if (Click(16 + i*136, 126, "Wallet " + (2*i), 302)) financeWallet = i;
                if (Click(16 + i*136, 126, "Cash + pay " + (8 + 2*i), 425)) financeBand = i;
            }
            for (int i = 0; i < financingPairs.Length; i++)
                if (Click(16 + i*101, 94, financingPairs[i], 343)) financePair = i;
            if (Click(16, 94, "As listed", 384)) financeSwap = 0;
            if (Click(117, 94, "Swap shops", 384)) financeSwap = 1;
            if (Click(218, 94, "Raw facts", 384)) financePreview = 0;
            if (Click(319, 94, "Preview", 384)) financePreview = 1;
            Fill(new Rect(16 + financeWallet*136, 331, 126, 3), Gold);
            Fill(new Rect(16 + financePair*101, 372, 94, 3), Gold);
            Fill(new Rect(16 + financeSwap*101, 413, 94, 3), Gold);
            Fill(new Rect(218 + financePreview*101, 413, 94, 3), Gold);
            Fill(new Rect(16 + financeBand*136, 454, 126, 3), Gold);

            int profile = FinancingProfile(financeWallet, financePair, financeSwap, financeBand);
            var north = batch.Fact(profile, financePreview, 0);
            var south = batch.Fact(profile, financePreview, 1);
            var low = batch.Buy(profile, financePreview, 0, 1);
            var high = batch.Buy(profile, financePreview, 0, 10);
            Section(467, "PROFILE " + profile.ToString("D2") + "    /    " +
                financingPairs[financePair].ToUpperInvariant() + "    /    " +
                (financePreview == 0 ? "RAW FACTS" : "PREVIEW"));
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "Each question starts fresh. Browsing makes no model requests and changes no city accounts.", prose);
            if (north == null || south == null || low == null || high == null)
            {
                Row(493, "Profile", batch.Failure == null ? "Waiting for all four replies" : "Incomplete");
                return;
            }

            Row(493, "Household", north.Wallet + " cash / " + north.Pay + " next pay / 8 loan");
            Fill(new Rect(16, 518, 398, 21), Strip);
            BudgetCells(518, "Shop", "Price", "Fee", "Total", "Cash", "Due", "Truth", "Model");
            FinancingFactRow(540, north, 0);
            FinancingFactRow(562, south, 1);
            int hits = (JudgmentCorrect(north, 0) ? 1 : 0) + (JudgmentCorrect(south, 1) ? 1 : 0);
            Row(584, "Fact check", hits + " / 2 correct");

            Section(608, "HOUSEHOLD CHOICE    /    SEPARATE PAYDAYS");
            Fill(new Rect(16, 633, 398, 21), Strip);
            RecoveryRow(633, "Cost of waiting", "1 point", "10 points");
            RecoveryRow(655, "Choice / meals", low.Choice + " / " + low.Meal, high.Choice + " / " + high.Meal);
            RecoveryRow(677, "Price / fee", low.Spent + " / " + (low.Due-low.Advance),
                high.Spent + " / " + (high.Due-high.Advance));
            RecoveryRow(699, "Borrowed / due", low.Advance + " / " + low.Due, high.Advance + " / " + high.Due);
            RecoveryRow(721, "Repaid / loss", low.Repaid + " / " + low.Loss, high.Repaid + " / " + high.Loss);
            RecoveryRow(743, "Closing cash", low.Cash.ToString(), high.Cash.ToString());
            RecoveryRow(765, "Bank balance", low.Bank.ToString(), high.Bank.ToString());
            RecoveryRow(787, "Wellbeing", low.Points + " / 12", high.Points + " / 12");
            GUI.Label(new Rect(16, 824, 398, 76),
                "Total is price plus fee. Cash is available after wages, before collection. Due is the loan plus fee. " +
                "Only Preview shows the model the total and cash calculations. A shortfall costs 6 points.", prose);
        }

        private void FinancingFactRow(int y, JudgmentTrial fact, int shop)
        {
            int price = shop == 0 ? fact.North : fact.South;
            int fee = shop == 0 ? fact.NorthFee : fact.SouthFee;
            BudgetCells(y, shop == 0 ? "North" : "South", price.ToString(), fee.ToString(),
                (price + fee).ToString(), fact.Available(shop).ToString(), (8 + fee).ToString(),
                fact.CanRepay(shop) ? "enough" : "short", fact.Choice);
        }
    }
}
