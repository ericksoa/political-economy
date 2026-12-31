using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private static readonly string[] qualityNames = { "Normal", "Facts", "Cycle", "Blend" };

        private static string QualityScoring(FirmBatch batch, int index)
        {
            int choices = 0, calls = 0;
            long input = 0;
            foreach (var q in batch.Uses[index])
            {
                if (q.Stage != "quote" && q.Stage != "bid" && q.Stage != "answer") continue;
                var answer = batch.Calls[q.Call - 1];
                choices++;
                calls += answer.Samples == null ? 1 : answer.Samples.Length;
                // The logical answer already includes all rotations' token counts.
                input = input < 0 || answer.Input < 0 ? -1 : input + answer.Input;
            }
            return choices + " choices / " + calls + " calls / " +
                (input < 0 ? "input unknown" : input + " input tokens");
        }

        private void DrawQuality()
        {
            var batch = Firms;
            int count = qualityNames.Length;
            GUI.Label(new Rect(16, 48, 310, 28), "How do choices affect meals?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    FICTIONAL MARKET    /    SETTING A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + qualityNames[(batch.Arm-2) % count])
                + " / " + batch.Current.Stage);
            Row(128, "Logical choices", batch.Calls.Count + " fresh / " + batch.Reused + " shared replies");

            Section(155, "HOUSEHOLD MEALS    /    32 POSSIBLE PER TERM");
            BudgetCells(181, "Term", "Normal", "Facts", "Cycle", "Blend");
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
                if (Click(16 + p*101, 94, qualityNames[p], 340)) plantPath = p;
            Fill(new Rect(16 + (plantPath+1)*79, 182, 2, 108), Gold);
            Fill(new Rect(16 + (plantTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + plantPath*101, 369, 94, 3), Gold);

            GUI.Label(new Rect(16, 826, 398, 76),
                "Normal uses prose. Facts uses standard fields. Cycle averages scores across rotations of the options. " +
                "Blend combines Facts and Cycle. Negotiations count quotes, bids and replies for this term and path.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "Session timing includes all model calls. These trades use fictional accounts only. No city cash moves.", prose);

            int start = 2 + (plantTerm-1)*count;
            int index = start + plantPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }

            var m = batch.Markets[index];
            var b = m.Book;
            Section(384, qualityNames[plantPath].ToUpperInvariant() + "    /    TERM " + plantTerm +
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
            Row(477, "Negotiations", QualityScoring(batch, index));
            Row(499, "Dock shifts", m.Plant.Slots + " posted / " + m.Plant.Hires + " filled / " + m.Plant.Output + " made");
            Row(521, "Dock costs", m.Plant.Payroll + " pay / " + (m.Plant.Hires*m.Mill.Price) + " inputs / " +
                m.Mill.PaidFee + " fee");
            Row(543, "Dock margin", MarginsStudy.Credits(m.Mill.Margin2) + " local / " + b.Till(2) + " closing cash");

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
            var normal = batch.Markets[start];
            Row(795, "Meals vs Normal", "All " + b.Eaten + " vs " + normal.Book.Eaten + " / Home " +
                (home+1) + " ate " + m.Served(home) + " vs " + normal.Served(home));
        }
    }
}
