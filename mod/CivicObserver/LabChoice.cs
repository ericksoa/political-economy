using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Game.SceneFlow;
using Game.Simulation;
using Unity.Entities;

namespace CivicObserver
{
    // All write access is limited to this saved lab, a paused opt-in and one ready route.
    internal sealed class LabChoice
    {
        private const string City = "Civic Observer Lab";
        private static readonly Colossal.Hash128 LabData =
            Colossal.Hash128.Parse("68e9384488d84fceb56a4216a2cad360");
        private static readonly Colossal.Hash128 LabMetadata =
            Colossal.Hash128.Parse("ece1c3a8afaa494cb04d1ea8ebbb1386");
        private Entity person, payer, target;
        private Entity[] roster;
        private Resource product;
        private int quantity;
        private PathInformation original;
        private ResourceBuyer requestAtStart;
        private SimulationSystem simulation;
        private uint observedFrame;
        private bool holding, ready, matched, restored;
        internal Decision Trial = new Decision();
        internal string Gate { get; private set; }
        internal bool Buttons { get { return ready && Trial.CanArm; } }

        private static string Locked(World world)
        {
            var gm = GameManager.instance;
            if (gm == null || gm.isGameLoading || gm.gameMode != Game.GameMode.Game) return "Outside gameplay";
            var city = world.GetExistingSystemManaged<Game.City.CityConfigurationSystem>();
            var load = world.GetExistingSystemManaged<Game.Serialization.LoadGameSystem>();
            if (city == null || load == null || city.cityName != City) return "Lab only";
            var guid = load.context.instigatorGuid;
            if (guid != LabData && guid != LabMetadata) return "Check lab ID / " + guid.ToString();
            return gm.settings.general.autoSave ? "Turn autosave off for the lab" : null;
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
                if (Trial.Mode != Choice.Unchanged) Trial.Abort(reason);
                return;
            }
            simulation = clock;
            bool paused = clock.selectedSpeed == 0;
            if (person == Entity.Null || (paused && Trial.CanArm && Trial.Mode == Choice.Unchanged))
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
            ready = paused && Trial.CanArm;
            Gate = ready ? "Paused / choose next request" : "Pause to choose";
        }

        internal void Arm(Choice mode)
        {
            if (Buttons && simulation != null && simulation.selectedSpeed == 0 &&
                simulation.frameIndex == observedFrame) Trial.Arm(mode);
        }

        internal void Reset()
        {
            if (holding) return;
            Trial = new Decision();
            person = payer = target = Entity.Null;
            roster = null;
            simulation = null;
            matched = restored = ready = false;
            Gate = null;
        }

        private bool SameRequest(EntityManager em)
        {
            if (!em.Exists(person) || !em.HasComponent<ResourceBuyer>(person) ||
                !em.HasComponent<PathInformation>(person)) return false;
            var request = ComponentReads.Read<ResourceBuyer>(em, person);
            var path = ComponentReads.Read<PathInformation>(em, person);
            return request.m_Payer == payer && request.m_ResourceNeeded == product &&
                request.m_AmountNeeded == quantity && request.m_Flags == requestAtStart.m_Flags &&
                request.m_Location.Equals(requestAtStart.m_Location) &&
                path.m_Destination == target && path.m_Origin == original.m_Origin &&
                (path.m_State & (PathFlags.Scheduled | PathFlags.Failed | PathFlags.Obsolete)) == 0;
        }

        internal void Before(World world, Entity selected, Entity family, Entity[] members, Entity holder,
            Entity seller, Resource resource, uint frame, Purchase p)
        {
            if (person == Entity.Null || Trial.Stop != null || Trial.Next != null) return;
            if (frame < observedFrame || selected != person || family != payer || !Purchase.SameRoster(roster, members))
            {
                Trial.Abort("Resident or household changed");
                return;
            }
            var em = world.EntityManager;
            if (Trial.Started)
            {
                matched = holder == person && seller == target && !p.Bought && SameRequest(em);
                return;
            }
            if (p.Competing || p.Incomplete)
            {
                Trial.Abort("Incomplete or competing request");
                return;
            }
            if (!Decision.Eligible(p, holder == person, seller != Entity.Null)) return;
            string reason = Locked(world);
            if (reason != null) { Trial.Abort(reason); return; }
            target = seller;
            product = resource;
            quantity = p.Quantity;
            requestAtStart = ComponentReads.Read<ResourceBuyer>(em, person);
            original = ComponentReads.Read<PathInformation>(em, person);
            if ((original.m_State & (PathFlags.Pending | PathFlags.Failed | PathFlags.Obsolete | PathFlags.Scheduled)) != 0)
                return;
            if (!SameRequest(em)) { Trial.Abort("Request changed"); return; }
            Trial.Begin(frame);
            ready = false;
            if (Trial.Mode != Choice.Defer) return;
            var temporary = original;
            temporary.m_State |= PathFlags.Pending;
            holding = true;
            ComponentReads.WriteRoute(em, person, temporary);
            if ((ComponentReads.Read<PathInformation>(em, person).m_State & PathFlags.Pending) == 0)
                Trial.Abort("Hold was not applied");
        }

        // Run before any post-sample validation. The component write completes conflicting jobs.
        internal void Release(EntityManager em)
        {
            if (!holding) return;
            try { RestoreRoute(em); }
            catch (System.Exception ex)
            {
                Trial.Abort("Release failed / " + ex.GetBaseException().GetType().Name);
            }
        }

        private void RestoreRoute(EntityManager em)
        {
            if (!em.Exists(person) || !em.HasComponent<PathInformation>(person))
            {
                holding = false;
                Trial.Abort("Original route gone");
                return;
            }
            var now = ComponentReads.Read<PathInformation>(em, person);
            if (now.m_Destination != target || now.m_Origin != original.m_Origin ||
                (now.m_State & PathFlags.Pending) == 0 || !SameRequest(em))
            {
                holding = false;
                Trial.Abort("Route changed / release unverified");
                return;
            }
            now.m_State &= ~PathFlags.Pending;
            ComponentReads.WriteRoute(em, person, now);
            restored = (ComponentReads.Read<PathInformation>(em, person).m_State & PathFlags.Pending) == 0;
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
