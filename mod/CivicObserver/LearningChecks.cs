using System;
using System.Collections.Generic;
using System.Linq;

namespace CivicObserver
{
    internal static class LearningChecks
    {
        // Hold physical choices fixed across menus. A missed reorder in the
        // second memory cycle gives that policy a distinct history to carry.
        private static string Pick(FirmRequest r, bool swap, bool stopOrders)
        {
            if (r.Stage == "price") return r.Day == 1 && r.Actor == 1 ? "six" : "four";
            if (r.Stage == "joint") return r.Day == 1 ? "six" : "four";
            if (r.Stage == "forecast") return "two";
            if (r.Stage == "order") return stopOrders ? "none" : "regular";
            if (r.Day == 6) return "wait";
            string north = swap ? "south" : "north", south = swap ? "north" : "south";
            return r.Labels.Contains(north) && !(r.Day == 2 && r.Actor == 0) ? north : south;
        }

        private static FirmBatch Play(int run)
        {
            var b = LearningStudy.Create(run);
            while (!b.Done && b.Calls.Count < 2240)
                b.Apply(new ModelAnswer { Selection = Pick(b.Current, run == 5, b.Arm == 6) });
            if (!b.Done || b.Failure != null) throw new InvalidOperationException("Incomplete learning run " + run);
            return b;
        }

        private static bool Reuse(FirmBatch b)
        {
            var uses = b.Uses.SelectMany((list, index) => list.Select(r => new { Cycle = index / 5, R = r }));
            var groups = uses.GroupBy(x => new { x.Cycle, x.R.Actor, x.R.Stage, x.R.Question, x.R.Prompt });
            return groups.Count() == b.Calls.Count && uses.Count() == b.Calls.Count + b.Reused &&
                uses.Select(x => x.R.Call).Distinct().Count() == b.Calls.Count &&
                groups.All(g => g.All(x => x.R.Call == g.First().R.Call && x.R.Pick == b.Calls[x.R.Call - 1].Selection)) &&
                b.Uses[0].Select(r => r.Call).SequenceEqual(b.Uses[1].Select(r => r.Call));
        }

        private static bool PrivateHistory(FirmBatch b, int index)
        {
            var m = b.Markets[index];
            for (int i = 0; i < 2; ++i)
            {
                string text = "";
                for (int j = 1; j < index && m.Policy == "memory"; j += 5)
                {
                    var prior = b.Markets[j];
                    var own = prior.History.Select(d => d.Shops[i]);
                    string record = prior.Experience(i);
                    var byPrice = new[] { 4, 6, 8 }.Select(p => own.Where(s => s.Price == p).Sum(s => s.Sold) +
                        "/" + own.Count(s => s.Price == p));
                    string row = " " + string.Join(",", new[] { prior.Cycle, own.Sum(s => s.Sold),
                        own.Sum(s => s.Revenue - 3 * s.Sold), own.Sum(s => s.Wanted), own.Sum(s => s.Ordered),
                        own.Sum(s => s.Received), own.Count(s => s.Opening + s.Received == 0),
                        own.Take(7).Count(s => s.Stock == 0 && s.Ordered == 0) }) + "," + string.Join(",", byPrice) + ".";
                    if (record != row) return false;
                    text += record;
                }
                if (m.Memory[i] != text) return false;
            }
            return b.Uses[index].All(r => {
                string expected = r.Stage == "price" || r.Stage == "forecast" || r.Stage == "order" ?
                    m.Memory[r.Actor] : "";
                int start = r.Prompt.IndexOf(" Prior cycles.", StringComparison.Ordinal);
                return expected == "" ? start < 0 : start >= 0 &&
                    r.Prompt.Contains("prices 4, 6, 8." + expected + (r.Stage == "price" ? " Choose" :
                        r.Stage == "forecast" ? " Forecast" : " Your demand")) &&
                    r.Prompt.LastIndexOf(" Prior cycles.", StringComparison.Ordinal) == start;
            });
        }

        private static IEnumerable<string> BeforeRestriction(FirmBatch b, int index)
        {
            foreach (var r in b.Uses[index].Where(q => q.Day < 4))
            {
                string record = r.Actor < 2 ? b.Markets[index].Memory[r.Actor] : "";
                yield return record == "" ? r.Key : r.Key.Replace(record, "");
            }
        }

        private static bool Policy(FirmBatch b, int index)
        {
            var m = b.Markets[index];
            var questions = b.Uses[index];
            int target = index % 5 == 3 ? 3 : index % 5 >= 2 ? 2 : 0;
            bool joint = index % 5 == 4;
            if (questions.Count(r => r.Stage == "forecast") != (target == 0 ? 14 : 0) ||
                questions.Any(r => r.Stage == "order") != (target == 0)) return false;
            return m.History.All(d => {
                var prices = questions.Where(r => r.Day == d.Day && (r.Stage == "price" || r.Stage == "joint"));
                if (joint ? !prices.Where(r => r.Stage == "joint" && r.Actor == 0).Any() || prices.Count() != 1 ||
                    d.Shops.Any(s => s.Price != (d.Day == 1 ? 6 : 4)) :
                    !prices.Where(r => r.Stage == "price").Select(r => r.Actor).SequenceEqual(new[] { 0, 1 })) return false;
                return target == 0 || d.Shops.All(s => s.Forecast == 0 &&
                    s.Ordered == (d.Day == 8 ? 0 : Math.Min(s.Cash / 3, Math.Max(0, target - s.Stock))));
            });
        }

