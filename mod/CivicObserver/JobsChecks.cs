using System;
using System.Linq;

namespace CivicObserver
{
    internal static class JobsChecks
    {
        private static readonly string[] paths = { "jobs", "invest", "forced", "full" };
        private static readonly string[] policies = { "none", "none", "target", "universal" };
        private static readonly int[] tax = { 0, 4, 12, 16 };

        // Cut all discretionary slots in term two, then reopen one and finally two.
        // Concentrate third-term orders at north so its receiving limit binds.
        private static string Pick(FirmMarket m, FirmRequest r, bool refuse)
        {
            int term = m.TermNumber, home = r.Actor % 4;
            if (r.Question == LocalModel.Question.FoodVote)
            {
                if (m.Policy != "pending" || m.Book.Journal.Count != 0 || m.History.Count != 0)
                    throw new InvalidOperationException("Trading before election");
                return policies[term - 1];
            }
            switch (r.Stage)
            {
                case "machine": return r.Actor == 0 ? "invest" : "retain";
                case "staff": return term == 2 ? "zero" : term == 3 || !r.Labels.Contains("two") ? "one" : "two";
                case "offer": return "low";
                case "reply": return term == 1 && refuse && home == 3 ? "leave" :
                    term == 1 && home < 2 ? "counter" : "accept";
                case "response": return home == 0 ? "match" : "stand";
                case "final": return "accept";
                case "price": return term == 0 ? "four" : "eight";
                case "forecast": return "two";
                case "order": return term != 3 ? "regular" : r.Actor == 1 ? "none" :
                    r.Labels.Contains("large") ? "large" : "regular";
                case "shop": case "retry": case "loan": return r.Labels.Contains("north") ? "north" : "south";
                default: throw new InvalidOperationException("Unknown jobs stage " + r.Stage);
            }
        }

        private static FirmBatch Play(int run, bool interrupt = false)
        {
            var b = JobsStudy.Create(run);
            while (!b.Done && b.Calls.Count < 3000)
            {
                if (interrupt && b.Arm == 2 && b.Current.Stage == "final") return b;
                b.Apply(new ModelAnswer { Selection = Pick(b.Markets[b.Arm], b.Current, run == 4) });
            }
            if (interrupt || !b.Done || b.Failure != null) throw new InvalidOperationException("Jobs run " + run);
            return b;
        }

        private static bool Accounts(FirmBatch b, int i)
        {
            var m = b.Markets[i];
            var work = m.Work;
            var book = m.Book;
            int term = (i - 2) / 4 + 1;
            var prior = term == 1 ? null : b.Markets[i - 4];
            var old = prior == null ? null : prior.Book;
            if (!book.Audit() || m.TermNumber != term || m.Election.Path != paths[(i - 2) % 4] ||
                m.History.Count != 8 || m.Policy != policies[term - 1] ||
                m.Election.Incumbent != (prior == null ? "-" : prior.Policy) ||
                book.Available + book.Eaten != 32 + (old == null ? 0 : old.Available)) return false;
            for (int h = 0; h < 4; h++)
            {
                var ballot = b.Uses[i][h];
                var w = work.Workers[h];
                if (ballot.Question != LocalModel.Question.FoodVote || ballot.Actor != h ||
                    ballot.Pick != m.Policy || m.Election.Votes[h] != ballot.Pick ||
                    ballot.Stage != (prior == null ? "prior" : "after")) return false;
                if (prior != null && (!ballot.Prompt.Contains("employer " + prior.Work.Workers[h].Employer +
                    ", wage " + old.Wages(h) + ", lost renewal " + (prior.Work.Workers[h].Cut ? "yes" : "no")) ||
                    !ballot.Prompt.Contains("debt written off " + old.WrittenOff(h)))) return false;
                int opening = old == null ? 8 + 4*h : old.Cash(h), due = old == null ? 0 : old.Owed(h);
                int paid = Math.Min(opening + w.Wage, due), free = opening + w.Wage - paid;
                if (w.Opening != opening || book.Wages(h) != w.Wage || (w.Wage == 0) != (w.Employer == "none") ||
                    book.Journal.Count(r => r.Kind == "Wage" && r.Home == h) != (w.Wage == 0 ? 0 : 1) ||
                    book.Repaid(h) != paid || book.WrittenOff(h) != due - paid ||
                    (paid < due && m.History.Any(d => d.Homes[h].Loan != "-")) ||
                    book.Taxed(h) != (m.Policy == "none" ? 0 : Math.Min(tax[h], free)) ||
                    book.Cash(h) != free - book.Taxed(h) + book.Borrowed(h) - m.PrivateSpend(h)) return false;
            }
            for (int s = 0; s < 2; s++)
            {
                var f = work.Firms[s];
                var hired = work.Workers.Where(w => w.Employer == (s == 0 ? "north" : "south")).ToArray();
                int till = old == null ? 144 : old.Till(s);
                if (f.Staff > f.Slots || f.Staff != hired.Length || f.Payroll != hired.Sum(w => w.Wage) ||
                    f.Capacity != Math.Min(4, 1 + f.Staff * (f.Machine ? 2 : 1)) ||
                    m.History.Any(d => d.Shops[s].Received > f.Capacity) ||
                    book.Till(s) != till - f.Payroll - f.Capex +
                        m.History.Sum(d => d.Shops[s].Revenue - 3*d.Shops[s].Received)) return false;
            }
            return book.Till(2) == (old == null ? 0 : old.Till(2)) + work.Firms.Sum(f => f.Capex) +
                3*m.History.Sum(d => d.Arrivals) && m.History.All(d => d.Homes.Sum(x => x.Cash) +
                d.Shops.Sum(s => s.Cash) + d.Wholesale + d.Treasury + d.Bank == 376);
        }

