using System;
using System.Globalization;
using System.IO;
using System.Threading;

namespace CivicObserver
{
    // The runner keeps failed passes incomplete. Exported labels are the
    // actual model choices. The daily accounts always use physical stores.
    internal static class LearningRunner
    {
        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            string decisions = Path.Combine(args[0], "learning-choices.csv");
            string results = Path.Combine(args[0], "learning-days.csv");
            if (File.Exists(decisions) || File.Exists(results)) return 3;
            using (var calls = new StreamWriter(new FileStream(decisions, FileMode.CreateNew)))
            using (var days = new StreamWriter(new FileStream(results, FileMode.CreateNew)))
            {
                calls.WriteLine("run,cycle,policy,day,stage,actor,menu,pick,call,ms,input,output");
                days.WriteLine("run,cycle,policy,day,cap,warehouse,wholesale," +
                    "n_price,n_forecast,n_order,n_in,n_open,n_stock,n_sold,n_wanted,n_cash,n_revenue," +
                    "s_price,s_forecast,s_order,s_in,s_open,s_stock,s_sold,s_wanted,s_cash,s_revenue,h0,h1,h2,h3");
                for (int run = 1; run <= 6; ++run)
                {
                    var batch = LearningStudy.Create(run);
                    while (!batch.Done)
                    {
                        var q = batch.Current;
                        batch.Apply(q.Ask());
                        if (batch.Failure != null)
                        {
                            Console.Error.WriteLine("Incomplete run {0}, market {1}, day {2}, stage {3}, actor {4}, {5}",
                                run, batch.Arm, q.Day, q.Stage, q.Actor, batch.Failure);
                            return 1;
                        }
                    }
                    for (int i = 0; i < batch.Markets.Length; i++)
                    {
                        var market = batch.Markets[i];
                        string prefix = run + "," + market.Cycle + "," + market.Policy + ",";
                        foreach (var use in batch.Uses[i])
                        {
                            var a = batch.Calls[use.Call - 1];
                            calls.WriteLine(prefix + string.Join(",", new object[] { use.Day, use.Stage, use.Actor,
                                string.Join("/", use.Labels), use.Pick, use.Call, a.ElapsedMs, a.Input, a.Output }));
                        }
                        foreach (var day in market.History)
                            days.WriteLine(prefix + string.Join(",", new object[] { day.Day, day.Cap,
                                day.Warehouse, day.Wholesale, FirmRunner.Store(day.Shops[0]),
                                FirmRunner.Store(day.Shops[1]), string.Join(",", Array.ConvertAll(day.Homes, FirmRunner.Household)) }));
                    }
                    days.Flush();
                    calls.Flush();
                    Console.WriteLine("Run {0} / {1} fresh / {2} reused", run, batch.Calls.Count, batch.Reused);
                }
            }
            return 0;
        }
    }
}
