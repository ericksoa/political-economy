using System;
using System.Collections.Generic;
using System.IO;

namespace CivicObserver
{
    internal sealed class QualityRunner
    {
        private sealed class Snapshot
        {
            internal int Run, Term;
            internal QualityContext North, South, Seller;
        }

        private readonly List<Snapshot> bank = new List<Snapshot>();
        private StreamWriter ballots;

        private static int Main(string[] args)
        {
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            return new QualityRunner().Run(args);
        }

        private int Run(string[] args)
        {
            string file = Path.Combine(args[0], "quality-ballots.csv");
            string probes = Path.Combine(args[0], "quality-probes.csv");
            if (File.Exists(file) || File.Exists(probes)) return 3;
            using (ballots = new StreamWriter(new FileStream(file, FileMode.CreateNew)))
            {
                ballots.WriteLine("run,term,path,call,order,menu,pick,scores,ms,input,output");
                int result = PolicyRunner.Run(args, true, true, true, true, true, true, false, Capture);
                if (result != 0) return result;
            }
            // Evaluate untouched snapshots only after every market is settled.
            using (var log = new StreamWriter(new FileStream(probes, FileMode.CreateNew)))
            {
                log.WriteLine("run,term,role,shop,cash,stock,sold,revenue,materials,quote,form,variant,order,menu,pick,scores,ms,input,output");
                foreach (var s in bank)
                {
                    foreach (var b in new[] { s.North, s.South })
                        foreach (int price in new[] { 3, 5, 7 })
                            if (!Score(log, s, b, b.Shop, 0, price)) return 1;
                    foreach (int cost in new[] { 8, 32 })
                    {
                        if (!Score(log, s, s.Seller, 2, cost, 0)) return 1;
                        for (int shop = 0; shop < 2; shop++)
                            foreach (int price in new[] { 3, 5, 7 })
                                if (!Score(log, s, s.Seller, shop, cost, price)) return 1;
                    }
                    log.Flush();
                    Console.WriteLine("Bank run {0} / opening {1} complete", s.Run, s.Term);
                }
            }
            return 0;
        }

        private void Capture(int run, FirmBatch batch)
        {
            for (int i = 2; i < batch.Markets.Length; i++)
            {
                var m = batch.Markets[i];
                if (m.TermNumber == 1) continue;
                if (run < 6 && m.Election.Path == "normal")
                {
                    var old = batch.Markets[i - QualityStudy.Paths.Length];
                    if (!old.Mill.Failed) bank.Add(new Snapshot { Run = run, Term = m.TermNumber,
                        North = new QualityContext(old, 0), South = new QualityContext(old, 1),
                        Seller = new QualityContext(old, 2) });
                }
                foreach (var use in batch.Uses[i])
                {
                    if (use.Stage != "quote" && use.Stage != "bid" && use.Stage != "answer") continue;
                    var answer = batch.Calls[use.Call - 1];
                    var parts = answer.Samples ?? new[] { answer };
                    for (int j = 0; j < parts.Length; j++)
                    {
                        var part = parts[j];
                        int order = use.Balanced ? j : use.Rotation % use.Labels.Length;
                        var labels = LocalModel.Menu(use.Question, order);
                        ballots.WriteLine(string.Join(",", new object[] { run, m.TermNumber, m.Election.Path,
                            use.Call, order, string.Join("/", labels), part.Selection,
                            QualityStudy.Scores(part, labels), part.ElapsedMs, part.Input, part.Output }));
                    }
                }
            }
            ballots.Flush();
        }

        private static bool Score(StreamWriter log, Snapshot s, QualityContext context, int shop, int cost, int price)
        {
            int count = cost != 0 && price != 0 ? 2 : 6;
            foreach (string form in new[] { "prose", "fields" })
                foreach (string variant in new[] { "base", "rename", "plain" })
                    for (int order = 0; order < count; order++)
                    {
                        bool fields = form == "fields", plain = variant == "plain", rename = variant == "rename";
                        FirmRequest q;
                        if (cost == 0) q = context.Bid(price, order, fields, plain, rename);
                        else
                        {
                            string state = context.Seller(cost, fields, plain);
                            q = price == 0 ? FirmMarket.AskPrice(state, true, order, rename) :
                                FirmMarket.AnswerBid(state, shop, price, order, rename);
                        }
                        var a = q.Ask();
                        if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                            a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs ||
                            !LocalModel.Permitted(q.Question, a.Selection))
                        {
                            Console.Error.WriteLine("Stopped probe {0}/{1} {2} {3} {4} {5} {6} {7} {8}: {9}",
                                s.Run, s.Term, q.Stage, shop, cost, price, form, variant, order,
                                a == null ? "missing" : a.Failure);
                            return false;
                        }
                        log.WriteLine(string.Join(",", new object[] { s.Run, s.Term, q.Stage, shop, context.Cash,
                            context.Stock, context.Sold, context.Revenue, cost, price, form, variant, order,
                            string.Join("/", q.Labels), a.Selection, QualityStudy.Scores(a, q.Labels), a.ElapsedMs,
                            a.Input, a.Output }));
                    }
            return true;
        }
    }
}
