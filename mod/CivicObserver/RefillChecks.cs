using System;
using System.Linq;

namespace CivicObserver
{
    internal static class RefillChecks
    {
        private static string Script(FirmRequest q)
        {
            switch (q.Stage)
            {
                case "prior": case "after": return "none";
                case "quote": return "seven";
                case "bid": return q.Actor == 0 ? "counter" : "accept";
                case "answer": return "match";
                case "staff": case "plan": return "one";
                case "reply": case "dock": return "accept";
                case "offer": return "low";
                case "opening": return q.Actor == 0 ? "skip" : "one";
                case "price": return "four";
                case "forecast": return "two";
                case "order": return "regular";
                case "shop": case "retry": case "loan": return q.Labels.Contains("north") ? "north" : "south";
                default: throw new InvalidOperationException("Unexpected stage " + q.Stage);
            }
        }

        private static FirmBatch Play(bool interrupt)
        {
            var b = RefillStudy.Create(1);
            while (!b.Done)
            {
                if (interrupt && b.Current.Stage == "opening" && b.Current.Actor == 1) return b;
                b.Apply(new ModelAnswer { Selection = Script(b.Current) });
            }
            if (interrupt || b.Failure != null) throw new InvalidOperationException("Refill rehearsal failed");
            return b;
        }

        internal static void Run(Action<bool, string> check)
        {
            check(RefillStudy.Ceiling(12, 0, 7) == 7 && RefillStudy.Ceiling(12, 0, 6) == 12 &&
                RefillStudy.Ceiling(99, 1, 6) == 6 && RefillStudy.Ceiling(99, 2, 6) == 0 &&
                RefillStudy.Ceiling(99, 0, 0) == 0, "exposure counts affordable whole units");
            var b = Play(false);
            check(b.Arm == 26 && b.Markets[2].Plant.Opening == 30 &&
                Enumerable.Range(3, 5).All(i => b.Uses[i].Select(r => r.Call).SequenceEqual(b.Uses[2].Select(r => r.Call))) &&
                b.Uses.Skip(8).SelectMany(u => u).Select(r => r.Call).Distinct().Count() ==
                b.Uses.Skip(8).Sum(u => u.Count), "six matched openings with fresh later decisions");
            var old = new QualityContext(b.Markets[2], 0);
            foreach (bool plain in new[] { false, true })
            {
                var fields = RefillStudy.Bid(old, 7, 0, "fields", plain);
                check(fields.Prompt == old.Bid(7, 0, true, plain).Prompt &&
                    RefillStudy.Bid(old, 7, 0, "prose", plain).Prompt == old.Bid(7, 0, false, plain).Prompt,
                    "previous prose and field endpoints are unchanged");
                var clauses = Enumerable.Range(0, RefillStudy.Clauses.Length)
                    .Select(i => RefillStudy.Bid(old, 7, 0, "fields", plain, false, false, i).Prompt).ToArray();
                check(clauses.Distinct().Count() == clauses.Length && !clauses.Contains(fields.Prompt),
                    "each exchange changes its prompt in both directions");
            }
            check(RefillStudy.Bid(old, 7, 0, "costed").Prompt.Contains("14 at the ask, 12 at a matched counter") &&
                !RefillStudy.Bid(old, 7, 0, "request").Prompt.Contains("14 at the ask") &&
                RefillStudy.Bid(old, 7, 0, "budget").Prompt.Contains("choose an opening request"),
                "disclose the maximum bill without changing bids or reading future wages");
            for (int i = 2; i < b.Arm; i++)
            {
                var m = b.Markets[i];
                var offers = b.Uses[i].Where(q => q.Stage == "opening").ToArray();
                bool optional = (i-2)%6 >= 4;
                check(m.Book.Audit() && m.History.Count == 8 &&
                    offers.Length == (optional ? m.Refills.Count(r => r.Limit > 0) : 0) &&
                    m.History.All(d => d.Shops.Sum(s => s.Cash) + d.Homes.Sum(h => h.Cash) +
                        d.Bank + d.Treasury + d.Wholesale + m.Book.Till(3) == 376), "all daily credits and order eligibility");
                for (int s = 0; s < 2; s++)
                {
                    var r = m.Refills[s];
                    var row = m.History[0].Shops[s];
                    int got = row.Received;
                    check(r.Cash - m.Work.Firms[s].Payroll == r.Postpay &&
                        got <= r.Requested && r.Requested <= r.Limit &&
                        r.Requested == (optional ? (s == 0 ? 0 : Math.Min(1, r.Limit)) : r.Limit) &&
                        row.Cash == r.Postpay + row.Revenue - got*r.Rate &&
                        m.Trade.Shops[s].Requested == r.Requested + m.History.Sum(d => d.Shops[s].Ordered),
                        "only actual deliveries debit an eligible order, later orders unchanged");
                }
            }
            check(b.Markets[11].Refills[0].Requested == 2 && b.Markets[13].Refills[0].Choice == "skip" &&
                b.Markets[13].History[0].Shops[0].Received == 0 && b.Markets[13].History[0].Shops[1].Received == 1,
                "committed, skipped and reduced openings");
            var bad = Play(true);
            var current = bad.Markets[bad.Arm];
            var before = current.Book.Journal.Count;
            bad.Apply(new ModelAnswer { Selection = "accept" });
            bad.Apply(new ModelAnswer { Selection = "one" });
            check(bad.Failure != null && current.Book.Journal.Count == before && current.Book.Audit() &&
                current.Trade.Revenue == 0 && current.History.Count == 0,
                "unfinished second opening decision cannot settle the first or be revived by a late reply");
        }
    }
}
