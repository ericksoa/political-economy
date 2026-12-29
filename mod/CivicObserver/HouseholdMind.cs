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

        internal string Motivation
        {
            get
            {
                return (Patience >= 50 ? "I can wait. " : "I dislike waiting. ") +
                    (Loss >= 50 ? "I hate losing my cash cushion. " : "I am comfortable spending my buffer. ") +
                    (Social >= 50 ? "Meeting shared needs comes first. " : "I value personal discretion. ") +
                    (Novelty >= 50 ? "I want to try things now." : "I prefer to plan ahead.");
            }
        }
    }

    internal sealed class HouseholdFacts
    {
        internal int People, Dependents, Cash, Income, Rent, Goods, DailyUse, Health;
        internal uint Shopping;
        internal string Role, Memory;
        internal Disposition Traits;

        internal Choice Rule
        {
            get
            {
                return (long)Goods * 10 <= DailyUse || (long)Cash - Shopping >= Rent ?
                    Choice.Allow : Choice.Defer;
            }
        }

        // No names, addresses, account IDs, item prices or other households enter this prompt.
        internal string Prompt()
        {
            return "Make a personal advance decision about the next household purchase. " +
                "Choose allow (proceed as usual) or defer (wait one buying update, then retry). " +
                "Waiting briefly preserves cash now but cannot guarantee savings. " +
                "No price or item is known. Do not invent either. No age stereotypes. " +
                "Answer as this individual, using the current pressures and your own priorities. " +
                "When needs conflict with preferences, weigh both. " +
                "Explain the tradeoff in one short sentence, at most 120 characters.\n" +
                "My disposition: " + Traits.Motivation + "\n" +
                "Patience, sensitivity to cash loss, social priority, novelty (0 to 100): " + Traits.Summary + ".\n" +
                string.Format(CultureInfo.InvariantCulture,
                    "Current role: {0}. Health: {1}/100. People: {2}. Children or teens: {3}. " +
                    "Cash: {4}. Income: {5}. Rent: {6}. Prior day shopping: {7}. Supplies: {8}. Daily use: {9}.\n",
                    Role, Health, People, Dependents, Cash, Income, Rent, Shopping, Goods, DailyUse) +
                "Current pressures: " +
                (Goods <= 0 ? "out of supplies. " : (long)Goods * 10 <= DailyUse ? "nearly out. " :
                    Goods >= DailyUse && DailyUse > 0 ? "plenty of supplies. " : "some supplies. ") +
                (Cash < Rent ? "cash below rent. " : (long)Cash - Shopping < Rent ? "tight cash. " : "cash cushion. ") +
                (Dependents > 0 ? "younger household members rely on shared supplies. " : "") +
                (Health < 40 ? "immediate health needs matter. " : "") +
                (Role == "student" ? "study costs may be ahead. " : Role == "worker" ? "consider work demands. " : "") +
                "\nLast personal experience: " + (Memory ?? "none observed") + ".";
        }
    }
}
