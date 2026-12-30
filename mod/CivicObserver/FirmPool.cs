using System;
using System.Collections.Generic;
using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Unity.Entities;
using Building = Game.Buildings.Building;
using Employee = Game.Companies.Employee;
using Lease = Game.Buildings.PropertyRenter;
using Renter = Game.Buildings.Renter;

namespace CivicObserver
{
    // Sample once at enrollment. A later move, brand change or recycled entity
    // invalidates that firm instead of transferring its obligations to a successor.
    internal sealed class FirmPool
    {
        internal sealed class Firm
        {
            internal readonly Entity Company, Property, Brand;
            internal readonly string Name;
            internal int Cash, Payroll, Profit, MaxWorkers, Workers;
            internal int NativeOutput, NativeIncome;

            internal Firm(Entity company, Entity property, Entity brand, string name)
            {
                Company = company;
                Property = property;
                Brand = brand;
                Name = name;
            }
        }

        private const int MinimumCash = 2000;
        private readonly HashSet<Entity> seen = new HashSet<Entity>();
        private readonly List<Firm> candidates = new List<Firm>();

        private static Firm Inspect(EntityManager em, ResidentReader reader, Entity company,
            Entity expectedProperty, Firm existing)
        {
            if (!reader.Valid(company) || em.HasComponent<Household>(company) ||
                !em.HasComponent<CompanyData>(company) || !em.HasComponent<WorkProvider>(company) ||
                !em.HasComponent<CompanyStatisticData>(company) || !em.HasBuffer<Resources>(company) ||
                !em.HasComponent<Lease>(company)) return null;
            Entity property = ComponentReads.Read<Lease>(em, company).m_Property;
            if ((expectedProperty != Entity.Null && property != expectedProperty) ||
                property == company || !reader.Valid(property) || !em.HasComponent<Building>(property) ||
                !em.HasBuffer<Renter>(property) ||
                Array.IndexOf(ComponentReads.Renters(em, property), company) < 0) return null;
            Entity brand = ComponentReads.Read<CompanyData>(em, company).m_Brand;
            if ((brand != Entity.Null && !reader.Valid(brand)) ||
                (existing != null && brand != existing.Brand)) return null;
            int cash = ComponentReads.Money(em, company);
            if (existing == null && cash < MinimumCash) return null;
            var stats = ComponentReads.Read<CompanyStatisticData>(em, company);
            int capacity = ComponentReads.Read<WorkProvider>(em, company).m_MaxWorkers;
            int workers = em.HasBuffer<Employee>(company) ? ComponentReads.Elements<Employee>(em, company).Length : -1;
            Firm firm = existing ?? new Firm(company, property, brand, reader.Counterparty(company));
            firm.Cash = cash;
            firm.Payroll = stats.m_WagePaid;
            firm.Profit = stats.m_Profit;
            firm.NativeOutput = stats.m_LastUpdateProduce;
            firm.NativeIncome = stats.m_Income;
            firm.MaxWorkers = capacity;
            firm.Workers = workers;
            return firm;
        }

        internal static bool Refresh(EntityManager em, ResidentReader reader, Firm firm)
        {
            return firm != null && Inspect(em, reader, firm.Company, firm.Property, firm) != null;
        }

        private void Consider(EntityManager em, ResidentReader reader, Entity company, Entity property)
        {
            if (seen.Contains(company)) return;
            var candidate = Inspect(em, reader, company, property, null);
            if (candidate == null) return;
            seen.Add(company);
            candidates.Add(candidate);
        }

        private static int ByCash(Firm a, Firm b)
        {
            int order = b.Cash.CompareTo(a.Cash);
            if (order != 0) return order;
            order = a.Company.Index.CompareTo(b.Company.Index);
            return order != 0 ? order : a.Company.Version.CompareTo(b.Company.Version);
        }

        private void Select(List<Firm> selected)
        {
            candidates.Sort(delegate(Firm a, Firm b) {
                int order = (b.Payroll > 0).CompareTo(a.Payroll > 0);
                return order != 0 ? order : ByCash(a, b);
            });
            if (selected.Count == 0 && candidates.Count > 0)
            {
                selected.Add(candidates[0]);
                candidates.RemoveAt(0);
            }
            if (candidates.Count > 0)
            {
                // Rendered labels include the company's ID, even for identical brands.
                bool paying = candidates[0].Payroll > 0;
                var other = candidates.Find(f => (f.Payroll > 0) == paying &&
                    f.Brand != Entity.Null && f.Brand != selected[0].Brand);
                selected.Add(other ?? candidates[0]);
            }
            candidates.Clear();
        }

        private void Workplaces(EntityManager em, ResidentReader reader, List<Society.Seat> seats)
        {
            foreach (var seat in seats)
            {
                if (seat.Session.Finished || !reader.Valid(seat.Family) ||
                    !em.HasBuffer<HouseholdCitizen>(seat.Family)) continue;
                var people = ComponentReads.People(em, seat.Family);
                foreach (var adult in seat.Session.Adults)
                {
                    Entity person = adult.Person;
                    if (Array.IndexOf(people, person) < 0 || reader.Family(person) != seat.Family ||
                        !em.HasComponent<Worker>(person)) continue;
                    var company = ComponentReads.Read<Worker>(em, person).m_Workplace;
                    Consider(em, reader, company, Entity.Null);
                }
            }
        }

        private void Renters(EntityManager em, ResidentReader reader, Entity property)
        {
            foreach (Entity company in ComponentReads.Renters(em, property))
                Consider(em, reader, company, property);
        }

        internal static List<Firm> Find(EntityManager em, ResidentReader reader, List<Society.Seat> seats)
        {
            var selected = new List<Firm>(2);
            var pool = new FirmPool();
            pool.Workplaces(em, reader, seats);
            pool.Select(selected);
            if (selected.Count == 2 || seats.Count == 0) return selected;

            // Fall back only to the bounded road sample around the pinned building.
            foreach (Entity property in NearbyHomes.RentalBuildings(em, reader, seats[0].Building))
                pool.Renters(em, reader, property);
            pool.Select(selected);
            return selected;
        }

        private void TakePartners(List<Firm> selected)
        {
            candidates.Sort(ByCash);
            foreach (var firm in candidates)
            {
                selected.Add(firm);
                if (selected.Count == 2) break;
            }
            candidates.Clear();
        }

        internal static List<Firm> Partners(EntityManager em, ResidentReader reader,
            List<Society.Seat> seats, List<Firm> producers)
        {
            var selected = new List<Firm>(2);
            var pool = new FirmPool();
            foreach (var producer in producers) pool.seen.Add(producer.Company);
            pool.Workplaces(em, reader, seats);
            pool.TakePartners(selected);
            if (selected.Count == 2) return selected;

            // Rank the union of both road samples, keeping any enrolled employer.
            var origins = new HashSet<Entity>();
            var visited = new HashSet<Entity>();
            foreach (var seat in seats)
            {
                if (!origins.Add(seat.Building)) continue;
                foreach (Entity property in NearbyHomes.RentalBuildings(em, reader, seat.Building))
                    if (visited.Add(property)) pool.Renters(em, reader, property);
            }
            // Residential and industrial districts may be separate. Expand
            // from the two verified producer addresses only if still short.
            if (pool.candidates.Count + selected.Count < 2)
            {
                foreach (var firm in producers)
                    foreach (Entity property in NearbyHomes.RentalBuildings(em, reader, firm.Property, true))
                        if (visited.Add(property)) pool.Renters(em, reader, property);
            }
            pool.TakePartners(selected);
            selected.Sort(ByCash); // The better-funded partner takes the client role.
            return selected;
        }
    }
}
