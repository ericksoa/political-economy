using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // Exploratory synthetic controls only. No market or settlement is created.
    internal static class PriceMenuRunner
    {
        private static readonly string[] Styles = { "price", "balance", "priceClassic", "priceCurrent", "shortForm" };
        private static readonly string[] Tests = { "pair", "bare", "buy" };
        private static readonly int[] Cash = { 8, 9, 13, 21 }, Credit = { 0, 1, 3, 5 }, Days = { 2, 5, 8 };

        private sealed class Trial
        {
            internal string Key;
            internal FirmRequest Request;
        }

        private static FirmRequest[] Menus(int day, int wallet, int missed, int style, int a)
        {
            bool swap = (a/2)%2 == 1;
            int rotation = a%2;
            FirmRequest pair, buy;
            if (style < 2)
            {
                // Cash slots 12..19 reuse the two unequal-price pairs with a commitment.
                pair = PriceStudy.Cash(wallet, day, missed, style == 1, a);
                buy = PriceStudy.Cash(wallet, day, missed, style == 1, a+12);
            }
            else
            {
                var o = new DebtOffer { Day = day, Home = 0, Wallet = wallet, Bank = 32, Missed = missed,
                    Earned = 0, Tax = 0, Discount = 0, Swap = swap, Rotation = rotation };
                for (int s = 0; s < 2; s++)
                {
                    o.Stock[s] = 1;
                    o.Price[s] = PriceStudy.Price(a, s);
                }
                var original = PriceStudy.Question(o, "none", Styles[style], 1);
                if (original == null) throw new InvalidDataException("Missing funded menu");
                pair = PriceStudy.Compare(original, swap, rotation, false);
                buy = PriceStudy.Compare(original, swap, rotation, true);
            }

            // Bare removes only the wait option. Buy adds the commitment to that same binary menu.
            var bare = new FirmRequest(day, pair.Stage, pair.Actor, rotation, swap ? Query.SwapBuy : Query.BuyHere,
                pair.State, pair.Option(0), pair.Option(1));
            const string commitment = " You have decided to buy one ration now. Choose the store.";
            if (pair.Labels.Length != 3 || !pair.Labels.Contains("wait") ||
                !pair.Labels.Where(x => x != "wait").SequenceEqual(bare.Labels) ||
                !bare.Labels.SequenceEqual(buy.Labels) || bare.Labels[0] != (swap != (rotation == 1) ? "south" : "north") ||
                DecisionClient.Key(pair.Question) != DecisionClient.Key(bare.Question) ||
                bare.Question != buy.Question || bare.State != pair.State || buy.State != bare.State + commitment ||
                bare.Prompt != pair.Prompt.Replace(" wait " + pair.Option(2) + ".", "") ||
                bare.Prompt != buy.Prompt.Replace(commitment, ""))
                throw new InvalidDataException("Menu or commitment comparison changed");
            for (int s = 0; s < 2; s++)
                if (pair.Option(s) != bare.Option(s) || bare.Option(s) != buy.Option(s))
                    throw new InvalidDataException("Seller description changed");
            return new[] { pair, bare, buy };
        }

        private static List<Trial> Prepare()
        {
            var trials = new List<Trial>();
            for (int j = 0; j < 24; j++)
            {
                int day = Days[(j/4)%3], missed = j/12;
                var profile = new Trial[120];
                for (int style = 0; style < Styles.Length; style++)
                {
                    int wallet = (style < 2 ? Cash : Credit)[j%4];
                    for (int a = 0; a < 8; a++)
                    {
                        int north = PriceStudy.Price(a, 0), south = PriceStudy.Price(a, 1);
                        if (north != (a < 4 ? 6 : 8) || south != (a < 4 ? 8 : 6))
                            throw new InvalidDataException("Invalid price reversal");
                        var questions = Menus(day, wallet, missed, style, a);
                        for (int t = 0; t < Tests.Length; t++)
                        {
                            string key = string.Join(",", new object[] { j, day, wallet, missed, Styles[style],
                                Tests[t], north, south, (a/2)%2, a%2 });
                            profile[style*24 + t*8 + a] = new Trial { Key = key, Request = questions[t] };
                        }
                    }
                }
                for (int k = 0; k < 120; k++)
                {
                    int z = (13*j + (j%2 == 0 ? k : 120-k)*17) % 120;
                    if (profile[z] == null) throw new InvalidDataException("Missing or repeated trial");
                    trials.Add(profile[z]);
                    profile[z] = null;
                }
            }
            return trials;
        }

        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length != 1) return 2;
            bool checkOnly = args[0] == "--check";
            if (!checkOnly && (!Path.IsPathRooted(args[0]) || Path.GetPathRoot(args[0]).Length < 3 ||
                File.Exists(args[0]))) return 2;
            var trials = Prepare();
            Console.WriteLine("Checked {0} matched menus across {1} scheduled calls.", trials.Count/3, trials.Count);
            if (checkOnly) return 0;
            using (var log = new StreamWriter(new FileStream(args[0], FileMode.CreateNew)))
            {
                log.AutoFlush = true;
                log.WriteLine("profile,day,wallet,missed,style,test,n_offer,s_offer,swap,rotation,menu,pick,scores,ms,input,output");
                foreach (var trial in trials)
                {
                    var q = trial.Request;
                    var a = q.Ask();
                    if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                        a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs ||
                        !LocalModel.Permitted(q.Question, a.Selection))
                    {
                        Console.Error.WriteLine("Stopped {0}: {1}", trial.Key, a == null ? "missing" : a.Failure);
                        return 1;
                    }
                    log.WriteLine(string.Join(",", new object[] { trial.Key, string.Join("/", q.Labels),
                        a.Selection, QualityStudy.Scores(a, q.Labels), a.ElapsedMs, a.Input, a.Output }));
                }
            }
            Console.WriteLine("Completed {0} isolated decisions.", trials.Count);
            return 0;
        }
    }
}
