using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] debtNames = { "8", "Gap", "8F", "GF", "8P", "GP", "8B", "GB", "Off" };

        private void DrawDebt()
        {
            var batch = Firms;
            int count = debtNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "How much should a home borrow?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    HOUSEHOLD DEBT    /    SETTING A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + debtNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "HOUSEHOLD MEALS    /    32 POSSIBLE PER TERM");
            BudgetCells(181, "Term", "8", "Gap", "8F", "GF", "8P", "GP", "8B", "GB", "Off");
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
            Fill(new Rect(16 + (plantPath+1)*39, 182, 2, 108), Gold);
            for (int p = 0; p < count; p++)
                if (Click(16 + p*44, 42, debtNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*44, 369, 42, 3), Gold);

            GUI.Label(new Rect(16, 826, 398, 76),
                "8 lends eight credits. Gap or G covers just the meal shortfall. F removes the fee. " +
                "P protects 8 at repayment. B does both. Off stops new loans. " +
                "A write-off blocks borrowing for that term.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "New rules start on term 2, day 2. Earlier loans still require repayment of 9 with no protection.", prose);

            int start = 2 + (plantTerm-1)*count;
            int index = start + plantPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }

            var m = batch.Markets[index];
            var b = m.Book;
            int offers = 0, waits = 0, draws = 0, principal = 0, fees = 0, due = 0, paid = 0, loss = 0;
            int[] offered = new int[4], declined = new int[4];
            for (int h = 0; h < 4; h++)
            {
                foreach (var day in m.History)
                {
                    string loan = day.Homes[h].Loan;
                    if (loan != "-") offered[h]++;
                    if (loan == "wait") declined[h]++;
                }
                offers += offered[h];
                waits += declined[h];
                if (b.Borrowed(h) > 0) draws++;
                principal += b.Borrowed(h);
                due += b.Owed(h);
                paid += b.Repaid(h);
                loss += b.WrittenOff(h);
            }
            foreach (var receipt in b.Journal)
                if (receipt.Kind == "Borrow") fees += receipt.Fee;

            string rule = plantTerm == 1 ? "eight" : m.Election.Path;
            string terms = rule == "cashonly" ? "No new loans" :
                (DebtStudy.Gap(rule) ? "Meal shortfall" : "8 credits") + (DebtStudy.Fee(rule) == 0 ? " / no fee" : " / fee 1");
            Section(384, "PATH " + debtNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    HOUSEHOLD LOANS");
            Row(409, plantTerm == 2 ? "From day 2" : "New loans", terms);
            Row(431, "On these loans", rule == "cashonly" ? "-" :
                DebtStudy.Protection(rule) == 8 ? "Keep up to 8 at repayment" : "No protected cash");
            Row(453, "Term decisions", offers + " offers / " + waits + " waits / " + draws + " draws");
            Fill(new Rect(16, 475, 398, 21), Strip);
            Row(475, "New debt", principal + " principal + " + fees + " fees / " + due + " due");
            Row(497, "Prior debt", paid + " collected / " + loss + " written off");
            Row(519, "Bank at close", b.Bank + " cash / " + b.BridgePrincipal + " bridge / " + b.BridgeLoss + " loss");
            int peer = plantPath == 0 ? 1 : 0;
            var other = start + peer < batch.Arm ? batch.Markets[start + peer] : null;
            Row(541, "Meals vs " + debtNames[peer], other == null ? "Awaiting settlement" :
                b.Eaten + " vs " + other.Book.Eaten + " this term");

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
            Row(729, "Home " + (home+1) + " loans", offered[home] + " offers / " + declined[home] +
                " waits / " + b.Borrowed(home) + " borrowed");
            Row(751, "Home debt", b.Repaid(home) + " repaid / " + b.WrittenOff(home) + " loss / " + b.Owed(home) + " due");
            Row(773, "Vote / renewal", ElectionLabel(m.Election.Votes[home]) +
                (m.Work.Workers[home].Cut ? " / shop job cut" : " / no shop cut"));
            Row(795, "Home vs " + debtNames[peer], other == null ? "Awaiting settlement" :
                "Meals " + m.Served(home) + " vs " + other.Served(home) + " / due " +
                b.Owed(home) + " vs " + other.Book.Owed(home));
        }
    }
}
