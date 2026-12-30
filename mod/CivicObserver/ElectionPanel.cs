using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private int electionTerm, electionPath;
        private static readonly string[] electionLabels = { "Receipts", "Name", "No tax", "Target", "All" };

        private static string ElectionLabel(string code)
        {
            if (code == "universal") return "All";
            if (code == "none") return "No tax";
            return code == "target" ? "Target" : "-";
        }

        private void DrawElection()
        {
            var batch = Firms;
            GUI.Label(new Rect(16, 48, 300, 28), "Binding elections", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B   /   FOUR TERMS   /   SIMULATED CITY", accent);
            Row(107, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " +
                electionLabels[(batch.Arm - 2) % ElectionStudy.Paths]) + " / " + batch.Current.Stage);
            Row(129, "Model", batch.Calls.Count + " calls / " + batch.Reused + " matched replies");
            Section(163, "ELECTED PLATFORMS   /   EIGHT DAYS PER TERM");
            BudgetCells(189, "Term", "Receipts", "Name", "Supply");
            for (int t = 1; t <= ElectionStudy.Terms; ++t)
            {
                int i = 2 + (t - 1) * ElectionStudy.Paths;
                int y = 213 + 22 * (t - 1);
                if (t == electionTerm) Fill(new Rect(16, y, 398, 21), Strip);
                BudgetCells(y, t.ToString(), ElectionLabel(batch.Markets[i].Policy),
                    ElectionLabel(batch.Markets[i + 1].Policy), t == 2 ? "Cut" : "Normal");
            }
            for (int i = 0; i < 4; ++i)
                if (Click(16 + i * 101, 94, "Term " + (i + 1), 311)) electionTerm = i + 1;
            Fill(new Rect(16 + (electionTerm - 1) * 101, 340, 94, 3), Gold);
            for (int i = 0; i < 5; ++i)
                if (Click(16 + i * 80, 77, electionLabels[i], 352)) electionPath = i;
            Fill(new Rect(16 + electionPath * 80, 381, 77, 3), Gold);
            int index = 2 + (electionTerm - 1) * ElectionStudy.Paths + electionPath;
            var m = batch.Markets[index];
            if (batch.Arm <= index)
            {
                Row(408, "Term result", batch.Failure == null ? "Waiting for market close" : "Incomplete");
                return;
            }
            var e = m.Election;
            Section(398, "TERM " + electionTerm + "   /   " + electionLabels[electionPath].ToUpperInvariant() +
                "   /   " + (e.Elected ? "ELECTED" : "FIXED"));
            Row(425, "In force", ElectionLabel(m.Policy) + (e.Tied ? " / tie, Home " + electionTerm + " decides" :
                e.Elected ? " / most votes" : " / no vote"));
            Row(448, "Incumbent", ElectionLabel(e.Incumbent));
            Row(471, "Meals / price", m.Book.Eaten + " of 32   /   " + m.UnitPrice + " gross per sale");
            int tax = 0;
            for (int h = 0; h < 4; h++) tax += m.Book.Taxed(h);
            Row(494, "Treasury", tax + " tax / " + (tax - m.Book.Treasury) + " aid / " + m.Book.Treasury + " left");
            Section(526, "LAST MEALS   /   CURRENT VOTE AND OUTCOME");
            BudgetCells(555, "Home", "Last", "Vote", "Ate", "Aid", "Cash");
            for (int h = 0; h < 4; h++)
            {
                string last = electionTerm == 1 ? "-" : batch.Markets[index - ElectionStudy.Paths].Served(h).ToString();
                BudgetCells(579 + h * 23, (h + 1).ToString(), last, e.Elected ? ElectionLabel(e.Votes[h]) : "-",
                    m.Served(h).ToString(), m.Book.Aid(h).ToString(), m.Book.Cash(h).ToString());
            }
            GUI.Label(new Rect(16, 685, 398, 116),
                "Each home votes once. Receipts shows voters the last policy and their own outcomes. Name shows only the last policy. The last three tabs hold one policy fixed. Last is for the reader, even when the voter cannot see it.", prose);
            GUI.Label(new Rect(16, 804, 398, 89),
                "Target pays 4 per meal for Home 1. All pays 1 for everyone. Both raise 32 credits. Wallets reset each term. The delivery cut occurs only on days 4 and 5 of term 2.", prose);
            Fill(new Rect(16, 911, 4, 36), Gold);
            GUI.Label(new Rect(26, 911, 388, 42),
                "The vote governs this model only. Browsing never changes the ballot or city accounts.", prose);
        }
    }
}
