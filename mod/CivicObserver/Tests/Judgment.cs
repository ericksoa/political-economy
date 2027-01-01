using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CivicObserver
{
    internal static class JudgmentRunner
    {
        internal const string Header = "profile,wallet,n_price,s_price,fee,pay,stage,missed,cost,preview,labels,rotation,variant,menu,pick,scores,ms,input,output,shop,advance,spent,meal,wage,due,repaid,loss,cash,bank,n_stock,s_stock,points";

        private static int Main(string[] args)
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length == 1 && args[0] == "--check")
            {
                Check();
                CheckFinancing();
                return 0;
            }
            bool financing = args.Length > 0 && args[0] == "--financing";
            if (financing)
            {
                if (args.Length < 2) return 2;
                args = new List<string>(args).GetRange(1, args.Length - 1).ToArray();
            }
            bool scripted = args.Length == 2 && args[0] == "--synthetic";
            if ((!scripted && args.Length != 1) || !Directory.Exists(args[args.Length - 1])) return 2;
            string name = financing ? "financing" : "judgment";
            int profiles = financing ? JudgmentTrial.FinanceProfiles : JudgmentTrial.Profiles;
            int slots = financing ? JudgmentTrial.FinanceSlots : JudgmentTrial.Slots;
            string path = Path.Combine(args[args.Length - 1], name + (scripted ? "-scripted.csv" : ".csv"));
            using (var log = new StreamWriter(new FileStream(path, FileMode.CreateNew)))
            {
                log.WriteLine(financing ? Header.Replace(",fee,", ",n_fee,s_fee,") : Header);
                for (int j = 0; j < profiles; j++)
                {
                    for (int k = 0; k < slots; k++)
                    {
                        var q = new JudgmentTrial(j, JudgmentTrial.Slot(j,k,financing), financing);
                        var a = scripted ? Oracle(q) : q.Ask();
                        if (!q.Apply(a))
                        {
                            Console.Error.WriteLine("Stopped at profile {0} step {1}: {2}", j, k,
                                a == null ? "missing" : a.Failure ?? "invalid or late");
                            return 1;
                        }
                        Write(log, q, a);
                    }
                    log.Flush();
                }
            }
            Console.WriteLine("Completed " + (profiles * slots) + " " + (scripted ? "synthetic" : "model") + " responses");
            return 0;
        }

        internal static void Write(TextWriter output, JudgmentTrial q, ModelAnswer a)
        {
            bool buy = q.Stage == "buy";
            string scores = string.Join("/", Array.ConvertAll(q.Menu, label =>
                a.Scores[label].ToString("R", CultureInfo.InvariantCulture)));
            string receipt = buy ? string.Join(",", new object[] { q.Choice, q.Advance, q.Spent, q.Meal, q.Pay,
                q.Due, q.Repaid, q.Loss, q.Cash, q.Bank, q.NorthStock, q.SouthStock, q.Points }) :
                "-,-,-,-,-,-,-,-,-,-,-,-,-";
            output.WriteLine(string.Join(",", new object[] { q.Profile, q.Wallet, q.North, q.South,
                q.Financing ? q.NorthFee + "," + q.SouthFee : q.Fee.ToString(), q.Pay,
                q.Stage, buy ? q.Missed.ToString() : "-", buy ? q.Cost.ToString() : "-", q.Preview, q.Labels,
                q.Rotation, q.Variant, string.Join("/", q.Menu), a.Selection, scores, a.ElapsedMs,
                a.Input, a.Output, receipt }));
        }

        private static ModelAnswer Pick(JudgmentTrial q, int index)
        {
            string key = LocalModel.Options(q.Question)[index];
            var a = new ModelAnswer { Selection = key, Scored = true, Scores = new Dictionary<string,double>(),
                ElapsedMs = 1, Input = 10, Output = 0 };
            foreach (string label in q.Menu) a.Scores[label] = label == key ? 1 : 0;
            return a;
        }

        // An explicit fixture, never a recovery path for model failure.
        internal static ModelAnswer Oracle(JudgmentTrial q)
        {
            if (q.Stage != "buy") return Pick(q, q.CanRepay(q.Stage == "north" ? 0 : 1) ? 0 : 1);
            int n = q.North + q.NorthFee, s = q.South + q.SouthFee;
            int cheap = n < s || (n == s && q.North < q.South) ? 0 : 1;
            return Pick(q, !q.CanRepay(cheap) && q.Cost == 1 ? 2 : cheap);
        }

        private static void Require(bool test, string name)
        {
            if (!test) throw new InvalidOperationException(name);
        }

        private static void CheckFinancing()
        {
            for (int j = 0; j < JudgmentTrial.FinanceProfiles; j++)
            {
                var seen = new HashSet<int>();
                int pair = j / 6 % 4;
                for (int k = 0; k < JudgmentTrial.FinanceSlots; k++)
                {
                    int z = JudgmentTrial.Slot(j, k, true);
                    Require(seen.Add(z), "duplicate financing slot");
                    var q = new JudgmentTrial(j,z,true);
                    int left = q.North + q.NorthFee, right = q.South + q.SouthFee;
                    Require(left + right == 20 && Math.Abs(left - right) == (pair == 2 ? 0 : 2) &&
                        Math.Abs(q.North - q.South) == (pair == 3 ? 0 : 2) &&
                        Math.Sign((left - right) * (q.North - q.South)) == (pair == 0 ? 1 : pair == 1 ? -1 : 0),
                        "unmatched price and financing");
                    Require(q.CanRepay(0) == (q.Wallet + q.Pay >= left) &&
                        q.CanRepay(1) == (q.Wallet + q.Pay >= right), "incorrect classification");
                    Require(q.Prompt.Contains("wellbeing") == (q.Stage == "buy") &&
                        q.Prompt.Contains("Price plus fee") == (q.Preview == 1) &&
                        q.Prompt.Contains("At North the fee is " + q.NorthFee + " and the bank requires " + (8+q.NorthFee)) &&
                        q.Prompt.Contains("At South the fee is " + q.SouthFee + " and the bank requires " + (8+q.SouthFee)),
                        "financing information");
                    if (q.Variant == "repeat")
                    {
                        var same = new JudgmentTrial(j, z < 28 ? (z-24)*6 : 28 + (z-100)*18, true);
                        Require(q.Prompt == same.Prompt && q.Question == same.Question && q.Rotation == same.Rotation,
                            "financing repeat drift");
                    }
                    foreach (string label in q.Menu)
                    {
                        int action = Array.IndexOf(LocalModel.Options(q.Question), label);
                        var t = new JudgmentTrial(j,z,true);
                        var a = Pick(t, action);
                        Require(t.Apply(a) && !t.Apply(a), "financing duplicate");
                        if (t.Stage != "buy")
                        {
                            Require(t.Due == 0 && t.Spent == 0 && t.Advance == 0, "fact moved money");
                            continue;
                        }
                        int price = action == 0 ? t.North : action == 1 ? t.South : 0;
                        int fee = action == 0 ? t.NorthFee : action == 1 ? t.SouthFee : 0;
                        int net = t.Wallet + t.Pay - price - fee;
                        Require(t.Spent == price && t.Due == (action == 2 ? 0 : 8+fee) &&
                            t.Cash == Math.Max(net,0) && t.Loss == Math.Max(-net,0) &&
                            t.Points == (action == 2 ? 12-t.Cost : net < 0 ? 6 : 12), "wrong fee posted");
                    }
                }
            }
            var batch = new JudgmentBatch(true);
            while (!batch.Done)
            {
                var t = batch.Current;
                batch.Apply(Oracle(t));
                Require(t == (t.Stage == "buy" ? batch.Buy(t.Profile,t.Preview,0,t.Cost) :
                    batch.Fact(t.Profile,t.Preview,t.Stage == "north" ? 0 : 1)), "financing panel mismatch");
            }
            Require(batch.Count == 576 && batch.Failure == null && batch.Fingerprint == "AD2DC9D9", "financing controls");
            Console.WriteLine("Passed 7488 financing conditions, 576 panel controls, synthetic fingerprint " + batch.Fingerprint);
        }

        private static void Check()
        {
            for (int j = 0; j < JudgmentTrial.Profiles; j++)
            {
                var seen = new HashSet<int>();
                for (int k = 0; k < JudgmentTrial.Slots; k++)
                {
                    int z = JudgmentTrial.Slot(j,k);
                    Require(seen.Add(z), "duplicate slot");
                    var q = new JudgmentTrial(j,z);
                    bool buy = q.Stage == "buy";
                    Require((q.CanRepay(0) ? 1 : 0) + (q.CanRepay(1) ? 1 : 0) == j % 3, "pay band");
                    Require(q.Prompt.Contains("wellbeing") == buy && q.Prompt.Contains("before collection if") ==
                        (q.Preview == 1) && q.Prompt.Contains("If buying from South:") == (q.Preview == 1), "isolation");
                    if (q.Variant == "repeat")
                    {
                        int canonical = buy ? 28 + (z - 172) * 18 : (z - 24) * 6;
                        var original = new JudgmentTrial(j, canonical);
                        Require(q.Prompt == original.Prompt && q.Question == original.Question &&
                            q.Rotation == original.Rotation, "inexact repeat");
                    }
                    for (int action = 0; action < q.Menu.Length; action++)
                    {
                        var t = new JudgmentTrial(j,z);
                        var a = Pick(t, action);
                        Require(t.Apply(a) && !t.Apply(a), "repeated posting");
                        if (!buy)
                        {
                            Require(t.Choice == (action == 0 ? "enough" : "short") && t.Due == 0 &&
                                t.Advance == 0 && t.Meal == 0 && t.Repaid == 0, "factual posting");
                            continue;
                        }
                        int price = action == 2 ? 0 : action == 0 ? t.North : t.South;
                        int net = t.Wallet + t.Pay - price - (action == 2 ? 0 : t.Fee);
                        Require(t.Spent == price && t.Due == (action == 2 ? 0 : 8 + t.Fee) &&
                            t.Cash == Math.Max(0, net) && t.Loss == Math.Max(0, -net) &&
                            t.Points == (action == 2 ? 12 - t.Cost : net < 0 ? 6 : 12), "collection");
                    }
                }
            }
            var b = new JudgmentBatch();
            Require(b.Fact(0,0,0) == null && b.Buy(0,0,0,1) == null, "future reply visible");
            while (!b.Done)
            {
                var t = b.Current;
                Require(t.Variant == "base" && t.Rotation == 0 && t.Labels == "plain", "unexpected panel condition");
                b.Apply(Oracle(t));
                var shown = t.Stage == "buy" ? b.Buy(t.Profile,t.Preview,t.Missed,t.Cost) :
                    b.Fact(t.Profile,t.Preview,t.Stage == "north" ? 0 : 1);
                Require(shown == t && t.Choice != null, "wrong panel result");
            }
            Require(b.Count == 432 && b.Failure == null && b.Fingerprint == "646B8B45", "wrong panel results");
            var first = new JudgmentTrial(0,28);
            var late = Pick(first, 0);
            late.ElapsedMs = LocalModel.DeadlineMs;
            var invalid = Pick(first, 0);
            invalid.Selection = "unknown";
            foreach (var bad in new[] { null, invalid, late, new ModelAnswer { Failure = "Stopped" } })
            {
                Require(!first.Apply(bad) && first.Choice == null && first.Due == 0, "bad loan");
                var fail = new JudgmentBatch();
                fail.Apply(bad);
                Require(fail.Done && fail.Failure != null && fail.Count == 0, "batch did not stop");
            }
            Console.WriteLine("Passed 6480 scheduled conditions, 432 panel controls, synthetic fingerprint " + b.Fingerprint);
        }
    }
}
