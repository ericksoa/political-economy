using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;

// Standalone regression. Both arms measure the same scripted hold and retry.
// Only one arm polls CapitalPanel, switching firms and receipt views. This
// exercises the buying gate, eligibility and settlement, not Unity rendering,
// native route restoration, live camera selection or inference scheduling.
namespace Game.Citizens
{
    internal enum CitizenAge { Adult, Elderly }
    internal struct Citizen
    {
        internal ushort m_PseudoRandom;
        internal short m_BirthDay;
        internal int m_Health;
        internal CitizenAge GetAge() { return CitizenAge.Adult; }
    }
    internal struct Household
    {
        internal int m_Resources, m_Income, m_ConsumptionPerDay;
        internal uint m_ShoppedValueLastDay;
    }
    internal struct HouseholdCitizen { }
    internal struct Worker { }
    internal struct Student { }
}
namespace Game.Companies { internal struct ResourceBuyer { } }
namespace Game.Economy
{
    internal enum Resource { Money }
    internal struct Resources { }
}
namespace Game.Simulation { internal class TimeSystem { } }
namespace Game.Buildings
{
    internal struct Renter { }
    internal struct PropertyRenter { internal Entity m_Property; internal int m_Rent; }
}
namespace Unity.Entities
{
    internal sealed class Entity
    {
        internal const Entity Null = null;
        internal readonly int Id;
        internal Entity(int id) { Id = id; }
    }
    internal sealed class World
    {
        internal readonly EntityManager EntityManager = new EntityManager();
        internal T GetExistingSystemManaged<T>() where T : class { return null; }
    }
    internal sealed class EntityManager
    {
        // Six single-adult homes, buildings 6 and 7, four firms and a separate shop.
        internal readonly Entity[] Ids = Enumerable.Range(0, 29).Select(i => new Entity(i)).ToArray();
        internal readonly int[] Cash = new int[29];
        internal readonly List<string> Writes = new List<string>();
        internal uint Frame;
        internal int Missing = -1;
        internal bool HasBuffer<T>(Entity e) { return e != null; }
        internal bool HasComponent<T>(Entity e)
        {
            return e != null && typeof(T) != typeof(Game.Citizens.Student) &&
                typeof(T) != typeof(Game.Companies.ResourceBuyer);
        }
    }
}
namespace UnityEngine
{
    internal struct Rect { internal Rect(int x, int y, int w, int h) { } }
    internal static class GUI
    {
        internal static readonly List<string> Labels = new List<string>();
        internal static void Label(Rect rect, string text, int style) { Labels.Add(text); }
    }
}

namespace CivicObserver
{
    internal static class ComponentReads
    {
        internal static T Read<T>(EntityManager em, Entity e)
        {
            if (typeof(T) == typeof(Game.Buildings.PropertyRenter))
                return (T)(object)new Game.Buildings.PropertyRenter { m_Property = em.Ids[6 + e.Id / 3], m_Rent = 20 };
            if (typeof(T) == typeof(Game.Citizens.Citizen))
                return (T)(object)new Game.Citizens.Citizen { m_PseudoRandom = (ushort)e.Id, m_BirthDay = 1, m_Health = 80 };
            if (typeof(T) == typeof(Game.Citizens.Household))
                return (T)(object)new Game.Citizens.Household { m_Resources = 1, m_Income = 50,
                    m_ConsumptionPerDay = 10, m_ShoppedValueLastDay = 10 };
            throw new InvalidOperationException(typeof(T).Name);
        }
        internal static Entity[] Renters(EntityManager em, Entity e) { return em.Ids.Skip((e.Id - 6) * 3).Take(3).ToArray(); }
        internal static Entity[] People(EntityManager em, Entity e) { return e.Id == em.Missing ? new Entity[0] : new[] { e }; }
        internal static int Money(EntityManager em, Entity e) { return em.Cash[e.Id]; }
        internal static int? ObservedAmount(EntityManager em, Entity e, Game.Economy.Resource resource)
        {
            return resource == Game.Economy.Resource.Money && em.HasBuffer<Game.Economy.Resources>(e)
                ? (int?)Money(em, e) : null;
        }
        internal static void SetMoney(EntityManager em, Entity e, int value)
        {
            em.Writes.Add(em.Frame + "/" + e.Id + "/" + em.Cash[e.Id] + ">" + value);
            em.Cash[e.Id] = value;
        }
    }
    internal sealed class ResidentReader
    {
        internal Entity Family(Entity e) { return e; }
        internal bool Valid(Entity e) { return e != null; }
        internal string Label(Entity e) { return "Seat " + e.Id; }
        internal string Counterparty(Entity e) { return Label(e); }
    }
    internal static class NearbyHomes
    {
        internal static Entity[] Find(EntityManager em, ResidentReader reader, Entity first) { return new[] { em.Ids[7] }; }
    }
    internal static class FirmPool
    {
        internal sealed class Firm
        {
            internal Entity Company;
            internal string Name;
            internal int Cash, Profit = 80, Payroll = 100, Workers = 5, MaxWorkers = 8, NativeOutput = 0;
        }
        private static List<Firm> Pair(EntityManager em, int first)
        {
            return Enumerable.Range(first, 2).Select(i => new Firm {
                Company = em.Ids[i], Name = "Company " + i, Cash = em.Cash[i] }).ToList();
        }
        internal static List<Firm> Find(EntityManager em, ResidentReader reader, List<Society.Seat> seats)
        { return Pair(em, 24); }
        internal static List<Firm> Partners(EntityManager em, ResidentReader reader, List<Society.Seat> seats, List<Firm> firms)
        { return Pair(em, 26); }
        internal static bool Refresh(EntityManager em, ResidentReader reader, Firm firm)
        {
            firm.Cash = ComponentReads.Money(em, firm.Company);
            return true;
        }
    }
    internal static class Observation { internal static string Amount(int? n) { return n.ToString(); } }
    internal sealed class LabChoice
    {
        internal const string HouseholdModel = "script";
        internal readonly Decision Trial = new Decision();
        internal HouseholdSession Session;
        internal bool Holding { get { return false; } }
        internal bool Release(EntityManager em) { return true; }
        internal void Join(Entity person, Entity home, Entity[] people, HouseholdSession session, uint frame)
        { Session = session; }
    }
    internal sealed class PurchaseProbe
    {
        internal readonly LabChoice Lab = new LabChoice();
        internal Purchase Pending { get { return null; } }
        internal void Before(World world, EntityManager em, ResidentReader reader, Entity person, uint frame, bool group)
        { Lab.Session.Observe(em, reader, frame, Lab.Trial); }
        internal void After(EntityManager em, ResidentReader reader, Entity person, uint frame, Game.Simulation.TimeSystem time) { }
    }
    public sealed partial class ObserverPanel
    {
        private const int Aqua = 0, small = 0, accent = 0, prose = 0, value = 0;
        private Society Group;
        private bool Click(int x, int width, string text, int y) { return false; }
        private void Fill(UnityEngine.Rect rect, int color) { }
        private void Row(int y, string title, string text) { }
        private void Section(int y, string title) { }

