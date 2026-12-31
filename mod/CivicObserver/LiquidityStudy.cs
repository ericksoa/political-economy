using System;
using System.Collections.Generic;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class LiquidityStudy
    {
        internal static readonly string[] Paths = { "thin", "due", "room", "bill", "thin2", "due2", "room2", "bill2" };
        internal const int Reserve = 4, Invoice = 16;
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || CreditStudy.Includes(path); }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }

        internal static string Terms(int face)
        {
            return face == 0 ? " No storage bill this term." :
                " You owe the warehouse 16 for past storage. Pay in full before staffing if affordable or wait. " +
                "Unpaid cash is collected after day 1 sales. A shortfall blocks day 2 deliveries. " +
                "Final collection after day 2 sales. Default blocks deliveries through day 8.";
        }

        internal static FirmRequest Bid(QualityContext old, int cash, int face, bool liquid, int ask, int order)
        {
            if (old.Shop != 0 || cash < 0 || (face != 0 && face != Invoice))
                throw new ArgumentException("Invalid liquidity case");
            return RefillStudy.Bid(old, ask, order, "budget", spendable: cash, liquid: liquid,
                note: Terms(face) + " Only the stated cash is available. Restricted savings return next term.");
        }
    }

    // The invoice is a claim for prior storage, never a new shipment.
    // A temporary cash restriction changes availability without changing wealth.
    internal sealed class InvoiceBook
    {
        internal int Carried, Restricted, Released, Available, Face, Early, Day1Cash, OnTime,
            Overdue, Day2Cash, Late, Loss, Blocked, Closing;
        internal string Decision = "none";
        internal bool Suspended;
        internal int Paid { get { return Early + OnTime + Late; } }

        internal void Allocate(int[] tills, int term, string path)
        {
            Carried = tills[0];
            string treatment = path.TrimEnd('2');
            int cap = treatment == "thin" || treatment == "due" ? 10 : 38;
            if (term == 2)
            {
                Restricted = Math.Max(0, Carried - cap);
                if (treatment == "due" || treatment == "bill") Face = LiquidityStudy.Invoice;
            }
            if (term == 3) Released = tills[LiquidityStudy.Reserve];
            Available = Carried - Restricted + Released;
            tills[0] = Available;
            tills[LiquidityStudy.Reserve] = Restricted;
        }

        internal void Collect(FoodLedger book, int day)
        {
            int paid = 0;
            if (day == 1)
            {
                Day1Cash = book.Till(0);
                paid = OnTime = Math.Min(Face - Early, Day1Cash);
                Overdue = Face - Early - OnTime;
                Suspended = Overdue > 0;
            }
            else if (day == 2)
            {
                Day2Cash = book.Till(0);
                paid = Late = Math.Min(Overdue, Day2Cash);
                Loss = Overdue - Late;
                Suspended = Loss > 0;
            }
            if (paid > 0 && !book.PayInvoice("storage." + day, 0, 2, paid))
                throw new InvalidOperationException("Storage collection failed");
            if (Suspended && day < 8) Blocked++;
            if (day == 8) Closing = book.Till(0);
        }
    }

    internal sealed partial class FirmMarket
    {
        internal InvoiceBook Invoices { get; private set; }
        private int InvoiceCash { get { return Invoices == null ? 0 : Invoices.Paid + Book.BridgePrincipal; } }

        private string BillNote(int shop)
        {
            if (shop != 0 || Invoices == null || TermNumber != 2) return "";
            if (Invoices.Face == 0) return " No storage bill.";
            if (Bridge != null) return CreditNotice(shop);
            if (Invoices.Early > 0) return " Storage invoice paid.";
            if (Invoices.Loss > 0) return " In default. No further deliveries this term.";
            if (Invoices.Overdue > 0 && Invoices.Suspended)
                return " Pay " + Invoices.Overdue + " after today's sales or lose supply through day 8.";
            if (Invoices.Paid == Invoices.Face) return " Storage invoice paid.";
            return " Owe 16 after day 1 sales. Shortfall blocks day 2 deliveries. Pay by day 2 close or lose all later deliveries.";
        }

        private IEnumerable<FirmRequest> InvoiceDecision()
        {
            var x = Invoices;
            if (x.Face == 0) yield break;
            if (x.Available < x.Face)
            {
                x.Decision = "short";
                yield break;
            }
            string contract = WholesaleRate(0) == 0 ? "No supply contract." :
                "Contract rate " + WholesaleRate(0) + " per delivery.";
            var q = new FirmRequest(0, "invoice", 0, rotation, Query.StorageBill,
                "You run North. Seek profit and keep trading. Cash " + x.Available + ", stock " + Book.Stock(0) +
                ". " + contract + " A hire costs at least 24 plus a 6 reserve. Refills are optional after wages. " +
                "Your restricted savings cannot be used this term." + LiquidityStudy.Terms(x.Face),
                "pays 16 now, leaving " + (x.Available-x.Face) + " before payroll",
                "keeps cash for hiring and orders until day 1 collection");
            yield return q;
            x.Decision = q.Pick;
            if (q.Pick == "pay")
            {
                Post(Book.PayInvoice("storage.early", 0, Dock, x.Face));
                x.Early = x.Face;
            }
        }

        private void CheckInvoice()
        {
            var x = Invoices;
            if (x == null) return;
            var north = Trade.Shops[0];
            int expected = x.Loss > 0 ? 7 : x.Overdue > 0 ? 1 : 0;
            if (Bridge != null)
            {
                CheckBridge();
                if (Election.Path == "grace" || Book.BridgePrincipal > 0) expected = 0;
            }
            if (InvoiceCash + x.Loss != x.Face || x.Overdue != x.Late + x.Loss + Book.BridgePrincipal ||
                x.Blocked != expected || x.Closing != Book.Till(0) ||
                Book.Till(LiquidityStudy.Reserve) + Book.Unlocked != x.Restricted ||
                x.Available + x.Restricted != x.Carried + x.Released ||
                x.Closing != x.Available + Book.Unlocked - Work.Firms[0].Payroll - north.Paid - NorthPayments + RevenueOf(0))
                throw new InvalidOperationException("Storage debt or reserve mismatch");
            for (int i = 0; i < expected; i++)
                if (History[i].Shops[0].Ordered != 0 || History[i+1].Shops[0].Received != 0)
                    throw new InvalidOperationException("Suspended delivery");
        }

        private int RevenueOf(int shop)
        {
            int revenue = 0;
            foreach (var d in History) revenue += d.Shops[shop].Revenue;
            return revenue;
        }
    }
}
