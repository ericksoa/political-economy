using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] liquidityNames =
            { "Thin", "Due", "Room", "Bill", "Thin2", "Due2", "Room2", "Bill2" };

        private void DrawLiquidity()
        {
            var batch = Firms;
            int count = liquidityNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "Can North pay its bill?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    SIMULATED LIQUIDITY    /    A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + liquidityNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "HOUSEHOLD MEALS    /    32 POSSIBLE PER TERM");
            BudgetCells(181, "Term", "Thin", "Due", "Room", "Bill", "Thin2", "Due2", "Room2", "Bill2");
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
            Fill(new Rect(60 + plantPath*44, 182, 2, 108), Gold);
            for (int p = 0; p < count; p++)
                if (Click(16 + p*50, 48, liquidityNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*50, 369, 48, 3), Gold);

            GUI.Label(new Rect(16, 826, 398, 76),
                "In term 2 North's working cash is capped at 10 in Thin and Due, or 38 in Room and Bill. " +
                "Due and Bill owe the warehouse 16. Held cash returns in term 3. " +
                "The 2 suffix changes only how North's term 2 goal is worded.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "Day 1 and 2 cash is shown before collection. Unpaid bills can block deliveries to North.", prose);

            int start = 2 + (plantTerm-1)*count;
            int index = start + plantPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }

            var m = batch.Markets[index];
            var b = m.Book;
            var bill = m.Invoices;
            var refill = m.Refills[0];
            var contract = m.Trade.Shops[0];
            int delivered = m.History[0].Shops[0].Received;
            Section(384, liquidityNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    NORTH SHOP CASH");
            Fill(new Rect(16, 409, 398, 21), Strip);
            BudgetCells(409, "Carried", "Held", "Released", "Working", "Payroll", "Close");
            BudgetCells(431, bill.Carried.ToString(), bill.Restricted.ToString(), bill.Released.ToString(),
                bill.Available.ToString(), m.Work.Firms[0].Payroll.ToString(), bill.Closing.ToString());
            string action = bill.Decision == "short" ? "short of cash" : bill.Decision;
            Row(453, "Storage invoice", bill.Face == 0 ? "No bill" : bill.Face + " due / " + action + " / " + bill.Early + " paid early");
            Row(475, "Day 1", bill.Day1Cash + " cash / " + bill.OnTime + " paid / " + bill.Overdue + " overdue");
            Row(497, "Day 2", bill.Day2Cash + " cash / " + bill.Late + " paid late / " + bill.Loss + " written off");
            Row(519, "Bill settlement", bill.Paid + " paid / " + bill.Blocked +
                (bill.Blocked == 1 ? " day blocked" : " days blocked"));
            Row(541, "Opening refill", refill.Requested + " of " + refill.Limit + " requested / " +
                delivered + " in / " + (delivered * refill.Rate) + " paid");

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
            Row(729, "Home " + (home+1) + " vote", ElectionLabel(m.Election.Votes[home]) +
                (m.Work.Workers[home].Cut ? " / shop job cut" : " / no shop cut"));
            Row(751, "Household debt", b.Repaid(home) + " repaid / " + b.WrittenOff(home) + " loss / " + b.Owed(home) + " due");
            Row(773, "North wholesale", contract.Rate == 0 ? "No contract" :
                contract.Rate + " per unit / " + contract.Delivered + " in / " + contract.Paid + " paid");

            // Compare the same cash restriction and wording with the opposite bill assignment.
            int peer = plantPath % 2 == 0 ? plantPath+1 : plantPath-1;
            var other = start + peer < batch.Arm ? batch.Markets[start + peer] : null;
            Row(795, "Meals vs " + liquidityNames[peer], other == null ? "Awaiting settlement" :
                "All " + b.Eaten + " vs " + other.Book.Eaten + "   /   Home " + (home+1) + " ate " +
                m.Served(home) + " vs " + other.Served(home));
        }
    }
}
