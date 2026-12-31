using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] refillNames =
            { "Prose", "Fields", "Request", "Costed", "Choose", "Budget" };

        private void DrawRefill()
        {
            var batch = Firms;
            int count = refillNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "What does a refill cost?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    FICTIONAL MARKET    /    SETTING A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + refillNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "HOUSEHOLD MEALS    /    32 POSSIBLE PER TERM");
            BudgetCells(181, "Term", "Prose", "Fields", "Request", "Costed", "Choose", "Budget");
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
                if (Click(16 + p*67, 62, refillNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantPath+1)*56, 182, 2, 108), Gold);
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*67, 369, 62, 3), Gold);

            GUI.Label(new Rect(16, 826, 398, 76),
                "Max A and Max C show the most a refill could cost before wages at the ask or a matched counter. " +
                "Limit is affordable units after wages. Req, In and Paid show opening units requested, units received " +
                "and credits paid. Term totals include refills.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "After term 1, Choose and Budget let shops pick the refill. Other paths request it automatically.", prose);

            int index = 2 + (plantTerm-1)*count + plantPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }

            var m = batch.Markets[index];
            var b = m.Book;
            Section(384, refillNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    OPENING REFILL");
            Fill(new Rect(16, 409, 398, 21), Strip);
            BudgetCells(409, "Shop", "Ask", "Max A", "Max C", "Rate", "Limit", "Choice");
            Fill(new Rect(16, 477, 398, 21), Strip);
            BudgetCells(477, "Shop", "Req", "In", "Paid", "Term in", "Term pay", "Staff");
            int requested = 0, received = 0, paid = 0;
            for (int s = 0; s < 2; s++)
            {
                string name = s == 0 ? "North" : "South";
                var r = m.Refills[s];
                var contract = m.Trade.Shops[s];
                int units = m.History[0].Shops[s].Received;
                int cost = units * r.Rate;
                requested += r.Requested;
                received += units;
                paid += cost;
                BudgetCells(431 + 22*s, name, r.Ask > 0 ? r.Ask.ToString() : "-",
                    r.AcceptMax.ToString(), r.CounterMax.ToString(), r.Rate > 0 ? r.Rate.ToString() : "-",
                    r.Limit.ToString(), r.Choice);
                BudgetCells(499 + 22*s, name, r.Requested.ToString(), units.ToString(), cost.ToString(),
                    contract.Delivered.ToString(), contract.Paid.ToString(), m.Work.Firms[s].Staff.ToString());
            }
            Row(543, "Opening total", requested + " requested / " + received + " filled / " + paid + " paid");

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
                (worker.Cut ? " / shop job cut" : " / no shop cut"));
            Row(751, "Wallet", worker.Opening + " start / " + b.Taxed(home) + " tax / " + b.Aid(home) + " aid");
            Row(773, "Debt", b.Repaid(home) + " repaid / " + b.WrittenOff(home) + " loss / " + b.Owed(home) + " due");
            Row(795, "Term jobs", m.Work.Headcount + " shop / " + m.Plant.Hires + " dock / " +
                (m.Work.Payroll + m.Plant.Payroll) + " wages");
        }
    }
}
