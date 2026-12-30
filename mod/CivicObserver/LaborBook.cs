using System;

namespace CivicObserver
{
    // One round on the game thread. The caller checks report completion and
    // pins live accounts 0..23 for households and 24..25 for firms.
    internal sealed class LaborBook
    {
        internal const int Floor = 1000, Minimum = 24, Collective = 36, Maximum = 48;

        private struct Budget
        {
            internal int Limit, Committed, Paid, Hires;
        }

        private struct Contract
        {
            internal int Firm, Wage;
            internal bool Attempted;
        }

        private readonly int[] slots = { 2, 2 };
        private readonly Budget[] firms = new Budget[2];
        private readonly Contract[] contracts = new Contract[24];

        internal LaborBook(int cashA, int cashB, bool machineA = false, bool machineB = false)
        {
            if (machineA) slots[0]--;
            if (machineB) slots[1]--;
            firms[0].Limit = OpeningLimit(cashA);
            firms[1].Limit = OpeningLimit(cashB);
        }

        private static int OpeningLimit(int cash)
        {
            return cash <= Floor ? 0 : Math.Min(120, (cash - Floor) / 20);
        }

        private bool Valid(int firm)
        {
            return firm >= 0 && firm < firms.Length;
        }

        internal int Limit(int firm) { return Valid(firm) ? firms[firm].Limit : 0; }
        internal int Paid(int firm) { return Valid(firm) ? firms[firm].Paid : 0; }
        internal int Hires(int firm) { return Valid(firm) ? firms[firm].Hires : 0; }

        internal int Uncommitted(int firm)
        {
            return Valid(firm) ? firms[firm].Limit - firms[firm].Committed : 0;
        }

        internal bool CanOffer(int firm, int wage)
        {
            return Valid(firm) && wage >= Minimum && wage <= Maximum &&
                firms[firm].Hires < slots[firm] && wage <= Uncommitted(firm);
        }

        internal bool Reserve(int home, int firm, int wage, bool collective)
        {
            if (home < 0 || home >= contracts.Length || contracts[home].Wage != 0 ||
                (collective && wage < Collective) || !CanOffer(firm, wage)) return false;
            contracts[home] = new Contract { Firm = firm, Wage = wage };
            firms[firm].Committed += wage;
            firms[firm].Hires++;
            return true;
        }

        internal bool Pay(int home, Func<int, int> read, Action<int, int> set, out string error)
        {
            error = "No pending contract";
            if (home < 0 || home >= contracts.Length || contracts[home].Wage == 0 ||
                contracts[home].Attempted) return false;

            // Close before invoking callbacks. Even a failed transfer consumes
            // this authorization and leaves the original hiring budget committed.
            contracts[home].Attempted = true;
            Contract job = contracts[home];
            if (!BalancedTransfer.Try(contracts.Length + job.Firm, home, job.Wage, Floor,
                read, set, out error)) return false;
            firms[job.Firm].Paid += job.Wage;
            return true;
        }
    }
}
