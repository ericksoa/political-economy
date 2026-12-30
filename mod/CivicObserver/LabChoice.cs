using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Game.SceneFlow;
using Game.Simulation;
using Unity.Entities;

namespace CivicObserver
{
    // Manual overrides belong to the lab. Nemotron requires a separate paused opt-in for this family.
    internal sealed class LabChoice
    {
        private const string City = "Civic Observer Lab";
        private static readonly Colossal.Hash128 LabData =
            Colossal.Hash128.Parse("68e9384488d84fceb56a4216a2cad360");
        private static readonly Colossal.Hash128 LabMetadata =
            Colossal.Hash128.Parse("ece1c3a8afaa494cb04d1ea8ebbb1386");
        private Entity person, actor, payer, target;
        private Entity[] roster;
        private Resource product;
        private int quantity;
        private PathInformation original;
        private ResourceBuyer requestAtStart;
        private SimulationSystem simulation;
        private uint observedFrame;
        private bool holding, ready, matched, restored;
        internal Decision Trial = new Decision();
        internal HouseholdSession Session { get; private set; }
        // Selected by the owner for gameplay. The benchmark result remains unchanged.
        internal const string HouseholdModel = "nemotron-mini:latest";
        private bool requested;
        internal string Gate { get; private set; }
        internal bool Manual { get; private set; }
        internal bool Buttons { get { return ready && Session == null; } }

        internal bool Holding { get { return holding; } }

        // An index and version can recur in a different city. Never retry a write
        // from the old world after a load, even if the last cleanup failed.
        internal void DiscardForLoad()
        {
            holding = false;
            Reset();
        }

        internal void Join(Entity delegatePerson, Entity family, Entity[] members,
            HouseholdSession session, uint frame)
        {
            person = delegatePerson;
            payer = family;
            roster = members;
            Session = session;
            observedFrame = frame;
        }

        private static string Locked(World world)
        {
            var gm = GameManager.instance;
            if (gm == null || gm.isGameLoading || gm.gameMode != Game.GameMode.Game) return "Outside gameplay";
            return null;
        }

        internal static bool ManualLab(World world)
        {
            var city = world.GetExistingSystemManaged<Game.City.CityConfigurationSystem>();
            var load = world.GetExistingSystemManaged<Game.Serialization.LoadGameSystem>();
            if (city == null || load == null || city.cityName != City) return false;
            var guid = load.context.instigatorGuid;
            return (guid == LabData || guid == LabMetadata) && !GameManager.instance.settings.general.autoSave;
        }

        internal void Refresh(World world, ResidentReader reader, Entity selected, bool pinned, SimulationSystem clock)
        {
            ready = false;
            if (!pinned)
            {
                if (person != Entity.Null) Reset();
                Gate = "Pin a resident to observe";
                return;
            }
            if (person != Entity.Null && person != selected) Reset();
            string reason = Locked(world);
            if (reason != null)
            {
                Gate = reason;
                requested = false;
                if (Session != null) Session.Stop(reason);
                if (Trial.Mode != Choice.Unchanged) Trial.Abort(reason);
                return;
            }
            simulation = clock;
            bool paused = clock.selectedSpeed == 0;
            Manual = Session == null && ManualLab(world);
            if (Session != null)
            {
                if (Trial.Stop != null) Session.Stop(Trial.Stop);
                Session.Refresh(world.EntityManager, reader, clock.frameIndex);
                return;
            }
            if (requested)
            {
                requested = false;
                if (paused && observedFrame == clock.frameIndex &&
                    Trial.Mode == Choice.Unchanged && reader.Family(selected) == payer)
                {
                    Trial = new Decision();
                    Session = HouseholdSession.Create(world.EntityManager, reader, payer, roster,
                        HouseholdModel, observedFrame);
                    if (Session != null) Session.Refresh(world.EntityManager, reader, observedFrame);
                }
                return;
            }
            if (person == Entity.Null || (paused && Trial.Mode == Choice.Unchanged))
            {
                var family = reader.Family(selected);
                if (family == Entity.Null || !world.EntityManager.HasBuffer<HouseholdCitizen>(family))
                {
                    Gate = "No household";
                    return;
                }
                person = selected;
                payer = family;
                roster = ComponentReads.People(world.EntityManager, family);
                observedFrame = clock.frameIndex;
            }
            ready = paused && (Trial.CanArm || Trial.Mode == Choice.Unchanged);
            Gate = ready ? "Paused / choose next request" : "Pause to choose";
        }

        internal void Arm(Choice mode)
        {
            if (Buttons && Manual && simulation != null && simulation.selectedSpeed == 0 &&
                simulation.frameIndex == observedFrame) Trial.Arm(mode);
        }

        internal void StartSession()
        {
            if (Buttons && Trial.Mode == Choice.Unchanged && simulation != null &&
                simulation.selectedSpeed == 0 && simulation.frameIndex == observedFrame) requested = true;
        }

