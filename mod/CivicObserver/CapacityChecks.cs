using System;
using System.Linq;

namespace CivicObserver
{
    internal static class CapacityChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            for (int j = 0; j < 16; j++)
                check(Enumerable.Range(0,312).Select(k => CapacityStudy.Slot(j,k)).OrderBy(k => k)
                    .SequenceEqual(Enumerable.Range(0,312)), "every loan condition and its control appears once");
            var o = new DebtOffer { Day = 8, Home = 1, Wallet = 0, Bank = 32, Earned = 16, Missed = 3 };
            o.Price[0] = 6;
            o.Price[1] = 8;
            o.Stock[0] = o.Stock[1] = 1;
            foreach (int fee in new[] { 0, 1, 4 })
            {
                foreach (bool swap in new[] { false, true })
                {
                    o.Swap = swap;
                    var joint = SequenceStudy.Offer(o, "none", "capJoint", fee);
                    string low = swap ? "south" : "north";
                    string high = swap ? "north" : "south";
                    if (fee == 1)
                    {
                        check(CapacityStudy.Gate(joint, o, "capBase", 0).Key == SequenceStudy.Gate(joint,0).Key,
                            "base reproduces prior decision");
                        var stress = CapacityStudy.Gate(joint, o, "capMath", 1);
                        check(stress.Prompt.Contains(low+" short 7 / paid, left 9") &&
                            stress.Prompt.Contains(high+" short 9 / paid, left 7") &&
                            stress.Prompt.Contains("Waiting leaves 0 / 16") &&
                            stress.Prompt.Contains("No guaranteed future pay") &&
                            !stress.Prompt.Contains("next wage is exactly"), "conditional examples, no future information");
                    }
                    foreach (int pay in new[] { 0, 8, 16 })
                        foreach (string labels in CapacityStudy.Labels)
                            foreach (int rotation in new[] { 0, 1 })
                            {
                                var q = CapacityStudy.Describe(joint,o,fee,true,true,labels,rotation,pay);
                                string[] options = LocalModel.Options(q.Question);
                                check(q.Labels[0] == options[rotation] && DecisionClient.Key(q.Question) == "BothStores" &&
                                    q.State.Contains("next wage is exactly "+pay+",") &&
                                    !q.Prompt.Contains("No guaranteed future pay") &&
                                    q.Prompt.Contains("debt "+(8+fee)+" due") &&
                                    q.State.Contains("Waiting leaves "+pay+"."), "same facts across labels and placement");
                                q.Pick = options[0];
                                check(CapacityStudy.Accepts(q), "first meaning accepts regardless of position");
                                q.Pick = options[1];
                                check(!CapacityStudy.Accepts(q), "second meaning declines regardless of position");
                                if (pay == 8 && fee == 1)
                                    check(q.State.Contains(low+" paid, left 1") && q.State.Contains(high+" short 1"),
                                        "one store permits full repayment and one does not");
                            }
                }
            }
            o.Swap = false;
            for (int wallet = 0; wallet < 6; wallet++)
                for (int shop=0; shop<2; shop++)
                {
                    o.Wallet = wallet;
                    check(CapacityStudy.Balance(o,shop,0,0) < 0 && CapacityStudy.Balance(o,shop,16,4) >= 0,
                        "low pay guarantees a shortfall and high pay covers either loan");
                }
            var batch = CapacityStudy.Create(2);
            int coded = 0;
            while (!batch.Done)
            {
                var q = batch.Current;
                string pick = SequenceChecks.Choose(q);
                if (q.Question == LocalModel.Question.LoanAB)
                {
                    pick = pick == "take" ? "a" : "b";
                    coded++;
                }
                batch.Apply(new ModelAnswer { Selection = pick });
            }
            check(batch.Failure == null && batch.Arm == 26 && coded > 0 &&
                batch.Markets[2].Work.Workers.Select(w => w.Opening).SequenceEqual(CapacityStudy.Wallets),
                "anonymous offers reach the normal purchase code with rotated menus");
            for (int k = 2; k < batch.Arm; k++)
            {
                var m = batch.Markets[k];
                var peer = batch.Markets[k-(k-2)%6];
                check(m.Book.Audit() && m.Book.Bank == peer.Book.Bank && m.Book.Eaten == peer.Book.Eaten &&
                    Enumerable.Range(0,4).All(h => m.Book.Cash(h) == peer.Book.Cash(h) &&
                        m.Book.Owed(h) == peer.Book.Owed(h)), "rendering capacity never settles a loan");
                for (int d=0; d<8; d++)
                {
                    var x=m.History[d];
                    var y=peer.History[d];
                    check(x.Bank==y.Bank && x.Wholesale==y.Wholesale &&
                        Enumerable.Range(0,4).All(h=>x.Homes[h].Debt == y.Homes[h].Debt &&
                            x.Homes[h].Seller == y.Homes[h].Seller && x.Homes[h].Spent == y.Homes[h].Spent &&
                            x.Homes[h].Borrowed == y.Homes[h].Borrowed && x.Homes[h].Cash == y.Homes[h].Cash),
                        "identical scripted decisions preserve every day's household payments");
                }
            }
        }
    }
}
