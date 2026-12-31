using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] marginNames = { "Auto", "Plan", "Dear", "Press", "Force", "Shock" };

        private void DrawMargins()
        {
            var batch = Firms;
            int count = marginNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "Can production pay?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    SIMULATED PRODUCTION    /    A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + marginNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "LOCAL OPERATING RESULT    /    BEFORE INVESTMENT");
            BudgetCells(181, "Term", "Auto", "Plan", "Dear", "Press", "Force", "Shock");
            for (int i = 0; i < 4; i++)
            {
                int y = 204 + 22*i;
                if (plantTerm == i+1) Fill(new Rect(16, y, 398, 21), Strip);
                var cells = new string[count+1];
                cells[0] = (i+1).ToString();
                for (int p = 0; p < count; p++)
                {
                    int k = 2 + i*count + p;
                    cells[p+1] = k < batch.Arm ? MarginsStudy.Credits(batch.Markets[k].Mill.Margin2) : "-";
                }
                BudgetCells(y, cells);
                if (Click(16 + i*101, 94, "Term " + (i+1), 300)) plantTerm = i+1;
            }
            for (int p = 0; p < count; p++)
                if (Click(16 + p*67, 62, marginNames[p], 340)) plantPath = p;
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
            var w = m.Plant;
            var f = m.Mill;
            Section(384, marginNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    " + (f.Failed ? "FAILED" : "OPEN") + (f.Machine ? "    /    PRESS" : "    /    MANUAL"));
            Row(407, "Dock cash", w.Opening + " start   /   " + m.WholesaleSales + " sales   /   " + b.Till(2) + " end");
            Row(429, "Shifts", f.Capacity + " funded   /   " + w.Slots + " posted   /   " + w.Hires + " filled");
            Row(451, "Spending", w.Payroll + " pay   /   " + (w.Hires*f.Price) + " inputs   /   " + f.PaidFee + " fee");
            Row(473, "Investment", f.Capex + " press   /   " + w.Output + " units made");
            Row(495, "Sold units", f.FreeSold + " free origin   /   " + f.LocalSold + " local");
            Row(517, "Unsold", b.Stock(2) + " units   /   " + MarginsStudy.Credits(f.Stock2) + " cost");
            Row(539, "Local result", (f.LocalSold*3) + " - " + MarginsStudy.Credits(f.Cogs2) +
                " - " + f.PaidFee + " = " + MarginsStudy.Credits(f.Margin2));
            BudgetCells(569, "Home", "Job", "Wage", "Meals", "Cash", "Due");
            for (int h = 0; h < 4; h++)
            {
                var person = m.Work.Workers[h];
                BudgetCells(592 + 22*h, (h+1).ToString(), person.Employer, person.Wage.ToString(),
                    m.Served(h).ToString(), b.Cash(h).ToString(), b.Owed(h).ToString());
                if (Click(16 + h*101, 94, "Home " + (h+1), 687)) plantHome = h;
            }
            Fill(new Rect(16 + plantHome*101, 716, 94, 3), Gold);
            var worker = m.Work.Workers[plantHome];
            Row(729, "Vote / job", ElectionLabel(m.Election.Votes[plantHome]) +
                (worker.Cut ? "   /   shop job cut" : "   /   no shop cut"));
            Row(751, "Wallet", worker.Opening + " start   /   " + m.PrivateSpend(plantHome) + " spent   /   " +
                b.WrittenOff(plantHome) + " loss");
            Row(773, "Market", b.Eaten + " meals   /   " + b.Till(3) + " supplier cash");
            GUI.Label(new Rect(16, 809, 398, 90), "Auto posts all affordable shifts. Plan lets AI choose. Dear and Shock raise input costs for Plan and Auto. Press allows investment. Force requires it if funded.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42), "Simulated accounts only. Local sales less cost of units sold and the operating fee.", prose);
        }
    }
}
