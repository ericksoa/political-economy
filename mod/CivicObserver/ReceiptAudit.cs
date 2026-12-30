using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Game.Simulation;
using Unity.Entities;
using Lease = Game.Buildings.PropertyRenter;
using Renter = Game.Buildings.Renter;
using Outside = Game.Objects.OutsideConnection;
using ResourceSystem = Game.Prefabs.ResourceSystem;

namespace CivicObserver
{
    // Independent read-only cohort. No session, activation, inference or game writes.
    internal sealed class ReceiptAudit
    {
        private const int Capacity = 48;

        internal sealed class Row
        {
            internal int Seat, Amount;
            internal uint Frame;
            internal string Holder, Product, Target, Channel, Online, Record, Timeline, Address,
                Other, Price, Follow, Verdict, TargetCash, TargetStock, Clock, Extra;
            internal bool Gap, Recorded;
            internal int? BeforeCash, AfterCash;
            internal long? Debit, Credit, StockOut, Shopping, Goods;
            internal ReceiptWindow Window;
            internal Entity Destination, Source;
            internal Resource Item;
            internal int? Pre;
            internal bool LaterRecord, OriginalPresent;
        }

        internal struct Snapshot
        {
            internal Entry Money, Stock;
            internal bool Buffer, Outside, Company, Commercial, Leased;
            internal Entity Site;
            internal int? Service;
            internal string Channel { get { return ReceiptRules.Channel(Outside, Company, Leased); } }
        }

        private sealed class Home
        {
            internal Entity Family, Anchor, Building;
            internal Entity[] Roster;
            internal bool Lost;
            internal readonly PurchaseProbe Probe = new PurchaseProbe();
            internal Purchase Sample;
            internal Snapshot Before;
            internal Entry Cash;
            internal int? ItemBefore;
        }

        internal readonly List<Row> Rows = new List<Row>();
        private readonly List<Home> homes = new List<Home>();
        private readonly List<Purchase> batch = new List<Purchase>();
        internal int Homes { get { return homes.Count; } }
        internal int Active, Dropped, Rejected, MissingCash, Unlinked;
        internal long TotalDebit, UnlinkedDebit, LocalMatches, RequestMatches;
        private ReceiptClock clock;
        internal int Paired { get { return clock.Pairs; } }
        internal uint Started { get { return clock.Start; } }
        internal uint Frame { get { return clock.Frame; } }
        internal bool Complete, Stopping;
        internal SupplyStudy Supply;
        internal AccessTrial Access;
        internal OrderTrail Order;
        internal RefundAudit Refunds;
        internal string Status;

        private static bool Linked(EntityManager em, ResidentReader reader, Entity family, Entity site)
        {
            return reader.Valid(family) && reader.Valid(site) && em.HasComponent<Lease>(family) &&
                ComponentReads.Read<Lease>(em, family).m_Property == site &&
                em.HasComponent<Household>(family) && em.HasBuffer<HouseholdCitizen>(family);
        }

        internal static ReceiptAudit Begin(EntityManager em, ResidentReader reader, Entity pin, uint frame, bool followOrder = false, bool refunds = false, bool supplies = false, bool food = false)
        {
            supplies |= food;
            Entity origin = reader.Family(pin);
            if (origin == Entity.Null || !em.HasComponent<Lease>(origin)) return null;
            Entity building = ComponentReads.Read<Lease>(em, origin).m_Property;
            if (!Linked(em, reader, origin, building) || !em.HasBuffer<Renter>(building)) return null;
            var audit = new ReceiptAudit { clock = new ReceiptClock(frame), Status = "Paused / resume to observe six game hours" };
            var records = new Membership<Entity>();
            var sites = supplies ? NearbyHomes.RentalBuildings(em, reader, building, true) : NearbyHomes.Find(em, reader, building);
            sites.Insert(0, building);
            foreach (var site in sites)
            {
                Entity[] families = ComponentReads.Renters(em, site);
                if (site == building)
                {
                    int pos = Array.IndexOf(families, origin);
                    if (pos < 0) return null;
                    families[pos] = families[0];
                    families[0] = origin;
                }
                int added = 0;
                foreach (var family in families)
                {
                    if (!Linked(em, reader, family, site) || !em.HasBuffer<Resources>(family)) continue;
                    var people = ComponentReads.People(em, family);
                    if (people.Length == 0 || Array.Exists(people, e => reader.Family(e) != family) ||
                        !records.Add(family, people)) continue;
                    var anchor = family == origin ? pin : people[0];
                    if (Array.IndexOf(people, anchor) < 0) return null;
                    audit.homes.Add(new Home { Anchor = anchor, Family = family, Roster = people, Building = site });
                    added++;
                    if (supplies ? audit.Homes >= SupplyStudy.Limit : added == 12) break;
                }
                if (site == building && (audit.Homes == 0 || audit.homes[0].Family != origin)) return null;
                if (supplies ? audit.Homes >= SupplyStudy.Limit : site != building && added > 0) break;
            }
            audit.Active = audit.Homes;
            if (supplies)
            {
                audit.Supply = new SupplyStudy(audit.Homes, food);
                audit.Status = "Paused / resume to match the same shop and item";
            }
            else if (refunds)
            {
                audit.Refunds = new RefundAudit();
                foreach (var h in audit.homes) audit.Refunds.Enroll(h.Family, h.Roster);
                audit.Status = "Paused / six hours of requests, three hours of follow-up";
            }
            else if (followOrder)
            {
                audit.Order = new OrderTrail(reader, pin, origin, audit.homes[0].Roster, frame);
                audit.Status = "Paused / resume for the first request";
            }
            return audit;
        }

