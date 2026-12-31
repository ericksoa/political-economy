"""Report contracted rates, deliveries, retail outcomes and survival from verified records."""
import argparse
from collections import Counter
from math import ceil
from statistics import median

import verify_margins
import verify_wholesale as audit


SETTINGS = ("A", "B", "C", "Queue", "Labels", "Repeat A")


def load(pilot=False):
    prefix = "wholesale-pilot/" if pilot else ""
    data = {k: audit.read(f"{prefix}wholesale-{k}.csv", header) for k, header in audit.FILES.items()}
    return data, audit.replay(**data)


def term(data, run, path, t):
    def rows(name):
        return [r for r in data[name] if (r["run"], r["path"], r["term"]) == (str(run), path, str(t))]
    flow, = rows("flows")
    out = {k: int(v) for k, v in flow.items() if k not in ("run", "path")}
    days, workers, shops, contracts = rows("days"), rows("workers"), rows("firms"), rows("contracts")
    last = days[-1]
    homes = [[d[f"h{i}"].split("/") for d in days] for i in range(4)]

    def totals(field):
        return tuple(sum(int(a[field]) for a in receipts) for receipts in homes)

    out.update(meals=totals(4), spent=totals(3), aid=sum(totals(6)), borrowed=sum(totals(8)),
               cash=tuple(int(a[-1][5]) for a in homes), debt=tuple(int(a[-1][9]) for a in homes),
               repaid=sum(int(w["repay"]) for w in workers), loss=sum(int(w["loss"]) for w in workers),
               defaults=sum(int(w["loss"]) > 0 for w in workers), jobs=tuple(w["employer"] for w in workers),
               wages=tuple(int(w["wage"]) for w in workers), cuts=sum(int(w["cut"]) for w in workers),
               retail=sum(int(s["payroll"]) for s in shops), retail_jobs=sum(int(s["staff"]) for s in shops),
               policy=last["policy"], bank=int(last["bank"]), stock=int(last["warehouse"]),
               shelves=int(last["n_stock"]) + int(last["s_stock"]), contracts=contracts)
    out["sold"] = sum(out["meals"])
    out["revenue"] = sum(int(d[f"{s}_revenue"]) for d in days for s in "ns")
    out["quotes"] = sum(int(d[f"{s}_price"]) for d in days for s in "ns")
    out["empty"] = sum(d[f"{s}_stock"] == "0" for d in days for s in "ns")
    out["no_sales"] = sum(d["n_sold"] == d["s_sold"] == "0" for d in days)
    out["retail_days"] = 2 * len(days)
    out["requested"] = sum(int(c["requested"]) for c in contracts)
    out["delivered"] = sum(int(c["delivered"]) for c in contracts)
    out["opening_refill"] = sum(int(days[0][f"{s}_in"]) for s in "ns")
    out["opening_paid"] = sum(int(days[0][f"{s}_in"]) * int(c["rate"]) for s, c in zip("ns", contracts))
    out["later_delivered"] = out["delivered"] - out["opening_refill"]
    out["later_paid"] = out["receipts"] - out["opening_paid"]
    out["later_requested"] = sum(int(d[f"{s}_order"]) for d in days for s in "ns")
    out["opening_requested"] = out["requested"] - out["later_requested"]
    audit.require(0 <= out["opening_refill"] <= out["opening_requested"] and
                  0 <= out["later_delivered"] <= out["later_requested"], "orders do not cover deliveries")
    out["agreed"] = sum(int(c["rate"]) > 0 for c in contracts)
    out["active"] = sum(int(c["delivered"]) > 0 for c in contracts)
    out["materials"] = out["hires"] * out["price"]
    out["cash_change"] = out["closing"] - out["opening"] - out["free_revenue"]
    audit.require(out["receipts"] == sum(int(c["paid"]) for c in contracts) ==
                  out["local_revenue"] + out["free_revenue"] and
                  out["delivered"] == out["local_sold"] + out["free_sold"], "unexplained shipment")
    audit.require(out["revenue"] == sum(out["spent"]) + out["aid"] and
                  sum(out["wages"]) == out["payroll"] + out["retail"], "retail or wage discrepancy")
    return out