        internal void Reset()
        {
            if (holding) return;
            if (Session != null) Session.Stop("Reset");
            Session = null;
            requested = false;
            Trial = new Decision();
            Manual = false;
            person = actor = payer = target = Entity.Null;
            roster = null;
            simulation = null;
            matched = restored = ready = false;
            Gate = null;
        }

        private bool SameRequest(EntityManager em)
        {
            if (!em.Exists(actor) || !em.HasComponent<ResourceBuyer>(actor) ||
                !em.HasComponent<PathInformation>(actor)) return false;
            var request = ComponentReads.Read<ResourceBuyer>(em, actor);
            var path = ComponentReads.Read<PathInformation>(em, actor);
            return request.m_Payer == payer && request.m_ResourceNeeded == product &&
                request.m_AmountNeeded == quantity && request.m_Flags == requestAtStart.m_Flags &&
                request.m_Location.Equals(requestAtStart.m_Location) &&
                path.m_Destination == target && path.m_Origin == original.m_Origin &&
                (path.m_State & (PathFlags.Scheduled | PathFlags.Failed | PathFlags.Obsolete)) == 0;
        }

        internal void Before(World world, ResidentReader reader, Entity selected, Entity family, Entity[] members, Entity holder,
            Entity seller, Resource resource, uint frame, Purchase p)
        {
            if (person == Entity.Null || Trial.Stop != null || (Session == null && !Manual)) return;
            if (frame < observedFrame || selected != person || family != payer || !Purchase.SameRoster(roster, members))
            {
                Trial.Abort("Resident or household changed");
                if (Session != null) Session.Stop(Trial.Stop);
                return;
            }
            var em = world.EntityManager;
            if (Session != null)
            {
                if (Session.Finished) return;
                if (Session.Observe(em, reader, frame, Trial))
                {
                    Trial = new Decision();
                    matched = restored = false;
                }
                if (Session.Finished) return;
            }
            if (Trial.Next != null) return;
            if (Trial.Started)
            {
                matched = holder == actor && seller == target && !p.Bought && SameRequest(em);
                return;
            }
            if (p.Competing || p.Incomplete)
            {
                Trial.Abort("Incomplete or competing request");
                return;
            }
            bool eligible = Session == null ? holder == person : Session.Includes(holder);
            if (!Decision.Eligible(p, eligible, seller != Entity.Null)) return;
            string reason = Locked(world);
            if (reason != null) { Trial.Abort(reason); return; }
            if (Session == null && !ManualLab(world)) return;
            actor = holder;
            target = seller;
            product = resource;
            quantity = p.Quantity;
            requestAtStart = ComponentReads.Read<ResourceBuyer>(em, actor);
            original = ComponentReads.Read<PathInformation>(em, actor);
            if ((original.m_State & (PathFlags.Pending | PathFlags.Failed | PathFlags.Obsolete | PathFlags.Scheduled)) != 0)
                return;
            if (!SameRequest(em)) { Trial.Abort("Request changed"); return; }
            if (Session != null) Trial.Arm(Session.Take(em, reader, frame, actor, seller, p, Trial));
            Trial.Begin(frame);
            ready = false;
            if (Trial.Mode != Choice.Defer) return;
            var temporary = original;
            temporary.m_State |= PathFlags.Pending;
            holding = true;
            ComponentReads.WriteRoute(em, actor, temporary);
            if ((ComponentReads.Read<PathInformation>(em, actor).m_State & PathFlags.Pending) == 0)
                Trial.Abort("Hold was not applied");
        }

        // Run before any post-sample validation. The component write completes conflicting jobs.
        internal bool Release(EntityManager em)
        {
            if (!holding) return true;
            try { RestoreRoute(em); }
            catch (System.Exception ex)
            {
                Trial.Abort("Release failed / " + ex.GetBaseException().GetType().Name);
            }
            return restored && !holding;
        }

        private void RestoreRoute(EntityManager em)
        {
            if (!em.Exists(actor) || !em.HasComponent<PathInformation>(actor))
            {
                holding = false;
                Trial.Abort("Original route gone");
                return;
            }
            var now = ComponentReads.Read<PathInformation>(em, actor);
            if (now.m_Destination != target || now.m_Origin != original.m_Origin ||
                (now.m_State & PathFlags.Pending) == 0 || !SameRequest(em))
            {
                holding = false;
                Trial.Abort("Route changed / release unverified");
                return;
            }
            now.m_State &= ~PathFlags.Pending;
            ComponentReads.WriteRoute(em, actor, now);
            restored = (ComponentReads.Read<PathInformation>(em, actor).m_State & PathFlags.Pending) == 0;
            holding = !restored;
            if (!restored) Trial.Abort("Route release failed");
        }

        internal void After(EntityManager em, uint frame, Purchase result)
        {
            if (!Trial.Started || Trial.Stop != null || Trial.Next != null) return;
            Trial.Finish(frame, result, restored, Trial.First == null ? SameRequest(em) : matched);
        }
    }
}
