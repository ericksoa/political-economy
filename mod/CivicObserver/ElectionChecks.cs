using System;
using System.Linq;

namespace CivicObserver
{
    internal static class ElectionChecks
    {
        private static readonly string[] paths = { "receipt", "info", "none", "target", "universal" };
        // Shared first election. Then contrast three chair decisions with a
        // 2-1-1 plurality against the chair, a majority and unanimity.
        private static readonly string[][] receipt = {
            new[] { "target", "none", "target", "none" },
            new[] { "target", "universal", "target", "universal" },
            new[] { "universal", "universal", "none", "none" },
            new[] { "none", "none", "target", "target" }
        };
        private static readonly string[][] info = {
            receipt[0],
            new[] { "none", "target", "none", "universal" },
            new[] { "target", "target", "none", "target" },
            new[] { "universal", "universal", "universal", "universal" }
        };
        private static readonly string[,] winners = {
            { "target", "target" }, { "universal", "none" }, { "none", "target" }, { "target", "universal" }
        };

        private static FirmBatch Play(int run, bool interrupt = false)
        {
            var b = ElectionStudy.Create(run);
            while (!b.Done && b.Calls.Count < 2500)
            {
                var m = b.Markets[b.Arm];
                var r = b.Current;
                string pick;
                if (r.Question == LocalModel.Question.FoodVote)
                {
                    if (m.Policy != "pending" || m.Book.Journal.Count != 0 || m.History.Count != 0)
                        throw new InvalidOperationException("Market opened before all ballots were accepted");
                    if (interrupt && b.Arm == 7 && r.Actor == 3) return b;
                    pick = (m.Election.Path == "receipt" ? receipt : info)[m.Election.Term - 1][r.Actor];
                }
                else
                {
                    if (m.Election != null && r.Stage == "price" && r.Day == 1 &&
                        (!m.Fiscal || m.Book.Treasury != (m.Policy == "none" ? 0 : 32)))
                        throw new InvalidOperationException("First price requested before policy funding");
                    pick = PolicyChecks.Pick(b, run, true, false);
                }
                b.Apply(new ModelAnswer { Selection = pick });
            }
            if (interrupt || !b.Done || b.Failure != null) throw new InvalidOperationException("Election run " + run);
            return b;
        }

        private static bool Ballots(FirmBatch b, int i, int rotation)
        {
            int path = (i - 2) % 5, term = (i - 2) / 5 + 1;
            var m = b.Markets[i];
            var e = m.Election;
            var trace = b.Uses[i];
            var prior = term == 1 || path >= 2 ? null : b.Markets[i - 5];
            if (e.Term != term || e.Path != paths[path] || e.Elected != (path < 2) ||
                e.Incumbent != (prior == null ? "-" : prior.Policy) || e.Tied != (path == 0 || path == 1 && term == 1) ||
                e.Source != (path >= 2 ? "-" : term == 1 ? "prior" : path == 0 ? "after" : "info") ||
                e.Votes.Length != (path < 2 ? 4 : 0) ||
                trace.Count(r => r.Question == LocalModel.Question.FoodVote) != e.Votes.Length) return false;
            if (path >= 2) return m.Policy == paths[path];
            if (m.Policy != winners[term - 1, path] ||
                !e.Votes.SequenceEqual((path == 0 ? receipt : info)[term - 1])) return false;
            for (int h = 0; h < 4; h++)
            {
                var r = trace[h];
                var first = b.Uses[2][h];
                string expected = first.Prompt;
                if (expected.Contains("Current policy") || expected.Contains("Your results") ||
                    !expected.Contains("represent home " + (h + 1) + ".")) return false;
                if (prior != null)
                {
                    string facts = " Current policy: " + prior.Policy + ".";
                    if (path == 0) facts += " Your results: meals " + prior.History.Sum(d => d.Homes[h].Ate) +
                        " of 8, tax " + prior.Book.Taxed(h) + ", aid " + prior.Book.Aid(h) + ", paid by you for food " +
                        prior.History.Sum(d => d.Homes[h].Spent) + ", cash left " + prior.Book.Cash(h) + ".";
                    expected = expected.Replace("Day 0 of 8.", "Day 8 of 8.").Replace(" Choose one action.", facts + " Choose one action.");
                }
                if (r.Question != LocalModel.Question.FoodVote || r.Stage != e.Source || r.Actor != h ||
                    r.Day != (term == 1 ? 0 : 8) || r.Prompt != expected || r.Pick != e.Votes[h] ||
                    r.Rotation != rotation || term == 1 && r.Call != first.Call) return false;
            }
            // The winning policy must produce the same decisions and payments
            // as its fixed control, including retries and unfunded purchases.
            int control = i - path + Array.IndexOf(paths, m.Policy);
            return trace.Skip(4).Select(r => r.Call).SequenceEqual(b.Uses[control].Select(r => r.Call)) &&
                m.Book.Journal.Select(x => new { x.EventId, x.Home, x.Seller, x.Units, x.Credits, x.Aid })
                .SequenceEqual(b.Markets[control].Book.Journal.Select(x => new { x.EventId, x.Home, x.Seller, x.Units, x.Credits, x.Aid }));
        }

