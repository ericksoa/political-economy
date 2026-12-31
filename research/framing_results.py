"""Separate the first matched household offer from later choices and market feedback."""
import argparse
from collections import Counter, defaultdict
from math import ceil
from statistics import median

import debt_results as debt
import verify_framing as audit
from wholesale_results import SETTINGS


PATHS = audit.PATHS
load = audit.load
observations = audit.observations


def market(data, run, path, events=None):
    """24-day economic totals plus the 23 days exposed to the loan descriptions."""
    run = int(run)
    if events is None:
        events = observations(data)
    turns = [e for e in events if e["run"] == run and e["path"] == path]
    m = debt.market(data, run, path)
    offers = [e for e in turns if e["offered"]]
    m.update(access=debt.access(turns),
             immediate=debt.access([e for e in turns if e["term"] == 2]),
             later=debt.access([e for e in turns if e["term"] > 2]),
             first_offer=offers[0] if offers else None,
             offers_by_home=tuple(sum(e["home"] == h for e in offers) for h in range(4)),
             draws_by_home=tuple(sum(e["home"] == h and e["principal"] > 0 for e in offers) for h in range(4)))
    day1 = next(d for d in data["days"] if d["run"] == str(run) and d["path"] == path
                and d["term"] == "2" and d["day"] == "1")
    common = sum(int(day1[f"h{h}"].split("/")[4]) for h in range(4))
    audit.require(len(turns) == 92 and m["access"]["meals"] + common == m["sold"]
                  and m["access"]["draw"] == m["credit"]["draws"] == sum(m["draws_by_home"])
                  and m["access"]["offers"] == len(offers)
                  and m["credit"]["principal"] == 8 * m["credit"]["draws"]
                  and m["credit"]["fee"] == m["credit"]["draws"], "wrong exposure or loan totals")
    return m


def evaluate(data, events=None, *, paths=PATHS, market_fn=market):
    """Index once so each branch reads only its own receipts."""
    if events is None:
        events = observations(data)
    tables, turns = defaultdict(lambda: defaultdict(list)), defaultdict(list)
    for name in audit.FILES:
        for row in data[name]:
            tables[int(row["run"]), row["path"]][name].append(row)
    for e in events:
        turns[e["run"], e["path"]].append(e)
    return {label: {p: market_fn(tables[run, p], run, p, turns[run, p]) for p in paths}
            for run, label in enumerate(SETTINGS, 1)}


def first_comparison(markets, checks, before="classic", after="current"):
    """One comparison per setting. Later loans can arise from different market histories."""
    outcomes = Counter()
    for run, label in enumerate(SETTINGS[:5], 1):
        pair = (before, after)
        if any((run, p) in checks["no_offer"] for p in pair):
            outcomes["no offer"] += 1
        elif (checks["common_opening"] or any((run, p) in checks["pre_offer"] for p in pair)
              or any(n == run and path in pair for n, path, _ in checks["unsigned"])):
            outcomes["unmatched"] += 1
        else:
            a, b = (markets[label][p]["first_offer"]["reply"] for p in pair)
            if a == b:
                outcomes["same wait" if a == "wait" else "same store"] += 1
            else:
                outcomes["wait to draw" if a == "wait" else "draw to wait" if b == "wait" else "store switch"] += 1
    return outcomes


def detail(label, path, m):
    print(label, path, "first offer", m["first_offer"])
    print("  Homes 1-4 offers", m["offers_by_home"], "draws", m["draws_by_home"],
          "meals", m["meals"], "work terms", m["paid_terms"], "wages", m["wages"],
          "spent", m["spent"], "cash", m["cash"], "owed", m["debt"])
    print("  Term 2 days 2-8", dict(m["immediate"]), "terms 3-4", dict(m["later"]))
    print("  Loans issued after the switch", dict(m["credit"]))
    for t in m["periods"]:
        print("  Term", t["term"], "jobs", t["jobs"], "wages", t["wages"], "meals", t["meals"],
              "spent", t["spent"], "debts", t["debt"], "bank", t["bank"], "vote", t["votes"],
              "output", t["output"], "delivered", t["delivered"])


def timing(data, calls):
    for run in (None, "1"):
        fresh = [r for r in calls if run is None or r["run"] == run]
        uses = sum(run is None or r["run"] == run for r in data["choices"])
        ms = sorted(int(r["ms"]) for r in fresh)
        usage = [[int(r[k]) for r in fresh] for k in ("input", "output")]
        print(run or "All", "fresh/shared", len(ms), uses - len(ms), "median/p95 ms", median(ms),
              ms[ceil(.95 * len(ms))-1], "input/output", *(sum(v) if min(v) >= 0 else "unknown" for v in usage))


def report(data, calls, verbose=False):
    events = observations(data)
    checks = audit.alignment(data, events)
    markets = evaluate(data, events)
    print("Alignment flags", checks)
    timing(data, calls)
    print("Meals include term 2 day 1. Only subsequent offers and draws count.")
    print("Setting Path | first reply | offers draws declines | meals T2 T3 T4 total | work terms wages debt")
    for label, paths in markets.items():
        for p, m in paths.items():
            first = m["first_offer"]
            print(label, p, "|", first["reply"] if first else "-", "|",
                  *(m["access"][k] for k in ("offers", "draw", "decline")), "|",
                  *m["meals_by_term"], m["sold"], "|", sum(m["paid_terms"]), sum(m["wages"]), sum(m["debt"]))
            if verbose:
                detail(label, p, m)
        print(label, "Current minus Classic, meals and draws",
              paths["current"]["sold"] - paths["classic"]["sold"],
              paths["current"]["access"]["draw"] - paths["classic"]["access"]["draw"])
    print("First-offer comparisons and totals across five settings, excluding Repeat A")
    for p in PATHS:
        if p != "classic":
            print("Classic to", p, dict(first_comparison(markets, checks, "classic", p)))
        results, claims, access = debt.totals(markets, p)
        print(p, dict(results), dict(claims), dict(access))
    print("Whole-market offer counts include renewed opportunities after a refusal. They are not matched trials.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="include household outcomes and term ledgers")
    args = parser.parse_args()
    report(*load(), args.detail)
