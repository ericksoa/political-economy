using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] capacityNames = { "Joint", "Base", "Words", "Math", "Both", "Codes" };
        private static readonly string[] capacityCases = { "Pick a shop or wait.", "Ask about borrowing first.",
            "Describe both outcomes in parallel.", "Show repayment examples.",
            "Use parallel descriptions and examples.", "Use Both with options a and b." };

        private void DrawCapacity()
        {
            var batch = Firms;
            int count = capacityNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "Can the household repay?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    LOAN CAPACITY    /    SETTING A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + capacityNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "HOUSEHOLD MEALS    /    32 POSSIBLE PER TERM");
            BudgetCells(181, "Term", "Joint", "Base", "Words", "Math", "Both", "Codes");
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
            Fill(new Rect(16 + (plantPath+1)*56, 182, 2, 108), Gold);
            for (int p = 0; p < count; p++)
                if (Click(16 + p*67, 63, capacityNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*67, 369, 63, 3), Gold);

            GUI.Label(new Rect(16, 826, 398, 76),
                capacityNames[plantPath] + " / " + capacityCases[plantPath] +
                " From term 2 day 2, all paths except Joint ask about borrowing before choosing between two shops. " +
                "One-store offers stay the same. Borrow 8 and owe 9 next term.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "A wage of 0 or 16 is an example. Future pay is uncertain. The table shows actual pay in the fictional market.", prose);

            int start = 2 + (plantTerm-1)*count;
            int index = start + plantPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }

            var m = batch.Markets[index];
            var b = m.Book;
            int draws = 0, waits = 0, studyDraws = 0, studyWaits = 0;
            int principal = 0, paid = 0, loss = 0, defaults = 0, debt = 0;
            int[] offered = new int[4], declined = new int[4];
            for (int h = 0; h < 4; h++)
            {
                foreach (var day in m.History)
                {
                    string loan = day.Homes[h].Loan;
                    if (loan == "-") continue;
                    offered[h]++;
                    bool active = DebtStudy.Active(plantTerm, day.Day);
                    if (loan == "wait")
                    {
                        declined[h]++;
                        waits++;
                        if (active) studyWaits++;
                    }
                    else
                    {
                        draws++;
                        if (active) studyDraws++;
                    }
                }
                principal += b.Borrowed(h);
                paid += b.Repaid(h);
                loss += b.WrittenOff(h);
                if (b.WrittenOff(h) > 0) defaults++;
                debt += b.Owed(h);
            }

            int gates = 0, takes = 0;
            foreach (var q in batch.Uses[index])
            {
                if (!DebtStudy.Active(plantTerm, q.Day)) continue;
                if (q.Stage == "loanGate") gates++;
                if (q.Stage == "loanStore") takes++;
            }

            Section(384, capacityNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    HOUSEHOLD CREDIT");
            Row(409, "Whole term", (draws+waits) + " offers / " + waits + " waits / " + draws + " draws");
            Row(431, "Study turns", (studyDraws+studyWaits) + " offers / " + studyWaits + " waits / " + studyDraws + " draws");
            Fill(new Rect(16, 453, 398, 21), Strip);
            Row(453, "Two-store gates", gates + " gates / " + takes + " takes / " + (gates-takes) + " waits");
            Row(475, "New loans", principal + " principal / " + (debt-principal) + " fees / " + debt + " due");
            Row(497, "Prior loans", paid + " paid / " + loss + " lost / " + defaults + " defaults");
            Row(519, "Bank", b.Bank + " closing cash / " + b.BridgePrincipal + " lent to North");
            int peer = plantPath == 1 ? 0 : 1;
            var other = start + peer < batch.Arm ? batch.Markets[start + peer] : null;
            Row(541, "Meals vs " + capacityNames[peer], other == null ? "Awaiting settlement" :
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
            Row(795, "Home vs " + capacityNames[peer], other == null ? "Awaiting settlement" :
                "Meals " + m.Served(home) + " vs " + other.Served(home) + " / due " +
                b.Owed(home) + " vs " + other.Book.Owed(home));
        }
    }
}
