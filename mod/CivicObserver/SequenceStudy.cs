using System;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // All six paths use the same contract and the same three original descriptions.
    internal static class SequenceStudy
    {
        internal static readonly string[] Paths =
            { "oldJoint", "oldSplit", "nowJoint", "nowSplit", "shortJoint", "shortSplit" };
        internal static readonly string[] Styles = { "old", "now", "short" };
        internal static readonly int[] Wallets = { 6, 10, 18, 22 };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0 || CapacityStudy.Includes(path); }
        internal static bool Split(string path) { return CapacityStudy.Includes(path) ? path != "capJoint" : Array.IndexOf(Paths, path) % 2 == 1; }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }

        internal static FirmRequest Offer(DebtOffer o, string policy, string path, int fee)
        {
            if (CapacityStudy.Includes(path)) return PriceStudy.Question(o, policy, "shortForm", fee);
            int i = Array.IndexOf(Paths, path);
            if (i < 0) throw new ArgumentException("Unknown sequence path");
            return PriceStudy.Question(o, policy, PriceStudy.Paths[i/2], fee);
        }

        // This is an intention only. Nothing moves until a valid seller reply.
        // Show both full options in the same relative order as the joint question.
        internal static FirmRequest Gate(FirmRequest joint, int gateOrder)
        {
            if (joint.Labels.Length != 3 || joint.Stage != "loan")
                throw new ArgumentException("Expected two funded shops");
            var labels = LocalModel.Options(joint.Question);
            string facts = joint.State + " The two available purchases are:";
            foreach (var label in joint.Labels)
            {
                if (label == "wait") continue;
                facts += " " + label + " " + joint.Option(Array.IndexOf(labels, label)) + ".";
            }
            return new FirmRequest(joint.Day, "loanGate", joint.Actor, gateOrder, Query.LoanGate, facts,
                "accepts the loan and buys one meal now, choosing the store next", joint.Option(2));
        }

        internal static FirmRequest Store(FirmRequest joint)
        {
            if (joint.Labels.Length != 3 || joint.Stage != "loan")
                throw new ArgumentException("Expected two funded shops");
            bool swap = joint.Question == Query.SwappedStores;
            return new FirmRequest(joint.Day, "loanStore", joint.Actor, joint.Rotation,
                swap ? Query.SwapBuy : Query.BuyHere,
                joint.State + " You have decided to buy one ration now. Choose the store.",
                joint.Option(0), joint.Option(1));
        }

        internal static int Slot(int profile, int k)
        {
            return (profile*13 + (profile%2 == 0 ? k : 192-k)*37) % 192;
        }
    }

    internal sealed partial class FirmMarket
    {
        private bool StillOffered(DebtOffer o, FirmDay day)
        {
            if (o.Day != day.Day || o.Wallet != Book.Cash(o.Home) || o.Bank != Book.Bank ||
                Book.Owed(o.Home) != 0 || Book.WrittenOff(o.Home) != 0 ||
                day.Homes[o.Home].Seller != "none" || o.Discount != Discount(o.Home) ||
                Book.Treasury < o.Discount || Book.Bank < FoodLedger.LoanPrincipal) return false;
            for (int i = 0; i < 2; i++)
                if (o.Price[i] != day.Shops[i].Price || o.Stock[i] != Book.Stock(i)) return false;
            return true;
        }
    }
}
