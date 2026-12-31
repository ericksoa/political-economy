using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace CivicObserver
{
    // Exploratory re-scoring only. No market, game account or training path.
    internal static class FramingTermsRunner
    {
        private const string Header = "run,term,day,home,wallet,bank,discount,n_stock,s_stock,n_price,s_price," +
            "earned,tax,missed,policy,mask,fee,variant,menu,pick,scores,ms,input,output";
        // SHA-256 of the 25 source rows through menu (columns 1-19, UTF-8, LF).
        // Picks, scores and timings are deliberately excluded.
        private const string Source = "655EA0AF2BF6FA05BC5540C7194132FF3C61035E64090C88F3D439D89239BEEA";

        private sealed class Trial
        {
            internal string Key;
            internal FirmRequest Request;
        }

        private static string Action(DebtOffer offer, int shop, int form, int fee)
        {
            int cost = offer.Price[shop] - offer.Discount;
            bool brief = (form & 4) != 0;
            string text = (form & 1) != 0 ? "borrows 8 and " : "";
            text += brief ? "buys one meal for " + cost :
                "buys one ration for " + cost + " from your wallet (" + offer.Price[shop] +
                " posted), " + offer.Stock[shop] + " on hand";
            text += ", leaving " + (offer.Wallet + 8 - cost) + " cash";
            if ((form & 2) != 0) text += ". Fee " + fee + ", total owed " + (8 + fee);
            if (brief) text += ". Stock " + offer.Stock[shop];
            return text; // FirmRequest.Render adds the final period.
        }

        private static FirmRequest Question(DebtOffer offer, string policy, int form, int fee, bool rotate)
        {
            string state = "Your household needs one meal today. You have " + offer.Wallet +
                " credits, no food and no further income for " + (9 - offer.Day) +
                " days including today. Prior missed meals " + offer.Missed + ". Earned " +
                offer.Earned + " this term. Tax paid " + offer.Tax + ". Prices include your discount of " +
                offer.Discount + ". No guaranteed future pay. If you borrow, no more loans this term." +
                " A refusal leaves you eligible.";
            if ((form & 1) == 0) state += " Choosing a store borrows 8 and buys the meal.";
            if ((form & 2) == 0) state += " You owe " + (8 + fee) + " at the next opening.";
            state += " At next opening after wages and before tax the bank collects what you owe from cash above 0." +
                " Any shortfall is written off and blocks new borrowing that term.";

            var actions = new List<string>();
            for (int shop = 0; shop < 2; shop++)
                if (offer.Advance("eight", shop) != 0) actions.Add(Action(offer, shop, form, fee));
            actions.Add("declines the loan, keeps current cash and misses today's meal");

            // The original builder supplies the question key and physical store ordering,
            // including the swapped labels and rotations used in the original run.
            var reference = FramingStudy.Question(offer, policy, form == 7 ? 15 : 13, fee, rotate);
            if (reference == null) throw new InvalidDataException("No authorized loan menu");
            var request = new FirmRequest(offer.Day, "loan", offer.Home, reference.Rotation, reference.Question,
                state, actions.ToArray());
            if ((form == 0 || form == 7) && (request.Key != reference.Key ||
                !request.Labels.SequenceEqual(reference.Labels)))
                throw new InvalidDataException("Endpoint differs from frozen framing question");
            string prompt = request.Prompt;
            int stores = actions.Count - 1;
            if (prompt.Contains("..") || Occurrences(prompt, "borrows 8 and ") != ((form & 1) == 0 ? 1 : stores) ||
                Occurrences(prompt, "You owe " + (8 + fee) + " at the next opening.") != ((form & 2) == 0 ? 1 : 0) ||
                Occurrences(prompt, "Fee " + fee + ", total owed " + (8 + fee) + ".") != ((form & 2) == 0 ? 0 : stores) ||
                Occurrences(prompt, ", leaving ") != stores)
                throw new InvalidDataException("Incomplete or repeated loan terms");
            return request;
        }

        private static int Occurrences(string text, string part)
        {
            return text.Split(new[] { part }, StringSplitOptions.None).Length - 1;
        }

        private static List<Trial> Prepare(string file)
        {
            var trials = new List<Trial>();
            var source = new StringBuilder();
            int j = 0;
            using (var input = new StreamReader(file))
            {
                if (input.ReadLine() != Header) throw new InvalidDataException("Wrong framing probe header");
                string line;
                while ((line = input.ReadLine()) != null)
                {
                    var fields = line.Split(',');
                    if (fields.Length != 24) throw new InvalidDataException("Malformed framing probe");
                    if (fields[15] != "15" || fields[16] != "1" || fields[17] != "base") continue;
                    source.Append(string.Join(",", fields, 0, 19)).Append('\n');
                    int[] v = fields.Take(14).Select(x => int.Parse(x, NumberStyles.None, CultureInfo.InvariantCulture)).ToArray();
                    var o = new DebtOffer { Day = v[2], Home = v[3], Wallet = v[4], Bank = v[5],
                        Discount = v[6], Earned = v[11], Tax = v[12], Missed = v[13], Swap = v[0] == 5,
                        Rotation = v[0] == 2 ? 1 : v[0] == 3 ? 2 : 0 };
                    o.Stock[0] = v[7];
                    o.Stock[1] = v[8];
                    o.Price[0] = v[9];
                    o.Price[1] = v[10];
                    var used = new bool[40];
                    for (int k = 0; k < 40; k++)
                    {
                        int z = (11*j + (j % 2 == 0 ? k : 40-k)*17) % 40;
                        if (used[z]) throw new InvalidDataException("Duplicate treatment");
                        used[z] = true;
                        int form = z / 5, slot = z % 5;
                        int fee = slot == 1 ? 0 : slot == 2 ? 4 : 1;
                        string variant = slot == 3 ? "rotate" : slot == 4 ? "repeat" : "base";
                        var request = Question(o, fields[14], form, fee, slot == 3);
                        if (slot != 3 && string.Join("/", request.Labels) != fields[18])
                            throw new InvalidDataException("Original menu changed");
                        string key = string.Join(",", fields, 0, 4) + "," + form + "," + fee + "," + variant;
                        trials.Add(new Trial { Key = key, Request = request });
                    }
                    j++;
                }
            }
            using (var sha = SHA256.Create())
                if (j != 25 || BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(source.ToString()))).Replace("-", "") != Source)
                    throw new InvalidDataException("Source histories or ordering changed");
            return trials;
        }

        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length != 2 || !Path.IsPathRooted(args[1])) return 2;
            bool checkOnly = args[0] == "--check";
            if (!checkOnly && (!Path.IsPathRooted(args[0]) || File.Exists(args[1]))) return 2;
            var trials = Prepare(checkOnly ? args[1] : args[0]);
            Console.WriteLine("Checked {0} prompts including {1} frozen endpoints.", trials.Count, trials.Count / 4);
            if (checkOnly) return 0;
            using (var log = new StreamWriter(new FileStream(args[1], FileMode.CreateNew)))
            {
                log.AutoFlush = true;
                log.WriteLine("run,term,day,home,form,fee,variant,menu,pick,scores,ms,input,output");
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
            Console.WriteLine("Completed {0} isolated calls.", trials.Count);
            return 0;
        }
    }
}
