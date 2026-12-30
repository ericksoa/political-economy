using System;
using System.Reflection;
using Game.Citizens;
using Renter = Game.Buildings.Renter;
using Game.Economy;
using Unity.Entities;

namespace CivicObserver
{
    // The Windows C# 5 compiler cannot express the unmanaged constraint on
    // Unity's generic readers. Bind their public Entity overloads once per type.
    internal static class ComponentReads
    {
        private static MethodInfo Bind(string name, Type component, params Type[] signature)
        {
            foreach (var candidate in typeof(EntityManager).GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (candidate.Name != name || !candidate.IsGenericMethodDefinition ||
                    candidate.GetGenericArguments().Length != 1) continue;
                var args = candidate.GetParameters();
                if (args.Length != signature.Length) continue;
                int i = 0;
                while (i < args.Length && args[i].ParameterType == signature[i]) i++;
                if (i == args.Length) return candidate.MakeGenericMethod(component);
            }
            throw new MissingMethodException("EntityManager." + name + "<" + component.Name + ">");
        }

        private static class Scalar<T> where T : struct
        {
            internal static readonly MethodInfo Get = Bind("GetComponentData", typeof(T), typeof(Entity));
        }

        private static class EnableFlag<T> where T : struct
        {
            internal static readonly MethodInfo Get = Bind("IsComponentEnabled", typeof(T), typeof(Entity));
        }

        internal static bool Enabled<T>(EntityManager manager, Entity entity) where T : struct
        {
            return (bool)EnableFlag<T>.Get.Invoke(manager, new object[] { entity });
        }

        private static class Buffer<T> where T : struct
        {
            internal static readonly MethodInfo Get = Bind("GetBuffer", typeof(T), typeof(Entity), typeof(bool));
        }

        internal static T Read<T>(EntityManager manager, Entity entity) where T : struct
        {
            return (T)Scalar<T>.Get.Invoke(manager, new object[] { entity });
        }

        // The legacy compiler needs a closed generic method. Keep writes specific to routes.
        private static class RouteWrite<T> where T : struct
        {
            internal static readonly MethodInfo Set = Resolve();
            private static MethodInfo Resolve()
            {
                foreach (var m in typeof(EntityManager).GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (m.Name != "SetComponentData" || !m.IsGenericMethodDefinition ||
                        m.GetGenericArguments().Length != 1) continue;
                    var args = m.GetParameters();
                    if (args.Length == 2 && args[0].ParameterType == typeof(Entity) &&
                        args[1].ParameterType == m.GetGenericArguments()[0])
                        return m.MakeGenericMethod(typeof(T));
                }
                throw new MissingMethodException("EntityManager.SetComponentData");
            }
        }

        internal static void WriteRoute(EntityManager manager, Entity person, Game.Pathfind.PathInformation path)
        {
            RouteWrite<Game.Pathfind.PathInformation>.Set.Invoke(manager, new object[] { person, path });
        }

        // The lab can ask the game to recalculate an existing route once.
        // It never supplies a failure result or removes the route buffer.
        internal static void Recalculate(EntityManager em, Entity traveler, Game.Pathfind.PathOwner owner)
        {
            owner.m_State |= Game.Pathfind.PathFlags.Obsolete;
            RouteWrite<Game.Pathfind.PathOwner>.Set.Invoke(em, new object[] { traveler, owner });
        }

        private static object ReadOnlyBuffer<T>(EntityManager manager, Entity entity) where T : struct
        {
            return Buffer<T>.Get.Invoke(manager, new object[] { entity, true });
        }

        private static class HouseholdFields
        {
            internal static readonly PropertyInfo Length =
                Buffer<HouseholdCitizen>.Get.ReturnType.GetProperty("Length");
            internal static readonly PropertyInfo Member =
                Buffer<HouseholdCitizen>.Get.ReturnType.GetProperty("Item");
            internal static readonly MethodInfo Balance = typeof(EconomyUtils).GetMethod(
                "GetResources", BindingFlags.Public | BindingFlags.Static, null,
                new Type[] { typeof(Resource), Buffer<Resources>.Get.ReturnType }, null);
        }

        internal static int Members(EntityManager manager, Entity household)
        {
            if (HouseholdFields.Length == null) throw new MissingMemberException("Household buffer length");
            return (int)HouseholdFields.Length.GetValue(ReadOnlyBuffer<HouseholdCitizen>(manager, household), null);
        }

        internal static int Money(EntityManager manager, Entity household)
        {
            return Amount(manager, household, Resource.Money);
        }

        internal static int Amount(EntityManager manager, Entity entity, Resource resource)
        {
            if (HouseholdFields.Balance == null) throw new MissingMethodException("EconomyUtils.GetResources");
            var buffer = ReadOnlyBuffer<Resources>(manager, entity);
            return (int)HouseholdFields.Balance.Invoke(null, new object[] { resource, buffer });
        }

        // GetResources returns zero for a missing entry. Report only an explicit, unique amount.
        internal static int? ObservedAmount(EntityManager em, Entity entity, Resource resource)
        {
            if (!em.HasBuffer<Resources>(entity)) return null;
            var entry = new Entry();
            foreach (var value in Elements<Resources>(em, entity))
                if (value.m_Resource == resource) entry.Observe(value.m_Amount);
            return entry.Value;
        }

        // Called only by the neighborhood settlement step on two checked game accounts.
        private static class MoneyWriter
        {
            internal static readonly MethodInfo Set = typeof(EconomyUtils).GetMethod(
                "SetResources", BindingFlags.Public | BindingFlags.Static, null,
                new Type[] { typeof(Resource), Buffer<Resources>.Get.ReturnType, typeof(int) }, null);
        }

        internal static void SetMoney(EntityManager manager, Entity household, int cash)
        {
            if (cash < 0 || MoneyWriter.Set == null) throw new InvalidOperationException("Money setter unavailable");
            var buffer = Buffer<Resources>.Get.Invoke(manager, new object[] { household, false });
            MoneyWriter.Set.Invoke(null, new object[] { Resource.Money, buffer, cash });
        }

        internal static T[] Elements<T>(EntityManager manager, Entity entity) where T : struct
        {
            var buffer = ReadOnlyBuffer<T>(manager, entity);
            var type = Buffer<T>.Get.ReturnType;
            var items = new T[(int)type.GetProperty("Length").GetValue(buffer, null)];
            var item = type.GetProperty("Item");
            for (int i = 0; i < items.Length; ++i)
                items[i] = (T)item.GetValue(buffer, new object[] { i });
            return items;
        }

        internal static Entity[] Renters(EntityManager manager, Entity building)
        {
            var buffer = ReadOnlyBuffer<Renter>(manager, building);
            var type = Buffer<Renter>.Get.ReturnType;
            int count = (int)type.GetProperty("Length").GetValue(buffer, null);
            var item = type.GetProperty("Item");
            var entities = new Entity[count];
            for (int i = 0; i < count; ++i)
                entities[i] = ((Renter)item.GetValue(buffer, new object[] { i })).m_Renter;
            return entities;
        }

        internal static Entity[] People(EntityManager manager, Entity household)
        {
            var buffer = ReadOnlyBuffer<HouseholdCitizen>(manager, household);
            int count = (int)HouseholdFields.Length.GetValue(buffer, null);
            var people = new Entity[count];
            for (int i = 0; i < count; ++i)
            {
                var member = (HouseholdCitizen)HouseholdFields.Member.GetValue(buffer, new object[] { i });
                people[i] = member.m_Citizen;
            }
            return people;
        }
    }
}
