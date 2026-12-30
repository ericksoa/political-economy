using System;

namespace CivicObserver
{
    internal static class LaborBookChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            var book = new LaborBook(int.MinValue, int.MaxValue);
            check(book.Limit(0) == 0 && !book.CanOffer(0, 24) && book.Limit(1) == 120,
                "opening limits clamp safely at both integer extremes");
            book = new LaborBook(1479, 1480);
            check(book.Limit(0) == 23 && !book.CanOffer(0, 24) &&
                book.Limit(1) == 24 && book.CanOffer(1, 24), "whole wages use five percent above reserve");

            book = new LaborBook(2200, 3400);
            check(!book.Reserve(-1, 0, 24, false) && !book.Reserve(24, 0, 24, false) &&
                !book.Reserve(0, -1, 24, false) && !book.Reserve(0, 2, 24, false) &&
                book.Limit(-1) == 0 && book.Uncommitted(2) == 0 && book.Hires(-1) == 0 && book.Paid(2) == 0,
                "unknown households and firms cannot participate");
            check(!book.Reserve(0, 0, 23, false) && !book.Reserve(0, 0, 49, false) &&
                !book.Reserve(0, 0, 35, true) && book.Hires(0) == 0 && book.Uncommitted(0) == 60,
                "wage bounds and collective minimum apply before hiring");

            int[] cash = new int[26];
            cash[0] = 10;
            cash[24] = 2200;
            cash[25] = 3400;
            int reads = 0;
            Func<int, int> read = seat => { reads++; return cash[seat]; };
            Action<int, int> set = (seat, amount) => cash[seat] = amount;
            string error;
            check(!book.Pay(-1, read, set, out error) && !book.Pay(24, read, set, out error) &&
                !book.Pay(0, read, set, out error) && error != null && reads == 0,
                "only a pending contract can access accounts");
            check(book.Reserve(0, 0, 36, true) && !book.Reserve(0, 1, 48, true) &&
                book.Hires(0) == 1 && book.Hires(1) == 0 && book.Paid(0) == 0 &&
                book.Uncommitted(0) == 24 && cash[0] == 10 && cash[24] == 2200,
                "one employer per home and no pay until the caller confirms a completed report");
            check(!book.CanOffer(0, 25) && !book.Reserve(1, 0, 25, false) &&
                book.Reserve(1, 0, 24, false) && book.Uncommitted(0) == 0,
                "combined commitments can exactly exhaust a firm budget");
            check(book.Reserve(23, 1, 48, true) && book.Reserve(2, 1, 24, false) &&
                book.Uncommitted(1) == 48 && !book.CanOffer(1, 24) && !book.Reserve(3, 1, 24, false),
                "two hires per firm even when cash permits another");
            check(book.Pay(23, read, set, out error) && error == null && cash[23] == 48 &&
                cash[25] == 3352 && book.Paid(1) == 48 && book.Paid(0) == 0,
                "last household matched to the second firm's account");
            check(book.Pay(0, read, set, out error) && !book.Pay(0, read, set, out error) &&
                book.Pay(1, read, set, out error) && cash[0] == 46 && cash[1] == 24 && cash[24] == 2140 &&
                book.Paid(0) == 60 && book.Uncommitted(0) == 0 && book.Limit(0) == 60,
                "each wage moves once and paid wages stay committed");

            book = new LaborBook(1960, 2000);
            cash[24] = 1023;
            check(book.Reserve(3, 0, 24, false) && !book.Pay(3, read, set, out error) &&
                cash[24] == 1023 && cash[3] == 0 && book.Paid(0) == 0,
                "live reserve protects the firm after an intervening expense");
            cash[24]++;
            check(!book.Pay(3, read, set, out error) && !book.Reserve(3, 1, 24, false) &&
                book.Reserve(4, 0, 24, false) && book.Pay(4, read, set, out error) &&
                cash[24] == 1000 && cash[4] == 24 && book.Paid(0) == 24 && book.Hires(0) == 2,
                "a recovered balance permits a different contract exactly to the floor");

            cash[25] = 2000;
            Action<int, int> failCredit = (seat, amount) => {
                cash[seat] = amount;
                if (seat == 5 && amount == 24) throw new InvalidOperationException();
            };
            check(book.Reserve(5, 1, 24, false) && !book.Pay(5, read, failCredit, out error) &&
                error.Contains("rollback verified") && cash[5] == 0 && cash[25] == 2000,
                "a thrown credit restores both wage accounts and reports the rollback");
            check(!book.Pay(5, read, set, out error) && book.Paid(1) == 0 && book.Hires(1) == 1 &&
                book.Uncommitted(1) == 26 && !book.Reserve(6, 1, 27, false),
                "a rolled back wage cannot be retried or reassigned");
        }
    }
}
