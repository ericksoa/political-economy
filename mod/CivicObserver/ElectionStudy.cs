using System;
using System.Collections.Generic;
using System.Linq;

namespace CivicObserver
{
    internal static class ElectionStudy
    {
        internal const int Terms = 4, Paths = 5, Count = 2 + Terms * Paths;
        private static readonly string[] paths = { "receipt", "info", "none", "target", "universal" };

        internal static string Winner(string[] votes, int term)
        {
            if (term < 1 || term > Terms || votes == null || votes.Length != 4 ||
                votes.Any(v => !LocalModel.Permitted(LocalModel.Question.FoodVote, v)))
                throw new ArgumentException("Four valid ballots and an eligible term are required");
            var counts = votes.GroupBy(v => v).OrderByDescending(g => g.Count()).ToArray();
            // With four valid ballots the only tie for first is 2-2. The
            // rotating chair's existing ballot decides it. No fifth vote.
            return counts.Length == 2 && counts[0].Count() == 2 ? votes[term - 1] : counts[0].Key;
        }

        internal static FirmBatch Create(int run)
        {
            if (run < 1 || run > 6) throw new ArgumentOutOfRangeException("run");
            int rotation = run == 2 ? 1 : run == 3 ? 2 : 0;
            int offset = run == 4 ? 2 : 0;
            bool swap = run == 5;
            var markets = new FirmMarket[Count];
            markets[0] = new FirmMarket(1, "memory", null, rotation, offset, swap);
            markets[1] = new FirmMarket(2, "memory", markets[0], rotation, offset, swap);
            for (int i = 2; i < Count; i++)
            {
                int term = (i - 2) / Paths + 1;
                string path = paths[(i - 2) % Paths];
                var election = new ElectionTerm(term, path);
                var previous = term > 1 && election.Elected ? markets[i - Paths] : null;
                markets[i] = new FirmMarket(election, previous, markets[1], rotation, offset, swap);
            }
            return new FirmBatch(markets);
        }
    }

    internal sealed class ElectionTerm
    {
        internal readonly int Term;
        internal readonly string Path, Source;
        internal readonly string[] Votes;
        internal string Incumbent = "-";
        internal bool Elected { get { return Path == "receipt" || Path == "info" || Path == "reset" || Path == "save" || Path == "credit" || JobsStudy.Includes(Path); } }
        internal bool Tied { get { return Elected && Votes.All(v => v != null) &&
            Votes.Distinct().Count() == 2 && Votes.Count(v => v == Votes[0]) == 2; } }

        internal ElectionTerm(int term, string path)
        {
            Term = term;
            Path = path;
            Source = !Elected ? "-" : term == 1 ? "prior" : path == "info" ? "info" : "after";
            Votes = new string[Elected ? 4 : 0];
        }
    }

    internal sealed partial class FirmMarket
    {
        internal readonly ElectionTerm Election;
        private readonly FirmMarket previousTerm;
        internal int TermNumber { get { return Election == null ? 0 : Election.Term; } }

        // Economic endowments reset each term. Use only the two common
        // practice records for management. Political feedback comes from
        // this path's immediately preceding accounts, never another path.
        internal FirmMarket(ElectionTerm election, FirmMarket previous, FirmMarket practice,
            int rotationIndex, int offset, bool swapLabels, bool wealth = false)
            : this(3, election.Elected ? "pending" : election.Path, practice,
                rotationIndex, offset, swapLabels, election.Term == 2)
        {
            Wealth = wealth;
            Election = election;
            if (JobsStudy.Includes(election.Path)) Work = new JobsBook();
            if (WarehouseStudy.Includes(election.Path)) Plant = new WarehouseBook(election);
            if (MarginsStudy.Includes(election.Path)) Mill = new Processing();
            if (WholesaleStudy.Includes(election.Path)) Trade = new WholesaleBook(election);
            previousTerm = previous;
        }

        private IEnumerable<FirmRequest> Elect()
        {
            if (History.Count != 0 || Book.Journal.Count != 0 || Policy != "pending")
                throw new InvalidOperationException("Election must precede all transactions");
            if (Election.Term > 1)
            {
                if (previousTerm == null || previousTerm.Election == null ||
                    previousTerm.TermNumber + 1 != Election.Term || previousTerm.Election.Path != Election.Path ||
                    previousTerm.History.Count != Days || !previousTerm.Fiscal || !previousTerm.Book.Audit())
                    throw new InvalidOperationException("Missing completed predecessor");
                Election.Incumbent = previousTerm.Policy;
            }
            var source = Election.Term == 1 ? this : previousTerm;
            for (int h = 0; h < Election.Votes.Length; h++)
            {
                var question = source.Ballot(h, Election.Source);
                yield return question;
                Election.Votes[h] = question.Pick;
            }
            Policy = ElectionStudy.Winner(Election.Votes, Election.Term);
        }
    }
}
