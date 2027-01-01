using System;
using System.Globalization;
using System.IO;

namespace CivicObserver
{
    internal static class CapacityRunner
    {
        private static int Main(string[] args)
        {
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            string output = Path.Combine(args[0], "capacity-probes.csv");
            if (File.Exists(output)) return 3;
            int result = CreditRunner.Export(args, true, capacity: true);
            if (result != 0) return result;

            using (var log = new StreamWriter(new FileStream(output, FileMode.CreateNew)))
            {
                log.WriteLine("profile,wallet,missed,n_price,s_price,pay,fee,words,math,labels,rotation," +
                    "variant,menu,pick,scores,ms,input,output");
                for (int j = 0; j < 16; j++)
                {
                    for (int k = 0; k < 312; k++)
                        if (!Probe(log, j, CapacityStudy.Slot(j, k))) return 1;
                    log.Flush();
                }
            }
            Console.WriteLine("Completed 4992 isolated household loan questions");
            return 0;
        }

        private static bool Probe(StreamWriter log, int profile, int z)
        {
            bool repeat = z >= 288;
            int pay = (repeat ? (z-288)/8 : z/96) * 8;
            int fee = repeat ? 1 : new[] { 0, 1, 4 }[z/32%3];
            int words = (repeat ? z/4 : z/16)%2;
            int math = (repeat ? z/2 : z/8)%2;
            string labels = CapacityStudy.Labels[repeat ? 0 : z/2%4];
            int rotation = z%2;
            var o = new DebtOffer { Day = 8, Home = 0, Wallet = new[] { 0, 1, 3, 5 }[profile%4],
                Bank = 32, Earned = 16, Missed = 3*(profile/4%2) };
            o.Price[0] = profile < 8 ? 6 : 8;
            o.Price[1] = profile < 8 ? 8 : 6;
            o.Stock[0] = o.Stock[1] = 1;
            var original = SequenceStudy.Offer(o, "none", "capJoint", fee);
            var joint = PriceStudy.Compare(original, false, 0, false);
            var q = CapacityStudy.Describe(joint, o, fee, words == 1, math == 1, labels, rotation, pay);
            var a = q.Ask();
            if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(q.Question, a.Selection))
            {
                Console.Error.WriteLine("Stopped at profile {0}, condition {1}: {2}",
                    profile, z, a == null ? "missing" : a.Failure);
                return false;
            }
            log.WriteLine(string.Join(",", new object[] { profile, o.Wallet, o.Missed, o.Price[0], o.Price[1],
                pay, fee, words, math, labels, rotation, repeat ? "repeat" : "base",
                string.Join("/", q.Labels), a.Selection, QualityStudy.Scores(a, q.Labels),
                a.ElapsedMs, a.Input, a.Output }));
            return true;
        }
    }
}
