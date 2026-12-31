using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] bankingNames = { "Early", "Floor", "Late", "Both" };

        private void DrawBanking()
        {
            var batch = Firms;
            int count = bankingNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "When should the bank collect?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    SIMULATED BANKING    /    SETTING C", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + bankingNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "HOUSEHOLD MEALS    /    32 POSSIBLE PER TERM");
            BudgetCells(181, "Term", "Early", "Floor", "Late", "Both");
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
            Fill(new Rect(16 + (plantPath+1)*79, 182, 2, 108), Gold);
            for (int p = 0; p < count; p++)
                if (Click(16 + p*101, 94, bankingNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*101, 369, 94, 3), Gold);

            GUI.Label(new Rect(16, 826, 398, 76),
                "The term 2 bill arrives after day 1 sales and household loans. Floor and Both keep 8 available for a household. " +
                "Early and Floor collect before North gets its savings back. Late and Both collect afterward.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "The bank pays the warehouse directly. North owes the principal plus one on day 8.", prose);

            int start = 2 + (plantTerm-1)*count;
            int index = start + plantPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }

            var m = batch.Markets[index];
            var b = m.Book;
            var x = m.Invoices;
            int claim = b.BridgePrincipal == 0 ? 0 : b.BridgePrincipal + 1;
            string decision = x.Decision == "reserve" ? "floor binds" :
                x.Decision == "short" ? "short of cash" : x.Decision;
            Section(384, bankingNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    NORTH    /    " + (x.Face == 0 ? "NO BILL" : "BILL " + x.Face));
            Row(409, "Day 1 sales close", x.Day1Cash + " cash / " + x.OnTime + " paid / " + x.Overdue + " gap");
            Row(431, "Day 1 bank", m.Bridge.Bank + " cash / " + decision + " / " + b.BridgePrincipal + " loan");
            Row(453, "Warehouse", (x.Paid + b.BridgePrincipal) + " received / " + x.Loss + " loss / " +
                x.Blocked + (x.Blocked == 1 ? " day blocked" : " days blocked"));
            Fill(new Rect(16, 475, 398, 21), Strip);
            Row(475, "Day 8 North", m.Bridge.Day8Cash + " in till / " + b.Unlocked + " savings released");
            Row(497, "Day 8 sequence", claim == 0 ? "No bridge to collect" :
                plantPath < 2 ? "Collect, then release savings" : "Release savings, then collect");
            Row(519, "Bridge settlement", claim + " due / " + b.BridgeRepaid + " repaid / " + b.BridgeLoss + " bank loss");
            Row(541, "Closing cash", x.Closing + " North / " + b.Bank + " bank / " + b.Till(2) + " dock");

            BudgetCells(569, "Home", "Job", "Wage", "Meals", "Spent", "Cash");
            int borrowed = 0, losses = 0;
            for (int h = 0; h < 4; h++)
            {
                borrowed += b.Borrowed(h);
                losses += b.WrittenOff(h);
                var person = m.Work.Workers[h];
                BudgetCells(592 + 22*h, (h+1).ToString(), person.Employer, person.Wage.ToString(),
                    m.Served(h).ToString(), m.PrivateSpend(h).ToString(), b.Cash(h).ToString());
                if (Click(16 + h*101, 94, "Home " + (h+1), 687)) plantHome = h;
            }
            Fill(new Rect(16 + plantHome*101, 716, 94, 3), Gold);
            int home = plantHome;
            Row(729, "Home " + (home+1) + " vote", ElectionLabel(m.Election.Votes[home]) +
                (m.Work.Workers[home].Cut ? " / shop job cut" : " / no shop cut"));
            Row(751, "Home " + (home+1) + " debt", b.Borrowed(home) + " borrowed / " + b.Repaid(home) +
                " repaid / " + b.Owed(home) + " due");
            Row(773, "All home loans", borrowed + " borrowed / " + losses + " written off");
            int peer = plantPath == 0 ? 3 : 0;
            var other = start + peer < batch.Arm ? batch.Markets[start + peer] : null;
            Row(795, "Meals vs " + bankingNames[peer], other == null ? "Awaiting settlement" :
                "All " + b.Eaten + " vs " + other.Book.Eaten + "   /   Home " + (home+1) + " ate " +
                m.Served(home) + " vs " + other.Served(home));
        }
    }
}
