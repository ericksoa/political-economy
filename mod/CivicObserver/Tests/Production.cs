using System;
using System.Collections.Generic;

namespace CivicObserver
{
    // Tests/Labor.cs supplies the game and inference stand-ins. Pay the scripted
    // reports through the real labor book before closing either producer.
    internal sealed class ProductionRehearsal
    {
        private const int A = 24, B = 25, Buyer = 26, Supplier = 27;
        private readonly int[] cash = new int[28];
        private readonly LaborMarket market;
        private readonly Production project;
        private int writes;

        private static void Check(bool ok, string why)
        {
            if (!ok) throw new Exception(why);
        }

        private ProductionRehearsal(bool enabled = true, bool cooperative = false)
        {
            var wealth = new[] { 100, 100, 100, 200, 100, 300 };
            wealth.CopyTo(cash, 0);
            for (int i = A; i <= Supplier; i++) cash[i] = 4000;
            market = new LaborMarket(new List<FirmPool.Firm> {
                new FirmPool.Firm(), new FirmPool.Firm() }, wealth.Length);
            project = new Production(new[] { "A", "B", "Buyer", "Supplier" },
                new[] { "0", "1", "2", "3", "4", "5" }, wealth, enabled, cooperative);
            Open(1);
        }

        private void Open(int term)
        {
            market.Reset();
            project.Open(term, market);
            for (int i = 0; i < 2; i++) market.Firms[i].Cash = cash[A + i];
            market.Start();
        }

        private int Read(int seat) { return cash[seat]; }
        private void Set(int seat, int value) { cash[seat] = value; ++writes; }

        private void Report(int home, int firm, int wage, bool paid = true)
        {
            Check(market.Book.Reserve(home, firm, wage, false), "Could not reserve a scripted contract");
            string error;
            if (paid) Check(market.Book.Pay(home, Read, Set, out error), error);
            market.Bids.Add(new LaborMarket.Bid { Home = home, Firm = firm, Wage = wage,
                Paid = paid, Name = home.ToString(), Report = "weak / scripted forecast" });
        }

        private void Reconcile()
        {
            int total = 0;
            foreach (int balance in cash) total += balance;
            Check(total == 16900, "All four firms and six households conserve cash");
            for (int i = 0; i < 2; ++i)
            {
                var account = project.Plants[i].Account;
                Check(4000 + account.NetCash == cash[A + i] &&
                    account.NetCash + account.BookValue == account.Retained,
                    "Producer " + i + " cash and retained earnings disagree with settlement");
            }
        }

        private void Fund()
        {
            Report(0, 0, 32);
            Report(1, 0, 40);
        }

        private static ModelAnswer Answer(string pick)
        {
            return new ModelAnswer { Selection = pick, Reason = "Scripted firm decision", ElapsedMs = 1 };
        }

