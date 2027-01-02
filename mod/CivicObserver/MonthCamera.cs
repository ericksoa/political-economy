using Game.Citizens;
using Game.Common;
using Game.Creatures;
using Game.Objects;
using Game.Rendering;
using Game.UI;
using Unity.Entities;

namespace CivicObserver
{
    // Only public camera controller state is changed. The native selection,
    // citizen, path and transforms are never written.
    internal sealed class MonthCamera
    {
        private CameraUpdateSystem cameras;
        private Game.CameraController previous;
        private Game.OrbitCameraController orbit;
        private Entity original, target;
        private int requested, lastSlot;
        private float nextRead;
        private bool home;
        internal string Shot { get; private set; }
        internal int Requested { get { return requested; } }

        internal void Request(int slot, bool residence)
        {
            if (slot == 0) { Release(); return; }
            requested = slot;
            home = residence;
            nextRead = 0;
        }

        private void Detach()
        {
            try
            {
                // Do not wrest back the camera from a subsequent user selection.
                if (cameras != null && orbit != null && orbit.followedEntity == target)
                {
                    if (previous != null && object.ReferenceEquals(cameras.activeCameraController, orbit))
                        cameras.activeCameraController = previous;
                    orbit.followedEntity = original;
                }
            }
            finally
            {
                cameras = null;
                previous = null;
                orbit = null;
                original = target = Entity.Null;
                lastSlot = 0;
            }
        }

        internal void Release()
        {
            requested = 0;
            Shot = null;
            Detach();
        }

        private static Entity Locate(EntityManager em, ResidentReader reader, Entity person, out string view)
        {
            view = null;
            if (em.HasComponent<CurrentTransport>(person))
            {
                var avatar = ComponentReads.Read<CurrentTransport>(em, person).m_CurrentTransport;
                if (reader.Resolve(avatar) == person)
                {
                    if (em.HasComponent<CurrentVehicle>(avatar))
                    {
                        var vehicle = ComponentReads.Read<CurrentVehicle>(em, avatar).m_Vehicle;
                        if (reader.Valid(vehicle) && em.HasComponent<Transform>(vehicle))
                        {
                            view = "Vehicle";
                            return vehicle;
                        }
                    }
                    else if (!em.HasComponent<Unspawned>(avatar) && em.HasComponent<Transform>(avatar))
                    {
                        view = "On foot";
                        return avatar;
                    }
                }
            }
            if (em.HasComponent<CurrentBuilding>(person))
            {
                var site = ComponentReads.Read<CurrentBuilding>(em, person).m_CurrentBuilding;
                if (reader.Valid(site) && em.HasComponent<Transform>(site))
                {
                    view = "Building exterior";
                    return site;
                }
            }
            return Entity.Null;
        }

        internal void Refresh(World world, MonthRoster roster, ResidentReader reader, NameSystem names,
            int speaker, float now)
        {
            if (requested == 0) return;
            int slot = requested == -1 ? speaker : requested;
            if (slot == 0) { if (cameras != null) Detach(); Shot = null; return; }
            if (lastSlot == slot && now < nextRead) return;
            nextRead = now + 0.35f;
            if (cameras != null && (orbit == null || !object.ReferenceEquals(cameras.activeCameraController, orbit) ||
                orbit.followedEntity != target))
            {
                Release();
                return;
            }
            int i = slot - 1;
            var em = world.EntityManager;
            if (!roster.Matches(i, em, reader, names))
            {
                Release();
                Shot = "Link unavailable";
                return;
            }
            string view = "Home exterior";
            Entity next = home ? roster.Homes[i] : Locate(em, reader, roster.People[i], out view);
            if (next == Entity.Null)
            {
                next = roster.Homes[i];
                view = "Home exterior";
            }
            if (!reader.Valid(next) || !em.HasComponent<Transform>(next))
            {
                Release();
                Shot = "View unavailable";
                return;
            }
            if (cameras == null)
            {
                var system = world.GetExistingSystemManaged<CameraUpdateSystem>();
                if (system == null || system.orbitCameraController == null || system.gamePlayController == null ||
                    !object.ReferenceEquals(system.activeCameraController, system.gamePlayController))
                {
                    Release();
                    Shot = "Use gameplay camera";
                    return;
                }
                cameras = system;
                previous = system.gamePlayController;
                orbit = system.orbitCameraController;
                original = orbit.followedEntity;
            }
            if (next != target)
            {
                target = next;
                orbit.followedEntity = next;
                if (!object.ReferenceEquals(cameras.activeCameraController, orbit)) cameras.activeCameraController = orbit;
            }
            lastSlot = slot;
            Shot = view + " / " + roster.Names[i];
        }
    }
}
