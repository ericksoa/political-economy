using System.Globalization;
using PropertyRenter = Game.Buildings.PropertyRenter;
using Game.Citizens;
using Game.Common;
using Game.Companies;
using Game.Creatures;
using Game.Economy;
using Game.Objects;
using Game.Tools;
using Game.UI;
using Unity.Entities;

namespace CivicObserver
{
    // Only the selected entity and its immediate relationships are read.
    internal sealed class ResidentReader
    {
        private readonly EntityManager entities;
        private readonly NameSystem names;

        internal ResidentReader(EntityManager manager, NameSystem nameSystem)
        {
            entities = manager;
            names = nameSystem;
        }

        internal bool Valid(Entity e)
        {
            return e != Entity.Null && entities.Exists(e) &&
                !entities.HasComponent<Deleted>(e) && !entities.HasComponent<Temp>(e);
        }

        internal bool IsCitizen(Entity e)
        {
            return Valid(e) && entities.HasComponent<Citizen>(e);
        }

        internal Entity Resolve(Entity selection)
        {
            if (!Valid(selection)) return Entity.Null;
            if (entities.HasComponent<Citizen>(selection)) return selection;
            if (!entities.HasComponent<Resident>(selection)) return Entity.Null;
            Entity person = ComponentReads.Read<Resident>(entities, selection).m_Citizen;
            return IsCitizen(person) ? person : Entity.Null;
        }

        internal static string Id(Entity e)
        {
            return "#" + e.Index + "." + e.Version;
        }

        internal string Label(Entity e)
        {
            if (!Valid(e)) return "Unknown";
            if (names != null)
            {
                try
                {
                    return Observation.DisplayLabel(names.GetRenderedLabelName(e), Id(e));
                }
                catch (System.Exception)
                {
                    // Some entities lack a renderable name. Their local ID is still meaningful.
                }
            }
            return Id(e);
        }

        internal Entity Family(Entity person)
        {
            if (!IsCitizen(person) || !entities.HasComponent<HouseholdMember>(person)) return Entity.Null;
            var family = ComponentReads.Read<HouseholdMember>(entities, person).m_Household;
            return Valid(family) ? family : Entity.Null;
        }

        internal string Counterparty(Entity entity)
        {
            // Use a brand as a display label only. Both balances still come from the company.
            if (names != null && entities.HasComponent<CompanyData>(entity))
            {
                var company = ComponentReads.Read<CompanyData>(entities, entity);
                if (Valid(company.m_Brand))
                {
                    try
                    {
                        var brand = names.GetRenderedLabelName(company.m_Brand);
                        if (!string.IsNullOrWhiteSpace(brand) && !brand.StartsWith("Assets."))
                            return Observation.DisplayLabel(brand, Id(entity));
                    }
                    catch (System.Exception) { /* An unrenderable brand cannot invalidate an account. */ }
                }
                return "Company  " + Id(entity);
            }
            return Label(entity);
        }

        private void ReadHousehold(Entity person, Observation sample)
        {
            sample.Household = "Unknown";
            sample.Home = "Unknown";
            if (!entities.HasComponent<HouseholdMember>(person)) return;
            var household = ComponentReads.Read<HouseholdMember>(entities, person).m_Household;
            if (!Valid(household)) return;
            sample.HouseholdId = Id(household);
            sample.Household = sample.HouseholdId;
            if (entities.HasBuffer<HouseholdCitizen>(household))
                sample.Members = ComponentReads.Members(entities, household);
            if (entities.HasComponent<Household>(household))
            {
                var state = ComponentReads.Read<Household>(entities, household);
                sample.Income = state.m_Income;
                sample.Goods = state.m_Resources;
                sample.Consumption = state.m_ConsumptionPerDay;
                sample.Shopping = state.m_ShoppedValueLastDay;
            }
            if (entities.HasBuffer<Resources>(household))
                sample.Money = ComponentReads.Money(entities, household);
            if (entities.HasComponent<PropertyRenter>(household))
            {
                var lease = ComponentReads.Read<PropertyRenter>(entities, household);
                sample.Home = Label(lease.m_Property);
                if (Valid(lease.m_Property)) sample.Rent = lease.m_Rent;
            }
        }

