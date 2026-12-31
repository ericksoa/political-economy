using System;

namespace CivicObserver
{
    internal static class BankingStudy
    {
        internal static readonly string[] Paths = { "early", "floor", "late", "dual" };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || DebtStudy.Includes(path); }
        internal static bool HasFloor(string path) { return path == "floor" || path == "dual"; }
        internal static bool AfterRelease(string path) { return path == "late" || path == "dual" || DebtStudy.Includes(path); }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }

        // A firm cannot consume the final household advance at origination.
        // Households can borrow the protected cash immediately under the usual rules.
        internal static bool ProtectsHousehold(string path, int bank, int gap)
        {
            return HasFloor(path) && gap > 0 && bank >= gap && bank - gap < FoodLedger.LoanPrincipal;
        }

        // Return the held balance once, without an intervening hiring, shopping or credit decision.
        // Only the order of release and collection varies. The fee never creates bank cash.
        internal static void Settle(FoodLedger book, string path, int term)
        {
            bool release = term == 2 && Includes(path) && book.Till(LiquidityStudy.Reserve) > 0;
            if (release && AfterRelease(path)) Unlock(book);
            if (book.BridgeDue > 0 && !book.ResolveBridge("storage.resolve", 0))
                throw new InvalidOperationException("Bridge settlement failed");
            if (release && !AfterRelease(path)) Unlock(book);
        }

        private static void Unlock(FoodLedger book)
        {
            if (!book.ReleaseSavings("savings.release"))
                throw new InvalidOperationException("Savings release failed");
        }
    }
}
