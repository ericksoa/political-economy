using System;
using System.Collections.Generic;
using System.Linq;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class FirmChecks
    {
        private static FirmMarket Play(Action<bool, string> check, bool shock, int rotation,
            Func<FirmRequest, string> pick, List<FirmRequest> trace = null)
        {
            var market = new FirmMarket(shock, rotation);
            foreach (var r in market.Run())
            {
                if (trace != null) trace.Add(r);
                r.Pick = pick(r);
                check(r.Rotation == rotation && LocalModel.Permitted(r.Question, r.Pick),
                    "script must select an offered action on day " + r.Day + " at " + r.Stage);
            }
            Reconcile(check, market);
            return market;
        }

        private static void Reconcile(Action<bool, string> check, FirmMarket market)
        {
            int[] cash = { 32, 40, 48, 56 };
            int delivered = 0, meals = 0;
            FirmDay last = null;
            foreach (var day in market.History)
            {
                int requested = last == null ? 0 : last.Shops.Sum(s => s.Ordered);
                delivered += day.Arrivals;
                meals += day.Sales;
                check(day.Arrivals == Math.Min(day.Cap, requested) && day.Warehouse == 28 - delivered &&
                    day.Wholesale == 3 * delivered && meals + day.Warehouse + day.Shops.Sum(s => s.Stock) == 32,
                    "only yesterday's orders draw warehouse stock and wholesale credits on day " + day.Day);
                for (int i = 0; i < 2; i++)
                {
                    var s = day.Shops[i];
                    var prior = last == null ? null : last.Shops[i];
                    string store = i == 0 ? "north" : "south";
                    check(s.Opening == (prior == null ? 2 : prior.Stock) &&
                        s.Received <= (prior == null ? 0 : prior.Ordered) && s.Stock == s.Opening + s.Received - s.Sold &&
                        s.Wanted == day.Homes.Count(h => h.First == store) && s.Sold == day.Homes.Count(h => h.Seller == store) &&
                        s.Revenue == s.Sold * s.Price && s.Cash == (prior == null ? 12 : prior.Cash) + s.Revenue - 3 * s.Received &&
                        s.Ordered <= 4 && s.Ordered + s.Stock <= 6 && 3 * s.Ordered <= s.Cash,
                        store + " demand, receipts, till and feasible orders on day " + day.Day);
                }
                for (int i = 0; i < cash.Length; i++)
                {
                    var h = day.Homes[i];
                    int price = h.Seller == "none" ? 0 : day.Shops[h.Seller == "north" ? 0 : 1].Price;
                    cash[i] -= price;
                    check(h.Spent == price && h.Ate == (price == 0 ? 0 : 1) && h.Cash == cash[i] && h.Cash >= 0,
                        "one payment per meal for household " + i + " on day " + day.Day);
                }
                last = day;
            }
            var b = market.Book;
            check(market.History.Count == 8 && b.Audit() && b.OrderCount == meals && b.Eaten == meals &&
                b.Unmet == 32 - meals && b.Available == 32 - meals && b.Reserved == 0 && b.Transit == 0 &&
                b.Escrow == 0 && b.SellerCash + cash.Sum() == 200, "all eight days reconcile to the ledger");
        }

        private static string Buy(FirmRequest r)
        {
            if (r.Stage == "price") return "four";
            if (r.Stage == "forecast") return "two";
            if (r.Stage == "order") return "regular";
            return r.Question == Query.SouthOnly ? "south" : "north";
        }

        private static void Competition(Action<bool, string> check, int rotation)
        {
            var before = new List<FirmRequest>();
            var after = new List<FirmRequest>();
            var normal = Play(check, false, rotation, Buy, before);
            var shock = Play(check, true, rotation, Buy, after);
            check(before.Where(r => r.Day < 4).Select(r => r.Key).SequenceEqual(
                after.Where(r => r.Day < 4).Select(r => r.Key)), "no advance warning of a dock restriction");
            string[] first = { "four posts 4", "six posts 6", "eight posts 8" };
            check(before[0].Prompt.Contains("Choose one action. " + first[rotation]) &&
                before.Where(r => r.Day == 1 && r.Stage == "shop").All(r => r.Question == Query.BothStores &&
                    r.Prompt.Contains("north buys one ration at 4 credits with 2 on hand") &&
                    r.Prompt.Contains("south buys one ration at 4 credits with 2 on hand")),
                "rotation preserves terms and every shopper sees both opening stocks");
            foreach (var day in normal.History)
            {
                for (int k = 0; k < 4; k++)
                {
                    var h = day.Homes[(day.Day - 1 + k) % 4];
                    check(h.First == "north" && h.Retry == (k < 2 ? "-" : "south") &&
                        h.Seller == (k < 2 ? "north" : "south"), "rotate first claim each day before retries");
                }
            }
            check(shock.History.Select(d => d.Sales).SequenceEqual(new[] { 4, 4, 4, 1, 1, 4, 4, 4 }) &&
                shock.History[3].Homes[3].Seller == "north" && shock.History[4].Homes[0].Seller == "south" &&
                shock.History[7].Warehouse == 6 && shock.History[7].Wholesale == 66,
                "one shipment on days four and five alternates stores and leaves six rations at the dock");
        }

        private static void Feedback(Action<bool, string> check)
        {
            var trace = new List<FirmRequest>();
            var m = Play(check, false, 1, r => {
                if (r.Stage == "price") return r.Actor == 1 ? "six" : r.Day == 1 ? "four" : "eight";
                if (r.Stage == "forecast") return r.Actor == 0 ? "three" : "one";
                if (r.Stage == "order") return "none";
                if (r.Stage == "retry") return "wait";
                return r.Day == 1 && r.Actor < 3 ? "north" : "south";
            }, trace);
            var retry = trace.Single(r => r.Stage == "retry");
            var loser = m.History[0].Homes[2];
            check(retry.Actor == 2 && retry.Question == Query.SouthOnly && retry.Prompt.Contains("6 credits with 1 on hand") &&
                loser.Retry == "wait" && loser.Spent == 0 && loser.Ate == 0 && loser.Cash == 48 &&
                m.History[0].Homes[3].Seller == "south", "even a later first choice clears before a retry can be declined");
            check(trace.First(r => r.Stage == "forecast").Prompt.Contains("your rival at 6. You had 3 first choices, sold 2") &&
                trace.First(r => r.Stage == "order").Prompt.Contains("Your demand forecast is 3") &&
                trace.First(r => r.Day == 2 && r.Stage == "price" && r.Actor == 1).Prompt.Contains(
                    "Your rival quoted 4. You expected demand of 1 for today. You ordered 0 and received 0"),
                "forecast sees sales and unmet demand, order sees forecast, prices see only past rival quotes");
            check(m.History[1].Homes[1].Seller == "south" && m.History[2].Homes.All(h => h.First == "empty") &&
                m.Book.Eaten == 4 && m.Book.Stock(2) == 28, "zero orders exhaust only initial stock");
        }

        internal static void Run(Action<bool, string> check)
        {
            Feedback(check);
            for (int rotation = 0; rotation < 3; rotation++) Competition(check, rotation);

            var trace = new List<FirmRequest>();
            var full = Play(check, false, 2, r => {
                if (r.Stage == "shop") return "wait";
                if (r.Stage == "order") return r.Question == Query.Restock ? "large" : "regular";
                return Buy(r);
            }, trace);
            check(full.History[0].Shops.All(s => s.Ordered == 4) && full.History[1].Shops.All(s => s.Ordered == 2) &&
                trace.Count(r => r.Question == Query.SmallRestock) == 2 && !trace.Any(r => r.Stage == "order" && r.Day > 2) &&
                full.History[7].Shops.All(s => s.Stock == 6 && s.Cash == 0) && full.Book.Unmet == 32,
                "declined meals leave stock on shelves and shrink then close the ordering menu");

            trace.Clear();
            var tight = Play(check, false, 0, r => r.Stage == "price" && (r.Day < 4 || r.Actor == 1) ?
                "eight" : Buy(r), trace);
            check(tight.History[3].Homes[0].Cash == 4 &&
                trace.Single(r => r.Day == 5 && r.Stage == "shop" && r.Actor == 0).Question == Query.NorthOnly &&
                tight.History[4].Homes[0].Cash == 0 && tight.History[5].Homes[0].First == "budget" &&
                !trace.Any(r => r.Day > 5 && r.Actor == 0 && (r.Stage == "shop" || r.Stage == "retry")),
                "offer only affordable stock, then skip decisions when cash runs out");

            for (int seed = 0; seed < 12; seed++)
            {
                var random = new Random(seed);
                Play(check, seed % 2 == 0, seed % 3, r => {
                    string[] options = LocalModel.Options(r.Question);
                    return options[random.Next(options.Length)];
                });
            }
        }
    }
}
