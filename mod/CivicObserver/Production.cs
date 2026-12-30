using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace CivicObserver
{
    // Account IDs 0..23 are households. 24/25 are the two reporting projects'
    // companies. 26 is the client and 27 the equipment supplier.
    internal sealed class Production
    {
        internal sealed class Plant
        {
            internal string Name, Charter, Owners, Prior, Exposure, MachineReport, Action, Reason;
            internal int Human, Wages;
            internal int? NativeOutput { get; set; }
            internal bool Automated, Cooperative, Pending, Buy;
            internal readonly List<int> Founders = new List<int>();
            internal readonly List<int> Workers = new List<int>();
            internal readonly List<string> Receipts = new List<string>();
            internal readonly CapitalAccount Account = new CapitalAccount();
        }

        internal readonly Plant[] Plants = { new Plant(), new Plant() };
        internal readonly string Client, Supplier;
        internal readonly bool Enabled;
        internal readonly int[] Payouts;
        internal readonly string[] Events;
        internal string Status;
        internal int Calls, Tokens, Failed;
        private readonly string[] homes;
        private int round, director;
        private bool closed;
        internal string Model = LabChoice.HouseholdModel;
        private Task<ModelAnswer> decision;
        private Stopwatch timer;

        internal Production(string[] names, string[] labels, int[] wealth, bool enabled, bool cooperativeA)
        {
            homes = labels;
            Payouts = new int[labels.Length];
            Events = new string[labels.Length];
            Client = names[2];
            Supplier = names[3];
            Enabled = enabled;
            var ranking = new List<int>();
            for (int i = 0; i < wealth.Length; i++) ranking.Add(i);
            ranking.Sort((i, j) => wealth[i] == wealth[j] ? i.CompareTo(j) : wealth[j].CompareTo(wealth[i]));
            for (int i = 0; i < 2; ++i)
            {
                var p = Plants[i];
                p.Name = names[i];
                p.Cooperative = (i == 0) == cooperativeA;
                p.Charter = p.Cooperative ? "Worker owners" : "Investor owners";
                if (!p.Cooperative)
                {
                    p.Founders.Add(ranking[0]);
                    p.Founders.Add(ranking[1]);
                }
            }
        }

        internal void Open(int term, LaborMarket market)
        {
            if (term != round + 1) throw new InvalidOperationException("Nonconsecutive project term");
            decision = null;
            closed = false;
            for (int h = 0; h < homes.Length; ++h)
            {
                if (!string.IsNullOrEmpty(Events[h]))
                    market.History[h] = ((market.History[h] ?? "") + " " + Events[h]).Trim();
                Events[h] = null;
                Payouts[h] = 0;
            }
            for (int i = 0; i < 2; ++i)
            {
                var p = Plants[i];
                // An expired negotiation has no paid reports. Never carry a pending
                // purchase into another term or extend the equipment's useful life.
                if (p.Account.Term < round)
                {
                    if (!p.Account.Open(round, 0, 0, false)) throw new InvalidOperationException("Expired project");
                    p.Workers.Clear();
                }
                if (round > 0)
                    p.Prior = "Last term   " + (p.Human + (p.MachineReport == null ? 0 : 1)) +
                        " reports   /   " + p.Human + " paid workers   /   wages " + p.Wages;
                p.Pending = p.Buy = false;
                p.Automated = market.Automated[i] = p.Account.Active;
                p.Human = p.Wages = 0;
                p.MachineReport = p.Action = p.Reason = p.Exposure = null;
                p.Receipts.Clear();
            }
            round = term;
            Status = "Waiting for labor contracts";
        }

        private void Note(int home, string message)
        {
            Events[home] = (Events[home] ?? "") + message + " ";
        }

        // Missing or unfunded payers leave that line unspent. An error during
        // the actual transfer stops the whole session. Never retry the line.
        private bool Transfer(Plant p, string label, int from, int to, int amount,
            Func<int, bool> eligible, Func<int, int> read, Action<int, int> set, out bool paid)
        {
            paid = false;
            if (amount <= 0 || !eligible(from) || !eligible(to)) return true;
            int debit = read(from), credit = read(to);
            if ((long)debit - amount < LaborBook.Floor || credit < 0 || credit > int.MaxValue - amount)
                return true;
            string error;
            if (!BalancedTransfer.Try(from, to, amount, LaborBook.Floor, read, set, out error))
            {
                Status = error.Contains("UNVERIFIED") ? "Unverified rollback! Reload without saving" : error;
                return false;
            }
            p.Receipts.Add(label + "    " + debit + " > " + (debit - amount) +
                "     /     " + credit + " > " + (credit + amount));
            paid = true;
            return true;
        }

        private bool Distribute(int i, Func<int, bool> eligible, Func<int, int> read, Action<int, int> set)
        {
            var p = Plants[i];
            if (p.Cooperative && p.Founders.Count == 0)
                p.Founders.AddRange(p.Workers);
            int available = p.Account.DistributionLimit;
            var names = new List<string>();
            for (int j = 0; j < p.Founders.Count; ++j)
            {
                int h = p.Founders[j];
                int share = p.Cooperative ? 100 / p.Founders.Count : (j == 0 ? 75 : 25);
                int amount = available * share / 100;
                bool paid;
                if (!Transfer(p, homes[h] + " div", 24 + i, h, amount, eligible, read, set, out paid))
                    return false;
                if (paid)
                {
                    if (!p.Account.RecordDividend(amount)) return Error();
                    Payouts[h] += amount;
                }
                names.Add(homes[h] + " " + share + "% +" + (paid ? amount : 0));
                Note(h, "You own " + share + "% of report firm " + (i == 0 ? "A" : "B") +
                    " and received " + (paid ? amount : 0) + " in dividends.");
            }
            p.Owners = names.Count == 0 ? "Awaiting first paid workers" : string.Join("    ", names.ToArray());
            return true;
        }

        private bool Error()
        {
            Status = "Account mismatch! Reload without saving";
            return false;
        }

        internal bool Closed { get { return closed; } }
        internal bool Buying { get { return Plants[0].Buy || Plants[1].Buy; } }

        internal bool Close(LaborMarket market, Func<int, bool> eligible, Func<int, int> read, Action<int, int> set)
        {
            if (closed || round < 1 || market.Ready || market.Running) return true;
            closed = true;
            for (int i = 0; i < 2; ++i)
            {
                var p = Plants[i];
                var prior = new List<int>(p.Workers);
                p.Workers.Clear();
                foreach (var bid in market.Bids)
                {
                    if (!bid.Paid || bid.Firm != i) continue;
                    p.Workers.Add(bid.Home);
                    p.Wages += bid.Wage;
                }
                p.Human = p.Workers.Count;
                int lost = 0;
                foreach (int h in prior)
                {
                    if (p.Workers.Contains(h)) continue;
                    lost++;
                    Note(h, "No repeat contract at " + (i == 0 ? "A" : "B") +
                        (p.Automated ? " during automation." : "."));
                }
                p.Exposure = "Prior homes without renewal    " + lost + " of " + prior.Count;
                p.MachineReport = p.Automated && !market.Cancelled ? market.MachineReport(i) : null;
                if (!p.Account.Open(round, p.Human, p.Wages, p.MachineReport != null)) return Error();
                bool paid;
                if (!Transfer(p, "Sale", 26, 24 + i, p.Account.SaleDue, eligible, read, set, out paid)) return false;
                if (paid && !p.Account.RecordSale()) return Error();
                if (!Distribute(i, eligible, read, set)) return false;
                if (market.Cancelled) { p.Action = "Round cancelled"; continue; }
                p.Pending = Enabled && p.Account.CanInvest;
                p.Action = p.Pending ? "Deciding" : !Enabled ? "Manual only" :
                    p.Account.Active ? "Machine in service" :
                    p.Account.SaleDue > 0 ? "Unsold / no investment" : "Retain cash";
            }
            Status = "Sales and dividends checked";
            return true;
        }

        internal bool NeedsDecision(int i)
        {
            return closed && i >= 0 && i < 2 && Plants[i].Pending;
        }

        internal string Prompt(int i)
        {
            var p = Plants[i];
            var a = p.Account;
            return "You manage a reporting firm. Your " + p.Charter + " share profits. " +
                "This term you paid " + p.Wages + " in wages for " + p.Human +
                " human reports. Revenue " + a.Revenue + ", profit " + a.Profit +
                ", dividends " + a.Dividends + ", project cash available " + a.NetCash + ". " +
                "You have orders for up to two forecasts per term at 60 each. " +
                "A machine costs 24 now and produces one forecast in each of the next two terms. " +
                "It replaces one of two paid openings. It can save a wage but displace a worker. " +
                "It has no resale value. Keep cash for flexibility or invest to lower future costs. " +
                "Choose invest to buy the machine or retain to keep cash. Give a short reason.";
        }

        internal bool Dispatch()
        {
            if (decision != null) return false;
            for (int i = 0; i < 2; ++i)
            {
                if (!NeedsDecision(i)) continue;
                string prompt = Prompt(i);
                timer = Stopwatch.StartNew();
                decision = Inference.TryStart(() => LocalModel.Ask(Model, prompt, LocalModel.Question.Invest));
                if (decision == null) return false;
                director = i;
                Calls++;
                return true;
            }
            return false;
        }

        internal void Refresh()
        {
            if (decision == null || (!decision.IsCompleted && timer.ElapsedMilliseconds < LocalModel.DeadlineMs)) return;
            var answer = decision.Status == TaskStatus.RanToCompletion && timer.ElapsedMilliseconds < LocalModel.DeadlineMs ?
                decision.Result : null;
            decision = null;
            Choose(director, answer);
        }

        internal void Choose(int i, ModelAnswer answer)
        {
            if (!NeedsDecision(i)) return;
            var p = Plants[i];
            p.Pending = false;
            if (answer == null || answer.Failure != null || answer.ElapsedMs >= LocalModel.DeadlineMs ||
                !LocalModel.Permitted(LocalModel.Question.Invest, answer.Selection))
            {
                Failed++;
                p.Action = "No valid decision";
                return;
            }
            Tokens += answer.CountedTokens;
            p.Reason = answer.Evidence;
            p.Buy = answer.Selection == "invest";
            p.Action = p.Buy ? "Awaiting payment" : "Retain cash";
        }

        internal bool Purchase(int i, Func<int, bool> eligible, Func<int, int> read, Action<int, int> set)
        {
            var p = Plants[i];
            if (!p.Buy) return true;
            p.Buy = false;
            if (!p.Account.CanInvest) return Error();
            bool paid;
            if (!Transfer(p, "Machine", 24 + i, 27, CapitalAccount.Cost, eligible, read, set, out paid))
                return false;
            if (paid && !p.Account.RecordPurchase()) return Error();
            p.Action = paid ? "Bought for next term" : "Unavailable / no payment";
            return true;
        }
    }
}