        private void Lifecycle(bool cooperative)
        {
            var plant = project.Plants[0];
            var account = plant.Account;
            Fund();
            Report(4, 1, 24, false);
            Check(project.Close(market, i => true, Read, Set), "First close failed");
            Check(account.Revenue == 120 && account.Profit == 48 && account.Dividends == 24 &&
                account.NetCash == 24 && project.NeedsDecision(0) && !project.NeedsDecision(1) &&
                project.Plants[1].Account.Revenue == 0 && cash[Buyer] == 3880 && cash[4] == 100,
                "Only paid reports sell, leaving exactly enough to invest");
            Check(cash[0] == (cooperative ? 144 : 132) && cash[1] == (cooperative ? 152 : 140) &&
                cash[5] == (cooperative ? 300 : 318) && cash[3] == (cooperative ? 200 : 206),
                "A's charter determines who receives the first 24");
            int owner = cooperative ? 0 : 5;
            string notice = project.Events[owner].Trim();
            Check(project.Payouts[owner] == (cooperative ? 12 : 18) && notice.Contains("dividends"),
                "Household income and owner notice match the cash receipt");
            int before = writes;
            project.Close(market, i => true, Read, Set);
            Check(writes == before && project.NeedsDecision(0), "A second close cannot repeat a sale or payout");
            project.Choose(0, Answer("invest"));
            Check(project.Purchase(0, i => true, Read, Set) && cash[Supplier] == 4024 &&
                account.Investment == 24 && account.BookValue == 24 && account.NetCash == 0 &&
                !market.Automated[0] && !plant.Automated && plant.Receipts.Count == 4,
                "Equipment is paid for once and cannot produce in the purchase term");
            before = writes;
            project.Purchase(0, i => true, Read, Set);
            Check(writes == before && !project.NeedsDecision(0), "Purchase authorization is spent");
            Reconcile();

            Open(2);
            Check(market.History[owner].Contains(notice) && market.History[0].Contains("paid 32") &&
                project.Payouts[owner] == 0 && project.Events[owner] == null,
                "Last term's ownership notice reaches the household alongside wage history exactly once");
            market.Observe(0, new HouseholdFacts { Goods = 3, DailyUse = 10, Cash = 100 });
            market.Observe(1, new HouseholdFacts { Goods = 0, DailyUse = 10, Cash = 100 });
            Report(2, 0, 36);
            Check(market.Automated[0] && plant.Automated && !market.Automated[1] &&
                !market.Book.CanOffer(0, 32) && market.Book.CanOffer(1, 24) &&
                market.MachineReport(0) == "Strong" && market.MachineReport(1) == null,
                "The two-block machine observes scarcity and consumes one hiring slot");
            Check(project.Close(market, i => true, Read, Set) && plant.MachineReport == "Strong" &&
                account.Revenue == 120 && account.Depreciation == 12 && account.BookValue == 12 &&
                account.Profit == 72 && account.Dividends == 36 && !project.NeedsDecision(0),
                "One paid report plus one machine report with first depreciation");
            Check(cash[2] == 136 && cash[0] == (cooperative ? 162 : 132) &&
                cash[1] == (cooperative ? 170 : 140) && cash[5] == (cooperative ? 300 : 345) &&
                cash[3] == (cooperative ? 200 : 215), "New contracts leave original shares intact");
            Reconcile();

            Open(3);
            Check(market.History[0].Contains("No repeat contract") && !market.History[owner].Contains(notice),
                "Prior workers learn about nonrenewal and last term's notice replaces the old one");
            market.Observe(0, new HouseholdFacts { Goods = 0, DailyUse = 10, Cash = 0, Rent = 20 });
            Check(project.Close(market, i => true, Read, Set) && plant.MachineReport == "Weak" &&
                account.Revenue == 60 && account.Depreciation == 12 && account.BookValue == 0 &&
                account.Profit == 48 && project.NeedsDecision(0), "Tie yields one final machine-only forecast");
            project.Choose(0, Answer("retain"));
            project.Purchase(0, i => true, Read, Set);
            Reconcile();
            Open(4);
            Report(0, 0, 32);
            Check(!market.Automated[0] && market.Book.CanOffer(0, 32) && cash[Supplier] == 4024,
                "Retention after expiry restores the second human job");
            Check(project.Close(market, i => true, Read, Set) && plant.MachineReport == null &&
                account.Depreciation == 0 && account.Revenue == 60, "Expired equipment cannot earn again");
            Reconcile();
        }

        private void NoPurchase(ModelAnswer answer)
        {
            Fund();
            Check(project.Close(market, i => true, Read, Set) && project.NeedsDecision(0) == project.Enabled,
                "Manual-only control skips the investment decision");
            project.Choose(0, answer);
            project.Purchase(0, i => true, Read, Set);
            Open(2);
            Check(!market.Automated[0] && cash[Supplier] == 4000 &&
                project.Plants[0].Account.NetCash == 24, "No authorized investment, no equipment");
            Reconcile();
        }

