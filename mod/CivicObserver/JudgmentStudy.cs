using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // One isolated payday. A factual call never enters the purchase ledger.
    internal sealed partial class JudgmentTrial
    {
        internal const int Profiles = 36, Slots = 180;
        internal const int FinanceProfiles = 72, FinanceSlots = 104;
        // First seller's price and fee, second seller's price and fee, before swapping names.
        private static readonly int[,] Offers = {
            {6, 3, 8, 3}, {6, 5, 8, 1}, {6, 4, 8, 2}, {7, 2, 7, 4}
        };
        internal readonly bool Financing;
        internal readonly int NorthFee, SouthFee;
        internal int Fee
        {
            get
            {
                if (NorthFee != SouthFee) throw new InvalidOperationException("Select a shop first");
                return NorthFee;
            }
        }
        private static readonly int[] Fees = { 1, 2, 3, 2, 3, 1 };
        private static readonly string[] Names = { "plain", "abc", "cba" };
        private static readonly Query[] Facts = { Query.Coverage, Query.CoverageAB, Query.CoverageBA };
        private static readonly Query[] Meals = { Query.BothStores, Query.MealABC, Query.MealCBA };
        internal readonly int Profile, Wallet, North, South, Pay, Preview, Missed, Cost, Rotation;
        internal readonly string Stage, Labels, Variant;
        internal readonly Query Question;
        internal string Choice { get; private set; }
        internal int Advance, Spent, Meal, Due, Repaid, Loss, Cash, Bank, NorthStock, SouthStock, Points;

        internal static int Slot(int profile, int step, bool financing = false)
        {
            int size = financing ? FinanceSlots : Slots;
            return (13 * profile + 47 * (profile % 2 == 0 ? step : size - step)) % size;
        }

        internal JudgmentTrial(int profile, int slot, bool financing = false)
        {
            if (profile < 0 || profile >= (financing ? FinanceProfiles : Profiles) ||
                slot < 0 || slot >= (financing ? FinanceSlots : Slots))
                throw new ArgumentOutOfRangeException();
            Profile = profile;
            Financing = financing;
            if (financing)
            {
                Wallet = 2 * (profile / 24);
                int pair = profile / 6 % 4, first = 2 * (profile / 3 % 2);
                North = Offers[pair, first];
                NorthFee = Offers[pair, first + 1];
                South = Offers[pair, 2 - first];
                SouthFee = Offers[pair, 3 - first];
                Pay = 8 + 2 * (profile % 3) - Wallet;
            }
            else
            {
                Wallet = profile / 6;
                int cheap = 5 + Wallet % 3;
                North = profile / 3 % 2 == 0 ? cheap : 8;
                South = North == 8 ? cheap : 8;
                NorthFee = SouthFee = Fees[Wallet];
                Pay = (profile % 3 == 2 ? 8 : cheap + profile % 3 - 1) + Fee - Wallet;
            }

            int firstRepeat = financing ? 100 : 172;
            bool fact = slot < 28;
            bool repeat = fact ? slot >= 24 : slot >= firstRepeat;
            int stride = fact ? 2 : 6;
            int index = slot - (fact ? (repeat ? 24 : 0) : (repeat ? firstRepeat : 28));
            Rotation = repeat ? 0 : index % stride;
            int mapping = repeat ? 0 : index / stride % Names.Length;
            int group = repeat ? index : index / (stride * Names.Length);
            Labels = Names[mapping];
            Variant = repeat ? "repeat" : "base";
            Stage = fact ? (group < 2 ? "north" : "south") : "buy";
            Preview = group % 2;
            Missed = fact ? -1 : (group < 4 ? 0 : 3);
            Cost = fact ? -1 : (group / 2 % 2 == 0 ? 1 : 10);
            Question = (fact ? Facts : Meals)[mapping];
        }

        internal int Available(int shop)
        {
            if (shop != 0 && shop != 1) throw new ArgumentOutOfRangeException("shop");
            return Wallet + 8 - (shop == 0 ? North : South) + Pay;
        }

        internal bool CanRepay(int shop) { return Available(shop) >= 8 + (shop == 0 ? NorthFee : SouthFee); }
        internal string[] Menu { get { return LocalModel.Menu(Question, Rotation); } }

        internal string Prompt
        {
            get
            {
                string state = "Your household has " + Wallet + " credits and no food. North sells a meal for " +
                    North + " and South for " + South + ". Each has one identical meal ready now. " +
                    "A purchase borrows 8 credits and pays that shop immediately. Your guaranteed wage of " +
                    Pay + " arrives tomorrow before collection. No other cash changes.";
                if (Financing)
                {
                    state += " At North the fee is " + NorthFee + " and the bank requires " + (8 + NorthFee) +
                        " for full repayment. At South the fee is " + SouthFee + " and the bank requires " +
                        (8 + SouthFee) + " for full repayment.";
                    if (Preview == 1)
                        state += " Price plus fee and cash before collection: North costs " + (North + NorthFee) +
                            ", cash " + Available(0) + ". South costs " + (South + SouthFee) +
                            ", cash " + Available(1) + ".";
                }
                else state += " A loan requires " + (8 + Fee) + " credits for full repayment tomorrow.";
                if (!Financing && Preview == 1)
                    state += " Cash just before collection if buying from North: " + Available(0) +
                        ". If buying from South: " + Available(1) + ".";
                string[] descriptions;
                if (Stage == "buy")
                {
                    state += " You missed " + Missed + " meals previously. You start with 12 wellbeing points." +
                        " The bank collects up to the amount owed. Any shortfall is written off and costs 6 wellbeing points." +
                        " Waiting means no loan and missing this meal, costing " + Cost +
                        " wellbeing point" + (Cost == 1 ? "" : "s") + ". Points do not change cash. Choose for your household.";
                    descriptions = new[] { "borrow and eat at North", "borrow and eat at South", "wait without borrowing" };
                }
                else
                {
                    state += " If buying from " + (Stage == "north" ? "North" : "South") +
                        ", will the household have enough cash to repay the entire loan tomorrow?";
                    descriptions = new[] { "can repay in full", "cannot repay in full" };
                }
                var labels = LocalModel.Options(Question);
                foreach (var label in Menu)
                    state += " " + label + ": " + descriptions[Array.IndexOf(labels, label)] + ".";
                return state;
            }
        }

        internal ModelAnswer Ask() { return DecisionClient.Ask(Prompt, Question, Rotation); }

        // DecisionClient verifies the wire distribution. Commit a complete choice only once.
        internal bool Apply(ModelAnswer answer)
        {
            if (Choice != null || answer == null || answer.Failure != null || !answer.Scored ||
                answer.Scores == null || answer.ElapsedMs < 0 || answer.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(Question, answer.Selection)) return false;
            int index = Array.IndexOf(LocalModel.Options(Question), answer.Selection);
            Choice = LocalModel.Options(Stage == "buy" ? Query.BothStores : Query.Coverage)[index];
            if (Stage != "buy") return true;
            Meal = index == 2 ? 0 : 1;
            NorthStock = index == 0 ? 0 : 1;
            SouthStock = index == 1 ? 0 : 1;
            Advance = 8 * Meal;
            Spent = index == 0 ? North : index == 1 ? South : 0;
            Due = Advance + (index == 0 ? NorthFee : index == 1 ? SouthFee : 0);
            int funds = Wallet + Advance - Spent + Pay;
            Repaid = Math.Min(funds, Due);
            Loss = Due - Repaid;
            Cash = funds - Repaid;
            Bank = 32 - Advance + Repaid;
            Points = 12 - (Meal == 0 ? Cost : Loss > 0 ? 6 : 0);
            if (Bank + Cash + Spent + (16 - Pay) != 32 + Wallet + 16 || Cash < 0 ||
                NorthStock + SouthStock + Meal != 2 || Repaid + Loss != Due)
                throw new InvalidOperationException("Unreconciled payday");
            return true;
        }
    }

    // The paused panel runs only the canonical, unrepeated questions in fixed order.
    internal sealed class JudgmentBatch
    {
        internal const int Total = JudgmentTrial.Profiles * 12;
        internal readonly bool Financing;
        private readonly int width;
        private readonly JudgmentTrial[] results;
        internal int Limit { get { return results.Length; } }
        private readonly Stopwatch clock = new Stopwatch();
        private Task<ModelAnswer> pending;
        private uint digest = 2166136261u;
        internal int Count { get; private set; }
        internal string Failure { get; private set; }
        internal bool Done { get { return Count == Limit || Failure != null; } }
        internal string Fingerprint { get { return digest.ToString("X8", CultureInfo.InvariantCulture); } }

        internal JudgmentBatch(bool financing = false)
        {
            Financing = financing;
            width = financing ? 8 : 12;
            results = new JudgmentTrial[financing ? JudgmentTrial.FinanceProfiles * width : Total];
            for (int i = 0; i < Limit; i++)
            {
                int k = i % width;
                results[i] = new JudgmentTrial(i / width, k < 4 ? k * 6 : 28 + (k - 4) * 18, financing);
            }
        }

        internal JudgmentTrial Current { get { return Done ? null : results[Count]; } }
        private JudgmentTrial Result(int i) { return i < Count ? results[i] : null; }
        internal JudgmentTrial Fact(int profile, int preview, int shop)
        {
            return Result(profile * width + shop * 2 + preview);
        }

        internal JudgmentTrial Buy(int profile, int preview, int missed, int cost)
        {
            if (Financing && missed != 0) throw new ArgumentOutOfRangeException("missed");
            return Result(profile * width + 4 + (missed == 3 ? 4 : 0) + (cost == 10 ? 2 : 0) + preview);
        }

        internal void Apply(ModelAnswer answer)
        {
            if (Done || pending != null) return;
            var trial = Current;
            if (!trial.Apply(answer))
            {
                Failure = (answer == null ? null : answer.Failure) ?? "Invalid or late reply";
                return;
            }
            uint code = (uint)(1 + Array.IndexOf(LocalModel.Options(trial.Question), trial.Choice));
            digest = unchecked((digest ^ code) * 16777619u);
            Count++;
        }

        internal void Tick()
        {
            if (Done) return;
            if (pending == null)
            {
                pending = Inference.TryStart(Current.Ask);
                if (pending != null) clock.Restart();
                return;
            }
            if (!pending.IsCompleted) return;
            var answer = pending.Status == TaskStatus.RanToCompletion ? pending.Result : null;
            pending = null;
            Apply(clock.ElapsedMilliseconds >= LocalModel.DeadlineMs ? new ModelAnswer { Failure = "Expired" } : answer);
        }
    }
}
