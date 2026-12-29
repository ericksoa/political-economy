namespace CivicObserver
{
    // Described motives, not actions. Weights and thresholds are hypotheses.
    internal static class CivicPriorities
    {
        private static string Context(HouseholdFacts f, int net)
        {
            return "My role: " + f.Role + ". Household size " + f.People + ", dependents " + f.Dependents +
                ". Budget: " + f.BudgetCue + ". Supplies: " + f.SuppliesCue + ". " +
                "My current restocking priority " + f.Replenish + "/100, cash protection " + f.Protect +
                "/100, concern for others " + f.Traits.Social + "/100, novelty " + f.Traits.Novelty +
                "/100. My home net from past grants, pay and assessments: " + net + ". ";
        }
        private const string reason = " Give a reason in 5 to 10 words.";

        internal static string Ballot(HouseholdFacts f, int net, int reliefTrust, int jobsTrust, bool described, bool reverse = false)
        {
            if (described)
                return "You have one vote. Two candidates offer the same neighborhood budget of 60. " +
                    (reverse ? "Jobs pays 40 for community work and 20 in hardship aid. Relief pays 20 for work and 40 in aid. " :
                        "Relief pays 20 for work and 40 in aid. Jobs pays 40 for community work and 20 in hardship aid. ") +
                    "The two homes with the most spare cash outside the grant fund the program. " +
                    Context(f, net) + "My trust from -5 to 5 in the relief candidate is " + reliefTrust +
                    " and in the jobs candidate is " + jobsTrust + ". " + Election(f, reliefTrust, jobsTrust) +
                    "Vote for your own strongest priority. Choose the matching program." + reason;
            return "Vote for one neighborhood representative. Both plans cost 60 in game cash from " +
                        "homes with the most spare money. Relief offers a larger hardship grant (40) and a " +
                        "smaller survey wage (20). Jobs offers a smaller grant (20) and a larger wage (40). " +
                        Context(f, net) + "My trust from -5 to 5 in the relief candidate is " + reliefTrust +
                        " and in the jobs candidate is " + jobsTrust + ". " +
                        "Which matters more to me now: immediate aid (relief) or earned income (jobs)?" + reason;
        }

        internal static string Offer(HouseholdFacts f, int net, int wage, bool described)
        {
            return "Choose whether to take one short paid side job reviewing a neighborhood needs survey. " +
                        "You can keep your usual work or studies. You earn " + wage +
                        " upon delivering advice or keep your time free. " + Context(f, net) +
                        (described ? Job(f, wage) +
                        "This is a one-time task, not a new career. Would you take it? Choose accept or decline." :
                        "Choose accept to do the survey or decline to keep your time.") + reason;
        }

        private static string Weight(int points)
        {
            return points >= 65 ? "very important" : points >= 42 ? "important" : "a low priority";
        }

        internal static string Election(HouseholdFacts f, int reliefTrust, int jobsTrust)
        {
            int safety = (f.Traits.Loss + f.Traits.Social) / 2 +
                (f.Dependents > 0 ? 12 : 0) + (f.Cash < f.Rent ? 15 : 0) + 4 * reliefTrust;
            int opportunity = (f.Traits.Novelty + f.Traits.Patience) / 2 +
                (f.Role.Contains("worker") ? 12 : 0) + 4 * jobsTrust;
            return "My personal views, not facts about anyone else:\n" +
                "relief: Raising the grant for financial hardship is " + Weight(safety) + " to me.\n" +
                "jobs: Raising pay for community work is " + Weight(opportunity) + " to me.\n";
        }

        internal static string Job(HouseholdFacts f, int wage)
        {
            int income = (f.Traits.Novelty + f.Traits.Social) / 3 + wage / 2 +
                ((long)f.Cash - f.Rent < f.Shopping ? 22 : 0);
            int time = f.Traits.Patience / 2 + (f.Role.Contains("worker") ? 22 : 0) +
                (f.Role.Contains("student") ? 15 : 0) + (f.Dependents > 0 ? 12 : 0) + (f.Health < 40 ? 20 : 0);
            return "Earning this extra income and helping neighbors is " + Weight(income) +
                " to me. Protecting my free time is " + Weight(time) + " to me. ";
        }
    }
}
