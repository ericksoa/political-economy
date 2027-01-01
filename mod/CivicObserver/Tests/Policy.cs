using System;
using System.Globalization;
using System.IO;
using System.Threading;

namespace CivicObserver
{
    internal static class WholesaleRunner
    {
        private static int Main(string[] args)
        {
            if (args.Length != 1) return 2;
            var file = Path.Combine(args[0], "wholesale-probes.csv");
            if (File.Exists(file)) return 3;
            int code = PolicyRunner.Run(args, true, true, true, true, true, true);
            if (code != 0) return code;
            // Separate matched diagnostics after every market has closed.
            using (var probes = new StreamWriter(new FileStream(file, FileMode.CreateNew)))
            {
                probes.WriteLine("variant,shop,cash,stock,sold,revenue,quote,counter,menu,pick,choice,ms,input,output");
                foreach (string variant in new[] { "base", "rotate", "rename", "repeat" })
                    for (int shop = 0; shop < 2; shop++)
                        foreach (int cash in new[] { 48, 120 })
                            foreach (int stock in new[] { 0, 3 })
                                foreach (int price in new[] { 3, 5, 7 })
                                    foreach (bool counter in new[] { false, true })
                                    {
                                        var q = FirmMarket.WholesaleBid(shop, cash, stock, 12, 72, price, counter,
                                            variant == "rotate" ? 1 : 0, variant == "rename");
                                        var answer = q.Ask();
                                        if (answer == null || answer.Failure != null || answer.ElapsedMs < 0 ||
                                            answer.ElapsedMs >= LocalModel.DeadlineMs ||
                                            !LocalModel.Permitted(q.Question, answer.Selection))
                                        {
                                            Console.Error.WriteLine("Stopped at probe {0} {1} {2} {3} {4} {5}",
                                                variant, shop, cash, stock, price, counter);
                                            return 1;
                                        }
                                        string pick = answer.Selection;
                                        string choice = pick == "take" ? "accept" : pick == "pass" ? "reject" :
                                            pick == "revise" ? "counter" : pick;
                                        probes.WriteLine(string.Join(",", new object[] { variant, shop, cash, stock, 12, 72,
                                            price, counter ? 1 : 0, string.Join("/", q.Labels), pick, choice,
                                            answer.ElapsedMs, answer.Input, answer.Output }));
                                    }
            }
            Console.WriteLine("Completed 192 isolated price and presentation probes.");
            return 0;
        }

        internal static void Write(string key, FirmMarket market, StreamWriter contracts)
        {
            for (int s = 0; s < 2; s++)
            {
                var c = market.Trade.Shops[s];
                contracts.WriteLine(key + string.Join(",", new object[] { s == 0 ? "north" : "south",
                    c.Quote, c.Bid, c.Answer, c.Rate, c.Requested, c.Delivered, c.Paid }));
            }
        }
    }

    internal static class MarginsRunner
    {
        private static int Main(string[] args) { return PolicyRunner.Run(args, true, true, true, true, true); }

        internal static void Write(string key, FirmMarket market, StreamWriter flows, StreamWriter lots)
        {
            var p = market.Plant;
            var m = market.Mill;
            var book = market.Book;
            flows.WriteLine(key + string.Join(",", new object[] { p.Opening, market.WholesaleSales, p.Outside,
                m.Price, m.Capacity, p.Slots, p.Hires, p.Hires * WarehouseBook.Batch, p.Output, p.Payroll,
                m.PaidFee, m.Machine ? 1 : 0, m.Capex, book.Till(WarehouseBook.Supplier), m.FreeSold, m.LocalSold,
                m.Cogs2, m.Stock2, m.Margin2, m.Failed ? 1 : 0, book.Till(2) }) +
                (market.Trade == null ? "" : "," + m.FreeRevenue + "," + m.LocalRevenue));
            foreach (var lot in m.Lots)
                lots.WriteLine(key + string.Join(",", new object[] { lot.Born, lot.Home, lot.Units,
                    lot.UnitCost2, lot.Sold, lot.Left }));
        }
    }