        internal void Poll(Society group)
        {
            Group = group;
            var project = group.Capital.Project;
            for (int i = 0; i < 2; ++i)
            {
                capitalFirm = i;
                capitalProof = false;
                DrawCapital(project);
                capitalProof = true;
                UnityEngine.GUI.Labels.Clear();
                DrawCapital(project);
                foreach (string receipt in project.Plants[i].Receipts)
                    if (!UnityEngine.GUI.Labels.Contains(receipt)) throw new Exception("Receipt missing from panel");
            }
        }
    }

    internal sealed class ObservationGate
    {
        private const int Owner = 5, Producer = 24, Buyer = 26, Supplier = 27, Shop = 28;
        private const uint Hold = 32, Retry = Hold + Decision.Interval, Close = Retry + Decision.Interval;
        private readonly World world = new World();
        private readonly ResidentReader reader = new ResidentReader();
        private readonly ObserverPanel display;
        private readonly Society group;
        private readonly EntityManager em;
        private readonly LaborMarket market;
        private readonly Production project;

        private static void Check(bool ok, string why)
        {
            if (!ok) throw new Exception(why);
        }

        private ObservationGate(bool poll)
        {
            em = world.EntityManager;
            new[] { 100, 100, 100, 200, 100, 300 }.CopyTo(em.Cash, 0);
            for (int i = Producer; i <= Supplier; ++i) em.Cash[i] = 4000;
            em.Cash[Shop] = 100;
            string reason;
            group = Society.Start(em, reader, em.Ids[0], 0, out reason, true, true, true, true, false);
            Check(group != null, reason);
            group.Stopping = false;
            market = group.Labor.Market;
            project = group.Capital.Project;
            if (poll) display = new ObserverPanel();
        }

        private void Buy(uint frame)
        {
            em.Frame = frame;
            if (display != null) display.Poll(group);
            group.Buying(world, reader, frame, true);
            if (display != null) display.Poll(group);
            Check(group.StopReason == null, group.StopReason);
            Check(em.Cash.Sum() == 17000, "Unbalanced accounts at " + frame);
        }

        private void PayReport(int home, int wage)
        {
            Check(market.Book.Reserve(home, 0, wage, false), "Reserve contract");
            string error;
            Check(market.Book.Pay(home, i => em.Cash[i],
                (i, amount) => ComponentReads.SetMoney(em, em.Ids[i], amount), out error), error);
            market.Bids.Add(new LaborMarket.Bid { Home = home, Firm = 0, Wage = wage, Paid = true });
        }

        private Purchase Sample()
        {
            var before = new Accounts { Payer = em.Cash[Owner], Seller = em.Cash[Shop], Day = 1,
                Shopping = 0, Stock = 5, Resources = 1 };
            return new Purchase { Before = before, After = before, Payer = "Home", Seller = "Shop",
                Holder = "Adult", Product = "Food", Quantity = 1, Clock = "Test", Online = false,
                Bought = false, Incomplete = false, Competing = false };
        }

