using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class QualityStudy
    {
        internal static readonly string[] Paths = { "normal", "facts", "cycle", "blend" };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0; }
        internal static bool Fields(string path) { return path == "facts" || path == "blend"; }
        internal static bool Cycle(string path) { return path == "cycle" || path == "blend"; }
        internal static int Opening(int merchant)
        {
            if (merchant == 0) return 131;
            if (merchant == 1) return 136;
            if (merchant == WarehouseBook.Supplier) return 0;
            if (merchant == 2) return 21;
            throw new ArgumentOutOfRangeException("merchant");
        }

        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }

        internal static string Scores(ModelAnswer a, string[] menu)
        {
            return string.Join("/", Array.ConvertAll(menu, k => a.Scores[k].ToString("R", CultureInfo.InvariantCulture)));
        }

        // Every option occupies each position exactly once. Do not let a
        // partially completed cycle, failed call or late vote settle a contract.
        internal static ModelAnswer Score(FirmRequest request)
        {
            var timer = Stopwatch.StartNew();
            var labels = LocalModel.Options(request.Question);
            var parts = new ModelAnswer[labels.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int remaining = LocalModel.DeadlineMs - (int)timer.ElapsedMilliseconds;
                if (remaining <= 0) return Failure("Expired cycle");
                parts[i] = DecisionClient.Ask(request.Render(i), request.Question, i, remaining);
                if (parts[i] == null || parts[i].Failure != null)
                    return Failure(parts[i] == null ? "Missing ballot" : parts[i].Failure);
            }
            var answer = Combine(request.Question, parts);
            answer.ElapsedMs = timer.ElapsedMilliseconds;
            return answer.ElapsedMs >= LocalModel.DeadlineMs ? Failure("Expired cycle") : answer;
        }

        private static ModelAnswer Failure(string reason)
        {
            return new ModelAnswer { Failure = reason, Input = -1, Output = -1 };
        }

        internal static ModelAnswer Combine(Query q, ModelAnswer[] parts)
        {
            string[] labels = LocalModel.Options(q);
            if (parts == null || parts.Length != labels.Length) return Failure("Incomplete cycle");
            var totals = new decimal[labels.Length];
            int input = 0, output = 0;
            foreach (var a in parts)
            {
                if (a == null || a.Failure != null || !a.Scored || a.Scores == null ||
                    a.Scores.Count != labels.Length || !LocalModel.Permitted(q, a.Selection) ||
                    a.ElapsedMs < 0 || a.ElapsedMs >= LocalModel.DeadlineMs) return Failure("Invalid ballot");
                double sum = 0, best = 0;
                for (int i = 0; i < labels.Length; i++)
                {
                    double score;
                    if (!a.Scores.TryGetValue(labels[i], out score) || !(score >= 0 && score <= 1))
                        return Failure("Invalid probability");
                    totals[i] += decimal.Parse(score.ToString("R", CultureInfo.InvariantCulture),
                        NumberStyles.Float, CultureInfo.InvariantCulture);
                    sum += score;
                    best = Math.Max(best, score);
                }
                if (Math.Abs(sum - 1) > 0.0002 || a.Scores[a.Selection] != best) return Failure("Invalid scores");
                input = input < 0 || a.Input < 0 ? -1 : checked(input + a.Input);
                output = output < 0 || a.Output < 0 ? -1 : checked(output + a.Output);
            }
            var means = new Dictionary<string, double>();
            int winner = 0;
            for (int i = 0; i < labels.Length; i++)
            {
                means.Add(labels[i], (double)(totals[i] / parts.Length));
                if (totals[i] > totals[winner]) winner = i;
            }
            return new ModelAnswer { Scored = true, Scores = means, Selection = labels[winner],
                Samples = parts, Input = input, Output = output };
        }
    }

    // A decision can see its own completed history, never the other actor's
    // books or a future outcome. Probes replay this same immutable snapshot.
    internal sealed class QualityContext
    {
        internal readonly int Shop, Cash, Stock, Sold, Revenue;

        internal QualityContext(FirmMarket old, int shop)
        {
            if (old == null || old.History.Count != 8 || !old.Book.Audit() || old.Mill.Failed ||
                shop < 0 || shop > 2) throw new InvalidOperationException("No eligible opening");
            Shop = shop;
            Cash = old.Book.Till(shop);
            Stock = old.Book.Stock(shop);
            Sold = shop == 2 ? old.History.Sum(d => d.Arrivals) : old.Volume(shop);
            Revenue = shop == 2 ? old.WholesaleSales : old.History.Sum(d => d.Shops[shop].Revenue);
        }

        internal string Seller(int materials, bool fields, bool plain)
        {
            if (!fields) return FirmMarket.SellerState(materials, Stock, Cash, Sold, Revenue, false, plain);
            if (plain)
                return "Role = only warehouse. Goal = profit and continued trade. Cash = " + Cash +
                    ". Stock = " + Stock + ". Previous units shipped = " + Sold + ". Previous receipts = " + Revenue +
                    ". Shops = two. Retail prices = 4, 6, 8. Shift output = 8 rations. Labor per shift = 16 credits." +
                    " Eight inputs per shift = " + materials + " credits. Fee if producing = 8 once." +
                    " Further free supply = none. Payment = deliveries only.";
            return "Role = sole warehouse. Goal = profit and stay in business. Cash = " + Cash +
                ". Stock = " + Stock + ". Last term shipped = " + Sold + ". Last term revenue = " + Revenue +
                ". Shops = two. Retail prices = 4, 6, 8. Output per shift = 8 rations. Wages per shift = 16 credits." +
                " Cost of eight inputs per shift = " + materials + " credits. If producing = 8 extra once." +
                " New donated stock = none. Paid = delivered units only.";
        }

        internal FirmRequest Bid(int quote, int order, bool fields, bool plain = false, bool rename = false)
        {
            if (!fields) return FirmMarket.WholesaleBid(Shop, Cash, Stock, Sold, Revenue, quote,
                true, order, rename, false, plain);
            string name = Shop == 0 ? "north" : "south";
            string state = plain ?
                "Role = " + name + " shop. Goal = profit and liquidity. Cash = " + Cash +
                ". Stock = " + Stock + ". Previous sales volume = " + Sold + ". Previous receipts = " + Revenue +
                ". Customers = four homes, each up to one ration daily. Retail prices = 4, 6, 8." +
                " Only supplier asks = " + quote + " per delivered ration this term. Next = hiring." +
                " Contract = refill automatically after payroll towards two on the shelf if cash permits." +
                " Pay for = every delivery including refill. Later orders = optional. Supply and shipping = limited." :
                "Role = " + name + " retailer. Goal = profit without running out of cash. Cash = " + Cash +
                ". Stock = " + Stock + ". Last term sold = " + Sold + ". Last term revenue = " + Revenue +
                ". Demand = four homes, one ration each per day at most. Retail prices = 4, 6, 8." +
                " Sole warehouse quote = " + quote + " per unit delivered this term. Next = staffing." +
                " Contract = automatic refill to two after payroll, limited by cash." +
                " Payment = all deliveries including refill. Further orders = optional. Supply and capacity = limited.";
            return new FirmRequest(0, "bid", Shop, order, rename ? Query.RenamedCounter : Query.CounterQuote,
                state, "accepts the quote of " + quote, "offers " + (quote - 1) + " instead, risking no contract",
                "rejects the quote and receives no new stock");
        }
    }
}
