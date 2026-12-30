using System;

namespace CivicObserver
{
    internal static class ReceiptRuleChecks
    {
        private static string Grade(string channel = "Local site", bool recorded = true, bool conflict = false,
            long? debit = 600, long? credit = 600, long? stock = 71, long? shopping = 600, long? goods = 600)
        {
            return ReceiptRules.Verdict(conflict, channel, recorded, debit, credit, stock, shopping, goods, 71);
        }

        internal static void Run(Action<bool, string> check)
        {
            check(ReceiptRules.Include(30, 0) && ReceiptRules.Include(null, 40) &&
                !ReceiptRules.Include(null, null) && !ReceiptRules.Include(-1, 0),
                "retain even unlinked net debits or shopping increases");
            check(!ReceiptRules.NewRecord(true, true) && ReceiptRules.NewRecord(false, true) &&
                ReceiptRules.NewRecord(true, false), "a retained purchase record is not a new observation");
            check(ReceiptRules.Channel(true, false, false) == "Outside" &&
                ReceiptRules.Channel(false, true, true) == "Local site" &&
                ReceiptRules.Channel(false, true, false) == "Company" &&
                ReceiptRules.Channel(true, true, true) == "Conflict", "endpoint roles require independent evidence");
            check(Grade().Contains("Local record") && !Grade("Company").Contains("Local"),
                "cash, record, stock and a local site required together");
            check(Grade("Outside", false, false, 600, 0).Contains("recipient unverified") &&
                !Grade("Outside").Contains("Local"), "outside destination is not a local receipt");
            check(Grade(recorded: false).Contains("request only"), "matching amounts cannot promote a request");
            check(Grade(credit: 0).Contains("gap +600") && Grade(credit: null).Contains("no target cash"),
                "absent account differs from zero");
            check(Grade(conflict: true).Contains("mixed") && Grade("Conflict").Contains("mixed"),
                "invalid or conflicting identity wins over matching numbers");
            check(Grade(stock: null).Contains("check stock") && Grade(stock: 14).Contains("check stock"),
                "stock gap never becomes quantity delivered");
            check(Grade(shopping: null).Contains("check household") &&
                Grade(shopping: 599).Contains("check household") && Grade(goods: 0).Contains("check household"),
                "preserve day changes, rounding residual and missing replenishment");
            check(Grade(debit: 0).Contains("no measured debit") && Grade(debit: null).Contains("no measured debit"),
                "no sale inferred from missing debit");
        }
    }
}
