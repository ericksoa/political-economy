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
    // Compiled only into this diagnostic. Invoke the original Banking Late
    // prompt builder on a throwaway ledger. No answer is applied to any book.
    internal sealed partial class FirmMarket
    {
        internal static FirmRequest BankingLoanPrompt(DebtOffer o, int term)
        {
            var market = new FirmMarket(new ElectionTerm(term, "late"), null, null,
                o.Rotation, 0, o.Swap, true) { Policy = "none" };
            int home = o.Home;
            var day = new FirmDay { Day = o.Day };
            day.Homes[home].First = "budget";
            day.Shops[0].Price = o.Price[0];
            day.Shops[1].Price = o.Price[1];
            market.missed[home] = o.Missed;

            // Reproduce earned wages and current cash independently. A fixture
            // account absorbs prior spending without changing either shop's stock.
            int spent = Math.Max(0, o.Earned - o.Wallet);
            var cash = new int[4];
            cash[home] = Math.Max(0, o.Wallet - o.Earned);
            var book = new FoodLedger(new[] { 0, 0, o.Earned },
                new[] { o.Stock[0], o.Stock[1], spent > 0 ? 1 : 0 }, cash, 0, o.Bank, new int[4]);
            market.Book = book;
            if ((o.Earned > 0 && !book.PayWage("fixture.wage", 2, home, o.Earned)) ||
                (spent > 0 && (!book.SponsoredSale("fixture.sale", "prior", home, spent, 2, 0) ||
                    !book.Eat("fixture.meal", home, 1))) ||
                !book.Audit() || book.Cash(home) != o.Wallet || book.Wages(home) != o.Earned ||
                book.Taxed(home) != o.Tax || market.Discount(home) != o.Discount)
                throw new InvalidDataException("Banking snapshot mismatch");

            var legacy = market.Shop(day, home, false, true);
            using (var questions = market.OfferLoans(day).GetEnumerator())
            {
                // Stop at the question. Moving again would attempt settlement.
                if (legacy == null || !questions.MoveNext() || questions.Current.Key != legacy.Key)
                    throw new InvalidDataException("Banking offer and shop prompt differ");
            }
            return legacy;
        }
    }

    internal static class DebtWordingRunner
    {
        private const string Header = "run,term,day,home,wallet,bank,discount,n_stock,s_stock,n_price,s_price," +
            "earned,tax,missed,contract,variant,menu,pick,scores,ms,input,output";
        // All Eight/base sources were independently joined to the day and
        // loan records. All had policy none. The CSV omits the policy name.
        // SHA-256 of columns 1-17, tab, independently rendered Banking 47931f4
        // prompt, LF, in file order. No answers, scores or timings enter it.
        private const string Expected = "7AE7E19903B75E59940D93644F4337F2A7E76D5ED84E34AEC16620A637E89829";

        private sealed class Pair
        {
            internal string Key;
            internal FirmRequest Current, Legacy;
        }

        private static List<Pair> Prepare(string path)
        {
            var pairs = new List<Pair>();
            var check = new StringBuilder();
            using (var input = new StreamReader(path))
            {
                if (input.ReadLine() != Header) throw new InvalidDataException("Wrong debt probe header");
                string line;
                while ((line = input.ReadLine()) != null)
                {
                    string[] cells = line.Split(',');
                    if (cells.Length != 22) throw new InvalidDataException("Malformed debt probe");
                    if (cells[14] != "eight" || cells[15] != "base") continue;
                    int[] v = cells.Take(14).Select(x => int.Parse(x, NumberStyles.None, CultureInfo.InvariantCulture)).ToArray();
                    if (v[0] < 1 || v[0] > 5 || v[1] > 4 || v[2] < 1 || v[2] > 8 || !DebtStudy.Active(v[1], v[2]) ||
                        v[3] > 3 || v[4] >= 8 || v[5] < 8 || v[6] != 0 || v[12] != 0)
                        throw new InvalidDataException("Ineligible debt probe");
                    var o = new DebtOffer { Day = v[2], Home = v[3], Wallet = v[4], Bank = v[5], Discount = v[6],
                        Earned = v[11], Tax = v[12], Missed = v[13], Swap = v[0] == 5,
                        Rotation = v[0] == 2 ? 1 : v[0] == 3 ? 2 : 0 };
                    o.Stock[0] = v[7];
                    o.Stock[1] = v[8];
                    o.Price[0] = v[9];
                    o.Price[1] = v[10];
                    var current = o.Question("eight");
                    var legacy = FirmMarket.BankingLoanPrompt(o, v[1]);
                    if (current == null || current.Question != legacy.Question || current.Rotation != legacy.Rotation ||
                        !current.Labels.SequenceEqual(legacy.Labels) || string.Join("/", current.Labels) != cells[16])
                        throw new InvalidDataException("Choice menu changed");
                    check.Append(string.Join(",", cells, 0, 17)).Append('\t').Append(legacy.Prompt).Append('\n');
                    pairs.Add(new Pair { Key = string.Join(",", cells, 0, 4), Current = current, Legacy = legacy });
                }
            }
            using (var hash = SHA256.Create())
                if (BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(check.ToString()))).Replace("-", "") != Expected)
                    throw new InvalidDataException("Source snapshots or Banking prompts changed");
            return pairs;
        }

        private static bool Score(StreamWriter output, string key, string variant, FirmRequest request)
        {
            var answer = request.Ask();
            if (answer == null || answer.Failure != null || !answer.Scored || answer.Scores == null ||
                answer.ElapsedMs < 0 || answer.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(request.Question, answer.Selection))
            {
                Console.Error.WriteLine("Stopped {0} {1}: {2}", key, variant, answer == null ? "missing" : answer.Failure);
                return false;
            }
            output.WriteLine(string.Join(",", new object[] { key, variant, string.Join("/", request.Labels),
                answer.Selection, QualityStudy.Scores(answer, request.Labels), answer.ElapsedMs, answer.Input, answer.Output }));
            return true;
        }

        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            bool checkOnly = args.Length == 2 && args[0] == "--check";
            if (args.Length != 2 || !Path.IsPathRooted(args[1]) ||
                (!checkOnly && (!Path.IsPathRooted(args[0]) || File.Exists(args[1])))) return 2;
            var pairs = Prepare(checkOnly ? args[1] : args[0]);
            Console.WriteLine("Verified {0} paired Banking and Debt prompts.", pairs.Count);
            if (checkOnly) return 0;
            using (var output = new StreamWriter(new FileStream(args[1], FileMode.CreateNew)))
            {
                output.AutoFlush = true;
                output.WriteLine("run,term,day,home,variant,menu,pick,scores,ms,input,output");
                foreach (var pair in pairs)
                    if (!Score(output, pair.Key, "current", pair.Current) ||
                        !Score(output, pair.Key, "legacy", pair.Legacy) ||
                        !Score(output, pair.Key, "repeat", pair.Current)) return 1;
            }
            Console.WriteLine("Completed {0} isolated prompt comparisons.", pairs.Count);
            return 0;
        }
    }
}
