using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private int jobsTerm, jobsPath, jobsHome;
        private static readonly string[] jobLabels = { "Hiring", "Optional", "Forced", "Max slots" };

        private void DrawJobs()
        {
            var batch = Firms;
            GUI.Label(new Rect(16, 48, 300, 28), "Who earns a wage?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    SIMULATED JOBS    /    MENU A", accent);
            Row(106, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "Four terms complete" : (batch.Arm < 2 ? "Practice " + (batch.Arm + 1) :
                "Term " + batch.Markets[batch.Arm].TermNumber + " / " + jobLabels[(batch.Arm-2) % 4])
                + " / " + batch.Current.Stage);
            Row(128, "Model", batch.Calls.Count + " calls / " + batch.Reused + " shared replies");
            Section(155, "JOBS FILLED OUT OF FOUR    /    EIGHT DAYS PER TERM");
            BudgetCells(181, "Term", "Hiring", "Option", "Forced", "Max");
            for (int i = 0; i < 4; i++)
            {
                int first = 2 + i * JobsStudy.Paths;
                int y = 204 + 22 * i;
                if (jobsTerm == i+1) Fill(new Rect(16, y, 398, 21), Strip);
                BudgetCells(y, i == 1 ? "2   Cut" : (i+1).ToString(), JobCount(first), JobCount(first+1),
                    JobCount(first+2), JobCount(first+3));
                if (Click(16 + i * 101, 94, "Term " + (i+1), 300)) jobsTerm = i+1;
                if (Click(16 + i * 101, 94, jobLabels[i], 340)) jobsPath = i;
            }
            Fill(new Rect(16 + (jobsTerm-1)*101, 329, 94, 3), Gold);
            Fill(new Rect(16 + jobsPath*101, 369, 94, 3), Gold);
            int index = 2 + (jobsTerm-1)*JobsStudy.Paths + jobsPath;
            if (index >= batch.Arm)
            {
                Row(396, "Term", batch.Failure == null ? "Waiting for settlement" : "Incomplete");
                return;
            }
            var m = batch.Markets[index];
            var w = m.Work;
            var a = w.Firms[0];
            var b = w.Firms[1];
            Section(384, jobLabels[jobsPath].ToUpperInvariant() + "    /    TERM " + jobsTerm +
                "    /    " + ElectionLabel(m.Policy).ToUpperInvariant());
            BudgetCells(409, "Shop", "Slots", "Hired", "Pay", "Kit", "Intake");
            JobStore(433, "North", a);
            JobStore(455, "South", b);
            Row(478, "Pay / meals", w.Payroll + " wages   /   " + m.Book.Eaten + " meals");
            Row(501, "Public / bank", m.Book.Treasury + " public   /   " + m.Book.Bank + " bank cash");
            Section(527, "HOUSEHOLDS    /    LOSS IS DEBT WRITTEN OFF");
            BudgetCells(552, "Home", "Job", "Wage", "Ate", "Due", "Loss");
            for (int h = 0; h < 4; ++h)
            {
                var worker = w.Workers[h];
                BudgetCells(574 + h*22, (h+1).ToString(), worker.Employer, worker.Wage.ToString(),
                    m.Served(h).ToString(), m.Book.Owed(h).ToString(), m.Book.WrittenOff(h).ToString());
                if (Click(16 + h*101, 94, "Home " + (h+1), 669)) jobsHome = h;
            }
            Fill(new Rect(16 + jobsHome*101, 698, 94, 3), Gold);
            int who = jobsHome;
            var person = w.Workers[who];
            Row(711, "Vote / renewal", ElectionLabel(m.Election.Votes[who]) +
                (person.Cut ? "   /   prior job cut" : "   /   no cut"));
            Row(734, "Cash in / out", person.Opening + " start   /   " + m.Book.Cash(who) + " end");
            Row(757, "Debt / tax", m.Book.Repaid(who) + " repaid   /   " + m.Book.Taxed(who) + " tax");
            int yTalk = 781;
            foreach (var t in w.Talks)
            {
                if (t.Home != who) continue;
                string counter = t.Response == "-" ? "" : " / " + t.Response;
                string final = t.Final == "-" ? "" : " / " + t.Final;
                Row(yTalk, t.Shop + " " + t.Offer, t.Reply + counter + final + " = " + t.Wage);
                yTalk += 23;
            }
            if (yTalk == 781) Row(781, "Negotiation", "No offer");
            GUI.Label(new Rect(16, 842, 398, 54), "Kit is a machine. Intake is maximum units per day before delivery limits. A counter adds 8. Shops fund each accepted wage.", prose);
            Fill(new Rect(16, 911, 4, 35), Gold);
            GUI.Label(new Rect(26, 911, 388, 42), "Model jobs only. No native employer or account changes. Browsing makes no calls.", prose);
        }

        private string JobCount(int index)
        {
            return index < Firms.Arm ? Firms.Markets[index].Work.Headcount.ToString() : "-";
        }

        private void JobStore(int y, string labelText, JobsBook.Firm firm)
        {
            BudgetCells(y, labelText, firm.Slots.ToString(), firm.Staff.ToString(), firm.Payroll.ToString(),
                firm.Machine ? "yes" : "no", firm.Capacity.ToString());
        }
    }
}
