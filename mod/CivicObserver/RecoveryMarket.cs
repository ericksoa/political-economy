using System;
using System.Collections.Generic;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // A branch begins at the original checkout. Simulation frames, stock,
    // money and priority are independent of wall time and model latency.
    internal sealed class RecoveryMarket
    {
        internal const uint RecordedDelay = 28552997 - 28550918;
        private static readonly uint[] meals = { 10923, 21846, 32768 };
        internal readonly FoodLedger Book = new FoodLedger(new int[3], new[] { 3, 3, 3 }, 12, 9);
        internal readonly bool Refund, Reverse;
        internal readonly int FastPrice, Priority;
        internal readonly uint Delay;
        private readonly string[] first = { "", "" }, retry = { "", "" }, seller = { "none", "none" };
        private readonly int[] eaten = new int[2], missed = new int[2];
        private readonly List<uint> frames = new List<uint>();
        private readonly ModelAnswer[] answers = new ModelAnswer[3];
        private int next;
        internal bool Done { get { return next < 0; } }
        internal bool Healthy { get; private set; }
        internal int Errors { get; private set; }
        internal int NextHome { get { return next; } }
        internal bool Retrying { get; private set; }
        internal string First(int home) { return first[home]; }
        internal string Retry(int home) { return retry[home]; }
        internal string Seller(int home) { return seller[home]; }
        internal int Eaten(int home) { return eaten[home]; }
        internal int Missed(int home) { return missed[home]; }
        internal uint FrameAt(int index) { return frames[index]; }
        internal ModelAnswer Reply(int home, bool second)
        {
            return second ? (retry[home] == "" ? null : answers[2]) : answers[home];
        }

        internal RecoveryMarket(bool refund, int fastPrice, int priority, bool reverse = false,
            uint delay = RecordedDelay)
        {
            if ((fastPrice != 6 && fastPrice != 9) || priority < 0 || priority > 1 || delay >= meals[0])
                throw new ArgumentException("Invalid market or failure outside first hour");
            Refund = refund;
            FastPrice = fastPrice;
            Priority = priority;
            Reverse = reverse;
            Delay = delay;
            Healthy = true;
            Post(0, Book.Reserve("original.reserve", "original", 0, 3, 2, 0));
            Post(0, Book.Dispatch("original.dispatch", "original"));
            Post(Delay, Book.Fail("original.return", "original", 0));
            if (refund) Post(Delay, Book.Refund("original.refund", "original"));
        }

        private void Post(uint at, bool accepted)
        {
            if (!accepted || !Book.Audit() || Book.Journal.Count != frames.Count + 1 ||
                (frames.Count > 0 && at < frames[frames.Count - 1]))
            {
                Healthy = false;
                throw new InvalidOperationException("Recovery journal mismatch");
            }
            frames.Add(at);
        }

        private bool CanBuy(int home, int shop)
        {
            return Book.Stock(shop) >= 3 && Book.Cash(home) >= (shop == 1 ? FastPrice : 3);
        }

        internal Query Question
        {
            get
            {
                if (Done) throw new InvalidOperationException("Closed market");
                bool fast = CanBuy(next, 1), saver = CanBuy(next, 2);
                if (fast && saver) return Reverse ? Query.RecoveryReverse : Query.Recovery;
                if (fast) return Reverse ? Query.FastReverse : Query.FastOnly;
                if (saver) return Reverse ? Query.SaverReverse : Query.SaverOnly;
                throw new InvalidOperationException("No choice");
            }
        }

        internal string Prompt
        {
            get
            {
                var options = LocalModel.Options(Question);
                int until = (int)Math.Round((meals[0] - Delay) * 180.0 / 32768);
                string state = "You shop for one household with an empty pantry. " +
                    (next == 0 ? "Your order failed. " + (Refund ? "Six credits were refunded. " :
                        "Six credits remain held and cannot be spent. ") : "You need groceries. ") +
                    "Spendable cash is " + Book.Cash(next) + " credits. You need one ration in " + until +
                    " minutes and one each hour twice more. You also value savings for other needs. " +
                    (Retrying ? "Another buyer got the last pack you requested. You were not charged. " :
                        "Each store has only one pack. Another buyer can compete. ") +
                    "Choose one available action. ";
                foreach (string option in options)
                {
                    if (option == "fast") state += "fast buys three rations for " + FastPrice + " credits total, delivered in 20 minutes. ";
                    else if (option == "saver") state += "saver buys three rations for 3 credits total, delivered in 70 minutes. ";
                    else state += "wait keeps your cash and leaves all three meals uncovered. ";
                }
                return state.TrimEnd();
            }
        }

        internal void Answer(ModelAnswer reply)
        {
            if (Done) return;
            bool ok = reply != null && reply.Failure == null && reply.ElapsedMs >= 0 &&
                reply.ElapsedMs < LocalModel.DeadlineMs && LocalModel.Permitted(Question, reply.Selection);
            if (!ok) Errors++;
            string pick = ok ? reply.Selection : "error";
            answers[Retrying ? 2 : next] = reply;
            if (Retrying)
            {
                retry[next] = pick;
                Award(next, pick);
                Finish();
                return;
            }
            first[next] = pick;
            // No stock moves until both first intents are in. Arrival of a
            // response, household order and panel selection confer no priority.
            if (next == 0) { next = 1; return; }
            if (first[0] == first[1] && (pick == "fast" || pick == "saver"))
            {
                Award(Priority, pick);
                next = 1 - Priority;
                if (CanBuy(next, 1) || CanBuy(next, 2))
                {
                    Retrying = true;
                    return;
                }
            }
            else
            {
                Award(0, first[0]);
                Award(1, first[1]);
            }
            Finish();
        }

        private void Award(int home, string pick)
        {
            if (pick != "fast" && pick != "saver") return;
            int shop = pick == "fast" ? 1 : 2;
            string id = "replacement." + home;
            Post(Delay, Book.Reserve(id + ".reserve", id, home, 3, shop == 1 ? FastPrice / 3 : 1, shop));
            Post(Delay, Book.Dispatch(id + ".dispatch", id));
            seller[home] = pick;
        }

        private void Finish()
        {
            // First model frame at or after each delivery. A meal at the
            // same frame as a handoff sees the previous pantry, as in Food.
            int meal = 0;
            foreach (string source in new[] { "fast", "saver" })
            {
                uint arrival = Delay + (source == "fast" ? 3641u : 12744u);
                while (meal < meals.Length && meals[meal] <= arrival) Eat(meal++);
                int home = Array.IndexOf(seller, source);
                if (home < 0) continue;
                string id = "replacement." + home;
                Post(arrival, Book.Deliver(id + ".deliver", id, 3));
            }
            while (meal < meals.Length) Eat(meal++);
            next = -1;
            Retrying = false;
            Healthy = Healthy && Book.Held("original") == (Refund ? 0 : 6) &&
                Book.Escrow == Book.Held("original") && Book.Till(0) == 0 && Book.Stock(0) == 3 &&
                Book.Transit == 0 && Book.Reserved == 0 && Book.Lost == 0 && Book.Eaten + Book.Unmet == 6;
        }

        private void Eat(int index)
        {
            for (int home = 0; home < 2; ++home)
            {
                Post(meals[index], Book.Eat("meal." + home + "." + (index + 1), home, 1));
                var receipt = Book.Journal[Book.Journal.Count - 1];
                eaten[home] += receipt.Units;
                missed[home] += receipt.Shortfall;
            }
        }
    }
}
