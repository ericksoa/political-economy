using System;
using System.Globalization;
using System.IO;

namespace CivicObserver
{
    // Compiled into the follow-up runner only. Keep the same prompt, schedule,
    // decoder, settlement, and exact repeats as the original Financing test.
    internal sealed partial class JudgmentTrial
    {
        private JudgmentTrial(int j, int slot, int north, int northFee, int south, int southFee)
            : this(j, slot, true)
        {
            Wallet = 2 * (j / 8);
            Pay = 10 + (j % 2) * 2 - Wallet;
            North = north;
            South = south;
            NorthFee = northFee;
            SouthFee = southFee;
        }

        internal static JudgmentTrial Cross(int j, int slot)
        {
            if (j < 0 || j >= 24) throw new ArgumentOutOfRangeException("j");
            int feeAtFive = j / 4 % 2 == 0 ? 4 : 6;
            int feeAtEight = 7 - feeAtFive;
            return j / 2 % 2 == 0 ? new JudgmentTrial(j, slot, 5, feeAtFive, 8, feeAtEight) :
                new JudgmentTrial(j, slot, 8, feeAtEight, 5, feeAtFive);
        }
    }

    internal static class FeeCrossRunner
    {
        private static int Main(string[] args)
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            bool scripted = args.Length == 2 && args[0] == "--synthetic";
            if ((!scripted && args.Length != 1) || !Directory.Exists(args[args.Length - 1])) return 2;
            string path = Path.Combine(args[args.Length - 1], scripted ? "fee-cross-scripted.csv" : "fee-cross.csv");
            using (var log = new StreamWriter(new FileStream(path, FileMode.CreateNew)))
            {
                log.WriteLine(JudgmentRunner.Header.Replace(",fee,", ",n_fee,s_fee,"));
                for (int j = 0; j < 24; j++)
                {
                    for (int k = 0; k < JudgmentTrial.FinanceSlots; k++)
                    {
                        var q = JudgmentTrial.Cross(j, JudgmentTrial.Slot(j,k,true));
                        var a = scripted ? JudgmentRunner.Oracle(q) : q.Ask();
                        if (!q.Apply(a))
                        {
                            Console.Error.WriteLine("Stopped at profile {0} step {1}", j, k);
                            return 1;
                        }
                        JudgmentRunner.Write(log, q, a);
                    }
                    log.Flush();
                }
            }
            Console.WriteLine("Completed 2496 " + (scripted ? "synthetic" : "model") + " responses");
            return 0;
        }
    }
}
