using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Question = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // One new ledger per world. Tests/Labor.cs supplies the unavailable dispatcher.
    internal sealed class Factorial
    {
        private const int A = 24, B = 25, Buyer = 26, Supplier = 27, Horizon = 4;
        private const int Master = 20261230, Blocks = 24;
        private static readonly string[] Conditions = {
            "investors_no_machines", "investors_permitted",
            "worker_share_no_machines", "worker_share_permitted", "investors_no_machines_repeat"
        };
        private const string Key = "block,seed,order_seed,position,condition";
        private const string Totals = "opening_a,opening_buyer,wages,paid_contracts,distinct_workers,reports," +
            "machine_reports,sales,unsold_reports,depreciation,profit,margin,dividends,worker_dividends," +
            "investor_dividends,adopted_term,investment,worker_cash,investor_cash,closing_a,closing_buyer," +
            "closing_supplier,book_value,retained,cash_error,y";

        private readonly int[] cash = new int[28];
        private readonly int openingA, openingBuyer, total;
        private readonly Random draw;
        private readonly LaborMarket market;
        private readonly Production project;
        private readonly List<string> termRows = new List<string>(), homeRows = new List<string>();
        private readonly HashSet<int> paidHomes = new HashSet<int>();
        private int wages, contracts, machines, sales, unsold, depreciation, profit, dividends;
        private int workerDividends, adoptedTerm, investment;
        private double Y { get { return (wages + workerDividends) / 2.0; } }

        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        private static string Csv(params object[] fields) { return string.Join(",", fields); }
        private int Read(int id) { return cash[id]; }
        private void Set(int id, int value) { cash[id] = value; }
        private static bool Eligible(int id) { return (id >= 0 && id < 4) || id == A || id == Buyer || id == Supplier; }
        private static string Margin(int income, int revenue)
        {
            return revenue == 0 ? "" : (income / (double)revenue).ToString("R");
        }

        private Factorial(int seed, int cell)
        {
            draw = new Random(seed);
            var wealth = new[] { 100, 100, 200, 300 };
            wealth.CopyTo(cash, 0);
            cash[A] = openingA = 3080 + 20 * draw.Next(17);
            cash[Buyer] = openingBuyer = LaborBook.Floor + 2 * CapitalAccount.Price * draw.Next(2, 5);
            cash[B] = cash[Supplier] = LaborBook.Floor;
            total = Sum();
            market = new LaborMarket(new List<FirmPool.Firm> {
                new FirmPool.Firm(), new FirmPool.Firm() }, wealth.Length);
            project = new Production(new[] { "A", "B", "Buyer", "Supplier" },
                new[] { "H0", "H1", "H2", "H3" }, wealth, cell == 1 || cell == 3, cell == 2 || cell == 3);
        }

        private int Sum()
        {
            int balance = 0;
            foreach (int value in cash) balance += value;
            return balance;
        }

        private static ModelAnswer Script(string pick)
        {
            return new ModelAnswer { Selection = pick, Reason = "Fixed accounting rule" };
        }

        private void Answer(Question expected, string pick)
        {
            Check(market.Running && market.Stage == expected, "Unexpected stage for " + expected);
            market.Complete(Script(pick));
        }

        private void Term(int t)
        {
            // Consume exactly the same draws, even for the job that a machine replaces.
            int first = draw.Next(2), post = 32 + 8 * draw.Next(2);
            var raise = new[] { draw.Next(2), draw.Next(2) };
            int scarcity = draw.Next(2);
            var before = (int[])cash.Clone();
            market.Reset();
            project.Open(t, market);
            market.Firms[0].Cash = cash[A];
            market.Firms[1].Cash = cash[B];
            for (int rank = 0; rank < 2; ++rank)
            {
                int h = rank == 0 ? first : 1 - first;
                var facts = new HouseholdFacts { Cash = cash[h], Goods = scarcity == 1 ? 0 : 3,
                    DailyUse = 10, Rent = 20, Shopping = 10 };
                market.Observe(h, facts);
                market.Bids.Add(new LaborMarket.Bid { Home = h, Name = "H" + h, Facts = facts });
            }
            market.Start();
            Check(market.Book.Limit(1) == 0, "B has hiring capacity");
            Answer(Question.Post, post == 32 ? "regular" : "premium");
            Answer(Question.Join, "solo");
            Answer(Question.Join, "solo");
            int slots = market.Automated[0] ? 1 : 2;
            for (int rank = 0; rank < slots; ++rank)
            {
                int h = market.Bids[rank].Home;
                Answer(Question.LongOnly, "area");
                Answer(Question.Bargain, raise[h] == 1 ? "request" : "settle");
                if (raise[h] == 1)
                {
                    Answer(Question.Respond, "raise");
                    Answer(Question.Final, "accept");
                }
                Answer(Question.Forecast, "weak");
            }
            Check(market.Ready && market.Validate(b => Eligible(b.Home)), "Invalid labor roster");
            Check(market.Settle(b => Eligible(b.Home) && b.Firm == 0, Read, Set, (uint)t), "Failed payroll");
            var pay = new int[4];
            foreach (var bid in market.Bids)
            {
                if (!bid.Paid) continue;
                Check(bid.Report != null && bid.Receipt != null && bid.Wage == post + 8 * raise[bid.Home],
                    "Missing report or wrong wage");
                pay[bid.Home] = bid.Wage;
                paidHomes.Add(bid.Home);
            }
            Check(project.Close(market, Eligible, Read, Set) && project.Closed, "Failed close");
            var plant = project.Plants[0];
            var account = plant.Account;
            Check(plant.Human == slots && plant.Wages == market.Book.Paid(0) && pay[first] > 0 &&
                (slots == 2 || pay[1 - first] == 0), "Paid work mismatch");
            Check(plant.MachineReport == (slots == 2 ? null : scarcity == 1 ? "Strong" : "Weak"),
                "Wrong automatic forecast");
            int reports = slots + (plant.MachineReport == null ? 0 : 1);
            int invoice = reports * CapitalAccount.Price;
            Check(account.Revenue == (before[Buyer] >= LaborBook.Floor + invoice ? invoice : 0) &&
                account.SaleDue + account.Revenue == invoice, "Invoice mismatch");
            Check(!project.NeedsDecision(1) && project.Plants[1].Account.NetCash == 0 &&
                cash[B] == LaborBook.Floor, "B entered the experiment");

            string decision = project.Enabled ? "ineligible" : "disabled";
            if (project.NeedsDecision(0))
            {
                Check(account.CanInvest, "Unfunded decision");
                bool buy = t + 2 <= Horizon && cash[Buyer] >= LaborBook.Floor + 2 * CapitalAccount.Price;
                decision = buy ? "invest" : "retain";
                project.Choose(0, Script(decision));
                Check(project.Purchase(0, Eligible, Read, Set) &&
                    account.Investment == (buy ? CapitalAccount.Cost : 0), "Purchase mismatch");
                if (buy) adoptedTerm = t;
            }
            Check(market.Failed + market.Calls + market.Tokens + project.Failed + project.Calls + project.Tokens == 0,
                "Script failed or inference attempted");

            int paidOut = 0;
            for (int h = 0; h < 4; ++h)
            {
                int share = plant.Cooperative ? (h < 2 ? 50 : 0) : (h == 3 ? 75 : h == 2 ? 25 : 0);
                int dividend = project.Payouts[h];
                Check(dividend == Math.Max(0, account.Profit / 2) * share / 100 &&
                    cash[h] == before[h] + pay[h] + dividend, "Household balance or entitlement mismatch");
                paidOut += dividend;
                homeRows.Add(Csv(t, h, h < 2 ? 1 : 0, share, before[h], pay[h], dividend, cash[h]));
            }
            Check(paidOut == account.Dividends && account.Profit == account.Revenue - plant.Wages -
                account.Depreciation, "Term earnings mismatch");
            wages += plant.Wages;
            contracts += slots;
            machines += reports - slots;
            sales += account.Revenue;
            unsold += account.SaleDue / CapitalAccount.Price;
            depreciation += account.Depreciation;
            profit += account.Profit;
            dividends += paidOut;
            workerDividends += project.Payouts[0] + project.Payouts[1];
            investment += account.Investment;
            Check(Sum() == total && cash[A] == openingA + account.NetCash &&
                account.NetCash == sales - wages - dividends - investment &&
                account.NetCash + account.BookValue == account.Retained && account.Retained == profit - dividends &&
                openingBuyer - cash[Buyer] == sales && cash[Supplier] - LaborBook.Floor == investment &&
                cash[0] + cash[1] - 200 == wages + workerDividends, "Ledger mismatch");
            termRows.Add(Csv(t, first, post, raise[0], raise[1], scarcity, market.Book.Limit(0), plant.Wages,
                plant.Human, reports, plant.MachineReport ?? "none", account.Revenue, account.SaleDue / CapitalAccount.Price,
                account.Depreciation, account.Profit, Margin(account.Profit, account.Revenue), paidOut, decision,
                account.Investment, cash[A], cash[Buyer], cash[Supplier], account.BookValue, account.Retained, Sum() - total));
        }

        private string Replay(string key, TextWriter terms, TextWriter homes)
        {
            for (int t = 1; t <= Horizon; ++t) Term(t);
            foreach (string row in termRows) terms.WriteLine(key + "," + row);
            foreach (string row in homeRows) homes.WriteLine(key + "," + row);
            var account = project.Plants[0].Account;
            return Csv(openingA, openingBuyer, wages, contracts, paidHomes.Count, contracts + machines, machines,
                sales, unsold, depreciation, profit, Margin(profit, sales), dividends, workerDividends,
                dividends - workerDividends, adoptedTerm, investment, cash[0] + cash[1], cash[2] + cash[3],
                cash[A], cash[Buyer], cash[Supplier], account.BookValue, account.Retained, Sum() - total, Y);
        }

        private static double Interaction(double investorManual, double investorPermitted,
            double workerManual, double workerPermitted)
        {
            return (workerPermitted - workerManual) - (investorPermitted - investorManual);
        }

        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            string path = args.Length == 0 || args[0] == "" ? @"out\factorial" : args[0];
            Check(!Directory.Exists(path), "Choose a new output directory to preserve prior runs");
            Check(Interaction(220, 200, 270, 250) == 0, "Fixed-dividend hand example failed");
            Console.WriteLine("Fixed-dividend interaction = 0");
            Directory.CreateDirectory(path);
            var seeds = new Random(Master);
            int failures = 0;
            using (var runs = new StreamWriter(Path.Combine(path, "runs.csv")))
            using (var terms = new StreamWriter(Path.Combine(path, "terms.csv")))
            using (var homes = new StreamWriter(Path.Combine(path, "households.csv")))
            using (var blocks = new StreamWriter(Path.Combine(path, "blocks.csv")))
            {
                runs.WriteLine(Key + ",failed,error," + Totals);
                terms.WriteLine(Key + ",term,first,post,raise0,raise1,scarcity,limit,wages,headcount,reports," +
                    "machine_report,sales,unsold_reports,depreciation,profit,margin,dividends,decision,investment," +
                    "closing_a,closing_buyer,closing_supplier,book_value,retained,cash_error");
                homes.WriteLine(Key + ",term,home,original_worker,share_percent,opening,wage,dividend,closing");
                blocks.WriteLine("block,seed,order_seed,failed_runs,drift,investor_effect,worker_effect,interaction");
                for (int b = 1; b <= Blocks; ++b)
                {
                    int seed = seeds.Next(), orderSeed = seeds.Next(), failed = 0;
                    var order = new[] { 0, 1, 2, 3, 4 };
                    var shuffle = new Random(orderSeed);
                    for (int i = order.Length - 1; i > 0; --i)
                    {
                        int j = shuffle.Next(i + 1), temp = order[i];
                        order[i] = order[j];
                        order[j] = temp;
                    }
                    var worlds = new Factorial[order.Length];
                    for (int i = 0; i < order.Length; ++i)
                    {
                        int cell = order[i];
                        string key = Csv(b, seed, orderSeed, i + 1, Conditions[cell]);
                        try
                        {
                            worlds[cell] = new Factorial(seed, cell);
                            string totals = worlds[cell].Replay(key, terms, homes);
                            runs.WriteLine(key + ",0,," + totals);
                        }
                        catch (InvalidOperationException ex)
                        {
                            ++failed;
                            runs.WriteLine(key + ",1,\"" + ex.Message.Replace("\"", "\"\"") + "\"" +
                                new string(',', Totals.Split(',').Length));
                        }
                    }
                    string id = Csv(b, seed, orderSeed, failed);
                    if (failed != 0) { failures += failed; blocks.WriteLine(id + ",,,,"); continue; }
                    bool drift = !worlds[0].termRows.SequenceEqual(worlds[4].termRows) ||
                        !worlds[0].homeRows.SequenceEqual(worlds[4].homeRows);
                    if (drift) { ++failures; blocks.WriteLine(id + ",1,,,"); continue; }
                    blocks.WriteLine(Csv(id, 0, worlds[1].Y - worlds[0].Y, worlds[3].Y - worlds[2].Y,
                        Interaction(worlds[0].Y, worlds[1].Y, worlds[2].Y, worlds[3].Y)));
                }
            }
            Console.WriteLine("{0} blocks, {1} failed runs or drift checks. Files in {2}", Blocks, failures, path);
            return failures == 0 ? 0 : 1;
        }
    }
}
