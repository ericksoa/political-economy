using System;
using System.Collections.Generic;
using System.Globalization;

namespace CivicObserver
{
    // Two samples around one buying-system update. Missing observations remain null.
    internal struct Accounts
    {
        internal int? Payer, Seller, Stock;
        internal int Resources;
        internal uint Shopping, Day;
    }

    internal sealed class Purchase
    {
        internal Accounts Before, After;
        internal string Payer, Seller, Holder, Product, Clock;
        internal bool Bought, Online, Incomplete, Competing, SharedTarget;
        internal int Quantity;
        private List<string> competingTargets;

        // A household with several records has no single Seller to display. Its known
        // targets can still make another household's apparent match ambiguous.
        internal void NoteCompetingTarget(string target)
        {
            if (competingTargets == null) competingTargets = new List<string>();
            competingTargets.Add(target);
        }

        // One batch per buying update. All products draw on the same seller account.
        internal static void MarkShared(IEnumerable<Purchase> batch)
        {
            var first = new Dictionary<string, Purchase>(StringComparer.Ordinal);
            foreach (var p in batch)
            {
                if (p == null) continue;
                p.CheckTarget(first, p.Seller);
                if (p.competingTargets != null)
                    foreach (var target in p.competingTargets) p.CheckTarget(first, target);
            }
        }

        private void CheckTarget(Dictionary<string, Purchase> first, string target)
        {
            if (string.IsNullOrEmpty(target)) return;
            Purchase other;
            if (!first.TryGetValue(target, out other)) first.Add(target, this);
            else if (other != this) other.SharedTarget = SharedTarget = true;
        }

        internal static long? Change(int? from, int? to)
        {
            return (long?)to - from;
        }

        internal long? Debit { get { return Change(After.Payer, Before.Payer); } }
        internal long? Credit { get { return SharedTarget ? null : Change(Before.Seller, After.Seller); } }
        internal long? StockOut { get { return SharedTarget ? null : Change(After.Stock, Before.Stock); } }
        internal long ResourceGain { get { return (long)After.Resources - Before.Resources; } }
        internal long? ShoppingChange
        {
            get { return Before.Day == After.Day ? (long?)After.Shopping - Before.Shopping : null; }
        }

        internal bool HouseholdActivity
        {
            get { return ResourceGain > 0 || ShoppingChange > 0 || (Debit > 0 && Holder != null); }
        }

        internal bool CashMatched
        {
            get
            {
                return !Competing && !Incomplete && !SharedTarget && !string.IsNullOrEmpty(Holder) &&
                    !string.IsNullOrEmpty(Payer) && !string.IsNullOrEmpty(Seller) && Seller != Payer &&
                    Debit > 0 && Credit == Debit;
            }
        }

        // An unchanged record may still be awaiting removal. No transaction counter is inferred.
        internal bool Show(bool continuing)
        {
            return Competing || SharedTarget || HouseholdActivity || (Bought && (!continuing || Incomplete));
        }

        internal static bool SameRoster<T>(T[] before, T[] after)
        {
            if (before.Length != after.Length) return false;
            for (int i = 0; i < before.Length; ++i)
                if (Array.IndexOf(after, before[i]) < 0 || Array.IndexOf(before, before[i]) != i) return false;
            return true;
        }

        internal string Finding
        {
            get
            {
                if (Competing) return "Unresolved / competing records";
                if (Incomplete) return "Unresolved / incomplete identities";
                if (SharedTarget) return "Unresolved / shared target";
                if (!Bought)
                {
                    if (Holder == null) return "Unlinked household change";
                    return CashMatched ? "Cash matches / request only" : "Request only / seller unconfirmed";
                }
                if (string.IsNullOrEmpty(Holder) || string.IsNullOrEmpty(Payer) || string.IsNullOrEmpty(Seller) || Payer == Seller ||
                    string.IsNullOrEmpty(Product) || Quantity <= 0) return "Unresolved / invalid record";
                if (!Debit.HasValue || !Credit.HasValue || !StockOut.HasValue) return "Unresolved / missing account or stock";
                if (Debit <= 0) return "Record only / no net debit";
                if (Credit != Debit) return "Unresolved / cash gap " + Signed(Debit - Credit);
                if (StockOut != Quantity) return "Unresolved / stock differs";
                if (!ShoppingChange.HasValue) return "Unresolved / day changed";
                if (ShoppingChange != Debit || ResourceGain <= 0) return "Unresolved / household mismatch";
                return "Record, cash and stock agree";
            }
        }

        internal string Detail
        {
            get
            {
                if (SharedTarget) return "Shared target. Seller cash and stock hidden.";
                if (CashMatched)
                    return "Spent vs debit  " + Signed(ShoppingChange - Debit) +
                        "     Stock out vs amount  " + Signed(StockOut - Quantity);
                return Online ? "Online flag present. No verified payment." :
                    "No verified payment. A request is not a receipt.";
            }
        }

        internal static string Signed(long? delta)
        {
            return delta.HasValue ? delta.Value.ToString("+#,0;-#,0;0", CultureInfo.InvariantCulture) : "?";
        }

        internal static string Pair(int? from, int? to)
        {
            return (from.HasValue ? Observation.Amount(from) : "?") + "  ->  " +
                (to.HasValue ? Observation.Amount(to) : "?") + "    (" + Signed(Change(from, to)) + ")";
        }
    }
}
