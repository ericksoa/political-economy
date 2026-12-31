"""Compute the predeclared four-term comparisons only after rebuilding all accounts."""
from collections import Counter, defaultdict
from itertools import combinations
from math import ceil
from statistics import mean, median

import verify_wealth as check


PATHS = check.ELECTED + check.BALLOT


def band(value):
    return "debt" if value < 0 else "limited" if value < 8 else "covered"


def summarize(rows, previous):
    final = rows[-1]
    homes = []
    for h in check.HOMES:
        daily = [r[f"h{h}"].split("/") for r in rows]
        spend, meals, aid, borrowed = (sum(int(r[k]) for r in daily) for k in (3, 4, 6, 8))
        cash, debt = int(daily[-1][5]), int(daily[-1][9])
        tax = 0 if final["policy"] == "none" else check.LEVY[h]
        prior = previous["homes"][h] if previous else {"cash": 0, "debt": 0}
        repaid = prior["debt"]
        opening = check.OPENING[h] + prior["cash"] - repaid
        check.require(opening + borrowed == cash + tax + spend, "wallet handoff")
        homes.append(dict(opening=opening, cash=cash, debt=debt, net=cash-debt, band=band(cash-debt),
                          meals=meals, spent=spend, tax=tax, aid=aid, borrowed=borrowed, repaid=repaid))
    wealth = [h["net"] for h in homes]
    for h in homes:
        h["rank"] = 1 + sum(value > h["net"] for value in wealth)
    totals = {k: sum(h[k] for h in homes) for k in ("meals", "spent", "tax", "aid", "borrowed", "repaid", "debt")}
    bank, treasury = int(final["bank"]), int(final["treasury"])
    capital = tuple(int(final[s+"_cash"]) + 3*int(final[s+"_stock"]) for s in "ns")
    check.require(bank == (previous["bank"] if previous else 32) + totals["repaid"] - totals["borrowed"],
                  "bank handoff")
    check.require(treasury == (previous["treasury"] if previous else 0) + totals["tax"] - totals["aid"],
                  "treasury handoff")
    # All invoices, including the first-day restock, exchange goods at cost.
    # Working capital can therefore change only by realized retail margin.
    for i, s in enumerate("ns"):
        before = previous["capital"][i] if previous else 18
        margin = sum(int(d[s+"_revenue"]) - 3 * int(d[s+"_sold"]) for d in rows)
        check.require(capital[i] == before + margin, "shop balance sheet")
    return dict(homes=homes, policy=final["policy"], net=wealth, gap=max(wealth)-min(wealth),
                pair_gap=mean(abs(a-b) for a, b in combinations(wealth, 2)), capital=capital,
                treasury=treasury, bank=bank, **totals)


def load():
    choices = check.read("wealth-choices.csv", check.CHOICES)
    days = check.read("wealth-days.csv", check.DAYS)
    votes = check.read("wealth-votes.csv", check.VOTES)
    calls = check.replay(choices, days, votes)
    groups = defaultdict(list)
    for r in days:
        if int(r["term"]):
            groups[int(r["run"]), r["path"], int(r["term"])].append(r)
    result = {}
    for (run, path, term), rows in groups.items():
        previous = result[run, path, term-1] if term > 1 and path != "reset" else None
        result[run, path, term] = summarize(rows, previous)
    return result, calls, choices


def mobility(terms):
    pairs = [(a, b) for first, second in zip(terms, terms[1:])
             for a, b in zip(first["homes"], second["homes"])]
    bands = Counter((a["band"], b["band"]) for a, b in pairs)
    ranks = Counter("up" if b["rank"] < a["rank"] else "down" if b["rank"] > a["rank"] else "same"
                    for a, b in pairs)
    return dict(bands), dict(ranks)


def main():
    result, calls, choices = load()
    ms = sorted(int(r["ms"]) for r in calls)
    print("Fresh calls", len(ms), "reused", len(choices)-len(ms),
          "median and p95 ms", median(ms), ms[ceil(.95*len(ms))-1])
    for k in ("input", "output"):
        counts = [int(c[k]) for c in calls]
        print(k, sum(counts) if min(counts) >= 0 else "unknown", "max", max(counts))
    print("Fresh loan choices", Counter(c["pick"] for c in calls if c["stage"] == "loan"))
    for run in range(1, 7):
        def series(path):
            return [result[run, path, t] for t in range(1, 5)]

        for path in PATHS:
            records = series(path)
            for t, d in enumerate(records, 1):
                print(run, path, t, d["policy"], "net", d["net"], "range", d["gap"],
                      "mean absolute gap", round(d["pair_gap"], 2),
                      "meals", [h["meals"] for h in d["homes"]], "capital", d["capital"],
                      "treasury", d["treasury"], "bank", d["bank"],
                      "lent/repaid/owed", d["borrowed"], d["repaid"], d["debt"])
            print(run, path, "mobility", mobility(records))
        def change(path):
            terms = series(path)
            return terms[-1]["gap"] - terms[0]["gap"]

        def meals(path):
            return sum(t["homes"][0]["meals"] for t in series(path))

        print("Comparison", run, "extra widening", change("save") - change("reset"),
              "credit minus save home 1 meals", meals("credit") - meals("save"),
              "home 1 closing net change", series("credit")[-1]["net"][0] - series("save")[-1]["net"][0])


if __name__ == "__main__":
    main()
