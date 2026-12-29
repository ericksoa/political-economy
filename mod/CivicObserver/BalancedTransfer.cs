using System;

namespace CivicObserver
{
    // One synchronous attempt. The caller pins distinct accounts on the game
    // thread. Reads must be live and set must replace the absolute balance.
    internal static class BalancedTransfer
    {
        internal static bool Try(int donor, int recipient, int amount, int donorFloor,
            Func<int, int> read, Action<int, int> set, out string error)
        {
            error = "Invalid transfer";
            if (donor < 0 || recipient < 0 || donor == recipient || amount <= 0 ||
                donorFloor < 0 || read == null || set == null) return false;

            int from, to;
            try
            {
                from = read(donor);
                to = read(recipient);
                error = "Donor would fall below reserve";
                if ((long)from - amount < donorFloor) return false;
                error = "Invalid recipient balance or credit overflow";
                if (to < 0 || to > int.MaxValue - amount) return false;
                error = "Accounts changed before debit";
                if (read(recipient) != to || read(donor) != from) return false;
            }
            catch (Exception ex)
            {
                error = "Account read failed (" + ex.GetType().Name + ")";
                return false;
            }

            int debited = from - amount, credited = to + amount;
            bool creditAttempted = false;
            try
            {
                error = "Debit failed";
                set(donor, debited);
                error = "Accounts changed or debit unconfirmed before credit";
                if (read(donor) == debited && read(recipient) == to)
                {
                    // A setter can throw after applying its write.
                    creditAttempted = true;
                    error = "Credit failed";
                    set(recipient, credited);
                    error = "Transfer readback failed";
                    if (read(donor) == debited && read(recipient) == credited)
                    {
                        error = null;
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                error += " (" + ex.GetType().Name + ")";
            }

            // A change on a seat we never wrote belongs to somebody else, even
            // if it happens to match our proposed credit.
            Restore(recipient, to, creditAttempted ? credited : to, read, set, ref error);
            Restore(donor, from, debited, read, set, ref error);
            bool restored = Original(donor, from, read) & Original(recipient, to, read);
            error += restored ? " / rollback verified" : " / rollback UNVERIFIED";
            return false;
        }

        private static void Restore(int seat, int before, int attempted,
            Func<int, int> read, Action<int, int> set, ref string error)
        {
            try
            {
                // Retry one transient read failure. Never retry a write or
                // infer the current value from the attempted transfer.
                int current;
                try { current = read(seat); }
                catch (Exception) { current = read(seat); }
                if (current == before) return;
                if (current != attempted) error += " / conflict at seat " + seat;
                else set(seat, before);
            }
            catch (Exception ex)
            {
                error += " / restore seat " + seat + " (" + ex.GetType().Name + ")";
            }
        }

        // Verify both after all compensation, including setters that threw.
        private static bool Original(int seat, int before, Func<int, int> read)
        {
            try { return read(seat) == before; }
            catch (Exception) { return false; }
        }
    }
}