        private static Entry Balance(EntityManager em, ResidentReader reader, Entity e)
        {
            var money = new Entry();
            if (reader.Valid(e) && em.HasBuffer<Resources>(e))
                foreach (var value in ComponentReads.Elements<Resources>(em, e))
                    if (value.m_Resource == Resource.Money) money.Observe(value.m_Amount);
            return money;
        }

        internal static Snapshot Read(EntityManager em, ResidentReader reader, Entity e, Resource item)
        {
            var s = new Snapshot();
            if (!reader.Valid(e)) return s;
            s.Buffer = em.HasBuffer<Resources>(e);
            if (s.Buffer)
                foreach (var value in ComponentReads.Elements<Resources>(em, e))
                {
                    if (value.m_Resource == Resource.Money) s.Money.Observe(value.m_Amount);
                    if (value.m_Resource == item) s.Stock.Observe(value.m_Amount);
                }
            s.Outside = em.HasComponent<Outside>(e);
            s.Company = em.HasComponent<CompanyData>(e);
            s.Commercial = em.HasComponent<CommercialCompany>(e);
            if (em.HasComponent<ServiceAvailable>(e))
                s.Service = ComponentReads.Read<ServiceAvailable>(em, e).m_ServiceAvailable;
            if (em.HasComponent<Lease>(e))
            {
                s.Site = ComponentReads.Read<Lease>(em, e).m_Property;
                s.Leased = reader.Valid(s.Site) && em.HasComponent<Game.Buildings.Building>(s.Site) &&
                    em.HasBuffer<Renter>(s.Site) && Array.IndexOf(ComponentReads.Renters(em, s.Site), e) >= 0;
                if (reader.Valid(s.Site) && em.HasComponent<Outside>(s.Site)) s.Outside = true;
            }
            return s;
        }

        private static string PriceNote(World world, EntityManager em, Resource item)
        {
            try { return PriceReference(world, em, item); }
            catch (Exception) { return "Price reference unavailable"; }
        }

        private static string PriceReference(World world, EntityManager em, Resource item)
        {
            var service = world.GetExistingSystemManaged<ResourceSystem>();
            if (service == null || item == Resource.NoResource || item == Resource.Money) return "No price reference";
            var prefab = service.GetPrefab(item);
            if (prefab == Entity.Null || !em.Exists(prefab) || !em.HasComponent<Game.Prefabs.ResourceData>(prefab))
                return "No price reference";
            var data = ComponentReads.Read<Game.Prefabs.ResourceData>(em, prefab);
            return string.Format(CultureInfo.InvariantCulture, "Market ref {0:0.##} / weight {1:0.##}. No sale quote.",
                EconomyUtils.GetMarketPrice(data), data.m_Weight);
        }

        private static bool Stable(EntityManager em, ResidentReader reader, Home h)
        {
            if (!Linked(em, reader, h.Family, h.Building) ||
                !Purchase.SameRoster(h.Roster, ComponentReads.People(em, h.Family))) return false;
            foreach (var person in h.Roster)
                if (reader.Family(person) != h.Family) return false;
            return true;
        }

