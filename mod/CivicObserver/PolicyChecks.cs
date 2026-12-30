using System;
using System.Linq;

namespace CivicObserver
{
    internal static class PolicyChecks
    {
        private static readonly string[] votes = { "none", "target", "universal" };
        private static readonly string[] paths = { "none", "reserve", "target", "universal" };
        private static readonly int[] opening = { 32, 40, 48, 56 }, taxes = { 0, 4, 12, 16 };

        // Give the two managers distinguishable histories. Buy from physical
        // north first, then accept a retry regardless of the visible labels.
        internal static string Pick(FirmBatch b, int run, bool expensive, bool flip)
        {
            var r = b.Current;
            if (r.Question == LocalModel.Question.FoodVote)
            {
                int phase = r.Stage == "prior" ? 0 : r.Stage == "info" ? 1 : 2;
                return votes[(r.Actor + phase + (flip ? 1 : 0)) % 3];
            }
            if (r.Stage == "price") return b.Arm == 0 && r.Actor == 1 ? "six" :
                expensive && b.Arm >= 2 ? "eight" : "four";
            if (r.Stage == "forecast") return "two";
            if (r.Stage == "order") return "regular";
            string north = run == 5 ? "south" : "north";
            return r.Labels.Contains(north) ? north : run == 5 ? "north" : "south";
        }

        private static FirmBatch Play(int run, bool expensive = false, bool flip = false)
        {
            var b = PolicyStudy.Create(run);
            while (!b.Done && b.Calls.Count < 1240)
                b.Apply(new ModelAnswer { Selection = Pick(b, run, expensive, flip) });
            if (!b.Done || b.Failure != null) throw new InvalidOperationException("Incomplete policy run " + run);
            return b;
        }

        internal static bool Accounts(FirmMarket m)
        {
            var book = m.Book;
            int[] cash = (int[])opening.Clone(), aid = new int[4];
            int budget = m.Policy == "none" ? 0 : 32;
            if (book.Journal.Count(r => r.Kind == "Levy") != (budget == 0 ? 0 : 3)) return false;
            for (int h = 0; h < 4; ++h)
            {
                int tax = budget == 0 ? 0 : taxes[h];
                cash[h] -= tax;
                if (book.Taxed(h) != tax || tax > 0 && book.Journal[h - 1].Kind != "Levy") return false;
            }
            foreach (var d in m.History)
            {
                bool cut = m.Shock && (d.Day == 4 || d.Day == 5);
                if (d.Cap != (d.Day == 1 ? 0 : cut ? 1 : 4) || d.Sales != d.Homes.Sum(x => x.Ate) ||
                    d.Revenue != d.Homes.Sum(x => x.Spent + x.Aid) ||
                    d.Shops.Any(s => s.Revenue != s.Price * s.Sold)) return false;
                for (int h = 0; h < 4; ++h)
                {
                    var buyer = d.Homes[h];
                    int price = buyer.Seller == "none" ? 0 : d.Shops[buyer.Seller == "north" ? 0 : 1].Price;
                    int grant = price == 0 ? 0 : m.Policy == "target" && h == 0 ? 4 : m.Policy == "universal" ? 1 : 0;
                    cash[h] -= price - grant;
                    aid[h] += grant;
                    budget -= grant;
                    if (buyer.Ate != (price == 0 ? 0 : 1) || buyer.Aid != grant || buyer.Spent != price - grant ||
                        buyer.Cash != cash[h] || cash[h] < 0 || budget < 0) return false;
                }
                if (d.Treasury != budget || cash.Sum() + budget + d.Wholesale + d.Shops.Sum(s => s.Cash) != 200)
                    return false;
            }
            return book.Audit() && book.Treasury == budget && book.Escrow == 0 &&
                book.Journal.Count(r => r.Kind == "SponsoredSale") == book.Eaten &&
                Enumerable.Range(0, 4).All(h => book.Aid(h) == aid[h] && book.Cash(h) == cash[h]);
        }

        private static bool Ballots(FirmBatch b, int index, int rotation)
        {
            var m = b.Markets[index];
            var trace = b.Uses[index];
            var asks = trace.Where(r => r.Question == LocalModel.Question.FoodVote).ToArray();
            if (asks.Length != 12 || !trace.Take(4).SequenceEqual(asks.Take(4)) ||
                !trace.Skip(trace.Count - 8).SequenceEqual(asks.Skip(4)) ||
                asks.Any(r => !r.Labels.SequenceEqual(votes.Skip(rotation).Concat(votes.Take(rotation))))) return false;
            for (int h = 0; h < 4; ++h)
            {
                var prior = asks[h];
                var info = asks[4 + 2 * h];
                var after = asks[5 + 2 * h];
                string policy = " Current policy: " + m.Policy + ".";
                string results = " Your results: meals " + m.History.Sum(d => d.Homes[h].Ate) + " of 8, tax " +
                    m.Book.Taxed(h) + ", aid " + m.Book.Aid(h) + ", paid by you for food " +
                    m.History.Sum(d => d.Homes[h].Spent) + ", cash left " + m.Book.Cash(h) + ".";
                if (prior.Actor != h || prior.Stage != "prior" || prior.Day != 0 || prior.Call != b.Uses[2][h].Call ||
                    info.Actor != h || info.Stage != "info" || info.Day != 8 ||
                    after.Actor != h || after.Stage != "after" || after.Day != 8 ||
                    m.Prior[h] != votes[h % 3] || m.Info[h] != votes[(h + 1) % 3] || m.After[h] != votes[(h + 2) % 3] ||
                    prior.Prompt.Contains("Current policy") || info.Prompt.Contains("Your results") ||
                    !info.Prompt.Contains(policy) || !after.Prompt.Contains(results) ||
                    after.Prompt.Replace(results, "") != info.Prompt) return false;
            }
            return true;
        }

