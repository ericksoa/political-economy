"""Summarize verified warehouse branches. Separate household earnings, warehouse receipts and input costs."""
import argparse
from collections import Counter
from math import ceil
from statistics import median

import verify_jobs
import verify_warehouse as audit


def load():
    data = {name: audit.read(f"warehouse-{name}.csv", header) for name, header in audit.FILES.items()}
    return data, audit.replay(**data)


def term(data, run, path, t):
    def rows(name):
        return [x for x in data[name] if x["run"] == str(run) and x["term"] == str(t) and x["path"] == path]

    flow, = rows("flows")
    days, workers, firms = rows("days"), rows("workers"), rows("firms")
    last = days[-1]
    meals, spent, cash, debt, dividend = [], [], [], [], []
    for i, w in enumerate(workers):
        records = [list(map(int, d[f"h{i}"].split("/")[3:7])) for d in days]
        meals.append(sum(r[1] for r in records))
        spent.append(sum(r[0] for r in records))
        cash.append(records[-1][2])
        debt.append(int(last[f"h{i}"].split("/")[-1]))
        dividend.append(int(flow[f"d{i}"]))
        draws = sum(int(d[f"h{i}"].split("/")[8]) for d in days)
        change = int(w["wage"]) + dividend[i] + draws - int(w["repay"]) - int(w["tax"]) - spent[i]
        audit.require(int(w["opening"]) + change == cash[i], "household transfer mismatch")

    cuts = [w["cut"] == "1" for w in workers]
    dock = [w["employer"] == "dock" for w in workers]
    sales = sum(int(d[f"{s}_revenue"]) for s in "ns" for d in days)
    aid = sum(int(d[f"h{i}"].split("/")[6]) for i in range(4) for d in days)
    retail = sum(int(s["payroll"]) for s in firms)
    audit.require(sales == sum(spent) + aid and retail + int(flow["payroll"]) ==
                  sum(int(w["wage"]) for w in workers), "retail or wage discrepancy")
    return dict(policy=last["policy"], jobs=tuple(w["employer"] for w in workers),
                wages=tuple(int(w["wage"]) for w in workers), div=tuple(dividend), meals=tuple(meals),
                spent=tuple(spent), cash=tuple(cash), debt=tuple(debt), cuts=sum(cuts),
                reemployed=sum(a and b for a, b in zip(cuts, dock)),
                retail_jobs=sum(int(s["staff"]) for s in firms), retail=retail,
                loss=sum(int(w["loss"]) for w in workers),
                defaults=sum(int(w["loss"]) > 0 for w in workers), aid=aid,
                bank=int(last["bank"]), stock=int(last["warehouse"]) + int(last["n_stock"]) + int(last["s_stock"]),
                **{k: int(flow[k]) for k in ("opening", "receipts", "outside", "slots", "hires", "inputs",
                                            "output", "payroll", "supplier", "dividends", "closing")})


def after_opening(terms):
    """The primary comparison excludes the shared first term."""
    rows = terms[1:]
    out = {k: sum(x[k] for x in rows) for k in ("retail_jobs", "retail", "cuts", "reemployed", "receipts",
           "outside", "slots", "hires", "inputs", "output", "payroll", "dividends", "defaults", "loss", "aid")}
    for k in ("meals", "spent", "div", "wages"):
        out[k] = tuple(map(sum, zip(*(r[k] for r in rows))))
    for k in ("cash", "debt", "bank", "stock", "supplier"):
        out[k] = rows[-1][k]
    out["dock_cash"] = rows[-1]["closing"]
    out["cash_outside_dock_and_supplier"] = 376 - out["dock_cash"] - out["supplier"]
    out["meals_by_term"] = tuple(sum(r["meals"]) for r in rows)
    return out


def compare(data):
    # Ignore call numbering in the earlier experiment. Its branches had different lengths.
    old = {k: audit.read(f"jobs-{k}.csv", schema) for k, schema in verify_jobs.FILES.items()}
    verify_jobs.replay(**old)
    for name, rows in data.items():
        def select(source, key, label, omit):
            return [tuple(v for k, v in r.items() if k not in omit) for r in source if r[key] == label]
        repeat = select(rows, "run", "1", {"run", "ms"}) == select(rows, "run", "6", {"run", "ms"})
        print(name, "A matches repeat", repeat)
        # Check whether cutting the outside shipment actually changes
        # deliveries, trading, or decisions once the supply fields are removed.
        omit = {"path", "ms", "call", "outside", "warehouse"}
        print(name, "Limited matches Retain except supply",
              select(rows, "path", "limited", omit) == select(rows, "path", "retain", omit))
        if name in old:
            omit = {"path", "ms", "call"}
            print(name, "Retain matches historical Hiring",
                  select(rows, "path", "retain", omit) == select(old[name], "path", "jobs", omit))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="also print full balances and household breakdowns")
    args = parser.parse_args()
    data, calls = load()
    compare(data)
    ms = sorted(int(c["ms"]) for c in calls)
    print("Fresh, reused, median, p95", len(ms), len(data["choices"]) - len(ms), median(ms), ms[ceil(len(ms)*.95)-1])
    for field in ("input", "output"):
        tokens = [int(r[field]) for r in calls]
        print(field, sum(tokens) if min(tokens) >= 0 else "unknown", "max", max(tokens))
    for stage in ("staff", "dock", "prior", "after"):
        print(stage, Counter(r["pick"] for r in calls if r["stage"] == stage))
    print("Term winners", Counter(d["policy"] for d in data["days"] if d["day"] == "8" and
                                   (int(d["term"]) > 1 or d["term"] == "1" and d["path"] == "retain")))
    print("Limited empty dock after opening", [(r["run"], r["term"], r["day"]) for r in data["days"]
          if r["path"] == "limited" and int(r["term"]) > 1 and r["warehouse"] == "0"])
    print("\nMeals after the common first term")
    print("Setting   Retain Limited    Work   Owner  Shared    Work-Retain    Work-Limited   Shared-Owner")
    for run, setting in enumerate(("A", "B", "C", "Queue", "Labels", "Repeat A"), 1):
        by_path = {}
        for path in audit.PATHS:
            terms = [term(data, run, path, t) for t in range(1, 5)]
            summary = after_opening(terms)
            if args.detail:
                print(setting, path, summary)
            by_path[path] = sum(summary["meals"])
        values = "".join(f"{by_path[p]:8d}" for p in audit.PATHS)
        print(f"{setting:8}{values}{by_path['work']-by_path['retain']:+15d}"
              f"{by_path['work']-by_path['limited']:+16d}{by_path['shared']-by_path['owner']:+15d}")


if __name__ == "__main__":
    main()