    internal static class WarehouseRunner
    {
        private static int Main(string[] args) { return PolicyRunner.Run(args, true, true, true, true); }

        internal static void Write(string key, FirmMarket market, StreamWriter flows)
        {
            var p = market.Plant;
            var book = market.Book;
            flows.WriteLine(key + string.Join(",", new object[] { p.Opening, market.WholesaleSales, p.Outside,
                p.Slots, p.Hires, book.Inputs, p.Output, p.Payroll, book.Till(WarehouseBook.Supplier), p.Dividends,
                book.Dividend(0), book.Dividend(1), book.Dividend(2), book.Dividend(3), book.Till(2) }));
        }
    }

    internal static class JobsRunner
    {
        private static int Main(string[] args) { return PolicyRunner.Run(args, true, true, true); }

        internal static void Write(string key, FirmMarket market, StreamWriter workers, StreamWriter firms,
            StreamWriter talks)
        {
            for (int i = 0; i < 4; i++)
            {
                var worker = market.Work.Workers[i];
                workers.WriteLine(key + string.Join(",", new object[] { i, worker.Opening, worker.Employer,
                    worker.Wage, worker.Cut ? 1 : 0, market.Book.Repaid(i), market.Book.WrittenOff(i), market.Book.Taxed(i) }));
            }
            for (int i = 0; i < 2; i++)
            {
                var f = market.Work.Firms[i];
                firms.WriteLine(key + string.Join(",", new object[] { i == 0 ? "north" : "south", f.Slots, f.Staff,
                    f.Machine ? 1 : 0, f.Capex, f.Capacity, f.Payroll }));
            }
            foreach (var t in market.Work.Talks)
                talks.WriteLine(key + string.Join(",", new object[] { t.Home, t.Shop, t.Offer, t.Reply,
                    t.Response, t.Final, t.Wage }));
        }
    }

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

