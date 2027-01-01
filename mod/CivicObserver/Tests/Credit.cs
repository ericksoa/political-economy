using System.IO;

namespace CivicObserver
{
    internal sealed class CreditRunner
    {
        private StreamWriter openings, bridges;

        private static int Main(string[] args)
        {
            return Export(args, false);
        }

        internal static int Export(string[] args, bool banking, System.Action<int, FirmBatch> sample = null, bool framing = false, bool prices = false, bool sequence = false, bool capacity = false)
        {
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            return new CreditRunner().Run(args, banking, sample, framing, prices, sequence, capacity);
        }

        private bool bankingStudy;

        private int Run(string[] args, bool banking, System.Action<int, FirmBatch> sample, bool framing, bool prices, bool sequence, bool capacity)
        {
            bankingStudy = banking;
            string prefix = capacity ? "capacity-" : sequence ? "sequence-" : prices ? "price-" : framing ? "framing-" : sample != null ? "debt-" : banking ? "banking-" : "credit-market-";
            string orders = Path.Combine(args[0], prefix + "openings.csv");
            string loans = Path.Combine(args[0], prefix + "bridges.csv");
            if (File.Exists(orders) || File.Exists(loans)) return 3;
            using (openings = new StreamWriter(new FileStream(orders, FileMode.CreateNew)))
            using (bridges = new StreamWriter(new FileStream(loans, FileMode.CreateNew)))
            {
                openings.WriteLine("run,term,path,shop,cash,stock,ask,accept_max,counter_max,rate,postpay,limit,choice,requested,received,paid");
                bridges.WriteLine("run,term,path,carried,restricted,released,available,face,day1_cash,ontime,overdue,bank,decision,principal,day2_cash,late,loss,blocked,day8_cash,repaid,bank_loss,closing" + (banking ? ",unlocked" : ""));
                if (capacity) return PolicyRunner.Run(args, true, true, true, true, true, true, capacity: Capture);
                if (sequence) return PolicyRunner.Run(args, true, true, true, true, true, true, sequence: Capture);
                if (prices)
                    return PolicyRunner.Run(args, true, true, true, true, true, true,
                        prices: (run, batch) => { Capture(run, batch); sample(run, batch); });
                if (framing)
                    return PolicyRunner.Run(args, true, true, true, true, true, true,
                        framing: (run, batch) => { Capture(run, batch); sample(run, batch); });
                if (sample != null)
                    return PolicyRunner.Run(args, true, true, true, true, true, true,
                        debt: (run, batch) => { Capture(run, batch); sample(run, batch); });
                if (banking) return PolicyRunner.Run(args, true, true, true, true, true, true, banking: Capture);
                return PolicyRunner.Run(args, true, true, true, true, true, true, credit: Capture);
            }
        }

        private void Capture(int run, FirmBatch batch)
        {
            for (int k = 2; k < batch.Markets.Length; k++)
            {
                var m = batch.Markets[k];
                var x = m.Invoices;
                var b = m.Book;
                bridges.WriteLine(string.Join(",", new object[] { run, m.TermNumber, m.Election.Path,
                    x.Carried, x.Restricted, x.Released, x.Available, x.Face, x.Day1Cash, x.OnTime, x.Overdue,
                    m.Bridge.Bank, x.Decision, b.BridgePrincipal, x.Day2Cash, x.Late, x.Loss, x.Blocked,
                    m.Bridge.Day8Cash, b.BridgeRepaid, b.BridgeLoss, x.Closing }) +
                    (bankingStudy ? "," + b.Unlocked : ""));
                for (int i = 0; i < 2; i++)
                {
                    var r = m.Refills[i];
                    int got = m.History[0].Shops[i].Received;
                    openings.WriteLine(string.Join(",", new object[] { run, m.TermNumber, m.Election.Path,
                        i == 0 ? "north" : "south", r.Cash, r.Stock, r.Ask, r.AcceptMax, r.CounterMax,
                        r.Rate, r.Postpay, r.Limit, r.Choice, r.Requested, got, got * r.Rate }));
                }
            }
            openings.Flush();
            bridges.Flush();
        }
    }
}
