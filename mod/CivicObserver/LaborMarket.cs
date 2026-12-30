using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Question = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // A round uses fixed opening information. Model tasks never see a game
    // handle or an identifier. Only the simulation thread can settle a wage.
    internal sealed class LaborMarket
    {
        internal sealed class Bid
        {
            internal int Home, Prior = -1, LastPay, Firm = -1, Wage;
            internal string Name, Role, History, Membership, Offers, Deal, Choice, Reason, Report, Result, Receipt;
            internal HouseholdFacts Facts;
            internal bool PreviouslyJoined, Joined, Paid, Strong;
            internal int A, B, Ask, Counter;
            internal int Offer { get { return Firm == 0 ? A : B; } }
        }

        internal readonly List<FirmPool.Firm> Firms;
        internal readonly List<Bid> Bids = new List<Bid>();
        internal readonly bool[] Automated = new bool[2];
        internal readonly int[] Posted = new int[2];
        private readonly bool[] matched = new bool[2];
        private readonly int[] strong = new int[2], weak = new int[2];
        private readonly int[] homes = new int[2], low = new int[2], tight = new int[2];
        internal readonly string[] History;
        internal string Status, Previous;
        internal int Calls, Failed, Tokens, Members, TotalPaid;
        internal bool Organized { get { return Members >= 2; } }
        internal LaborBook Book { get; private set; }
        internal bool Cancelled { get; private set; }
        internal bool Ready { get; private set; }
        internal bool Running { get; private set; }
        internal Question Stage { get; private set; }
        private int index;
        internal string Model = LabChoice.HouseholdModel;
        private Task<ModelAnswer> task;
        private Stopwatch timer;

        internal LaborMarket(List<FirmPool.Firm> firms, int count)
        {
            Firms = firms;
            History = new string[count];
        }

        internal void Reset()
        {
            task = null;
            Cancelled = Running = Ready = false;
            Array.Clear(History, 0, History.Length);
            Array.Clear(strong, 0, 2);
            Array.Clear(weak, 0, 2);
            if (Book == null && Status != null) Previous = "Last term   /   No market";
            if (Book != null)
            {
                Previous = "Last term   /   " + Members + " joined     Wages " +
                    (Book.Paid(0) + Book.Paid(1));
                foreach (var b in Bids)
                {
                    if (!b.Paid && b.Result != null && b.Result.StartsWith("Due ")) b.Result = "Expired unpaid";
                    if (b.Paid)
                    {
                        if (b.Strong) strong[b.Firm]++; else weak[b.Firm]++;
                        History[b.Home] = "paid " + b.Wage + " for a demand report";
                    }
                    else if (b.Choice == "Left market" || b.Choice == "Declined")
                        History[b.Home] = "declined work, no wages";
                    else if (b.Result == "No offer") History[b.Home] = "no eligible offer";
                    if (b.Joined) History[b.Home] = (History[b.Home] ?? "no wages") + ", joined bargaining group";
                }
            }
            Book = null;
            Bids.Clear();
            Members = 0;
            for (int i = 0; i < 2; ++i)
            {
                Posted[i] = homes[i] = low[i] = tight[i] = 0;
                matched[i] = false;
            }
            Status = "Waiting for council and survey assignment";
        }

        internal void Observe(int block, HouseholdFacts f)
        {
            homes[block]++;
            if (f.Usage > 0 && f.Goods * 10L <= f.Usage) low[block]++;
            if ((long)f.Cash - f.Rent < f.Shopping) tight[block]++;
        }

        internal void Start()
        {
            Book = new LaborBook(Firms[0].Cash, Firms[1].Cash, Automated[0], Automated[1]);
            if (Bids.Count == 0) { Status = "No eligible workers"; return; }
            Running = true;
            Post(0);
        }

        private static string Label(int firm) { return firm == 0 ? "A" : "B"; }
        private static string Show(int n) { return n > 0 ? n.ToString() : "-"; }

        private void Move(Question next, int i, string message)
        {
            Stage = next;
            index = i;
            Status = message;
        }

        private void Post(int i)
        {
            while (i < 2 && !Book.CanOffer(i, i == 0 ? 32 : 24)) ++i;
            if (i < 2) Move(Question.Post, i, "Firm " + Label(i) + " setting pay");
            else Move(Question.Join, 0, "Workers considering joint bargaining");
        }

        private void Match(int i)
        {
            while (i < 2 && (!Organized || Posted[i] == 0 || Posted[i] >= LaborBook.Collective ||
                !Book.CanOffer(i, LaborBook.Collective))) ++i;
            if (i < 2) Move(Question.Match, i, "Firm " + Label(i) + " reviewing the group minimum");
            else Next(0);
        }

        private int Available(int firm, Bid bid)
        {
            int wage = Posted[firm];
            if (bid.Joined && Organized && wage < LaborBook.Collective)
                wage = matched[firm] ? LaborBook.Collective : 0;
            return Book.CanOffer(firm, wage) ? wage : 0;
        }

        private void Next(int i)
        {
            while (i < Bids.Count)
            {
                var b = Bids[i];
                if (b.Membership != null && b.Result == null)
                {
                    b.A = Available(0, b);
                    b.B = Available(1, b);
                    b.Offers = "A " + Show(b.A) + " / B " + Show(b.B);
                    if (b.A + b.B > 0)
                    {
                        Move(b.A == 0 ? Question.ShortOnly : b.B == 0 ? Question.LongOnly : Question.Compare,
                            i, "Worker " + (i + 1) + " reviewing offers");
                        return;
                    }
                    b.Result = "No offer";
                }
                ++i;
            }
            Running = false;
            Ready = Book.Hires(0) + Book.Hires(1) > 0;
            Status = Ready ? "Reports ready / resume to pay" : "Closed without a completed contract";
        }

        internal string Prompt()
        {
            if (!Running) throw new InvalidOperationException();
            if (Stage == Question.Post)
            {
                var f = Firms[index];
                return LaborPrompts.Post(index, Book.Limit(index), f.Profit, f.Payroll,
                    f.Workers, f.MaxWorkers, strong[index], weak[index], Automated[index]);
            }
            if (Stage == Question.Match)
                return LaborPrompts.Match(Posted[index], Members, Book.Uncommitted(index), Automated[index]);
            var b = Bids[index];
            switch (Stage)
            {
                case Question.Join: return LaborPrompts.Join(b.Facts, b.LastPay, b.PreviouslyJoined);
                case Question.Compare: return LaborPrompts.Compare(b.Facts, b.A, b.B, b.Prior, b.LastPay);
                case Question.LongOnly:
                case Question.ShortOnly: return LaborPrompts.Choose(b.Facts, Stage == Question.LongOnly ? b.A : 0,
                    Stage == Question.ShortOnly ? b.B : 0, b.Prior, b.LastPay);
                case Question.Bargain: return LaborPrompts.Bargain(b.Facts, b.Offer, b.Ask, Organized && b.Joined);
                case Question.Respond: return LaborPrompts.Respond(b.Offer, b.Ask, Book.Uncommitted(b.Firm),
                    Firms[b.Firm].Profit, b.Firm == 0 ? b.B : b.A);
                case Question.Final: return LaborPrompts.Final(b.Facts, b.Offer, b.Ask, b.Counter);
                case Question.Forecast: return LaborPrompts.Forecast(b.Firm, homes[0], low[0], tight[0],
                    homes[1], low[1], tight[1]);
                default: throw new InvalidOperationException();
            }
        }

        // A mechanical forecast for the same kind of report. A tie or lack of
        // observed resource pressure predicts weak demand. No game inventory write.
        internal string MachineReport(int firm)
        {
            int count = homes[0], scarce = low[0], constrained = tight[0];
            if (firm == 0)
            {
                count += homes[1];
                scarce += low[1];
                constrained += tight[1];
            }
            if (!Automated[firm] || count == 0) return null;
            return scarce > constrained ? "Strong" : "Weak";
        }

        internal bool Dispatch()
        {
            if (!Running || task != null) return false;
            var q = Stage;
            string text = Prompt();
            timer = Stopwatch.StartNew();
            task = Inference.TryStart(() => LocalModel.Ask(Model, text, q));
            if (task == null) return false;
            Calls++;
            return true;
        }

        // Withdraw the whole open bargaining round if a party is gone. A missing
        // member could change the floor, the offers or the remaining capacity.
        internal bool Validate(Func<Bid, bool> active)
        {
            if (!Running && !Ready) return true;
            foreach (var bid in Bids)
            {
                if (active(bid)) continue;
                task = null;
                Running = Ready = false;
                Cancelled = true;
                Status = "Roster changed / contracts cancelled";
                foreach (var b in Bids) b.Result = "Cancelled";
                return false;
            }
            return true;
        }

        internal void Refresh()
        {
            if (task == null || (!task.IsCompleted && timer.ElapsedMilliseconds < LocalModel.DeadlineMs)) return;
            ModelAnswer answer = timer.ElapsedMilliseconds < LocalModel.DeadlineMs &&
                task.Status == TaskStatus.RanToCompletion ? task.Result : null;
            task = null;
            Complete(answer);
        }

        // Every counter requires an explicit final answer. A missing reply cannot
        // turn a proposed contract into accepted work, a forecast or a payment.
        internal void Complete(ModelAnswer answer)
        {
            if (!Running) return;
            bool valid = answer != null && answer.Failure == null && answer.ElapsedMs < LocalModel.DeadlineMs &&
                LocalModel.Permitted(Stage, answer.Selection);
            if (valid) Tokens += answer.CountedTokens;
            else Failed++;
            string pick = valid ? answer.Selection : null;
            if (Stage == Question.Post)
            {
                int wage = (index == 0 ? 32 : 24) + (pick == "premium" ? 8 : 0);
                if (valid && pick != "pause" && Book.CanOffer(index, wage)) Posted[index] = wage;
                Post(index + 1);
                return;
            }
            if (Stage == Question.Match)
            {
                matched[index] = pick == "match";
                Match(index + 1);
                return;
            }
            var b = Bids[index];
            if (Stage == Question.Join)
            {
                if (valid)
                {
                    b.Joined = pick == "join";
                    b.Membership = b.Joined ? "Joined" : "Solo";
                    if (b.Joined) Members++;
                }
                else b.Result = "No reply";
                if (index + 1 < Bids.Count) Move(Question.Join, index + 1, Status);
                else Match(0);
                return;
            }
            if (!valid) { b.Result = "No reply"; Next(index + 1); return; }
            switch (Stage)
            {
                case Question.Compare:
                    // Rank workload separately from accepting the preferred offer.
                    // A refusal is still available after comparison and after a counter.
                    b.Reason = answer.Evidence;
                    Move(pick == "area" ? Question.LongOnly : Question.ShortOnly, index,
                        "Worker " + (index + 1) + " deciding whether to proceed");
                    break;
                case Question.LongOnly:
                case Question.ShortOnly:
                    if (b.Reason == null || pick == "leave") b.Reason = answer.Evidence;
                    if (pick == "leave")
                    {
                        b.Choice = b.Prior < 0 ? "Declined" : "Left market";
                        b.Result = b.Choice;
                        Next(index + 1);
                        return;
                    }
                    b.Firm = pick == "area" ? 0 : 1;
                    b.Choice = (b.Prior < 0 ? "Chose " : b.Prior == b.Firm ? "Renew with " : "Switch to ") + Label(b.Firm);
                    b.Ask = Math.Min(LaborBook.Maximum, b.Offer + 8);
                    Move(Question.Bargain, index, "Worker " + (index + 1) + " considering a counteroffer");
                    break;
                case Question.Bargain:
                    if (pick == "settle")
                    {
                        b.Deal = "Agreed at " + b.Offer;
                        b.Counter = b.Offer;
                        Move(Question.Forecast, index, "Preparing a demand forecast");
                    }
                    else
                    {
                        b.Deal = "Asked for " + b.Ask;
                        if (Book.CanOffer(b.Firm, b.Ask))
                            Move(Question.Respond, index, "Firm " + Label(b.Firm) + " considering a raise");
                        else Counter(b, false);
                    }
                    break;
                case Question.Respond:
                    Counter(b, pick == "raise");
                    break;
                case Question.Final:
                    if (pick == "decline")
                    {
                        b.Choice = b.Prior < 0 ? "Declined" : "Left market";
                        b.Result = b.Choice;
                        b.Reason = answer.Evidence;
                        Next(index + 1);
                    }
                    else Move(Question.Forecast, index, "Preparing a demand forecast");
                    break;
                case Question.Forecast:
                    b.Strong = pick == "strong";
                    b.Report = pick + " / " + answer.Evidence;
                    if (Book.Reserve(b.Home, b.Firm, b.Counter, b.Joined && Organized))
                    {
                        b.Wage = b.Counter;
                        b.Result = "Due " + b.Wage + " / " + Label(b.Firm);
                    }
                    else b.Result = "Unfunded";
                    Next(index + 1);
                    break;
                default: throw new InvalidOperationException();
            }
        }

        private void Counter(Bid b, bool raise)
        {
            b.Counter = raise ? b.Ask : b.Offer;
            b.Deal = "Asked " + b.Ask + " / firm " + b.Counter;
            Move(Question.Final, index, "Worker " + (index + 1) + " reviewing final pay");
        }

        internal bool Settle(Func<Bid, bool> eligible, Func<int, int> read, Action<int, int> set, uint frame)
        {
            if (!Ready) return true;
            Ready = false;
            foreach (var b in Bids)
            {
                if (b.Wage == 0) continue;
                if (!eligible(b)) { b.Result = "Unavailable"; continue; }
                int company = 24 + b.Firm, cash = read(company), household = read(b.Home);
                if ((long)cash - b.Wage < LaborBook.Floor || household < 0 || household > int.MaxValue - b.Wage)
                {
                    b.Result = "Account limit";
                    continue;
                }
                string error;
                if (!Book.Pay(b.Home, read, set, out error))
                {
                    Status = error.Contains("UNVERIFIED") ? "Unverified rollback! Reload without saving" : "Wage halted";
                    b.Result = "Payment error";
                    b.Receipt = error;
                    return false;
                }
                b.Paid = true;
                b.Result = "Paid " + b.Wage + " / " + Label(b.Firm);
                b.Receipt = "Firm " + cash + " > " + (cash - b.Wage) + "    Home " + household + " > " + (household + b.Wage);
                TotalPaid += b.Wage;
            }
            Status = "Wages checked at frame " + frame;
            return true;
        }
    }
}
