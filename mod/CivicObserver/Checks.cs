using System;
using CivicObserver;

internal static class Checks
{
    private static int tested;

    private static void Check(bool ok, string test)
    {
        if (!ok) throw new InvalidOperationException(test);
        tested++;
    }

    private static Observation Read(string id, string household, int? money, string place)
    {
        return new Observation {
            Resident = id, Citizen = "Test resident", Clock = "Day 1",
            LocationId = place, EmployerId = "#80.3",
            HouseholdId = household, Money = money, Location = place,
            Profile = "Adult", Household = household, Home = "Home",
            Workplace = "Office", Occupation = "Worker", Position = "Unknown",
            Purpose = "Work", Members = 1, Income = 100, Rent = 25,
            Goods = 3, Consumption = 1, Shopping = 4,
            EmployerPayroll = 500, EmployerProfit = 60
        };
    }

    public static void Main()
    {
        Check(Observation.Amount(null) == "Unknown", "missing amount");
        Check(Observation.Amount(0) == "0", "observed zero");
        Check(Observation.Stamp(2026, 0.5f, 23) == "2026  12:00   |   Frame 23", "half day");
        Check(Observation.Stamp(2026, float.NaN, 10) == "Frame 10", "missing time");
        Check(Observation.Stamp(2026, 1f, 11).Contains("00:00"), "midnight");
        Check(Observation.DisplayLabel(null, "#4.7") == "#4.7", "no rendered name");
        Check(Observation.DisplayLabel("City Fire House", "#425618.1") ==
            "City Fire House  #425618.1", "short workplace label");
        string large = Observation.DisplayLabel("Mediterranean Heritage Medium Density Housing", "#123456.7");
        Check(large.StartsWith("#123456.7  ") && large.EndsWith("...") && large.Length <= 30,
            "visible identity on long housing label");
        Check(Observation.DisplayLabel(new string('A', 20), "#123456.7").Length <= 30,
            "include the two spaces in the label width");
        var start = Read("#7.1", "#90.4", 150, "Home");
        var next = Read("#7.1", "#90.4", 120, "Home");
        var watch = new Watch();
        watch.TogglePin();
        Check(!watch.Pinned, "cannot pin an empty selection");
        watch.Observe(start);
        Check(watch.LastChange == null, "first sample");
        watch.TogglePin();
        Check(watch.Pinned, "pin selected resident");
        watch.Observe(next);
        Check(watch.Pinned, "pin survives a new sample of the same resident");
        Check(watch.LastBalance == "Day 1   Balance -30", "difference without attributing a sale");
        next = Read("#7.1", "#90.4", 120, "Home");
        next.Location = "Renamed home";
        next.Workplace = "Renamed office";
        watch.Observe(next);
        Check(watch.LastChange == null, "rename cannot imply a trip or a job change");
        var moved = Read("#7.1", "#90.4", 144, "Vehicle");
        watch.Observe(moved);
        Check(watch.LastChange == "Day 1   Previously at Renamed home", "departure");
        Check(watch.LastBalance == "Day 1   Balance +24", "balance and trip may change together");
        watch.Observe(Read("#7.1", "#90.4", 120, "Work"));
        Check(watch.LastChange == "Day 1   Previously at Vehicle", "arrival");
        var job = Read("#7.1", "#90.4", 120, "Work");
        job.EmployerId = "#81.1";
        watch.Observe(job);
        Check(watch.LastChange.Contains("Work or school"), "new employer in the same building");
        watch.Observe(Read("#7.1", "#91.2", 600, "Work"));
        Check(watch.LastBalance == null, "drop previous household balance on family change");
        Check(watch.LastChange.Contains("Household reference changed"), "household boundary");
        watch.Observe(Read("#7.2", "#91.2", 200, "Work"));
        Check(watch.LastChange == null, "reused index, different entity version");
        Check(!watch.Pinned, "pin cannot transfer to a recycled entity");
        watch.Observe(Read("#7.2", "#91.2", 0, "Work"));
        watch.Observe(Read("#7.2", "#91.2", null, "Work"));
        Check(watch.LastBalance == null, "stale balance hidden on missing data");
        Check(Observation.BalanceChange(start, Read("#7.1", "#90.4", null, "Home")) == null,
            "missing balance is not spending");
        Check(Observation.BalanceChange(start, Read("#7.1", "#19.3", 0, "Home")) == null,
            "different household");
        Check(Observation.BalanceChange(Read("A", "H", int.MinValue, "X"),
            Read("A", "H", int.MaxValue, "X")) == "Balance +4,294,967,295", "wide subtraction");
        watch.TogglePin();
        watch.TogglePin();
        Check(!watch.Pinned, "release pin");
        watch.TogglePin();
        watch.Clear();
        Check(!watch.Pinned && watch.LastBalance == null, "clear session-only information");
        Check(watch.Latest == null && watch.LastChange == null, "clear at city transition");
        watch.Observe(Read("#3.1", "#90.4", 1, "Vehicle"));
        var gap = Read("#3.1", "#90.4", 1, "Unknown");
        gap.LocationId = null;
        watch.Observe(gap);
        Check(watch.Pinned == false && watch.LastChange.Contains("Location unavailable"), "location gap");
        watch.Observe(Read("#3.1", "#90.4", 1, "On map"));
        Check(watch.LastChange.Contains("reacquired after gap"), "do not invent transition through a gap");
        Console.WriteLine("Passed {0} observation checks.", tested);
    }
}