        internal static int Run(string[] args, bool binding, bool wealth = false, bool jobs = false, bool warehouse = false, bool margins = false, bool wholesale = false, bool reliability = false,
            Action<int, FirmBatch> quality = null, Action<int, FirmBatch> refill = null,
            Action<int, FirmBatch> liquidity = null, Action<int, FirmBatch> credit = null,
            Action<int, FirmBatch> banking = null, Action<int, FirmBatch> debt = null,
            Action<int, FirmBatch> framing = null, Action<int, FirmBatch> prices = null,
            Action<int, FirmBatch> sequence = null, Action<int, FirmBatch> capacity = null)
        {
            string name = capacity != null ? "capacity" : sequence != null ? "sequence" : prices != null ? "price" : framing != null ? "framing" : debt != null ? "debt" : banking != null ? "banking" : credit != null ? "credit-market" : liquidity != null ? "liquidity" : refill != null ? "refill" : quality != null ? "quality" : reliability ? "reliability" : wholesale ? "wholesale" : margins ? "margins" : warehouse ? "warehouse" : jobs ? "jobs" : wealth ? "wealth" : binding ? "election" : "policy";
            string columns = binding ? "run,term,path," : "run,arm,";
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            string decisions = Path.Combine(args[0], name + "-choices.csv");
            string results = Path.Combine(args[0], name + "-days.csv");
            string votes = Path.Combine(args[0], name + "-votes.csv");
            if (File.Exists(decisions) || File.Exists(results) || File.Exists(votes)) return 3;
            string staff = Path.Combine(args[0], name + "-workers.csv");
            string stores = Path.Combine(args[0], name + "-firms.csv");
            string deals = Path.Combine(args[0], name + "-talks.csv");
            if (jobs && (File.Exists(staff) || File.Exists(stores) || File.Exists(deals))) return 3;
            string dock = Path.Combine(args[0], name + "-flows.csv");
            if (warehouse && File.Exists(dock)) return 3;
            string batches = Path.Combine(args[0], name + "-lots.csv");
            if (margins && File.Exists(batches)) return 3;
            string agreements = Path.Combine(args[0], name + "-contracts.csv");
            if (wholesale && File.Exists(agreements)) return 3;
            using (var contracts = wholesale ? new StreamWriter(new FileStream(agreements, FileMode.CreateNew)) : null)
            using (var lots = margins ? new StreamWriter(new FileStream(batches, FileMode.CreateNew)) : null)
            using (var flows = warehouse ? new StreamWriter(new FileStream(dock, FileMode.CreateNew)) : null)
            using (var workers = jobs ? new StreamWriter(new FileStream(staff, FileMode.CreateNew)) : null)
            using (var firms = jobs ? new StreamWriter(new FileStream(stores, FileMode.CreateNew)) : null)
            using (var talks = jobs ? new StreamWriter(new FileStream(deals, FileMode.CreateNew)) : null)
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
                if (jobs)
                {
                    workers.WriteLine(columns + "home,opening,employer,wage,cut,repay,loss,tax");
                    firms.WriteLine(columns + "shop,slots,staff,machine,capex,capacity,payroll");
                    talks.WriteLine(columns + "home,shop,offer,reply,response,final,wage");
                }
                if (margins)
                {
                    flows.WriteLine(columns + "opening,receipts,outside,price,capacity,slots,hires,inputs,output,payroll," +
                        "fee,machine,capex,supplier,free_sold,local_sold,cogs2,stock2,margin2,failed,closing" +
                        (wholesale ? ",free_revenue,local_revenue" : ""));
                    if (wholesale) contracts.WriteLine(columns + "shop,quote,bid,answer,rate,requested,delivered,paid");
                    lots.WriteLine(columns + "born,home,units,unit_cost2,sold,left");
                }
                else if (warehouse) flows.WriteLine(columns +
                    "opening,receipts,outside,slots,hires,inputs,output,payroll,supplier,dividends,d0,d1,d2,d3,closing");
                for (int run = 1; run <= 6; ++run)
                {
                    var batch = capacity != null ? CapacityStudy.Create(run) : sequence != null ? SequenceStudy.Create(run) : prices != null ? PriceStudy.Create(run) : framing != null ? FramingStudy.Create(run) : debt != null ? DebtStudy.Create(run) : banking != null ? BankingStudy.Create(run) : credit != null ? CreditStudy.Create(run) : liquidity != null ? LiquidityStudy.Create(run) : refill != null ? RefillStudy.Create(run) : quality != null ? QualityStudy.Create(run) : reliability ? ReliabilityStudy.Create(run) : wholesale ? WholesaleStudy.Create(run) : margins ? MarginsStudy.Create(run) : warehouse ? WarehouseStudy.Create(run) : jobs ? JobsStudy.Create(run) : wealth ? WealthStudy.Create(run) : binding ? ElectionStudy.Create(run) : PolicyStudy.Create(run);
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
                        if (m.Work != null) JobsRunner.Write(identity, m, workers, firms, talks);
                        if (m.Trade != null) WholesaleRunner.Write(identity, m, contracts);
                        if (m.Mill != null) MarginsRunner.Write(identity, m, flows, lots);
                        else if (m.Plant != null) WarehouseRunner.Write(identity, m, flows);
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
                    if (quality != null) quality(run, batch);
                    if (refill != null) refill(run, batch);
                    if (liquidity != null) liquidity(run, batch);
                    if (credit != null) credit(run, batch);
                    if (banking != null) banking(run, batch);
                    if (debt != null) debt(run, batch);
                    if (framing != null) framing(run, batch);
                    if (prices != null) prices(run, batch);
                    if (sequence != null) sequence(run, batch);
                    if (capacity != null) capacity(run, batch);
                    days.Flush();
                    calls.Flush();
                    polls.Flush();
                    if (wholesale) contracts.Flush();
                    if (margins) lots.Flush();
                    if (warehouse) flows.Flush();
                    if (jobs) { workers.Flush(); firms.Flush(); talks.Flush(); }
                    Console.WriteLine("Run {0} / {1} fresh / {2} reused", run, batch.Calls.Count, batch.Reused);
                }
            }
            return 0;
        }
    }
}
