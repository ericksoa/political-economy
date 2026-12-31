using System;
using System.Collections.Generic;
using System.IO;

namespace CivicObserver
{
    internal sealed class DebtRunner
    {
        private sealed class Snapshot
        {
            internal int Run, Term;
            internal DebtOffer Offer;
        }

        private readonly List<Snapshot> samples = new List<Snapshot>();

        private static int Main(string[] args)
        {
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            string output = Path.Combine(args[0], "debt-probes.csv");
            if (File.Exists(output)) return 3;
            var runner = new DebtRunner();
            int result = CreditRunner.Export(args, true, runner.Capture);
            if (result != 0) return result;
            using (var log = new StreamWriter(new FileStream(output, FileMode.CreateNew)))
            {
                log.WriteLine("run,term,day,home,wallet,bank,discount,n_stock,s_stock,n_price,s_price,earned,tax,missed," +
                    "contract,variant,menu,pick,scores,ms,input,output");
                foreach (var s in runner.samples)
                {
                    foreach (string contract in DebtStudy.Paths)
                    {
                        if (contract == "cashonly") continue;
                        if (!Score(log, s, contract, "base")) return 1;
                        if (contract == "eight" || contract == "gap")
                            foreach (string variant in new[] { "phrase", "rotate", "repeat" })
                                if (!Score(log, s, contract, variant)) return 1;
                    }
                    log.Flush();
                }
            }
            Console.WriteLine("Matched household offers {0}, diagnostic calls {1}", runner.samples.Count,
                runner.samples.Count * 14);
            return 0;
        }

        private void Capture(int run, FirmBatch batch)
        {
            if (run == 6) return;
            foreach (var m in batch.Markets)
                foreach (var offer in m.DebtSamples)
                    samples.Add(new Snapshot { Run = run, Term = m.TermNumber, Offer = offer });
        }

        private static bool Score(StreamWriter log, Snapshot s, string contract, string variant)
        {
            var o = s.Offer;
            var q = o.Question(contract, variant == "phrase", variant == "rotate");
            if (q == null) throw new InvalidOperationException("Missing paired loan opportunity");
            var a = q.Ask();
            if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(q.Question, a.Selection))
            {
                Console.Error.WriteLine("Stopped probe {0}/{1}/{2} household {3} {4} {5}", s.Run,
                    s.Term, o.Day, o.Home, contract, variant);
                return false;
            }
            log.WriteLine(string.Join(",", new object[] { s.Run, s.Term, o.Day, o.Home, o.Wallet, o.Bank,
                o.Discount, o.Stock[0], o.Stock[1], o.Price[0], o.Price[1], o.Earned, o.Tax, o.Missed, contract,
                variant, string.Join("/", q.Labels), a.Selection, QualityStudy.Scores(a, q.Labels),
                a.ElapsedMs, a.Input, a.Output }));
            return true;
        }
    }
}
