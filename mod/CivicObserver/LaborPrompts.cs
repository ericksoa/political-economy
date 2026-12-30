namespace CivicObserver
{
    internal static class LaborPrompts
    {
        private const string Reason = " Give a reason in 5 to 10 words.";

        // Illustrative motives. Never repeat names, role text or prior replies.
        private static string Weight(int score)
        {
            return score >= 65 ? "high" : score >= 42 ? "moderate" : "low";
        }

        private static string Home(HouseholdFacts f)
        {
            int pressure = f.Cash < f.Rent ? 35 : (long)f.Cash - f.Rent < f.Shopping ? 20 : 0;
            int income = f.Traits.Loss / 2 + pressure + (f.RecentStrain ? 15 : 0);
            int time = f.Traits.Patience / 2 + (f.Dependents > 0 ? 12 : 0) + (f.Health < 40 ? 20 : 0);
            if (f.Role == "worker" || f.Role == "student and worker") time += 22;
            if (f.Role == "student" || f.Role == "student and worker") time += 15;
            return "At home, " + f.BudgetCue + ". Supplies are " + f.SuppliesCue +
                ". Extra income is a " + Weight(income) + " priority, free time a " + Weight(time) + " priority. ";
        }

        internal static string Post(int firm, int budget, int profit, int payroll, int workers, int capacity,
            int strong, int weak, bool automated = false)
        {
            return "You run a firm considering " + (firm == 0 ? "longer two-block" : "shorter one-block") +
                " demand reports. Profit " + profit + ", payroll " + payroll + ", staff " +
                (workers < 0 ? "unknown" : workers.ToString()) + ", capacity " + capacity +
                ". Prior paid forecasts predicted strong demand " + strong + " times and weak demand " + weak + " times. " +
                "Total contract budget " + budget + " cash " +
                (automated ? "for one hire. Equipment produces the other report. " : "for up to two hires this term. ") +
                "Weigh attracting applicants against saving cash. Choose regular (" + (firm == 0 ? 32 : 24) +
                " per report), premium (" + (firm == 0 ? 40 : 32) + ") or pause (no hiring)." + Reason;
        }

        internal static string Join(HouseholdFacts facts, int lastPay, bool formerlyJoined)
        {
            return "Decide whether to bargain together for side work. " + Home(facts) +
                "Income security is a " + Weight(facts.Traits.Loss) + " priority, solidarity a " +
                Weight(facts.Traits.Social) + " priority. " + (formerlyJoined ? "I joined before. " : "") +
                (lastPay > 0 ? "Last contract pay " + lastPay + ". " : "") +
                "With two or more members, no member can take less than 36 cash. Firms can refuse. " +
                "Choose join (support the group for free) or solo (keep lower offers open)." + Reason;
        }

        internal static string Match(int posted, int members, int budget, bool automated = false)
        {
            return "Your firm offers " + posted + " per report. " + members + " members require 36. " +
                "Total budget " + budget + (automated ? " for one hire. " : " for up to two hires. ") +
                "Choose match (offer 36 to members only) " +
                "or hold (keep the posted rate and recruit only nonmembers)." + Reason;
        }

        internal static string Compare(HouseholdFacts facts, int offerA, int offerB, int prior, int lastPay)
        {
            if (offerA == 0 || offerB == 0) return Choose(facts, offerA, offerB, prior, lastPay);
            int change = offerA - offerB;
            return "Compare two one-off tasks before deciding whether to work. You may decline in the next step. " + Home(facts) +
                (prior < 0 ? "" : "My last report covered " + (prior == 0 ? "two buildings" : "one building") +
                    " and paid " + lastPay + ". ") +
                "The local report covers one building and pays " + offerB + ". Adding a second building doubles the work " +
                (change == 0 ? "for no extra pay" : change > 0 ? "for " + change + " more cash" : "for " + -change + " less cash") +
                ". The area report pays " + offerA + " total. " +
                "Is adding the second building worth it? If yes choose area. If no choose local." + Reason;
        }

        internal static string Choose(HouseholdFacts facts, int offerA, int offerB, int prior, int lastPay, bool reverse = false)
        {
            string area = offerA > 0 ? "area (cover two buildings for " + offerA + " cash) or " : "";
            string local = offerB > 0 ? "local (cover one building for " + offerB + " cash) or " : "";
            return "These are one-off demand forecasts. Each option pays once. No ongoing position is offered. " +
                "Your regular employment is unchanged. " + Home(facts) +
                (prior < 0 ? "" : "I worked for the " + (prior == 0 ? "two-building" : "one-building") + " firm before. ") +
                (lastPay > 0 ? "Last contract pay " + lastPay + ". " : "") +
                "Choose " + (reverse ? local + area : area + local) +
                "leave (skip this round). Base your choice on workload and pay." + Reason;
        }

        // Kept only for the paired wording check in Tests.
        internal static string OriginalChoice(HouseholdFacts facts, int offerA, int offerB, int prior, int lastPay)
        {
            return "Choose one paid demand report. Both contracts end after one report. Long and short mean workload. Your regular employment is unchanged. " + Home(facts) +
                (prior < 0 ? "" : "I worked for the " + (prior == 0 ? "two-block" : "one-block") + " firm before. ") +
                (lastPay > 0 ? "Last contract pay " + lastPay + ". " : "") +
                "Choose " + (offerA > 0 ? "long (two blocks for " + offerA + " cash) or " : "") +
                (offerB > 0 ? "short (one block for " + offerB + " cash) or " : "") +
                "leave (skip new contracts this term)." + Reason;
        }

        internal static string Bargain(HouseholdFacts facts, int wage, int ask, bool collective)
        {
            return "Negotiate your side report pay. " + Home(facts) +
                (collective ? "The group minimum is 36. " : "") +
                "Choose request (ask for " + ask + ", the firm may refuse) or settle (commit at " + wage +
                " now)." + Reason;
        }

        internal static string Respond(int wage, int ask, int budget, int profit, int rival)
        {
            return "Your firm offered " + wage + " for a report. The applicant asks for " + ask +
                ". Uncommitted budget " + budget + ", profit " + profit + ". " +
                (rival > 0 ? "Rival offer " + rival + ". " : "No rival offer available. ") +
                "The applicant can decline. Choose raise (meet the request) or stand (keep your offer)." + Reason;
        }

        internal static string Final(HouseholdFacts facts, int wage, int ask, int final)
        {
            return "Decide on this side report. " + Home(facts) + "Original offer " + wage +
                ", my request " + ask + ", final offer " + final +
                ". Choose accept (do the report for " + final + " cash) or decline (keep my time)." + Reason;
        }

        private static string Block(int homes, int low, int stretched)
        {
            return homes + " homes, " + low + " low on supplies, " + stretched + " short of cash. ";
        }

        internal static string Forecast(int firm, int households, int low, int stretched,
            int otherCount, int otherLow, int otherStretched)
        {
            return "Forecast near-term consumer demand for the area described. " +
                "The first block has " + Block(households, low, stretched) +
                (firm == 0 ? "The second block has " + Block(otherCount, otherLow, otherStretched) : "") +
                "Low supplies may spur purchases. Tight cash may limit them. Counts may overlap. " +
                "Future sales are unknown. Is demand more likely strong or weak?" + Reason;
        }
    }
}
