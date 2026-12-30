using System;

namespace CivicObserver
{
    // Uses fictional profiles only. Compares the first wording and a second
    // version that describes competing motives. No game accounts.
    internal static class Workload
    {
        private static void Main()
        {
            for (int i = 0; i < 6; ++i)
            {
                var f = new HouseholdFacts {
                    Live = true, Neighborhood = true, People = 2, Dependents = i == 4 ? 1 : 0,
                    Health = i == 4 ? 30 : 75, Cash = i % 2 == 0 ? 500 : 2600, Role = i >= 3 ? "worker" : "student",
                    Rent = 100, Shopping = 800, DailyUse = 1400, Goods = 100, Income = 1800,
                    Traits = i < 2 ? new Disposition(15, 90, 90, 35) :
                        i < 4 ? new Disposition(75, 10, 25, 98) : new Disposition(90, 60, 15, 5),
                    Memory = null, RecentStrain = false, RecentShortage = false
                };
                foreach (int wage in new[] {32, 36, 40})
                {
                    var compare = LocalModel.Ask("nemotron-mini:latest", LaborPrompts.Compare(f, wage, 36, -1, 0),
                        LocalModel.Question.Compare);
                    Console.WriteLine("{0} {1} v 36 {2}: {3}", i + 1, wage, compare.Selection, compare.Failure ?? compare.Reason);
                }
                var reverse = LocalModel.Ask("nemotron-mini:latest", LaborPrompts.Choose(f, 36, 36, -1, 0, true),
                    LocalModel.Question.Choose);
                Console.WriteLine("{0} reversed {1}: {2}", i + 1, reverse.Selection, reverse.Failure ?? reverse.Reason);
                foreach (bool original in new[] { i % 2 == 0, i % 2 != 0 })
                {
                    string prompt = original ? LaborPrompts.OriginalChoice(f, 36, 36, -1, 0) :
                        LaborPrompts.Choose(f, 36, 36, -1, 0);
                    var answer = LocalModel.Ask("nemotron-mini:latest", prompt, original ?
                        LocalModel.Question.OriginalChoice : LocalModel.Question.Choose);
                    Console.WriteLine("{0} {1} {2}: {3}", i + 1, original ? "old" : "new",
                        answer.Selection, answer.Failure ?? answer.Reason);
                }
            }
        }
    }
}