        private string Replay(bool lost)
        {
            var seat = group.Seats[Owner];
            var trial = seat.Probe.Lab.Trial;
            var plant = project.Plants[0];
            var account = plant.Account;
            var cash = em.Cash;

            // Payroll is complete when the invoice becomes due between samples.
            market.Start();
            em.Frame = Hold;
            PayReport(0, 32);
            PayReport(1, 40);
            var first = Sample();
            seat.Session.Take(em, reader, Hold, seat.Anchor, em.Ids[Shop], first, trial);
            trial.Arm(Choice.Defer);
            trial.Begin(Hold);
            trial.Finish(Hold, first, true, true);
            Check(group.Capital.Due && group.Capital.BetweenSamples(), "Hold did not block a due close");
            Buy(Retry);
            Check(!project.Closed && em.Writes.Count == 4 && cash[Buyer] == 4000,
                "A ledger transfer intervened before retry");

            // The scripted game purchase is separate from the mod's write trace.
            var next = Sample();
            cash[Owner] -= 10;
            cash[Shop] += 10;
            next.After = new Accounts { Payer = cash[Owner], Seller = cash[Shop], Day = 1,
                Shopping = 10, Stock = 4, Resources = 2 };
            trial.Finish(Retry, next, true, true);
            Check(trial.Restored && trial.DebitOnRetry && next.CashMatched && !group.Capital.BetweenSamples(),
                "Retry must retain the purchase debit and clear the short gate");
            if (lost) em.Missing = Owner;
            Check(seat.Session.InCheckout && !group.District.Eligible(em, reader, Owner, Close),
                "Ordinary eligibility must still respect follow-up");
            Buy(Close);
            int dividend = lost ? 0 : 18;
            Check(project.Closed && !group.Capital.Due && seat.Session.Finished == lost &&
                group.District.Eligible(em, reader, Owner, Close, true) == !lost &&
                account.Revenue == 120 && account.Dividends == 6 + dividend &&
                project.Payouts[Owner] == dividend && project.Payouts[3] == 6 &&
                cash[Owner] == 290 + dividend && cash[3] == 206 && cash[Buyer] == 3880 &&
                cash[Producer] == 4042 - dividend && plant.Receipts.Count == (lost ? 2 : 3),
                "Wrong owner eligibility, sale or dividend on first update after retry");
            Buy(Close + Decision.Interval);
            Check(em.Writes.Count == (lost ? 8 : 10), "Duplicate sale or dividend");
            project.Choose(0, new ModelAnswer { Selection = "invest", Reason = "Scripted purchase" });
            Buy(Close + 2 * Decision.Interval);
            Buy(Retry + BuyingWindow.FollowUp);
            Check(account.Life == 2 && cash[Supplier] == 4024 && em.Writes.Count == (lost ? 10 : 12) &&
                (lost || (!seat.Session.InCheckout && seat.Session.FollowUp != null)),
                "Follow-up lost or equipment purchase repeated");

            // Advance the books explicitly. A forecast is possible, but a
            // cancelled negotiation cannot produce a sale or pause depreciation.
            market.Reset();
            project.Open(++group.Round, market);
            market.Observe(0, group.Seats[0].Snapshot);
            market.Bids.Add(new LaborMarket.Bid { Home = 2 });
            market.Start();
            Check(market.MachineReport(0) != null && !market.Validate(b => false) && market.Cancelled,
                "Missing active machine or cancellation");
            int writes = em.Writes.Count;
            em.Frame = Neighborhood.Term + Decision.Interval;
            if (display != null) display.Poll(group);
            Check(group.Capital.Settle(em, reader, em.Frame) && group.Capital.Settle(em, reader, em.Frame + 1),
                "Cancelled close failed");
            if (display != null) display.Poll(group);
            Check(project.Closed && account.Term == 2 && account.Life == 1 && account.Depreciation == 12 &&
                account.SaleDue == 0 && account.Revenue == 0 && account.Dividends == 0 &&
                plant.MachineReport == null && plant.Receipts.Count == 0 && !project.NeedsDecision(0) &&
                em.Writes.Count == writes && cash[Producer] == 4000 + account.NetCash &&
                account.NetCash + account.BookValue == account.Retained && cash.Sum() == 17000,
                "Cancelled round invented a sale, dividend or equipment life");
            return string.Join(",", em.Writes) + "|" + string.Join(",", cash);
        }

        private static void Main()
        {
            foreach (bool lost in new[] { false, true })
            {
                string quiet = new ObservationGate(false).Replay(lost);
                string shown = new ObservationGate(true).Replay(lost);
                Check(quiet == shown, "Display polling changed write timing, ordering or balances");
                Console.WriteLine("Capital display off/on matched, roster {0}: {1}", lost ? "lost" : "intact", quiet);
            }
        }
    }
}
