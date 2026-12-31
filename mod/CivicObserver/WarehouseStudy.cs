using System;
using System.Collections.Generic;
using System.Linq;

namespace CivicObserver
{
    internal static class WarehouseStudy
    {
        internal static readonly string[] Paths = { "retain", "limited", "work", "owner", "shared" };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || MarginsStudy.Includes(path); }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }
    }

    // This account records the extra flows. FoodLedger holds the actual balances.
    internal sealed class WarehouseBook
    {
        internal const int Supplier = 3, Reserve = 8, Wage = 16, Batch = 8;
        internal readonly int Outside;
        internal int Opening, Slots, Hires, Dividends;
        internal int Payroll { get { return Hires * Wage; } }
        internal int UnitsPerShift = Batch;
        internal int Output { get { return Hires * UnitsPerShift; } }
        internal WarehouseBook(ElectionTerm term)
        {
            Outside = term.Term == 1 ? 28 : MarginsStudy.Includes(term.Path) ? 0 : term.Path == "retain" ? 32 : 16;
        }

        // Gross receipts are not automatically distributable. Cap payments by
        // both the last term's trade and the cash still free after this payroll.
        internal static int Distribution(int receipts, int opening, int hires)
        {
            int surplus = Math.Min(receipts, opening - Reserve) - hires * (Wage + Batch);
            return Math.Max(0, surplus) / 8 * 4;
        }
    }

    internal sealed partial class FirmMarket
    {
        internal readonly WarehouseBook Plant;
        internal int WholesaleSales { get { return Trade == null ? Cost * History.Sum(day => day.Arrivals) : Trade.Revenue; } }

        private IEnumerable<FirmRequest> Produce()
        {
            Plant.Opening = Book.Till(Dock) - InvoiceCash;
            if (Mill != null)
            {
                foreach (var q in PlanBatches()) yield return q;
                Plant.UnitsPerShift = Mill.Yield;
            }
            else
            {
                if (TermNumber == 1 || Election.Path == "retain" || Election.Path == "limited") yield break;
                int free = Math.Max(0, Plant.Opening - WarehouseBook.Reserve);
                Plant.Slots = Math.Min(2, free / (WarehouseBook.Wage + WarehouseBook.Batch));
            }
            for (int j = 0; j < 4 && Plant.Hires < Plant.Slots; j++)
            {
                int h = (TermNumber - 1 + priorityOffset + j) % 4;
                var worker = Work.Workers[h];
                if (worker.Wage != 0) continue;
                var job = new FirmRequest(0, "dock", h, rotation, LocalModel.Question.WageFinal,
                    "You are the only earner in home " + (h+1) + ". No shop job this term. Cash " +
                    Book.Cash(h) + ", debt due " + Book.Owed(h) + ". Last term you ate " +
                    previousTerm.Served(h) + " meals. You need eight meals at 4 to 8 each. " +
                    "The warehouse offers 16 now to process " + (Plant.UnitsPerShift == 8 ? "eight" : "sixteen") +
                    " food units. No further jobs this term.",
                    "takes the shift and earns 16", "declines the shift and keeps the time unpaid");
                yield return job;
                if (job.Pick != "accept") continue;
                if (Mill == null) Post(Book.BuyInputs("inputs." + h, Dock, WarehouseBook.Supplier, WarehouseBook.Batch));
                Post(Book.PayWage("wage." + h, Dock, h, WarehouseBook.Wage));
                if (Mill != null) ProcessShift(h);
                worker.Employer = "dock";
                worker.Wage = WarehouseBook.Wage;
                Plant.Hires++;
            }

            bool shared = Election.Path == "shared";
            if (!shared && Election.Path != "owner") yield break;
            Plant.Dividends = WarehouseBook.Distribution(previousTerm.WholesaleSales, Plant.Opening, Plant.Hires);
            if (Plant.Dividends == 0) yield break;
            for (int h = shared ? 0 : 3; h < 4; h++)
                Post(Book.PayDividend("share." + h, Dock, h, shared ? Plant.Dividends / 4 : Plant.Dividends));
        }

        private void CheckWarehouse()
        {
            if (Mill != null) { CloseMill(); return; }
            var old = previousTerm == null ? null : previousTerm.Book;
            int supplier = old == null ? 0 : old.Till(WarehouseBook.Supplier);
            if (Plant.Hires > Plant.Slots || Book.Inputs != Plant.Output ||
                Book.Till(WarehouseBook.Supplier) != supplier + Book.Inputs ||
                Book.Till(Dock) != Plant.Opening + WholesaleSales - Book.Inputs - Plant.Payroll - Plant.Dividends ||
                Book.Stock(Dock) != (old == null ? 0 : old.Stock(Dock)) + Plant.Outside + Plant.Output - History.Sum(d => d.Arrivals) ||
                Work.Workers.Count(w => w.Employer == "dock") != Plant.Hires ||
                Work.Workers.Sum(w => w.Wage) != Work.Payroll + Plant.Payroll ||
                Enumerable.Range(0, 4).Sum(h => Book.Dividend(h)) != Plant.Dividends)
                throw new InvalidOperationException("Warehouse settlement mismatch");
        }
    }
}
