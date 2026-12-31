using System;
using System.Linq;

namespace CivicObserver
{
    internal static class FramingChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            check(FramingStudy.Wallets.Sum() == 56 && FramingStudy.Paths.Distinct().Count() == 6 &&
                !FramingStudy.Includes("fields") && !FramingStudy.Includes("eight"),
                "separate histories, constant opening cash");
            for (int j = 0; j < 60; j++)
            {
                var schedule = Enumerable.Range(0, 105).Select(k => FramingStudy.Slot(j, k)).ToArray();
                check(schedule.Distinct().Count() == 105 && schedule.Min() == 0 && schedule.Max() == 104,
                    "every treatment once per retained offer");
            }
            var o = new DebtOffer { Wallet = 3, Bank = 8, Home = 1, Day = 3, Earned = 16, Rotation = 2 };
            o.Price[0] = 6;
            o.Price[1] = 8;
            o.Stock[0] = o.Stock[1] = 1;
            for (int mask = 0; mask < 21; mask++)
            {
                var q = FramingStudy.Question(o, "none", mask, 1, false);
                var cheap = FramingStudy.Question(o, "none", mask, 0, false);
                var costly = FramingStudy.Question(o, "none", mask, 4, false);
                var next = FramingStudy.Question(o, "none", mask, 1, true);
                check(q.Labels.SequenceEqual(new[] { "wait", "north", "south" }) &&
                    next.Labels.SequenceEqual(new[] { "north", "south", "wait" }) &&
                    cheap.Prompt.Contains("8") && costly.Prompt.Contains("12") &&
                    q.Prompt.Contains("9") && q.Key != cheap.Key && q.Key != costly.Key,
                    "debt and menu treatment reach the actual question");
            }
            check(o.Question("eight").Key == FramingStudy.Question(o, "none", 15, 1, false).Key,
                "Debt wording control");
            o.Swap = true;
            o.Stock[1] = 0;
            check(FramingStudy.Question(o, "none", 16, 1, false).Labels.SequenceEqual(new[] { "south", "wait" }),
                "rotated single-store labels still refer to stocked store");
            o.Bank = 7;
            check(FramingStudy.Question(o, "none", 0, 1, false) == null, "no unfunded questions");

            var b = FramingStudy.Create(1);
            int offers = 0;
            while (!b.Done)
            {
                var q = b.Current;
                bool prior = b.Markets[b.Arm].TermNumber < 2 || (b.Markets[b.Arm].TermNumber == 2 && q.Day == 1);
                if (q.Stage == "loan" && !prior) offers++;
                string pick = q.Stage == "bridge" ? "take" : q.Stage == "price" ? "eight" :
                    q.Stage == "loan" && prior ? "wait" :
                    q.Stage == "shop" && q.Actor < 2 ? "wait" : LiquidityChecks.Pick(q, false);
                b.Apply(new ModelAnswer { Selection = pick });
            }
            check(b.Failure == null && b.Arm == 26 && offers > 0 &&
                b.Markets[2].Work.Workers.Select(w => w.Opening).SequenceEqual(FramingStudy.Wallets) &&
                Enumerable.Range(3, 5).All(i => b.Uses[i].Select(q => q.Call).SequenceEqual(b.Uses[2].Select(q => q.Call))) &&
                b.Uses.Skip(8).Sum(u => u.Count) == b.Uses.Skip(8).SelectMany(u => u).Select(q => q.Call).Distinct().Count(),
                "one opening, six independent post-opening markets");
            for (int i = 2; i < b.Arm; i++)
            {
                var m = b.Markets[i];
                var peer = b.Markets[i - (i-2)%6];
                check(m.DebtSamples.All(s => m.Election.Path == "current") &&
                    m.DebtSamples.GroupBy(s => s.Home).All(g => g.Count() == 1) &&
                    m.Book.Audit() && m.Book.Unlocked == m.Invoices.Restricted &&
                    m.Book.Bank == peer.Book.Bank && m.Book.Eaten == peer.Book.Eaten &&
                    Enumerable.Range(0,4).All(h => m.Book.Cash(h) == peer.Book.Cash(h) &&
                        m.Book.Owed(h) == peer.Book.Owed(h) &&
                        (m.Book.Borrowed(h) == 0 || (m.Book.Borrowed(h) == 8 && m.Book.Owed(h) == 9))) &&
                    Enumerable.Range(0,5).All(k => m.Book.Till(k) == peer.Book.Till(k) &&
                        m.Book.Stock(k) == peer.Book.Stock(k)),
                    "identical scripted actions settle identically across descriptions");
            }
            check(b.Markets.Sum(m => m.DebtSamples.Count) > 0, "a funded offer reached both controls");
        }
    }
}
