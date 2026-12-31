using System;
using System.Collections.Generic;
using System.IO;

namespace CivicObserver
{
    internal sealed class LiquidityRunner
    {
        private sealed class Snapshot
        {
            internal int Run, Term, Carried;
            internal QualityContext North;
        }

        private readonly List<Snapshot> bank = new List<Snapshot>();
        private StreamWriter openings, invoices;

        private static int Main(string[] args)
        {
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            return new LiquidityRunner().Run(args);
        }

        private int Run(string[] args)
        {
            string orders = Path.Combine(args[0], "liquidity-openings.csv");
            string bills = Path.Combine(args[0], "liquidity-invoices.csv");
            string probes = Path.Combine(args[0], "liquidity-probes.csv");
            if (File.Exists(orders) || File.Exists(bills) || File.Exists(probes)) return 3;
            using (openings = new StreamWriter(new FileStream(orders, FileMode.CreateNew)))
            using (invoices = new StreamWriter(new FileStream(bills, FileMode.CreateNew)))
            {
                openings.WriteLine("run,term,path,shop,cash,stock,ask,accept_max,counter_max,rate,postpay,limit,choice,requested,received,paid");
                invoices.WriteLine("run,term,path,carried,restricted,released,available,face,decision,early,day1_cash,ontime,overdue,day2_cash,late,loss,blocked,closing");
                int result = PolicyRunner.Run(args, true, true, true, true, true, true, false, null, null, Capture);
                if (result != 0) return result;
            }
            using (var log = new StreamWriter(new FileStream(probes, FileMode.CreateNew)))
            {
                log.WriteLine("run,term,carried,stock,sold,revenue,cash,face,goal,ask,variant,menu,pick,scores,ms,input,output");
                foreach (var s in bank)
                {
                    foreach (int cash in new[] { 10, 38 })
                        foreach (int face in new[] { 0, 16 })
                            foreach (string goal in new[] { "cash", "liquid" })
                                foreach (int price in new[] { 3, 7 })
                                    foreach (string variant in new[] { "base", "rotate", "repeat" })
                                        if (!Score(log, s, cash, face, goal, price, variant)) return 1;
                    log.Flush();
                }
                Console.WriteLine("Completed {0} isolated bid checks", bank.Count * 48);
            }
            return 0;
        }

        private void Capture(int run, FirmBatch batch)
        {
            for (int k = 2; k < batch.Markets.Length; k++)
            {
                var m = batch.Markets[k];
                var x = m.Invoices;
                invoices.WriteLine(string.Join(",", new object[] { run, m.TermNumber, m.Election.Path,
                    x.Carried, x.Restricted, x.Released, x.Available, x.Face, x.Decision, x.Early,
                    x.Day1Cash, x.OnTime, x.Overdue, x.Day2Cash, x.Late, x.Loss, x.Blocked, x.Closing }));
                for (int i = 0; i < 2; i++)
                {
                    var r = m.Refills[i];
                    int got = m.History[0].Shops[i].Received;
                    openings.WriteLine(string.Join(",", new object[] { run, m.TermNumber, m.Election.Path,
                        i == 0 ? "north" : "south", r.Cash, r.Stock, r.Ask, r.AcceptMax, r.CounterMax,
                        r.Rate, r.Postpay, r.Limit, r.Choice, r.Requested, got, got * r.Rate }));
                }
                if (run == 6 || m.TermNumber == 1 || m.Election.Path != "room") continue;
                var old = batch.Markets[k - LiquidityStudy.Paths.Length];
                int total = old.Book.Till(0) + old.Book.Till(LiquidityStudy.Reserve);
                if (!old.Mill.Failed && total >= 38)
                    bank.Add(new Snapshot { Run = run, Term = m.TermNumber, Carried = total,
                        North = new QualityContext(old, 0) });
            }
            invoices.Flush();
            openings.Flush();
        }

        private static bool Score(StreamWriter log, Snapshot s, int cash, int face, string goal, int price, string variant)
        {
            var b = s.North;
            var q = LiquidityStudy.Bid(b, cash, face, goal == "liquid", price, variant == "rotate" ? 1 : 0);
            var a = q.Ask();
            if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(q.Question, a.Selection))
            {
                Console.Error.WriteLine("Stopped {0}/{1} cash {2} bill {3} goal {4} price {5} variant {6}: {7}",
                    s.Run, s.Term, cash, face, goal, price, variant, a == null ? "missing" : a.Failure);
                return false;
            }
            log.WriteLine(string.Join(",", new object[] { s.Run, s.Term, s.Carried, b.Stock, b.Sold, b.Revenue,
                cash, face, goal, price, variant, string.Join("/", q.Labels), a.Selection,
                QualityStudy.Scores(a, q.Labels), a.ElapsedMs, a.Input, a.Output }));
            return true;
        }
    }
}
