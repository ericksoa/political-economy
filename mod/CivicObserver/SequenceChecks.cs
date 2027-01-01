using System;
using System.Linq;

namespace CivicObserver
{
    internal static class SequenceChecks
    {
        internal static string Choose(FirmRequest q)
        {
            if (q.Stage == "bridge") return "take";
            if (q.Stage == "price") return "eight";
            if (q.Stage == "order") return "none";
            if (q.Stage == "staff") return "zero";
            if (q.Stage == "reply" && q.Actor%4 == 0) return "leave";
            if (q.Stage == "dock" && q.Actor == 0) return "leave";
            if (q.Stage == "shop" || q.Stage == "retry") return "wait";
            if (q.Stage == "loanGate") return q.Day == 1 ? "wait" : "take";
            if (q.Stage == "loan" && q.Day == 1) return "wait";
            if (q.Stage == "loan" || q.Stage == "loanStore")
                return q.Labels.Contains("north") ? "north" : "south";
            return LiquidityChecks.Pick(q, false);
        }

        private static FirmBatch Pending()
        {
            var b = SequenceStudy.Create(1);
            while (!b.Done && b.Current.Stage != "loanGate")
                b.Apply(new ModelAnswer { Selection = Choose(b.Current) });
            if (b.Done) throw new InvalidOperationException("Script did not expose both funded stores");
            return b;
        }

        private static string State(FirmMarket m, int h)
        {
            var book = m.Book;
            return string.Join("/", new[] { book.Bank, book.Cash(h), book.Owed(h), book.Borrowed(h),
                book.Pantry(h), book.Till(0), book.Till(1), book.Stock(0), book.Stock(1), book.Journal.Count });
        }

        internal static void Run(Action<bool, string> check)
        {
            for (int j = 0; j < 24; j++)
                check(Enumerable.Range(0,192).Select(k => SequenceStudy.Slot(j, k)).OrderBy(x => x)
                    .SequenceEqual(Enumerable.Range(0,192)), "paired sequence schedule");
            var o = new DebtOffer { Day = 4, Home = 2, Wallet = 3, Bank = 8, Earned = 16, Missed = 1 };
            o.Price[0] = 6;
            o.Price[1] = 8;
            o.Stock[0] = 1;
            o.Stock[1] = 2;
            for (int i = 0; i < 3; i++)
                foreach (bool swap in new[] { false, true })
                    foreach (int fee in new[] { 0, 1, 4 })
                        foreach (int order in new[] { 0, 1, 2 })
                        {
                            o.Rotation = order;
                            o.Swap = swap;
                            var joint = SequenceStudy.Offer(o, "none", SequenceStudy.Paths[2*i], fee);
                            var other = SequenceStudy.Offer(o, "none", SequenceStudy.Paths[2*i+1], fee);
                            var gate = SequenceStudy.Gate(other, order);
                            var seller = SequenceStudy.Store(other);
                            check(joint.Key == other.Key && gate.Prompt.Contains(joint.Option(0)) &&
                                gate.Prompt.Contains(joint.Option(1)) && gate.Prompt.Contains(joint.Option(2)) &&
                                seller.Option(0) == joint.Option(0) && seller.Option(1) == joint.Option(1) &&
                                seller.Labels.SequenceEqual(joint.Labels.Where(x => x != "wait")) &&
                                !seller.Labels.Contains("wait") && DecisionClient.Key(gate.Question) == DecisionClient.Key(joint.Question) &&
                                DecisionClient.Key(seller.Question) == DecisionClient.Key(joint.Question),
                                "both steps preserve prices, labels, order, loan terms and stock");
                        }

            foreach (string test in new[] { "gate", "missing", "bad", "expired", "stale", "wait" })
            {
                var trial = Pending();
                var m = trial.Markets[trial.Arm];
                int h = trial.Current.Actor;
                string before = State(m,h);
                int calls = trial.Calls.Count;
                if (test == "wait")
                {
                    trial.Apply(new ModelAnswer { Selection = "wait" });
                    check(trial.Failure == null && trial.Calls.Count == calls+1 &&
                        (trial.Done || trial.Current.Stage != "loanStore") && m.Book.Borrowed(h) == 0 && m.Book.Owed(h) == 0,
                        "decline skips seller and posts no household debt");
                    continue;
                }
                if (test == "gate")
                    trial.Apply(new ModelAnswer { Selection = "north" });
                else
                {
                    trial.Apply(new ModelAnswer { Selection = "take" });
                    check(trial.Current.Stage == "loanStore" && trial.Current.Actor == h &&
                        State(m,h) == before, "intent has no accounting effect");
                    if (test == "stale")
                    {
                        check(m.Book.Borrow("external", (h+1)%4), "scripted outside funding change");
                        before = State(m,h);
                    }
                    trial.Apply(test == "missing" ? null : new ModelAnswer {
                        Selection = test == "bad" ? "wait" : "north",
                        ElapsedMs = test == "expired" ? LocalModel.DeadlineMs : 0 });
                }
                trial.Apply(new ModelAnswer { Selection = "north" });
                check(trial.Done && trial.Failure != null && State(m,h) == before && m.Book.Audit(),
                    "failed, stale or late answer leaves no phantom draw or purchase");
            }

            var batch = SequenceStudy.Create(1);
            while (!batch.Done) batch.Apply(new ModelAnswer { Selection = Choose(batch.Current) });
            check(batch.Failure == null && batch.Arm == 26 &&
                batch.Markets[2].Work.Workers.Select(w => w.Opening).SequenceEqual(SequenceStudy.Wallets) &&
                batch.Uses.SelectMany(z => z).Any(q => q.Stage == "loanStore"),
                "completed linked settlements, no lost answers");
            for (int i = 2; i < batch.Arm; i+=2)
            {
                var a = batch.Markets[i].Book;
                var b = batch.Markets[i+1].Book;
                for (int d = 0; d < 8; d++)
                {
                    var x = batch.Markets[i].History[d];
                    var y = batch.Markets[i+1].History[d];
                    check(x.Bank == y.Bank && x.Wholesale == y.Wholesale && x.Treasury == y.Treasury &&
                        Enumerable.Range(0,4).All(h => x.Homes[h].Seller == y.Homes[h].Seller &&
                            x.Homes[h].Cash == y.Homes[h].Cash && x.Homes[h].Spent == y.Homes[h].Spent &&
                            x.Homes[h].Debt == y.Homes[h].Debt && x.Homes[h].Borrowed == y.Homes[h].Borrowed &&
                            x.Homes[h].Loan == y.Homes[h].Loan && x.Homes[h].Ate == y.Homes[h].Ate) &&
                        Enumerable.Range(0,2).All(j => x.Shops[j].Cash == y.Shops[j].Cash &&
                            x.Shops[j].Stock == y.Shops[j].Stock), "daily settlement parity under identical actions");
                }
                check(a.Audit() && b.Audit() && a.Bank == b.Bank && a.Eaten == b.Eaten &&
                    Enumerable.Range(0,4).All(h => a.Cash(h) == b.Cash(h) && a.Owed(h) == b.Owed(h)) &&
                    Enumerable.Range(0,5).All(k => a.Stock(k) == b.Stock(k) && a.Till(k) == b.Till(k)),
                    "scripted identical purchases settle equally across one and two steps");
            }
        }
    }
}
