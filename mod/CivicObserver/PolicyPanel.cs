using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private int budgetView;
        private bool budgetCut;
        private static readonly string[] grants = { "No tax", "Tax only", "Target", "Universal" };

        private void DrawPolicy()
        {
            var batch = Firms;
            GUI.Label(new Rect(16, 48, 300, 28), "Who gets food aid?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    SIMULATED BUDGET    /    MENU A", accent);
            Row(106, "Progress", batch.Failure != null ? "Incomplete / " + batch.Failure :
                batch.Done ? "Eight paths complete" : batch.Arm + " / 10    " +
                (batch.Arm < 2 ? "Practice" : grants[(batch.Arm - 2) % 4]) + "    day " +
                batch.Current.Day + "    " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " matched replies");
            GUI.Label(new Rect(16, 155, 398, 42),
                "Two practice cycles precede the eight paths. The cut limits deliveries to one unit on days 4 and 5.", prose);
            if (Click(16, 194, "Normal supply", 202)) budgetCut = false;
            if (Click(220, 194, "Delivery cut", 202)) budgetCut = true;
            Fill(new Rect(budgetCut ? 220 : 16, 231, 194, 3), Gold);
            int start = budgetCut ? 6 : 2;
            Section(246, "MEALS OUT OF 32    /    HOUSEHOLDS AND PUBLIC COST");
            for (int i = 0; i < 4; i++)
            {
                int x = 16 + 101 * i;
                if (Click(x, 94, grants[i], 274)) budgetView = i;
                if (budgetView == i) Fill(new Rect(x, 304, 94, 3), Gold);
                var branch = batch.Markets[start + i];
                if (batch.Arm <= start + i) continue;
                GUI.Label(new Rect(x + 6, 312, 90, 21), branch.Book.Eaten + " meals", value);
                GUI.Label(new Rect(x + 6, 333, 90, 21), "H1 ate " + branch.Served(0), small);
                int aid = 0;
                for (int home = 0; home < 4; ++home) aid += branch.Book.Aid(home);
                GUI.Label(new Rect(x + 6, 353, 90, 21), "Aid " + aid, small);
            }
            Section(382, grants[budgetView].ToUpperInvariant() + "    /    CREDITS AND MEALS");
            if (batch.Arm > start + budgetView) BudgetDetails(batch.Markets[start + budgetView]);
            else Row(410, "Status", batch.Failure == null ? "Awaiting completed path" : "No complete measurement");
            GUI.Label(new Rect(16, 826, 398, 78),
                "Taxed paths collect 0, 4, 12 and 16. Target pays 4 per meal for home 1. Universal pays 1 for anyone. Votes advise the next term. They do not change this market.", prose);
            Fill(new Rect(16, 911, 4, 36), Gold);
            GUI.Label(new Rect(26, 911, 388, 41), "Fictional accounts and ballots only. Browsing makes no model requests.", prose);
        }

        private void BudgetDetails(FirmMarket market)
        {
            var b = market.Book;
            int levy = 0, support = 0, spend = 0;
            for (int h = 0; h < 4; ++h)
            {
                levy += b.Taxed(h);
                support += b.Aid(h);
                spend += market.PrivateSpend(h);
            }
            Row(410, "Treasury", levy + " tax  /  " + support + " aid  /  " + b.Treasury + " left");
            Row(433, "Retail receipts", spend + " private  +  " + support + " public  =  " + (spend + support));
            Row(456, "Per meal", "Store " + market.UnitPrice + "   /   buyer " +
                (b.Eaten == 0 ? "-" : (spend / (double)b.Eaten).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)));
            BudgetCells(485, "Home", "Meals", "Tax", "Aid", "Paid", "Left");
            for (int h = 0; h < 4; ++h)
                BudgetCells(508 + h * 23, (h + 1).ToString(), market.Served(h).ToString(), b.Taxed(h).ToString(),
                    b.Aid(h).ToString(), market.PrivateSpend(h).ToString(), b.Cash(h).ToString());
            Section(609, "PREFERENCE FOR NEXT TERM    /    NONE, TARGET OR ALL");
            BudgetCells(637, "Home", "Before", "Name", "Receipt");
            for (int h = 0; h < 4; ++h)
                BudgetCells(660 + h * 23, (h + 1).ToString(), ShortVote(market.Prior[h]),
                    ShortVote(market.Info[h]), ShortVote(market.After[h]));
            GUI.Label(new Rect(16, 761, 398, 51),
                "Name shows the current policy. Receipt also shows that home's own tax, aid, spending and meals.", prose);
        }

        private static string ShortVote(string choice) { return choice == "universal" ? "all" : choice; }

        private void BudgetCells(int y, params string[] fields)
        {
            bool header = fields[0] == "Home";
            if (header) Fill(new Rect(16, y, 398, 21), Strip);
            int step = 396 / fields.Length;
            for (int i = 0; i < fields.Length; ++i)
                GUI.Label(new Rect(20 + i * step, y, step, 21), fields[i], header ? accent : value);
        }
    }
}
