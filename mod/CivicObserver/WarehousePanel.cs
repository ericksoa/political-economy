using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private int plantTerm, plantPath, plantHome;
        private static readonly string[] supplyNames = { "Retain", "Limited", "Work", "Owner", "Shared" };

        private void DrawWarehouse()
        {
            var batch = Firms;
            GUI.Label(new Rect(16, 48, 305, 28), "Where does the money go?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    SIMULATED WAREHOUSE    /    A", accent);
            int count = supplyNames.Length;
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + supplyNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "MEALS PER TERM    /    32 POSSIBLE");
            BudgetCells(181, "Term", "Retain", "Limited", "Work", "Owner", "Shared");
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
                if (Click(16 + p*81, 74, supplyNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*81, 369, 74, 3), Gold);
            int index = 2 + (plantTerm-1)*count + plantPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }
            var m = batch.Markets[index];
            var b = m.Book;
            var w = m.Plant;
            Section(385, supplyNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    " + ElectionLabel(m.Policy).ToUpperInvariant());
            Row(411, "Warehouse", w.Opening + " start   /   " + m.WholesaleSales + " sales   /   " + b.Till(2) + " end");
            Row(434, "Costs / payout", b.Inputs + " inputs   /   " + w.Payroll + " pay   /   " + w.Dividends + " div");
            Row(457, "Dock shifts", w.Hires + " of " + w.Slots + " filled    /    " + w.Output + " made");
            Row(480, "Supply", w.Outside + " outside    /    " + b.Stock(2) + " left at dock");
            Row(503, "Cash held", b.Till(WarehouseBook.Supplier) + " supplier   /   " + b.Bank + " bank   /   " + b.Treasury + " public");
            Section(531, "HOUSEHOLDS    /    DIV IS A CASH DIVIDEND");
            BudgetCells(556, "Home", "Job", "Wage", "Div", "Meals", "Cash");
            for (int h = 0; h < 4; h++)
            {
                var person = m.Work.Workers[h];
                BudgetCells(579 + 22*h, (h+1).ToString(), person.Employer, person.Wage.ToString(),
                    b.Dividend(h).ToString(), m.Served(h).ToString(), b.Cash(h).ToString());
                if (Click(16 + h*101, 94, "Home " + (h+1), 675)) plantHome = h;
            }
            Fill(new Rect(16 + plantHome*101, 704, 94, 3), Gold);
            int home = plantHome;
            var worker = m.Work.Workers[home];
            Row(717, "Vote / job", ElectionLabel(m.Election.Votes[home]) +
                (worker.Cut ? "   /   shop job cut" : "   /   no shop cut"));
            Row(740, "Wallet", worker.Opening + " start   /   " + m.PrivateSpend(home) + " spent   /   " + b.Taxed(home) + " tax");
            Row(763, "Debt", b.Repaid(home) + " repaid   /   " + b.WrittenOff(home) + " loss   /   " + b.Owed(home) + " due");
            Row(786, "Shops", m.Work.Headcount + " staff   /   " + m.Work.Payroll + " pay   /   " + b.Eaten + " meals sold");
            GUI.Label(new Rect(16, 821, 398, 70), "Retain imports 32. Others import 16 after term 1. Work adds paid shifts. Owner pays Home 4. Shared splits dividends equally.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42), "Simulated accounts only. No city payments. Browsing makes no calls.", prose);
        }
    }
}
