using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] wholesaleNames = { "Fixed", "Quote", "Talk", "Cost", "List", "Deal" };

        private void DrawWholesale()
        {
            var batch = Firms;
            int count = wholesaleNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "Who sets the wholesale price?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    SIMULATED WHOLESALE    /    A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + wholesaleNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "MEALS BOUGHT BY HOUSEHOLDS    /    32 POSSIBLE");
            BudgetCells(181, "Term", "Fixed", "Quote", "Talk", "Cost", "List", "Deal");
            for (int i = 0; i < 4; i++)
            {
                int y = 204 + 22*i;
                if (plantTerm == i+1) Fill(new Rect(16, y, 398, 21), Strip);
                var cells = new string[count+1];
                cells[0] = (i+1).ToString();
                for (int p = 0; p < count; p++)
                {
                    int k = 2 + i*count + p;
                    cells[p+1] = k < batch.Arm ? batch.Markets[k].Book.Eaten.ToString() : "-";
                }
                BudgetCells(y, cells);
                if (Click(16 + i*101, 94, "Term " + (i+1), 300)) plantTerm = i+1;
            }
            for (int p = 0; p < count; p++)
                if (Click(16 + p*67, 62, wholesaleNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*67, 369, 62, 3), Gold);
            int index = 2 + (plantTerm-1)*count + plantPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }

            var m = batch.Markets[index];
            var b = m.Book;
            Section(384, wholesaleNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    DOCK " + (m.Mill.Failed ? "FAILED" : "OPEN"));
            Fill(new Rect(16, 409, 398, 21), Strip);
            BudgetCells(409, "Shop", "Ask", "Buyer", "Seller", "Rate", "Order", "Filled", "Paid");
            for (int s = 0; s < 2; s++)
            {
                var c = m.Trade.Shops[s];
                BudgetCells(431 + 22*s, s == 0 ? "North" : "South", c.Quote > 0 ? c.Quote.ToString() : "-",
                    c.Bid == "counter" ? "bid " + (c.Quote - 1) : c.Bid, c.Answer, c.Rate > 0 ? c.Rate.ToString() : "-",
                    c.Requested.ToString(), c.Delivered.ToString(), c.Paid.ToString());
            }
            Row(477, "Dock margin", MarginsStudy.Credits(m.Mill.Margin2) + " local   /   " + b.Till(2) + " closing cash");
            Row(499, "Dock shifts", m.Plant.Slots + " posted   /   " + m.Plant.Hires + " filled   /   " + m.Plant.Payroll + " pay");
            Row(521, "Shop staff", m.Work.Headcount + " hired   /   " + m.Work.Payroll + " pay");
            Row(543, "Retail price", b.Eaten == 0 ? "No sales" : m.UnitPrice + " per meal on average");
            BudgetCells(569, "Home", "Job", "Wage", "Meals", "Spent", "Cash");
            for (int h = 0; h < 4; h++)
            {
                var person = m.Work.Workers[h];
                BudgetCells(592 + 22*h, (h+1).ToString(), person.Employer, person.Wage.ToString(),
                    m.Served(h).ToString(), m.PrivateSpend(h).ToString(), b.Cash(h).ToString());
                if (Click(16 + h*101, 94, "Home " + (h+1), 687)) plantHome = h;
            }
            Fill(new Rect(16 + plantHome*101, 716, 94, 3), Gold);
            int home = plantHome;
            var worker = m.Work.Workers[home];
            Row(729, "Home " + (home+1) + " vote", ElectionLabel(m.Election.Votes[home]) +
                (worker.Cut ? "   /   shop job cut" : "   /   no shop cut"));
            Row(751, "Wallet", worker.Opening + " start   /   " + b.Taxed(home) + " tax   /   " + b.Aid(home) + " aid");
            Row(773, "Debt", b.Repaid(home) + " repaid   /   " + b.WrittenOff(home) + " loss   /   " + b.Owed(home) + " due");
            int north = 0, south = 0;
            foreach (var day in m.History)
            {
                if (day.Shops[0].Stock == 0) north++;
                if (day.Shops[1].Stock == 0) south++;
            }
            Row(795, "No stock at close", "North " + north + " days   /   South " + south + " days");
            GUI.Label(new Rect(16, 826, 398, 76),
                "From term 2, inputs cost 8 per batch in Fixed, Quote and Talk, or 32 in Cost, List and Deal. " +
                "Fixed and Cost set a rate of 3. Elsewhere shops can accept or reject the ask. " +
                "Talk and Deal also allow a bid one credit lower.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "Simulated trade. Each shop can make one contract per term and pays only for deliveries.", prose);
        }
    }
}
