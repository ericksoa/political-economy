using System;

namespace CivicObserver
{
    // Uses fictional profiles only. Compares the first wording and a second
    // version that describes competing motives. No game accounts.
    internal static class Behavior
    {
        private static string Ask(LocalModel.Question q, string prompt)
        {
            ModelAnswer answer = LocalModel.Ask("nemotron-mini:latest", prompt, q);
            return answer.Selection ?? ("failed-" + answer.Failure);
        }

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
                Console.Write("Profile " + (i + 1));
                foreach (bool described in new[] { false, true })
                {
                    string vote = CivicPriorities.Ballot(f, 0, 0, 0, described);
                    Console.Write(" " + Ask(LocalModel.Question.Elect, vote));
                    if (described) Console.Write("/" + Ask(LocalModel.Question.Elect,
                        CivicPriorities.Ballot(f, 0, 0, 0, true, true)));
                    foreach (int wage in new[] { 20, 40 })
                        Console.Write(" " + Ask(LocalModel.Question.Offer, CivicPriorities.Offer(f, 0, wage, described)));
                }
                Console.WriteLine();
            }
        }
    }
}
