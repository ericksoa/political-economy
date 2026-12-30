using System;
using System.Collections.Generic;
using Game.Buildings;
using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Unity.Entities;
using UnityEngine;

// Fictional components for the standalone rehearsal. Exercise the real
// reflection readers, including a resource lookup that defaults to zero.
namespace Unity.Entities
{
    public sealed class Entity
    {
        public const Entity Null = null;
        public int Index, Version = 1;
        internal Entity(int index) { Index = index; }
        internal readonly Dictionary<Type, object> Data = new Dictionary<Type, object>();
        internal void Put<T>(T value) { Data[typeof(T)] = value; }
        internal void Remove<T>() { Data.Remove(typeof(T)); }
    }
    public sealed class Buffer<T>
    {
        private readonly T[] values;
        internal Buffer(T[] items) { values = items; }
        public int Length { get { return values.Length; } }
        public T this[int i] { get { return values[i]; } }
    }
    public sealed class EntityManager
    {
        internal List<string> Samples;
        public bool ArrivedEnabled;
        public bool IsComponentEnabled<T>(Entity e) { return HasComponent<T>(e) && ArrivedEnabled; }
        public bool Exists(Entity e) { return e != null; }
        public bool HasComponent<T>(Entity e) { return e.Data.ContainsKey(typeof(T)); }
        public bool HasBuffer<T>(Entity e) { return HasComponent<T[]>(e); }
        public T GetComponentData<T>(Entity e) { return (T)e.Data[typeof(T)]; }
        public Buffer<T> GetBuffer<T>(Entity e, bool readOnly)
        {
            if (!readOnly) throw new Exception("Writable buffer requested");
            return new Buffer<T>(GetComponentData<T[]>(e));
        }
        internal bool AllowReplan;
        public void SetComponentData<T>(Entity e, T value)
        {
            if (!AllowReplan || typeof(T) != typeof(PathOwner) ||
                ((PathOwner)(object)value).m_State != PathFlags.Obsolete) throw new Exception("Component write");
            e.Put(value);
        }
    }
    public sealed class World
    {
        public readonly EntityManager EntityManager = new EntityManager();
        public T GetExistingSystemManaged<T>() where T : class { return new Game.Simulation.TimeSystem() as T; }
    }
}
namespace Game
{
    public enum SystemUpdatePhase { }
    public abstract class GameSystemBase
    {
        protected World World;
        public abstract int GetUpdateInterval(SystemUpdatePhase phase);
        protected abstract void OnUpdate();
    }
}
namespace Game.Simulation { public class TimeSystem { public int year = 2026; public float normalizedTime = .5f; } }
namespace Game.UI { public class NameSystem { public string GetRenderedLabelName(Entity e) { return null; } } }
namespace Game.Common { public struct Deleted { } public struct Target { public Entity m_Target; } }
namespace Game.Tools { public struct Temp { } }
namespace Game.Creatures { public struct Resident { public Entity m_Citizen; } public struct CurrentVehicle { public Entity m_Vehicle; } }
namespace Game.Net
{
    public struct ConnectedEdge { public Entity m_Edge; }
    public struct Edge { public Entity m_Start, m_End; }
}
namespace Game.Objects
{
    public struct OutsideConnection { }
    public struct Unspawned { }
    public struct Position { public float x, z; }
    public struct Transform { public Position m_Position; }
}
namespace Game.Buildings
{
    public struct Building { public Entity m_RoadEdge; }
    public struct ConnectedBuilding { public Entity m_Building; }
    public struct PropertyRenter { public Entity m_Property; public int m_Rent; }
    public struct Renter { public Entity m_Renter; }
}
namespace Game.Citizens
{
    public struct Citizen { public int Happiness, m_Health; public int GetAge() { return 40; } }
    public struct Household
    {
        public int m_Resources, m_Income, m_ConsumptionPerDay;
        public uint m_LastDayFrameIndex, m_ShoppedValuePerDay, m_ShoppedValueLastDay;
    }
    public struct HouseholdMember { public Entity m_Household; }
    public struct HouseholdCitizen { public Entity m_Citizen; }
    public struct Worker { public Entity m_Workplace; public int m_Shift; }
    public struct Student { public Entity m_School; }
    public enum Purpose { None = 0, Shopping = 1, GoingHome, PathFailed }
    public struct Arrived { }
    public struct TripNeeded { public Entity m_TargetAgent; public Purpose m_Purpose; public Resource m_Resource; }
    public struct TravelPurpose { public Purpose m_Purpose; public Resource m_Resource; }
    public struct CurrentTransport { public Entity m_CurrentTransport; }
    public struct CurrentBuilding { public Entity m_CurrentBuilding; }
    public struct ResourceBought { public Entity m_Payer, m_Seller; public Resource m_Resource; public int m_Amount; }
}
namespace Game.Companies
{
    public struct CompanyData { public Entity m_Brand; }
    public struct CompanyStatisticData { public int m_WagePaid, m_Profit; }
    public struct CommercialCompany { }
    public struct ServiceAvailable { public int m_ServiceAvailable; }
    public struct ResourceSeller { }
    public struct OnlineShopping { }
    public struct ResourceBuyer { public Entity m_Payer; public Resource m_ResourceNeeded; public int m_AmountNeeded; }
}
namespace Game.Pathfind
{
    public enum PathFlags { Pending = 1, Failed = 2, Obsolete = 4 }
    public struct PathOwner { public PathFlags m_State; }
    public struct PathInformation { public Entity m_Destination; public PathFlags m_State; }
}
namespace Game.Prefabs
{
    public struct ResourceData { public int m_Weight; }
    public class ResourceSystem { public Entity GetPrefab(Resource item) { return null; } }
}
namespace Game.Economy
{
    public enum Resource { NoResource, Money, Food, ConvenienceFood, Meals, Textiles }
    public struct Resources { public Resource m_Resource; public int m_Amount; }
    public static class EconomyUtils
    {
        public static int GetMarketPrice(Game.Prefabs.ResourceData data) { throw new NotSupportedException(); }
        public static int GetResources(Resource item, Buffer<Resources> values)
        {
            for (int i = 0; i < values.Length; i++)
                if (values[i].m_Resource == item) return values[i].m_Amount;
            return 0;
        }
    }
}

