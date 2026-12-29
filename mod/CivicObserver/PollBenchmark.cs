using System;

namespace CivicObserver
{
    // Run manually with the desktop shortcut's loopback service. No game data.
    internal static class PollBenchmark
    {
        private static HouseholdFacts Case(int cash, int goods, int health, Disposition traits)
        {
            return new HouseholdFacts { Live = true, Cash = cash, Rent = 700, Goods = goods, Health = health,
                People = 3, Dependents = 1, Shopping = 800, Income = 2700, DailyUse = 2000,
                Role = "worker", Traits = traits, Memory = null, RecentShortage = false, RecentStrain = false };
        }

        public static int Main()
        {
            var middle = new Disposition(50, 50, 50, 50);
            var cases = new[] {
                Case(2600, 10, 35, middle), Case(400, 2500, 75, middle),
                Case(2600, 10, 75, new Disposition(95, 95, 10, 5)),
                Case(2600, 10, 75, new Disposition(5, 5, 95, 95)),
                // Additional cases after revising ballot wording. Hold spending
                // capacity low, then vary it and supplies independently.
                Case(600, 100, 69, middle), Case(600, 2300, 69, middle),
                Case(2900, 100, 69, middle), Case(2900, 2300, 69, middle),
                // Sensitivity near the model's urgency wording threshold.
                Case(2700, 20, 75, new Disposition(95, 90, 35, 5)),
                Case(2700, 20, 75, new Disposition(95, 90, 15, 5))
            };
            int failed = 0;
            for (int i = 0; i < cases.Length; ++i)
            {
                var f = cases[i];
                Console.WriteLine("Case {0} restock {1} protect {2}", i + 1, f.Replenish, f.Protect);
                var v = LocalModel.Ask("nemotron-mini:latest", f, true);
                Console.WriteLine("Vote {0} {1}", v.Vote, v.Reason ?? v.Failure);
                if (v.Failure != null) failed++;
                if (f.Goods * 10 > f.DailyUse) continue;
                foreach (var cue in new[] { Ballot.Abstain, Ballot.Reserve, Ballot.Restock, Ballot.Abstain })
                {
                    f.Neighbors = cue;
                    var a = LocalModel.Ask("nemotron-mini:latest", f);
                    Console.WriteLine("Peers {0} -> {1} {2}", cue, a.Action, a.Reason ?? a.Failure);
                    if (!a.Valid) failed++;
                }
            }
            return failed == 0 ? 0 : 1;
        }
    }
}
