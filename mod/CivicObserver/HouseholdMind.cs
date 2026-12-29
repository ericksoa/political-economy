using System;
using System.Globalization;

namespace CivicObserver
{
    // Synthetic dispositions are stable across changes in job, health and household role.
    internal struct Disposition
    {
        internal readonly int Patience, Loss, Social, Novelty;
        internal Disposition(int patience, int loss, int social, int novelty)
        {
            Patience = patience; Loss = loss; Social = social; Novelty = novelty;
        }

        private static int Draw(ref uint state)
        {
            state = unchecked(1664525u * state + 1013904223u);
            return 1 + (int)((state >> 12) % 99);
        }

        internal static Disposition FromCitizen(ushort traitSeed, short birthday)
        {
            uint state = ((uint)traitSeed << 16) | (ushort)birthday;
            return new Disposition(Draw(ref state), Draw(ref state), Draw(ref state), Draw(ref state));
        }

        internal string Summary
        {
            get { return Patience + " / " + Loss + " / " + Social + " / " + Novelty; }
        }

    }

    internal sealed class HouseholdFacts
    {
        internal bool Neighborhood { get; set; }
        internal int AdvisoryTrust { get; set; }
        internal int RecentUse { get; set; }
        internal int Usage { get { return DailyUse > 0 || !Neighborhood ? DailyUse : RecentUse; } }
        internal int People, Dependents, Cash, Income, Rent, Goods, DailyUse, Health;
        internal uint Shopping;
        internal string Role, Memory;
        internal Ballot Neighbors = Ballot.Abstain;
        internal bool RecentStrain, RecentShortage;
        internal Disposition Traits;
        internal bool Live { get; set; }

        // In live play use the same health boundary as the urgency score.
        // Small changes within that band no longer invalidate an otherwise identical prompt.
        internal string HealthCue
        {
            get { return Live ? (Health < 40 ? "below 40" : "at least 40") :
                Health.ToString(CultureInfo.InvariantCulture); }
        }

        // An advance choice is about a budget constraint, not the last digit of a balance.
        // Use the same boundaries for inference and for invalidating a standing answer.
        internal string BudgetCue
        {
            get
            {
                if (Cash < Rent) return "cash below rent";
                if ((long)Cash - Shopping < Rent) return "rent covered, limited shopping buffer";
                return "cash covers rent and prior shopping";
            }
        }

        internal string SuppliesCue
        {
            get
            {
                if (Goods <= 0) return "empty";
                if (10L * Goods <= Usage) return "at most a tenth of daily use";
                return "above a tenth of daily use";
            }
        }

        private string BudgetAndSupplies()
        {
            if (Live)
                return string.Format(CultureInfo.InvariantCulture,
                    "Budget: {0}. Income: {1}. Prior day shopping: {2}. Supplies: {3}. Daily use: {4}.\n",
                    BudgetCue, Income, Shopping, SuppliesCue, DailyUse) +
                    (Neighborhood && DailyUse <= 0 && RecentUse > 0 ?
                        "Use currently reads zero. The last positive reading within ten minutes was " +
                        RecentUse + ". Need may persist.\n" : "");
            return string.Format(CultureInfo.InvariantCulture,
                "Cash {0}, income {1}, rent {2}, prior day shopping {3}. Supplies {4}, daily use {5}.\n",
                Cash, Income, Rent, Shopping, Goods, DailyUse);
        }

        internal Choice Rule
        {
            get
            {
                return (long)Goods * 10 <= Usage || (long)Cash - Shopping >= Rent ?
                    Choice.Allow : Choice.Defer;
            }
        }

        // Illustrative weights only. The two motives can both be strong. Neither is a choice.
        private static int Bound(int v) { return Math.Max(0, Math.Min(v, 100)); }

