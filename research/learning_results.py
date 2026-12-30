"""Report every run, cycle and policy from the independent learning replay."""
from collections import defaultdict
from math import ceil
from statistics import median

import verify_learning as check


def summary(days):
    """The physical outlets keep distinct books even under one price setter."""
    def total(field):
        return sum(int(d[s + "_" + field]) for d in days for s in "ns")

    sales = [sum(int(d[s + "_sold"]) for d in days) for s in "ns"]
    meals, revenue = sum(sales), total("revenue")
    price = f"{revenue / meals:.2f}" if meals else "-"
    concentration = f"{10000 * sum(x*x for x in sales) / meals**2:.1f}" if meals else "-"
    homes = [sum(int(d[f"h{h}"].split("/")[4]) for d in days) for h in range(4)]
    wallets = [int(days[-1][f"h{h}"].split("/")[5]) for h in range(4)]
    starts = [sum(int(d[s+"_open"]) + int(d[s+"_in"]) > 0 for s in "ns") for d in days]
    return (meals, sum(n > 0 for n in starts), 16 - sum(starts), price, revenue, revenue - 3*meals,
            *sales, concentration, total("order"), total("in"), *homes, *wallets)


def main():
    choices = check.read("learning-choices.csv", check.CHOICES)
    records = check.read("learning-days.csv", check.DAYS)
    calls = check.replay(choices, records)
    ms = sorted(int(c["ms"]) for c in calls)
    print("Calls", len(calls), "reused", len(choices)-len(calls),
          "median and p95 in ms", median(ms), ms[ceil(.95 * len(ms))-1])
    for field in ("input", "output"):
        counts = [int(c[field]) for c in calls]
        print(field, sum(counts) if min(counts) >= 0 else "unknown", "max", max(counts))
    groups = defaultdict(list)
    for row in records:
        groups[(row["run"], row["cycle"], row["policy"])].append(row)
    print("run cycle policy meals days_available empty_starts paid revenue margin north south HHI "
          "ordered received meals_1..4 cash_1..4")
    for key, days in groups.items():
        print(*key, *summary(days))
    for i in range(1, 7):
        def meals(cycle, policy):
            return summary(groups[(str(i), str(cycle), policy)])[0]

        gain = [meals(c, "memory") - meals(c, "reset") for c in range(1, 5)]
        difference = meals(3, "par2") - meals(3, "joint")
        print("Run", i, "Memory minus Fresh", gain, "C3 Fill 2 minus Shared", difference)


if __name__ == "__main__":
    main()