def after_opening(terms):
    """Pool payments and quantities before dividing. No trades means no measured price."""
    rows = terms[1:]
    out = {k: sum(r[k] for r in rows) for k in (
        "slots", "hires", "inputs", "output", "payroll", "materials", "fee", "receipts", "free_sold",
        "local_sold", "local_revenue", "free_revenue", "cogs2", "margin2", "cash_change",
        "retail", "retail_jobs", "cuts", "defaults", "loss", "aid", "borrowed", "repaid", "requested",
        "delivered", "opening_requested", "opening_refill", "opening_paid", "later_requested", "later_delivered",
        "later_paid", "agreed", "active", "sold", "revenue", "quotes", "empty", "no_sales", "retail_days")}
    for key in ("meals", "spent", "wages"):
        out[key] = tuple(map(sum, zip(*(r[key] for r in rows))))
    for key in ("closing", "stock2", "stock", "shelves", "supplier", "failed", "bank", "cash", "debt"):
        out[key] = rows[-1][key]
    out["first_failure"] = next((r["term"] for r in rows if r["failed"]), None)
    out["meals_by_term"] = tuple(r["sold"] for r in rows)
    audit.require(out["margin2"] - out["stock2"] == 2 * out["cash_change"] and
                  out["supplier"] == out["materials"] + out["fee"], "production cash mismatch")
    audit.require(sum(terms[0]["debt"]) + 9 * (out["borrowed"] // 8) ==
                  out["repaid"] + out["loss"] + sum(out["debt"]), "missing bank claim")
    return out


def prices(row):
    def mean(amount, count):
        return f"{row[amount] / row[count]:.2f}" if row[count] else "n/a"
    return mean("receipts", "delivered"), mean("quotes", "retail_days"), mean("revenue", "sold")


def compare(data):
    old = {k: audit.read(f"margins-{k}.csv", schema) for k, schema in verify_margins.FILES.items()}
    verify_margins.replay(**old)
    for name, rows in data.items():
        def select(records, key, value, omit):
            return [tuple(v for k, v in r.items() if k not in omit) for r in records if r[key] == value]
        repeat = select(rows, "run", "1", {"run", "ms"}) == select(rows, "run", "6", {"run", "ms"})
        print(name, "repeat matches", repeat)
        if name not in old:
            continue
        omitted = {"path", "call", "ms", "free_revenue", "local_revenue"}
        for new_path, old_path in (("fixed", "plan"), ("cost", "dear")):
            match = select(rows, "path", new_path, omitted) == select(old[name], "path", old_path, omitted)
            print(name, new_path, "matches", old_path, match)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="show each term and the household and contract records")
    parser.add_argument("--pilot", action="store_true", help="read the pre-amendment series")
    args = parser.parse_args()
    data, calls = load(args.pilot)
    compare(data)
    ms = sorted(int(r["ms"]) for r in calls)
    print("Market calls, reuses, median and p95 ms", len(ms), len(data["choices"])-len(ms), median(ms), ms[ceil(.95*len(ms))-1])
    for field in ("input", "output"):
        tokens = [int(r[field]) for r in calls]
        print(field, sum(tokens) if min(tokens) >= 0 else "unknown", "max", max(tokens))
    for stage in ("quote", "bid", "answer", "staff", "plan", "dock", "prior", "after"):
        print(stage, Counter(r["pick"] for r in calls if r["stage"] == stage))
    print("Election winners", Counter(d["policy"] for d in data["days"] if d["day"] == "8" and
                                    (int(d["term"]) > 1 or d["term"] == "1" and d["path"] == "fixed")))
    print("Meals in terms 2-4")
    print("Setting       Fixed   Quote    Talk    Cost    List    Deal   Talk-Fixed  Deal-Cost")
    for run, label in enumerate(SETTINGS, 1):
        by_path = {}
        for path in audit.PATHS:
            terms = [term(data, run, path, n) for n in range(1, 5)]
            total = after_opening(terms)
            by_path[path] = total["sold"]
            if args.detail:
                print(label, path, total)
                for r in [*terms[1:], total]:
                    print("Term", r.get("term", "2-4"), "delivered", r["delivered"], "meals", r["sold"],
                          "wholesale / posted retail / paid retail", *prices(r))
                    for c in r.get("contracts", []):
                        print(c["shop"], c["quote"], c["bid"], c["answer"], c["rate"],
                              c["requested"], c["delivered"], c["paid"])
        row = "".join(f"{by_path[p]:8d}" for p in audit.PATHS)
        print(f"{label:11}{row}{by_path['talk']-by_path['fixed']:+13d}{by_path['deal']-by_path['cost']:+11d}")


if __name__ == "__main__":
    main()
