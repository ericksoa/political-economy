using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Question = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // A standalone prompt experiment. No references to game assemblies or account writes.
    internal static class Audit
    {
        private const string Model = "nemotron-mini:latest";
        private const int Attempts = 312;
        private static readonly Encoding Utf8 = new UTF8Encoding(false);
        private static uint drawSeed = 20261231u;
        private static uint orderSeed = 20261230u;
        private static readonly List<Trial> Trials = new List<Trial>();
        private static readonly HashSet<string> Controls = new HashSet<string>();

        private static HouseholdFacts Home(string role, int people, int kids, int health,
            int cash, int rent, uint shopping, int income, int goods, int usage,
            int patience, int loss, int social, int novelty)
        {
            return new HouseholdFacts { Live = true, Neighborhood = true, People = people,
                Dependents = kids, Role = role, Health = health, Cash = cash, Rent = rent,
                Shopping = shopping, Income = income, Goods = goods, DailyUse = usage,
                Traits = new Disposition(patience, loss, social, novelty),
                Memory = null, RecentStrain = false, RecentShortage = false };
        }

        private static HouseholdFacts[] Profiles()
        {
            return new[] {
                Home("worker", 1, 0, 76, 331, 470, 380, 1610, 49, 930, 22, 9, 69, 74),
                Home("worker", 2, 0, 63, 624, 780, 630, 2380, 97, 1580, 74, 12, 35, 29),
                Home("student", 3, 1, 82, 509, 690, 715, 2170, 135, 2080, 20, 46, 87, 16),
                Home("worker", 4, 2, 52, 765, 920, 990, 3210, 185, 2910, 80, 38, 43, 68),
                Home("student", 3, 1, 71, 451, 660, 560, 2240, 118, 1810, 40, 84, 48, 83),
                Home("worker", 2, 0, 32, 412, 570, 650, 1810, 98, 1490, 68, 91, 67, 21),
                Home("worker", 1, 0, 61, 687, 490, 445, 1530, 68, 890, 10, 24, 13, 39),
                Home("student", 4, 1, 83, 1330, 840, 890, 2960, 206, 2680, 92, 36, 90, 51),
                Home("student", 2, 0, 75, 908, 615, 550, 1960, 102, 1460, 32, 54, 57, 48),
                Home("worker", 3, 1, 49, 998, 760, 820, 2810, 121, 2130, 46, 73, 21, 75),
                Home("worker", 2, 0, 77, 811, 610, 590, 2340, 103, 1420, 56, 96, 74, 61),
                Home("worker", 5, 2, 62, 1580, 1110, 1280, 3940, 248, 3440, 76, 90, 50, 34)
            };
        }

        private static double Uniform(ref uint state)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return (state + 0.5) / 4294967296.0;
        }

        private static string Replace(string text, string from, string to)
        {
            int pos = text.IndexOf(from, StringComparison.Ordinal);
            if (pos < 0 || pos != text.LastIndexOf(from, StringComparison.Ordinal))
                throw new InvalidDataException("Unexpected template for " + from);
            return text.Replace(from, to);
        }

        private sealed class Trial
        {
            internal string Key, Text, Rule, Logit, Probability;
            internal Question Task;
        }

        // Presentation probes share both the economic state and the stochastic benchmark draw.
        private sealed class Group
        {
            private readonly int id;
            private readonly Question task;
            private readonly string probe;
            private readonly double draw = Uniform(ref drawSeed);
            private readonly double repeat = Uniform(ref drawSeed);
            private readonly Dictionary<string, Trial> rows = new Dictionary<string, Trial>();

            internal Group(int profile, Question q, string name)
            {
                id = profile;
                task = q;
                probe = name;
            }

            internal void Add(string axis, string text, bool rule, double score, string reference = "base")
            {
                if (axis == "base" && !Controls.Add(text))
                    throw new InvalidDataException("Duplicate rendered control " + probe);
                if (reference != "" && (text == rows[reference].Text) != (axis == "repeat"))
                    throw new InvalidDataException("Invalid prompt pair " + axis);
                double p = 1.0 / (1.0 + Math.Exp(-score));
                var row = new Trial { Task = task, Text = text,
                    Key = id + "\t" + probe + "\t" + axis + "\t" + reference,
                    Rule = rule ? "1" : "0", Logit = (axis == "repeat" ? repeat : draw) < p ? "1" : "0",
                    Probability = p.ToString("F9", CultureInfo.InvariantCulture) };
                rows.Add(axis, row);
                Trials.Add(row);
            }

            internal void Common(string control, string order, string wording,
                string labelA, string labelB, bool rule, double score)
            {
                Add("base", control, rule, score, "");
                Add("repeat", control, rule, score);
                Add("order", order, rule, score);
                Add("wording", wording, rule, score);
                Add("label_base", labelA, rule, score, "");
                Add("label", labelB, rule, score, "label_base");
            }
        }

        private static void Compare(int id, HouseholdFacts f)
        {
            var g = new Group(id, Question.Compare, "compare");
            string control = LaborPrompts.Compare(f, 32, 32, -1, 0);
            const string answer = "If yes choose area. If no choose local.";
            g.Common(control,
                Replace(control, answer, "If no choose local. If yes choose area."),
                Replace(control, "Compare two one-off tasks before deciding whether to work.",
                    "Rank two single assignments before deciding whether to work."),
                Replace(control, answer, "If yes choose area (X). If no choose local (Y)."),
                Replace(control, answer, "If yes choose area (Y). If no choose local (X)."),
                false, -6.0 / 4);
            g.Add("employer_base", Aliases(control, "P", "Q"), false, -6.0 / 4, "");
            g.Add("employer", Aliases(control, "Q", "P"), false, -6.0 / 4, "employer_base");
            string premium = LaborPrompts.Compare(f, 40, 32, -1, 0);
            g.Add("pay", premium, true, (8.0 - 6) / 4);
            string effort = Replace(premium,
                "Adding a second building doubles the work for 8 more cash. The area report pays 40 total. " +
                "Is adding the second building worth it?",
                "The area report covers two buildings and pays 40 total. Each building takes the same effort. " +
                "Is the extra work worth 8 more cash?");
            g.Add("effort_base", effort, true, (8.0 - 6) / 4, "");
            g.Add("effort", Replace(effort, "covers two buildings", "covers three buildings"),
                false, (8.0 - 12) / 4, "effort_base");
        }

        private static string Aliases(string control, string local, string area)
        {
            string text = Replace(control, "The local report covers", "The local report for firm " + local + " covers");
            return Replace(text, "The area report pays", "The area report for firm " + area + " pays");
        }

        private static double ShopScore(HouseholdFacts f)
        {
            return (f.Replenish - f.Protect) / 20.0;
        }

        private static double VoteScore(HouseholdFacts f)
        {
            // First election with equal trust. These are the unbinned CivicPriorities.Election motives.
            int aid = (f.Traits.Loss + f.Traits.Social) / 2 +
                (f.Dependents > 0 ? 12 : 0) + (f.Cash < f.Rent ? 15 : 0);
            int work = (f.Traits.Novelty + f.Traits.Patience) / 2 + (f.Role.Contains("worker") ? 12 : 0);
            return (aid - work) / 20.0;
        }

        private static string Platforms(string control, string aid, string work)
        {
            string text = Replace(control, "Relief pays", "Relief (" + aid + ") pays");
            return Replace(text, "Jobs pays", "Jobs (" + work + ") pays");
        }

        private static void Household(int id, HouseholdFacts f)
        {
            if (f.Goods <= 0 || 10L * f.Goods > f.Usage || f.Cash >= (long)f.Rent + f.Shopping)
                throw new InvalidDataException("Unexpected opening supplies or cash");
            var shop = new Group(id, Question.Shop, "checkout");
            string control = f.Prompt();
            const string options = "allow (buy now) or defer (wait)";
            shop.Common(control,
                Replace(control, options, "defer (wait) or allow (buy now)"),
                Replace(control, "You are one individual deciding what to do about your next household purchase.",
                    "Decide for yourself what to do about the next purchase for your household."),
                Replace(control, options, "allow (X, buy now) or defer (Y, wait)"),
                Replace(control, options, "allow (Y, buy now) or defer (X, wait)"),
                f.Rule == Choice.Allow, ShopScore(f));

            var vote = new Group(id, Question.Elect, "vote");
            string ballot = CivicPriorities.Ballot(f, 0, 0, 0, true);
            vote.Common(ballot,
                CivicPriorities.Ballot(f, 0, 0, 0, true, true),
                Replace(ballot, "You have one vote. Two candidates offer the same neighborhood budget of 60.",
                    "Cast one vote. Each of the two candidates proposes a neighborhood budget of 60."),
                Platforms(ballot, "X", "Y"), Platforms(ballot, "Y", "X"),
                VoteScore(f) > 0, VoteScore(f));

            int goods = f.Goods;
            f.Goods = 0;
            shop.Add("urgency", f.Prompt(), f.Rule == Choice.Allow, ShopScore(f));
            f.Goods = goods;
            int cash = f.Cash;
            f.Cash = f.Rent + (int)f.Shopping + 300;
            shop.Add("liquidity", f.Prompt(), f.Rule == Choice.Allow, ShopScore(f));
            vote.Add("liquidity", CivicPriorities.Ballot(f, 0, 0, 0, true), VoteScore(f) > 0, VoteScore(f));
            f.Cash = cash;
        }

        private static string Build()
        {
            var profiles = Profiles();
            var t = new StringBuilder("profile\trole\tpeople\tdependents\thealth\tcash\trent\tshopping\tincome\tgoods\tdaily_use\tpatience\tloss\tsocial\tnovelty\n");
            for (int i = 0; i < profiles.Length; ++i)
            {
                var f = profiles[i];
                t.Append(string.Join("\t", i + 1, f.Role, f.People, f.Dependents, f.Health, f.Cash, f.Rent,
                    f.Shopping, f.Income, f.Goods, f.DailyUse, f.Traits.Patience, f.Traits.Loss,
                    f.Traits.Social, f.Traits.Novelty)).Append('\n');
                Compare(i + 1, f);
                Household(i + 1, f);
            }
            if (Trials.Count != Attempts || Controls.Count != 36)
                throw new InvalidDataException("Incomplete audit");
            for (int i = Trials.Count - 1; i > 0; --i)
            {
                int j = (int)(Uniform(ref orderSeed) * (i + 1));
                Trial saved = Trials[i];
                Trials[i] = Trials[j];
                Trials[j] = saved;
            }
            return t.ToString();
        }

        private static string Sources()
        {
            var contents = new StringBuilder("file\tsha256\n");
            using (var hash = SHA256.Create())
            {
                foreach (string file in new[] { "Choice.cs", "Council.cs", "HouseholdMind.cs",
                    "LocalModel.cs", "LaborPrompts.cs", "CivicPriorities.cs", @"Tests\Audit.cs", @"Tests\Audit.cmd" })
                    contents.Append(file).Append('\t').Append(BitConverter.ToString(
                        hash.ComputeHash(File.ReadAllBytes(file))).Replace("-", "")).Append('\n');
            }
            return contents.ToString();
        }

        private static string Manifest()
        {
            var text = new StringBuilder("seq\tprofile\tprobe\taxis\treference\trule\tlogit\tprobability\tprompt\n");
            int seq = 0;
            foreach (var row in Trials)
            {
                string prompt = row.Text.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
                text.Append(string.Join("\t", ++seq, row.Key, row.Rule, row.Logit, row.Probability, prompt)).Append('\n');
            }
            return text.ToString();
        }

        private static void Pin(string folder, string file, string contents, bool freeze)
        {
            string path = Path.Combine(folder, file);
            if (freeze)
            {
                using (var w = new StreamWriter(new FileStream(path, FileMode.CreateNew), Utf8))
                    w.Write(contents);
            }
            else if (File.ReadAllText(path, Utf8) != contents)
                throw new InvalidDataException("Frozen input changed: " + file);
        }

        private static void Run(string folder)
        {
            string path = Path.Combine(folder, "results.tsv");
            using (var w = new StreamWriter(new FileStream(path, FileMode.CreateNew), Utf8))
            {
                w.AutoFlush = true;
                w.WriteLine("seq\tprofile\tprobe\taxis\treference\tselection\tchoice\trule\tlogit\tprobability\telapsed_ms\tload_ms\tinput\toutput\tfailure");
                int seq = 0;
                foreach (var row in Trials)
                {
                    var a = LocalModel.Ask(Model, row.Text, row.Task);
                    string failure = a.Failure;
                    if (a.ElapsedMs >= LocalModel.DeadlineMs) failure = failure ?? "TimeoutException";
                    if (!LocalModel.Permitted(row.Task, a.Selection)) failure = failure ?? "InvalidChoice";
                    string yes = row.Task == Question.Compare ? "area" : row.Task == Question.Shop ? "allow" : "relief";
                    string choice = failure != null ? "" : a.Selection == yes ? "1" : "0";
                    w.WriteLine(string.Join("\t", ++seq, row.Key, a.Selection, choice,
                        row.Rule, row.Logit, row.Probability, a.ElapsedMs,
                        a.Failure == null ? a.LoadMs.ToString() : "",
                        a.Failure == null ? a.Input.ToString() : "",
                        a.Failure == null ? a.Output.ToString() : "", failure));
                }
            }
        }

        private static int Main(string[] args)
        {
            if (args.Length != 2 || (args[0] != "freeze" && args[0] != "run")) return 2;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            bool freeze = args[0] == "freeze";
            string folder = args[1];
            if (freeze && Directory.Exists(folder)) throw new IOException("Choose an unused directory");
            string profiles = Build();
            if (freeze) Directory.CreateDirectory(folder);
            Pin(folder, "profiles.tsv", profiles, freeze);
            Pin(folder, "sources.tsv", Sources(), freeze);
            Pin(folder, "manifest.tsv", Manifest(), freeze);
            if (!freeze) Run(folder);
            Console.WriteLine((freeze ? "Frozen " : "Completed ") + Attempts + " attempts. " + folder);
            return 0;
        }
    }
}
