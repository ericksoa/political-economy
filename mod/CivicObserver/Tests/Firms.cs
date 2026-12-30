using System;
using System.Globalization;
using System.IO;
using System.Threading;

namespace CivicObserver
{
    // No city or model service is started here. Export only simulated
    // aggregate balances and the decisions used to produce each path.
    internal static class FirmRunner
    {
        internal static string Store(FirmDay.Store s)
        {
            return string.Join(",", new object[] { s.Price, s.Forecast, s.Ordered, s.Received, s.Opening,
                s.Stock, s.Sold, s.Wanted, s.Cash, s.Revenue });
        }

        internal static string Household(FirmDay.Home h)
        {
            return string.Join("/", new object[] { h.First, h.Retry, h.Seller, h.Spent, h.Ate, h.Cash });
        }

        // Synthetic day-two price diagnostics. No settlement or reuse.
        private static bool Probe(StreamWriter output, int pass, int rival, int wanted)
        {
            var market = new FirmMarket(false, (pass - 1) % 3);
            var last = new FirmDay { Day = 1 };
            var current = new FirmDay { Day = 2 };
            var s = last.Shops[0];
            s.Price = 6;
            s.Wanted = wanted;
            s.Sold = s.Ordered = s.Forecast = current.Shops[0].Received = 2;
            last.Shops[1].Price = rival;
            var q = market.Price(current, last, 0, 2, 18);
            var a = q.Ask();
            if (a.Failure != null) { Console.Error.WriteLine(a.Failure); return false; }
            output.WriteLine(string.Join(",", new object[] { pass, rival, wanted, a.Selection,
                a.Scores["four"].ToString("R"), a.Scores["six"].ToString("R"),
                a.Scores["eight"].ToString("R"), a.ElapsedMs, a.Input, a.Output }));
            return true;
        }

        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            string decisions = Path.Combine(args[0], "firm-choices.csv");
            string results = Path.Combine(args[0], "firm-days.csv");
            string probes = Path.Combine(args[0], "firm-probes.csv");
            if (File.Exists(decisions) || File.Exists(results) || File.Exists(probes)) return 3;
            using (var calls = new StreamWriter(new FileStream(decisions, FileMode.CreateNew)))
            using (var days = new StreamWriter(new FileStream(results, FileMode.CreateNew)))
            {
                calls.WriteLine("batch,arm,day,stage,actor,menu,pick,call,ms,input,output");
                days.WriteLine("batch,arm,day,cap,warehouse,wholesale," +
                    "n_price,n_forecast,n_order,n_in,n_open,n_stock,n_sold,n_wanted,n_cash,n_revenue," +
                    "s_price,s_forecast,s_order,s_in,s_open,s_stock,s_sold,s_wanted,s_cash,s_revenue,h0,h1,h2,h3");
                for (int pass = 1; pass <= 4; ++pass)
                {
                    var batch = new FirmBatch((pass - 1) % 3);
                    while (!batch.Done)
                    {
                        var q = batch.Current;
                        batch.Apply(q.Ask());
                        if (batch.Failure != null)
                        {
                            Console.Error.WriteLine("Incomplete batch {0}, arm {1}, day {2}, stage {3}, actor {4}, {5}",
                                pass, batch.Arm, q.Day, q.Stage, q.Actor, batch.Failure);
                            return 1;
                        }
                    }
                    for (int arm = 0; arm < 2; ++arm)
                    {
                        string prefix = pass + "," + (arm == 0 ? "base," : "shock,");
                        foreach (var use in batch.Uses[arm])
                        {
                            var a = batch.Calls[use.Call - 1];
                            calls.WriteLine(prefix + string.Join(",", new object[] { use.Day, use.Stage, use.Actor,
                                string.Join("/", LocalModel.Menu(use.Question, use.Rotation)), use.Pick, use.Call,
                                a.ElapsedMs, a.Input, a.Output }));
                        }
                        foreach (var day in batch.Markets[arm].History)
                            days.WriteLine(prefix + string.Join(",", new object[] { day.Day, day.Cap,
                                day.Warehouse, day.Wholesale, Store(day.Shops[0]), Store(day.Shops[1]),
                                string.Join(",", Array.ConvertAll(day.Homes, Household)) }));
                    }
                    days.Flush();
                    calls.Flush();
                    Console.WriteLine("Batch {0}, {1} fresh, {2} reused", pass, batch.Calls.Count, batch.Reused);
                }
            }
            using (var output = new StreamWriter(new FileStream(probes, FileMode.CreateNew)))
            {
                output.WriteLine("batch,rival,wanted,pick,four,six,eight,ms,input,output");
                for (int pass = 1; pass <= 4; ++pass)
                {
                    if (!Probe(output, pass, 4, 2) || !Probe(output, pass, 8, 2) ||
                        !Probe(output, pass, 6, 2) || !Probe(output, pass, 6, 4)) return 1;
                }
            }
            return 0;
        }
    }
}