// Clicks use panel coordinates. No rendering, font or game input claims.
namespace UnityEngine
{
    internal struct Color { internal Color(float r, float g, float b) { } }
    internal struct Vector2 { internal int x, y; }
    internal sealed class Event
    {
        internal static readonly Event current = new Event();
        internal Vector2 mousePosition;
    }
    internal struct Rect
    {
        private readonly int left, top, right, bottom;
        internal Rect(int x, int y, int w, int h) { left = x; top = y; right = x + w; bottom = y + h; }
        internal bool Contains(Vector2 p) { return p.x >= left && p.x < right && p.y >= top && p.y < bottom; }
    }
    internal static class GUI
    {
        internal static readonly List<string> Labels = new List<string>();
        internal static void Label(Rect box, string text, int style) { Labels.Add(text); }
        internal static bool Button(Rect box, string text, int style) { return box.Contains(Event.current.mousePosition); }
    }
}

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private const int title = 0, small = 0, accent = 0, prose = 0, value = 0, label = 0, empty = 0, button = 0;
        private static readonly Color Strip = new Color(), Gold = new Color();
        internal ReceiptAudit Trace;
        private static void Fill(Rect box, Color tint) { }
        private static void Section(int y, string text) { }
        private static void Row(int y, string field, string text) { GUI.Label(new Rect(), text, value); }
        private static bool Click(int x, int width, string text, int y)
        { return GUI.Button(new Rect(x, y, width, 28), text, button); }

        internal void Orders(int want, int x = 0)
        {
            GUI.Labels.Clear();
            Event.current.mousePosition = new Vector2 { x = x, y = 944 };
            DrawOrderTrail();
            Event.current.mousePosition = new Vector2();
            if (orderFirst != want || !GUI.Labels.Contains(Trace.Order.Account) ||
                !GUI.Labels.Contains(Trace.Order.Events[want].Text))
                throw new Exception("Order panel lost state");
        }

        internal void Browse(int index, int x = 0, int y = 0)
        {
            bool navigating = receiptDetail && index >= 0;
            GUI.Labels.Clear();
            Event.current.mousePosition = new Vector2 { x = x, y = y };
            DrawReceipts(new Observation());
            if (navigating && !GUI.Labels.Contains(Trace.Rows[index].Holder))
                throw new Exception("Navigation showed previous holder");
            Event.current.mousePosition = new Vector2();
            GUI.Labels.Clear();
            DrawReceipts(new Observation());
            if (GUI.Labels.Count == 0 || receiptDetail != (index >= 0) || (index >= 0 &&
                (receiptIndex != index || !GUI.Labels.Contains(Trace.Rows[index].Holder))))
                throw new Exception("Wrong receipt view");
        }

        internal void Trips(int index, int x = 0, int y = 0)
        {
            GUI.Labels.Clear();
            Event.current.mousePosition = new Vector2 { x = x, y = y };
            DrawRefunds();
            Event.current.mousePosition = new Vector2();
            GUI.Labels.Clear();
            DrawRefunds();
            if (viewedRefunds != Trace.Refunds || refundDetail != (index >= 0) ||
                (index >= 0 && (refundIndex != index || !GUI.Labels.Contains(Trace.Refunds.Cases[index].Person) ||
                !GUI.Labels.Contains("Unverified"))) || (index < 0 && !GUI.Labels.Contains("Outcome")))
                throw new Exception("Trip panel lost selection, list or evidence qualification");
        }
    }

    internal static class ResidentSystem
    {
        internal static void BuyingStep(World world, bool before) { throw new Exception("Unexpected dispatch"); }
    }
    // An audit probe may finalize a passive sample, never enter the control path.
    internal sealed class LabChoice
    {
        internal readonly Decision Trial = new Decision();
        internal void Reset() { throw new Exception("Unexpected reset"); }
        internal void Before(World w, ResidentReader r, Entity p, Entity h, Entity[] members,
            Entity source, Entity seller, Resource item, uint frame, Purchase purchase)
        { throw new Exception("Checkout controls invoked"); }
        internal void After(EntityManager em, uint frame, Purchase purchase)
        {
            if (em.Samples != null) em.Samples.Add(frame + "/" + purchase.Payer + "/" + purchase.Debit);
            if (Trial.Started || Trial.Stop != null || Trial.Mode != Choice.Unchanged)
                throw new Exception("Active trial");
        }
    }

    internal sealed class Receipts
    {
        private readonly World world = new World();
        private readonly ResidentReader reader;
        private readonly Entity pin = new Entity(1), other = new Entity(2), home = new Entity(3),
            neighbor = new Entity(4), seller = new Entity(5);
        private readonly ReceiptAudit audit;
        private uint frame;

        private static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }

        private static void Balance(Entity e, int? cash, int stock = 0)
        {
            var food = new Resources { m_Resource = Resource.Food, m_Amount = stock };
            e.Put(cash.HasValue ? new[] { food, new Resources { m_Resource = Resource.Money, m_Amount = cash.Value } }
                : new[] { food });
        }

        private static void Enroll(Entity site, Entity family, Entity person)
        {
            family.Put(new PropertyRenter { m_Property = site });
            family.Put(new Household());
            family.Put(new[] { new HouseholdCitizen { m_Citizen = person } });
            person.Put(new Citizen());
            person.Put(new HouseholdMember { m_Household = family });
            Balance(family, 100);
        }

        private Receipts(bool order = false, bool refunds = false)
        {
            reader = new ResidentReader(world.EntityManager, null);
            var site = new Entity(6);
            Enroll(site, home, pin);
            Enroll(site, neighbor, other);
            site.Put(new[] { new Renter { m_Renter = neighbor }, new Renter { m_Renter = home },
                new Renter { m_Renter = neighbor } });
            seller.Put(new ResourceSeller());
            Balance(seller, 0, 5);
            audit = ReceiptAudit.Begin(world.EntityManager, reader, pin, 0, order, refunds);
            Check(audit != null && audit.Homes == 2, "Duplicate renter entered cohort");
        }

        private void Step(Action change = null)
        {
            frame += 16;
            audit.Step(world, reader, frame, true);
            if (change != null) change();
            audit.Step(world, reader, frame, false);
        }

        private void Record(Entity actor, Entity payer)
        {
            actor.Put(new ResourceBought { m_Payer = payer, m_Seller = seller, m_Resource = Resource.Food, m_Amount = 2 });
        }

        private void Pay()
        {
            Balance(home, 90);
            home.Put(new Household { m_Resources = 2, m_ShoppedValuePerDay = 10 });
        }

        private void SixHours()
        {
            Step(Pay);
            Check(audit.Rows.Count == 0 && audit.Unlinked == 1 && audit.UnlinkedDebit == 10, "Unlinked payment lost");
            for (int i = 1; i < 4095; i++) Step();
            Check(!audit.Complete && audit.Paired == 4095, "Closed early");
            var shop = new Entity(7);
            shop.Put(new Building());
            shop.Put(new[] { new Renter { m_Renter = seller } });
            seller.Put(new PropertyRenter { m_Property = shop });
            seller.Put(new CompanyData());
            Record(pin, home);
            Step(delegate {
                Balance(home, 80);
                home.Put(new Household { m_Resources = 4, m_ShoppedValuePerDay = 20 });
                Balance(seller, 10, 3);
            });
            var row = audit.Rows[0];
            Check(!audit.Complete && audit.Paired == 4096 && audit.Frame == 65536 && row.Seat == 1 &&
                row.Verdict == "Local record and amounts agree" && row.Clock == "12:00", "Final pair not matched");
            Step(delegate { Balance(home, 70); Balance(seller, 15, 3); });
            Check(!row.LaterRecord && row.OriginalPresent, "Retained record counted twice");
            Step(delegate { pin.Remove<ResourceBought>(); });
            Step(delegate { Record(pin, home); });
            Check(row.LaterRecord && row.Record.Contains("+48"), "Reappearing record missed");
            for (int i = 3; i < 114; i++) Step();
            Check(!audit.Complete && row.Window.Pairs == 114, "Follow-up closed early");
            Step();
            Check(audit.Complete && audit.Paired == 4096 && audit.TotalDebit == 20 && audit.Rows.Count == 1 &&
                audit.LocalMatches == 10 && audit.RequestMatches == 0 &&
                row.Window.Done && row.Window.Pairs == 115 && !row.Window.Gap && row.Window.Net == 5 &&
                row.Credit == 10, "Follow-up altered sample or attributed later credit");
        }

        private void Outside(int? cash)
        {
            seller.Put(new Game.Objects.OutsideConnection());
            Balance(seller, cash);
            pin.Put(new ResourceBuyer { m_Payer = home, m_ResourceNeeded = Resource.Food, m_AmountNeeded = 2 });
            pin.Put(new PathInformation { m_Destination = seller });
            Step(Pay);
            var row = audit.Rows[0];
            Check(row.Verdict == "Outside target / recipient unverified" && row.Credit == cash &&
                row.Window.Gap == !cash.HasValue && row.TargetCash.Contains(cash.HasValue ? "0" : "absent"),
                "Missing outside account confused with zero");
            Step(delegate { pin.Remove<ResourceBuyer>(); Record(pin, home); });
            Check(row.LaterRecord && row.Verdict.Contains("unverified"), "Later record promoted request");
        }

        private void RequestOnly()
        {
            pin.Put(new ResourceBuyer { m_Payer = home, m_ResourceNeeded = Resource.Food, m_AmountNeeded = 2 });
            pin.Put(new PathInformation { m_Destination = seller });
            Step(delegate { Pay(); Balance(seller, 10, 3); });
            var row = audit.Rows[0];
            Check(row.Verdict.Contains("request only") && audit.TotalDebit == 10 && audit.LocalMatches == 0 &&
                audit.RequestMatches == 10, "Equal cash alone became confirmed spending");
            Step(delegate { pin.Remove<ResourceBuyer>(); Record(pin, home); });
            Step(delegate { pin.Put(new OnlineShopping()); });
            Check(row.LaterRecord && row.Online.Contains("later yes") && audit.LocalMatches == 0,
                "Later record hid the online marker or revised the original grade");
        }

        private void Limits()
        {
            Record(pin, home);
            for (int i = 1; i <= 49; i++) Step(delegate { Balance(home, 100 - i); });
            Check(audit.Rows[1].Gap && audit.Rows[1].Extra.Contains("Retained") && audit.Rows[1].Credit == null,
                "A retained component attributed another debit");
            Check(audit.Dropped == 1 && audit.TotalDebit == 49 && audit.Rows.Count == 48,
                "Row cap lost debit or overwrote a row");
            Balance(home, null);
            Step(delegate { Balance(home, 0); });
            Check(audit.MissingCash == 1 && audit.TotalDebit == 49 && audit.Dropped == 1,
                "Absent payer balance became a debit");
        }

        private void Shared()
        {
            Record(pin, home);
            Record(other, neighbor);
            Step(delegate { Pay(); Balance(neighbor, 90); Balance(seller, 20, 1); });
            Check(audit.Rows.Count == 2 && audit.Rows.TrueForAll(r => r.Gap && r.Window == null &&
                r.Credit == null && r.StockOut == null && r.Extra.Contains("Shared")), "Shared credit leaked");
        }

        private string Replay(bool display)
        {
            var samples = world.EntityManager.Samples = new List<string>();
            var panel = new ObserverPanel { Trace = audit };
            if (display) panel.Browse(-1);
            Record(pin, home);
            Step(delegate { Pay(); Balance(seller, 10, 3); });
            if (display) panel.Browse(0, 30, 245);
            pin.Remove<ResourceBought>();
            Record(other, neighbor);
            Step(delegate { Balance(neighbor, 93); Balance(seller, 17, 1); });
            if (display) panel.Browse(1, 350, 195);
            Step();
            if (display) panel.Browse(0, 155, 195);
            Step();
            if (display) panel.Browse(-1, 35, 195);
            Step();
            Check(samples.Count == 10 && audit.Rows.Count == 2 && audit.Active == 2 &&
                audit.TotalDebit == 17 && audit.Paired == 5 && !audit.Stopping, "Sample count or totals changed");
            foreach (var r in audit.Rows)
                samples.Add(string.Join("/", r.Seat, r.Frame, r.Debit, r.Credit, r.StockOut, r.Verdict,
                    r.Window.Pairs, r.Window.Net, r.Window.Inflow, r.Window.Outflow, r.LaterRecord, r.Gap));
            return string.Join("|", samples);
        }

        private void CheckBalances()
        {
            var em = world.EntityManager;
            Check(ComponentReads.ObservedAmount(em, pin, Resource.Money) == null, "Missing balance buffer");
            Balance(seller, null, 0);
            Check(ComponentReads.ObservedAmount(em, seller, Resource.Food) == 0 &&
                ComponentReads.ObservedAmount(em, seller, Resource.Money) == null, "Stock zero implied cash");
            var probe = new PurchaseProbe();
            Record(pin, home);
            probe.Before(world, em, reader, pin, 16, false);
            Pay();
            probe.After(em, reader, pin, 16, null);
            Check(probe.Latest.Before.Seller == null && probe.Latest.Credit == null &&
                probe.Latest.StockOut == 0, "Ordinary panel inferred missing credit");
            var zero = new Resources { m_Resource = Resource.Money, m_Amount = 0 };
            seller.Put(new[] { zero, zero });
            Check(ComponentReads.ObservedAmount(em, seller, Resource.Money) == null, "Duplicate entry accepted");
        }

        private void Open()
        {
            pin.Put(new ResourceBuyer { m_Payer = home, m_ResourceNeeded = Resource.Food, m_AmountNeeded = 2 });
            pin.Put(new PathInformation { m_Destination = seller });
        }

        private void Follow(bool display)
        {
            var m = world.EntityManager;
            var order = audit.Order;
            var shop = new Entity(7);
            shop.Put(new Building());
            shop.Put(new[] { new Renter { m_Renter = seller } });
            seller.Put(new PropertyRenter { m_Property = shop });
            seller.Put(new CompanyData());
            Open();
            pin.Put(new Arrived());
            order.Sample(m, reader, 15, "Sim");
            Step(delegate { Pay(); Balance(seller, 10, 3); });
            Check(!order.Events.Exists(e => e.Text.Contains("Arrival marker")), "Disabled arrival counted");
            Check(order.TargetCash.Contains("+10") && order.Stock.Contains("out +2") &&
                order.Receipt.StartsWith("No purchase"), "Paired movement became a receipt");
            pin.Remove<ResourceBuyer>();
            pin.Put(new[] { new TripNeeded { m_TargetAgent = seller, m_Resource = Resource.Food, m_Purpose = Purpose.Shopping } });
            order.Sample(m, reader, 16, "Post");
            pin.Put(new TravelPurpose { m_Resource = Resource.Food, m_Purpose = Purpose.Shopping });
            pin.Put(new Game.Common.Target { m_Target = shop });
            order.Sample(m, reader, 16, "Sim");
            pin.Remove<TripNeeded[]>();
            pin.Put(new CurrentBuilding { m_CurrentBuilding = shop });
            m.ArrivedEnabled = true;
            Record(pin, home);
            order.Sample(m, reader, 17, "Sim");
            order.Sample(m, reader, 17, "Post");
            Check(order.Events.Exists(e => e.Frame == 16 && e.Text == "Request absent") &&
                order.Events.Exists(e => e.Text.Contains("Queued Food") && e.Text.Contains("match")) &&
                order.Events.Exists(e => e.Frame == 17 && e.Text.Contains("Arrival marker")) &&
                order.Outcome.Contains("at target") && order.Outcome.Contains("unknown"), "Lost trip evidence");
            Check(order.Events.FindAll(e => e.Text.Contains("record x")).Count == 1 &&
                order.Receipt.Contains("Food x2") && order.TargetCash.Contains("+10"), "Repeated record changed account");
            pin.Remove<ResourceBought>();
            order.Sample(m, reader, 18, "Sim");
            Record(other, neighbor);
            pin.Put(new TravelPurpose { m_Purpose = Purpose.GoingHome });
            order.Sample(m, reader, 19, "Sim");
            if (display)
            {
                var panel = new ObserverPanel { Trace = audit };
                panel.Orders(0);
                panel.Orders(12, 350);
                panel.Orders(0, 55);
            }
            Check(!order.Finished(15 + OrderTrail.FollowFrames - 1) &&
                order.Finished(15 + OrderTrail.FollowFrames) && audit.TotalDebit == 10 &&
                !audit.Stopping && order.Coverage.Contains("Gaps 0"), "Follow-up horizon or display changed");
        }

        private void AvatarRecord()
        {
            var avatar = new Entity(8);
            Open();
            Step(Pay);
            pin.Put(new CurrentTransport { m_CurrentTransport = avatar });
            avatar.Put(new Game.Creatures.Resident { m_Citizen = other });
            Record(avatar, home);
            audit.Order.Sample(world.EntityManager, reader, 17, "Sim");
            Check(audit.Order.Receipt.StartsWith("No purchase"), "Wrong avatar credited");
            avatar.Put(new Game.Creatures.Resident { m_Citizen = pin });
            audit.Order.Sample(world.EntityManager, reader, 18, "Sim");
            Check(audit.Order.Receipt.Contains("Food x2") && audit.Order.Outcome.Contains("unknown"),
                "Linked avatar record missed or promoted to settlement");
        }

        private void NoDelivery()
        {
            var order = audit.Order;
            Open();
            Step();
            pin.Remove<ResourceBuyer>();
            pin.Put(new TravelPurpose { m_Purpose = Purpose.PathFailed });
            Step();
            Check(order.Account.StartsWith("No paired") && order.Outcome.Contains("Cleared") &&
                order.Events.Exists(e => e.Text.Contains("PathFailed")), "Failed path treated as delivery");
            Open();
            Step(Pay);
            Check(audit.Complete && order.Outcome.Contains("New request") && order.Account.StartsWith("No paired"),
                "Fresh request silently joined to first one");
        }

        private void Sim(uint tick)
        {
            audit.SimStep(world.EntityManager, reader, tick);
        }

        private RefundCase Checkout()
        {
            Open();
            Step(delegate { Pay(); Balance(seller, 10, 3); });
            pin.Remove<ResourceBuyer>();
            var trip = audit.Refunds.Cases[0];
            Check(trip.Seat == 1 && trip.Debit == 10 && !trip.Done, "Original checkout lost");
            return trip;
        }

        private void Shopping()
        {
            pin.Put(new TravelPurpose { m_Purpose = Purpose.Shopping, m_Resource = Resource.Food });
        }

        private string TripReplay(bool display)
        {
            var panel = new ObserverPanel { Trace = audit };
            var samples = world.EntityManager.Samples = new List<string>();
            var trips = audit.Refunds;
            if (display) panel.Trips(-1);
            other.Put(new ResourceBuyer { m_Payer = neighbor, m_ResourceNeeded = Resource.Food, m_AmountNeeded = 1 });
            var trip = Checkout();
            if (display) panel.Trips(0, 30, 245);
            pin.Put(new[] { new TripNeeded { m_TargetAgent = seller, m_Purpose = Purpose.Shopping, m_Resource = Resource.Food } });
            Shopping();
            Sim(17);
            Check(trip.Trip.Contains("Queue 17") && trip.Trip.Contains("shopping 17") &&
                trip.Trip.Contains("cleared request 17") && !trip.Failed && !trip.Done,
                "Cleared request ended ongoing shopping");
            if (display) panel.Trips(1, 350, 195);
            pin.Remove<TripNeeded[]>();
            pin.Put(new TravelPurpose { m_Purpose = Purpose.PathFailed });
            Sim(18);
            Check(trips.Failures == 1 && trip.Failure.Contains("18") && trip.Failure.Contains("after debit") &&
                trips.Full == 0 && !trip.Visited, "Path failure lost or counted as a return");
            if (display) panel.Trips(0, 155, 195);
            Balance(home, 100);
            Balance(seller, 0, 5);
            Sim(19);
            if (display) panel.Trips(-1, 35, 195);
            Sim(20);
            Check(trips.Cases.Count == 2 && trips.Full == 1 && trips.Partial == 0 && trips.UnknownCash == 1 &&
                trip.Candidate.Contains("10 at 19") && trip.Candidate.Contains("stock +2") &&
                trip.Evidence.Contains("unlinked") && trips.Ticks == 4 && trips.Gaps == 0 &&
                audit.TotalDebit == 10 && audit.Paired == 1 && !audit.Stopping, "Delayed return evidence changed");
            foreach (var c in trips.Cases)
                samples.Add(string.Join("/", c.Seat, c.Request, c.Trip, c.Path, c.Failure, c.Visit, c.End,
                    c.Cash, c.Stock, c.Coverage, c.Credits, c.Candidate, c.Evidence, c.Full, c.Partial));
            if (display)
            {
                panel.Trips(1, 30, 290);
                var next = new Receipts(refunds: true);
                panel.Trace = next.audit;
                panel.Trips(-1);
                panel.Trips(-1, 350, 60);
                next.Open();
                next.Sim(1);
                next.Step(next.Pay);
                Check(next.audit.Stopping && next.audit.Refunds.Ticks == 0 && next.audit.Paired == 0 &&
                    next.audit.Refunds.Cases.Count == 0 && !audit.Stopping, "Stop affected wrong trace or kept sampling");
            }
            return string.Join("|", samples);
        }

        private void ExitAndIncome()
        {
            var trip = Checkout();
            Shopping();
            Sim(17);
            pin.Put(new TravelPurpose { m_Purpose = Purpose.GoingHome });
            Balance(home, 100);
            Sim(18);
            Balance(seller, 0, 3);
            Sim(19);
            Check(!trip.Failed && !trip.Visited && trip.Result == "Exit / no visit" && trip.Observable &&
                trip.Credits.Contains("Home rises 10") && trip.Full == 0 && trip.Partial == 0,
                "Exit implied failure or unrelated income paired with a later seller loss");
        }

        private void ShopVisit()
        {
            var shop = new Entity(7);
            shop.Put(new Building());
            shop.Put(new[] { new Renter { m_Renter = seller } });
            seller.Put(new PropertyRenter { m_Property = shop });
            seller.Put(new CompanyData());
            var trip = Checkout();
            pin.Put(new CurrentBuilding { m_CurrentBuilding = shop });
            pin.Put(new Arrived());
            world.EntityManager.ArrivedEnabled = true;
            pin.Put(new TravelPurpose { m_Purpose = Purpose.Shopping, m_Resource = Resource.NoResource });
            Sim(17);
            Check(!trip.Visited, "Unrelated item credited as visit");
            Shopping();
            world.EntityManager.ArrivedEnabled = false;
            Sim(18);
            Check(!trip.Visited, "Disabled marker credited as arrival");
            world.EntityManager.ArrivedEnabled = true;
            Sim(19);
            Check(audit.Refunds.Visits == 1 && trip.Visit.Contains("19") && !trip.Failed && trip.Full == 0,
                "Matching visit to leased site missed");
        }

        private void AvatarFailure()
        {
            var trip = Checkout();
            Shopping();
            var avatar = new Entity(8);
            pin.Put(new CurrentTransport { m_CurrentTransport = avatar });
            avatar.Put(new PathOwner { m_State = PathFlags.Failed });
            avatar.Put(new Game.Creatures.Resident { m_Citizen = other });
            Sim(17);
            Check(!trip.Failed, "Wrong traveler's path flag credited");
            avatar.Put(new Game.Creatures.Resident { m_Citizen = pin });
            Sim(18);
            Balance(home, 94);
            Balance(seller, 6, 3);
            Sim(19);
            Check(trip.Failed && trip.Failure.Contains("18") && trip.Partial == 1 && trip.Full == 0 &&
                trip.Candidate.Contains("4 at 19"), "Linked path failure or partial pair lost");
        }

        private void MissingOrZero(int? cash)
        {
            var trip = Checkout();
            Balance(home, 100);
            Balance(seller, cash, 3);
            Sim(17);
            Check(trip.Observable == cash.HasValue && trip.Full == (cash.HasValue ? 1 : 0) &&
                audit.Refunds.UnknownCash == (cash.HasValue ? 0 : 1), "Missing seller entry treated as zero");
            Balance(seller, 0, 3);
            Sim(18);
            Check(trip.Full == (cash.HasValue ? 1 : 0), "Restored account bridged missing cash");
        }

        private void RouteEvidence()
        {
            Open();
            pin.Put(new PathInformation { m_State = PathFlags.Failed, m_Destination = seller });
            Sim(1);
            pin.Remove<ResourceBuyer>();
            Sim(2);
            var t = audit.Refunds.Cases[0];
            Check(t.Failed && !t.Debit.HasValue && !t.Observable && !t.Visited && t.Full == 0,
                "Path failure without a debit became a refund observation");

            var switched = new Receipts(refunds: true);
            switched.Open();
            switched.Sim(1);
            var replacement = new Entity(8);
            replacement.Put(new ResourceSeller());
            switched.pin.Put(new PathInformation { m_Destination = replacement });
            switched.Sim(2);
            Check(switched.audit.Refunds.Switched == 1 && switched.audit.Refunds.Failures == 0,
                "Route change missed or called a failure");

            var end = new Receipts(refunds: true);
            var order = end.Checkout();
            end.Shopping();
            end.Sim(17);
            end.pin.Put(new CurrentBuilding { m_CurrentBuilding = end.seller });
            end.pin.Put(new TravelPurpose { m_Purpose = Purpose.GoingHome });
            end.Sim(18);
            Check(!order.Visited && order.Result == "Exit / no visit", "Unrelated arrival became a visit");
        }

        private void TripLimits()
        {
            var trip = Checkout();
            Sim(17);
            Open();
            Balance(home, 100);
            Balance(seller, 0, 5);
            Sim(18);
            Sim(19);
            Check(trip.Truncated && trip.Full == 0 && audit.Refunds.Cases.Count == 1,
                "Second identical request joined the first cash window");
            var replaced = new Receipts(refunds: true);
            replaced.Open();
            replaced.Sim(1);
            replaced.pin.Put(new ResourceBuyer { m_Payer = replaced.home, m_ResourceNeeded = Resource.Food, m_AmountNeeded = 3 });
            replaced.Sim(2);
            Check(replaced.audit.Refunds.Truncated == 1 && replaced.audit.Refunds.Cases[0].Debit == null,
                "Changed quantity accepted on first request");
            var loss = new Receipts(refunds: true);
            var interrupted = loss.Checkout();
            loss.home.Put(new HouseholdCitizen[0]);
            loss.Step();
            Check(interrupted.Truncated && loss.audit.Rejected == 1, "Roster loss left trip open");
            var timed = new Receipts(refunds: true);
            timed.Open();
            timed.Sim(15);
            var watched = timed.Checkout();
            const uint end = 16 + RefundCase.Window;
            for (uint t = 16; t < end; ++t) timed.Sim(t);
            Check(!watched.Done, "Cash deadline counted from request instead of debit");
            timed.Sim(end);
            Balance(timed.home, 100);
            Balance(timed.seller, 0, 5);
            timed.Sim(end + 1);
            Check(watched.Done && !watched.Truncated && watched.Full == 0 && timed.audit.Refunds.Finished &&
                timed.audit.Refunds.Gaps == 0, "Window failed to close at deadline");
        }

        private static void Main()
        {
            Check(new Receipts(refunds: true).TripReplay(false) == new Receipts(refunds: true).TripReplay(true),
                "Browsing changed trip samples or outcomes");
            new Receipts(refunds: true).ExitAndIncome();
            new Receipts(refunds: true).ShopVisit();
            new Receipts(refunds: true).AvatarFailure();
            new Receipts(refunds: true).MissingOrZero(null);
            new Receipts(refunds: true).MissingOrZero(0);
            new Receipts(refunds: true).TripLimits();
            new Receipts(refunds: true).RouteEvidence();
            Console.WriteLine("Trips passed: failure, visit, exit, unlinked full and partial movements, income, missing vs zero, replacement, roster, deadline, browsing and stop.");
            new Receipts().CheckBalances();
            new Receipts(true).Follow(false);
            new Receipts(true).Follow(true);
            new Receipts(true).NoDelivery();
            new Receipts(true).AvatarRecord();
            var empty = new Receipts(true);
            Check(!empty.audit.Order.Finished(OrderTrail.WaitFrames - 1) &&
                empty.audit.Order.Finished(OrderTrail.WaitFrames), "Missing request deadline");
            new Receipts().SixHours();
            new Receipts().Outside(null);
            new Receipts().Outside(0);
            new Receipts().Shared();
            new Receipts().RequestOnly();
            new Receipts().Limits();
            Check(new Receipts().Replay(false) == new Receipts().Replay(true), "Browsing changed samples or receipts");
            var conflict = new Receipts();
            conflict.Record(conflict.pin, conflict.home);
            conflict.Record(conflict.home, conflict.home);
            conflict.Step(conflict.Pay);
            var row = conflict.audit.Rows[0];
            Check(row.Gap && row.Credit == null && row.Extra.Contains("Competing"), "Conflicting records attributed");
            var loss = new Receipts();
            loss.Record(loss.pin, loss.home);
            loss.Step(loss.Pay);
            loss.Step(delegate { loss.home.Put(new HouseholdCitizen[0]); });
            Check(loss.audit.Complete && loss.audit.Rejected == 1 && loss.audit.Rows[0].Gap, "Roster loss ignored");
            var skip = new Receipts();
            skip.Step();
            skip.frame += 16;
            skip.Step();
            Check(skip.audit.Complete && skip.audit.Paired == 1 && skip.audit.Status.Contains("mismatch"), "Skipped pair accepted");
            var stop = new Receipts();
            stop.audit.Stopping = true;
            stop.Step(stop.Pay);
            Check(stop.audit.Paired == 0 && stop.audit.TotalDebit == 0, "Stopping audit kept collecting");
            Console.WriteLine("Receipts passed: 4096 + 115 pairs, unlinked, matched, retained, outside absent/zero, shared, conflict, roster loss, skip, stop. Order, enabled arrival, cleared request, later record and missing balance checks passed. Display off/on matched. No controls.");
        }
    }
}
