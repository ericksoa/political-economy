"""Compare verified local operating results, investment, cash and household food access."""
import argparse
from collections import Counter
from math import ceil
from statistics import median

import verify_margins as audit
import verify_warehouse

SETTINGS = ("A", "B", "C", "Queue", "Labels", "Repeat A")


def load():
    records = {k: audit.read(f"margins-{k}.csv", header) for k, header in audit.FILES.items()}
    return records, audit.replay(**records)


def term(data, run, path, t):
    def rows(name):
        return [r for r in data[name] if r["run"] == str(run) and r["path"] == path and r["term"] == str(t)]

    flow, = rows("flows")
    out = {k: int(v) for k, v in flow.items() if k not in ("run", "path")}
    days, workers, shops = rows("days"), rows("workers"), rows("firms")
    end = days[-1]
    purchases = [[d[f"h{i}"].split("/") for d in days] for i in range(4)]

    def totals(field):
        return tuple(sum(int(r[field]) for r in home) for home in purchases)

    out.update(jobs=tuple(w["employer"] for w in workers), wages=tuple(int(w["wage"]) for w in workers),
               cuts=sum(int(w["cut"]) for w in workers), retail_jobs=sum(int(s["staff"]) for s in shops),
               retail=sum(int(s["payroll"]) for s in shops), meals=totals(4), spent=totals(3),
               cash=tuple(int(r[-1][5]) for r in purchases), debt=tuple(int(r[-1][9]) for r in purchases),
               borrowed=sum(totals(8)), repaid=sum(int(w["repay"]) for w in workers),
               defaults=sum(int(w["loss"]) > 0 for w in workers), loss=sum(int(w["loss"]) for w in workers),
               aid=sum(totals(6)), policy=end["policy"], bank=int(end["bank"]),
               stock=int(end["warehouse"]), shelves=int(end["n_stock"]) + int(end["s_stock"]))
    out["materials"] = out["price"] * out["hires"]
    out["cash_change"] = out["closing"] - out["opening"] - 3 * out["free_sold"]
    revenues = sum(int(d[s+"_revenue"]) for d in days for s in "ns")
    audit.require(sum(out["spent"]) + out["aid"] == revenues and
                  sum(out["wages"]) == out["payroll"] + out["retail"], "retail transfer mismatch")
    audit.require(out["cash_change"] == 3 * out["local_sold"] - out["payroll"] - out["materials"]
                  - out["fee"] - out["capex"], "cash from paid production mismatch")
    return out


def after_opening(terms):
    """Count failures once, including subsequent closed terms in the fixed horizon."""
    rows = terms[1:]
    last = rows[-1]
    out = {key: sum(r[key] for r in rows) for key in (
        "capacity", "slots", "hires", "inputs", "output", "payroll", "materials", "fee", "capex",
        "receipts", "free_sold", "local_sold", "cogs2", "margin2", "cash_change", "retail", "retail_jobs",
        "cuts", "defaults", "loss", "aid", "borrowed", "repaid")}
    for key in ("meals", "spent", "wages"):
        out[key] = tuple(map(sum, zip(*(r[key] for r in rows))))
    for key in ("closing", "stock2", "stock", "shelves", "supplier", "machine", "failed", "bank", "cash", "debt"):
        out[key] = last[key]
    out["first_failure"] = next((r["term"] for r in rows if r["failed"]), None)
    out["after_investment2"] = out["margin2"] - 2 * out["capex"]
    out["meals_by_term"] = tuple(sum(r["meals"]) for r in rows)
    audit.require(out["after_investment2"] - out["stock2"] == 2 * out["cash_change"],
                  "cash bridge does not close")
    audit.require(out["closing"] == terms[0]["closing"] + 3 * out["free_sold"] + out["cash_change"] and
                  out["supplier"] == out["materials"] + out["fee"] + out["capex"], "supplier mismatch")
    audit.require(sum(terms[0]["debt"]) + 9 * (out["borrowed"] // 8) ==
                  out["repaid"] + out["loss"] + sum(out["debt"]), "missing bank claim")
    return out


def compare(data):
    old = {k: audit.read(f"warehouse-{k}.csv", h) for k, h in verify_warehouse.FILES.items()}
    verify_warehouse.replay(**old)
    for name, rows in data.items():
        def select(records, field, value, ignore):
            return [tuple(v for k, v in r.items() if k not in ignore) for r in records if r[field] == value]
        print(name, "Repeat A matches",
              select(rows, "run", "1", {"run", "ms"}) == select(rows, "run", "6", {"run", "ms"}))
        if name not in ("lots", "flows"):
            # Term 1 is identical across paths, use the first path once per run.
            def opening(records, path):
                return select([r for r in records if r["term"] == "1"], "path", path, {"path", "ms"})
            print(name, "Warehouse opening matches", opening(rows, "auto") == opening(old[name], "retain"))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="include all six series and each home's receipts")
    args = parser.parse_args()
    data, calls = load()
    compare(data)
    ms = sorted(int(r["ms"]) for r in calls)
    print("Fresh, reused, median and p95 ms", len(ms), len(data["choices"])-len(ms), median(ms), ms[ceil(.95*len(ms))-1])
    for field in ("input", "output"):
        usage = [int(r[field]) for r in calls]
        print(field, sum(usage) if min(usage) >= 0 else "unknown", "max", max(usage))
    for stage in ("staff", "upgrade", "plan", "dock", "prior", "after"):
        print(stage, Counter(r["pick"] for r in calls if r["stage"] == stage))
    print("Election winners", Counter(d["policy"] for d in data["days"] if d["day"] == "8" and
                                      (int(d["term"]) > 1 or d["term"] == "1" and d["path"] == "auto")))
    print("Local operating result for terms 2 to 4, before equipment spending")
    print("Setting       Auto    Plan    Dear   Press   Force   Shock    Plan-Auto")
    for run, label in enumerate(SETTINGS, 1):
        results = {}
        for path in audit.PATHS:
            terms = [term(data, run, path, t) for t in range(1, 5)]
            total = after_opening(terms)
            results[path] = total["margin2"] / 2
            if args.detail:
                print(label, path, total)
                for t in terms:
                    print("Term", t["term"], t["jobs"], "pay", t["wages"], "meals", t["meals"],
                          "spent", t["spent"], "debt", t["debt"], "margin", t["margin2"]/2)
        row = "".join(f"{results[p]:8g}" for p in audit.PATHS)
        print(f"{label:10}{row}{results['plan'] - results['auto']:+13g}")


if __name__ == "__main__":
    main()
