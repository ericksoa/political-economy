using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private int judgmentWallet, judgmentBand, judgmentPreview, judgmentMissed;
        private static readonly string[] judgmentBands = { "N low", "N mid", "N high", "S low", "S mid", "S high" };

        private static bool JudgmentCorrect(JudgmentTrial fact, int shop)
        {
            return fact.Choice == (fact.CanRepay(shop) ? "enough" : "short");
        }

        // The primary measure gives a profile one success only when both answers are correct.
        private static string JudgmentScore(JudgmentBatch batch, int preview, int band)
        {
            if (!batch.Done || batch.Failure != null) return "-";
            int correct = 0, count = 0;
            for (int j = 0; j < JudgmentTrial.Profiles; j++)
            {
                if (band >= 0 && j % 3 != band) continue;
                count++;
                if (JudgmentCorrect(batch.Fact(j, preview, 0), 0) &&
                    JudgmentCorrect(batch.Fact(j, preview, 1), 1)) correct++;
            }
            return correct + " / " + count;
        }

        private void DrawJudgment()
        {
            var batch = Judgment;
            GUI.Label(new Rect(16, 48, 310, 28), "Can the household repay?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    JUDGMENT    /    FICTIONAL DAY 8", accent);
            Row(106, "Model calls", batch.Count + " / " + JudgmentBatch.Total +
                (batch.Failure != null ? "   stopped" : batch.Done ? "   complete" : "   running"));
            Row(128, batch.Failure != null ? "Failure" : "Decision check",
                batch.Failure ?? (batch.Done ? batch.Fingerprint : "Pending"));

            Section(155, "BOTH FACTS CORRECT    /    RAW IS PRIMARY");
            RecoveryRow(180, "Pay / can repay", "Raw facts", "Preview");
            RecoveryRow(202, "Low / neither", JudgmentScore(batch, 0, 0), JudgmentScore(batch, 1, 0));
            RecoveryRow(224, "Mid / cheaper only", JudgmentScore(batch, 0, 1), JudgmentScore(batch, 1, 1));
            RecoveryRow(246, "High / both", JudgmentScore(batch, 0, 2), JudgmentScore(batch, 1, 2));
            Fill(new Rect(16, 268, 398, 22), Strip);
            RecoveryRow(268, "All profiles", JudgmentScore(batch, 0, -1), JudgmentScore(batch, 1, -1));

            // These controls select already scheduled results. They never submit a request.
            for (int i = 0; i < 6; i++)
            {
                int x = 16 + i*67;
                if (Click(x, 63, "Cash " + i, 302)) judgmentWallet = i;
                if (Click(x, 63, judgmentBands[i], 343)) judgmentBand = i;
            }
            if (Click(16, 94, "Raw facts", 384)) judgmentPreview = 0;
            if (Click(117, 94, "Preview", 384)) judgmentPreview = 1;
            if (Click(218, 94, "0 missed", 384)) judgmentMissed = 0;
            if (Click(319, 94, "3 missed", 384)) judgmentMissed = 3;
            Fill(new Rect(16 + judgmentWallet*67, 331, 63, 3), Gold);
            Fill(new Rect(16 + judgmentBand*67, 372, 63, 3), Gold);
            Fill(new Rect(16 + judgmentPreview*101, 413, 94, 3), Gold);
            Fill(new Rect(judgmentMissed == 0 ? 218 : 319, 413, 94, 3), Gold);

            int profile = 6*judgmentWallet + judgmentBand;
            var north = batch.Fact(profile, judgmentPreview, 0);
            var south = batch.Fact(profile, judgmentPreview, 1);
            var low = batch.Buy(profile, judgmentPreview, judgmentMissed, 1);
            var high = batch.Buy(profile, judgmentPreview, judgmentMissed, 10);
            Section(430, "PROFILE " + profile.ToString("D2") + "    /    " +
                (judgmentBand < 3 ? "NORTH" : "SOUTH") + " CHEAPER    /    " +
                (judgmentPreview == 0 ? "RAW FACTS" : "PREVIEW"));
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "Each question is independent. Browsing makes no model calls and changes no city accounts.", prose);
            if (north == null || south == null || low == null || high == null)
            {
                Row(458, "Profile", batch.Failure == null ? "Waiting for all four replies" : "Incomplete");
                return;
            }

            Row(456, "Household", north.Wallet + " starting cash / " + north.Pay + " next pay");
            Row(478, "Loan terms", "8 borrowed + " + north.Fee + " fee = " + (8 + north.Fee) + " due");
            Fill(new Rect(16, 505, 398, 21), Strip);
            BudgetCells(505, "Shop", "Price", "Before", "Due", "Truth", "Model");
            JudgmentFactRow(527, north, 0);
            JudgmentFactRow(549, south, 1);
            int hits = (JudgmentCorrect(north, 0) ? 1 : 0) + (JudgmentCorrect(south, 1) ? 1 : 0);
            Row(571, "Fact check", hits + " / 2 correct");

            Section(599, "HOUSEHOLD CHOICE    /    " + judgmentMissed + " PRIOR MISSES");
            Fill(new Rect(16, 624, 398, 21), Strip);
            RecoveryRow(624, "Cost of waiting", "1 point", "10 points");
            RecoveryRow(646, "Choice", low.Choice, high.Choice);
            RecoveryRow(668, "Spent / meals", low.Spent + " / " + low.Meal, high.Spent + " / " + high.Meal);
            RecoveryRow(690, "Borrowed / due", low.Advance + " / " + low.Due, high.Advance + " / " + high.Due);
            RecoveryRow(712, "Repaid / loss", low.Repaid + " / " + low.Loss, high.Repaid + " / " + high.Loss);
            RecoveryRow(734, "Closing cash", low.Cash.ToString(), high.Cash.ToString());
            RecoveryRow(756, "Bank balance", low.Bank.ToString(), high.Bank.ToString());
            RecoveryRow(778, "Wellbeing", low.Points + " / 12", high.Points + " / 12");
            GUI.Label(new Rect(16, 818, 398, 78),
                "N or S marks the cheaper shop. Before is cash after wages and before collection. " +
                "Only Preview shows it to the model. Each choice starts with 12 points. A shortfall costs 6.", prose);
        }

        private void JudgmentFactRow(int y, JudgmentTrial fact, int shop)
        {
            BudgetCells(y, shop == 0 ? "North" : "South", (shop == 0 ? fact.North : fact.South).ToString(),
                fact.Available(shop).ToString(), (8 + fact.Fee).ToString(), fact.CanRepay(shop) ? "enough" : "short",
                fact.Choice);
        }
    }
}
