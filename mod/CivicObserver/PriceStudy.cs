using System;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class PriceStudy
    {
        internal static readonly string[] Paths = { "priceClassic", "priceCurrent", "shortForm",
            "useLoan", "borrow", "useEight", "borrowEight" };
        internal static readonly int[] Wallets = { 7, 9, 15, 25 };
        private static readonly string[] prefixes = { "", "uses a loan and ", "borrows and ",
            "uses a loan of 8 and ", "borrows 8 and " };

        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || SequenceStudy.Includes(path); }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }

        internal static int Slot(int history, int step, int count)
        {
            return (19*history + 37*(history % 2 == 0 ? step : count-step)) % count;
        }

        private static string Action(DebtOffer o, int shop, int style)
        {
            int cost = o.Price[shop] - o.Discount;
            return prefixes[style-2] + "buys one meal for " + cost + ", leaving " +
                (o.Wallet + 8 - cost) + " cash. Stock " + o.Stock[shop];
        }

        // All real purchases retain an option to wait and the same 8 + 1 contract.
        // The short form keeps the original shared advance and repayment sentences.
        internal static FirmRequest Question(DebtOffer o, string policy, string path, int fee)
        {
            if (SequenceStudy.Includes(path)) return SequenceStudy.Offer(o, policy, path, fee);
            int style = Array.IndexOf(Paths, path);
            if (style < 0) throw new ArgumentException("Unknown loan description");
            var reference = FramingStudy.Question(o, policy, style == 0 ? 0 : style == 1 ? 15 : 13, fee, false);
            if (reference == null || style < 2) return reference;
            int n = o.Advance("eight", 0), s = o.Advance("eight", 1);
            const string wait = "declines the loan, keeps current cash and misses today's meal";
            if (n > 0 && s > 0)
                return new FirmRequest(o.Day, "loan", o.Home, o.Rotation, reference.Question, reference.State,
                    Action(o, 0, style), Action(o, 1, style), wait);
            return new FirmRequest(o.Day, "loan", o.Home, o.Rotation, reference.Question, reference.State,
                Action(o, n > 0 ? 0 : 1, style), wait);
        }

        // Diagnostic only. Prices and labels belong to the two physical shops;
        // local rotation changes their presentation without swapping their goods.
        internal static FirmRequest Compare(FirmRequest q, bool swap, int rotation, bool buy)
        {
            if (q.Labels.Length != 3) throw new ArgumentException("Expected both stores and wait");
            string facts = " For this choice both stores guarantee immediate delivery of the same ration, with no travel cost." +
                " Apart from any price difference, the two offers are identical.";
            if (buy) facts += " You have decided to buy one ration now. Choose the store.";
            return buy ? new FirmRequest(q.Day, "loan", q.Actor, rotation, swap ? Query.SwapBuy : Query.BuyHere,
                    q.State + facts, q.Option(0), q.Option(1)) :
                new FirmRequest(q.Day, "loan", q.Actor, rotation, q.Question,
                    q.State + facts, q.Option(0), q.Option(1), q.Option(2));
        }

        internal static int Price(int slot, int shop)
        {
            int pair = (slot % 12) / 4;
            return pair == 2 || shop == pair ? 6 : 8;
        }

        internal static FirmRequest Cash(int wallet, int day, int missed, bool balance, int slot)
        {
            bool swap = (slot / 2) % 2 == 1;
            string state = "Your household needs one meal today. You have " + wallet +
                " credits, no food and no further income for " + (9-day) +
                " days including today. Prior missed meals " + missed + ". Use only cash. No credit or fees.";
            Func<int,string> action = price => "buys one meal for " + price +
                (balance ? ", leaving " + (wallet-price) + " cash" : "") + ". Stock 1";
            var q = new FirmRequest(day, "shop", 0, slot % 2, swap ? Query.SwappedStores : Query.BothStores,
                state, action(Price(slot, 0)), action(Price(slot, 1)), "keeps current cash and misses today's meal");
            return Compare(q, swap, slot % 2, slot >= 12);
        }

        internal static FirmRequest RelabelSingle(FirmRequest q)
        {
            if (q.Question != Query.NorthOnly && q.Question != Query.SouthOnly)
                throw new ArgumentException("Expected one stocked store");
            // q already has the alternate label. Preserve the original question key.
            return new FirmRequest(q.Day, q.Stage, q.Actor, q.Rotation,
                q.Question == Query.NorthOnly ? Query.SouthAsNorth : Query.NorthAsSouth,
                q.State, q.Option(0), q.Option(1));
        }
    }
}
