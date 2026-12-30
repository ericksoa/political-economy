namespace CivicObserver
{
    // The claim is about evidence, never a synthetic balancing entry.
    internal static class ReceiptRules
    {
        internal static bool Include(long? debit, long? shopping)
        {
            return debit > 0 || shopping > 0;
        }

        internal static bool NewRecord(bool presentLastSample, bool sameRecord)
        {
            return !presentLastSample || !sameRecord;
        }

        internal static string Channel(bool outside, bool company, bool lease)
        {
            if (outside && lease) return "Conflict";
            if (outside) return "Outside";
            if (company && lease) return "Local site";
            return company ? "Company" : "Unclassified";
        }

        internal static bool LocalMatch(bool conflict, string channel, bool recorded,
            long? debit, long? credit, long? stockOut, long? shopping, long? goods, int amount)
        {
            return !conflict && channel == "Local site" && recorded && debit > 0 && credit == debit &&
                amount > 0 && stockOut == amount && shopping == debit && goods > 0;
        }

        internal static string Verdict(bool conflict, string channel, bool recorded,
            long? debit, long? credit, long? stockOut, long? shopping, long? goods, int amount)
        {
            if (LocalMatch(conflict, channel, recorded, debit, credit, stockOut, shopping, goods, amount))
                return "Local record and amounts agree";
            if (conflict || channel == "Conflict") return "Unresolved / mixed evidence";
            if (!debit.HasValue || debit <= 0) return "Unresolved / no measured debit";
            if (channel == "Outside")
                return "Outside target / recipient unverified";
            if (!credit.HasValue) return "Unresolved / no target cash reading";
            if (credit != debit) return "Unresolved / cash gap " + Purchase.Signed(debit - credit);
            if (!recorded) return "Cash matches / request only";
            if (amount <= 0 || !stockOut.HasValue || stockOut != amount)
                return "Cash matches / check stock";
            if (!shopping.HasValue || shopping != debit || !goods.HasValue || goods <= 0)
                return "Cash matches / check household";
            return "Amounts agree / site unknown";
        }
    }
}
