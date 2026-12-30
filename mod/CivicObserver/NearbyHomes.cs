using System.Collections.Generic;
using Unity.Entities;
using Building = Game.Buildings.Building;
using ConnectedBuilding = Game.Buildings.ConnectedBuilding;
using ConnectedEdge = Game.Net.ConnectedEdge;
using Edge = Game.Net.Edge;
using Household = Game.Citizens.Household;
using Lease = Game.Buildings.PropertyRenter;
using Renter = Game.Buildings.Renter;
using Transform = Game.Objects.Transform;

namespace CivicObserver
{
    // A bounded sample at enrollment. Never query the city or expand the cohort on refresh.
    internal static class NearbyHomes
    {
        private const int MaxHops = 2, MaxRoads = 64, MaxBuildings = 256;
        private const double Radius = 300;

        private static List<Entity> Roads(EntityManager em, ResidentReader reader, Entity first, bool extended)
        {
            var roads = new List<Entity>();
            if (!reader.Valid(first) || !em.HasComponent<Edge>(first)) return roads;
            roads.Add(first);
            var visited = new HashSet<Entity> { first };
            var nodes = new HashSet<Entity>();
            // Freeze the end of each breadth-first layer before appending its neighbors.
            int next = 0;
            for (int hop = 0; hop < (extended ? 6 : MaxHops); ++hop)
            {
                int end = roads.Count;
                while (next < end)
                {
                    var edge = ComponentReads.Read<Edge>(em, roads[next++]);
                    foreach (var node in new[] { edge.m_Start, edge.m_End })
                    {
                        if (!nodes.Add(node) || !reader.Valid(node) || !em.HasBuffer<ConnectedEdge>(node))
                            continue;
                        foreach (var link in ComponentReads.Elements<ConnectedEdge>(em, node))
                        {
                            Entity road = link.m_Edge;
                            if (!reader.Valid(road) || !em.HasComponent<Edge>(road) || !visited.Add(road))
                                continue;
                            roads.Add(road);
                            if (roads.Count == (extended ? 256 : MaxRoads)) return roads;
                        }
                    }
                }
            }
            return roads;
        }

        private static bool Occupied(EntityManager em, ResidentReader reader, Entity home)
        {
            if (!em.HasBuffer<Renter>(home)) return false;
            foreach (Entity family in ComponentReads.Renters(em, home))
                if (reader.Valid(family) && em.HasComponent<Household>(family) &&
                    em.HasComponent<Lease>(family) && ComponentReads.Read<Lease>(em, family).m_Property == home)
                    return true;
            return false;
        }

        internal static List<Entity> Find(EntityManager em, ResidentReader reader, Entity origin)
        {
            var all = RentalBuildings(em, reader, origin);
            all.RemoveAll(home => !Occupied(em, reader, home));
            return all;
        }

        internal static List<Entity> RentalBuildings(EntityManager em, ResidentReader reader, Entity origin, bool extended = false)
        {
            int limit = extended ? 768 : MaxBuildings;
            double range = extended ? 1000 : Radius;
            var homes = new List<Entity>();
            if (!reader.Valid(origin) || !em.HasComponent<Building>(origin) ||
                !em.HasComponent<Transform>(origin)) return homes;
            var first = ComponentReads.Read<Building>(em, origin).m_RoadEdge;
            var center = ComponentReads.Read<Transform>(em, origin).m_Position;
            var seen = new HashSet<Entity>();
            var distances = new Dictionary<Entity, double>();
            foreach (Entity road in Roads(em, reader, first, extended))
            {
                if (seen.Count >= limit) break;
                if (!em.HasBuffer<ConnectedBuilding>(road)) continue;
                foreach (var link in ComponentReads.Elements<ConnectedBuilding>(em, road))
                {
                    if (seen.Count >= limit) break;
                    Entity home = link.m_Building;
                    if (home == origin || !seen.Add(home) || !reader.Valid(home) ||
                        !em.HasComponent<Building>(home) || !em.HasComponent<Transform>(home)) continue;
                    var p = ComponentReads.Read<Transform>(em, home).m_Position;
                    double dx = (double)p.x - center.x, dz = (double)p.z - center.z;
                    double squared = dx * dx + dz * dz;
                    if (squared <= range * range && em.HasBuffer<Renter>(home))
                    {
                        distances.Add(home, squared);
                        homes.Add(home);
                    }
                }
            }
            homes.Sort(delegate(Entity a, Entity b) {
                int order = distances[a].CompareTo(distances[b]);
                if (order != 0) return order;
                order = a.Index.CompareTo(b.Index);
                return order != 0 ? order : a.Version.CompareTo(b.Version);
            });
            return homes;
        }
    }
}
