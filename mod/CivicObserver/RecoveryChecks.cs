using System;
using System.Linq;

namespace CivicObserver
{
    internal static class RecoveryChecks
    {
        private static readonly string[] Both = { "fast", "saver", "wait" };
        private static readonly string[] Saver = { "saver", "wait" };
        private static readonly string[] Fast = { "fast", "wait" };

        private static bool Menu(RecoveryMarket m, int home, bool reverse, string[] options)
        {
            if (m.Done || m.NextHome != home) return false;
            var expected = reverse ? options.Reverse().ToArray() : options;
            string prompt = m.Prompt;
            if (string.IsNullOrWhiteSpace(prompt) || !LocalModel.Options(m.Question).SequenceEqual(expected)) return false;
            int previous = -1;
            foreach (string option in expected)
            {
                int position = prompt.IndexOf(option + " ", StringComparison.Ordinal);
                if (position <= previous) return false;
                previous = position;
            }
            return true;
        }

        private static bool Balanced(FoodLedger b)
        {
            return b.Audit() && b.Cash(0) + b.Cash(1) + b.Escrow + b.SellerCash == 21 &&
                b.Available + b.Reserved + b.Transit + b.Pantry(0) + b.Pantry(1) + b.Eaten == 9 &&
                b.Stock(0) == 3 && b.Till(0) == 0 && b.Journal.Select(r => r.EventId).Distinct().Count() == b.Journal.Count;
        }

        private static bool Home(RecoveryMarket m, int home, string seller, int opening, int price, int eaten)
        {
            var b = m.Book;
            int paid = seller == "fast" ? price : seller == "saver" ? 3 : 0;
            var meals = b.Journal.Where(r => r.Home == home && r.Kind == "Eat").ToArray();
            var sales = b.Journal.Where(r => r.Home == home && r.Kind == "Deliver").ToArray();
            return m.Seller(home) == seller && b.Cash(home) == opening - paid &&
                b.Pantry(home) == (paid == 0 ? 0 : 3) - eaten && m.Eaten(home) == eaten && m.Missed(home) == 3 - eaten &&
                meals.Length == 3 && meals.Take(3 - eaten).All(r => r.Shortfall == 1 && r.Units == 0) &&
                meals.Skip(3 - eaten).All(r => r.Shortfall == 0 && r.Units == 1) &&
                sales.Length == (paid == 0 ? 0 : 1) && sales.All(r => r.Seller == (seller == "fast" ? 1 : 2) &&
                    r.Units == 3 && r.Credits == paid);
        }

        private static bool Settled(RecoveryMarket m, bool refund, int price, string a, string b,
            int errors = 0, int fastMeals = 3)
        {
            var book = m.Book;
            bool fast = a == "fast" || b == "fast", saver = a == "saver" || b == "saver";
            return m.Done && m.NextHome == -1 && m.Healthy && m.Errors == errors && Balanced(book) &&
                book.Reserved == 0 && book.Transit == 0 && book.Escrow == (refund ? 0 : 6) &&
                book.Refunded == (refund ? 6 : 0) && book.Unmet + book.Eaten == 6 &&
                book.Till(1) == (fast ? price : 0) && book.Stock(1) == (fast ? 0 : 3) &&
                book.Till(2) == (saver ? 3 : 0) && book.Stock(2) == (saver ? 0 : 3) &&
                book.OrderCount == 1 + (fast ? 1 : 0) + (saver ? 1 : 0) &&
                Home(m, 0, a, refund ? 12 : 6, price, a == "fast" ? fastMeals : a == "saver" ? 2 : 0) &&
                Home(m, 1, b, 9, price, b == "fast" ? fastMeals : b == "saver" ? 2 : 0);
        }

        // Explore all feasible first pairs, then accept or decline the remaining pack on a tie.
        private static void Pairs(Action<bool, string> check, bool refund, int price, int priority, bool reverse)
        {
            bool canAffordFast = refund || price == 6;
            string[] menu = canAffordFast ? Both : Saver;
            string neighborPrompt = null;
            foreach (string a in menu)
            foreach (string b in Both)
            {
                bool tie = a == b && a != "wait";
                bool canRetry = tie && (a == "fast" || priority == 0 || canAffordFast);
                string[] remaining = a == "fast" ? Saver : Fast;
                foreach (string retry in canRetry ? remaining : new[] { "" })
                {
                    var m = new RecoveryMarket(refund, price, priority, reverse);
                    string test = "refund=" + refund + " price=" + price + " priority=" + priority +
                        " reverse=" + reverse + " replies=" + a + "/" + b + "/" + retry;
                    var book = m.Book;
                    int entries = book.Journal.Count;
                    check(Menu(m, 0, reverse, menu) && Balanced(book) && book.Cash(0) == (refund ? 12 : 6) &&
                        book.Escrow == (refund ? 0 : 6) && book.Refunded == (refund ? 6 : 0) &&
                        book.Journal.Count(r => r.Home == 0 && r.Seller == 0 && r.Kind == "Fail" && r.Units == 3) == 1,
                        "failed order restores the original stock before offers: " + test);
                    m.Answer(new ModelAnswer { Selection = a });
                    if (neighborPrompt == null) neighborPrompt = m.Prompt;
                    check(Menu(m, 1, reverse, Both) && m.Prompt == neighborPrompt && book.Journal.Count == entries &&
                        book.Cash(1) == 9 && book.Stock(1) == 3 && book.Stock(2) == 3 && Balanced(book),
                        "first choice cannot preempt stock or leak into the second prompt: " + test);
                    m.Answer(new ModelAnswer { Selection = b });
                    if (canRetry)
                    {
                        check(m.Retrying && Menu(m, 1 - priority, reverse, remaining) && Balanced(book) &&
                            book.Transit == 3 && book.SellerCash == 0 && book.Escrow == (refund ? 0 : 6) +
                            (a == "fast" ? price : 3),
                            "only the losing household gets a fresh affordable menu: " + test);
                        m.Answer(new ModelAnswer { Selection = retry });
                    }
                    string left = tie && priority == 1 ? retry : a;
                    string right = tie && priority == 0 ? retry : b;
                    check(m.First(0) == a && m.First(1) == b && m.Retry(0) == (priority == 1 ? retry : "") &&
                        m.Retry(1) == (priority == 0 ? retry : "") && Settled(m, refund, price,
                        left == "wait" || left == "" ? "none" : left, right == "wait" || right == "" ? "none" : right),
                        "only chosen, available packs settle and missed meals stay missed: " + test);
                }
            }
        }

