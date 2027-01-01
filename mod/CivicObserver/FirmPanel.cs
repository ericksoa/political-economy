using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        internal FirmBatch Firms;
        internal JudgmentBatch Judgment;
        internal bool StartJudgment, StartFinancing;
        internal bool StartFirms, StopFirms, StartLearning, StartPolicy, StartElection, StartWealth, StartJobs, StartWarehouse, StartMargins, StartWholesale, StartReliability, StartQuality, StartRefill, StartLiquidity, StartCredit, StartBanking, StartDebt, StartFraming, StartPrice, StartSequence, StartCapacity;
        private int firmTab, firmDay;

        internal void ClearFirms()
        {
            StartJudgment = StartFinancing = false;
            Judgment = null;
            judgmentWallet = judgmentBand = judgmentPreview = judgmentMissed = 0;
            financeWallet = financeSwap = financePreview = 0;
            financePair = financeBand = 1;
            StartFirms = StopFirms = StartLearning = StartPolicy = StartElection = StartWealth = StartJobs = StartWarehouse = StartMargins = StartWholesale = StartReliability = StartQuality = StartRefill = StartLiquidity = StartCredit = StartBanking = StartDebt = StartFraming = StartPrice = StartSequence = StartCapacity = false;
            plantTerm = 2;
            plantPath = 2;
            plantHome = 0;
            jobsTerm = 2;
            jobsPath = 0;
            jobsHome = 0;
            wealthTerm = 4;
            wealthPath = 2;
            electionTerm = 2;
            electionPath = 0;
            budgetCut = false;
            budgetView = 2;
            learningCycle = 2;
            learningPolicy = 1;
            Firms = null;
            firmTab = 0;
            firmDay = 3;
        }

        private void DrawFirms()
        {
            var batch = Firms;
            if (batch.Markets.Length > 2 && batch.Markets[2].Plant != null)
            {
                if (CapacityStudy.Includes(batch.Markets[2].Election.Path)) DrawCapacity();
                else if (SequenceStudy.Includes(batch.Markets[2].Election.Path)) DrawSequence();
                else if (PriceStudy.Includes(batch.Markets[2].Election.Path)) DrawPrice();
                else if (FramingStudy.Includes(batch.Markets[2].Election.Path)) DrawFraming();
                else if (DebtStudy.Includes(batch.Markets[2].Election.Path)) DrawDebt();
                else if (BankingStudy.Includes(batch.Markets[2].Election.Path)) DrawBanking();
                else if (CreditStudy.Includes(batch.Markets[2].Election.Path)) DrawCredit();
                else if (LiquidityStudy.Includes(batch.Markets[2].Election.Path)) DrawLiquidity();
                else if (RefillStudy.Includes(batch.Markets[2].Election.Path)) DrawRefill();
                else if (QualityStudy.Includes(batch.Markets[2].Election.Path)) DrawQuality();
                else if (ReliabilityStudy.Includes(batch.Markets[2].Election.Path)) DrawReliability();
                else if (batch.Markets[2].Trade != null) DrawWholesale();
                else if (batch.Markets[2].Mill != null) DrawMargins();
                else DrawWarehouse();
                return;
            }
            if (batch.Markets.Length == JobsStudy.Count)
            {
                DrawJobs();
                return;
            }
            if (batch.Markets.Length == WealthStudy.Count)
            {
                DrawWealth();
                return;
            }
            if (batch.Markets.Length == ElectionStudy.Count)
            {
                DrawElection();
                return;
            }
            if (batch.Markets.Length == PolicyStudy.Count)
            {
                DrawPolicy();
                return;
            }
            if (batch.Markets.Length == LearningStudy.Cycles * LearningStudy.Policies)
            {
                DrawLearning();
                return;
            }
            GUI.Label(new Rect(16, 48, 300, 28), "Two shops, eight days", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    FICTIONAL FOOD MARKET", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Both paths complete" : (batch.Arm == 0 ? "Base" : "Shock") +
                " / day " + batch.Current.Day + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " matched replies");
            GUI.Label(new Rect(16, 155, 398, 39),
                "Shock limits arrivals to one ration on days 4 and 5. Four are possible on other shipment days.", prose);
            string[] tabs = { "Compare", "Base", "Shock" };
            for (int i = 0; i < 3; ++i)
                if (Click(16 + 136 * i, 126, tabs[i], 202)) firmTab = i;
            Fill(new Rect(16 + firmTab * 136, 231, 126, 3), Gold);

            Section(245, "DAILY SALES   /   MEALS AND PRICE PAID PER UNIT");
            RecoveryRow(271, "Day", "Base", "Shock");
            for (int d = 0; d < FirmMarket.Days; ++d)
            {
                int y = 295 + d * 23;
                if (d == 3 || d == 4) Fill(new Rect(16, y, 398, 22), Strip);
                RecoveryRow(y, (d + 1) + (d == 3 || d == 4 ? "   cap cut" : ""),
                    SalesLine(batch.Markets[0], d), SalesLine(batch.Markets[1], d));
            }
            if (firmTab == 0) ShowFirmTotals(batch);
            else
            {
                for (int i = 0; i < 8; i++)
                {
                    if (Click(16 + i * 50, 46, (i + 1).ToString(), 487)) firmDay = i;
                }
                Fill(new Rect(16 + firmDay * 50, 518, 46, 3), Gold);
                var history = batch.Markets[firmTab - 1].History;
                if (history.Count > firmDay) ShowFirmDay(history[firmDay]);
                else Row(536, "Day " + (firmDay + 1), "No completed readings yet");
            }
            Fill(new Rect(16, 911, 4, 39), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "Simulated orders and meals. No city accounts change. Browsing never calls the model.", prose);
        }

        private static string SalesLine(FirmMarket market, int d)
        {
            if (market.History.Count <= d) return "-";
            var day = market.History[d];
            return day.Sales + " / " + day.Paid;
        }

        private void ShowFirmTotals(FirmBatch batch)
        {
            Section(492, "CLOSING BOOKS    /    CREDIT AND STOCK CHECK");
            if (!batch.Done || batch.Failure != null)
            {
                Row(522, "Status", batch.Failure != null ? "Incomplete / no comparison" : "Waiting for both paths");
                return;
            }
            var a = batch.Markets[0].Book;
            var b = batch.Markets[1].Book;
            RecoveryRow(521, "Totals", "Base", "Shock");
            RecoveryRow(545, "Meals met / missed", a.Eaten + " / " + a.Unmet, b.Eaten + " / " + b.Unmet);
            RecoveryRow(569, "Delivered to shops", (28 - a.Stock(2)).ToString(), (28 - b.Stock(2)).ToString());
            RecoveryRow(593, "On shelves", (a.Stock(0) + a.Stock(1)).ToString(), (b.Stock(0) + b.Stock(1)).ToString());
            RecoveryRow(617, "At warehouse", a.Stock(2).ToString(), b.Stock(2).ToString());
            RecoveryRow(641, "Shop cash", (a.Till(0) + a.Till(1)).ToString(), (b.Till(0) + b.Till(1)).ToString());
            RecoveryRow(665, "Warehouse cash", a.Till(2).ToString(), b.Till(2).ToString());
            Section(696, "HOUSEHOLDS    /    MEALS AND CLOSING CASH");
            for (int h = 0; h < 4; h++)
                RecoveryRow(727 + 24 * h, "Home " + (h + 1), HouseholdTotal(batch.Markets[0], h),
                    HouseholdTotal(batch.Markets[1], h));
            Row(834, "Both balanced", "200 credits / 32 rations each");
            GUI.Label(new Rect(16, 863, 398, 35),
                "Choose Base or Shock and select a day to see prices, forecasts, restocking and purchases.", prose);
        }

        private static string HouseholdTotal(FirmMarket market, int home)
        {
            int meals = 0;
            foreach (var d in market.History) meals += d.Homes[home].Ate;
            return meals + " / " + market.Book.Cash(home);
        }

        private void ShowFirmDay(FirmDay d)
        {
            var n = d.Shops[0];
            var s = d.Shops[1];
            RecoveryRow(531, "Day " + d.Day, "North", "South");
            RecoveryRow(554, "Price posted", n.Price.ToString(), s.Price.ToString());
            RecoveryRow(577, "Open + arrivals", n.Opening + " + " + n.Received, s.Opening + " + " + s.Received);
            RecoveryRow(600, "First picks / sold", n.Wanted + " / " + n.Sold, s.Wanted + " / " + s.Sold);
            RecoveryRow(623, "Revenue / till", n.Revenue + " / " + n.Cash, s.Revenue + " / " + s.Cash);
            RecoveryRow(646, "Stock left", n.Stock.ToString(), s.Stock.ToString());
            RecoveryRow(669, "Forecast / order", d.Day == 8 ? "End" : n.Forecast + " / " + n.Ordered,
                d.Day == 8 ? "End" : s.Forecast + " / " + s.Ordered);
            Section(701, "FIRST PICK / RETRY    AND    PAID / CASH LEFT");
            for (int h = 0; h < 4; h++)
            {
                var home = d.Homes[h];
                RecoveryRow(730 + 24 * h, "Home " + (h + 1), home.First + " / " + home.Retry,
                    home.Spent + " / " + home.Cash);
            }
            GUI.Label(new Rect(16, 835, 398, 64),
                "Forecast and order are for tomorrow. Empty means no stock. Budget means no affordable offer. A dash means no retry. No payment means a missed meal.", prose);
        }
    }
}
