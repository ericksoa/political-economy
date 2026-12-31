using System;
using System.Linq;

namespace CivicObserver
{
    internal static class DebtChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            var o = new DebtOffer { Wallet = 3, Bank = 8, Discount = 1, Home = 2, Day = 3 };
            o.Price[0] = 6;
            o.Price[1] = 8;
            o.Stock[0] = o.Stock[1] = 1;
            check(!DebtStudy.Active(1, 8) && !DebtStudy.Active(2, 1) && DebtStudy.Active(2, 2) &&
                DebtStudy.Active(4, 1), "debt rules start after the business loan");
            check(o.Question("cashonly") == null && o.Advance("eight", 0) == 8 &&
                o.Advance("gap", 0) == 2 && o.Advance("gap", 1) == 4,
                "only the uncovered cost at the selected store is advanced");
            check(o.Question("gap").Prompt.Contains("total owed 3") && o.Question("gap").Prompt.Contains("total owed 5") &&
                o.Question("zeroGap").Prompt.Contains("Fee 0, total owed 2") &&
                o.Question("both8").Prompt.Contains("cash above 8") && o.Question("both8").Prompt.Contains("total owed 8"),
                "funded offers state the exact payment, fee and wallet protection");
            o.Bank = 2;
            check(o.Question("eight") == null && o.Question("gap").Labels.SequenceEqual(new[] { "north", "wait" }),
                "remaining funds cover just one store");
            o.Swap = true;
            check(o.Question("gap").Labels.SequenceEqual(new[] { "south", "wait" }) &&
                o.Question("gap", false, true).Labels.SequenceEqual(new[] { "wait", "south" }),
                "a swapped label still describes the funded physical shop");
            o.Stock[0] = 0;
            check(o.Question("gap") == null, "no borrowing against missing stock");

            var b = DebtStudy.Create(1);
            while (!b.Done)
            {
                var q = b.Current;
                // Expensive meals and buyers waiting until the policy starts preserve
                // inventory for a financed purchase and its next-term collection.
                bool prior = b.Markets[b.Arm].TermNumber < 2 || (b.Markets[b.Arm].TermNumber == 2 && q.Day == 1);
                string pick = q.Stage == "bridge" ? "take" : q.Stage == "price" ? "eight" :
                    q.Stage == "loan" && prior ? "wait" :
                    q.Stage == "shop" && q.Actor < 2 ? "wait" : LiquidityChecks.Pick(q, false);
                b.Apply(new ModelAnswer { Selection = pick });
            }
            check(b.Failure == null && b.Arm == 38 &&
                Enumerable.Range(3, 8).All(i => b.Uses[i].Select(q => q.Call).SequenceEqual(b.Uses[2].Select(q => q.Call))) &&
                b.Uses.Skip(11).Sum(u => u.Count) == b.Uses.Skip(11).SelectMany(u => u).Select(q => q.Call).Distinct().Count(),
                "shared opening and fresh post-opening answers in all nine markets");
            int inherited = 0, draws = 0;
            for (int i = 2; i < b.Arm; i++)
            {
                var m = b.Markets[i];
                string path = m.Election.Path;
                check(m.Book.Audit() && m.Book.Unlocked == m.Invoices.Restricted &&
                    m.DebtSamples.GroupBy(x => x.Home).All(g => g.Count() == 1), "audit and first offer per home");
                for (int h = 0; h < 4; h++)
                {
                    if (m.TermNumber > 1)
                    {
                        var prior = b.Markets[i-9];
                        int due = prior.Book.Owed(h);
                        if (due > 0) inherited++;
                        var draw = prior.History.FirstOrDefault(d => d.Homes[h].Borrowed != 0);
                        bool changed = draw != null && DebtStudy.Active(prior.TermNumber, draw.Day);
                        int protectedCash = changed ? DebtStudy.Protection(path) : 0;
                        int earned = prior.Book.Cash(h) + m.Book.Wages(h);
                        check(m.Book.Repaid(h) == Math.Min(due, Math.Max(0, earned - protectedCash)) &&
                            m.Book.WrittenOff(h) == due - m.Book.Repaid(h), "collection follows the original loan terms");
                    }
                    foreach (var day in m.History)
                    {
                        var home = day.Homes[h];
                        if (!DebtStudy.Active(m.TermNumber, day.Day)) continue;
                        if (path == "cashonly") check(home.Loan == "-" && home.Borrowed == 0, "no new credit under Off");
                        if (home.Borrowed == 0) continue;
                        draws++;
                        check(home.Loan == home.Seller && home.Ate == 1 && m.Book.WrittenOff(h) == 0 &&
                            home.Debt == home.Borrowed + DebtStudy.Fee(path) &&
                            (DebtStudy.Gap(path) ? home.Cash == 0 : home.Borrowed == 8),
                            "funded offer settles exactly one meal and claim");
                    }
                }
            }
            check(draws > 0 && inherited > 0, "rehearsal exercises loans and collection: " + draws + "/" + inherited);
        }
    }
}
