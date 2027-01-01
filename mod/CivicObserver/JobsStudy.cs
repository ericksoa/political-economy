using System;
using System.Collections.Generic;
using System.Linq;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class JobsStudy
    {
        internal const int Paths = 4, Count = 2 + ElectionStudy.Terms * Paths;
        private static readonly string[] names = { "jobs", "invest", "forced", "full" };
        internal static bool Includes(string path) { return Array.IndexOf(names, path) >= 0 || WarehouseStudy.Includes(path); }

        internal static FirmBatch Create(int run) { return Create(run, names); }

        internal static FirmBatch Create(int run, string[] paths)
        {
            if (run < 1 || run > 6) throw new ArgumentOutOfRangeException("run");
            int rotation = run == 2 ? 1 : run == 3 ? 2 : 0;
            int offset = run == 4 ? 2 : 0;
            bool swap = run == 5;
            var markets = new FirmMarket[2 + ElectionStudy.Terms * paths.Length];
            markets[0] = new FirmMarket(1, "memory", null, rotation, offset, swap);
            markets[1] = new FirmMarket(2, "memory", markets[0], rotation, offset, swap);
            for (int i = 2; i < markets.Length; i++)
            {
                int term = (i - 2) / paths.Length + 1;
                var election = new ElectionTerm(term, paths[(i-2) % paths.Length]);
                markets[i] = new FirmMarket(election, term == 1 ? null : markets[i-paths.Length],
                    markets[1], rotation, offset, swap, true);
            }
            return new FirmBatch(markets);
        }
    }

    internal sealed class JobsBook
    {
        internal sealed class Firm
        {
            internal int Slots, Staff, Capex, Payroll;
            internal bool Machine;
            internal int Capacity { get { return Math.Min(4, 1 + Staff * (Machine ? 2 : 1)); } }
        }
        internal sealed class Worker
        {
            internal int Opening, Wage;
            internal bool Cut;
            internal string Employer = "none";
        }
        internal sealed class Talk
        {
            internal int Home, Offer, Wage;
            internal string Shop, Reply, Response = "-", Final = "-";
        }

        internal readonly Firm[] Firms = { new Firm(), new Firm() };
        internal readonly Worker[] Workers = { new Worker(), new Worker(), new Worker(), new Worker() };
        internal readonly List<Talk> Talks = new List<Talk>();
        internal readonly int[] Tickets = new int[4];
        internal int Headcount { get { return Firms[0].Staff + Firms[1].Staff; } }
        internal int Payroll { get { return Firms[0].Payroll + Firms[1].Payroll; } }
    }

    internal sealed partial class FirmMarket
    {
        internal readonly JobsBook Work;
        private const int MachinePrice = 24, MinimumPay = 24, InventoryReserve = 6;
        private static readonly int[] savings = { 8, 12, 16, 20 };
        private int[] OpeningWallets
        {
            get
            {
                if (Election == null) return savings;
                if (CapacityStudy.Includes(Election.Path)) return CapacityStudy.Wallets;
                if (SequenceStudy.Includes(Election.Path)) return SequenceStudy.Wallets;
                if (PriceStudy.Includes(Election.Path)) return PriceStudy.Wallets;
                return FramingStudy.Includes(Election.Path) ? FramingStudy.Wallets : savings;
            }
        }
        private static string ShopId(int i) { return i == 0 ? "north" : "south"; }

        private string Manager(int s)
        {
            string state = "You run " + ShopId(s) + " for an eight-day term. Maximize profit while staying solvent. " +
                "Four homes can each buy one unit daily for 4, 6 or 8." + ShopTerms(s, " Wholesale cost 3.") + " " +
                "You can receive one unit daily yourself plus one per employee, two per employee with a machine, " +
                "up to four total. You have " + Book.Till(s) + " cash and " + Book.Stock(s) + " goods. ";
            if (previousTerm != null)
            {
                var old = previousTerm.Work.Firms[s];
                state += "Last term: " + old.Staff + " workers, payroll " + old.Payroll +
                    ", units sold " + previousTerm.Volume(s) + ", sales revenue " +
                    previousTerm.History.Sum(d => d.Shops[s].Revenue) + ". ";
            }
            return state + BillNote(s);
        }

        private IEnumerable<FirmRequest> StaffPlan(int s)
        {
            var f = Work.Firms[s];
            f.Machine = previousTerm != null && previousTerm.Work.Firms[s].Machine;
            if (TermNumber > 1 && !f.Machine && Book.Till(s) >= MachinePrice + InventoryReserve)
            {
                bool buy = Election.Path == "forced" && TermNumber == 2;
                if (Election.Path == "invest")
                {
                    var invest = new FirmRequest(0, "machine", s, rotation, Query.Invest, Manager(s) +
                        "A machine lasts for the rest of the study including this term. Terms left: " +
                        (5 - TermNumber) + ".", "buys the machine now for 24", "keeps the cash and works manually");
                    yield return invest;
                    buy = invest.Pick == "invest";
                }
                if (buy)
                {
                    Post(Book.BuyMachine("machine." + s, s, Dock, MachinePrice));
                    f.Machine = true;
                    f.Capex = MachinePrice;
                }
            }

            int max = Math.Max(0, Math.Min(2, (Book.Till(s) - InventoryReserve) / MinimumPay));
            if (TermNumber == 1 || Election.Path == "full" || max == 0)
            {
                f.Slots = max;
                yield break;
            }
            string facts = Manager(s) + (f.Machine ? "You have a machine." : "You have no machine.") +
                " Pay 24 to 48 per hire. Fewer openings can end an incumbent's job.";
            var plan = max == 2 ?
                new FirmRequest(0, "staff", s, rotation, Query.Headcount, facts,
                    "posts no jobs", "posts one job", "posts two jobs") :
                new FirmRequest(0, "staff", s, rotation, Query.OneJob, facts,
                    "posts no jobs", "posts one job");
            yield return plan;
            f.Slots = plan.Pick == "zero" ? 0 : plan.Pick == "one" ? 1 : 2;
        }

        // The budget protects the minimum wage for every other unfilled
        // position plus the price of two rations. No unfunded offers.
        private IEnumerable<FirmRequest> Negotiate(int s, int h, bool incumbent)
        {
            var worker = Work.Workers[h];
            var f = Work.Firms[s];
            int limit = Book.Till(s) - InventoryReserve - MinimumPay * (f.Slots - f.Staff - 1);
            if (worker.Wage != 0 || f.Staff >= f.Slots || limit < MinimumPay)
                throw new InvalidOperationException("Unavailable job or payroll");
            int actor = 4*s+h;
            var talk = new JobsBook.Talk { Shop = ShopId(s), Home = h, Offer = MinimumPay };
            string offerState = Manager(s) + "Offer one " + (incumbent ? "returning" : "new") +
                " worker pay for this term. A low wage saves cash but risks rejection.";
            if (limit >= 32)
            {
                var offer = limit >= 40 ?
                    new FirmRequest(0, "offer", actor, rotation, Query.PayThree, offerState,
                        "offers 24", "offers 32", "offers 40") :
                    new FirmRequest(0, "offer", actor, rotation, Query.PayTwo, offerState,
                        "offers 24", "offers 32");
                yield return offer;
                talk.Offer = offer.Pick == "high" ? 40 : offer.Pick == "standard" ? 32 : 24;
            }
            string personal = "You are the only earner in home " + (h+1) + ". Savings " + Book.Cash(h) +
                ", debt due " + Book.Owed(h) + ". You need eight meals at 4 to 8 each. No guaranteed income. " +
                "Your shop offer from " + talk.Shop + " pays " + talk.Offer +
                " for eight days of work. Other jobs are uncertain. ";
            if (previousTerm != null)
                personal += "Last term you earned " + previousTerm.Work.Workers[h].Wage +
                    " and ate " + previousTerm.Served(h) + " meals. ";
            var reply = new FirmRequest(0, "reply", actor, rotation, Query.WageReply, personal,
                "takes the job", "commits to work for 8 more if agreed, otherwise you can reconsider", "rejects this job");
            yield return reply;
            talk.Reply = reply.Pick;
            if (reply.Pick == "accept") talk.Wage = talk.Offer;
            if (reply.Pick == "counter")
            {
                talk.Response = "stand";
                if (talk.Offer + 8 <= limit)
                {
                    var response = new FirmRequest(0, "response", actor, rotation, Query.WageResponse,
                        Manager(s) + "The candidate counters your offer of " + talk.Offer + " with " +
                        (talk.Offer + 8) + ".", "pays the requested wage to secure the worker",
                        "keeps the original offer and risks rejection");
                    yield return response;
                    talk.Response = response.Pick;
                }
                if (talk.Response == "match") talk.Wage = talk.Offer + 8;
                else
                {
                    var final = new FirmRequest(0, "final", actor, rotation, Query.WageFinal,
                        personal + "The shop declined your counter.", "takes the original wage", "rejects this job");
                    yield return final;
                    talk.Final = final.Pick;
                    if (talk.Final == "accept") talk.Wage = talk.Offer;
                }
            }
            Work.Talks.Add(talk);
            if (talk.Wage == 0) yield break;
            Post(Book.PayWage("wage." + h, s, h, talk.Wage));
            f.Staff++;
            f.Payroll += talk.Wage;
            worker.Wage = talk.Wage;
            worker.Employer = talk.Shop;
        }

        private IEnumerable<FirmRequest> Hiring()
        {
            for (int h = 0; h < 4; h++) Work.Workers[h].Opening = Book.Cash(h);
            for (int s = 0; s < 2; s++)
                foreach (var q in StaffPlan(s)) yield return q;
            // All renewal decisions precede the outside round. A cut means
            // no renewal slot, even if another shop subsequently hires.
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < 2; k++)
                {
                    int s = (TermNumber - 1 + k) % 2;
                    var f = Work.Firms[s];
                    int renewals = 0;
                    for (int j = 0; j < 4; j++)
                    {
                        int h = (TermNumber - 1 + priorityOffset + j) % 4;
                        bool incumbent = previousTerm != null && previousTerm.Work.Workers[h].Employer == ShopId(s);
                        if (incumbent != (pass == 0)) continue;
                        if (incumbent && ++renewals > f.Slots)
                        {
                            Work.Workers[h].Cut = true;
                            continue;
                        }
                        if (Work.Workers[h].Wage > 0 || f.Staff >= f.Slots) continue;
                        foreach (var q in Negotiate(s, h, incumbent)) yield return q;
                    }
                }
            if (Work.Workers.Sum(w => w.Wage) != Work.Payroll)
                throw new InvalidOperationException("Payroll imbalance");
        }

        // Tentative daily budget shares prevent over-promising the last
        // credit. Funds stay in the treasury unless an actual purchase clears.
        private void AllocateTickets(int day)
        {
            int funds = Book.Treasury;
            for (int i = 0; i < 4; i++)
            {
                int h = (day - 1 + priorityOffset + i) % 4;
                int discount = Rate(h);
                Work.Tickets[h] = funds >= discount ? discount : 0;
                funds -= Work.Tickets[h];
            }
        }

        private string JobsBallot(int h, string stage)
        {
            string state = "Vote on the next eight-day food policy for Home " + (h+1) +
                ". Income depends on getting a job. Either aid plan taxes you up to " + levy[h] +
                " after debt service. Discounts require treasury cash. Unspent funds carry over.";
            if (stage == "prior") return state + " Starting savings " + OpeningWallets[h] + ".";
            var w = Work.Workers[h];
            return state + " Outgoing policy " + Policy + ". Your last term: employer " +
                w.Employer + ", wage " + w.Wage + ", lost renewal " + (w.Cut ? "yes" : "no") +
                ", meals " + Served(h) + ", tax " + Book.Taxed(h) + ", aid " + Book.Aid(h) +
                ", spending " + PrivateSpend(h) + ", debt written off " + Book.WrittenOff(h) +
                (Plant != null && Book.Dividend(h) > 0 ? ", dividend " + Book.Dividend(h) : "") +
                ", cash " + Book.Cash(h) + ", still due " + Book.Owed(h) + ". Public balance " + Book.Treasury + ".";
        }
    }
}
