using System;
using System.Linq;

namespace CivicObserver
{
    internal static class PriceChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            check(PriceStudy.Wallets.Sum() == 56 && PriceStudy.Paths.Distinct().Count() == 7 &&
                !PriceStudy.Includes("classic") && !PriceStudy.Includes("eight"), "separate price study");
            foreach (int n in new[] { 42, 210, 48 })
                for (int j = 0; j < 60; j++)
                    check(Enumerable.Range(0, n).Select(k => PriceStudy.Slot(j,k,n)).OrderBy(x => x)
                        .SequenceEqual(Enumerable.Range(0,n)), "every price test scheduled once");
            var o = new DebtOffer { Day = 3, Home = 1, Wallet = 5, Discount = 0, Earned = 16, Bank = 8, Missed = 1 };
            o.Price[0] = 6;
            o.Price[1] = 8;
            foreach (bool swap in new[] { false, true })
                foreach (int order in new[] { 0, 1, 2 })
                    foreach (int fee in new[] { 0, 1, 4 })
                        for (int stock = 1; stock <= 3; stock++)
                        {
                            o.Swap = swap;
                            o.Rotation = order;
                            o.Stock[0] = stock & 1;
                            o.Stock[1] = stock >> 1;
                            var q = PriceStudy.Question(o, "none", "shortForm", fee);
                            var original = FramingStudy.Question(o, "none", 13, fee, false);
                            string state = "Your household needs one meal today. You have 5 credits, no food and no further income for 6 days including today. " +
                                "Prior missed meals 1. Earned 16 this term. Tax paid 0. Prices include your discount of 0. " +
                                "No guaranteed future pay. If you borrow, no more loans this term. A refusal leaves you eligible. " +
                                "Choosing a store borrows 8 and buys the meal. You owe " + (8+fee) + " at the next opening. " +
                                "At next opening after wages and before tax the bank collects what you owe from cash above 0. " +
                                "Any shortfall is written off and blocks new borrowing that term.";
                            const string wait = "declines the loan, keeps current cash and misses today's meal";
                            const string north = "buys one meal for 6, leaving 7 cash. Stock 1";
                            const string south = "buys one meal for 8, leaving 5 cash. Stock 1";
                            var expected = new FirmRequest(3, "loan", 1, order, original.Question, state,
                                stock == 3 ? new[] { north, south, wait } : new[] { stock == 1 ? north : south, wait });
                            check(q.Key == expected.Key, "short description reproduces form 4");
                            if (stock == 3)
                            {
                                var buy = PriceStudy.Compare(q, swap, order%2, true);
                                var optional = PriceStudy.Compare(q, swap, order%2, false);
                                check(buy.Labels.Length == 2 && !buy.Labels.Contains("wait") &&
                                    optional.Labels.Contains("wait") && buy.Option(0) == north && buy.Option(1) == south &&
                                    DecisionClient.Key(buy.Question) == DecisionClient.Key(q.Question),
                                    "purchase commitment preserves actions, prices and key");
                            }
                            else
                            {
                                var alt = PriceStudy.RelabelSingle(q);
                                o.Swap = !swap;
                                var before = PriceStudy.Question(o, "none", "shortForm", fee);
                                check(DecisionClient.Key(alt.Question) == DecisionClient.Key(before.Question) &&
                                    alt.Option(0) == before.Option(0) && !alt.Labels.SequenceEqual(before.Labels),
                                    "one seller can change label without changing physical action or key");
                            }
                        }
            for (int k = 0; k < 24; k++)
            {
                var q = PriceStudy.Cash(9, 2, 1, true, k);
                int a = PriceStudy.Price(k,0), b = PriceStudy.Price(k,1);
                check(a == (k%12/4 == 1 ? 8 : 6) && b == (k%12/4 == 0 ? 8 : 6) &&
                    q.Option(0).Contains("leaving " + (9-a)) && q.Option(1).Contains("leaving " + (9-b)) &&
                    q.Labels.Contains("wait") == (k < 12) &&
                    q.Labels[0] == ((k/2%2 == 1) != (k%2 == 1) ? "south" : "north"),
                    "cash comparisons reverse labels, menus and prices independently");
            }

            var batch = PriceStudy.Create(1);
            while (!batch.Done)
            {
                var q = batch.Current;
                bool prior = batch.Markets[batch.Arm].TermNumber < 2 ||
                    (batch.Markets[batch.Arm].TermNumber == 2 && q.Day == 1);
                string pick = q.Stage == "bridge" ? "take" : q.Stage == "price" ? "eight" :
                    q.Stage == "loan" && prior ? "wait" :
                    q.Stage == "shop" && q.Actor < 2 ? "wait" : LiquidityChecks.Pick(q, false);
                batch.Apply(new ModelAnswer { Selection = pick });
            }
            check(batch.Failure == null && batch.Arm == 30 &&
                batch.Markets[2].Work.Workers.Select(w => w.Opening).SequenceEqual(PriceStudy.Wallets) &&
                batch.Markets.Sum(m => m.DebtSamples.Count) > 0, "new histories and eligible loan samples");
            for (int i = 2; i < batch.Arm; i++)
            {
                var m = batch.Markets[i];
                var peer = batch.Markets[i-(i-2)%7];
                check(m.DebtSamples.All(s => m.Election.Path == "priceCurrent") &&
                    m.DebtSamples.GroupBy(s => s.Home).All(g => g.Count() == 1) &&
                    m.Book.Audit() && m.Book.Bank == peer.Book.Bank && m.Book.Eaten == peer.Book.Eaten &&
                    Enumerable.Range(0,4).All(h => m.Book.Cash(h) == peer.Book.Cash(h) &&
                        m.Book.Owed(h) == peer.Book.Owed(h) &&
                        (m.Book.Borrowed(h) == 0 || (m.Book.Borrowed(h) == 8 && m.Book.Owed(h) == 9))) &&
                    Enumerable.Range(0,5).All(k => m.Book.Till(k) == peer.Book.Till(k) &&
                        m.Book.Stock(k) == peer.Book.Stock(k)), "wording alone cannot transfer funds");
            }
        }
    }
}
