using System;
using System.Globalization;
using System.IO;
using System.Threading;

namespace CivicObserver
{
    internal static class WealthRunner
    {
        private static int Main(string[] args) { return PolicyRunner.Run(args, true, true); }
    }

    internal static class ElectionRunner
    {
        private static int Main(string[] args) { return PolicyRunner.Run(args, true); }
    }

    internal static class PolicyRunner
    {
        private static int Main(string[] args) { return Run(args, false); }

        internal static int Run(string[] args, bool binding, bool wealth = false)
        {
            string name = wealth ? "wealth" : binding ? "election" : "policy";
            string columns = binding ? "run,term,path," : "run,arm,";
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            string decisions = Path.Combine(args[0], name + "-choices.csv");
            string results = Path.Combine(args[0], name + "-days.csv");
            string votes = Path.Combine(args[0], name + "-votes.csv");
            if (File.Exists(decisions) || File.Exists(results) || File.Exists(votes)) return 3;
            using (var calls = new StreamWriter(new FileStream(decisions, FileMode.CreateNew)))
            using (var days = new StreamWriter(new FileStream(results, FileMode.CreateNew)))
            using (var polls = new StreamWriter(new FileStream(votes, FileMode.CreateNew)))
            {
                calls.WriteLine(columns + "policy,day,stage,actor,menu,pick,call,ms,input,output");
                days.WriteLine(columns + "policy,day,cap,warehouse,wholesale,treasury," + (wealth ? "bank," : "") +
                    "n_price,n_forecast,n_order,n_in,n_open,n_stock,n_sold,n_wanted,n_cash,n_revenue," +
                    "s_price,s_forecast,s_order,s_in,s_open,s_stock,s_sold,s_wanted,s_cash,s_revenue,h0,h1,h2,h3");
                polls.WriteLine(binding ? columns + "home,source,incumbent,pick,call" :
                    columns + "policy,home,prior,info,after");
                for (int run = 1; run <= 6; ++run)
                {
                    var batch = wealth ? WealthStudy.Create(run) : binding ? ElectionStudy.Create(run) : PolicyStudy.Create(run);
                    while (!batch.Done)
                    {
                        var q = batch.Current;
                        batch.Apply(q.Ask());
                        if (batch.Failure != null)
                        {
                            Console.Error.WriteLine("Stopped run {0}, market {1}, day {2}, stage {3}, actor {4}, {5}",
                                run, batch.Arm, q.Day, q.Stage, q.Actor, batch.Failure);
                            return 1;
                        }
                    }
                    for (int i = 0; i < batch.Markets.Length; i++)
                    {
                        var m = batch.Markets[i];
                        string arm = i < 2 ? "warm" + (i+1) : m.Shock ? "shock" : "base";
                        string path = m.Election == null ? arm : m.Election.Path;
                        string identity = run + "," + (binding ? m.TermNumber + "," : "") + path + ",";
                        string prefix = identity + m.Policy + ",";
                        foreach (var use in batch.Uses[i])
                        {
                            var a = batch.Calls[use.Call - 1];
                            calls.WriteLine(prefix + string.Join(",", new object[] { use.Day, use.Stage, use.Actor,
                                string.Join("/", use.Labels), use.Pick, use.Call, a.ElapsedMs, a.Input, a.Output }));
                        }
                        foreach (var d in m.History)
                            days.WriteLine(prefix + string.Join(",", new object[] { d.Day, d.Cap,
                                d.Warehouse, d.Wholesale, d.Treasury, (wealth ? d.Bank + "," : "") + FirmRunner.Store(d.Shops[0]),
                                FirmRunner.Store(d.Shops[1]), string.Join(",", Array.ConvertAll(d.Homes,
                                    h => FirmRunner.Household(h) + "/" + h.Aid +
                                        (wealth ? "/" + h.Loan + "/" + h.Borrowed + "/" + h.Debt : ""))) }));
                        if (binding && m.Election != null && m.Election.Elected)
                        {
                            for (int h = 0; h < 4; ++h)
                                polls.WriteLine(identity + h + "," + m.Election.Source + "," +
                                    m.Election.Incumbent + "," + m.Election.Votes[h] + "," + batch.Uses[i][h].Call);
                        }
                        if (!binding && m.Fiscal)
                            for (int h = 0; h < 4; ++h)
                                polls.WriteLine(prefix + h + "," + m.Prior[h] + "," + m.Info[h] + "," + m.After[h]);
                    }
                    days.Flush();
                    calls.Flush();
                    polls.Flush();
                    Console.WriteLine("Run {0} / {1} fresh / {2} reused", run, batch.Calls.Count, batch.Reused);
                }
            }
            return 0;
        }
    }
}
