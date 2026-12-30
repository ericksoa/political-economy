using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Game.Citizens;
using Game.Economy;
using Unity.Entities;
using Lease = Game.Buildings.PropertyRenter;
using Renter = Game.Buildings.Renter;
using Question = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // One local legislature per opt-in. Each term authorizes two direct, balanced
    // payments. No cash ever rests in a mod-owned account between game updates.
    internal sealed class Neighborhood
    {
        internal const uint Term = 32768; // Three game hours.
        private readonly List<Society.Seat> seats;
        internal readonly int Split;
        internal readonly Relationships Links;
        internal Election Poll;
        internal string Status, Policy, Allocation, Offer, Bulletin, Previous;
        internal int Aid, Surveyor, Calls, Tokens, Failed, Paid, TotalPaid, Declined;
        internal bool Ready { get; private set; }
        internal readonly string[] Receipts = new string[2];
        internal readonly int[] BalanceChange;
        internal readonly int[] TermChange;
        internal readonly int[] Payers = new int[2];
        internal readonly int[] ReliefTrust, JobsTrust;
        private readonly HashSet<int> invited = new HashSet<int>();
        private uint opening;
        internal string Model = LabChoice.HouseholdModel;
        private Task<ModelAnswer> work;
        private Stopwatch waiting;
        private Question question;
        private int actor;
        private bool running;
        internal bool Deliberating { get { return running; } }
        internal string[] LaborHistory { get; set; }
        private Ballot advice;
        private int lastSurveyor = -1;
        private uint published;

        internal Neighborhood(List<Society.Seat> roster, int split)
        {
            seats = roster;
            Split = split;
            Links = new Relationships(roster.Count);
            BalanceChange = new int[roster.Count];
            TermChange = new int[roster.Count];
            ReliefTrust = new int[roster.Count];
            JobsTrust = new int[roster.Count];
        }

        internal string Seat(int index)
        {
            if (index < 0 || index >= seats.Count) return "-";
            return (index < Split ? "A" + (index + 1) : "B" + (index - Split + 1));
        }

        internal string Delegate(int index)
        {
            if (index < 0) return "Vacant";
            return Seat(index) + "  " + seats[index].Delegate.Label;
        }

        private bool Active(int index)
        {
            return index >= 0 && index < seats.Count && !seats[index].Session.Finished;
        }

        private int Nominate(bool first)
        {
            int best = -1, score = -1;
            for (int i = 0; i < seats.Count; ++i)
            {
                if (!Active(i) || (i < Split) != first) continue;
                int value = seats[i].Snapshot.Traits.Social;
                if (value > score) { best = i; score = value; }
            }
            return best;
        }

        internal void Open(int round, uint frame)
        {
            if (Poll != null)
                Previous = "Last term   " + Poll.Relief + " relief / " + Poll.Jobs + " jobs     Paid " + Paid;
            work = null;
            opening = frame;
            Paid = Declined = 0;
            Ready = running = false;
            invited.Clear();
            Array.Clear(TermChange, 0, TermChange.Length);
            Receipts[0] = Receipts[1] = null;
            Payers[0] = Payers[1] = Aid = Surveyor = -1;
            Policy = Allocation = Offer = Bulletin = null;
            bool reliefFirst = round % 2 == 1;
            Poll = new Election(seats.Count, Nominate(reliefFirst), Nominate(!reliefFirst));
            if (!Active(Poll.ReliefSeat) || !Active(Poll.JobsSeat))
            {
                for (int i = 0; i < seats.Count; ++i) Poll.Cast(i, Platform.Abstain);
                Status = "No opposing candidates";
                return;
            }
            for (int i = 0; i < seats.Count; ++i)
            {
                ReliefTrust[i] = Links.Trust(i, Poll.ReliefSeat);
                JobsTrust[i] = Links.Trust(i, Poll.JobsSeat);
            }
            running = true;
            question = Question.Elect;
            Status = "Collecting household votes";
            NextVoter();
        }

        private void NextVoter()
        {
            for (int i = 0; i < seats.Count; ++i)
            {
                if (Poll.Vote(i) != Platform.Pending) continue;
                if (Active(i)) { actor = i; return; }
                Poll.Cast(i, Platform.Abstain);
                seats[i].Reason = "Seat inactive";
            }
            Links.Record(Poll);
            if (!Active(Poll.Leader)) { End("No active majority / no spending"); return; }
            actor = Poll.Leader;
            question = Question.Allocate;
            Status = "Representative choosing aid rule";
        }

        private string Needs(int exclude)
        {
            int low = 0, tight = 0, count = 0;
            for (int i = 0; i < seats.Count; ++i)
            {
                if (i == exclude || !Active(i)) continue;
                var f = seats[i].Snapshot;
                if (f.Usage > 0 && 10L * f.Goods <= f.Usage) low++;
                if ((long)f.Cash - f.Rent < f.Shopping) tight++;
                count++;
            }
            return "Among " + count + " other homes, " + low + " have very low supplies and " +
                tight + " cannot cover rent plus prior shopping. ";
        }

        private string Prompt()
        {
            const string reason = " Give a reason in 5 to 10 words.";
            switch (question)
            {
                case Question.Elect:
                    string history = LaborHistory == null ? null : LaborHistory[actor];
                    return (string.IsNullOrEmpty(history) ? "" : "Previous private contract in my household: " + history +
                        ". Consider this experience alongside my other interests. ") +
                        CivicPriorities.Ballot(seats[actor].Snapshot, BalanceChange[actor],
                        ReliefTrust[actor], JobsTrust[actor], true);
                case Question.Allocate:
                    return "You were elected under the " + Poll.Winner + " plan. " + Needs(actor) +
                        "Decide who gets the " + Poll.Grant + " grant. Choose cash for the least cash per " +
                        "person after rent or supplies for the least remaining daily supplies." + reason;
                case Question.Offer:
                    return CivicPriorities.Offer(seats[actor].Snapshot, BalanceChange[actor], Poll.Wage, true);
                case Question.Report:
                    return "You accepted paid survey work. Based on this anonymous snapshot, advise other " +
                        "households about spending. " + Needs(actor) +
                        "Recommend restock to replenish supplies or reserve to keep cash." + reason;
                default: throw new InvalidOperationException();
            }
        }

        internal bool Dispatch()
        {
            if (!running || work != null || !Active(actor)) return false;
            string prompt = Prompt();
            Question q = question;
            waiting = Stopwatch.StartNew();
            work = Inference.TryStart(() => LocalModel.Ask(Model, prompt, q));
            if (work == null) return false;
            Calls++;
            return true;
        }

        private void End(string status)
        {
            work = null;
            running = false;
            Status = status;
        }

        internal void Refresh(uint frame)
        {
            if (lastSurveyor >= 0 && (!Active(lastSurveyor) || frame - published >= Term))
                Publish(-1, frame);
            if (!running) return;
            if (question != Question.Elect && !Active(Poll.Leader)) { End("Representative unavailable"); return; }
            if (Active(actor) && (work == null || (!work.IsCompleted && waiting.ElapsedMilliseconds < LocalModel.DeadlineMs)))
                return;
            ModelAnswer answer = Active(actor) && work != null && work.Status == TaskStatus.RanToCompletion &&
                waiting.ElapsedMilliseconds < LocalModel.DeadlineMs ? work.Result : null;
            work = null;
            bool valid = answer != null && answer.Failure == null && answer.ElapsedMs < LocalModel.DeadlineMs;
            string choice = valid ? answer.Selection : null;
            string why = valid ? answer.Evidence : "No valid response";
            if (valid) Tokens += answer.CountedTokens;
            else Failed++;
            switch (question)
            {
                case Question.Elect:
                    Poll.Cast(actor, choice == "relief" ? Platform.Relief : choice == "jobs" ? Platform.Jobs : Platform.Abstain);
                    seats[actor].Reason = why;
                    NextVoter();
                    break;
                case Question.Allocate:
                    if (!valid) { End("No allocation / no spending"); break; }
                    Policy = choice;
                    Allocation = why;
                    Aid = SelectRecipient(choice == "supplies");
                    if (Aid < 0) { End("No qualifying beneficiary"); break; }
                    Payers[0] = Sponsor(Aid, -1);
                    if (Payers[0] < 0) { End("No funded assessment"); break; }
                    Payers[1] = Sponsor(Aid, Payers[0]);
                    Invite();
                    break;
                case Question.Offer:
                    Offer = why;
                    if (choice == "accept")
                    {
                        question = Question.Report;
                        Status = "Survey accepted / awaiting report";
                    }
                    else
                    {
                        if (choice == "decline") Declined++;
                        Invite();
                    }
                    break;
                case Question.Report:
                    if (valid)
                    {
                        Surveyor = actor;
                        advice = choice == "restock" ? Ballot.Restock : Ballot.Reserve;
                        Bulletin = advice + " / " + why;
                    }
                    else Bulletin = "No valid report / no wage";
                    Prepare();
                    break;
            }
        }

        private static long Reserve(HouseholdFacts f)
        {
            return 100L + Math.Max(0, f.Rent) + f.Shopping;
        }

        private int SelectRecipient(bool supplies)
        {
            int best = -1;
            double low = double.MaxValue;
            for (int i = 0; i < seats.Count; ++i)
            {
                if (!Active(i) || i == Poll.Leader) continue;
                var f = seats[i].Snapshot;
                if (supplies && f.Usage <= 0) continue;
                double score = supplies ? (double)f.Goods / f.Usage : ((double)f.Cash - f.Rent) / f.People;
                if (score < low) { best = i; low = score; }
            }
            return best;
        }

        private int Sponsor(int recipient, int skip)
        {
            long most = -1;
            int best = -1;
            int amount = skip < 0 ? Poll.Grant : Poll.Wage;
            for (int i = 0; i < seats.Count; ++i)
            {
                if (!Active(i) || i == recipient || i == skip) continue;
                var f = seats[i].Snapshot;
                long room = f.Cash - Reserve(f);
                if (room >= amount && room > most) { best = i; most = room; }
            }
            return best;
        }

        private void Invite()
        {
            int best = -1;
            double low = double.MaxValue;
            if (Payers[1] >= 0 && invited.Count < 3)
                for (int i = 0; i < seats.Count; ++i)
                {
                    if (!Active(i) || invited.Contains(i) || i == Aid || i == Poll.Leader ||
                        i == Payers[0] || i == Payers[1]) continue;
                    var f = seats[i].Snapshot;
                    double spare = ((double)f.Cash - f.Rent) / f.People;
                    if (spare < low) { low = spare; best = i; }
                }
            if (best < 0) { Prepare(); return; }
            invited.Add(best);
            actor = best;
            question = Question.Offer;
            Status = "Paid survey offered to " + Seat(best);
        }

        private void Prepare()
        {
            End("Ready / resume time to settle");
            Ready = true;
        }

        private void Publish(int worker, uint frame)
        {
            lastSurveyor = worker;
            published = frame;
            for (int i = 0; i < seats.Count; ++i)
            {
                var session = seats[i].Session;
                bool receives = worker >= 0 && worker != i && !session.Finished;
                session.Advice = receives ? advice : Ballot.Abstain;
                session.AdvisoryTrust = receives ? Links.Trust(i, worker) : 0;
            }
        }

        internal bool Eligible(EntityManager em, ResidentReader reader, int i, uint frame, bool allowFollowUp = false)
        {
            if (!Active(i)) return false;
            var seat = seats[i];
            if (!reader.Valid(seat.Family) || !reader.Valid(seat.Building) ||
                !em.HasBuffer<Renter>(seat.Building) || !em.HasComponent<Lease>(seat.Family) ||
                ComponentReads.Read<Lease>(em, seat.Family).m_Property != seat.Building ||
                Array.IndexOf(ComponentReads.Renters(em, seat.Building), seat.Family) < 0 ||
                reader.Family(seat.Delegate.Person) != seat.Family || (!allowFollowUp && seat.Session.InCheckout)) return false;
            seat.Session.Refresh(em, reader, frame, false);
            return !seat.Session.Finished;
        }

        // Run before taking any purchase snapshots. Validate the actual accounts
        // again, commit at most once, and never book a payment from the AI response.
        internal bool Settle(EntityManager em, ResidentReader reader, uint frame)
        {
            if (!Ready) return true;
            Ready = false;
            if (frame < opening || frame - opening >= Term || !Eligible(em, reader, Poll.Leader, frame))
            {
                Status = "Mandate unavailable / no payment";
                return true;
            }
            for (int line = 0; line < 2; ++line)
            {
                int from = Payers[line], to = line == 0 ? Aid : Surveyor;
                int amount = line == 0 ? Poll.Grant : Poll.Wage;
                if (to < 0) { Receipts[line] = "No completed job"; continue; }
                if (!Eligible(em, reader, from, frame) || !Eligible(em, reader, to, frame))
                {
                    Receipts[line] = "Seat unavailable or shopping";
                    continue;
                }
                var giver = seats[from].Session.Adults[0].Facts;
                long floor = Reserve(giver);
                int before = giver.Cash, target = seats[to].Session.Adults[0].Facts.Cash;
                if (before - (long)amount < floor || target < 0 || target > int.MaxValue - amount)
                {
                    Receipts[line] = "Account limit / unspent";
                    continue;
                }
                string error;
                if (!BalancedTransfer.Try(from, to, amount, (int)floor,
                    i => ComponentReads.Money(em, seats[i].Family),
                    (i, value) => ComponentReads.SetMoney(em, seats[i].Family, value), out error))
                {
                    Receipts[line] = error;
                    Status = error.Contains("UNVERIFIED") ? "Unverified rollback! Reload without saving" :
                        "Payment halted / see budget";
                    return false;
                }
                Paid += amount;
                TotalPaid += amount;
                BalanceChange[from] -= amount;
                BalanceChange[to] += amount;
                TermChange[from] -= amount;
                TermChange[to] += amount;
                Links.Paid(from, to, Poll.Leader);
                Receipts[line] = Seat(from) + "  " + before + " > " + (before - amount) +
                    "     /     " + Seat(to) + "  " + target + " > " + (target + amount);
                if (line == 1) Publish(to, frame);
            }
            Status = "Checked at frame " + frame;
            return true;
        }
    }
}