        private static void Forks(Action<bool, string> check)
        {
            foreach (bool reverse in new[] { false, true })
            {
                var batch = new RecoveryBatch(reverse);
                int count = 0;
                while (!batch.Done && count++ < 24)
                {
                    var options = LocalModel.Options(batch.Current.Question);
                    batch.Apply(new ModelAnswer { Selection = options.Contains("fast") ? "fast" : "saver" });
                }
                check(batch.Done && batch.Calls + batch.Reused == 22 && batch.Invalid == 0,
                    "all branches finish with six retries");
                for (int i = 0; i < 8; i += 2)
                {
                    var a = batch.Markets[i];
                    var b = batch.Markets[i + 1];
                    bool limited = i == 2;
                    check(ReferenceEquals(a.Reply(0, false), b.Reply(0, false)) &&
                        ReferenceEquals(a.Reply(1, false), b.Reply(1, false)) &&
                        !ReferenceEquals(a.Reply(0, false), a.Reply(1, false)) &&
                        a.Seller(0) == (limited ? "saver" : "fast") && b.Seller(0) == "saver" &&
                        a.Healthy && b.Healthy && !ReferenceEquals(a.Book, b.Book),
                        "priority reuses intents without sharing inventory or separate shoppers");
                }
                check(batch.Markets[0].Book.Till(1) == 9 && batch.Markets[4].Book.Till(1) == 6 &&
                    !ReferenceEquals(batch.Markets[0].Reply(1, false), batch.Markets[4].Reply(1, false)),
                    "a price change requires fresh comparison");
            }
            var unavailable = new RecoveryBatch();
            while (!unavailable.Done) unavailable.Apply(null);
            check(unavailable.Invalid == unavailable.Calls && unavailable.Calls + unavailable.Reused == 16 &&
                unavailable.Markets.All(x => x.Errors == 2 && x.Book.SellerCash == 0 && x.Book.Unmet == 6),
                "missing replies cannot spend cash or masquerade as voluntary waits");
        }

        internal static void Run(Action<bool, string> check)
        {
            Forks(check);
            foreach (bool refund in new[] { false, true })
            foreach (int price in new[] { 6, 9 })
            foreach (int priority in new[] { 0, 1 })
            foreach (bool reverse in new[] { false, true })
                Pairs(check, refund, price, priority, reverse);

            foreach (var invalid in new ModelAnswer[] { null, new ModelAnswer(), new ModelAnswer { Selection = "fast" },
                new ModelAnswer { Selection = "saver", Failure = "timeout" },
                new ModelAnswer { Selection = "saver", ElapsedMs = -1 },
                new ModelAnswer { Selection = "saver", ElapsedMs = LocalModel.DeadlineMs } })
            {
                var bad = new RecoveryMarket(false, 9, 0);
                bad.Answer(invalid);
                bad.Answer(new ModelAnswer { Selection = "saver", ElapsedMs = LocalModel.DeadlineMs - 1 });
                check(bad.First(0) == "error" && bad.Retry(0) == "" && Settled(bad, false, 9, "none", "saver", 1),
                    "invalid, unaffordable or late choice gives no fallback and leaves the neighbor eligible");
            }

            var m = new RecoveryMarket(true, 9, 1);
            m.Answer(new ModelAnswer { Selection = "fast" });
            m.Answer(new ModelAnswer { Selection = "fast" });
            m.Answer(new ModelAnswer { Selection = "fast" });
            check(m.Retry(0) == "error" && Settled(m, true, 9, "none", "fast", 1),
                "a sold-out retry cannot spend on a substitute");
            int count = m.Book.Journal.Count;
            m.Answer(new ModelAnswer { Selection = "saver" });
            check(m.Book.Journal.Count == count && m.Retry(0) == "error" && Settled(m, true, 9, "none", "fast", 1),
                "a stray answer after completion cannot reopen the order");

            m = new RecoveryMarket(true, 6, 0, false, 9000);
            m.Answer(new ModelAnswer { Selection = "fast" });
            m.Answer(new ModelAnswer { Selection = "saver" });
            check(Settled(m, true, 6, "fast", "saver", 0, 2),
                "late failure moves both deliveries past dinner one but before dinner two");

            m = new RecoveryMarket(false, 6, 0, false, 7282);
            m.Answer(new ModelAnswer { Selection = "fast" });
            m.Answer(new ModelAnswer { Selection = "wait" });
            check(Settled(m, false, 6, "fast", "none", 0, 2) && m.FrameAt(5) == 10923 &&
                m.FrameAt(7) == 10923 && m.Book.Journal[5].Kind == "Eat" && m.Book.Journal[7].Kind == "Deliver",
                "a handoff at the first meal frame cannot cover demand on that frame");
        }
    }
}
