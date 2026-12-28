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
            observed = Entity.Null;
            watch.Clear();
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
            watch.Observe(reader.Read(person, stamp));
            panel.Status = null;
        }
    }
}