        private void LostBuyer(int missing)
        {
            Fund();
            project.Close(market, i => i != missing, Read, Set);
            project.Close(market, i => true, Read, Set);
            var account = project.Plants[0].Account;
            Check(account.Profit == -72 && account.Revenue == 0 && account.Dividends == 0 &&
                cash[Buyer] == 4000 && !project.NeedsDecision(0), "A missed sale leaves only the wage expense");
            Reconcile();
        }

        private void LostSupplier(bool rejectCredit)
        {
            Fund();
            Check(project.Close(market, i => true, Read, Set), "Supplier fixture close failed");
            project.Choose(0, Answer("invest"));
            bool ok = project.Purchase(0, i => rejectCredit || i != Supplier, Read, (i, value) => {
                Set(i, value);
                if (i == Supplier && value == 4024) throw new InvalidOperationException("Lost credit receipt");
            });
            Check(ok != rejectCredit && !project.Buying, "Only a failed transfer halts the session");
            project.Purchase(0, i => true, Read, Set);
            Check(cash[Supplier] == 4000 && cash[A] == 4024 && !project.Plants[0].Account.Active,
                "Lost supplier or rolled-back payment consumes the attempt without installing equipment");
            Reconcile();
        }

        private void SmallProfit()
        {
            Report(2, 1, 24);
            Check(project.Close(market, i => true, Read, Set) && cash[5] == 313 && cash[3] == 204 &&
                cash[B] == 4019 && !project.NeedsDecision(1),
                "Each investor share rounds down and native cash cannot fund a project shortfall");
            Reconcile();
        }

        private void Cancelled()
        {
            Fund();
            project.Close(market, i => true, Read, Set);
            project.Choose(0, Answer("invest"));
            project.Purchase(0, i => true, Read, Set);
            Open(2);
            market.Observe(0, new HouseholdFacts { Goods = 0, DailyUse = 10, Cash = 0, Rent = 20 });
            market.Bids.Add(new LaborMarket.Bid { Home = 2 });
            market.Start();
            Check(!market.Validate(b => false), "Negotiations cancelled");
            int before = writes;
            project.Close(market, i => true, Read, Set);
            Check(before == writes && project.Plants[0].Account.Depreciation == 12 &&
                project.Plants[0].MachineReport == null, "A cancelled round ages equipment without invoicing");
            Reconcile();
        }

        private static void Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "probe")
            {
                foreach (bool coop in new[] { true, false })
                {
                    var run = new ProductionRehearsal(true, coop);
                    run.Fund();
                    run.project.Close(run.market, i => true, run.Read, run.Set);
                    var answer = LocalModel.Ask("nemotron-mini:latest", run.project.Prompt(0), LocalModel.Question.Invest);
                    Console.WriteLine("{0} {1} {2}", run.project.Plants[0].Charter, answer.Selection, answer.Reason ?? answer.Failure);
                }
                return;
            }
            new ProductionRehearsal().Cancelled();
            new ProductionRehearsal().Lifecycle(false);
            new ProductionRehearsal(true, true).Lifecycle(true);
            new ProductionRehearsal(false).NoPurchase(Answer("invest"));
            new ProductionRehearsal().NoPurchase(null);
            new ProductionRehearsal().NoPurchase(Answer("accept"));
            new ProductionRehearsal().NoPurchase(new ModelAnswer { Selection = "invest", ElapsedMs = LocalModel.DeadlineMs });
            new ProductionRehearsal().LostBuyer(Buyer);
            new ProductionRehearsal().LostBuyer(A);
            new ProductionRehearsal().LostSupplier(false);
            new ProductionRehearsal().LostSupplier(true);
            new ProductionRehearsal(true, true).SmallProfit();
            Console.WriteLine("Production rehearsal passed for ownership, investment, forecasts and settlement.");
        }
    }
}
