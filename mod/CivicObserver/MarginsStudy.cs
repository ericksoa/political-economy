using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class MarginsStudy
    {
        internal static readonly string[] Paths = { "auto", "plan", "dear", "press", "force", "shock" };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || WholesaleStudy.Includes(path); }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }
        internal static string Credits(int twice)
        {
            return (twice / 2m).ToString("0.#", CultureInfo.InvariantCulture);
        }
    }

    // FIFO at the wholesale handoff. Carry each remaining lot at its own
    // original cost. A sale is observable here even if the shop never resells.
    internal sealed class Processing
    {
        internal const int Fee = 8, PressPrice = 16;
        internal sealed class Lot
        {
            internal readonly int Born, Home, Units, UnitCost2;
            internal int Sold;
            internal int Left { get { return Units - Sold; } }
            internal Lot(int born, int home, int units, int unitCost2)
            {
                Born = born;
                Home = home;
                Units = units;
                UnitCost2 = unitCost2;
            }
        }

        internal readonly List<Lot> Lots = new List<Lot>();
        internal int Price, Capacity, Capex, PaidFee, FreeSold, LocalSold, Cogs2, LocalRevenue, FreeRevenue;
        internal bool Machine, Failed;
        internal int Yield { get { return Machine ? 16 : 8; } }
        internal int Stock2 { get { return Lots.Sum(l => l.UnitCost2 * l.Left); } }
        internal int Margin2 { get { return 2 * LocalRevenue - Cogs2 - 2 * PaidFee; } }
        internal int ShiftCost { get { return Price + WarehouseBook.Wage; } }

        internal void Open(int term, string path, Processing old)
        {
            if (term == 1)
            {
                Lots.Add(new Lot(1, -1, 28, 0));
                return;
            }
            Price = path == "dear" || path == "shock" || WholesaleStudy.Stress(path) ? 32 : 8;
            Failed = old.Failed;
            Machine = old.Machine;
            foreach (var l in old.Lots)
                if (l.Left > 0) Lots.Add(new Lot(l.Born, l.Home, l.Left, l.UnitCost2));
        }

        internal void Sell(int quantity, int unitPrice = 3)
        {
            if (unitPrice <= 0 || quantity < 0 || quantity > Lots.Sum(l => l.Left))
                throw new InvalidOperationException("Unbacked wholesale sale");
            foreach (var l in Lots)
            {
                int sold = Math.Min(quantity, l.Left);
                l.Sold += sold;
                if (l.Home < 0) { FreeSold += sold; FreeRevenue += sold * unitPrice; }
                else { LocalSold += sold; LocalRevenue += sold * unitPrice; }
                Cogs2 += sold * l.UnitCost2;
                quantity -= sold;
                if (quantity == 0) break;
            }
        }

        internal bool CanRestart(int cash) { return cash >= Fee + ShiftCost || Lots.Any(l => l.Left > 0); }
    }

    internal sealed partial class FirmMarket
    {
        internal readonly Processing Mill;

        private string ManagerState()
        {
            return "You manage a food warehouse. Aim to earn operating profit and stay solvent. " +
                "This term and " + (4 - TermNumber) + " more remain. Cash now " + Book.Till(Dock) +
                ", stock " + Book.Stock(Dock) + ". No more free supply." + DockTerms() +
                "Last term they bought " + previousTerm.History.Sum(d => d.Arrivals) +
                ". Prior local operating result " + MarginsStudy.Credits(previousTerm.Mill.Margin2) +
                ". Future orders uncertain. Pay 8 once if any shift runs, plus 16 in wages and " +
                Mill.Price + " for materials per shift. At most two shifts. " +
                "No borrowing. Empty stock and cash below " + (Processing.Fee + Mill.ShiftCost) +
                " at close shuts the firm permanently.";
        }

        private IEnumerable<FirmRequest> PlanBatches()
        {
            Mill.Open(TermNumber, Election.Path, previousTerm == null ? null : previousTerm.Mill);
            if (TermNumber == 1 || Mill.Failed) yield break;
            if (!Mill.Machine && Plant.Opening >= Processing.PressPrice + Processing.Fee + Mill.ShiftCost)
            {
                bool buy = Election.Path == "force" && TermNumber == 2;
                if (Election.Path == "press")
                {
                    var q = new FirmRequest(0, "upgrade", Dock, rotation, Query.Invest, ManagerState() +
                        " A press costs 16, doubles output per shift from 8 to 16 immediately, lasts to the end and has no resale value.",
                        "buys the press now", "keeps the cash and produces manually this term");
                    yield return q;
                    buy = q.Pick == "invest";
                }
                if (buy)
                {
                    Post(Book.BuyMachine("press", Dock, WarehouseBook.Supplier, Processing.PressPrice));
                    Mill.Capex = Processing.PressPrice;
                    Mill.Machine = true;
                }
            }
            Mill.Capacity = Math.Min(2, Math.Max(0, Book.Till(Dock) - Processing.Fee) / Mill.ShiftCost);
            if (Mill.Capacity == 0) yield break;
            if (Election.Path == "auto" || Election.Path == "shock") Plant.Slots = Mill.Capacity;
            else
            {
                string state = ManagerState() + " Each filled shift makes " + Mill.Yield +
                    " units. Production needs a willing worker. Unsold goods carry over.";
                var plan = Mill.Capacity == 1 ?
                    new FirmRequest(0, "plan", Dock, rotation, Query.OneJob, state,
                        "posts no shifts", "posts one shift") :
                    new FirmRequest(0, "plan", Dock, rotation, Query.Headcount, state,
                        "posts no shifts", "posts one shift", "posts two shifts");
                yield return plan;
                Plant.Slots = plan.Pick == "zero" ? 0 : plan.Pick == "one" ? 1 : 2;
            }
        }

        private void ProcessShift(int home)
        {
            if (Plant.Hires == 0)
            {
                Post(Book.PayOperatingFee("fee", Dock, WarehouseBook.Supplier, Processing.Fee));
                Mill.PaidFee = Processing.Fee;
            }
            Post(Book.ProcessBatch("batch." + home, Dock, WarehouseBook.Supplier, Mill.Yield, Mill.Price));
            Mill.Lots.Add(new Processing.Lot(TermNumber, home, Mill.Yield, 2 * Mill.ShiftCost / Mill.Yield));
        }

        private void CloseMill()
        {
            if (Trade != null) CheckContracts();
            else Mill.Sell(History.Sum(d => d.Arrivals));
            int closing = Book.Till(Dock);
            if (TermNumber > 1 && !Mill.CanRestart(closing)) Mill.Failed = true;
            int supplier = previousTerm == null ? 0 : previousTerm.Book.Till(WarehouseBook.Supplier);
            int priorCost2 = previousTerm == null ? 0 : previousTerm.Mill.Stock2;
            int bill = Mill.Price * Plant.Hires + Mill.PaidFee + Mill.Capex;
            if (Plant.Slots > Mill.Capacity || Plant.Hires > Plant.Slots ||
                (Mill.PaidFee > 0) != (Plant.Hires > 0) || Book.Inputs != Plant.Output ||
                Book.Stock(Dock) != Mill.Lots.Sum(l => l.Left) ||
                Book.Till(WarehouseBook.Supplier) != supplier + bill ||
                closing != Plant.Opening + WholesaleSales + InvoiceCash - Plant.Payroll - bill ||
                Mill.Cogs2 + Mill.Stock2 != priorCost2 + 2 * Plant.Hires * Mill.ShiftCost ||
                2 * (closing - Plant.Opening - InvoiceCash + Mill.Capex - Mill.FreeRevenue) != Mill.Margin2 + priorCost2 - Mill.Stock2 ||
                Work.Workers.Count(w => w.Employer == "dock") != Plant.Hires ||
                Work.Workers.Sum(w => w.Wage) != Work.Payroll + Plant.Payroll)
                throw new InvalidOperationException("Warehouse cost or payment mismatch");
        }
    }
}