        private void ReadWork(Entity person, Observation sample)
        {
            sample.Occupation = "No worker or student record";
            sample.Workplace = "Unknown";
            if (entities.HasComponent<Worker>(person))
            {
                var worker = ComponentReads.Read<Worker>(entities, person);
                Entity employer = worker.m_Workplace;
                sample.Occupation = "Worker  /  " + worker.m_Shift + " shift";
                if (!Valid(employer)) return;
                sample.EmployerId = Id(employer);
                var building = employer;
                if (entities.HasComponent<PropertyRenter>(employer))
                    building = ComponentReads.Read<PropertyRenter>(entities, employer).m_Property;
                sample.Workplace = Label(building);
                if (employer != building) sample.Occupation = worker.m_Shift + " shift  /  Employer " + Id(employer);
                if (entities.HasComponent<CompanyStatisticData>(employer))
                {
                    var company = ComponentReads.Read<CompanyStatisticData>(entities, employer);
                    sample.EmployerPayroll = company.m_WagePaid;
                    sample.EmployerProfit = company.m_Profit;
                }
            }
            else if (entities.HasComponent<Student>(person))
            {
                sample.Occupation = "Student";
                var school = ComponentReads.Read<Student>(entities, person).m_School;
                if (Valid(school)) sample.EmployerId = Id(school);
                sample.Workplace = Label(school);
            }
        }

        private void ReadTrip(Entity person, Observation sample)
        {
            sample.Purpose = entities.HasComponent<TravelPurpose>(person)
                ? ComponentReads.Read<TravelPurpose>(entities, person).m_Purpose.ToString()
                : "No trip recorded";
            sample.Location = "Unknown";
            sample.Position = "Unknown";
            Entity target = Entity.Null;
            if (entities.HasComponent<CurrentTransport>(person))
            {
                Entity avatar = ComponentReads.Read<CurrentTransport>(entities, person).m_CurrentTransport;
                if (Valid(avatar) && entities.HasComponent<Resident>(avatar) &&
                    ComponentReads.Read<Resident>(entities, avatar).m_Citizen == person)
                {
                    if (entities.HasComponent<CurrentVehicle>(avatar))
                    {
                        Entity vehicle = ComponentReads.Read<CurrentVehicle>(entities, avatar).m_Vehicle;
                        if (Valid(vehicle))
                        {
                            target = vehicle;
                            sample.Location = "In vehicle " + Id(vehicle);
                        }
                    }
                    else if (!entities.HasComponent<Unspawned>(avatar))
                    {
                        target = avatar;
                        sample.Location = "On map " + Id(avatar);
                    }
                }
            }
            if (target == Entity.Null && entities.HasComponent<CurrentBuilding>(person))
            {
                Entity building = ComponentReads.Read<CurrentBuilding>(entities, person).m_CurrentBuilding;
                if (Valid(building))
                {
                    target = building;
                    sample.Location = Label(building);
                }
            }
            if (target != Entity.Null) sample.LocationId = Id(target);
            if (target != Entity.Null && entities.HasComponent<Transform>(target))
            {
                var p = ComponentReads.Read<Transform>(entities, target).m_Position;
                sample.Position = string.Format(CultureInfo.InvariantCulture, "X {0:0}    Z {1:0}", p.x, p.z);
            }
        }

        internal Observation Read(Entity person, string clock)
        {
            var citizen = ComponentReads.Read<Citizen>(entities, person);
            var result = new Observation {
                Resident = Id(person), Citizen = Label(person), Clock = clock,
                Profile = citizen.GetAge() + "  /  Happiness " + citizen.Happiness +
                    "  /  Health " + citizen.m_Health
            };
            ReadHousehold(person, result);
            ReadWork(person, result);
            ReadTrip(person, result);
            return result;
        }
    }
}
