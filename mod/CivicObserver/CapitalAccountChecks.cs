using System;

namespace CivicObserver
{
    internal static class CapitalAccountChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            var firm = new CapitalAccount();
            check(!firm.RecordSale() && !firm.RecordPurchase() && !firm.RecordDividend(1) &&
                !firm.Open(0, 0, 0, false) && !firm.Open(2, 0, 0, false) &&
                !firm.Open(1, -1, -24, false) && !firm.Open(1, 3, 72, false) &&
                !firm.Open(1, 0, 1, false) && !firm.Open(1, 1, 23, false) &&
                !firm.Open(1, 2, 97, false) && !firm.Open(1, 0, 0, true) && firm.Term == 0,
                "only a consecutive term with paid work in range and available equipment can open");
            check(firm.Open(1, 2, 72, false) && firm.Profit == -72 && firm.NetCash == -72 &&
                firm.Retained == -72 && firm.Revenue == 0 && firm.SaleDue == 120 &&
                !firm.Open(1, 0, 0, false) && !firm.CanInvest && firm.DistributionLimit == 0,
                "wages are an expense before the first buyer pays");
            check(firm.RecordSale() && !firm.RecordSale() && firm.SaleDue == 0 &&
                firm.Revenue == 120 && firm.Profit == 48 && firm.DistributionLimit == 24 &&
                !firm.RecordDividend(0) && !firm.RecordDividend(-1) && !firm.RecordDividend(25) &&
                firm.RecordDividend(10) && firm.DistributionLimit == 14 && !firm.RecordDividend(15) &&
                firm.RecordDividend(14) && !firm.RecordDividend(1) && firm.Dividends == 24,
                "one sale and one shared dividend allowance across owners");
            check(firm.CanInvest && firm.RecordPurchase() && !firm.RecordPurchase() &&
                firm.Active && firm.Life == 2 && firm.Investment == 24 && firm.BookValue == 24 &&
                firm.NetCash == 0 && firm.Retained == 24 && firm.Profit == 48 && firm.Depreciation == 0,
                "exactly funded investment exchanges cash for equipment without expensing it");
            check(!firm.Open(3, 0, 0, true) && !firm.Open(2, 2, 48, false) &&
                !firm.Open(2, 2, 48, true) && firm.Term == 1 && firm.Revenue == 120 && firm.Life == 2,
                "invalid terms cannot age equipment or reclaim the automated slot");
            check(firm.Open(2, 0, 0, false) && !firm.RecordSale() && firm.Revenue == 0 &&
                firm.Investment == 0 && firm.Dividends == 0 && firm.Depreciation == 12 &&
                firm.Profit == -12 && firm.Retained == 12 && firm.NetCash == 0 && firm.BookValue == 12 &&
                firm.Active && firm.Life == 1 && firm.DistributionLimit == 0,
                "idle equipment still depreciates and zero reports cannot be sold");
            check(firm.Open(3, 1, 48, true) && !firm.Active && firm.Life == 0 && firm.BookValue == 0 &&
                firm.Depreciation == 12 && firm.Profit == -60 && firm.RecordSale() &&
                firm.Revenue == 120 && firm.Profit == 60 && firm.Retained == 72 && firm.NetCash == 72 &&
                firm.RecordPurchase() && firm.BookValue == 24 && firm.NetCash == 48 && firm.Retained == 72,
                "last service sells both reports and permits replacement for next term");
            check(firm.Open(4, 0, 0, true) && firm.RecordSale() && firm.Revenue == 60 &&
                firm.Profit == 48 && firm.NetCash == 108 && firm.Retained == 120 && !firm.CanInvest &&
                firm.Open(5, 0, 0, false) && !firm.RecordPurchase() && firm.Retained == 108 &&
                !firm.Open(6, 0, 0, true) && firm.Open(6, 2, 96, false) && firm.Depreciation == 0,
                "machine-only sale, expiry without a sale and restoration of both human slots");

            firm = new CapitalAccount();
            check(firm.Open(1, 1, 32, false) && firm.Open(2, 1, 24, false) && firm.NetCash == -56 &&
                firm.RecordSale() && firm.Profit == 36 && firm.Retained == 4 && !firm.CanInvest &&
                firm.DistributionLimit == 4 && !firm.RecordDividend(5) && firm.RecordDividend(4) &&
                firm.NetCash == 0 && firm.Retained == 0,
                "an unsold report expires but its wage loss limits later payouts");
            check(firm.Open(3, 1, 35, false) && firm.RecordSale() && firm.DistributionLimit == 12 &&
                firm.RecordPurchase() && firm.Retained == 25 && firm.DistributionLimit == 1 &&
                firm.RecordDividend(1) && firm.NetCash == 0 && firm.Retained == firm.BookValue &&
                firm.DistributionLimit == 0,
                "whole-unit dividends round down and cannot draw on equipment value");
        }
    }
}
