using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] reliabilityNames =
            { "Pilot", "Buyer", "Seller", "Both", "Old-", "Old+", "New-", "New+" };

        private void DrawReliability()
        {
            var batch = Firms;
            int count = reliabilityNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "Does wording change who eats?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    SIMULATED WHOLESALE    /    A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + reliabilityNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "MEALS BOUGHT BY HOUSEHOLDS    /    32 POSSIBLE");
            BudgetCells(181, "Term", "Pilot", "Buyer", "Seller", "Both", "Old-", "Old+", "New-", "New+");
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
                if (Click(16 + p*50, 48, reliabilityNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*50, 369, 48, 3), Gold);
            int start = 2 + (plantTerm-1)*count;
            int index = start + plantPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }

            var m = batch.Markets[index];
            var b = m.Book;
            Section(384, reliabilityNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
                "    /    DOCK " + (m.Mill.Failed ? "FAILED" : "OPEN"));
            Fill(new Rect(16, 409, 398, 21), Strip);
            BudgetCells(409, "Shop", "Ask", "Buyer", "Model", "Applied", "Rate", "Filled", "Paid");
            int counters = 0, changed = 0;
            for (int s = 0; s < 2; s++)
            {
                var c = m.Trade.Shops[s];
                if (c.Bid == "counter")
                {
                    counters++;
                    if (c.Proposal != c.Answer)
                    {
                        changed++;
                        Fill(new Rect(212, 431 + 22*s, 49, 21), Strip);
                    }
                }
                BudgetCells(431 + 22*s, s == 0 ? "North" : "South", c.Quote > 0 ? c.Quote.ToString() : "-",
                    c.Bid == "counter" ? "bid " + (c.Quote - 1) : c.Bid, c.Proposal, c.Answer,
                    c.Rate > 0 ? c.Rate.ToString() : "-", c.Delivered + "/" + c.Requested, c.Paid.ToString());
            }
            string rule = plantTerm == 1 ? "Fixed rate of 3" : counters == 0 ? "No counteroffers" : "Model replies applied";
            if (plantTerm == 2 && plantPath >= 4 && counters > 0)
                rule = (plantPath % 2 == 0 ? "Decline" : "Match") + "   /   " + changed + " of " + counters + " changed";
            Row(477, "Seller response", rule);
            Row(499, "Dock shifts", m.Plant.Slots + " posted   /   " + m.Plant.Hires + " filled   /   " + m.Plant.Output + " made");
            Row(521, "Dock costs", m.Plant.Payroll + " pay   /   " + (m.Plant.Hires*m.Mill.Price) + " inputs   /   " + m.Mill.PaidFee + " fee");
            Row(543, "Dock margin", MarginsStudy.Credits(m.Mill.Margin2) + " local   /   " + b.Till(2) + " closing cash");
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

            // Compare wording changes to Pilot, and each intervention to the opposite response.
            int peer = plantPath == 0 ? 3 : 0;
            if (plantPath >= 4) peer = plantPath % 2 == 0 ? plantPath+1 : plantPath-1;
            var other = start + peer < batch.Arm ? batch.Markets[start + peer] : null;
            Row(795, "Meals vs " + reliabilityNames[peer], other == null ? "Awaiting settlement" :
                "All " + b.Eaten + " vs " + other.Book.Eaten + "   /   Home " + (home+1) + " ate " +
                m.Served(home) + " vs " + other.Served(home));
            GUI.Label(new Rect(16, 826, 398, 76),
                "Pilot uses the original wording. Buyer, Seller and Both revise the wording for those roles. " +
                "Old uses Pilot wording and New uses Both. In term 2 only, - declines counteroffers and + matches them.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "Model shows the proposed reply. Filled shows delivered / requested. Shops pay only for deliveries.", prose);
        }
    }
}
