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
    // Protocol 1. Replay retained selections, not raw HTTP replies. Mini reasons were not saved.
    // Never dispatch a request, apply a choice, settle a contract or open the city.
    internal static class Shadow
    {
        private const int Size = 480;
        private const string Header = "seq\tprofile\tprobe\taxis\treference\trule\tlogit\tprobability\tdraw\tone\tzero";
        private const string Result = "\tselection\tchoice\tsampled\tp1\tp0\tconfidence\telapsed_ms\tload_ms\tinput\toutput\tfailure\tfirst";
        private static readonly Dictionary<string, Question> Tasks = new Dictionary<string, Question> {
            { "compare", Question.Compare }, { "checkout", Question.Shop }, { "vote", Question.Elect },
            { "bargain", Question.Bargain }, { "invest", Question.Invest } };
        private static int seq;

        private static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidDataException(reason);
        }

        private static string[][] Read(string path, string digest = null)
        {
            Check(new FileInfo(path).Length <= 2 * 1024 * 1024, "oversized table");
            byte[] bytes = File.ReadAllBytes(path);
            if (digest != null)
                using (var sha = SHA256.Create())
                    Check(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "") == digest, "changed frozen table");
            var rows = new List<string[]>();
            using (var reader = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false, true)))
                while (!reader.EndOfStream) rows.Add(reader.ReadLine().Split('\t'));
            return rows.ToArray();
        }

        private static string[][] Results(string path, string[][] plan)
        {
            var result = new string[Size + 1][];
            if (!File.Exists(path)) return result;
            var rows = Read(path);
            Check(rows.Length > 0 && string.Join("\t", rows[0]) == Header + Result, "result header");
            int previous = 0;
            for (int i = 1; i < rows.Length; i++)
            {
                var row = rows[i];
                seq = int.Parse(row[0]);
                Check(seq > previous && seq <= Size && row.Length == 23, "duplicate, out of order or malformed");
                previous = seq;
                for (int k = 0; k < 11; k++) Check(row[k] == plan[seq][k], "manifest mismatch");
                Check(row[22] == (seq == 1 ? "1" : "0") && long.Parse(row[17]) >= 0, "invalid timing");
                if (row[21] != "")
                    for (int k = 11; k <= 16; k++) Check(row[k] == "", "failed action retained");
                result[seq] = row;
            }
            return result;
        }

        private static int Count(string n)
        {
            return n == "" ? -1 : int.Parse(n, NumberStyles.None);
        }

        private static ModelAnswer Recover(string[] row, Question q, bool scored)
        {
            string pick = row[11];
            Check(LocalModel.Permitted(q, pick) && row[12] == (pick == row[9] ? "1" : "0"), "invalid choice");
            int input = Count(row[19]), output = Count(row[20]);
            if (!scored)
            {
                for (int k = 13; k <= 16; k++) Check(row[k] == "", "unexpected Mini scores");
                return new ModelAnswer { Selection = pick, Input = input, Output = output,
                    Action = q != Question.Shop ? Choice.Unchanged : pick == "allow" ? Choice.Allow : Choice.Defer };
            }

            // All labels come from the pinned manifest. Re-encode only numeric values from the results.
            double one = double.Parse(row[14]), zero = double.Parse(row[15]);
            Check(row[13] == (double.Parse(row[8]) < one ? "1" : "0"), "sample mismatch");
            string confidence = row[16] == "" ? "" : ",\"confidence\":" + double.Parse(row[16]).ToString("R");
            string wire = "{\"model\":\"" + DecisionClient.Model + "\",\"answers\":{\"" + q +
                "\":{\"type\":\"choice\",\"choice\":\"" + pick + "\",\"probabilities\":{\"" +
                row[9] + "\":" + one.ToString("R") + ",\"" + row[10] + "\":" + zero.ToString("R") + "}" +
                confidence + "}}}";
            var answer = DecisionClient.Parse(Encoding.UTF8.GetBytes(wire), q);
            answer.Input = input;
            answer.Output = output;
            return answer;
        }

        private static HouseholdFacts Facts(string[] p, string axis)
        {
            var f = new HouseholdFacts {
                Live = true, Neighborhood = true, Role = p[1], People = Count(p[2]), Dependents = Count(p[3]),
                Health = Count(p[4]), Cash = Count(p[5]), Rent = Count(p[6]), Shopping = uint.Parse(p[7]),
                Income = Count(p[8]), Goods = Count(p[9]), DailyUse = Count(p[10]),
                Traits = new Disposition(Count(p[11]), Count(p[12]), Count(p[13]), Count(p[14])) };
            if (axis == "liquidity") f.Cash = f.Rent + (int)f.Shopping + 300;
            if (axis == "urgency") f.Goods = 0;
            return f;
        }

        private static void Checkout(ModelAnswer a, HouseholdFacts f, HouseholdFacts current)
        {
            Check(AdvanceChoice.Usable(3, 1, 2, a, f, current), "fresh checkout rejected");
            var late = new ModelAnswer { Action = a.Action, ElapsedMs = LocalModel.DeadlineMs };
            Check(!AdvanceChoice.Usable(3, 1, 2, late, f, current) &&
                !AdvanceChoice.Usable(2, 1, 2, a, f, current) &&
                !AdvanceChoice.Usable(10924, 1, 2, a, f, current) &&
                !AdvanceChoice.Usable(3, 1, 2, a, null, current), "late, expired or dropped checkout accepted");
            current.Goods = current.Goods == 0 ? 1 : 0;
            Check(!AdvanceChoice.Usable(3, 1, 2, a, f, current), "changed supplies accepted");
        }

        // A separate roster-loss challenge. No post, contract, transfer or new model request.
        private static void Cancel(ModelAnswer a)
        {
            var market = new LaborMarket(new List<FirmPool.Firm> {
                new FirmPool.Firm { Cash = 4000 }, new FirmPool.Firm { Cash = 4000 } }, 1);
            market.Bids.Add(new LaborMarket.Bid { Home = 0 });
            market.Start();
            Check(!market.Validate(b => false) && market.Cancelled, "cancellation failed");
            market.Complete(a);
            Check(!market.Running && !market.Ready && market.Failed == 0 && market.Tokens == 0 &&
                market.Bids[0].Result == "Cancelled" && market.Calls == 0, "cancelled reply consumed");
        }

        private static string Replay(string[] row, string[] profile, Question q, bool scored, bool observe)
        {
            var f = Facts(profile, row[3]);
            int balance = f.Cash;
            var a = Recover(row, q, scored);
            a.ElapsedMs = long.Parse(row[17]);
            if (observe)
            {
                string evidence = a.Evidence;
                Check(scored ? !string.IsNullOrEmpty(evidence) && evidence.Contains(row[9]) &&
                    evidence.Contains(row[10]) : evidence == null, "unavailable or fabricated evidence");
            }
            Check(a.Selection == row[11] && a.Scored == scored && a.Reason == null &&
                a.ElapsedMs < LocalModel.DeadlineMs && a.Failure == null &&
                a.Vote == Ballot.Pending && a.Action == (q != Question.Shop ? Choice.Unchanged :
                    row[12] == "1" ? Choice.Allow : Choice.Defer), "action mismatch");
            if (q == Question.Shop) Checkout(a, f, Facts(profile, row[3]));
            if (q == Question.Compare || q == Question.Bargain) Cancel(a);
            Check(f.Cash == balance, "balance changed");
            return string.Join("|", seq, q, f.Cash, f.Goods, a.Selection, a.Action, a.Input, a.Output, a.ElapsedMs,
                scored ? a.Scores[row[9]].ToString("R") : "", scored ? a.Scores[row[10]].ToString("R") : "", a.Confidence);
        }

        private sealed class Counts
        {
            internal int Planned, Pairs, Agree, MissingMini, MissingDecision, FailedMini, FailedDecision;
        }

        private static string Inspect(string[] row, string[] profile, Question q, bool scored, Counts c)
        {
            if (row == null)
            {
                if (scored) c.MissingDecision++; else c.MissingMini++;
                return null;
            }
            if (row[21] != "")
            {
                if (scored) c.FailedDecision++; else c.FailedMini++;
                return null;
            }
            Check(Replay(row, profile, q, scored, false) == Replay(row, profile, q, scored, true),
                "observer changed trace");
            return row[11];
        }

        private static int Run(string folder)
        {
            var plan = Read(Path.Combine(folder, "manifest.tsv"),
                "681AE13DAF126A159530D29270E118164201C1BAAE7D72C8FDAAC144AE784207");
            var profiles = Read(Path.Combine(folder, "profiles.tsv"),
                "AD3D40578C80FB3FFC73C0F1321A35FE13516BE1AC1D156F7DFD95BBACF5DBDF");
            Check(plan.Length == Size + 1 && profiles.Length == 13 &&
                string.Join("\t", plan[0]) == Header + "\tprompt", "incomplete plan");
            var mini = Results(Path.Combine(folder, "mini.tsv"), plan);
            var decision = Results(Path.Combine(folder, "decision.tsv"), plan);
            var counts = new Dictionary<string, Counts>();
            foreach (string name in Tasks.Keys) counts.Add(name, new Counts());
            for (seq = 1; seq <= Size; seq++)
            {
                var row = plan[seq];
                var profile = profiles[Count(row[1])];
                var q = Tasks[row[2]];
                var keys = LocalModel.Options(q);
                Check(row[0] == seq.ToString() && profile[0] == row[1] && keys.Length == 2 &&
                    keys[0] == row[9] && keys[1] == row[10], "wrong sequence or task mapping");
                var c = counts[row[2]];
                c.Planned++;
                string m = Inspect(mini[seq], profile, q, false, c);
                string d = Inspect(decision[seq], profile, q, true, c);
                if (m == null || d == null) continue;
                c.Pairs++;
                if (m == d) c.Agree++;
            }
            bool covered = true;
            Console.WriteLine("probe\tplanned\tpaired\tagree\tmissing_mini\tmissing_decision\tfailed_mini\tfailed_decision");
            foreach (string name in Tasks.Keys)
            {
                var c = counts[name];
                Console.WriteLine(string.Join("\t", name, c.Planned, c.Pairs, c.Agree, c.MissingMini,
                    c.MissingDecision, c.FailedMini, c.FailedDecision));
                covered &= c.Pairs > 0 && c.MissingMini == 0 && c.MissingDecision == 0;
            }
            Console.WriteLine("Offline selections only. Evidence off/on traces matched for retained choices. " +
                "No inference, game writes or settlements. No live scheduling or rendering measured.");
            return covered ? 0 : 1;
        }

        private static int Main(string[] args)
        {
            if (args.Length != 1) return 2;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            try { return Run(args[0]); }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Shadow stopped near sequence {0}: {1}", seq,
                    ex is InvalidDataException ? ex.Message : ex.GetType().Name);
                return 1;
            }
        }
    }
}
