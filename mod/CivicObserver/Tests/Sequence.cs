using System;
using System.Globalization;
using System.IO;

namespace CivicObserver
{
    internal static class SequenceRunner
    {
        private static int Main(string[] args)
        {
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            string output = Path.Combine(args[0], "sequence-probes.csv");
            if (File.Exists(output)) return 3;
            int result = CreditRunner.Export(args, true, sequence: true);
            if (result != 0) return result;

            int calls = 0;
            using (var log = new StreamWriter(new FileStream(output, FileMode.CreateNew)))
            {
                log.WriteLine("profile,day,wallet,missed,earned,style,mode,slot,n_price,s_price,fee,swap,order," +
                    "gate_order,stage,menu,pick,scores,ms,input,output");
                for (int j = 0; j < 24; j++)
                {
                    for (int k = 0; k < 192; k++)
                    {
                        int z = SequenceStudy.Slot(j, k);
                        if (!Probe(log, j, z/64, z%64 >= 32, z%32, ref calls)) return 1;
                    }
                    log.Flush();
                }
            }
            Console.WriteLine("Completed 4608 controlled opportunities with {0} calls", calls);
            return 0;
        }

        private static bool Probe(StreamWriter log, int j, int style, bool split, int slot, ref int calls)
        {
            int a = slot < 12 ? slot : slot < 28 ? (slot-12)%8 : (slot%2)*4;
            int fee = slot >= 12 && slot < 20 ? 0 : slot >= 20 && slot < 28 ? 4 : 1;
            int gateOrder = slot >= 30 ? 1 : 0;
            var o = new DebtOffer { Day = new[] { 3, 6, 7 }[j/4%3], Home = 0,
                Wallet = new[] { 0, 1, 3, 5 }[j%4], Bank = 32, Earned = 16, Missed = 2*(j/12),
                Rotation = a%2, Swap = a/2%2 == 1 };
            for (int i = 0; i < 2; i++)
            {
                o.Price[i] = PriceStudy.Price(a, i);
                o.Stock[i] = 1;
            }
            var offer = SequenceStudy.Offer(o, "none", SequenceStudy.Paths[2*style], fee);
            var joint = PriceStudy.Compare(offer, o.Swap, o.Rotation, false);
            string id = string.Join(",", new object[] { j, o.Day, o.Wallet, o.Missed, o.Earned,
                SequenceStudy.Styles[style], split ? "split" : "joint", slot, o.Price[0], o.Price[1],
                fee, o.Swap ? 1 : 0, o.Rotation, gateOrder });
            var first = split ? SequenceStudy.Gate(joint, gateOrder) : joint;
            if (!Score(log, id, first, ref calls)) return false;
            if (!split || first.Pick == "wait") return true;
            if (first.Pick != "take") throw new InvalidOperationException("Unexpected first decision");
            return Score(log, id, SequenceStudy.Store(joint), ref calls);
        }

        private static bool Score(StreamWriter log, string key, FirmRequest q, ref int calls)
        {
            var a = q.Ask();
            if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(q.Question, a.Selection))
            {
                Console.Error.WriteLine("Stopped sequence comparison {0} at {1}: {2}", key, q.Stage,
                    a == null ? "missing" : a.Failure);
                return false;
            }
            q.Pick = a.Selection;
            calls++;
            log.WriteLine(string.Join(",", new object[] { key, q.Stage, string.Join("/", q.Labels), a.Selection,
                QualityStudy.Scores(a, q.Labels), a.ElapsedMs, a.Input, a.Output }));
            return true;
        }
    }
}