        private void Retire(Home h)
        {
            if (Refunds != null && !h.Lost) Refunds.Retire(homes.IndexOf(h), Frame);
            if (!h.Lost) { h.Lost = true; Active--; Rejected++; }
            h.Sample = null;
            foreach (var r in Rows)
                if (homes[r.Seat - 1] == h && r.Window != null && !r.Window.Done)
                {
                    r.Gap = true;
                    r.Follow = "Household changed / follow-up interrupted";
                }
            if (h == homes[0]) { Complete = true; Status = "Pin or roster changed / interrupted"; }
        }

        private static string Change(Entry before, Entry after)
        {
            return before.Label + "  >  " + after.Label;
        }

        private static void CheckRecord(EntityManager em, ResidentReader reader, Home h, Row row, uint frame)
        {
            if (h.Lost || row.Source == Entity.Null) return;
            if (frame > row.Frame && reader.Valid(row.Source) && em.HasComponent<OnlineShopping>(row.Source) &&
                !row.Online.EndsWith(" / later yes")) row.Online += " / later yes";
            if (row.LaterRecord) return;
            bool retained = false;
            foreach (var person in h.Roster)
                retained |= CheckSubject(em, person, h.Family, row, frame);
            retained |= CheckSubject(em, h.Family, h.Family, row, frame);
            row.OriginalPresent = retained;
        }

        // A retained component is a single observation. A new same-item record
        // is reported separately, never used to promote the original request.
        private static bool CheckSubject(EntityManager em, Entity actor, Entity payer, Row row, uint frame)
        {
            if (row.LaterRecord || !em.HasComponent<ResourceBought>(actor)) return false;
            var r = ComponentReads.Read<ResourceBought>(em, actor);
            if (r.m_Payer != payer || r.m_Resource != row.Item) return false;
            bool same = actor == row.Source && r.m_Seller == row.Destination && r.m_Amount == row.Amount;
            if (!ReceiptRules.NewRecord(row.OriginalPresent, same)) return true;
            row.LaterRecord = true;
            row.Record = "At +" + (frame - row.Frame) + "  seller " + ResidentReader.Id(r.m_Seller) +
                " x" + r.m_Amount + (same ? " / same fields" : " / differs");
            return false;
        }

        private void Follow(EntityManager em, ResidentReader reader, uint frame, bool before)
        {
            foreach (var r in Rows)
            {
                if (r.Window == null || r.Window.Done || frame <= r.Frame) continue;
                var h = homes[r.Seat - 1];
                if (h.Lost) continue;
                int? money = Balance(em, reader, r.Destination).Value;
                if (before) r.Pre = money;
                else r.Window.Pair(frame, r.Pre, money);
                CheckRecord(em, reader, h, r, frame);
                if (!reader.Valid(r.Destination))
                {
                    r.Gap = true;
                    r.Follow = "Identity lost during follow-up";
                }
                else if (r.Window.Done)
                    r.Follow = r.Window.Gap ? "Missing cash entries / no delayed attribution" :
                        r.LaterRecord ? "Check record separately. Net is not attribution." : "No later same-item record seen";
            }
        }

