using System;
using System.Collections.Generic;
using System.Linq;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class WholesaleStudy
    {
        internal static readonly string[] Paths = { "fixed", "quote", "talk", "cost", "list", "deal" };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || ReliabilityStudy.Includes(path) || QualityStudy.Includes(path) || RefillStudy.Includes(path); }
        internal static bool Stress(string path) { return path == "cost" || path == "list" || path == "deal"; }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }
    }

    // A quote grants no claim on stock or cash. A shop may accept a rate
    // and subsequently order nothing, or be rationed at the shared dock.
    internal sealed class WholesaleBook
    {
        internal sealed class Contract
        {
            internal int Quote, Rate, Requested, Delivered, Paid;
            internal string Bid, Proposal = "-", Answer = "-";
        }
        internal readonly Contract[] Shops = { new Contract(), new Contract() };
        internal readonly bool Fixed, CanCounter;
        internal int Revenue { get { return Shops[0].Paid + Shops[1].Paid; } }

        internal WholesaleBook(ElectionTerm e)
        {
            Fixed = e.Term == 1 || e.Path == "fixed" || e.Path == "cost";
            CanCounter = e.Path == "talk" || e.Path == "deal" || ReliabilityStudy.Includes(e.Path) || QualityStudy.Includes(e.Path) || RefillStudy.Includes(e.Path);
            foreach (var c in Shops)
            {
                c.Bid = Fixed ? "fixed" : "closed";
                c.Quote = c.Rate = Fixed ? 3 : 0;
            }
        }

        internal void Deliver(int shop, Processing mill)
        {
            var c = Shops[shop];
            if (c.Rate <= 0 || c.Delivered >= c.Requested)
                throw new InvalidOperationException("No authorized order");
            mill.Sell(1, c.Rate);
            c.Delivered++;
            c.Paid += c.Rate;
        }
    }

    internal sealed partial class FirmMarket
    {
        internal readonly WholesaleBook Trade;
        private bool Floating { get { return Trade != null && !Trade.Fixed; } }
        private int WholesaleRate(int i) { return Trade == null ? Cost : Trade.Shops[i].Rate; }

        private string ShopTerms(int i, string fixedMessage)
        {
            if (!Floating) return fixedMessage;
            return WholesaleRate(i) > 0 ? " Wholesale contract " + WholesaleRate(i) + " per delivered unit." :
                " No wholesale contract this term. Only existing stock can be sold.";
        }

        private string DockTerms()
        {
            if (!Floating) return " Shops pay 3 per unit delivered. ";
            string rates = " Agreed unit prices, north " + WholesaleRate(0) + ", south " + WholesaleRate(1);
            return rates + ". Zero means no contract. Orders are not guaranteed. ";
        }

        internal static FirmRequest WholesaleBid(int i, int cash, int stock, int sold, int revenue,
            int quote, bool counter, int rotation, bool rename = false, bool original = false, bool plain = false)
        {
            string state = "Manage " + ShopId(i) + " retail shop. Seek profit, avoid running out of cash. " +
                "Four homes can each buy one ration daily at 4, 6 or 8. Cash " + cash +
                ", stock " + stock + ". Last term sold " + sold +
                " for " + revenue + ". Sole warehouse asks " +
                quote + " per delivered ration this term. " +
                (original ? "You choose staffing and orders later. No minimum order. No fee for unused supply. No other supplier." :
                "You choose staffing next. " +
                "A contract automatically requests an opening refill up to two units on the shelf after payroll, " +
                "limited by cash. You pay for all deliveries including this refill. Later orders are optional. " +
                "Supply and delivery capacity are limited. No other supplier.");
            if (plain)
                state = "Seek profit and stay liquid at the " + ShopId(i) + " shop. Your stock is " + stock +
                    " and your cash is " + cash + ". In the last term " + sold + " units sold for " + revenue +
                    ". Four homes may buy one unit each per day at 4, 6 or 8. The only warehouse asks " + quote +
                    " per ration delivered this term. Next you set staffing. A contract triggers an automatic " +
                    "post-payroll request to bring stock up to two if cash permits. Every delivery costs money, " +
                    "including the refill. Further orders are optional. Stock and shipping capacity are limited.";
            string yes = "accepts the quote of " + quote;
            const string no = "rejects the quote and receives no new stock";
            return counter ?
                new FirmRequest(0, "bid", i, rotation, rename ? Query.RenamedCounter : Query.CounterQuote, state, yes,
                    "offers " + (quote - 1) + " instead, risking no contract", no) :
                new FirmRequest(0, "bid", i, rotation, rename ? Query.RenamedTake : Query.TakeQuote, state, yes, no);
        }

        internal static string SellerState(int materials, int stock, int cash, int sold, int revenue,
            bool original, bool plain = false)
        {
            if (plain)
                return "You are the only warehouse. Stay in business and earn profit. Your stock is " + stock +
                    " and your cash is " + cash + ". Last term " + sold + " units shipped for " + revenue +
                    ". Two shops may sell at 4, 6 or 8. Each shift yields eight units, costing 16 credits for labor and " +
                    materials + " credits for eight inputs. Producing also costs 8 once per term. " +
                    "No more free rations. Payment is only for delivered units.";
            return "Run the sole warehouse. Earn profit and keep trading. " +
                "Two shops can sell at 4, 6 or 8. A shift makes 8 rations for 16 " +
                (original ? "wages and " + materials + " inputs" :
                    "credits in wages and " + materials + " credits for eight inputs") +
                ", plus 8 once if producing. Stock " + stock +
                ", cash " + cash + ". Last term you shipped " + sold + " and collected " + revenue +
                ". No more free supply. Only actual deliveries pay.";
        }

        internal static FirmRequest AskPrice(string seller, bool counter, int rotation, bool rename = false)
        {
            return new FirmRequest(0, "quote", Dock, rotation,
                rename ? Query.RenamedQuote : Query.WholesaleQuote,
                seller + " Quote one price to both shops for this eight-day term. Shops can reject." +
                (counter ? " Each can also counter one lower." : ""),
                "asks 3 per unit", "asks 5 per unit", "asks 7 per unit");
        }

        internal static FirmRequest AnswerBid(string seller, int i, int quote, int rotation, bool rename = false)
        {
            return new FirmRequest(0, "answer", i, rotation,
                rename ? Query.RenamedAnswer : Query.CounterAnswer,
                seller + " Your quote was " + quote + ". The " + ShopId(i) + " shop offers " + (quote - 1) +
                " instead. There is no guaranteed quantity and no second round.",
                "accepts " + (quote - 1) + " per unit", "declines and ships nothing to this shop");
        }

        private IEnumerable<FirmRequest> AgreeRates()
        {
            if (Trade.Fixed || previousTerm.Mill.Failed) yield break;
            int materials = WholesaleStudy.Stress(Election.Path) ? 32 : 8;
            bool fields = QualityStudy.Fields(Election.Path);
            bool cycle = QualityStudy.Cycle(Election.Path);
            string seller = fields ? new QualityContext(previousTerm, Dock).Seller(materials, true, false) :
                SellerState(materials, Book.Stock(Dock), Book.Till(Dock),
                previousTerm.History.Sum(d => d.Arrivals), previousTerm.WholesaleSales,
                ReliabilityStudy.OldSeller(Election.Path));
            var ask = AskPrice(seller, Trade.CanCounter, rotation);
            ask.Balanced = cycle;
            yield return ask;
            int quote = ask.Pick == "three" ? 3 : ask.Pick == "five" ? 5 : 7;
            // Capture both replies without giving either shop its rival's answer.
            for (int i = 0; i < 2; i++)
            {
                var c = Trade.Shops[i];
                c.Quote = quote;
                var bid = Invoices != null && i == 0 && TermNumber == 2 ?
                    LiquidityStudy.Bid(new QualityContext(previousTerm, i), Invoices.Available, Invoices.Face,
                        Election.Path.EndsWith("2", StringComparison.Ordinal), quote, rotation) :
                    Invoices != null ? RefillStudy.Bid(new QualityContext(previousTerm, i), quote, rotation,
                        "budget", spendable: Book.Till(i)) :
                    RefillStudy.Includes(Election.Path) ?
                    RefillStudy.Bid(new QualityContext(previousTerm, i), quote, rotation, Election.Path) :
                    fields ? new QualityContext(previousTerm, i).Bid(quote, rotation, true) :
                    WholesaleBid(i, Book.Till(i), Book.Stock(i), previousTerm.Volume(i),
                    previousTerm.History.Sum(d => d.Shops[i].Revenue), quote, Trade.CanCounter, rotation,
                    false, ReliabilityStudy.OldBuyer(Election.Path));
                bid.Balanced = cycle;
                yield return bid;
                c.Bid = bid.Pick;
                if (c.Bid == "accept") c.Rate = quote;
            }
            for (int i = 0; i < 2; i++)
            {
                var c = Trade.Shops[i];
                if (c.Bid != "counter") continue;
                var answer = AnswerBid(seller, i, quote, rotation);
                answer.Balanced = cycle;
                yield return answer;
                c.Proposal = answer.Pick;
                c.Answer = ReliabilityStudy.Applied(Election.Path, TermNumber, c.Proposal);
                if (c.Answer == "match") c.Rate = quote - 1;
            }
        }

        private void CheckContracts()
        {
            for (int i = 0; i < 2; i++)
            {
                var c = Trade.Shops[i];
                int opening = previousTerm != null ? previousTerm.Book.Till(i) :
                    RefillStudy.Includes(Election.Path) ? RefillStudy.Opening(i) :
                    QualityStudy.Includes(Election.Path) ? QualityStudy.Opening(i) : 144;
                if (i == 0 && Invoices != null) opening = Invoices.Available + Book.Unlocked - NorthPayments;
                int revenue = History.Sum(d => d.Shops[i].Revenue);
                if (c.Delivered > c.Requested || c.Delivered != History.Sum(d => d.Shops[i].Received) ||
                    (c.Rate == 0 && c.Requested != 0) || c.Paid != c.Rate * c.Delivered ||
                    Book.Till(i) != opening - Work.Firms[i].Payroll - c.Paid + revenue)
                    throw new InvalidOperationException("Retail receipts or contract mismatch");
            }
            if (Trade.Revenue != Mill.FreeRevenue + Mill.LocalRevenue)
                throw new InvalidOperationException("Missing wholesale payment");
        }
    }
}
