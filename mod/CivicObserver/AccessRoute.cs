using Game.Pathfind;
using Unity.Entities;

namespace CivicObserver
{
    // Run synchronously on the main thread after path setup. Only a job that
    // has not been dispatched can be considered. Never retain a native handle.
    internal static class AccessRoute
    {
        private static int Size(object request, string field)
        {
            var list = typeof(PathfindActionData).GetField(field).GetValue(request);
            return (int)list.GetType().GetProperty("Length").GetValue(list, null);
        }

        internal static bool Probe(PathfindQueueSystem queue, Entity owner, Entity target, Entity site,
            bool deny, out string diagnostic, out string readback)
        {
            diagnostic = "No new route for this traveler";
            readback = "No change";
            var list = queue.GetPathfindActions();
            if (list == null || list.m_Items == null || list.m_NextIndex < 0 ||
                list.m_NextIndex > list.m_Items.Count) return false;
            int index = -1;
            for (int i = list.m_NextIndex; i < list.m_Items.Count; ++i)
            {
                if (list.m_Items[i].m_Owner != owner) continue;
                if (index != -1) { diagnostic = "Multiple pending routes"; return false; }
                index = i;
            }
            if (index < 0) return false;
            var entry = list.m_Items[index];
            entry.m_Dependencies.Complete();
            if (index < list.m_NextIndex || index >= list.m_Items.Count ||
                list.m_Items[index].m_Owner != owner) return false;
            // The legacy C# compiler cannot name the unmanaged generic
            // NativeReference. Bind only its public value and liveness accessors.
            var field = typeof(PathfindAction).GetField("m_Data");
            var handle = field.GetValue(entry.m_Action);
            var value = field.FieldType.GetProperty("Value");
            diagnostic = "Route data unavailable";
            if (!(bool)field.FieldType.GetProperty("IsCreated").GetValue(handle, null)) return false;
            var copy = value.GetValue(handle, null);
            var request = (PathfindActionData)copy;
            var endpoints = typeof(PathfindActionData).GetField("m_EndTargets");
            var destinations = endpoints.GetValue(copy);
            int ends = Size(copy, "m_EndTargets");
            int starts = Size(copy, "m_StartTargets");
            diagnostic = request.m_State + " " + request.m_DestinationType +
                " / " + starts + " starts / " + ends + " ends / results " + Size(copy, "m_Result");
            if (request.m_State != PathfindActionState.Pending || starts < 1 || ends < 1 ||
                Size(copy, "m_Result") != 0 || Size(copy, "m_Path") != 0 ||
                request.m_DestinationType != SetupTargetType.CurrentLocation) return false;
            for (int i = 0; i < ends; ++i)
            {
                var candidate = (PathTarget)destinations.GetType().GetProperty("Item")
                    .GetValue(destinations, new object[] { i });
                // The logical destination is m_Target. m_Entity can be a
                // different network element for every way into this site.
                Entity e = candidate.m_Target;
                if (e == Entity.Null || (e != target && e != site))
                {
                    diagnostic = "Ends " + ends + " / target " + (e == Entity.Null ? "none" : ResidentReader.Id(e)) +
                        " / node " + (candidate.m_Entity == Entity.Null ? "none" : ResidentReader.Id(candidate.m_Entity));
                    return false;
                }
            }

            diagnostic = "CurrentLocation / all " + ends + " ends match the seller or site";

            // In this build Clear changes only the length in the copied list
            // header. No element, allocator, graph edge, result or flag is edited.
            if (deny)
            {
                destinations.GetType().GetMethod("Clear", System.Type.EmptyTypes).Invoke(destinations, null);
                endpoints.SetValue(copy, destinations);
                if (Size(value.GetValue(handle, null), "m_EndTargets") != ends)
                    throw new System.InvalidOperationException("Shared endpoint header");
                value.SetValue(handle, copy, null);
            }
            var after = (PathfindActionData)value.GetValue(handle, null);
            readback = "Ends " + ends + " to " + Size(after, "m_EndTargets") +
                " / starts " + Size(after, "m_StartTargets") + " / " + after.m_State;
            if (Size(after, "m_EndTargets") != (deny ? 0 : ends) || Size(after, "m_StartTargets") != starts ||
                after.m_State != PathfindActionState.Pending || Size(after, "m_Result") != 0 || Size(after, "m_Path") != 0)
                throw new System.InvalidOperationException("Route readback failed");
            return true;
        }
    }
}