        private void Capture(World world, ResidentReader reader, Home h, int index, uint frame)
        {
            var p = h.Sample;
            if (p == null) return;
            var em = world.EntityManager;
            var current = Balance(em, reader, h.Family);
            long? debit = Purchase.Change(current.Value, h.Cash.Value);
            if (!debit.HasValue) MissingCash++;
            if (!ReceiptRules.Include(debit, p.ShoppingChange)) return;
            if (debit > 0) TotalDebit += debit.Value;
            if (p.Holder == null)
            {
                Unlinked++;
                if (debit > 0) UnlinkedDebit += debit.Value;
                return;
            }
            if (Refunds == null && Rows.Count >= Capacity) { Dropped++; return; }
            Entity target = h.Probe.Destination;
            Entity actor = h.Probe.Source;
            Resource item = h.Probe.Item;
            var before = h.Before;
            var after = Read(em, reader, target, item);
            var cityTime = world.GetExistingSystemManaged<TimeSystem>();
            string stamp = cityTime == null ? "?" : Observation.Stamp(cityTime.year, cityTime.normalizedTime, frame);
            bool held = reader.Valid(actor);
            bool online = held && em.HasComponent<OnlineShopping>(actor);
            bool request = held && em.HasComponent<ResourceBuyer>(actor);
            bool changedPath = false;
            if (request && !em.HasComponent<PathInformation>(actor)) changedPath = true;
            if (request && em.HasComponent<PathInformation>(actor))
            {
                var path = ComponentReads.Read<PathInformation>(em, actor);
                changedPath = path.m_Destination != target ||
                    (path.m_State & (PathFlags.Pending | PathFlags.Failed | PathFlags.Obsolete)) != 0;
            }
            var r = new Row {
                Frame = frame, Seat = index + 1, Holder = p.Holder, Product = p.Product, Amount = p.Quantity,
                Source = actor, Destination = target, Item = item,
                Target = p.Seller == null ? "No valid target" : reader.Counterparty(target),
                Channel = before.Channel, BeforeCash = h.Cash.Value, AfterCash = current.Value,
                StockOut = Purchase.Change(after.Stock.Value, before.Stock.Value),
                Credit = Purchase.Change(before.Money.Value, after.Money.Value),
                Debit = debit, OriginalPresent = p.Bought, Recorded = p.Bought,
                Shopping = p.ShoppingChange, Goods = p.ResourceGain,
                Clock = stamp.Length > 11 && stamp[8] == ':' ? stamp.Substring(6, 5) : "?",
                Gap = p.Incomplete || p.Competing || p.SharedTarget || h.Probe.RetainedRecord || changedPath || !held ||
                    target == h.Family || !reader.Valid(target) || before.Channel != after.Channel || before.Site != after.Site,
                Online = "Holder marker   " + (p.Online ? "yes" : "no") + " > " + (online ? "yes" : "no"),
                Timeline = (p.Bought ? "Record" : "Request") + " > " +
                    (request ? (changedPath ? "route uncertain" : "still present") : "request absent"),
                Address = before.Leased ? "Lease verified at " + ResidentReader.Id(before.Site) :
                    (before.Outside ? "Outside connection marker" : "No verified building lease"),
                Other = "Company " + (before.Company ? "yes" : "no") + " / retail " + (before.Commercial ? "yes" : "no") +
                    " / service " + Observation.Amount(before.Service) + " > " + Observation.Amount(after.Service),
                Extra = "Payer " + ResidentReader.Id(h.Family) + " / " + (before.Buffer ? "target buffer present" : "no target buffer"),
                Record = p.Bought ? "Purchase record before update" : "No purchase record before update",
                Price = PriceNote(world, em, item),
                Follow = target == Entity.Null ? "No valid destination" : "Tracking original target"
            };
            if (Supply != null)
            {
                Supply.Pair(em, reader, r, after, h.Family, h.Roster, p.Before.Resources, h.ItemBefore);
                return;
            }
            if (Access != null)
            {
                Access.Pair(em, reader, r, after, h.Family, h.Roster);
                return;
            }
            if (Refunds != null)
            {
                Refunds.Pair(r, after);
                return;
            }
            if (!r.Gap)
            {
                r.TargetCash = Change(before.Money, after.Money);
                r.TargetStock = Change(before.Stock, after.Stock);
                r.Window = new ReceiptWindow(frame, after.Money.Value);
            }
            else
            {
                r.Credit = r.StockOut = null;
                r.TargetCash = r.TargetStock = "Withheld";
                r.Follow = "Target evidence insufficient";
                r.Extra = "Payer " + ResidentReader.Id(h.Family) + " / " +
                    (p.SharedTarget ? "Shared destination" : p.Competing ? "Competing or changed record" :
                        h.Probe.RetainedRecord ? "Retained record" : "Identity or route unknown");
            }
            // These subtotals describe the paired update. Later movements never change them.
            if (ReceiptRules.LocalMatch(r.Gap, r.Channel, p.Bought, r.Debit, r.Credit,
                r.StockOut, r.Shopping, r.Goods, r.Amount)) LocalMatches += r.Debit.Value;
            if (!p.Bought && r.Debit > 0 && r.Debit == r.Credit) RequestMatches += r.Debit.Value;
            r.Verdict = ReceiptRules.Verdict(r.Gap, r.Channel, p.Bought, r.Debit, r.Credit,
                r.StockOut, r.Shopping, r.Goods, r.Amount);
            CheckRecord(em, reader, h, r, frame);
            if (Order != null) Order.Pair(r);
            Rows.Add(r);
        }

        // Check members before allocating a full purchasing probe for a
        // larger passive cohort. All active purchasers still enter MarkShared.
        private static bool HasOrder(EntityManager em, ResidentReader reader, Home h)
        {
            if (!reader.Valid(h.Family)) return false;
            if (em.HasComponent<ResourceBuyer>(h.Family) || em.HasComponent<ResourceBought>(h.Family)) return true;
            foreach (var p in h.Roster)
                if (reader.Valid(p) && (em.HasComponent<ResourceBuyer>(p) || em.HasComponent<ResourceBought>(p))) return true;
            return false;
        }

