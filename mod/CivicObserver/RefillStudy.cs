using System;
using System.Collections.Generic;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class RefillStudy
    {
        internal static readonly string[] Paths = { "prose", "fields", "request", "costed", "choose", "budget" };
        internal static readonly string[] Clauses = { "role", "goal", "history", "demand", "supplier", "timing",
            "refill", "payment", "later", "capacity" };

        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || LiquidityStudy.Includes(path); }
        internal static bool Optional(string path) { return path == "choose" || path == "budget" || LiquidityStudy.Includes(path); }
        internal static bool Priced(string path) { return path == "costed" || path == "budget"; }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }
        internal static int Opening(int merchant)
        {
            switch (merchant)
            {
                case 0: return 137;
                case 1: return 121;
                case 2: return 30;
                case 3: return 0;
                default: throw new ArgumentOutOfRangeException("merchant");
            }
        }

        internal static int Units(int cash, int stock, int rate)
        {
            if (cash < 0 || stock < 0 || rate < 0) throw new ArgumentOutOfRangeException();
            return rate == 0 ? 0 : Math.Min(cash / rate, Math.Max(0, 2 - stock));
        }

        internal static int Ceiling(int cash, int stock, int rate)
        {
            return Units(cash, stock, rate) * rate;
        }

        // The two complete field strings reproduce the earlier Quality prompts.
        // A diagnostic can exchange exactly one clause in either direction.
        internal static FirmRequest Bid(QualityContext old, int ask, int rotation, string path,
            bool plain = false, bool rename = false, bool identity = false, int change = -1,
            int spendable = -1, bool liquid = false, string note = null)
        {
            if (!Includes(path) || (ask != 3 && ask != 5 && ask != 7) || old.Shop == 2 ||
                change < -1 || change >= Clauses.Length || (change >= 0 && path != "fields"))
                throw new ArgumentException("Invalid refill bid");
            int cash = spendable < 0 ? old.Cash : spendable;
            int shop = identity ? 1-old.Shop : old.Shop;
            if (path == "prose")
                return FirmMarket.WholesaleBid(shop, cash, old.Stock, old.Sold, old.Revenue,
                    ask, true, rotation, rename, false, plain);
            string name = shop == 0 ? "north" : "south";
            Func<int, bool> alt = i => plain != (change == i);
            string contract;
            if (path == "fields")
                contract = alt(6) ? " Contract = refill automatically after payroll towards two on the shelf if cash permits." :
                    " Contract = automatic refill to two after payroll, limited by cash.";
            else if (Optional(path))
                contract = plain ? " Contract = after paying wages, choose any opening refill from zero up to two on the shelf if cash permits. Delivery is not guaranteed." :
                    " Contract = choose an opening request after payroll, from zero up to two on the shelf, limited by cash. Delivery is not guaranteed.";
            else
                contract = plain ? " Contract = after paying wages, automatically request an opening refill towards two on the shelf if cash permits. Delivery is not guaranteed." :
                    " Contract = automatic opening request up to two on the shelf after payroll, limited by cash. Delivery is not guaranteed.";
            string state = "Role = " + name + (alt(0) ? " shop." : " retailer.") +
                (liquid || alt(1) ? " Goal = profit and liquidity." : " Goal = profit without running out of cash.") +
                " Cash = " + cash + ". Stock = " + old.Stock +
                (alt(2) ? ". Previous sales volume = " + old.Sold + ". Previous receipts = " :
                    ". Last term sold = " + old.Sold + ". Last term revenue = ") + old.Revenue +
                (alt(3) ? ". Customers = four homes, each up to one ration daily." :
                    ". Demand = four homes, one ration each per day at most.") +
                " Retail prices = 4, 6, 8." +
                (alt(4) ? " Only supplier asks = " + ask + " per delivered ration this term." :
                    " Sole warehouse quote = " + ask + " per unit delivered this term.") +
                (alt(5) ? " Next = hiring." : " Next = staffing.") + contract +
                (alt(7) ? " Pay for = every delivery including refill." : " Payment = all deliveries including refill.") +
                (alt(8) ? " Later orders = optional." : " Further orders = optional.") +
                (alt(9) ? " Supply and shipping = limited." : " Supply and capacity = limited.");
            if (Priced(path))
            {
                int full = Ceiling(cash, old.Stock, ask), lower = Ceiling(cash, old.Stock, ask-1);
                state += plain ? " Before wages, the opening refill alone can cost at most " + full +
                    " credits at the ask, " + lower + " if the counter is matched, zero without a deal." :
                    " Opening refill only, maximum credits before payroll = " + full +
                    " at the ask, " + lower + " at a matched counter, 0 without a contract.";
            }
            if (note != null) state += note;
            return new FirmRequest(0, "bid", old.Shop, rotation, rename ? Query.RenamedCounter : Query.CounterQuote,
                state, "accepts the quote of " + ask, "offers " + (ask - 1) + " instead, risking no contract",
                "rejects the quote and receives no new stock");
        }
    }

    internal sealed class OpeningOrder
    {
        internal int Cash, Stock, Ask, Rate, Postpay, Limit, Requested;
        internal string Choice = "none";
        internal int AcceptMax { get { return RefillStudy.Ceiling(Cash, Stock, Ask); } }
        internal int CounterMax { get { return RefillStudy.Ceiling(Cash, Stock, Math.Max(0, Ask - 1)); } }
    }

    internal sealed partial class FirmMarket
    {
        internal OpeningOrder[] Refills { get; private set; }

        private IEnumerable<FirmRequest> OpeningOrders()
        {
            Refills = new OpeningOrder[2];
            // Both buyers commit without observing the other opening request,
            // today's stock allocation, or subsequent retail prices.
            for (int i = 0; i < 2; i++)
            {
                var c = Trade.Shops[i];
                var r = new OpeningOrder { Postpay = Book.Till(i), Stock = Book.Stock(i),
                    Cash = Book.Till(i) + Work.Firms[i].Payroll, Ask = c.Quote, Rate = c.Rate };
                Refills[i] = r;
                if (Invoices != null && i == 0) r.Cash += Invoices.Early;
                int expected = Invoices != null && i == 0 ? Invoices.Available :
                    previousTerm == null ? RefillStudy.Opening(i) : previousTerm.Book.Till(i);
                if (r.Cash != expected)
                    throw new InvalidOperationException("Refill before payroll");
                r.Limit = TermNumber == 1 ? 0 : RefillStudy.Units(r.Postpay, r.Stock, r.Rate);
                if (r.Limit == 0) continue;
                if (!RefillStudy.Optional(Election.Path))
                {
                    r.Choice = "auto";
                    r.Requested = r.Limit;
                    continue;
                }
                var old = new QualityContext(previousTerm, i);
                string state = "Manage " + ShopId(i) + " retailer. Choose today's opening order. " +
                    "After payroll you have " + r.Postpay + " credits and " + r.Stock + " rations. Last term you sold " +
                    old.Sold + " for " + old.Revenue + ". Four homes buy at most one ration per day each at 4, 6 or 8. " +
                    "Your rate is " + r.Rate + " per delivered unit, intake limit " + Work.Firms[i].Capacity +
                    ". Stock and delivery are limited. Pay only on receipt. Later orders arrive no earlier than tomorrow. " +
                    "Seek profit without exhausting cash." + BillNote(i);
                const string zero = "orders nothing now";
                string one = "requests one ration for at most " + r.Rate + " credits";
                var order = r.Limit == 1 ?
                    new FirmRequest(1, "opening", i, rotation, Query.RefillOne, state, zero, one) :
                    new FirmRequest(1, "opening", i, rotation, Query.RefillTwo, state, zero, one,
                        "requests two rations for at most " + 2*r.Rate + " credits");
                yield return order;
                r.Choice = order.Pick;
                r.Requested = r.Choice == "two" ? 2 : r.Choice == "one" ? 1 : 0;
            }
        }

        private void CheckOpening(FirmDay day)
        {
            for (int i = 0; i < 2; i++)
            {
                var r = Refills[i];
                int received = day.Shops[i].Received;
                int paid = received * r.Rate;
                int limit = r.Rate == r.Ask ? r.AcceptMax : r.CounterMax;
                if (r.Requested > r.Limit || received > r.Requested || paid > limit ||
                    paid > r.Postpay || r.Postpay - Book.Till(i) != paid ||
                    r.Stock + received != Book.Stock(i) || (r.Rate == 0 && r.Requested != 0))
                    throw new InvalidOperationException("Opening quantity, exposure or payment mismatch");
            }
        }
    }
}
