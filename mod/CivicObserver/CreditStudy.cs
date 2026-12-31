using System;
using System.Collections.Generic;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class CreditStudy
    {
        internal static readonly string[] Paths = { "plain", "stop", "grace", "offer", "line" };
        internal const int Charge = 48, Floor = 8;
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || BankingStudy.Includes(path); }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }
    }

    // One unanticipated assessment after the first day's food and household credit markets close.
    // The operating floor limits supplier collection only. It is spendable on orders.
    internal sealed class BridgeBook
    {
        internal int Bank, Day8Cash;
        private int closed;
        private string collectionOrder = " before savings return.";

        internal string Terms(InvoiceBook bill, FoodLedger book)
        {
            if (book.BridgeDue > 0) return " Storage paid. The bank collects up to " + book.BridgeDue +
                " from your till after day 8 sales" + collectionOrder + " Unpaid debt is written off.";
            if (bill.Loss > 0) return bill.Suspended ? " Supplier wrote off the balance and stopped deliveries this term." :
                " Supplier wrote off the balance. Deliveries remain permitted.";
            if (bill.Overdue > 0 && closed == 1)
                return " Warehouse collects up to " + bill.Overdue + " above 8 after day 2 sales." +
                    (bill.Suspended ? " Deliveries suspended until paid. Unpaid debt blocks the rest of the term." :
                    " Deliveries remain permitted even on default.");
            return " Storage invoice paid.";
        }

        internal IEnumerable<FirmRequest> Close(InvoiceBook bill, FoodLedger book, int term, string path,
            int day, int rotation, int rate)
        {
            if (day != closed + 1 || day > 8) throw new InvalidOperationException("Invalid credit close");
            closed = day;
            if (day == 1)
            {
                Bank = book.Bank;
                if (BankingStudy.AfterRelease(path)) collectionOrder = " after savings return.";
                bill.Day1Cash = book.Till(0);
                if (term == 2 && path != "plain") bill.Face = CreditStudy.Charge;
                bill.OnTime = Collect(bill.Face, book, day);
                bill.Overdue = bill.Face - bill.OnTime;
                if (bill.Overdue > 0 && (path == "offer" || path == "line" || BankingStudy.Includes(path)))
                {
                    if (Bank < bill.Overdue) bill.Decision = "short";
                    else if (BankingStudy.ProtectsHousehold(path, Bank, bill.Overdue)) bill.Decision = "reserve";
                    else if (path == "line") bill.Decision = "auto";
                    else
                    {
                        string contract = rate == 0 ? "No current supply contract." : "Contract price " + rate + " per delivery.";
                        var ask = new FirmRequest(1, "bridge", 0, rotation, Query.BridgeLoan,
                            "You run North. Seek profit and keep trading. " + contract + " Stock " + book.Stock(0) +
                            ". Till " + book.Till(0) + ". Unexpected storage assessment 48. You paid " + bill.OnTime +
                            ". You still owe " + bill.Overdue + ". The bank can pay the entire gap directly to the warehouse." +
                            " It will collect up to " + (bill.Overdue + 1) + " including one fee from your till after day 8 sales," +
                            collectionOrder + " Unpaid bank debt is written off.",
                            "borrows " + bill.Overdue + " to settle now and preserve access to deliveries",
                            "declines credit, losing deliveries on day 2. After those sales the warehouse takes cash above 8" +
                            " up to the shortfall. An unpaid balance blocks all later deliveries this term");
                        yield return ask;
                        bill.Decision = ask.Pick;
                    }
                    if ((bill.Decision == "take" || bill.Decision == "auto") &&
                        !book.FundBridge("storage.bridge", 0, 2, bill.Overdue))
                        throw new InvalidOperationException("Unfunded bridge");
                }
                bill.Suspended = bill.Overdue > book.BridgePrincipal && path != "grace";
            }
            if (day == 2)
            {
                bill.Day2Cash = book.Till(0);
                int outstanding = bill.Overdue - book.BridgePrincipal;
                bill.Late = Collect(outstanding, book, day);
                bill.Loss = outstanding - bill.Late;
                bill.Suspended = bill.Loss > 0 && path != "grace";
            }
            if (bill.Suspended && day < 8) bill.Blocked++;
            if (day == 8)
            {
                Day8Cash = book.Till(0);
                BankingStudy.Settle(book, path, term);
                bill.Closing = book.Till(0);
            }
        }

        private static int Collect(int due, FoodLedger book, int day)
        {
            int amount = Math.Min(due, Math.Max(0, book.Till(0) - CreditStudy.Floor));
            if (amount > 0 && !book.PayInvoice("storage." + day, 0, 2, amount))
                throw new InvalidOperationException("Storage collection failed");
            return amount;
        }
    }

    internal sealed partial class FirmMarket
    {
        internal BridgeBook Bridge { get; private set; }
        // A direct bank transfer is warehouse income but never passes through the borrower's till.
        private int NorthPayments { get { return Invoices == null ? 0 : Invoices.Paid + Book.BridgeRepaid; } }
        private string CreditNotice(int shop)
        {
            return shop == 0 && Bridge != null && Invoices.Face > 0 ? Bridge.Terms(Invoices, Book) : "";
        }
        private void CheckBridge()
        {
            int principal = Book.BridgePrincipal;
            int due = principal == 0 ? 0 : principal + 1;
            bool funded = Invoices.Decision == "take" || Invoices.Decision == "auto";
            int unlocked = BankingStudy.Includes(Election.Path) && TermNumber == 2 ? Invoices.Restricted : 0;
            int accessible = Bridge.Day8Cash + (BankingStudy.AfterRelease(Election.Path) ? unlocked : 0);
            bool reserved = BankingStudy.ProtectsHousehold(Election.Path, Bridge.Bank, Invoices.Overdue);
            int borrowed = 0;
            foreach (var d in History) foreach (var h in d.Homes) borrowed += h.Borrowed;
            int first = 0;
            foreach (var h in History[0].Homes) first += h.Borrowed;
            if (principal != (funded ? Invoices.Overdue : 0) || principal > Bridge.Bank ||
                Book.Unlocked != unlocked || (Invoices.Decision == "reserve") != reserved ||
                Book.BridgeDue != 0 || Book.BridgeRepaid != Math.Min(accessible, due) ||
                Book.BridgeRepaid + Book.BridgeLoss != due || Invoices.Closing != Bridge.Day8Cash + unlocked - Book.BridgeRepaid ||
                Book.Bank != Bridge.Bank + first - borrowed - principal + Book.BridgeRepaid)
                throw new InvalidOperationException("Bank cash or loan mismatch");
        }
    }
}