        private static bool Reuse(FirmBatch b)
        {
            var uses = b.Uses.SelectMany((list, i) => list.Select(r => new { Scope = i < 2 ? i : 2 + (i - 2) / 5, R = r }));
            var groups = uses.GroupBy(x => new { x.Scope, x.R.Key });
            return groups.Count() == b.Calls.Count && uses.Count() == b.Calls.Count + b.Reused &&
                uses.Select(x => x.R.Call).Distinct().Count() == b.Calls.Count &&
                groups.All(g => g.All(x => x.R.Call == g.First().R.Call && x.R.Pick == b.Calls[x.R.Call - 1].Selection));
        }

        private static bool Rejected(string[] votes, int term)
        {
            try { ElectionStudy.Winner(votes, term); }
            catch (ArgumentException) { return true; }
            return false;
        }

        private static bool CannotOpen(FirmMarket m)
        {
            try { using (var cursor = m.Run().GetEnumerator()) cursor.MoveNext(); }
            catch (InvalidOperationException) { return true; }
            return false;
        }

        internal static void Run(Action<bool, string> check)
        {
            check(Rejected(null, 1) && Rejected(receipt[0], 0) && Rejected(receipt[0], 5) &&
                Rejected(info[3].Take(3).ToArray(), 1) && Rejected(info[3].Concat(new[] { "none" }).ToArray(), 1) &&
                Rejected(new[] { "none", "none", null, "none" }, 1) && Rejected(new[] { "none", "none", "none", "reserve" }, 1),
                "even a decided majority needs four valid ballots and an eligible chair");
            check(CannotOpen(ElectionStudy.Create(1).Markets[7]), "no election from an unfinished predecessor");
            for (int run = 1; run <= 6; ++run)
            {
                var b = Play(run);
                var markets = Enumerable.Range(2, 20);
                check(b.Markets.Length == 22 && b.Markets.Select(m => m.Book).Distinct().Count() == 22 &&
                    b.Markets.All(m => m.History.Count == 8 && m.Book.Audit()) &&
                    b.Markets.Take(2).All(m => m.Election == null && m.Policy == "memory" && !m.Shock) &&
                    markets.All(i => b.Markets[i].Shock == (i >= 7 && i < 12) && PolicyChecks.Accounts(b.Markets[i]) &&
                        b.Markets[i].History[0].Shops.All(s => s.Opening == 2 && s.Cash == 12 + s.Revenue) &&
                        Enumerable.Range(0, 2).All(s => b.Markets[i].Memory[s] == b.Markets[0].Experience(s) + b.Markets[1].Experience(s))),
                    "fresh books, private practice records and second-term supply cut in run " + run);
                check(markets.All(i => Ballots(b, i, run == 2 || run == 3 ? run - 1 : 0)),
                    "binding ballots use only this path's last policy and permitted receipts in run " + run);
                check(Reuse(b), "share each exact visible state only within the term in run " + run);
                var a = b.Markets;
                int offset = run == 4 ? 2 : 0;
                check(a[2].Served(0) == 8 && a[12].Served(0) == 4 && a[12].Served(1) == 5 &&
                    a[17].Served(0) == 8 && a[17].Served(1) == 4 && a[17].History[4].Homes[1].First == "budget" &&
                    a[9].History[3].Homes[(3 + offset) % 4].Seller == "north" && a[9].History[4].Homes[offset].Seller == "south",
                    "tax and discount switches immediately affect eligibility at eight credits in run " + run);
            }
            foreach (var invalid in new[] { new ModelAnswer { Selection = "reserve" },
                new ModelAnswer { Selection = "universal", ElapsedMs = LocalModel.DeadlineMs } })
            {
                var b = Play(1, true);
                int count = b.Calls.Count;
                b.Apply(invalid);
                b.Apply(new ModelAnswer { Selection = "universal" });
                check(b.Done && b.Failure != null && b.Arm == 7 && b.Calls.Count == count && b.Uses[7].Count == 3 &&
                    b.Markets[7].Policy == "pending" && b.Markets[7].Election.Votes[3] == null &&
                    b.Markets.Skip(7).All(m => m.Book.Journal.Count == 0 && m.History.Count == 0) &&
                    CannotOpen(b.Markets[2]) && b.Markets[2].Policy == "target" && PolicyChecks.Accounts(b.Markets[2]),
                    "a bad fourth ballot stops before tax and cannot reopen or amend the previous term");
            }
        }
    }
}