        private static bool Paired(FirmBatch b)
        {
            for (int i = 2; i < 6; ++i)
            {
                var a = b.Uses[i];
                var c = b.Uses[i + 4];
                if (!a.Where(r => r.Day < 4).Select(r => r.Call).SequenceEqual(c.Where(r => r.Day < 4).Select(r => r.Call)) ||
                    a.First(r => r.Day == 4).Call == c.First(r => r.Day == 4).Call ||
                    !a.Where(r => r.Stage == "info").Select(r => r.Call).SequenceEqual(
                        c.Where(r => r.Stage == "info").Select(r => r.Call)) ||
                    a.First(r => r.Stage == "after").Call == c.First(r => r.Stage == "after").Call) return false;
            }
            var first = b.Uses.Skip(2).Take(4).SelectMany(u => u.Where(r => r.Day == 1 && r.Stage == "shop"));
            return first.Select(r => r.Call).Distinct().Count() == 16 &&
                b.Uses.Sum(u => u.Count) == b.Calls.Count + b.Reused;
        }

        internal static void Run(Action<bool, string> check)
        {
            var runs = Enumerable.Range(1, 6).Select(i => Play(i)).ToArray();
            var arms = Enumerable.Range(2, 8);
            check(runs.All(b => b.Markets.Length == 10 && b.Markets.Select(m => m.Book).Distinct().Count() == 10 &&
                b.Markets.All(m => m.Book.Audit() && m.History.Count == 8) &&
                b.Markets.Take(2).Select(m => m.Cycle).SequenceEqual(new[] { 1, 2 }) &&
                b.Markets.Take(2).All(m => m.Policy == "memory" && !m.Shock && m.Book.Treasury == 0) &&
                arms.All(i => {
                    var m = b.Markets[i];
                    return m.Cycle == 3 && m.Policy == paths[(i - 2) % 4] && m.Shock == (i >= 6) &&
                        Enumerable.Range(0, 2).All(s => m.Memory[s] == b.Markets[0].Experience(s) + b.Markets[1].Experience(s));
                })), "eight independent paths share only the two completed manager histories");
            check(runs.All(b => arms.All(i => Accounts(b.Markets[i]))),
                "each household payment and grant reconciles with full shop revenue, taxes and daily public cash");
            check(runs.All(Paired), "reuse pre-cut decisions and policy information across supply paths, isolate distinct policies and receipts");
            for (int i = 0; i < runs.Length; ++i)
            {
                var b = runs[i];
                int offset = i == 3 ? 2 : 0;
                check(arms.All(j => Ballots(b, j, i == 1 || i == 2 ? i : 0)),
                    "shared prior, policy name and own receipts are separate ballots in run " + (i + 1));
                check(b.Markets[4].History.All(d => d.Homes[0].Spent == 0 && d.Homes[0].Cash == 32 && d.Homes[0].Aid == 4) &&
                    b.Markets[3].Book.Treasury == 32 && b.Markets[4].Book.Treasury == 0 && b.Markets[5].Book.Treasury == 0 &&
                    b.Markets[8].Book.Treasury == (offset == 0 ? 4 : 8) && b.Markets[9].Book.Treasury == 6 &&
                    b.Markets.Skip(6).All(m => m.Book.Eaten == 26 && m.History[3].Homes[(3 + offset) % 4].Seller == "north" &&
                        m.History[4].Homes[offset].Seller == "south"),
                    "free meals leave the wallet intact and stockouts leave unused grants public in run " + (i + 1));
            }

            var tight = Play(1, true);
            check(arms.All(i => Accounts(tight.Markets[i])) && tight.Markets[2].Served(1) == 5 &&
                tight.Markets[3].Served(1) == 4 && tight.Markets[3].History[4].Homes[1].First == "budget" &&
                tight.Markets[4].Served(0) == 8 && tight.Markets[4].Book.Cash(0) == 0 &&
                tight.Markets[5].Served(0) == 4, "at eight credits, taxation and each discount change affordability");

            var flipped = Play(1, false, true);
            check(arms.All(i => !runs[0].Markets[i].Prior.SequenceEqual(flipped.Markets[i].Prior) &&
                runs[0].Uses[i].Select(r => r.Key).SequenceEqual(flipped.Uses[i].Select(r => r.Key)) &&
                runs[0].Markets[i].Book.Journal.Select(r => new { r.EventId, r.Home, r.Seller, r.Credits, r.Aid, r.Units })
                    .SequenceEqual(flipped.Markets[i].Book.Journal.Select(r => new { r.EventId, r.Home, r.Seller, r.Credits, r.Aid, r.Units }))),
                "changing every advisory vote leaves subsequent prompts and settlements unchanged");
            var bad = PolicyStudy.Create(1);
            while (!bad.Done && bad.Current.Stage != "prior")
                bad.Apply(new ModelAnswer { Selection = Pick(bad, 1, false, false) });
            bad.Apply(new ModelAnswer { Selection = "target", Failure = "offline" });
            bad.Apply(new ModelAnswer { Selection = "target" });
            check(bad.Done && bad.Failure == "offline" && bad.Arm == 2 &&
                bad.Markets.Skip(2).All(m => m.Book.Journal.Count == 0 && m.Prior.All(v => v == null)),
                "a failed prior ballot stops before taxation and ignores a late reply");
        }
    }
}
