using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private int wealthTerm, wealthPath;
        private static readonly string[] wealthLabels = { "Reset", "Save", "Credit", "No tax", "Target", "All" };

        private void DrawWealth()
        {
            var batch = Firms;
            GUI.Label(new Rect(16, 48, 300, 28), "Wealth and debt", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    FOUR TERMS    /    MODEL ACCOUNTS", accent);
            Row(107, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " +
                wealthLabels[(batch.Arm - 2) % WealthStudy.Paths]) + " / " + batch.Current.Stage);
            Row(129, "Model", batch.Calls.Count + " calls / " + batch.Reused + " matched replies");
            Section(160, "MEALS OUT OF 32    /    ELECTED PATHS");
            BudgetCells(186, "Term", "Reset", "Save", "Credit");
            for (int t = 1; t <= ElectionStudy.Terms; t++)
            {
                int y = 209 + 22 * (t - 1), i = 2 + (t - 1) * WealthStudy.Paths;
                if (t == wealthTerm) Fill(new Rect(16, y, 398, 21), Strip);
                BudgetCells(y, t == 2 ? "2   Cut" : t.ToString(), MealTotal(i), MealTotal(i+1), MealTotal(i+2));
            }
            for (int i = 0; i < 4; ++i)
                if (Click(16 + 101 * i, 94, "Term " + (i+1), 304)) wealthTerm = i+1;
            Fill(new Rect(16 + (wealthTerm - 1) * 101, 333, 94, 3), Gold);
            for (int i = 0; i < WealthStudy.Paths; i++)
                if (Click(16 + 67 * i, 63, wealthLabels[i], 345)) wealthPath = i;
            Fill(new Rect(16 + 67 * wealthPath, 374, 63, 3), Gold);
            int index = 2 + (wealthTerm - 1) * WealthStudy.Paths + wealthPath;
            var m = batch.Markets[index];
            if (batch.Arm <= index)
            {
                Row(402, "Term result", batch.Failure == null ? "Waiting for market close" : "Incomplete");
                return;
            }
            Section(391, "TERM " + wealthTerm + "    /    " + wealthLabels[wealthPath].ToUpperInvariant() +
                "    /    " + (m.Election.Elected ? "ELECTED" : "FIXED"));
            Row(417, "Policy", ElectionLabel(m.Policy) + "    /    " + m.Book.Eaten + " meals");
            BudgetCells(449, "Home", "Meals", "Cash", "Due", "Net", "Rank");
            int repaid = 0, borrowed = 0, debt = 0;
            for (int h = 0; h < 4; h++)
            {
                int rank = 1;
                for (int k = 0; k < 4; ++k) if (m.NetWorth(k) > m.NetWorth(h)) rank++;
                BudgetCells(472 + h * 22, (h+1).ToString(), m.Served(h).ToString(), m.Book.Cash(h).ToString(),
                    m.Book.Owed(h).ToString(), m.NetWorth(h).ToString(), rank.ToString());
                borrowed += m.Book.Borrowed(h);
                repaid += m.Book.Repaid(h);
                debt += m.Book.Owed(h);
            }
            Section(569, "CREDIT AND CAPITAL    /    TERM CLOSE");
            Row(596, "Bank", m.Book.Bank + " cash    /    " + debt + " receivable");
            Row(619, "Loan flows", repaid + " repaid    /    " + borrowed + " lent");
            Row(642, "Treasury", m.Book.Treasury + " credits left");
            Row(665, "Working capital", "North " + m.Capital(0) + "    /    South " + m.Capital(1));
            Row(688, "Warehouse", m.Book.Till(2) + " cash    /    " + m.Book.Stock(2) + " rations");
            GUI.Label(new Rect(16, 733, 398, 86),
                "Net is cash less debt. Rank 1 is highest. Shop capital includes stock at 3 credits each. A loan advances 8 for a meal and costs 9 next term. Final debt still counts.", prose);
            GUI.Label(new Rect(16, 822, 398, 81),
                "Reset starts fresh. Save carries funds and stock. Credit adds optional loans. The last three paths use credit with one fixed policy. Term 2 limits deliveries.", prose);
            Fill(new Rect(16, 911, 4, 36), Gold);
            GUI.Label(new Rect(26, 911, 388, 42), "No city account changes. Each term has outside income and supply. Browsing makes no calls.", prose);
        }

        private string MealTotal(int index)
        {
            return index < Firms.Arm ? Firms.Markets[index].Book.Eaten.ToString() : "-";
        }
    }
}
