using System;
using System.Collections.Generic;
using System.IO;

namespace CivicObserver
{
    internal sealed class RefillRunner
    {
        private sealed class Snapshot
        {
            internal int Run, Term;
            internal QualityContext Shop;
        }
        private readonly List<Snapshot> bank = new List<Snapshot>();
        private StreamWriter openings;

        private static int Main(string[] args)
        {
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            return new RefillRunner().Run(args);
        }

        private int Run(string[] args)
        {
            string file = Path.Combine(args[0], "refill-openings.csv");
            string probes = Path.Combine(args[0], "refill-probes.csv");
            if (File.Exists(file) || File.Exists(probes)) return 3;
            using (openings = new StreamWriter(new FileStream(file, FileMode.CreateNew)))
            {
                openings.WriteLine("run,term,path,shop,cash,stock,ask,accept_max,counter_max,rate,postpay,limit,choice,requested,received,paid");
                int result = PolicyRunner.Run(args, true, true, true, true, true, true, false, null, Capture);
                if (result != 0) return result;
            }
            using (var log = new StreamWriter(new FileStream(probes, FileMode.CreateNew)))
            {
                log.WriteLine("run,term,shop,cash,stock,sold,revenue,ask,accept_max,counter_max,policy,variant,menu,pick,choice,scores,ms,input,output");
                foreach (var s in bank)
                {
                    foreach (int price in new[] { 3, 5, 7 })
                    {
                        foreach (var path in RefillStudy.Paths)
                            foreach (var variant in new[] { "base", "rotate", "rename", "plain", "identity", "repeat" })
                                if (!Score(log, s, price, path, variant, variant == "plain", -1)) return 1;
                        for (int i = 0; i < RefillStudy.Clauses.Length; i++)
                        {
                            string clause = RefillStudy.Clauses[i];
                            if (!Score(log, s, price, "fields", "swap_" + clause, false, i) ||
                                !Score(log, s, price, "fields", "undo_" + clause, true, i)) return 1;
                        }
                    }
                    log.Flush();
                    Console.WriteLine("Probe run {0}, opening {1}, shop {2} complete", s.Run, s.Term, s.Shop.Shop);
                }
            }
            return 0;
        }

        private void Capture(int run, FirmBatch batch)
        {
            for (int k = 2; k < batch.Markets.Length; k++)
            {
                var m = batch.Markets[k];
                for (int i = 0; i < 2; i++)
                {
                    var r = m.Refills[i];
                    int got = m.History[0].Shops[i].Received;
                    openings.WriteLine(string.Join(",", new object[] { run, m.TermNumber, m.Election.Path,
                        i == 0 ? "north" : "south", r.Cash, r.Stock, r.Ask, r.AcceptMax, r.CounterMax,
                        r.Rate, r.Postpay, r.Limit, r.Choice, r.Requested, got, got * r.Rate }));
                    if (run == 6 || m.TermNumber == 1 || m.Election.Path != "prose") continue;
                    var old = batch.Markets[k - RefillStudy.Paths.Length];
                    if (!old.Mill.Failed) bank.Add(new Snapshot { Run = run, Term = m.TermNumber,
                        Shop = new QualityContext(old, i) });
                }
            }
            openings.Flush();
        }

        private static bool Score(StreamWriter log, Snapshot s, int price, string path, string variant,
            bool plain, int clause)
        {
            var b = s.Shop;
            var q = RefillStudy.Bid(b, price, variant == "rotate" ? 1 : 0, path, plain,
                variant == "rename", variant == "identity", clause);
            var a = q.Ask();
            if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(q.Question, a.Selection))
            {
                Console.Error.WriteLine("Stopped {0}/{1} shop {2}, price {3}, {4} {5}: {6}",
                    s.Run, s.Term, b.Shop, price, path, variant, a == null ? "missing" : a.Failure);
                return false;
            }
            string choice = variant != "rename" ? a.Selection :
                LocalModel.Options(LocalModel.Question.CounterQuote)[Array.IndexOf(q.Labels, a.Selection)];
            log.WriteLine(string.Join(",", new object[] { s.Run, s.Term, b.Shop, b.Cash, b.Stock, b.Sold, b.Revenue,
                price, RefillStudy.Ceiling(b.Cash, b.Stock, price), RefillStudy.Ceiling(b.Cash, b.Stock, price-1),
                path, variant, string.Join("/", q.Labels), a.Selection, choice, QualityStudy.Scores(a, q.Labels),
                a.ElapsedMs, a.Input, a.Output }));
            return true;
        }
    }
}
