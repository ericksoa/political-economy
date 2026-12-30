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
    // Two isolated model sessions use one immutable schedule. No game or household writes.
    internal static class Paired
    {
        private const string Header = "seq\tprofile\tprobe\taxis\treference\trule\tlogit\tprobability\tdraw\tone\tzero";
        private const string Mini = "nemotron-mini:latest";
        private static readonly Encoding Utf8 = new UTF8Encoding(false);
        private static readonly List<Row> Plan = new List<Row>();
        private static readonly HashSet<string> Controls = new HashSet<string>();
        private static uint shuffle = 30122045u, logit = 30122046u, sample = 30122047u;

        private static double Uniform(ref uint state)
        {
            state = unchecked(1664525u * state + 1013904223u);
            return (state + 0.5) / 4294967296.0;
        }

        private static string Swap(string prompt, string from, string to)
        {
            if (prompt.IndexOf(from, StringComparison.Ordinal) < 0 ||
                prompt.IndexOf(from, StringComparison.Ordinal) != prompt.LastIndexOf(from, StringComparison.Ordinal))
                throw new InvalidDataException("Template drift at " + from);
            return prompt.Replace(from, to);
        }

        private sealed class Row
        {
            internal string Key, Prompt, One, Zero;
            internal Question Task;
            internal double Draw;
        }

        private sealed class Probe
        {
            private readonly int id;
            private readonly Question task;
            private readonly string name, one, zero;
            private readonly double random = Uniform(ref logit), draw = Uniform(ref sample);
            private readonly Dictionary<string, string> prompts = new Dictionary<string, string>();

            internal Probe(int profile, Question q, string probe, string yes, string no)
            {
                id = profile;
                task = q;
                name = probe;
                one = yes;
                zero = no;
                if (!LocalModel.Permitted(q, yes) || !LocalModel.Permitted(q, no) || yes == no)
                    throw new InvalidDataException("Invalid options for " + probe);
            }

            internal void Add(string axis, string text, double z, string reference = "base", bool? rule = null)
            {
                if (axis == "base" && !Controls.Add(text)) throw new InvalidDataException("Duplicate " + name);
                if (reference != "" && (text == prompts[reference]) != (axis == "repeat"))
                    throw new InvalidDataException("Unmatched " + axis);
                prompts.Add(axis, text);
                double p = 1 / (1 + Math.Exp(-z));
                double u = axis == "repeat" ? Uniform(ref logit) : random;
                double v = axis == "repeat" ? Uniform(ref sample) : draw;
                Plan.Add(new Row { Task = task, Prompt = text, One = one, Zero = zero, Draw = v,
                    Key = string.Join("\t", id, name, axis, reference, (rule ?? (z > 0)) ? 1 : 0,
                        u < p ? 1 : 0, p.ToString("R"), v.ToString("R"), one, zero) });
            }

            internal void Start(string text, string first, string join, string second,
                string opening, string equivalent, double z, bool? rule = null)
            {
                string menu = first + join + second;
                string a = task == Question.Elect ? "Relief" : one;
                string b = task == Question.Elect ? "Jobs" : zero;
                Add("base", text, z, "", rule);
                Add("repeat", text, z, "base", rule);
                Add("order", Swap(text, menu, second + join + first), z, "base", rule);
                Add("wording", Swap(text, opening, equivalent), z, "base", rule);
                string xy = Swap(first, a, a + " (X)") + join + Swap(second, b, b + " (Y)");
                string yx = Swap(first, a, a + " (Y)") + join + Swap(second, b, b + " (X)");
                Add("label_base", Swap(text, menu, xy), z, "", rule);
                Add("label", Swap(text, menu, yx), z, "label_base", rule);
            }
        }

        private static void Compare(int id, HouseholdFacts f)
        {
            var probe = new Probe(id, Question.Compare, "compare", "area", "local");
            string text = LaborPrompts.Compare(f, 32, 32, id % 2, 32);
            probe.Start(text, "If yes choose area.", " ", "If no choose local.",
                "Compare two one-off tasks", "Rank two single assignments", -6.0 / 4);
            string aliases = Swap(Swap(text, "The local report covers", "The local report for firm P covers"),
                "The area report pays", "The area report for firm Q pays");
            probe.Add("employer_base", aliases, -6.0 / 4, "");
            probe.Add("employer", Swap(Swap(aliases, "P covers", "Q covers"), "Q pays", "P pays"), -6.0 / 4, "employer_base");
            string pay = LaborPrompts.Compare(f, 40, 32, id % 2, 32);
            probe.Add("pay", pay, (8.0 - 6) / 4);
            string effort = Swap(pay, "Adding a second building doubles the work for 8 more cash. " +
                "The area report pays 40 total. Is adding the second building worth it?",
                "The area report covers two buildings and pays 40 total. Each building takes the same effort. " +
                "Is the extra work worth 8 more cash?");
            probe.Add("effort_base", effort, (8.0 - 6) / 4, "");
            probe.Add("effort", Swap(effort, "covers two buildings", "covers three buildings"),
                (8.0 - 12) / 4, "effort_base");
        }

        private static void Checkout(int id, HouseholdFacts f)
        {
            var probe = new Probe(id, Question.Shop, "checkout", "allow", "defer");
            probe.Start(f.Prompt(), "allow (buy now)", " or ", "defer (wait)",
                "You are one individual deciding what to do about your next household purchase.",
                "Decide for yourself what to do about the next purchase for your household.",
                (f.Replenish - f.Protect) / 20.0, f.Rule == Choice.Allow);
            int cash = f.Cash, goods = f.Goods;
            f.Cash = f.Rent + (int)f.Shopping + 300;
            probe.Add("liquidity", f.Prompt(), (f.Replenish - f.Protect) / 20.0, rule: f.Rule == Choice.Allow);
            f.Cash = cash;
            f.Goods = 0;
            probe.Add("urgency", f.Prompt(), (f.Replenish - f.Protect) / 20.0, rule: f.Rule == Choice.Allow);
            f.Goods = goods;
        }

        private static double VoteScore(HouseholdFacts f)
        {
            int aid = (f.Traits.Loss + f.Traits.Social) / 2 + (f.Dependents > 0 ? 12 : 0) + (f.Cash < f.Rent ? 15 : 0);
            int work = (f.Traits.Novelty + f.Traits.Patience) / 2 + (f.Role.Contains("worker") ? 12 : 0);
            return (aid - work) / 20.0;
        }

        private static void Vote(int id, HouseholdFacts f)
        {
            var probe = new Probe(id, Question.Elect, "vote", "relief", "jobs");
            probe.Start(CivicPriorities.Ballot(f, 0, 0, 0, true),
                "Relief pays 20 for work and 40 in aid.", " ", "Jobs pays 40 for community work and 20 in hardship aid.",
                "You have one vote.", "Cast a single vote.", VoteScore(f));
            int cash = f.Cash;
            f.Cash = f.Rent + (int)f.Shopping + 300;
            probe.Add("liquidity", CivicPriorities.Ballot(f, 0, 0, 0, true), VoteScore(f));
            f.Cash = cash;
        }

        private static void Bargain(int id, HouseholdFacts f, int wage)
        {
            var probe = new Probe(id, Question.Bargain, "bargain", "request", "settle");
            probe.Start(LaborPrompts.Bargain(f, wage, wage + 2, false),
                "request (ask for " + (wage + 2) + ", the firm may refuse)", " or ",
                "settle (commit at " + wage + " now)", "Negotiate your side report pay.",
                "Bargain over pay for your side report.", (2.0 - 4) / 2);
            probe.Add("premium", LaborPrompts.Bargain(f, wage, wage + 8, false), (8.0 - 4) / 2);
        }

        private static void Invest(int id, int wage, bool worker)
        {
            var project = new Production(new[] { "A", "B", "Buyer", "Supplier" },
                new[] { "H1", "H2" }, new[] { 100, 200 }, true, worker);
            var plant = project.Plants[0];
            plant.Human = 2;
            plant.Wages = 2 * wage;
            var a = plant.Account;
            for (int term = 1; term <= 9; ++term)
                if (!a.Open(term, plant.Human, plant.Wages, false) || !a.RecordSale() ||
                    !a.RecordDividend(a.DistributionLimit)) throw new InvalidDataException("Invalid firm");
            if (!a.CanInvest || a.NetCash < 96) throw new InvalidDataException("Unfunded variant");
            var probe = new Probe(id, Question.Invest, "invest", "invest", "retain");
            string text = project.Prompt(0);
            probe.Start(text, "invest to buy the machine", " or ", "retain to keep cash",
                "You manage a reporting firm.", "You run a reporting company.", (2 * wage - 24) / 12.0);
            probe.Add("cost", Swap(text, "A machine costs 24 now", "A machine costs 96 now"), (2 * wage - 96) / 12.0);
        }

        private static string Build()
        {
            var profiles = new StringBuilder("profile\trole\tpeople\tdependents\thealth\tcash\trent\tshopping\tincome\tgoods\tdaily_use\tpatience\tloss\tsocial\tnovelty\tprior\tsettle\tfirm_wage\tworker_share\n");
            for (int i = 0; i < 12; ++i)
            {
                int id = i + 1, children = i / 3 % 2, people = 1 + i % 2 + children;
                int rent = 495 + 31 * i, usage = 850 * people + 47 * i;
                int wage = 24 + 8 * (i % 3), firm = new[] { 24, 32, 36, 40, 44, 48 }[i % 6];
                var f = new HouseholdFacts { Live = true, Neighborhood = true,
                    Role = i % 2 == 0 ? "worker" : "student", People = people, Dependents = children,
                    Health = 54 + 3 * i, Cash = rent + (i < 6 ? -133 : 163), Rent = rent,
                    Income = 1450 + 440 * people + 57 * i, Shopping = (uint)(345 * people + 19 * i),
                    Goods = usage / (11 + i), DailyUse = usage, Memory = null, RecentStrain = false,
                    RecentShortage = false, Traits = new Disposition(children == 0 ? 18 : 88,
                        new[] { 9, 52, 96 }[i % 3], 7 + (37 * i % 90), 4 + (61 * i % 93)) };
                profiles.Append(string.Join("\t", id, f.Role, people, children, f.Health, f.Cash, rent, f.Shopping,
                    f.Income, f.Goods, usage, f.Traits.Patience, f.Traits.Loss, f.Traits.Social, f.Traits.Novelty,
                    id % 2, wage, firm, i < 6 ? 1 : 0)).Append('\n');
                Compare(id, f);
                Checkout(id, f);
                Vote(id, f);
                Bargain(id, f, wage);
                Invest(id, firm, i < 6);
            }
            if (Plan.Count != 480 || Controls.Count != 60) throw new InvalidDataException("Incomplete plan");
            for (int i = Plan.Count - 1; i > 0; --i)
            {
                int j = (int)(Uniform(ref shuffle) * (i + 1));
                Row saved = Plan[i];
                Plan[i] = Plan[j];
                Plan[j] = saved;
            }
            return profiles.ToString();
        }

        private static string Manifest()
        {
            var text = new StringBuilder(Header + "\tprompt\n");
            int seq = 0;
            foreach (var row in Plan)
            {
                string prompt = row.Prompt.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n");
                text.Append(string.Join("\t", ++seq, row.Key, prompt)).Append('\n');
            }
            return text.ToString();
        }

        private static string Sources()
        {
            var text = new StringBuilder("file\tsha256\n");
            using (var hash = SHA256.Create())
                foreach (string file in new[] { "Choice.cs", "Council.cs", "HouseholdMind.cs", "CivicPriorities.cs",
                    "LocalModel.cs", "DecisionClient.cs", "BalancedTransfer.cs", "LaborBook.cs", "LaborPrompts.cs",
                    "LaborMarket.cs", "CapitalAccount.cs", "Production.cs", @"Tests\Labor.cs", @"Tests\Paired.cs", @"Tests\Paired.cmd" })
                    text.Append(file).Append('\t').Append(BitConverter.ToString(
                        hash.ComputeHash(File.ReadAllBytes(file))).Replace("-", "")).Append('\n');
            return text.ToString();
        }

        private static StreamWriter Create(string path)
        {
            return new StreamWriter(new FileStream(path, FileMode.CreateNew), Utf8);
        }

        private static void Pin(string folder, string name, string content, bool freeze)
        {
            string path = Path.Combine(folder, name);
            if (freeze)
            {
                using (var w = Create(path)) w.Write(content);
            }
            else if (File.ReadAllText(path, Utf8) != content)
                throw new InvalidDataException("Changed study file " + name);
        }

        private static void Run(string folder, string model)
        {
            bool decision = model == "decision";
            using (var w = Create(Path.Combine(folder, model + ".tsv")))
            {
                w.AutoFlush = true;
                w.WriteLine(Header + "\tselection\tchoice\tsampled\tp1\tp0\tconfidence\telapsed_ms\tload_ms\tinput\toutput\tfailure\tfirst");
                int seq = 0;
                foreach (var row in Plan)
                {
                    var a = decision ? DecisionClient.Ask(row.Prompt, row.Task) : LocalModel.Ask(Mini, row.Prompt, row.Task);
                    string failure = a.Failure;
                    if (a.ElapsedMs >= LocalModel.DeadlineMs) failure = failure ?? "TimeoutException";
                    if (a.Selection != row.One && a.Selection != row.Zero) failure = failure ?? "InvalidChoice";
                    double p1 = 0, p0 = 0;
                    if (decision && (!a.Scored || a.Scores == null || a.Scores.Count != 2 ||
                        !a.Scores.TryGetValue(row.One, out p1) || !a.Scores.TryGetValue(row.Zero, out p0) ||
                        !(p1 >= 0 && p1 <= 1 && p0 >= 0 && p0 <= 1 && Math.Abs(p1 + p0 - 1) <= 0.0002) ||
                        (a.Selection == row.One ? p1 < p0 : p0 < p1))) failure = failure ?? "InvalidScores";
                    bool valid = failure == null, scored = valid && decision;
                    w.WriteLine(string.Join("\t", ++seq, row.Key, valid ? a.Selection : "",
                        valid ? (a.Selection == row.One ? "1" : "0") : "", scored ? (row.Draw < p1 ? "1" : "0") : "",
                        scored ? p1.ToString("R") : "", scored ? p0.ToString("R") : "",
                        scored && a.Confidence.HasValue ? a.Confidence.Value.ToString("R") : "",
                        a.ElapsedMs, !decision && a.Failure == null ? a.LoadMs.ToString() : "",
                        a.Failure == null && a.Input >= 0 ? a.Input.ToString() : "",
                        a.Failure == null && a.Output >= 0 ? a.Output.ToString() : "", failure, seq == 1 ? 1 : 0));
                }
            }
        }

        private static int Main(string[] args)
        {
            if (args.Length != 2 || (args[0] != "freeze" && args[0] != "mini" && args[0] != "decision")) return 2;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            bool freeze = args[0] == "freeze";
            string folder = args[1];
            if (freeze && Directory.Exists(folder)) throw new IOException("Choose an unused study directory");
            string profiles = Build();
            if (freeze) Directory.CreateDirectory(folder);
            Pin(folder, "profiles.tsv", profiles, freeze);
            Pin(folder, "sources.tsv", Sources(), freeze);
            Pin(folder, "manifest.tsv", Manifest(), freeze);
            if (!freeze) Run(folder, args[0]);
            Console.WriteLine(args[0] + " " + Plan.Count + " rows in " + folder);
            return 0;
        }
    }
}
