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
            updates.UpdateAt<OrderTick>(SystemUpdatePhase.GameSimulation);
            updates.UpdateAt<OrderPost>(SystemUpdatePhase.PostSimulation);
            updates.UpdateAfter<AccessRouting, PathfindSetupSystem>(SystemUpdatePhase.MainLoop);
            updates.UpdateBefore<BeforeHouseholdUse, HouseholdBehaviorSystem>(SystemUpdatePhase.GameSimulation);
            updates.UpdateAfter<AfterHouseholdUse, HouseholdBehaviorSystem>(SystemUpdatePhase.GameSimulation);
            ResidentSystem.Active = true;
        }

        public void OnDispose()
        {
            ResidentSystem.Active = false;
            ResidentSystem.Release();
        }
    }

    // Frame snapshots supplement the existing paired buying hooks. The game
    // may batch several simulation updates before a PostSimulation callback.
    public partial class OrderTick : GameSystemBase
    {
        public override int GetUpdateInterval(SystemUpdatePhase phase) { return 1; }
        protected override void OnUpdate() { ResidentSystem.OrderSample(World, "Sim"); }
    }

    public partial class OrderPost : GameSystemBase
    {
        public override int GetUpdateInterval(SystemUpdatePhase phase) { return 1; }
        protected override void OnUpdate() { ResidentSystem.OrderSample(World, "Post"); }
    }

    public partial class BeforeHouseholdUse : GameSystemBase
    {
        public override int GetUpdateInterval(SystemUpdatePhase phase) { return 64; }
        protected override void OnUpdate() { ResidentSystem.HouseholdStep(World, true); }
    }

    public partial class AfterHouseholdUse : GameSystemBase
    {
        public override int GetUpdateInterval(SystemUpdatePhase phase) { return 64; }
        protected override void OnUpdate() { ResidentSystem.HouseholdStep(World, false); }
    }

    public partial class AccessRouting : GameSystemBase
    {
        protected override void OnUpdate() { ResidentSystem.CheckAccess(World); }
    }

    public partial class ResidentSystem : GameSystemBase
    {
        internal static bool Active;
        private static ResidentSystem current;
        private readonly Watch watch = new Watch();
        private readonly PurchaseProbe purchases = new PurchaseProbe();
        private ResidentReader reader;
        private Society society;
        private ReceiptAudit audit;
        private ObserverPanel panel;
        private Entity observed;
        private Entity lastSelection;
        private uint lastFrame;
        private bool ready;
        private float nextRead;
        private readonly MonthSession month = new MonthSession();
        private readonly VisitBridge visit = new VisitBridge();

        internal static void Release()
        {
            if (current != null) current.ResetCity();
            current = null;
        }

        internal static void HouseholdStep(World world, bool before)
        {
            var s = current;
            if (!Active || s == null || s.World != world || !s.ready || !s.watch.Pinned || s.reader == null) return;
            var trace = s.audit;
            if (trace == null || trace.Supply == null || trace.Complete || trace.Stopping) return;
            try
            {
                var sim = world.GetExistingSystemManaged<SimulationSystem>();
                if (sim != null) trace.Supply.Behavior(s.EntityManager, s.reader, sim.frameIndex, before);
            }
            catch (System.Exception ex)
            {
                trace.Status = "Interrupted / household / " + ex.GetBaseException().GetType().Name;
                trace.Complete = true;
            }
        }

        internal static void CheckAccess(World world)
        {
            var s = current;
            if (!Active || s == null || s.World != world || !s.ready || !s.watch.Pinned || s.reader == null) return;
            var trace = s.audit;
            if (trace == null || trace.Complete || trace.Stopping) return;
            var gate = trace.Supply == null ? trace.Access : trace.Supply.Gate;
            if (gate == null || !gate.Seeking) return;
            try
            {
                if (!LabChoice.ManualLab(world)) { trace.Complete = true; trace.Status = "Lab gate closed"; return; }
                var sim = world.GetExistingSystemManaged<SimulationSystem>();
                var setup = world.GetExistingSystemManaged<PathfindSetupSystem>();
                var queue = world.GetExistingSystemManaged<Game.Pathfind.PathfindQueueSystem>();
                if (sim == null || setup == null || queue == null || sim.selectedSpeed == 0) return;
                gate.RefreshRoute(s.EntityManager, s.reader, sim.frameIndex, LabChoice.ManualLab(world));
                if (!gate.NeedsSetup(s.EntityManager, s.reader)) return;
                setup.CompleteSetup();
                gate.Route(s.EntityManager, s.reader, sim.frameIndex, queue, LabChoice.ManualLab(world));
            }
            catch (System.Exception ex)
            {
                trace.Status = "Access stopped / " + ex.GetBaseException().GetType().Name;
                trace.Complete = true;
            }
        }

        internal static void OrderSample(World world, string phase)
        {
            var system = current;
            if (Active && system != null && system.World == world && system.ready && system.visit.Sampling)
            {
                var clock = world.GetExistingSystemManaged<SimulationSystem>();
                if (clock != null) system.visit.Observe(world, system.month, clock.frameIndex, phase);
            }
            if (!Active || system == null || system.World != world || !system.ready ||
                !system.watch.Pinned || system.reader == null) return;
            var trace = system.audit;
            if (trace == null || (trace.Order == null && trace.Refunds == null && trace.Access == null && trace.Supply == null) || trace.Stopping || trace.Complete) return;
            try
            {
                var simulation = world.GetExistingSystemManaged<SimulationSystem>();
                if (simulation == null) return;
                if ((trace.Refunds != null || trace.Access != null || trace.Supply != null) && phase == "Sim")
                    trace.SimStep(system.EntityManager, system.reader, simulation.frameIndex);
                if (trace.Order != null)
                    trace.Order.Sample(system.EntityManager, system.reader, simulation.frameIndex, phase);
            }
            catch (System.Exception ex)
            {
                trace.Status = "Interrupted / " + phase + " / " + ex.GetBaseException().GetType().Name;
                trace.Complete = true;
            }
        }

        internal static void BuyingStep(World world, bool before)
        {
            var system = current;
            if (system == null || system.World != world || system.month.Viewing) return;
            try
            {
                system.purchases.Lab.Release(system.EntityManager);
                if (system.society != null && !system.society.Release(system.EntityManager)) return;
                if (!Active || !system.ready || system.reader == null ||
                    system.observed == Entity.Null || system.watch.Latest == null) return;
                var simulation = world.GetExistingSystemManaged<SimulationSystem>();
                var manager = system.EntityManager;
                var person = system.observed;
                if (simulation == null || !system.reader.IsCitizen(person))
                {
                    system.EndTrace();
                    system.EndSociety();
                    system.purchases.Lab.Reset();
                    system.purchases.Clear("Resident unavailable");
                    return;
                }
                if (system.panel != null && (system.panel.Recovery != null || system.panel.Firms != null ||
                    system.panel.Judgment != null)) return;
                if (system.audit != null)
                {
                    if (!system.watch.Pinned || system.audit.Stopping) system.EndTrace();
                    else system.audit.Step(world, system.reader, simulation.frameIndex, before);
                    return;
                }
                if (system.society != null)
                {
                    if (!system.watch.Pinned || system.society.Stopping) system.EndSociety();
                    else system.society.Buying(world, system.reader, simulation.frameIndex, before);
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
                if (system.audit != null)
                {
                    system.audit.Complete = true;
                    system.audit.Status = "Interrupted / " + ex.GetBaseException().GetType().Name;
                    return;
                }
                if (system.society != null)
                {
                    system.society.Release(system.EntityManager);
                    system.society.Stop("Interrupted / " + ex.GetBaseException().GetType().Name);
                    return;
                }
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

        private void EndSociety()
        {
            if (society == null) return;
            society.Stop("Session ended");
            if (!society.Release(EntityManager)) return;
            society = null;
            if (panel != null) panel.Group = null;
            purchases.Clear(null);
            purchases.Lab.Reset();
        }

        private void EndTrace()
        {
            if (audit == null) return;
            audit = null;
            if (panel != null)
            {
                panel.Trace = null;
                panel.ClearRequest();
            }
            purchases.Clear(null);
            purchases.Lab.Reset();
        }

        private void Forget()
        {
            EndTrace();
            EndSociety();
            Inference.Current = null;
            if (panel != null) panel.ClearRequest();
            purchases.Lab.Release(EntityManager);
            purchases.Lab.Reset();
            observed = Entity.Null;
            watch.Clear();
            purchases.Clear(null);
        }

        private void ResetCity()
        {
            visit.Reset();
            month.Clear();
            Forget();
            society = null;
            purchases.Lab.DiscardForLoad();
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
                month.Clear();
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
                panel.Month = month;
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

        private bool ReadyForFirmLab(SimulationSystem simulation, uint frame)
        {
            return panel.Firms == null && panel.Recovery == null && audit == null && society == null &&
                watch.Pinned && panel.RequestFrame == frame && simulation.selectedSpeed == 0 &&
                purchases.Lab.Manual && purchases.Lab.Buttons && !purchases.Lab.Holding &&
                purchases.Lab.Trial.Mode == Choice.Unchanged && !purchases.Lab.Trial.Started &&
                LabChoice.ManualLab(World);
        }

        private void Sample(float now)
        {
            var selection = World.GetExistingSystemManaged<SelectedInfoUISystem>();
            var simulation = World.GetExistingSystemManaged<SimulationSystem>();
            if (selection == null || simulation == null)
            {
                month.Clear();
                Forget();
                panel.Status = "Waiting for city systems";
                return;
            }
            uint frame = simulation.frameIndex;
            if (frame < lastFrame)
            {
                month.Clear();
                Forget();
                reader = null;
                nextRead = 0;
            }
            lastFrame = frame;
            try
            {
                bool idle = society == null && audit == null && panel.Firms == null && panel.Recovery == null &&
                    panel.Judgment == null && !panel.StartBuilding && !panel.StartTrace && !panel.StartFirms &&
                    !panel.StartRecovery && purchases.Lab.Session == null && !purchases.Lab.Holding &&
                    purchases.Lab.Trial.Mode == Choice.Unchanged && !purchases.Lab.Trial.Started;
                month.Tick(World, watch.Pinned ? observed : Entity.Null, frame, now, simulation.selectedSpeed == 0, idle);
                visit.Tick(World, month, frame, now, simulation.selectedSpeed == 0, idle);
                panel.NativeVisit = visit.Caption;
                if (month.Viewing) return;
            }
            catch (System.Exception)
            {
                month.Clear();
                panel.Status = "Month viewer unavailable";
            }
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
            if (audit != null && (audit.Stopping || !watch.Pinned))
            {
                EndTrace();
                nextRead = 0;
            }
            if (society != null && (society.Stopping || !watch.Pinned))
            {
                EndSociety();
                nextRead = 0;
            }
            if (watch.Pinned)
            {
                if (Inference.Current == null) Inference.Current = new SessionTiming();
                Inference.Current.Sample(UnityEngine.Time.frameCount, UnityEngine.Time.unscaledDeltaTime,
                    frame, (int)simulation.selectedSpeed);
            }
            else Inference.Current = null;
            if (panel.StartFirms)
            {
                panel.StartFirms = false;
                bool judgment = panel.StartJudgment;
                bool financing = panel.StartFinancing;
                panel.StartJudgment = panel.StartFinancing = false;
                bool learning = panel.StartLearning;
                bool policy = panel.StartPolicy;
                bool election = panel.StartElection;
                bool wealth = panel.StartWealth;
                bool jobs = panel.StartJobs;
                bool warehouse = panel.StartWarehouse;
                bool margins = panel.StartMargins;
                bool wholesale = panel.StartWholesale;
                bool reliability = panel.StartReliability;
                bool quality = panel.StartQuality;
                bool refill = panel.StartRefill;
                bool liquidity = panel.StartLiquidity;
                bool credit = panel.StartCredit;
                bool banking = panel.StartBanking;
                bool debt = panel.StartDebt;
                bool framing = panel.StartFraming;
                bool priceStudy = panel.StartPrice;
                bool sequence = panel.StartSequence;
                bool capacity = panel.StartCapacity;
                panel.StartLearning = panel.StartPolicy = panel.StartElection = panel.StartWealth = panel.StartJobs = panel.StartWarehouse = panel.StartMargins = panel.StartWholesale = panel.StartReliability = panel.StartQuality = panel.StartRefill = panel.StartLiquidity = panel.StartCredit = panel.StartBanking = panel.StartDebt = panel.StartFraming = panel.StartPrice = panel.StartSequence = panel.StartCapacity = false;
                if (panel.Judgment == null && ReadyForFirmLab(simulation, frame))
                {
                    Inference.Current = new SessionTiming();
                    if (judgment) panel.Judgment = new JudgmentBatch(financing);
                    else panel.Firms = capacity ? CapacityStudy.Create(1) : sequence ? SequenceStudy.Create(1) : priceStudy ? PriceStudy.Create(1) : framing ? FramingStudy.Create(1) : debt ? DebtStudy.Create(1) : banking ? BankingStudy.Create(3) : credit ? CreditStudy.Create(1) : liquidity ? LiquidityStudy.Create(1) : refill ? RefillStudy.Create(1) : quality ? QualityStudy.Create(1) : reliability ? ReliabilityStudy.Create(1) : wholesale ? WholesaleStudy.Create(1) : margins ? MarginsStudy.Create(1) : warehouse ? WarehouseStudy.Create(1) : jobs ? JobsStudy.Create(1) : wealth ? WealthStudy.Create(1) : election ? ElectionStudy.Create(1) : policy ? PolicyStudy.Create(1) :
                        learning ? LearningStudy.Create(1) : new FirmBatch();
                }
            }
            if (panel.Judgment != null)
            {
                // Keep the entire synthetic batch on its original paused, disposable lab frame.
                if (panel.StopFirms || !ReadyForFirmLab(simulation, frame)) panel.ClearFirms();
                else
                {
                    if (!panel.Judgment.Done) panel.Judgment.Tick();
                    panel.SampleFrame = frame;
                    return;
                }
            }
            if (panel.Firms != null)
            {
                if (!watch.Pinned || panel.StopFirms || !LabChoice.ManualLab(World))
                    panel.ClearFirms();
                else
                {
                    panel.Firms.Tick();
                    panel.SampleFrame = frame;
                    return;
                }
            }
            if (panel.StartRecovery)
            {
                panel.StartRecovery = false;
                bool replay = audit == null && panel.RequestFrame == frame && simulation.selectedSpeed == 0 &&
                    purchases.Lab.Manual && purchases.Lab.Buttons && !purchases.Lab.Holding &&
                    purchases.Lab.Trial.Mode == Choice.Unchanged && !purchases.Lab.Trial.Started;
                if (watch.Pinned && society == null && panel.Recovery == null && LabChoice.ManualLab(World) &&
                    (replay || ObserverPanel.CanRecover(audit)))
                {
                    uint delay = replay ? RecoveryMarket.RecordedDelay :
                        audit.Supply.Treatment.Ledger.MarkFrame.Value - audit.Supply.Treatment.Ledger.Paid;
                    panel.BeginRecovery(delay);
                    Inference.Current = new SessionTiming();
                }
            }
            if (panel.Recovery != null)
            {
                if (!watch.Pinned || panel.StopRecovery || !LabChoice.ManualLab(World))
                    panel.ClearRecovery();
                else
                {
                    panel.Recovery.Tick();
                    panel.SampleFrame = frame;
                    return;
                }
            }
            if (now < nextRead && !panel.StartBuilding && !panel.StartTrace) return;
            nextRead = now + (society == null ? 0.5f : 0.25f);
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
            if (panel.StartTrace)
            {
                panel.StartTrace = false;
                bool followOrder = panel.FollowOrder;
                bool refunds = panel.CheckRefunds;
                int access = panel.AccessMode;
                panel.AccessMode = 0;
                panel.FollowOrder = panel.CheckRefunds = false;
                var lab = purchases.Lab;
                if (audit == null && society == null && watch.Pinned && simulation.selectedSpeed == 0 &&
                    panel.RequestFrame == frame && lab.Buttons && !lab.Holding &&
                    lab.Trial.Mode == Choice.Unchanged && !lab.Trial.Started)
                {
                    if (access != 0 && (!lab.Manual || !LabChoice.ManualLab(World) || followOrder || refunds)) return;
                    audit = ReceiptAudit.Begin(EntityManager, reader, person, frame, followOrder, refunds, access == 4, access == 5);
                    if (audit == null) panel.BuildingNote = "No stable household and lease for this pin.";
                    else
                    {
                        lab.Reset();
                        purchases.Clear(null);
                        if (access != 0 && audit.Supply == null)
                        {
                            audit.Access = new AccessTrial(access == 2, frame, access != 1);
                            audit.Status = "Paused / resume to watch first eligible local order";
                        }
                        panel.Trace = audit;
                        Inference.Current = new SessionTiming();
                    }
                }
            }
            if (audit != null)
            {
                panel.SampleFrame = frame;
                return;
            }
            if (panel.StartBuilding)
            {
                panel.StartBuilding = false;
                if (society == null && watch.Pinned && simulation.selectedSpeed == 0 &&
                    panel.RequestFrame == frame && purchases.Lab.Buttons && purchases.Lab.Trial.Mode == Choice.Unchanged)
                {
                    society = Society.Start(EntityManager, reader, person, frame, out panel.BuildingNote, panel.StartNeighborhood,
                        panel.StartLabor, panel.StartCapital, panel.AllowMachines, panel.SwapOwners, panel.StartScored);
                    if (society != null)
                    {
                        purchases.Lab.Reset();
                        purchases.Clear(null);
                        panel.Group = society;
                        Inference.Current = new SessionTiming();
                    }
                }
            }
            if (society != null) society.Refresh(EntityManager, reader, frame);
            else purchases.Lab.Refresh(World, reader, person, watch.Pinned, simulation);
            panel.SampleFrame = frame;
            panel.Status = null;
        }
    }
}
