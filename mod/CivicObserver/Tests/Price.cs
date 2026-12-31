using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CivicObserver
{
    internal sealed class PriceRunner
    {
        private sealed class Snapshot
        {
            internal int Run, Term;
            internal string Policy;
            internal DebtOffer Offer;
            internal bool Paired;
        }
        private readonly HashSet<string> prior = new HashSet<string>(), contexts = new HashSet<string>();
        private readonly HashSet<string> seen = new HashSet<string>(), paired = new HashSet<string>();
        private readonly List<Snapshot> cases = new List<Snapshot>();
        private static readonly string[] tasks = { "base", "free", "high", "rotate", "repeat", "relabel" };

        private static string Context(DebtOffer o, string policy)
        {
            return string.Join("/", new object[] { o.Day, o.Wallet, o.Discount, o.Earned, o.Tax, o.Missed, policy });
        }

        private static string Visible(DebtOffer o, string policy)
        {
            return Context(o, policy) + "/" + string.Join("/", new object[] { o.Stock[0], o.Stock[1],
                o.Stock[0] == 0 ? 0 : o.Price[0], o.Stock[1] == 0 ? 0 : o.Price[1] });
        }

        private void Exclude(string path, bool framing)
        {
            int count = 0;
            using (var input = new StreamReader(path))
            {
                var header = input.ReadLine();
                if (header == null || !header.StartsWith("run,term,day,home,wallet,bank,discount,n_stock,s_stock," +
                        "n_price,s_price,earned,tax,missed," + (framing ? "policy,mask,fee,variant," : "contract,variant,"),
                        StringComparison.Ordinal))
                    throw new InvalidDataException("Unexpected exclusion file");
                string line;
                while ((line = input.ReadLine()) != null)
                {
                    var x = line.Split(',');
                    if (x.Length != (framing ? 24 : 22)) throw new InvalidDataException("Invalid prior row");
                    if (framing ? (x[15] != "15" || x[16] != "1" || x[17] != "base") :
                        (x[14] != "eight" || x[15] != "base")) continue;
                    var o = new DebtOffer { Day = int.Parse(x[2]), Wallet = int.Parse(x[4]),
                        Discount = int.Parse(x[6]), Earned = int.Parse(x[11]),
                        Tax = int.Parse(x[12]), Missed = int.Parse(x[13]) };
                    for (int i = 0; i < 2; i++)
                    {
                        o.Stock[i] = int.Parse(x[7+i]);
                        o.Price[i] = int.Parse(x[9+i]);
                    }
                    string policy = framing ? x[14] : "none";
                    prior.Add(Visible(o, policy));
                    contexts.Add(Context(o, policy));
                    count++;
                }
            }
            if (count != (framing ? 25 : 30)) throw new InvalidDataException("Missing prior offers");
        }

        private void Capture(int run, FirmBatch batch)
        {
            if (run == 6) return;
            foreach (var m in batch.Markets)
                foreach (var o in m.DebtSamples)
                {
                    if (m.Election.Path != "priceCurrent") throw new InvalidDataException("Unexpected path");
                    string key = Visible(o, m.Policy);
                    if (prior.Contains(key) || !seen.Add(key)) continue;
                    string context = Context(o, m.Policy);
                    bool eligible = o.Wallet + o.Discount < 6 && !contexts.Contains(context) && paired.Add(context);
                    cases.Add(new Snapshot { Run = run, Term = m.TermNumber, Policy = m.Policy, Offer = o,
                        Paired = eligible });
                }
        }

        private static int Main(string[] args)
        {
            if (args.Length != 3 || !Directory.Exists(args[0]) || !File.Exists(args[1]) ||
                !File.Exists(args[2])) return 2;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            string output = Path.Combine(args[0], "price-probes.csv");
            string cash = Path.Combine(args[0], "price-cash.csv");
            if (File.Exists(output) || File.Exists(cash)) return 3;
            var runner = new PriceRunner();
            runner.Exclude(args[1], false);
            runner.Exclude(args[2], true);
            if (runner.prior.Count != 46 || runner.contexts.Count != 33)
                throw new InvalidDataException("Exclusion set changed");
            int result = CreditRunner.Export(new[] { args[0] }, true, runner.Capture, true, true);
            if (result != 0) return result;
            Console.WriteLine("Retained {0} original histories and {1} paired contexts",
                runner.cases.Count, runner.paired.Count);
            int calls = 0;
            using (var log = new StreamWriter(new FileStream(output, FileMode.CreateNew)))
            {
                log.WriteLine("run,term,day,home,wallet,bank,discount,n_stock,s_stock,n_price,s_price,earned," +
                    "tax,missed,policy,style,test,n_offer,s_offer,fee,swap,rotation,menu,pick,scores,ms,input,output");
                for (int j = 0; j < runner.cases.Count; j++)
                {
                    var item = runner.cases[j];
                    int slots = item.Paired ? 30 : 6, length = PriceStudy.Paths.Length * slots;
                    for (int k = 0; k < length; k++)
                    {
                        int z = PriceStudy.Slot(j, k, length);
                        if (!Probe(log, item, PriceStudy.Paths[z / slots], z % slots)) return 1;
                        calls++;
                    }
                    log.Flush();
                }
            }
            Console.WriteLine("Completed {0} household probes", calls);
            using (var log = new StreamWriter(new FileStream(cash, FileMode.CreateNew)))
            {
                log.WriteLine("profile,day,wallet,missed,style,test,n_offer,s_offer,swap,rotation,menu,pick,scores,ms,input,output");
                for (int j = 0; j < 24; j++)
                {
                    for (int k = 0; k < 48; k++)
                    {
                        int z = PriceStudy.Slot(j, k, 48);
                        if (!Cash(log, j, z >= 24, z % 24)) return 1;
                    }
                    log.Flush();
                }
            }
            Console.WriteLine("Completed 1152 cash controls");
            return 0;
        }

        private static bool Probe(StreamWriter log, Snapshot s, string style, int slot)
        {
            var o = s.Offer;
            int fee = slot == 1 ? 0 : slot == 2 ? 4 : 1;
            int a = slot - 6;
            bool swap = a >= 0 ? (a/2)%2 == 1 : o.Swap != (slot == 5);
            int order = a >= 0 ? a%2 : slot == 3 ?
                (o.Rotation + 1) % (1 + Math.Sign(o.Stock[0]) + Math.Sign(o.Stock[1])) : o.Rotation;
            var pair = new DebtOffer { Day = o.Day, Home = o.Home, Wallet = o.Wallet, Bank = o.Bank,
                Discount = o.Discount, Earned = o.Earned, Missed = o.Missed, Tax = o.Tax,
                Rotation = order, Swap = swap };
            for (int i = 0; i < 2; i++)
            {
                pair.Price[i] = a < 0 ? o.Price[i] : PriceStudy.Price(a, i);
                pair.Stock[i] = a < 0 ? o.Stock[i] : 1;
            }
            var q = PriceStudy.Question(pair, s.Policy, style, fee);
            if (q == null) throw new InvalidOperationException("Missing loan menu");
            if (a >= 0) q = PriceStudy.Compare(q, swap, order, a >= 12);
            else if (slot == 5 && q.Labels.Length == 2) q = PriceStudy.RelabelSingle(q);
            string test = a < 0 ? tasks[slot] : a < 12 ? "pair" : "buy";
            return Score(log, q, string.Join(",", new object[] { s.Run, s.Term, o.Day, o.Home, o.Wallet, o.Bank,
                o.Discount, o.Stock[0], o.Stock[1], o.Price[0], o.Price[1], o.Earned, o.Tax, o.Missed, s.Policy,
                style, test, pair.Price[0], pair.Price[1], fee, swap ? 1 : 0, order }));
        }

        private static bool Cash(StreamWriter log, int j, bool balance, int a)
        {
            int wallet = new[] { 8, 9, 13, 21 }[j%4], day = new[] { 2, 5, 8 }[(j/4)%3], missed = j/12;
            int north = PriceStudy.Price(a, 0), south = PriceStudy.Price(a, 1);
            bool swap = (a/2)%2 == 1;
            var q = PriceStudy.Cash(wallet, day, missed, balance, a);
            return Score(log, q, string.Join(",", new object[] { j, day, wallet, missed,
                balance ? "balance" : "price", a < 12 ? "pair" : "buy", north, south, swap ? 1 : 0, a%2 }));
        }

        private static bool Score(StreamWriter log, FirmRequest q, string key)
        {
            var a = q.Ask();
            if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(q.Question, a.Selection))
            {
                Console.Error.WriteLine("Stopped price comparison {0}: {1}", key, a == null ? "missing" : a.Failure);
                return false;
            }
            log.WriteLine(string.Join(",", new object[] { key, string.Join("/", q.Labels), a.Selection,
                QualityStudy.Scores(a, q.Labels), a.ElapsedMs, a.Input, a.Output }));
            return true;
        }
    }
}