        private static void Menus(Action<bool, string> check, FirmBatch b, int run)
        {
            var first = b.Uses[0].Where(r => r.Day == 1 && r.Stage == "shop").ToList();
            var r0 = first[0];
            string north = run == 5 ? "south" : "north", south = run == 5 ? "north" : "south";
            string[] labels = { north, south, "wait" };
            int rotation = run == 2 || run == 3 ? run - 1 : 0;
            string payload = DecisionClient.Payload(r0.Prompt, r0.Question, r0.Rotation);
            int pos = payload.IndexOf("criteria", StringComparison.Ordinal);
            foreach (var label in labels.Skip(rotation).Concat(labels.Take(rotation)))
                pos = pos < 0 ? -1 : payload.IndexOf("\"" + label + "\":", pos, StringComparison.Ordinal);
            check(pos >= 0 && payload.Contains("\"BothStores\":") && first.Count == 4 &&
                first.All(r => r.Pick == north && r.Labels[0] == labels[rotation] &&
                    r.Prompt.Contains(north + " buys one ration at 4 credits with 2 on hand") &&
                    r.Prompt.Contains(south + " buys one ration at 6 credits with 2 on hand")),
                "all first choices see the same shelves and matching model criteria in run " + run);
            int offset = run == 4 ? 2 : 0;
            var homes = b.Markets[0].History[0].Homes;
            var retry = b.Uses[0].Single(r => r.Day == 2 && r.Stage == "retry");
            check(Enumerable.Range(0, 4).All(k => {
                var h = homes[(k + offset) % 4];
                return h.First == "north" && h.Retry == (k < 2 ? "-" : "south") &&
                    h.Seller == (k < 2 ? "north" : "south") && h.Spent == (k < 2 ? 4 : 6);
            }) && retry.Pick == south && retry.Prompt.Contains(south + " buys one ration at 4 credits with 1 on hand") &&
                b.Markets[17].History[3].Homes[(3 + offset) % 4].Seller == "north" &&
                b.Markets[17].History[4].Homes[offset].Seller == "south",
                "first choices clear before retries, preserving physical payments and rotating priority in run " + run);
        }

        internal static void Run(Action<bool, string> check)
        {
            string[] names = { "reset", "memory", "par2", "par3", "joint" };
            var runs = Enumerable.Range(1, 6).Select(Play).ToArray();
            var arms = Enumerable.Range(0, 20);
            check(runs.All(b => b.Markets.Length == 20 && b.Markets.Select(m => m.Book).Distinct().Count() == 20 &&
                arms.All(i => {
                    var m = b.Markets[i];
                    return m.Policy == names[i % 5] && m.Cycle == i / 5 + 1 && m.Book.Audit() && m.History.Count == 8 &&
                        m.History[0].Shops.All(s => s.Opening == 2 && s.Cash == 12 + s.Revenue) &&
                        m.History[0].Homes.Select(h => h.Cash + h.Spent).SequenceEqual(new[] { 32, 40, 48, 56 }) &&
                        m.History.All(d => d.Cap == (d.Day == 1 ? 0 : i >= 15 && (d.Day == 4 || d.Day == 5) ? 1 : 4));
                })), "twenty fresh ledgers with restricted deliveries only in cycle four on days four and five");
            check(runs.All(Reuse), "one call per actor, stage and visible question within a cycle only");
            check(runs.All(b => arms.All(i => Policy(b, i))), "only discretionary orders use forecasts, one joint price covers both shops");
            check(runs.All(b => arms.All(i => PrivateHistory(b, i)) &&
                Enumerable.Range(0, 5).All(i => BeforeRestriction(b, 10 + i).SequenceEqual(BeforeRestriction(b, 15 + i)))),
                "only own completed cycles reach managers, with no warning of the delivery restriction");
            for (int i = 0; i < runs.Length; i++) Menus(check, runs[i], i + 1);
            check(runs[0].Uses.SelectMany(u => u).Select(r => r.Key).SequenceEqual(
                runs[5].Uses.SelectMany(u => u).Select(r => r.Key)) && runs[0].Calls[0] != runs[5].Calls[0],
                "the final repeat starts a fresh pass through the original states");
            var closed = runs[0];
            int count = closed.Calls.Count;
            closed.Apply(new ModelAnswer { Selection = "four" });
            check(closed.Calls.Count == count && closed.Current == null, "completed learning runs ignore late answers");

            var bad = LearningStudy.Create(5);
            while (!bad.Done && bad.Current.Stage != "retry" && bad.Calls.Count < 8)
                bad.Apply(new ModelAnswer { Selection = Pick(bad.Current, true, false) });
            bad.Apply(new ModelAnswer { Selection = "south" });
            bad.Apply(new ModelAnswer { Selection = "north" });
            check(bad.Done && bad.Failure != null && bad.Calls.Count == 6 && bad.Markets[0].Book.OrderCount == 2 &&
                bad.Markets.All(m => m.History.Count == 0), "reject the unavailable physical label without a second checkout");
        }
    }
}
