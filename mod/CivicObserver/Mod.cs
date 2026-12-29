using Game;
using Game.Modding;
using Game.SceneFlow;
using Game.Simulation;
using Game.UI;
using Game.UI.InGame;
using Unity.Entities;
using LoadPurpose = Colossal.Serialization.Entities.Purpose;

namespace CivicObserver
{
    public sealed class Mod : IMod
    {
        public void OnLoad(UpdateSystem updates)
        {
            updates.UpdateAt<ResidentSystem>(SystemUpdatePhase.UIUpdate);
            updates.UpdateBefore<BeforeBuying, ResourceBuyerSystem>(SystemUpdatePhase.GameSimulation);
            updates.UpdateAfter<AfterBuying, ResourceBuyerSystem>(SystemUpdatePhase.GameSimulation);
            ResidentSystem.Active = true;
        }

        public void OnDispose()
        {
            ResidentSystem.Active = false;
            ResidentSystem.Release();
        }
    }

    public partial class ResidentSystem : GameSystemBase
    {
        internal static bool Active;
        private static ResidentSystem current;
        private readonly Watch watch = new Watch();
        private readonly PurchaseProbe purchases = new PurchaseProbe();
        private ResidentReader reader;
        private ObserverPanel panel;
        private Entity observed;
        private Entity lastSelection;
        private uint lastFrame;
        private bool ready;
        private float nextRead;

        internal static void Release()
        {
            if (current != null) current.ResetCity();
            current = null;
        }

        internal static void BuyingStep(World world, bool before)
        {
            var system = current;
            if (system == null || system.World != world) return;
            try
            {
                system.purchases.Lab.Release(system.EntityManager);
                if (!Active || !system.ready || system.reader == null ||
                    system.observed == Entity.Null || system.watch.Latest == null) return;
                var simulation = world.GetExistingSystemManaged<SimulationSystem>();
                var manager = system.EntityManager;
                var person = system.observed;
                if (simulation == null || !system.reader.IsCitizen(person))
                {
                    system.purchases.Lab.Reset();
                    system.purchases.Clear("Resident unavailable");
                    return;
                }
                if (before)
                    system.purchases.Before(world, manager, system.reader, person, simulation.frameIndex, system.watch.Pinned);
                else
                    system.purchases.After(manager, system.reader, person, simulation.frameIndex,
                        world.GetExistingSystemManaged<TimeSystem>());
            }
            catch (System.Exception ex)
            {
                system.purchases.Lab.Trial.Abort("Interrupted / " + ex.GetBaseException().GetType().Name);
                system.purchases.Lab.Release(system.EntityManager);
                system.purchases.Clear("Unavailable / " + ex.GetBaseException().GetType().Name);
            }
        }

        protected override void OnGamePreload(LoadPurpose purpose, GameMode mode)
        {
            ResetCity();
            base.OnGamePreload(purpose, mode);
        }

        protected override void OnGameLoadingComplete(LoadPurpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            ResetCity();
            ready = mode == GameMode.Game;
        }

        protected override void OnDestroy()
        {
            ResetCity();
            if (current == this) current = null;
            base.OnDestroy();
        }

        private void Forget()
        {
            purchases.Lab.Release(EntityManager);
            purchases.Lab.Reset();
            observed = Entity.Null;
            watch.Clear();
            purchases.Clear(null);
        }

        private void ResetCity()
        {
            Forget();
            lastFrame = 0;
            lastSelection = Entity.Null;
            nextRead = 0;
            ready = false;
            reader = null;
            if (panel != null)
            {
                panel.enabled = false;
                panel.Data = null;
                UnityEngine.Object.Destroy(panel.gameObject);
                panel = null;
            }
        }

        protected override void OnUpdate()
        {
            if (!Active || !ready) return;
            var manager = GameManager.instance;
            if (manager == null || manager.isGameLoading || manager.gameMode != GameMode.Game)
            {
                Forget();
                reader = null;
                if (panel != null) panel.enabled = false;
                return;
            }
            current = this;
            if (panel == null)
            {
                var host = new UnityEngine.GameObject("Civic Observer");
                UnityEngine.Object.DontDestroyOnLoad(host);
                panel = host.AddComponent<ObserverPanel>();
                panel.Data = watch;
                panel.Purchases = purchases;
            }
            panel.enabled = true;
            float now = UnityEngine.Time.realtimeSinceStartup;
            try
            {
                Sample(now);
            }
            catch (System.Exception ex)
            {
                Forget();
                reader = null;
                panel.Status = "Unavailable: " + ex.GetBaseException().GetType().Name;
                nextRead = now + 2f;
            }
        }

        private void Sample(float now)
        {
            var selection = World.GetExistingSystemManaged<SelectedInfoUISystem>();
            var simulation = World.GetExistingSystemManaged<SimulationSystem>();
            if (selection == null || simulation == null)
            {
                Forget();
                panel.Status = "Waiting for city systems";
                return;
            }
            uint frame = simulation.frameIndex;
            if (frame < lastFrame)
            {
                Forget();
                reader = null;
                nextRead = 0;
            }
            lastFrame = frame;
            Entity selected = selection.selectedEntity;
            if (!watch.Pinned && selected != lastSelection)
            {
                Forget();
                lastSelection = selected;
                nextRead = 0;
            }
            if (observed != Entity.Null && reader != null && !reader.Valid(observed))
            {
                Forget();
                panel.Status = "Resident no longer available";
                return;
            }
            if (now < nextRead) return;
            nextRead = now + 0.5f;
            if (reader == null)
                reader = new ResidentReader(EntityManager, World.GetExistingSystemManaged<NameSystem>());
            var person = watch.Pinned ? observed : reader.Resolve(selected);
            if (person == Entity.Null || !reader.IsCitizen(person))
            {
                Forget();
                panel.Status = "Select a citizen";
                return;
            }
            if (observed != person) Forget();
            observed = person;
            var clock = World.GetExistingSystemManaged<TimeSystem>();
            string stamp = clock == null ? "Frame " + frame :
                Observation.Stamp(clock.year, clock.normalizedTime, frame);
            var sample = reader.Read(person, stamp);
            if (watch.Latest != null && watch.Latest.HouseholdId != sample.HouseholdId) purchases.Clear(null);
            watch.Observe(sample);
            purchases.Lab.Refresh(World, reader, person, watch.Pinned, simulation);
            panel.Status = null;
        }
    }
}
