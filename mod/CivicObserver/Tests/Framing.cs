using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CivicObserver
{
    internal sealed class FramingRunner
    {
        private sealed class Snapshot
        {
            internal int Run, Term;
            internal string Policy;
            internal DebtOffer Offer;
        }

        private readonly HashSet<string> prior = new HashSet<string>();
        private readonly HashSet<string> retained = new HashSet<string>();
        private readonly List<Snapshot> cases = new List<Snapshot>();
        private int candidates, excluded;

        // Actor ID, menu order, run, term and remaining bank funds are not
        // disclosed in the household question. A sold-out price is unseen.
        private static string Visible(DebtOffer o, string policy)
        {
            return string.Join("/", new object[] { o.Day, o.Wallet, o.Discount, o.Stock[0], o.Stock[1],
                o.Stock[0] == 0 ? 0 : o.Price[0], o.Stock[1] == 0 ? 0 : o.Price[1],
                o.Earned, o.Tax, o.Missed, policy });
        }

        private void ReadPrior(string source)
        {
            int count = 0;
            using (var input = new StreamReader(source))
            {
                if (input.ReadLine() != "run,term,day,home,wallet,bank,discount,n_stock,s_stock,n_price,s_price," +
                    "earned,tax,missed,contract,variant,menu,pick,scores,ms,input,output")
                    throw new InvalidDataException("Expected Debt probe source");
                string row;
                while ((row = input.ReadLine()) != null)
                {
                    var fields = row.Split(',');
                    if (fields.Length != 22) throw new InvalidDataException("Malformed prior row");
                    if (fields[14] != "eight" || fields[15] != "base") continue;
                    var o = new DebtOffer { Day = int.Parse(fields[2]), Wallet = int.Parse(fields[4]),
                        Discount = int.Parse(fields[6]), Earned = int.Parse(fields[11]),
                        Tax = int.Parse(fields[12]), Missed = int.Parse(fields[13]) };
                    for (int i = 0; i < 2; i++)
                    {
                        o.Stock[i] = int.Parse(fields[7+i]);
                        o.Price[i] = int.Parse(fields[9+i]);
                    }
                    prior.Add(Visible(o, "none"));
                    count++;
                }
            }
            if (count != 30 || prior.Count != 21) throw new InvalidDataException("Unexpected prior histories");
        }

        private static int Main(string[] args)
        {
            if (args.Length != 2 || !Directory.Exists(args[0]) || !File.Exists(args[1])) return 2;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            string output = Path.Combine(args[0], "framing-probes.csv");
            if (File.Exists(output)) return 3;
            var runner = new FramingRunner();
            runner.ReadPrior(args[1]);
            int result = CreditRunner.Export(new[] { args[0] }, true, runner.Capture, true);
            if (result != 0) return result;
            Console.WriteLine("First offers {0}, prior {1}, repeated {2}, retained {3}", runner.candidates,
                runner.excluded, runner.candidates - runner.excluded - runner.cases.Count, runner.cases.Count);
            using (var log = new StreamWriter(new FileStream(output, FileMode.CreateNew)))
            {
                log.WriteLine("run,term,day,home,wallet,bank,discount,n_stock,s_stock,n_price,s_price,earned,tax,missed," +
                    "policy,mask,fee,variant,menu,pick,scores,ms,input,output");
                for (int j = 0; j < runner.cases.Count; j++)
                {
                    for (int k = 0; k < 105; k++)
                    {
                        int z = FramingStudy.Slot(j, k);
                        int treatment = z % 5;
                        int fee = treatment == 1 ? 0 : treatment == 2 ? 4 : 1;
                        string variant = treatment == 3 ? "rotate" : treatment == 4 ? "repeat" : "base";
                        if (!Score(log, runner.cases[j], z / 5, fee, variant)) return 1;
                    }
                    log.Flush();
                }
            }
            Console.WriteLine("Completed {0} nonsettling questions", runner.cases.Count * 105);
            return 0;
        }

        private void Capture(int run, FirmBatch batch)
        {
            if (run == 6) return;
            foreach (var m in batch.Markets)
                foreach (var offer in m.DebtSamples)
                {
                    if (m.Election.Path != "current") throw new InvalidDataException("Unexpected loan path");
                    candidates++;
                    string key = Visible(offer, m.Policy);
                    if (prior.Contains(key)) excluded++;
                    else if (retained.Add(key))
                        cases.Add(new Snapshot { Run = run, Term = m.TermNumber, Offer = offer, Policy = m.Policy });
                }
        }

        private static bool Score(StreamWriter log, Snapshot s, int mask, int fee, string variant)
        {
            var o = s.Offer;
            var q = FramingStudy.Question(o, s.Policy, mask, fee, variant == "rotate");
            if (q == null) throw new InvalidOperationException("Missing household option");
            var a = q.Ask();
            if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(q.Question, a.Selection))
            {
                Console.Error.WriteLine("Stopped probe {0}/{1}/{2} home {3}, mask {4}, fee {5}, {6}",
                    s.Run, s.Term, o.Day, o.Home, mask, fee, variant);
                return false;
            }
            log.WriteLine(string.Join(",", new object[] { s.Run, s.Term, o.Day, o.Home, o.Wallet, o.Bank,
                o.Discount, o.Stock[0], o.Stock[1], o.Price[0], o.Price[1], o.Earned, o.Tax, o.Missed, s.Policy,
                mask, fee, variant, string.Join("/", q.Labels), a.Selection, QualityStudy.Scores(a, q.Labels),
                a.ElapsedMs, a.Input, a.Output }));
            return true;
        }
    }
}
