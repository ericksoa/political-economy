using System;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class CapacityStudy
    {
        internal static readonly string[] Paths =
            { "capJoint", "capBase", "capWords", "capMath", "capBoth", "capCodes" };
        internal static readonly int[] Wallets = { 4, 12, 19, 21 };
        internal static readonly string[] Labels = { "prior", "plain", "ab", "ba" };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0; }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }

        internal static int Slot(int profile, int step)
        {
            return (17*profile + 37*(profile%2 == 0 ? step : 312-step)) % 312;
        }

        internal static Query Menu(string labels)
        {
            switch (labels)
            {
                case "prior": return Query.LoanGate;
                case "plain": return Query.BorrowOrDecline;
                case "ab": return Query.LoanAB;
                case "ba": return Query.LoanBA;
                default: throw new ArgumentException("Unknown loan labels");
            }
        }

        // Action meanings attach to canonical positions before menu rotation.
        internal static bool Accepts(FirmRequest gate)
        {
            if (gate.Stage != "loanGate" || !LocalModel.Permitted(gate.Question, gate.Pick))
                throw new InvalidOperationException("Invalid loan intention");
            return gate.Pick == LocalModel.Options(gate.Question)[0];
        }

        // Neither a prediction of income nor a posting to the lender.
        internal static int Balance(DebtOffer o, int shop, int pay, int fee)
        {
            return o.Wallet + o.Discount + 8 - o.Price[shop] + pay - (8 + fee);
        }

        private static string Outcome(DebtOffer o, int shop, int pay, int fee)
        {
            int net = Balance(o, shop, pay, fee);
            return net < 0 ? "short " + (-net) : "paid, left " + net;
        }

        internal static FirmRequest Gate(FirmRequest joint, DebtOffer o, string path, int rotation)
        {
            if (!Includes(path) || path == "capJoint") throw new ArgumentException("Not a split market");
            bool words = path == "capWords" || path == "capBoth" || path == "capCodes";
            bool math = path == "capMath" || path == "capBoth" || path == "capCodes";
            return Describe(joint, o, 1, words, math, path == "capCodes" ? "ab" : "prior", rotation, null);
        }

        // Only isolated last-day profiles have a known paycheck. A market gets
        // two conditional examples without looking up any future employer.
        internal static FirmRequest Describe(FirmRequest joint, DebtOffer o, int fee, bool words,
            bool math, string labels, int rotation, int? certainPay)
        {
            if (certainPay.HasValue && (o.Day != 8 || certainPay < 0))
                throw new ArgumentException("Only a last-day test may specify pay");
            var prior = SequenceStudy.Gate(joint, rotation);
            string state = prior.State;
            if (certainPay.HasValue)
            {
                const string unknown = "No guaranteed future pay.";
                if (!state.Contains(unknown)) throw new InvalidOperationException("Unexpected income wording");
                state = state.Replace(unknown, "Your next wage is exactly " + certainPay.Value +
                    ", received before collection. After today's choice only this wage changes cash before collection.");
            }
            if (math)
            {
                var names = LocalModel.Options(joint.Question);
                state += certainPay.HasValue ? " After collection:" :
                    " If no other spending, after collection with pay 0 / 16 (examples only):";
                foreach (string label in joint.Labels)
                {
                    int shop = Array.IndexOf(names, label);
                    if (shop < 0 || shop >= 2) continue;
                    state += " " + label + " " + Outcome(o, shop, certainPay ?? 0, fee);
                    if (!certainPay.HasValue) state += " / " + Outcome(o, shop, 16, fee);
                    state += ".";
                }
                state += certainPay.HasValue ? " Waiting leaves " + (o.Wallet + certainPay.Value) + "." :
                    " Waiting leaves " + o.Wallet + " / " + (o.Wallet + 16) + ".";
            }
            return new FirmRequest(o.Day, "loanGate", o.Home, rotation, Menu(labels), state,
                words ? "one meal now, loan 8, debt " + (8+fee) + " due next opening" : prior.Option(0),
                words ? "no meal now, loan 0, debt 0 due next opening" : prior.Option(1));
        }
    }
}
