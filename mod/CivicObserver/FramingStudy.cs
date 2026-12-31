using System;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class FramingStudy
    {
        internal static readonly string[] Paths = { "classic", "current", "omitCash", "bundle", "brief", "loanFields" };
        private static readonly int[] Masks = { 0, 15, 14, 13, 11, 16 };
        internal static readonly int[] Wallets = { 5, 11, 17, 23 };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || PriceStudy.Includes(path); }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }

        // 37 is coprime to 105, so every case sees the complete grid once.
        internal static int Slot(int j, int k)
        {
            return (17*j + 37*(j % 2 == 0 ? k : 105-k)) % 105;
        }

        internal static int Mask(string path)
        {
            int index = Array.IndexOf(Paths, path);
            if (index < 0) throw new ArgumentException("Unknown loan description");
            return Masks[index];
        }

        // Bits 0..3 independently change the cash calculation, placement of
        // loan terms, explanation of waiting, and remaining context. Endpoints
        // are compared with the actual original question builders at runtime.
        private static string Action(DebtOffer o, int shop, int mask, int fee)
        {
            int cost = o.Price[shop] - o.Discount;
            int balance = o.Wallet + 8 - cost;
            if (mask == 16)
                return "meal = 1, price = " + cost + ", stock = " + o.Stock[shop] +
                    ", loan = 8, fee = " + fee + ", due = " + (8 + fee) + ", cash after = " + balance;
            int bits = Bits(mask);
            string left = (bits & 1) == 0 ? "" : ", leaving " + balance + " cash";
            if ((bits & 2) == 0)
                return "buys one ration for " + cost + " from your wallet (" + o.Price[shop] +
                    " posted), " + o.Stock[shop] + " on hand" + left;
            return "borrows 8 and buys one meal for " + cost + left +
                (mask == 18 ? ". Total owed " : ". Fee " + fee + ", total owed ") +
                (8 + fee) + ". Stock " + o.Stock[shop];
        }

        private static int Bits(int mask)
        {
            if (mask == 17 || mask == 20) return 0;
            if (mask == 18 || mask == 19) return 15;
            return mask;
        }

        private static string Context(DebtOffer o, string policy, int mask, int fee)
        {
            if (mask == 16)
                return "Need = 1 meal today. Cash = " + o.Wallet + ". Food = 0. Days before any income = " +
                    (9-o.Day) + " including today. Missed meals = " + o.Missed + ". Earned = " + o.Earned +
                    ". Tax paid = " + o.Tax + ". Discount already applied = " + o.Discount +
                    ". Future pay uncertain. One loan per term. Waiting preserves eligibility. " +
                    "Due next opening after wages before tax. Collect available cash. Write off any shortfall " +
                    "and block borrowing for that term.";
            int bits = Bits(mask);
            bool modern = (bits & 8) != 0;
            string state = "Your household needs one meal today. You have " + o.Wallet +
                " credits, no food and no further income for " + (9 - o.Day) +
                " days including today. Prior missed meals " + o.Missed + ". ";
            if (modern)
                state += "Earned " + o.Earned + " this term. Tax paid " + o.Tax +
                    ". Prices include your discount of " + o.Discount + ". No guaranteed future pay.";
            else
                state += "Other shoppers compete for stock. A ration from either store covers today's meal." +
                    (mask == 20 ? "" : " Budget for later days.") + " Policy " + policy +
                    ". Tax already paid " + o.Tax + ". Your food discount is " + o.Discount +
                    " per ration. Earned " + o.Earned + " this term. No guaranteed future pay.";
            if ((bits & 4) != 0)
                state += " If you borrow, no more loans this term. A refusal leaves you eligible.";
            if ((bits & 2) == 0)
                state += " Choosing a store borrows 8 and buys the meal. You owe " + (8 + fee) +
                    " at the next opening." + (mask == 17 ? " This includes a fee of " + fee + "." : "");
            if (modern)
                return state + " At next opening after wages and before tax the bank collects what you owe from cash above 0." +
                    " Any shortfall is written off and blocks new borrowing that term.";
            if ((bits & 2) != 0) state += " Repayment is due at the next opening.";
            return state + " If you cannot repay, the bank takes available cash, writes off the rest and blocks borrowing then.";
        }

        internal static FirmRequest Question(DebtOffer o, string policy, int mask, int fee, bool rotate)
        {
            if (mask < 0 || mask > 20 || (fee != 0 && fee != 1 && fee != 4))
                throw new ArgumentException("Unknown framing treatment");
            bool north = o.Advance("eight", 0) > 0;
            bool south = o.Advance("eight", 1) > 0;
            if (!north && !south) return null;
            bool both = north && south;
            int order = rotate ? (o.Rotation + 1) % (both ? 3 : 2) : o.Rotation;
            string state = Context(o, policy, mask, fee);
            string wait = mask == 16 ? "meal = 0, loan = 0, fee = 0, due = 0, cash after = " + o.Wallet :
                (Bits(mask) & 4) == 0 || mask == 19 ? "saves cash and misses today's meal" :
                "declines the loan, keeps current cash and misses today's meal";
            if (both)
                return new FirmRequest(o.Day, "loan", o.Home, order, o.Swap ? Query.SwappedStores : Query.BothStores,
                    state, Action(o, 0, mask, fee), Action(o, 1, mask, fee), wait);
            return new FirmRequest(o.Day, "loan", o.Home, order, north != o.Swap ? Query.NorthOnly : Query.SouthOnly,
                state, Action(o, north ? 0 : 1, mask, fee), wait);
        }
    }

    internal sealed partial class FirmMarket
    {
        private FirmRequest FramingLoan(FirmDay day, DebtOffer offer)
        {
            var request = PriceStudy.Includes(Election.Path) ? PriceStudy.Question(offer, Policy, Election.Path, 1) :
                FramingStudy.Question(offer, Policy, FramingStudy.Mask(Election.Path), 1, false);
            if (request == null) return null;
            var classic = FramingStudy.Question(offer, Policy, 0, 1, false);
            var current = FramingStudy.Question(offer, Policy, 15, 1, false);
            var old = Shop(day, offer.Home, false, true);
            if (old == null || classic.Key != old.Key || current.Key != offer.Question("eight").Key)
                throw new InvalidOperationException("Loan description control changed");
            return request;
        }
    }
}
