using System;
using System.Linq;

namespace CivicObserver
{
    internal static class WholesaleChecks
    {
        private static string Script(FirmRequest q, FirmMarket m, bool block)
        {
            switch (q.Stage)
            {
                case "prior": case "after": return "none";
                case "quote": return "seven";
                case "bid":
                    if (!m.Trade.CanCounter) return block || q.Actor == 1 ? "reject" : "accept";
                    return block || q.Actor == 0 ? "counter" : "accept";
                case "answer": return block ? "decline" : "match";
                case "staff": return "one";
                case "offer": return "low";
                case "reply": case "dock": return "accept";
                case "plan": return "one";
                case "price": return "four";
                case "forecast": return "two";
                case "order": return "regular";
                case "shop": case "retry": case "loan": return q.Labels.Contains("north") ? "north" : "south";
                default: throw new InvalidOperationException("Unexpected stage " + q.Stage);
            }
        }

        private static FirmBatch Play(bool block, bool interrupt)
        {
            var b = WholesaleStudy.Create(1);
            while (!b.Done)
            {
                if (interrupt && b.Current.Stage == "answer") return b;
                b.Apply(new ModelAnswer { Selection = Script(b.Current, b.Markets[b.Arm], block) });
            }
            if (interrupt || b.Failure != null) throw new InvalidOperationException("Wholesale rehearsal failed");
            return b;
        }

        internal static void Run(Action<bool, string> check)
        {
            var b = Play(false, false);
            check(b.Uses[10].Where(q => q.Stage == "bid").All(q =>
                    q.Prompt.Contains("automatically requests an opening refill up to two") &&
                    q.Prompt.Contains("pay for all deliveries including this refill")) &&
                b.Uses[12].Single(q => q.Stage == "quote").Prompt.Contains("32 credits for eight inputs"),
                "the buyer sees mandatory refill exposure and the seller sees the input bill in credits");
            check(b.Arm == 26 && Enumerable.Range(3, 5).All(k =>
                b.Uses[k].Select(q => q.Call).SequenceEqual(b.Uses[2].Select(q => q.Call))) &&
                b.Uses.Skip(8).SelectMany(u => u).Select(q => q.Call).Distinct().Count() ==
                b.Uses.Skip(8).Sum(u => u.Count), "share opening decisions only");
            for (int k = 2; k < b.Arm; k++)
            {
                var m = b.Markets[k];
                var shop = m.Trade.Shops;
                check(m.Book.Audit() && m.History.Count == 8 && m.Trade.Revenue == m.Mill.FreeRevenue + m.Mill.LocalRevenue &&
                    Enumerable.Range(0, 2).All(i => shop[i].Rate * shop[i].Delivered == shop[i].Paid &&
                        shop[i].Delivered == m.History.Sum(day => day.Shops[i].Received) &&
                        shop[i].Delivered <= shop[i].Requested) &&
                    m.History.All(d => d.Shops.Sum(s => s.Cash) + d.Homes.Sum(h => h.Cash) +
                        d.Wholesale + d.Bank + d.Treasury + m.Book.Till(3) == 376),
                    "every paid load has a rate and units, all accounts balance");
            }
            var fixedPrice = b.Markets[8];
            var quoted = b.Markets[9];
            var talked = b.Markets[10];
            var rates = talked.Trade.Shops;
            check(fixedPrice.Trade.Revenue == 24 && fixedPrice.Mill.Margin2 == -16 &&
                !b.Uses[8].Any(q => q.Stage == "quote" || q.Stage == "bid") &&
                b.Markets[11].Mill.Failed && b.Markets[11].Book.Till(2) == 52,
                "fixed pricing, fee and stress failure match manual control");
            check(quoted.Trade.Shops[0].Rate == 7 && quoted.Trade.Shops[1].Rate == 0 &&
                quoted.Trade.Shops[1].Requested == 0 && quoted.Trade.Revenue == 56 &&
                !b.Uses[9].Any(q => q.Stage == "order" && q.Actor == 1) &&
                b.Uses[9].Any(q => q.Stage == "price" && q.Actor == 1 && q.Prompt.Contains("No wholesale contract")),
                "refusal blocks orders and opening refill, while price choices remain");
            check(b.Uses[10].Skip(4).Take(4).Select(q => q.Stage).SequenceEqual(new[] { "quote", "bid", "bid", "answer" }) &&
                rates[0].Rate == 6 && rates[1].Rate == 7 && rates.All(c => c.Delivered > 0 && c.Requested > c.Delivered) &&
                talked.Trade.Revenue == rates[0].Delivered * 6 + rates[1].Delivered * 7 &&
                talked.Mill.Margin2 == 2 * (talked.Trade.Revenue - 32) &&
                b.Uses[10].Any(q => q.Stage == "order" && q.Actor == 0 && q.Prompt.Contains("costs 6 credits")),
                "independent replies then seller counters, separate settlement prices, unfilled orders never charged");
            var unfilled = Play(true, false);
            var noDeal = unfilled.Markets[10];
            check(noDeal.Trade.Shops.All(c => c.Answer == "decline" && c.Rate == 0 && c.Paid == 0) &&
                noDeal.Book.Stock(2) == 8 && noDeal.Trade.Revenue == 0 && !noDeal.Mill.Failed &&
                noDeal.Mill.Stock2 == 48 && noDeal.Mill.Margin2 == -16,
                "declined counter leaves paid production unsold without phantom receipts");
            var interrupted = Play(false, true);
            var current = interrupted.Markets[interrupted.Arm];
            interrupted.Apply(new ModelAnswer { Selection = "accept" });
            interrupted.Apply(new ModelAnswer { Selection = "match" });
            check(interrupted.Failure != null && current.History.Count == 0 &&
                current.Book.Journal.Count == 0 && current.Trade.Revenue == 0,
                "invalid counter reply stops before any payroll, production or payment");
            var mix = new Processing();
            mix.Lots.Add(new Processing.Lot(1, -1, 1, 0));
            mix.Lots.Add(new Processing.Lot(2, 3, 8, 6));
            mix.Sell(1, 7);
            mix.Sell(1, 4);
            check(mix.FreeRevenue == 7 && mix.LocalRevenue == 4 && mix.Margin2 == 2 && mix.Stock2 == 42,
                "only the actual local sale price enters the margin at a FIFO boundary");
        }
    }
}
