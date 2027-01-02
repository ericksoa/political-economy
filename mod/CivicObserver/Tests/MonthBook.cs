using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CivicObserver
{
    // Private experiment process. One ledger per input stream, one reply per valid receipt.
    // Compile with FoodLedger.cs only. No game, model, file or network access.
    internal sealed class MonthBook
    {
        private const int Homes = 20;
        private readonly HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        private FoodLedger book;

        private bool Apply(string line)
        {
            foreach (char c in line) if (c < ' ' || c > '~') return false;
            string[] fields = line.Split(' ');
            if (fields.Length < 2 || fields.Length > Homes + 5 || fields[0].Length == 0 ||
                ids.Contains(fields[0])) return false;
            int[] args = new int[fields.Length - 2];
            for (int i = 0; i < args.Length; i++)
                if (!int.TryParse(fields[i + 2], NumberStyles.None, CultureInfo.InvariantCulture, out args[i]))
                    return false;
            string id = fields[0];
            if (book == null)
            {
                if (fields[1] != "open" || args.Length != Homes + 3) return false;
                int[] wallets = new int[Homes];
                Array.Copy(args, 3, wallets, 0, Homes);
                book = new FoodLedger(new[] { args[2] }, new[] { args[1] }, wallets,
                    args[0], 0, new int[Homes], false);
            }
            else if (!Post(id, fields[1], args)) return false;
            return ids.Add(id);
        }

        private bool Post(string id, string op, int[] a)
        {
            // The protocol numbers homes 1..20. FoodLedger uses zero-based indices.
            switch (op)
            {
                case "audit": return a.Length == 0 && book.Audit();
                case "season": return a.Length == 3 && book.BeginSeason(id, 0, a[0], a[1], a[2]);
                case "bus": return a.Length == 1 && book.FundBus(id, 0, a[0]);
                case "bill": return a.Length == 2 && book.PayBill(id, a[0] - 1, 0, a[1]);
                case "wage": return a.Length == 2 && book.PayWage(id, 0, a[0] - 1, a[1]);
                case "meal": return a.Length == 3 && book.SponsoredSale(id, id, a[0] - 1, a[1], 0, a[2]);
                case "eat": return a.Length == 1 && book.Eat(id, a[0] - 1, 1);
                case "give": return a.Length == 3 && book.Give(id, a[0] - 1, a[1] - 1, a[2]);
                case "share": return a.Length == 2 && book.Share(id, a[0] - 1, a[1] - 1);
                default: return false;
            }
        }

        private string Snapshot()
        {
            var line = new StringBuilder("OK");
            line.Append(' ').Append(book.Treasury).Append(' ').Append(book.Stock(0))
                .Append(' ').Append(book.Till(0)).Append(' ').Append(book.Eaten).Append(' ').Append(book.Unmet);
            for (int i = 0; i < Homes; i++) line.Append(' ').Append(book.Cash(i));
            for (int i = 0; i < Homes; i++) line.Append(' ').Append(book.Pantry(i));
            return line.ToString();
        }

        private int Run(TextReader input, TextWriter output)
        {
            string line;
            while ((line = input.ReadLine()) != null)
            {
                if (!Apply(line)) return 1;
                output.WriteLine(Snapshot());
                output.Flush();
            }
            return book != null && book.Audit() ? 0 : 1;
        }

        private static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }

        private static void Test()
        {
            var month = new MonthBook();
            string zeros = new string('0', 19).Replace("0", " 0");
            string start = "a open 6 2 30 4" + zeros;
            Check(!month.Apply("x audit") && !month.Apply(start + " 0") && month.Apply(start), "opening");
            Check(month.Snapshot() == "OK 6 2 30 0 0 4" + zeros + " 0" + zeros, "snapshot layout");
            foreach (string line in new[] { "b wage 1 7", "c give 1 20 4", "d bill 20 1",
                "e bus 4", "f meal 1 6 2", "g share 1 20", "h eat 20", "i eat 1",
                "j meal 20 3 0", "k audit" })
                Check(month.Apply(line) && month.book.Audit(), line);
            // Household 1 keeps three credits, household 20 has one meal in the pantry.
            Check(month.Snapshot() == "OK 0 0 37 1 1 3" + zeros + zeros + " 1", "settlement");
            var b = month.book;
            Check(b.Journal.Count == 9 && b.Journal[1].HouseholdPaid == 4 &&
                b.Journal[2].HouseholdPaid == 1 && b.Journal[3].HouseholdPaid == 0 &&
                b.Journal[5].Recipient == 19 && b.Aid(0) == 2 && b.Wages(0) == 7, "payer attribution");
            string before = month.Snapshot();
            foreach (string bad in new[] { "", " x audit", "x  audit", "x audit ", "x\teat 1", "x eat -1",
                "x eat 0", "x eat 21", "x wage 1 0", "x bill 20 1", "x give 1 1 1", "x give 1 20 4",
                "x share 1 20", "x share 20 20", "x meal 1 1 0", "x bus 1", "x bus 2147483648",
                "x bus 0", "x wage 1", "x no", "a eat 1", "b eat 1", "k eat 1", start.Replace("a ", "x ") })
                Check(!month.Apply(bad) && before == month.Snapshot() && b.Audit(), "accepted " + bad);
            // Same ending totals cannot excuse a different recipient or posting sequence.
            var altered = new List<FoodLedger.Receipt>(b.Journal);
            altered[1] = new FoodLedger.Receipt("c", null, "Gift", 0, 0, 4, 0, 0, -1, -1, recipient: 2);
            Check(!b.Audit(altered), "redirected gift");
            altered[1] = b.Journal[1];
            altered[3] = b.Journal[2];
            altered[2] = b.Journal[3];
            Check(!b.Audit(altered), "reordered services");
            altered = new List<FoodLedger.Receipt>(b.Journal);
            altered[4] = b.Journal[5];
            altered[5] = b.Journal[4];
            Check(!b.Audit(altered), "premature sharing");
            foreach (string bad in new[] { "l season 5 10 33", "l season 5 10 0", "l season 1 0 1",
                "l season 0 2147483646 1", "l season 2147483647 1 1", "l season 1 1" })
                Check(!month.Apply(bad) && before == month.Snapshot() && b.Audit(), "accepted " + bad);
            Check(month.Apply("l season 5 10 20") && b.Audit() && !month.Apply("l season 1 1 1") &&
                month.Snapshot() == "OK 5 10 12 1 1 3" + zeros + zeros + " 1" &&
                b.Inputs == 10 && b.ExternalPurchases == 20 && b.Wages(0) == 7 && b.Aid(0) == 2,
                "opening the next month reset prior balances or counters");
            altered = new List<FoodLedger.Receipt>(b.Journal);
            altered[9] = new FoodLedger.Receipt("l", null, "Season", -1, 10, 21, 0, 0, -1, 0, treasuryTopup: 4);
            Check(!b.Audit(altered), "changed split for same merchant debit");
            Check(month.Apply("m eat 20") && month.Apply("n meal 1 6 4") && month.Apply("o season 0 1 2") &&
                month.Apply("p audit") && b.ExternalPurchases == 22 && b.Treasury == 1 &&
                b.Cash(0) == 1 && b.Eaten == 2 && b.Unmet == 1 && b.Stock(0) == 10,
                "continued trading after replenishment");
            var overflow = new FoodLedger(new[] { 2 }, new[] { 0 }, new[] { 0 }, int.MaxValue, 0, new int[1]);
            Check(!overflow.BeginSeason("t", 0, 1, 1, 1) && overflow.Till(0) == 2 &&
                overflow.ExternalPurchases == 0 && overflow.Audit(), "treasury overflow");
            var full = new FoodLedger(new[] { int.MaxValue }, new[] { 0 }, new[] { 1, int.MaxValue },
                1, 0, new int[2], false);
            Check(!full.Give("x", 0, 1, 1) && !full.PayBill("y", 0, 0, 1) && !full.FundBus("z", 0, 1) &&
                full.Journal.Count == 0 && full.Audit(), "overflow");
            var output = new StringWriter(CultureInfo.InvariantCulture);
            Check(new MonthBook().Run(new StringReader(start + "\na audit\nb eat 1"), output) == 1 &&
                output.ToString() == "OK 6 2 30 0 0 4" + zeros + " 0" + zeros + output.NewLine, "fail closed");
        }

        private static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--test")
            {
                Test();
                Console.WriteLine("MonthBook transfer, pantry, replay and protocol checks passed");
                return 0;
            }
            if (args.Length != 0) return 1;
            var ascii = Encoding.GetEncoding(20127, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            try
            {
                using (var input = new StreamReader(Console.OpenStandardInput(), ascii, false))
                    return new MonthBook().Run(input, Console.Out);
            }
            catch (DecoderFallbackException) { return 1; }
        }
    }
}
