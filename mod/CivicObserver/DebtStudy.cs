using System;
using System.Collections.Generic;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class DebtStudy
    {
        internal static readonly string[] Paths =
            { "eight", "gap", "zero8", "zeroGap", "keep8", "keepGap", "both8", "bothGap", "cashonly" };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || FramingStudy.Includes(path); }
        internal static bool Active(int term, int day) { return term > 2 || (term == 2 && day > 1); }
        internal static bool Gap(string path)
        {
            return path == "gap" || path == "zeroGap" || path == "keepGap" || path == "bothGap";
        }
        internal static int Fee(string path)
        {
            return path == "zero8" || path == "zeroGap" || path == "both8" || path == "bothGap" ? 0 : 1;
        }
        internal static int Protection(string path)
        {
            return path == "keep8" || path == "keepGap" || path == "both8" || path == "bothGap" ? 8 : 0;
        }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }
    }

    // A loan offer observes the remaining shelf, the assigned discount and
    // the bank at this turn. It cannot use later purchases or repayments.
    internal sealed class DebtOffer
    {
        internal int Day, Home, Wallet, Bank, Discount, Earned, Missed, Tax, Rotation;
        internal bool Swap;
        internal readonly int[] Price = new int[2], Stock = new int[2];

        internal int Advance(string path, int store)
        {
            int gap = Price[store] - Discount - Wallet;
            if (path == "cashonly" || gap <= 0 || Stock[store] <= 0) return 0;
            int principal = DebtStudy.Gap(path) ? gap : FoodLedger.LoanPrincipal;
            return principal <= Bank ? principal : 0;
        }

        private string Action(int shop, int advance, int fee, bool alternate)
        {
            int cost = Price[shop] - Discount;
            int left = Wallet + advance - cost;
            if (alternate)
                return "pays " + cost + " for one meal with a loan of " + advance +
                    ". Cash left " + left + ". Due " + (advance + fee) + " including fee " + fee +
                    ". Stock " + Stock[shop];
            return "borrows " + advance + " and buys one meal for " + cost + ", leaving " + left +
                " cash. Fee " + fee + ", total owed " + (advance + fee) + ". Stock " + Stock[shop];
        }

        internal FirmRequest Question(string path, bool alternate = false, bool rotate = false)
        {
            int north = Advance(path, 0), south = Advance(path, 1);
            if (north == 0 && south == 0) return null;
            int fee = DebtStudy.Fee(path);
            string state = "Your household needs one meal today. You have " + Wallet +
                " credits, no food and no further income for " + (9 - Day) +
                " days including today. Prior missed meals " + Missed + ". Earned " + Earned +
                " this term. Tax paid " + Tax + ". Prices include your discount of " + Discount +
                ". No guaranteed future pay. If you borrow, no more loans this term. A refusal leaves you eligible. " +
                (alternate ? "At next opening, after wages and before tax, repayment uses available money except the first " +
                    DebtStudy.Protection(path) + " credits. " :
                    "At next opening after wages and before tax the bank collects what you owe from cash above " +
                    DebtStudy.Protection(path) + ". ") +
                "Any shortfall is written off and blocks new borrowing that term.";
            const string wait = "declines the loan, keeps current cash and misses today's meal";
            bool both = north > 0 && south > 0;
            int order = rotate ? (Rotation + 1) % (both ? 3 : 2) : Rotation;
            if (both)
                return new FirmRequest(Day, "loan", Home, order, Swap ? Query.SwappedStores : Query.BothStores,
                    state, Action(0, north, fee, alternate), Action(1, south, fee, alternate), wait);
            return new FirmRequest(Day, "loan", Home, order, (north > 0) != Swap ? Query.NorthOnly : Query.SouthOnly,
                state, Action(north > 0 ? 0 : 1, north + south, fee, alternate), wait);
        }
    }

    internal sealed partial class FirmMarket
    {
        internal readonly List<DebtOffer> DebtSamples = new List<DebtOffer>();
        private bool HouseholdStudy { get { return Election != null && DebtStudy.Includes(Election.Path); } }

        private int ProtectionAtOpening(int h)
        {
            // The day-one loans which preceded the policy keep their original terms.
            if (TermNumber < 3 || (TermNumber == 3 && previousTerm.History[0].Homes[h].Borrowed != 0)) return 0;
            return DebtStudy.Protection(Election.Path);
        }

        private IEnumerable<FirmRequest> HouseholdCredit(FirmDay day, int h)
        {
            var offer = new DebtOffer { Day = day.Day, Home = h, Wallet = Book.Cash(h), Bank = Book.Bank,
                Discount = Discount(h), Earned = Book.Wages(h), Missed = missed[h], Tax = Book.Taxed(h),
                Rotation = rotation, Swap = swap };
            for (int i = 0; i < 2; i++)
            {
                offer.Stock[i] = Book.Stock(i);
                offer.Price[i] = day.Shops[i].Price;
            }
            string path = Election.Path;
            var request = FramingStudy.Includes(path) ? FramingLoan(day, offer) : offer.Question(path);
            if (request == null) yield break;
            if ((path == "eight" || path == "current" || path == "priceCurrent") && !DebtSamples.Exists(s => s.Home == h)) DebtSamples.Add(offer);
            var buyer = day.Homes[h];
            if (SequenceStudy.Includes(path))
            {
                Func<bool> valid = () => StillOffered(offer, day);
                if (SequenceStudy.Split(path) && request.Labels.Length == 3)
                {
                    var gate = CapacityStudy.Includes(path) ? CapacityStudy.Gate(request, offer, path, rotation) :
                        SequenceStudy.Gate(request, rotation);
                    gate.StillValid = valid;
                    yield return gate;
                    if (!CapacityStudy.Accepts(gate)) { buyer.Loan = "wait"; yield break; }
                    request = SequenceStudy.Store(request);
                }
                request.StillValid = valid;
            }
            yield return request;
            buyer.Loan = Physical(request.Pick);
            if (buyer.Loan == "wait") yield break;
            int shop = buyer.Loan == "north" ? 0 : 1;
            int principal = offer.Advance(path, shop);
            if (principal <= 0 || Book.Stock(shop) <= 0 || Book.Cash(h) != offer.Wallet || Book.Bank != offer.Bank)
                throw new InvalidOperationException("Stale or unfunded household loan");
            Post(Book.Borrow("draw." + day.Day + "." + h, h, principal, DebtStudy.Fee(path)));
            buyer.Borrowed = principal;
            if (!Sell(day, h, buyer.Loan) || (DebtStudy.Gap(path) && Book.Cash(h) != 0))
                throw new InvalidOperationException("Loan did not settle the chosen meal");
        }
    }
}
