using System;
using System.Collections.Generic;
using Game.Buildings;
using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Unity.Entities;
using UnityEngine;

// Scripted queue only. A list header is copied by value. Clearing a local
// copy must not change the observed query until the data is written back.
namespace Game.Pathfind
{
    public enum PathfindActionState { Pending, Completed }
    public enum SetupTargetType { CurrentLocation, Other }
    public struct PathTarget { public Entity m_Entity, m_Target; }
    public struct FakeTargets
    {
        private readonly PathTarget[] items;
        public int Length { get; private set; }
        public FakeTargets(params PathTarget[] values) : this() { items = values; Length = values.Length; }
        public PathTarget this[int i]
        {
            get { if (i < 0 || i >= Length) throw new IndexOutOfRangeException(); return items[i]; }
        }
        public void Clear() { Length = 0; }
    }
    public struct PathfindActionData
    {
        public PathfindActionState m_State;
        public SetupTargetType m_DestinationType;
        public FakeTargets m_StartTargets, m_EndTargets, m_Result, m_Path;
    }
    public sealed class FakeNativeReference
    {
        private PathfindActionData data;
        public bool IsCreated { get { return true; } }
        internal int Writes;
        internal FakeNativeReference(PathfindActionData value) { data = value; }
        public PathfindActionData Value { get { return data; } set { Writes++; data = value; } }
    }
    public struct PathfindAction { public FakeNativeReference m_Data; }
    public struct Dependencies { public void Complete() { } }
    public struct Item
    {
        public Entity m_Owner;
        public Dependencies m_Dependencies;
        public PathfindAction m_Action;
    }
    public sealed class FakeActions
    {
        public int m_NextIndex;
        public readonly List<Item> m_Items = new List<Item>();
    }
    public sealed class PathfindQueueSystem
    {
        private readonly FakeActions actions = new FakeActions();
        public FakeActions GetPathfindActions() { return actions; }
    }
}

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        internal void CheckAccessPage(int first, int x)
        {
            GUI.Labels.Clear();
            Event.current.mousePosition = new Vector2 { x = x, y = 944 };
            DrawAccessTrial();
            Event.current.mousePosition = new Vector2();
            if (accessFirst != first || !GUI.Labels.Contains(Trace.Access.Events[first].Text) ||
                !GUI.Labels.Contains(Trace.Access.Reversal) || Trace.Stopping)
                throw new InvalidOperationException("Access evidence missing while browsing");
        }
    }

    internal sealed class AccessChecks
    {
        private readonly Entity person = new Entity(1), home = new Entity(2), seller = new Entity(3),
            site = new Entity(4), avatar = new Entity(5), lane = new Entity(6), other = new Entity(7);
        private readonly EntityManager em = new World().EntityManager;
        private readonly ResidentReader reader;
        private readonly AccessTrial trial;
        private readonly bool deny;
        private readonly ReceiptAudit.Row row;
        private PathfindActionData request;
        private readonly PathfindQueueSystem queue = new PathfindQueueSystem();
        private FakeActions Actions { get { return queue.GetPathfindActions(); } }

        private static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }

        private static void Balance(Entity e, int cash, int food)
        {
            e.Put(new[] { new Resources { m_Resource = Resource.Money, m_Amount = cash },
                          new Resources { m_Resource = Resource.Food, m_Amount = food } });
        }

        private AccessChecks(bool deny = true, bool refresh = false)
        {
            reader = new ResidentReader(em, null);
            this.deny = deny;
            trial = new AccessTrial(deny, 0, refresh);
            home.Put(new Household { m_Resources = 2, m_ShoppedValuePerDay = 10 });
            home.Put(new[] { new HouseholdCitizen { m_Citizen = person } });
            person.Put(new Citizen());
            person.Put(new HouseholdMember { m_Household = home });
            person.Put(new ResourceBuyer { m_Payer = home, m_ResourceNeeded = Resource.Food, m_AmountNeeded = 2 });
            person.Put(new PathInformation { m_Destination = seller });
            person.Put(new[] { new TripNeeded { m_TargetAgent = seller, m_Purpose = Purpose.Shopping, m_Resource = Resource.Food } });
            site.Put(new Building());
            site.Put(new[] { new Renter { m_Renter = seller } });
            seller.Put(new PropertyRenter { m_Property = site });
            seller.Put(new CompanyData());
            seller.Put(new ResourceSeller());
            Balance(home, 90, 2);
            Balance(seller, 10, 3);
            request = new PathfindActionData {
                m_State = PathfindActionState.Pending, m_DestinationType = SetupTargetType.CurrentLocation,
                m_StartTargets = Targets(home), m_EndTargets = Targets(seller)
            };
            row = new ReceiptAudit.Row {
                Source = person, Destination = seller, Seat = 1, Frame = 16, Channel = "Local site",
                Item = Resource.Food, Amount = 2, Product = "Food", BeforeCash = 100, AfterCash = 90,
                Debit = 10, Credit = 10, StockOut = 2, Goods = 2, Shopping = 10
            };
        }

        private void Depart()
        {
            trial.Pair(em, reader, row, ReceiptAudit.Read(em, reader, seller, Resource.Food), home, new[] { person });
            person.Remove<ResourceBuyer>();
            person.Remove<TripNeeded[]>();
            person.Put(new TravelPurpose { m_Purpose = Purpose.Shopping, m_Resource = Resource.Food });
            person.Put(new CurrentTransport { m_CurrentTransport = avatar });
            avatar.Put(new Game.Creatures.Resident { m_Citizen = person });
            avatar.Put(new Game.Common.Target { m_Target = seller });
            avatar.Put(new PathOwner { m_State = PathFlags.Pending });
        }

        private FakeTargets Targets(params Entity[] places)
        {
            return new FakeTargets(Array.ConvertAll(places, p => new PathTarget { m_Target = p, m_Entity = lane }));
        }

        private FakeNativeReference Enqueue(Entity owner)
        {
            var data = new FakeNativeReference(request);
            Actions.m_Items.Add(new Item { m_Owner = owner, m_Action = new PathfindAction { m_Data = data } });
            return data;
        }

        private void Route(uint frame, bool lab = true)
        {
            trial.Sample(em, reader, frame, "Sim");
            trial.Route(em, reader, frame, queue, lab);
            Check(ComponentReads.Money(em, home) == 90 && ComponentReads.Money(em, seller) == 10 &&
                ComponentReads.Amount(em, seller, Resource.Food) == 3, "Routing changed accounts or stock");
        }

        private void Untouched(string name)
        {
            foreach (var item in Actions.m_Items)
            {
                var data = item.m_Action.m_Data;
                Check(data.Writes == 0 && data.Value.m_EndTargets.Length == request.m_EndTargets.Length, name + " touched a query");
            }
            Check(trial.EligibleCount == 0 && trial.AppliedCount == 0, name + " selected a query");
        }

        private static void Reject(string name, Action<AccessChecks> before = null,
            Action<AccessChecks> trip = null, bool lab = true)
        {
            var c = new AccessChecks();
            if (before != null) before(c);
            c.Depart();
            c.Enqueue(c.avatar);
            if (trip != null) trip(c);
            c.Route(17, lab);
            c.Untouched(name);
        }

        private void Run()
        {
            Depart();
            var unrelated = Enqueue(other);
            var query = Enqueue(avatar);
            var copy = query.Value;
            Route(17);
            Check(trial.EligibleCount == 1 && trial.AppliedCount == (deny ? 1 : 0), "Wrong access counts");
            Check(unrelated.Writes == 0 && unrelated.Value.m_EndTargets.Length == 1, "Another traveler changed");
            Check(query.Writes == (deny ? 1 : 0) && query.Value.m_EndTargets.Length == (deny ? 0 : 1) &&
                query.Value.m_StartTargets.Length == 1 && query.Value.m_StartTargets[0].m_Target == home &&
                query.Value.m_State == PathfindActionState.Pending && copy.m_EndTargets.Length == 1,
                "Unexpected change to the pending query");
            Actions.m_Items.Clear();
            var retry = Enqueue(avatar);
            Route(18);
            Check(trial.EligibleCount == 1 && trial.AppliedCount == (deny ? 1 : 0) &&
                retry.Writes == 0 && retry.Value.m_EndTargets.Length == 1, "Retry was treated twice");
            Check(trial.Failure.StartsWith("No path failure") && trial.Visit.StartsWith("No matching") &&
                trial.Reversal.Contains("Full 0"), "Query alone implied a failure, visit or reversal");

            // Inject observations independently of the route. The queue mock never simulates travel.
            if (deny) avatar.Put(new PathOwner { m_State = PathFlags.Failed });
            else person.Put(new CurrentBuilding { m_CurrentBuilding = site });
            trial.Sample(em, reader, 19, "Sim");
            Check(trial.Failure.Contains("after query") == deny && trial.Visit.Contains("at 19") == !deny &&
                trial.Reversal.Contains("Full 0"), "Travel evidence was lost or treated as a return");
            Balance(home, 100, 0);
            Balance(seller, 0, 5);
            trial.Sample(em, reader, 20, "Sim");
            Check(trial.Reversal.Contains("Full 1") && trial.Reversal.Contains("refund unverified") &&
                trial.Credits.Contains("Home gains 10") && trial.Events.Exists(e =>
                    e.Frame == 20 && e.Text.Contains("Unlinked reverse 10")), "Reverse movement lost or misattributed");

            var building = new Entity(8);
            building.Put(new[] { new Renter { m_Renter = home } });
            home.Put(new PropertyRenter { m_Property = building });
            var audit = ReceiptAudit.Begin(em, reader, person, 0);
            audit.Access = trial;
            var panel = new ObserverPanel { Trace = audit };
            panel.CheckAccessPage(0, 0);
            panel.CheckAccessPage(6, 350);
            panel.CheckAccessPage(0, 55);
        }

        private void Replan()
        {
            Depart();
            avatar.Put(new PathOwner());
            em.AllowReplan = true;
            trial.Sample(em, reader, 2064, "Sim");
            trial.RefreshRoute(em, reader, 2064, false);
            trial.RefreshRoute(em, reader, 2063, true);
            Check(em.GetComponentData<PathOwner>(avatar).m_State == 0, "Unchecked refresh");
            trial.RefreshRoute(em, reader, 2064, true);
            Check(em.GetComponentData<PathOwner>(avatar).m_State == PathFlags.Obsolete, "No replan");
            avatar.Put(new PathOwner());
            trial.RefreshRoute(em, reader, 2065, true);
            Check(em.GetComponentData<PathOwner>(avatar).m_State == 0, "Refreshed twice");
            avatar.Put(new PathOwner { m_State = PathFlags.Pending });
            var q = Enqueue(avatar);
            Route(2065);
            Check(q.Writes == (deny ? 1 : 0) && trial.EligibleCount == 1, "Replanned route mismatch");
        }

        private static void Main()
        {
            new AccessChecks(false, true).Replan();
            new AccessChecks(true, true).Replan();
            new AccessChecks(false).Run();
            new AccessChecks().Run();
            Reject("closed gate", lab: false);
            Reject("zero debit", c => c.row.Debit = c.row.Credit = 0);
            Reject("missing credit", c => c.row.Credit = null);
            Reject("unequal credit", c => c.row.Credit = 9);
            Reject("mixed checkout", c => c.row.Gap = true);
            Reject("record", c => c.row.Recorded = true);
            Reject("household request", c => c.row.Source = c.home);
            Reject("lost lease", c => c.site.Put(new Renter[0]));
            Reject("unrelated order", c => c.person.Put(new PathInformation { m_Destination = c.other }));
            Reject("wrong trip", c => c.person.Put(new[] {
                new TripNeeded { m_TargetAgent = c.seller, m_Purpose = Purpose.GoingHome, m_Resource = Resource.Food }
            }));
            Reject("online", trip: c => c.person.Put(new OnlineShopping()));
            Reject("replacement order", trip: c => c.person.Put(new ResourceBuyer { m_Payer = c.home }));
            Reject("already at site", trip: c => c.person.Put(new CurrentBuilding { m_CurrentBuilding = c.site }));
            Reject("missing end", c => c.request.m_EndTargets.Clear());
            Reject("empty entity", c => c.request.m_EndTargets = c.Targets(Entity.Null));
            Reject("no pending path", trip: c => c.avatar.Put(new PathOwner()));
            Reject("wrong traveler", trip: c => c.avatar.Put(new Game.Creatures.Resident { m_Citizen = c.other }));
            Reject("wrong target", trip: c => c.avatar.Put(new Game.Common.Target { m_Target = c.other }));
            Reject("wrong purpose", trip: c => c.person.Put(new TravelPurpose { m_Purpose = Purpose.GoingHome }));
            Reject("duplicate query", trip: c => c.Enqueue(c.avatar));
            Reject("scheduled query", trip: c => c.Actions.m_NextIndex = 1);
            Reject("unrelated query", trip: c => { c.Actions.m_Items.Clear(); c.Enqueue(c.other); });
            Reject("wrong endpoint", c => c.request.m_EndTargets = c.Targets(c.other));
            Reject("mixed endpoints", c => c.request.m_EndTargets = c.Targets(c.seller, c.other));
            Reject("wrong role", c => c.request.m_DestinationType = SetupTargetType.Other);
            Reject("completed query", c => c.request.m_State = PathfindActionState.Completed);
            Reject("existing path", c => c.request.m_Path = c.Targets(c.lane));
            Reject("existing result", c => c.request.m_Result = c.Targets(c.lane));
            Reject("no origin", c => c.request.m_StartTargets.Clear());
            Console.WriteLine("Access passed: control, one denial, retry, lab gate, payment, trip and queue guards.");
        }
    }
}