        internal int Replenish
        {
            get
            {
                int scarcity = Usage <= 0 ? 0 : Goods <= 0 ? 55 :
                    10L * Goods <= Usage ? 40 : Goods < Usage ? 14 : 0;
                return Bound(scarcity + (100 - Traits.Patience + Traits.Novelty) / 4 +
                    (Dependents > 0 ? Traits.Social / 4 : 0) + (Health < 40 ? 14 : 0) +
                    (Role.Contains("worker") ? 6 : 0) + (RecentShortage ? 32 : 0));
            }
        }

        internal int Protect
        {
            get
            {
                int pressure = Cash < Rent ? 55 : (long)Cash - Shopping < Rent ? 22 : 0;
                return Bound(pressure + (Traits.Patience + Traits.Loss) / 4 +
                    (Role.Contains("student") ? 9 : 0) + (RecentStrain ? 32 : 0));
            }
        }

        // One rotating adult represents the household. Every ballot uses the opening
        // snapshot, without results, past peer advice or other households' details.
        internal string BallotPrompt()
        {
            return "You are one individual deciding what to advise your neighbors about household spending. " +
                "You can recommend buying supplies now or keeping money in reserve. " +
                "You get one vote. There is no guarantee of future savings.\n" +
                PersonalPriorities() +
                "Which loss worries you more today, running out of supplies or running out of money? " +
                "Speak for yourself. Give your main reason in 5 to 10 words. " +
                "Then choose the priority that fits you: restock (buy now) or reserve (keep cash).";
        }

        // Experimental, bounded conformity. Keep private motives intact for voting.
        internal int PeerWeight
        {
            get { return Neighbors == Ballot.Abstain ? 0 : Bound(Traits.Social) * 15 / 100; }
        }

        private string PersonalPriorities(bool shopping = false)
        {
            int restock = Bound(Replenish + (shopping && Neighbors == Ballot.Restock ? PeerWeight : 0));
            int protect = Bound(Protect + (shopping && Neighbors == Ballot.Reserve ? PeerWeight : 0));
            return string.Format(CultureInfo.InvariantCulture,
                    "My role is {0}. Health {1}/100. People {2}, children or teens {3}. ",
                    Role, HealthCue, People, Dependents) + BudgetAndSupplies() +
                "My last experience: " + (Memory ?? "none observed") + ".\n" +
                "My traits /100: patience, loss sensitivity, social priority, novelty: " + Traits.Summary + ".\n" +
                "My personal priorities today:\n" +
                (restock >= 60 ? "I urgently need supplies now. A shortage would really hurt." :
                 restock <= 30 ? "I feel no rush to replenish. I am comfortable waiting." :
                 "Restocking soon would be useful.") + " Restocking matters " + restock + "/100.\n" +
                (protect >= 60 ? "I am very worried about losing cash. Preserving my balance is vital." :
                 protect <= 30 ? "I am comfortable spending now. A temporary dip in cash is fine." :
                 "I want a reasonable cash cushion.") + " Protecting cash matters " + protect + "/100.\n";
        }

        private string NeighborCue()
        {
            if (Neighbors != Ballot.Reserve && Neighbors != Ballot.Restock) return "";
            return (Neighborhood ? "The paid neighborhood survey recommends " :
                "Other households in my building recommend ") +
                (Neighbors == Ballot.Reserve ? "keeping a cash reserve" : "restocking supplies") +
                (Neighborhood ? ". My trust in the surveyor is " + AdvisoryTrust + " (-5 to +5)" : "") +
                ". This is advice only. I can disagree.\n";
        }

        // No names, addresses, account IDs, item prices or other households' details.
        internal string Prompt()
        {
            return "You are one individual deciding what to do about your next household purchase. " +
                "You can allow the purchase now or defer it for one buying update before retry. " +
                "There is no quote. Waiting briefly is possible but savings are not guaranteed.\n" +
                PersonalPriorities(true) +
                NeighborCue() + "Speak for yourself. Give your main reason in 5 to 10 words. " +
                "Then choose the action that fits you: allow (buy now) or defer (wait).";
        }
    }
}
