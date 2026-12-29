using System;

namespace CivicObserver
{
    internal static class TransferChecks
    {
        private sealed class Trial
        {
            internal readonly int[] Money = { 100, 10 };
            internal int Reads, Writes, FailRead, FailBefore, FailAfter, Ignore;
            internal Func<int, int> Sample;
            internal Action<int> Applied;
            internal string Error;

            private int Read(int seat)
            {
                if (++Reads == FailRead) throw new InvalidOperationException();
                return Sample == null ? Money[seat] : Sample(seat);
            }

            private void Set(int seat, int balance)
            {
                if (++Writes == FailBefore) throw new InvalidOperationException();
                if (Writes == Ignore) return;
                Money[seat] = balance;
                if (Applied != null) Applied(seat);
                if (Writes == FailAfter) throw new InvalidOperationException();
            }

            internal bool Transfer(int donor = 0, int recipient = 1, int amount = 25, int floor = 75)
            {
                return BalancedTransfer.Try(donor, recipient, amount, floor, Read, Set, out Error);
            }

            internal bool Restored
            {
                get { return Money[0] == 100 && Money[1] == 10 && Error.Contains("rollback verified"); }
            }
        }

        internal static void Run(Action<bool, string> check)
        {
            var normal = new Trial();
            check(normal.Transfer() && normal.Error == null && normal.Writes == 2 &&
                normal.Money[0] == 75 && normal.Money[1] == 35, "one debit and credit exactly to reserve");
            var t = new Trial();
            check(!t.Transfer(-1) && !t.Transfer(0, -1) && !t.Transfer(1, 1) &&
                !t.Transfer(amount: 0) && !t.Transfer(amount: int.MinValue) && !t.Transfer(floor: -1) &&
                t.Reads == 0 && t.Writes == 0, "invalid seats, amount and floor rejected before access");
            check(!t.Transfer(floor: 76) && !t.Transfer(amount: 101, floor: 0) &&
                !t.Transfer(0, 2) && t.Writes == 0, "preserve reserve and reject missing accounts");
            t.Money[0] = int.MinValue;
            check(!t.Transfer() && t.Writes == 0, "donor underflow");
            t.Money[0] = int.MaxValue;
            t.Money[1] = -1;
            check(!t.Transfer() && t.Writes == 0, "negative recipient");
            t.Money[1] = int.MaxValue - 24;
            check(!t.Transfer() && t.Writes == 0, "recipient overflow");
            t.Money[0] = 0;
            t.Money[1] = int.MaxValue;
            check(t.Transfer(1, 0, int.MaxValue, 0) && t.Money[0] == int.MaxValue && t.Money[1] == 0,
                "full range with reversed seats");

            for (int i = 1; i <= normal.Reads; i++)
            {
                t = new Trial { FailRead = i };
                check(!t.Transfer() && t.Error != null && (t.Writes == 0 || t.Restored),
                    "read failure " + i + " cannot settle");
            }
            for (int i = 1; i <= 2; i++)
            {
                t = new Trial { FailBefore = i };
                check(!t.Transfer() && t.Restored, "write failure before applying " + i);
                t = new Trial { FailAfter = i };
                check(!t.Transfer() && t.Restored, "write failure after applying " + i);
                t = new Trial { Ignore = i };
                check(!t.Transfer() && t.Restored, "silent lost write " + i);
            }
            foreach (int changed in new[] { 0, 1 })
            {
                t = new Trial();
                int samples = 0;
                t.Sample = seat => seat == changed && ++samples == 2 ? ++t.Money[seat] : t.Money[seat];
                check(!t.Transfer() && t.Writes == 0 && t.Error.Contains("changed"),
                    "changed account before debit " + changed);
                t = new Trial();
                bool stale = true;
                t.Sample = seat => {
                    if (t.Writes != 2 || seat != changed || !stale) return t.Money[seat];
                    stale = false;
                    return seat == 0 ? 100 : 10;
                };
                check(!t.Transfer() && t.Restored, "stale readback after credit " + changed);
                t = new Trial();
                t.Applied = seat => { if (t.Writes == 2) t.Money[changed] = 99; };
                check(!t.Transfer() && t.Money[changed] == 99 && t.Money[1 - changed] == (changed == 0 ? 10 : 100) &&
                    t.Error.Contains("conflict") && t.Error.Contains("UNVERIFIED"), "preserve foreign write " + changed);
            }
            t = new Trial();
            t.Applied = seat => { if (t.Writes == 1) t.Money[1] = 35; };
            check(!t.Transfer() && t.Writes == 2 && t.Money[0] == 100 && t.Money[1] == 35 &&
                t.Error.Contains("conflict") && t.Error.Contains("UNVERIFIED"), "matching credit before our write");

            t = new Trial { FailAfter = 2, FailBefore = 3 };
            check(!t.Transfer() && t.Money[0] == 100 && t.Money[1] == 35 && t.Error.Contains("UNVERIFIED"),
                "restore donor independently after recipient rollback throws");
            t = new Trial { FailAfter = 2, Ignore = 4 };
            check(!t.Transfer() && t.Money[0] == 75 && t.Money[1] == 10 && t.Error.Contains("UNVERIFIED"),
                "detect silently lost donor rollback");
            t = new Trial { FailAfter = 2 };
            t.Applied = seat => { if (t.Writes >= 3) throw new InvalidOperationException(); };
            check(!t.Transfer() && t.Restored, "verify rollback even when both restores throw after applying");
            t = new Trial { FailAfter = 2 };
            t.Applied = seat => { if (t.Writes == 2) t.FailRead = t.Reads + 1; };
            check(!t.Transfer() && t.Restored && t.Writes == 4, "recover from one transient rollback read failure");
            t = new Trial { FailAfter = 2 };
            t.Sample = seat => {
                if (seat == 1 && t.Writes >= 2) throw new InvalidOperationException();
                return t.Money[seat];
            };
            check(!t.Transfer() && t.Money[0] == 100 && t.Money[1] == 35 && t.Error.Contains("UNVERIFIED"),
                "never overwrite an unreadable seat");
            t = new Trial { FailAfter = 2 };
            t.Applied = seat => { if (t.Writes == 4) t.FailRead = t.Reads + 1; };
            check(!t.Transfer() && t.Money[0] == 100 && t.Money[1] == 10 && t.Error.Contains("UNVERIFIED"),
                "a failed final read prevents a rollback claim");
        }
    }
}
