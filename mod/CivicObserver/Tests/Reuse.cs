using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace CivicObserver
{
    // Separate exploratory replay. Each actor has its own short-lived plan.
    // Flyweight scenario state only, no shared household memory or game writes.
    internal static class Reuse
    {
        private static HouseholdFacts Facts(int actor, int step)
        {
            return new HouseholdFacts {
                Live = true, Neighborhood = true, People = 1 + actor % 3, Dependents = actor % 2,
                Role = actor % 2 == 0 ? "worker" : "student", Health = 61 + (step % 2),
                Cash = (step < 4 ? 2400 : 310) + actor + step, Rent = 520, Shopping = 505,
                Income = 1403 + actor * 17, Goods = step < 2 ? 20 : 0, DailyUse = 985,
                Traits = Disposition.FromCitizen((ushort)(actor + 330), 150), Memory = null,
                RecentStrain = false, RecentShortage = false,
                Neighbors = step < 6 ? Ballot.Abstain : Ballot.Reserve
            };
        }

        private static int Main(string[] args)
        {
            if (args.Length < 1 || args.Length > 2) return 2;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            string model = args[0] == "mini" ? "nemotron-mini:latest" : DecisionClient.Model;
            var first = LocalModel.Ask(model, Facts(100, 0));
            Console.WriteLine("Unloaded start " + model + " " + first.ElapsedMs + " ms " +
                (first.Failure ?? first.Selection));
            if (!first.Valid) return 1;
            if (args.Length == 1) return 0;
            if (model != DecisionClient.Model) return 2;
            using (var log = new StreamWriter(new FileStream(args[1], FileMode.CreateNew)))
            {
                log.AutoFlush = true;
                log.WriteLine("actor,step,reused,fresh,plan,fresh_ms,plan_ms,fresh_tokens,plan_tokens,allow_difference");
                int reused = 0, flips = 0;
                for (int actor = 0; actor < 20; actor++)
                {
                    ModelAnswer current = null;
                    HouseholdFacts input = null;
                    uint start = 0;
                    for (int step = 0; step < 9; step++)
                    {
                        var facts = Facts(actor, step);
                        uint frame = step == 8 ? 17001u : (uint)step * 1000;
                        bool skip = AdvanceChoice.Usable(frame, start, start + 1, current, input, facts);
                        ModelAnswer fresh = null;
                        if (actor % 2 == 0) fresh = LocalModel.Ask(model, facts);
                        if (!skip)
                        {
                            current = LocalModel.Ask(model, facts);
                            input = facts;
                            start = frame;
                        }
                        if (actor % 2 != 0) fresh = LocalModel.Ask(model, facts);
                        if (!fresh.Valid || !current.Valid || input.Prompt() != facts.Prompt())
                            throw new InvalidDataException("Missing reply or stale reuse");
                        if (skip) reused++;
                        if (current.Action != fresh.Action) flips++;
                        log.WriteLine(string.Join(",", actor, step, skip, fresh.Action, current.Action, fresh.ElapsedMs,
                            skip ? 0L : current.ElapsedMs, fresh.CountedTokens, skip ? 0 : current.CountedTokens,
                            Math.Abs(fresh.Scores["allow"] - current.Scores["allow"]).ToString("R")));
                    }
                }
                Console.WriteLine("180 steps, {0} reuses, {1} disagreements.", reused, flips);
            }
            return 0;
        }
    }
}