        internal static void Run(Action<bool, string> check)
        {
            var b = Play(1);
            var first = b.Markets[2].Work;
            check(b.Markets.Length == 18 && Enumerable.Range(2, 16).All(i => Accounts(b, i)) &&
                Enumerable.Range(3, 3).All(i => b.Uses[i].Select(r => r.Call).SequenceEqual(b.Uses[2].Select(r => r.Call))) &&
                b.Uses.Skip(6).SelectMany(trace => trace).Select(r => r.Call).Distinct().Count() ==
                    b.Uses.Skip(6).Sum(trace => trace.Count),
                "matched openings, path-specific votes, wages, taxes, loan settlements, goods and 376 cash throughout");
            check(first.Headcount == 4 && first.Firms.All(f => f.Slots == 2) &&
                first.Talks.Any(t => t.Home == 0 && t.Response == "match" && t.Wage == 32) &&
                first.Talks.Any(t => t.Home == 1 && t.Response == "stand" && t.Final == "accept" && t.Wage == 24),
                "matched counter commits the raise and a rejected counter leaves the original offer open");
            var cuts = b.Markets[6];
            check(cuts.Work.Workers.All(w => w.Cut && w.Wage == 0) && cuts.Book.Bank == 8 &&
                Enumerable.Range(0, 4).All(h => cuts.Book.WrittenOff(h) > 0 && cuts.Book.Owed(h) == 0) &&
                b.Markets[9].Work.Workers.Select(w => w.Employer).SequenceEqual(first.Workers.Select(w => w.Employer)),
                "four lost renewals lead to cash-only recoveries while full staffing retains incumbents");
            check(b.Markets[7].Work.Firms.Select(f => f.Capex).SequenceEqual(new[] { 24, 0 }) &&
                b.Markets[8].Work.Firms.All(f => f.Capex == 24) && !b.Uses[8].Any(r => r.Stage == "machine") &&
                b.Markets[12].Work.Firms.All(f => f.Machine && f.Capex == 0 && f.Staff == 1 && f.Capacity == 3) &&
                b.Markets[10].History.Max(d => d.Shops[0].Received) == 2 &&
                b.Markets[11].History.Max(d => d.Shops[0].Received) == 3,
                "optional and forced machines are paid once and raise actual receipts at equal staffing");

            var refusal = Play(4);
            var start = refusal.Markets[2];
            check(start.Work.Talks.Any(t => t.Home == 3 && t.Reply == "leave") && start.Work.Workers[3].Wage == 0 &&
                start.Book.Borrowed(3) == 8 && refusal.Markets[6].Book.WrittenOff(3) == 5 &&
                Enumerable.Range(2, 16).All(i => Accounts(refusal, i)),
                "a worker declining all offers buys on credit and defaults on five after the cuts");

            var wrong = new FirmMarket(new ElectionTerm(2, "jobs"), b.Markets[3], b.Markets[1], 0, 0, false, true);
            bool blocked = false;
            try { wrong.Run().First(); }
            catch (InvalidOperationException) { blocked = true; }
            check(blocked && wrong.Book.Journal.Count == 0 && wrong.History.Count == 0,
                "a completed term from another path cannot supply the next opening");

            var bad = Play(1, true);
            var opening = bad.Markets[2].Book;
            int calls = bad.Calls.Count, posted = opening.Journal.Count;
            bad.Apply(new ModelAnswer { Selection = "match" });
            bad.Apply(new ModelAnswer { Selection = "accept" });
            check(bad.Done && bad.Failure != null && bad.Calls.Count == calls && opening.Journal.Count == posted &&
                opening.Wages(0) == 32 && opening.Wages(1) == 0 && opening.Audit() &&
                bad.Markets.Skip(2).All(m => m.History.Count == 0),
                "invalid final answer and late acceptance cannot settle an unfinished negotiation or start trading");
        }
    }
}
