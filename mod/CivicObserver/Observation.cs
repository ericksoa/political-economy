using System;
using System.Globalization;

namespace CivicObserver
{
    // A single sample, held only for the resident currently on screen.
    internal sealed class Observation
    {
        internal string Resident;
        internal string Citizen;
        internal string Profile;
        internal string Household;
        internal string Home;
        internal string Workplace;
        internal string Occupation;
        internal string Clock;
        internal string Location, Position;
        internal string Purpose;
        internal string HouseholdId, EmployerId, LocationId;
        internal int? Money, Income, Rent, Goods, Consumption, Members;
        internal uint? Shopping;
        internal int? EmployerPayroll, EmployerProfit;

        internal static string Amount(int? n)
        {
            return n.HasValue ? n.Value.ToString("N0", CultureInfo.InvariantCulture) : "Unknown";
        }

        // A clipped prefab label must never hide the entity identifier.
        internal static string DisplayLabel(string text, string id)
        {
            if (string.IsNullOrWhiteSpace(text)) return id;
            string name = text.Replace('\n', ' ').Replace('\r', ' ').Trim();
            if (name.Length + 2 + id.Length <= 30) return name + "  " + id;
            int take = Math.Max(0, Math.Min(25 - id.Length, name.Length));
            if (take > 0 && char.IsHighSurrogate(name[take - 1])) take--;
            return take == 0 ? id : id + "  " + name.Substring(0, take).TrimEnd() + "...";
        }

        internal static string Stamp(int year, float normalizedTime, uint frame)
        {
            if (float.IsNaN(normalizedTime) || normalizedTime < 0 || normalizedTime > 1)
                return "Frame " + frame;
            int minute = (int)(normalizedTime * 1440) % 1440;
            return string.Format(CultureInfo.InvariantCulture, "{0}  {1:00}:{2:00}   |   Frame {3}",
                year, minute / 60, minute % 60, frame);
        }

        internal static string BalanceChange(Observation before, Observation now)
        {
            if (before == null || before.Resident != now.Resident ||
                string.IsNullOrEmpty(now.HouseholdId) || now.HouseholdId != before.HouseholdId ||
                !before.Money.HasValue || !now.Money.HasValue) return null;
            long difference = (long)now.Money.Value - before.Money.Value;
            if (difference == 0) return null;
            return "Balance " + difference.ToString("+#,0;-#,0;0", CultureInfo.InvariantCulture);
        }
    }

    internal sealed class Watch
    {
        internal Observation Latest { get; private set; }
        internal string LastChange { get; private set; }
        internal string LastBalance { get; private set; }
        internal bool Pinned { get; private set; }

        internal void TogglePin()
        {
            if (Latest != null) Pinned = !Pinned;
        }

        internal void Clear()
        {
            Latest = null;
            LastChange = null;
            LastBalance = null;
            Pinned = false;
        }

        internal void Observe(Observation now)
        {
            var old = Latest;
            if (old == null || old.Resident != now.Resident)
                Clear();
            else
            {
                if (old.HouseholdId != now.HouseholdId || !now.Money.HasValue)
                    LastBalance = null;

                string balance = Observation.BalanceChange(old, now);
                if (balance != null) LastBalance = now.Clock + "   " + balance;

                if (old.HouseholdId != now.HouseholdId)
                    LastChange = "Household reference changed";
                else if (old.EmployerId != now.EmployerId)
                    LastChange = "Work or school reference changed";
                else if (old.LocationId != now.LocationId)
                    LastChange = now.LocationId == null ? "Location unavailable" :
                        old.LocationId == null ? "Location reacquired after gap" :
                        "Previously at " + old.Location;
                else if (old.Purpose != now.Purpose)
                    LastChange = "Previous purpose: " + old.Purpose;
                else
                {
                    Latest = now;
                    return;
                }
                LastChange = now.Clock + "   " + LastChange;
            }
            Latest = now;
        }
    }
}
