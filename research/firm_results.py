"""Reproduce the descriptive tables for the two-shop pilot from validated rows."""
from collections import Counter
from math import ceil
from statistics import median

import verify_firms as check


def totals(days, start, stop):
    selected = days[start-1:stop]
    def total(field):
        return sum(int(row[f"{shop}_{field}"]) for row in selected for shop in "ns")

    sales, revenue = total("sold"), total("revenue")
    orders = sum(int(days[d-2][s+"_order"]) for d in range(max(start, 2), stop+1) for s in "ns")
    homes = [[row["h"+str(h)].split("/") for row in selected] for h in range(4)]
    retries = Counter(r[1] for home in homes for r in home)
    meals = [sum(int(r[4]) for r in home) for home in homes]
    paid = f"{revenue/sales:.2f}" if sales else "unavailable"
    posted = total("price") / (2*len(selected))
    print(f"  days {start}-{stop} delivered/requested {total('in')}/{orders}, "
          f"posted {posted:g}, paid {paid}, revenue {revenue}, gross margin {revenue-3*sales}, "
          f"meals {sales} {meals}, switches {retries['north']+retries['south']}")


def forecast(days):
    # All first choices are counted before any sales clear. The target
    # is conditional on both availability and the posted prices that day.
    def category(x):
        return min(3, max(1, int(x)))

    for key in ("forecast", "wanted"):
        errors = [abs(category(a[s+"_"+key]) - category(b[s+"_wanted"]))
                  for a, b in zip(days, days[1:]) for s in "ns"]
        name = "model" if key == "forecast" else "persistence"
        print(f"  {name} {errors.count(0)}/{len(errors)} exact, total absolute error {sum(errors)}")


def usage(rows, name):
    ms = sorted(int(r["ms"]) for r in rows)
    inputs = [int(r["input"]) for r in rows]
    print(name, len(rows), "calls, median/p95 ms", median(ms), ms[ceil(.95*len(ms))-1],
          "input tokens", sum(inputs) if min(inputs) >= 0 else "unknown")
    print("  choices", dict(Counter(r["pick"] for r in rows)))


if __name__ == "__main__":
    days = check.read("firm-days.csv", check.DAYS)
    choices = check.read("firm-choices.csv", check.CHOICES)
    probes = check.read("firm-probes.csv", check.PROBES)
    calls = check.replay(choices, days)
    check.check_probes(probes)
    usage(calls, "Markets")
    usage(probes, "Synthetic prices")
    for i, name in enumerate(("A", "B", "C", "Repeat A"), 1):
        for arm in ("base", "shock"):
            rows = [r for r in days if int(r["batch"]) == i and r["arm"] == arm]
            print(name, arm)
            for lo, hi in ((1, 3), (4, 5), (6, 8), (1, 8)):
                totals(rows, lo, hi)
            forecast(rows)