        internal void SimStep(EntityManager em, ResidentReader reader, uint frame)
        {
            if (Supply != null && !Complete && !Stopping)
                Supply.Sample(em, reader, frame, "Sim");
            if (Access != null && !Complete && !Stopping)
                Access.Sample(em, reader, frame, "Sim");
            if (Refunds != null && !Complete && !Stopping)
                Refunds.Sample(em, reader, frame, "Sim", clock.Collecting);
        }

        internal void Step(World world, ResidentReader reader, uint frame, bool before)
        {
            if (Complete || Stopping) return;
            bool collecting = clock.Collecting;
            if (!clock.Accept(frame, before))
            {
                Status = "Frame mismatch / interrupted";
                Complete = true;
                return;
            }
            var em = world.EntityManager;
            if (Supply != null)
            {
                Supply.Sample(em, reader, frame, before ? "Pre" : "After");
                if (Supply.Treatment != null || Supply.Done)
                {
                    Complete = Supply.Done;
                    Status = Complete ? "Finished / check both windows and gaps" : "Matched / watching both household balances";
                    return;
                }
            }
            if (Access != null) Access.Sample(em, reader, frame, before ? "Pre" : "After");
            if (Order != null) Order.Sample(em, reader, frame, before ? "Pre" : "After");
            if (Refunds != null) Refunds.Sample(em, reader, frame, before ? "Pre" : "After", collecting);
            if (before)
            {
                batch.Clear();
                foreach (var h in homes)
                {
                    if (h.Lost) continue;
                    if (Supply != null && !HasOrder(em, reader, h)) continue;
                    if (!Stable(em, reader, h)) { Retire(h); continue; }
                    if (!collecting && Refunds == null) continue;
                    h.Probe.Before(world, em, reader, h.Anchor, frame, false);
                    h.Sample = h.Probe.Pending;
                    if (h.Sample == null) { Retire(h); continue; }
                    h.Cash = Balance(em, reader, h.Family);
                    if (h.Sample.Holder != null)
                    {
                        h.Before = Read(em, reader, h.Probe.Destination, h.Probe.Item);
                        if (Supply != null) h.ItemBefore = ComponentReads.ObservedAmount(em, h.Family, h.Probe.Item);
                    }
                    batch.Add(h.Sample);
                }
                if (Complete) return;
                Purchase.MarkShared(batch);
                if (Refunds == null) Follow(em, reader, frame, true);
                return;
            }
            for (int i = 0; i < homes.Count; ++i)
            {
                var h = homes[i];
                if (h.Lost || (Supply != null && h.Sample == null)) continue;
                if (!Stable(em, reader, h)) { Retire(h); continue; }
                if (h.Sample == null) continue;
                h.Probe.After(em, reader, h.Anchor, frame, null);
                Capture(world, reader, h, i, frame);
                h.Sample = null;
            }
            if (Complete) return;
            if (Supply != null)
            {
                Complete = !clock.Collecting && Supply.Treatment == null;
                Status = Complete ? "No exact pair before the six-hour cutoff" : "Looking for a match / six-hour enrollment";
                return;
            }
            if (Access != null)
            {
                Complete = Access.Done;
                Status = Complete ? "Finished / check path and cash separately" :
                    Access.Watching ? "Following first paid trip / three hours" :
                    "Waiting for a local payment and queued trip";
                return;
            }
            if (Refunds != null)
            {
                Complete = !clock.Collecting && Refunds.Finished;
                Status = Complete ? "Complete / first request per home" :
                    clock.Collecting ? "Watching first requests / six game hours" :
                    "Enrollment closed / finishing three-hour windows";
                return;
            }
            Follow(em, reader, frame, false);
            if (Order != null)
            {
                Complete = Order.Finished(frame);
                Status = Complete ? Order.EndStatus : "First request / watch for two game hours";
                return;
            }
            if (!clock.Collecting && !Rows.Exists(r => r.Window != null && !r.Window.Done && !homes[r.Seat - 1].Lost))
            {
                Complete = true;
                Status = "Six hours complete / follow-ups closed";
            }
            else Status = clock.Collecting ? "Watching household debits / six game hours" : "Closing target windows";
        }
    }
}
