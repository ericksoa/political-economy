using System;
using System.Globalization;
using System.Text;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // A session contains 4 independent economic openings. Only the managers
    // in the memory condition see their own earlier completed trading books.
    internal static class LearningStudy
    {
        internal const int Cycles = 4, Policies = 5;
        private static readonly string[] names = { "reset", "memory", "par2", "par3", "joint" };

        internal static FirmBatch Create(int run)
        {
            if (run < 1 || run > 6) throw new ArgumentOutOfRangeException("run");
            var markets = new FirmMarket[Cycles * Policies];
            int rotation = run == 2 ? 1 : run == 3 ? 2 : 0;
            for (int i = 0; i < markets.Length; ++i)
            {
                string policy = names[i % Policies];
                int cycle = 1 + i / Policies;
                var prior = policy == "memory" && cycle > 1 ? markets[i - Policies] : null;
                markets[i] = new FirmMarket(cycle, policy, prior, rotation, run == 4 ? 2 : 0, run == 5);
            }
            return new FirmBatch(markets);
        }
    }

    internal sealed partial class FirmMarket
    {
        internal string Policy { get; private set; }
        internal readonly int Cycle;
        internal readonly string[] Memory = { "", "" };
        private readonly int priorityOffset;
        private readonly bool swap;
        private readonly FirmMarket priorCycle;
        private int Target { get { return Policy == "par3" ? 3 : Policy == "par2" || Policy == "joint" ? 2 : 0; } }

        internal FirmMarket(int cycle, string policy, FirmMarket prior, int menu, int offset, bool swapLabels, bool? deliveryCut = null)
            : this(deliveryCut ?? (cycle == LearningStudy.Cycles), menu)
        {
            Cycle = cycle;
            Policy = policy;
            priorCycle = prior;
            priorityOffset = offset;
            swap = swapLabels;
        }

        // The scoring endpoint accepts at most 512 input tokens including
        // the question. One shared legend keeps all prior observations.
        private string Recall(int shop)
        {
            return Memory[shop].Length == 0 ? "" :
                " Prior cycles. Columns: cycle, units sold, gross margin, first requests, ordered, received, " +
                "empty starts, empty closes without reorder before final day, then sales/days quoted at prices 4, 6, 8." +
                Memory[shop];
        }

        // The label experiment changes the two visible action names, never
        // their positions, prices, inventories or the owner of a payment.
        private string Physical(string label)
        {
            if (!swap) return label;
            return label == "north" ? "south" : label == "south" ? "north" : label;
        }

        private void LoadExperience()
        {
            if (priorCycle == null) return;
            if ((Policy != "memory" && !Fiscal) || priorCycle.Policy != "memory" || priorCycle.Cycle + 1 != Cycle ||
                priorCycle.History.Count != Days || !priorCycle.Book.Audit())
                throw new InvalidOperationException("Not a completed personal history");
            for (int s = 0; s < 2; ++s)
                Memory[s] = priorCycle.Memory[s] + priorCycle.Experience(s);
        }

        internal string Experience(int shop)
        {
            if (History.Count != Days) throw new InvalidOperationException("Cycle is still running");
            int sold = 0, revenue = 0, requests = 0, received = 0, empty = 0, wanted = 0, noOrder = 0;
            int[] days = new int[3], sales = new int[3];
            foreach (var day in History)
            {
                var s = day.Shops[shop];
                sold += s.Sold;
                wanted += s.Wanted;
                revenue += s.Revenue;
                received += s.Received;
                requests += s.Ordered;
                if (s.Opening + s.Received == 0) empty++;
                if (day.Day < Days && s.Stock == 0 && s.Ordered == 0) noOrder++;
                int level = (s.Price - 4) / 2;
                days[level]++;
                sales[level] += s.Sold;
            }
            var text = new StringBuilder();
            text.Append(" ").Append(Cycle).Append(",").Append(sold).Append(",").Append(revenue - 3 * sold)
                .Append(",").Append(wanted).Append(",").Append(requests).Append(",").Append(received)
                .Append(",").Append(empty).Append(",").Append(noOrder);
            for (int i = 0; i < days.Length; i++)
                text.Append(",").Append(sales[i]).Append("/").Append(days[i]);
            return text.Append(".").ToString();
        }

        private FirmRequest JointPrice(FirmDay day, FirmDay last)
        {
            string state = "Set a single price at two food shops for four households buying at most one ration a day. " +
                "Maximize combined profit and avoid unsold stock. Replacement cost is 3. ";
            for (int i = 0; i < 2; ++i)
            {
                state += "Store " + (i + 1) + " has " + Book.Stock(i) + " rations, " + Book.Till(i) +
                    " credits and received " + day.Shops[i].Received + " today. ";
                if (last == null) continue;
                var s = last.Shops[i];
                state += "Yesterday it charged " + s.Price + ", had " + s.Wanted + " first choices, sold " +
                    s.Sold + " and ordered " + s.Ordered + ". ";
            }
            return new FirmRequest(day.Day, "joint", 0, rotation, Query.FirmPrice, state.TrimEnd(),
                "posts 4 credits per ration", "posts 6 credits per ration", "posts 8 credits per ration");
        }

        // Volume shares are physical store shares, including in the shared-price treatment.
        internal int Volume(int index)
        {
            int total = 0;
            foreach (var day in History) total += day.Shops[index].Sold;
            return total;
        }

        internal string UnitPrice
        {
            get
            {
                int sales = 0, revenue = 0;
                foreach (var d in History) { sales += d.Sales; revenue += d.Revenue; }
                return sales == 0 ? "-" : (revenue / (double)sales).ToString("0.00", CultureInfo.InvariantCulture);
            }
        }

        internal string Concentration
        {
            get
            {
                int a = Volume(0), b = Volume(1);
                return a + b == 0 ? "-" : (10000.0 * (a * a + b * b) / ((a + b) * (a + b)))
                    .ToString("0", CultureInfo.InvariantCulture);
            }
        }
    }
}
