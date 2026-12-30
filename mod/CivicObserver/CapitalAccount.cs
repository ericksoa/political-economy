using System;

namespace CivicObserver
{
    // One firm's reporting project, separate from its native game balance.
    // Post only confirmed transfers. An unsold report expires at the next Open.
    internal sealed class CapitalAccount
    {
        internal const int Price = 60, Cost = 24;
        private const int UsefulLife = 2, Charge = Cost / UsefulLife;

        internal int Term { get; private set; }
        internal int SaleDue { get; private set; }
        internal int Revenue { get; private set; }
        internal int Depreciation { get; private set; }
        internal int Profit { get; private set; }
        internal int Dividends { get; private set; }
        internal int Investment { get; private set; }
        internal int Retained { get; private set; }
        internal int NetCash { get; private set; }
        internal int Life { get; private set; }
        internal int BookValue { get { return Life * Charge; } }

        // A machine purchased this term first serves at the next Open.
        internal bool Active { get { return Life > 0; } }

        internal bool Open(int term, int humanReports, int wages, bool machineDelivered)
        {
            if (term != Term + 1L || humanReports < 0 || humanReports > (Active ? 1 : 2) ||
                (machineDelivered && !Active) || wages < humanReports * LaborBook.Minimum ||
                wages > humanReports * LaborBook.Maximum) return false;

            // Reserve integer headroom for either outcome before the buyer pays.
            int due = Price * (humanReports + (machineDelivered ? 1 : 0));
            int charge = Active ? Charge : 0;
            if ((long)NetCash - wages < int.MinValue ||
                (long)Retained - wages - charge + due > int.MaxValue) return false;

            Term = term;
            SaleDue = due;
            Revenue = Dividends = Investment = 0;
            Depreciation = charge;
            if (Active) Life--;
            Profit = -wages - charge;
            Retained += Profit;
            NetCash -= wages;
            return true;
        }

        internal bool RecordSale()
        {
            if (SaleDue == 0) return false;
            Revenue = SaleDue;
            SaleDue = 0;
            Profit += Revenue;
            Retained += Revenue;
            NetCash += Revenue;
            return true;
        }

        internal int DistributionLimit
        {
            get
            {
                int remaining = Profit / 2 - Dividends;
                return Math.Max(0, Math.Min(remaining, Math.Min(Retained, NetCash)));
            }
        }

        internal bool RecordDividend(int amount)
        {
            if (amount <= 0 || amount > DistributionLimit) return false;
            Dividends += amount;
            Retained -= amount;
            NetCash -= amount;
            return true;
        }

        internal bool CanInvest
        {
            get { return !Active && Revenue > 0 && NetCash >= Cost; }
        }

        internal bool RecordPurchase()
        {
            if (!CanInvest) return false;
            Investment = Cost;
            NetCash -= Cost;
            Life = UsefulLife;
            return true;
        }
    }
}
