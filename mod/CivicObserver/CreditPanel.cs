using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] creditNames = { "Plain", "Stop", "Grace", "Offer", "Line" };

        private void DrawCredit()
        {
            var batch = Firms;
            int count = creditNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "Can credit keep food moving?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    SIMULATED CREDIT    /    A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + creditNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "HOUSEHOLD MEALS    /    32 POSSIBLE PER TERM");
            BudgetCells(181, "Term", "Plain", "Stop", "Grace", "Offer", "Line");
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
            Fill(new Rect(16 + (plantPath+1)*66, 182, 2, 108), Gold);
            for (int p = 0; p < count; p++)
                if (Click(16 + p*81, 74, creditNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*81, 369, 74, 3), Gold);

            GUI.Label(new Rect(16, 826, 398, 76),
                "In term 2 all except Plain owe 48 after day 1 sales. The dock collects only cash above 8. " +
                "Stop blocks deliveries for arrears. Grace waives the block. Offer lets North choose a loan. " +
                "Line borrows if funded.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "The bank pays the warehouse directly. North owes the loan plus one on day 8, before held cash returns.", prose);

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
            int deliveries = 0;
            foreach (var day in m.History)
                if (day.Day >= 2) deliveries += day.Shops[0].Received;
            Section(384, creditNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    NORTH    /    " + (x.Face == 0 ? "NO BILL" : "BILL " + x.Face));
            Row(409, "Day 1 sales close", x.Day1Cash + " cash / " + x.OnTime + " paid / " + x.Overdue + " gap");
            Row(431, "Day 1 bank", m.Bridge.Bank + " cash / " + x.Decision + " / " + b.BridgePrincipal + " loan");
            Row(453, "Day 2 sales close", x.Day2Cash + " cash / " + x.Late + " paid / " + x.Loss + " dock loss");
            Fill(new Rect(16, 475, 398, 21), Strip);
            Row(475, "Warehouse gets", (x.Paid + b.BridgePrincipal) + " total / " + x.Paid + " North / " +
                b.BridgePrincipal + " bank");
            Row(497, "North days 2-8", deliveries + " units in / " + x.Blocked +
                (x.Blocked == 1 ? " day blocked" : " days blocked"));
            Row(519, "Day 8 collection", m.Bridge.Day8Cash + " cash / " + b.BridgeRepaid + " repaid / " +
                b.BridgeLoss + " bank loss");
            Row(541, "Closing cash", x.Closing + " North / " + b.Bank + " bank / " + b.Till(2) + " dock");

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
            Row(773, "North opening", x.Available + " usable / " + x.Restricted + " held / " + x.Released + " released");
            int peer = plantPath == 1 ? 0 : 1;
            var other = start + peer < batch.Arm ? batch.Markets[start + peer] : null;
            Row(795, "Meals vs " + creditNames[peer], other == null ? "Awaiting settlement" :
                "All " + b.Eaten + " vs " + other.Book.Eaten + "   /   Home " + (home+1) + " ate " +
                m.Served(home) + " vs " + other.Served(home));
        }
    }
}
