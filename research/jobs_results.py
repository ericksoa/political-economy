"""Summarize only verified employment records, preserving each original home."""
from collections import Counter, defaultdict
from math import ceil
from statistics import median

import verify_jobs as audit


def group(records):
    out = defaultdict(list)
    for r in records:
        if int(r["term"]):
            out[int(r["run"]), r["path"], int(r["term"])].append(r)
    return out


def load():
    records = {k: audit.read("jobs-" + k + ".csv", schema) for k, schema in audit.FILES.items()}
    calls = audit.replay(**records)
    by_key = {k: group(rows) for k, rows in records.items()}
    terms = {}
    for key, days in by_key["days"].items():
        run, path, term = key
        homes = by_key["workers"][key]
        shops = by_key["firms"][key]
        talks = by_key["talks"][key]
        prev = terms.get((run, path, term - 1))
        pay = sum(int(w["wage"]) for w in homes)
        transfers = sum(int(s["payroll"]) for s in shops)
        audit.require(transfers == pay == sum(int(t["wage"]) for t in talks), "unmatched contracts")
        receipts = [[day[f"h{i}"].split("/") for day in days] for i in range(4)]
        def totals(index):
            return tuple(sum(int(r[index]) for r in home) for home in receipts)
        meals, aid, loans = totals(4), totals(6), totals(8)
        revenue = sum(int(d[s+"_revenue"]) for d in days for s in "ns")
        cost = sum(int(d[s+"_in"]) * 3 for d in days for s in "ns")
        investment = sum(int(s["capex"]) for s in shops)
        closing = sum(int(days[-1][s+"_cash"]) for s in "ns")
        before = prev["tills"] if prev else 288
        audit.require(closing == before + revenue - cost - investment - pay, "shop flow mismatch")
        audit.require(revenue == sum(totals(3)) + sum(aid), "retail flow mismatch")
        debt = [int(row[-1][9]) for row in receipts]
        audit.require(all(int(w["repay"]) + int(w["loss"]) == (prev["debt"][i] if prev else 0)
                          for i, w in enumerate(homes)), "debt not resolved")
        terms[key] = dict(policy=days[0]["policy"], staff=sum(int(s["staff"]) for s in shops),
                          slots=sum(int(s["slots"]) for s in shops), pay=pay, meals=meals,
                          tax=sum(int(w["tax"]) for w in homes), aid=sum(aid),
                          credit=sum(loans)//8, loss=sum(int(w["loss"]) for w in homes),
                          defaults=sum(int(w["loss"]) > 0 for w in homes),
                          cuts=sum(int(w["cut"]) for w in homes), capex=investment,
                          machines=sum(int(s["machine"]) for s in shops),
                          capacity=sum(int(s["capacity"]) for s in shops), delivered=cost//3,
                          revenue=revenue, tills=closing, debt=debt, bank=int(days[-1]["bank"]),
                          workers=homes, talks=talks)
    return terms, calls, records


def compare(terms, run, path):
    rows = [terms[run, path, term] for term in (2, 3, 4)]
    sums = {key: sum(row[key] for row in rows)
            for key in ("staff", "slots", "pay", "credit", "defaults", "loss", "cuts", "capex",
                        "delivered", "revenue", "tax", "aid")}
    sums["meals"] = sum(sum(row["meals"]) for row in rows)
    sums["by_home"] = tuple(map(sum, zip(*(row["meals"] for row in rows))))
    return sums


def diagnostics(terms, calls, records):
    # Count the common opening once for behavior, once per branch for balances.
    distinct = [v for (_, path, t), v in terms.items() if t > 1 or path == "jobs"]
    print("Distinct market terms", len(distinct), "jobs, pay, cuts, defaults, loss, loans",
          [sum(d[k] for d in distinct) for k in ("staff", "pay", "cuts", "defaults", "loss", "credit")])
    print("Winners", Counter(d["policy"] for d in distinct),
          "votes", Counter(r["pick"] for r in calls if r["stage"] in ("prior", "after")))
    print("Staff menus", Counter(len(r["menu"].split("/")) for r in calls if r["stage"] == "staff"))
    print("Recoveries on default", Counter("partial" if int(w["repay"]) else "zero"
          for d in distinct for w in d["workers"] if int(w["loss"])))
    claims = sum(d["credit"] for d in terms.values()) * 9
    repaid = sum(int(w["repay"]) for d in terms.values() for w in d["workers"])
    losses = sum(d["loss"] for d in terms.values())
    due = sum(sum(row["debt"]) for (_, _, t), row in terms.items() if t == 4)
    audit.require(claims == repaid + losses + due, "unexplained credit")
    print("Full ledgers: claims, repayments, losses, due", claims, repaid, losses, due)
    for path in audit.PATHS:
        days = [r for r in records["days"] if r["run"] == "1" and r["path"] == path and r["term"] != "1"]
        last = days[-1]
        print("A", path, "posted prices", Counter(int(r[s+"_price"]) for r in days for s in "ns"),
              "closing warehouse stock/cash", last["warehouse"], last["wholesale"],
              "shop stock", int(last["n_stock"]) + int(last["s_stock"]))
    for name, rows in records.items():
        def extract(field, value, exclude):
            return [tuple(x for k, x in r.items() if k not in exclude) for r in rows if r[field] == value]
        repeat = extract("run", "1", {"run", "ms"}) == extract("run", "6", {"run", "ms"})
        print(name, "A matches repeat", repeat)
        if name != "choices":  # Buying by rule omits the investment question.
            skip = {"path", "call"}
            print(name, "Optional matches Forced", extract("path", "invest", skip) == extract("path", "forced", skip))


if __name__ == "__main__":
    terms, calls, records = load()
    ms = sorted(int(r["ms"]) for r in calls)
    print("Calls", len(ms), "reused", len(records["choices"])-len(ms),
          "median and p95 ms", median(ms), ms[ceil(.95*len(ms))-1])
    for k in ("input", "output"):
        usage = [int(r[k]) for r in calls]
        print(k, sum(usage) if min(usage) >= 0 else "unknown", "max", max(usage))
    print("Unique decisions by stage", Counter(c["stage"] for c in calls))
    for stage in ("staff", "machine", "offer", "reply", "response", "final"):
        print(stage, Counter(c["pick"] for c in calls if c["stage"] == stage))
    for run in range(1, 7):
        for path in audit.PATHS:
            for t in range(1, 5):
                row = terms[run, path, t]
                print(run, path, t, row["policy"], "staff", row["staff"], "pay", row["pay"],
                      "cuts", row["cuts"], "meals", *row["meals"], "loss", row["loss"],
                      "equipment", row["machines"], "deliveries", row["delivered"])
            print("After opening", run, path, compare(terms, run, path))
        full, hiring = (compare(terms, run, p) for p in ("full", "jobs"))
        print("Difference", run, "Max slots minus Hiring", full["meals"] - hiring["meals"])
    diagnostics(terms, calls, records)
