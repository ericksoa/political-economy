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
        internal int People, Dependents, Cash, Income, Rent, Goods, DailyUse, Health;
        internal uint Shopping;
        internal string Role, Memory;
        internal bool RecentStrain, RecentShortage;
        internal Disposition Traits;

        internal Choice Rule
        {
            get
            {
                return (long)Goods * 10 <= DailyUse || (long)Cash - Shopping >= Rent ?
                    Choice.Allow : Choice.Defer;
            }
        }

        // Illustrative weights only. The two motives can both be strong. Neither is a choice.
        private static int Bound(int v) { return Math.Max(0, Math.Min(v, 100)); }

        internal int Replenish
        {
            get
            {
                int scarcity = DailyUse <= 0 ? 0 : Goods <= 0 ? 55 :
                    10L * Goods <= DailyUse ? 40 : Goods < DailyUse ? 14 : 0;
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

        // No names, addresses, account IDs, item prices or other households enter this prompt.
        internal string Prompt()
        {
            return "Roleplay one resident deciding when to make the next purchase. " +
                "allow means meet supply needs now. defer means protect cash briefly and retry one buying update later. " +
                "A delay cannot guarantee savings. No item or price is known. No age stereotypes.\n" +
                string.Format(CultureInfo.InvariantCulture,
                    "Current role: {0}. Health: {1}/100. People: {2}. Children or teens: {3}. " +
                    "Cash: {4}. Income: {5}. Rent: {6}. Prior day shopping: {7}. Supplies: {8}. Daily use: {9}.\n",
                    Role, Health, People, Dependents, Cash, Income, Rent, Shopping, Goods, DailyUse) +
                "Last personal experience: " + (Memory ?? "none observed") + ".\n" +
                "Personal traits /100: patience, loss sensitivity, social priority, novelty: " + Traits.Summary + ".\n" +
                "Your current motives after considering those circumstances: replenish supplies now " +
                Replenish + "/100, protect cash now " + Protect + "/100. Higher means more important. " +
                "Use your personal priorities. Pick allow or defer. Explain in under ten words.";
        }
    }
}
