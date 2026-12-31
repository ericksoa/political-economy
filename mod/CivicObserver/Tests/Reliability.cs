using System;
using System.Globalization;
using System.IO;

namespace CivicObserver
{
    internal static class ReliabilityRunner
    {
        private static int Main(string[] args)
        {
            if (args.Length != 1) return 2;
            var file = Path.Combine(args[0], "reliability-probes.csv");
            if (File.Exists(file)) return 3;
            int code = PolicyRunner.Run(args, true, true, true, true, true, true, true);
            if (code != 0) return code;
            // Hold the market outcomes fixed. No diagnostic has a settlement path.
            using (var probes = new StreamWriter(new FileStream(file, FileMode.CreateNew)))
            {
                probes.WriteLine("variant,case_id,role,shop,cash,stock,sold,revenue,materials,quote,menu,pick,choice,scores,ms,input,output");
                foreach (string variant in new[] { "base", "rotate", "rename", "plain", "original", "repeat", "again", "identity" })
                    for (int i = 0; i < 12; i++)
                        if (!RunCase(probes, variant, i)) return 1;
            }
            Console.WriteLine("Completed 1032 isolated buyer, quote and counteroffer decisions.");
            return 0;
        }

        private static bool RunCase(StreamWriter log, string variant, int i)
        {
            int shop = variant == "identity" ? 1 - i % 2 : i % 2;
            int cash = 38 + 7*i, stock = (3*i+1) % 5, sold = 7 + (5*i) % 11;
            int revenue = sold * (4 + 2*(i % 3));
            bool rename = variant == "rename", original = variant == "original", plain = variant == "plain";
            int rotation = variant == "rotate" ? 1 : 0;
            foreach (int price in new[] { 3, 5, 7 })
            {
                var bid = FirmMarket.WholesaleBid(shop, cash, stock, sold, revenue, price,
                    true, rotation, rename, original, plain);
                if (!Score(log, bid, variant, i, cash, stock, sold, revenue, 0, price)) return false;
            }
            foreach (int materials in new[] { 8, 32 })
            {
                var seller = FirmMarket.SellerState(materials, stock, cash, sold, revenue, original, plain);
                if (variant != "identity" && !Score(log, FirmMarket.AskPrice(seller, true, rotation, rename),
                    variant, i, cash, stock, sold, revenue, materials, 0)) return false;
                foreach (int quote in new[] { 3, 5, 7 })
                    if (!Score(log, FirmMarket.AnswerBid(seller, shop, quote, rotation, rename),
                        variant, i, cash, stock, sold, revenue, materials, quote)) return false;
            }
            return true;
        }

        private static bool Score(StreamWriter log, FirmRequest q, string variant, int id, int cash, int stock,
            int sold, int revenue, int materials, int quote)
        {
            var answer = q.Ask();
            if (answer == null || answer.Failure != null || !answer.Scored || answer.Scores == null ||
                answer.ElapsedMs < 0 || answer.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(q.Question, answer.Selection))
            {
                Console.Error.WriteLine("Stopped {0} case {1} {2} cost {3} price {4}: {5}",
                    variant, id, q.Stage, materials, quote, answer == null ? "missing" : answer.Failure);
                return false;
            }
            string pick = answer.Selection;
            string canonical = pick;
            if (variant == "rename")
            {
                var normal = q.Stage == "quote" ? LocalModel.Question.WholesaleQuote :
                    q.Stage == "answer" ? LocalModel.Question.CounterAnswer : LocalModel.Question.CounterQuote;
                canonical = LocalModel.Options(normal)[Array.IndexOf(q.Labels, pick)];
            }
            var scores = Array.ConvertAll(q.Labels, label => answer.Scores[label].ToString("R", CultureInfo.InvariantCulture));
            log.WriteLine(string.Join(",", new object[] { variant, id, q.Stage, q.Actor, cash, stock, sold,
                revenue, materials, quote, string.Join("/", q.Labels), pick, canonical, string.Join("/", scores),
                answer.ElapsedMs, answer.Input, answer.Output }));
            return true;
        }
    }
}
