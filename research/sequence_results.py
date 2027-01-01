"""Match complete lending decisions to receipts and cost each sequence of model calls."""
import argparse
from collections import Counter
from math import ceil
from statistics import median

import framing_results as framing
import price_results as price
import verify_sequence as audit
from verify_learning import SHOPS, expect, require
from wholesale_results import SETTINGS


PATHS = audit.PATHS
load = audit.load
observations = audit.observations


def opportunities(turns, requests, *, gates=audit.GATES):
    """Bind one funded turn to one joint call, one refusal or an uninterrupted gate/store pair."""
    loans = iter(r for r in requests if r["stage"] in ("loan", "loanGate", "loanStore") and
                 audit.active(int(r["term"]), int(r["day"])))
    out = []
    for e in turns:
        if not e["offered"]:
            continue
        dual = audit.two_stores(e)
        split = dual and e["path"] in gates
        draw = e["reply"] != "wait"
        labels = SHOPS[::-1] if e["run"] == 5 else SHOPS
        pick = labels[SHOPS.index(e["reply"])] if draw else "wait"
        keys = {k: e[k] for k in ("run", "path", "term", "day")}
        first = next(loans, None)
        expect(first, "loan request", **keys, actor=e["home"], stage="loanGate" if split else "loan",
               pick=gates[e["path"]][0 if draw else 1] if split else pick)
        chain = (first,)
        if split and draw:
            store = next(loans, None)
            expect(store, "accepted loan", **keys, actor=e["home"], stage="loanStore",
                   call=int(first["call"])+1, pick=pick)
            chain += (store,)
        paid = e[e["reply"][0]+"_price"] - e["discount"] if draw else 0
        require((e["principal"], e["due"]) == ((8, 9) if draw else (0, 0)), "choice and draw disagree")
        out.append(dict(turn=e, calls=chain, paid=paid, kind="dual" if dual else "single"))
    require(next(loans, None) is None, "unmatched lending request")
    return out


def measure(groups):
    """Sum serial service times first. Never add percentiles or impute missing token counts."""
    ms = sorted(sum(int(r["ms"]) for r in g) for g in groups)
    rows = [r for g in groups for r in g]
    usage = {}
    for field in ("input", "output"):
        counts = [int(r[field]) for r in rows]
        usage[field] = sum(counts) if all(v >= 0 for v in counts) else None
    return dict(opportunities=len(groups), calls=len(rows), ms=sum(ms), p50=median(ms) if ms else None,
                p95=ms[ceil(.95*len(ms))-1] if ms else None, **usage)


def summarize(offers, requests):
    """Keep full-market call latency distinct from loan service time per opportunity."""
    menus = {}
    costs = dict(market=measure([(r,) for r in requests]),
                 offers=measure([o["calls"] for o in offers]),
                 extra=measure([o["calls"][1:] for o in offers if len(o["calls"]) == 2]))
    for kind in ("single", "dual"):
        group = [o for o in offers if o["kind"] == kind]
        answers = Counter(o["turn"]["reply"] for o in group)
        costs[kind] = measure([o["calls"] for o in group])
        menus[kind] = Counter(offers=len(group), draws=len(group)-answers["wait"], waits=answers["wait"],
                              north=answers["north"], south=answers["south"], paid=sum(o["paid"] for o in group),
                              extra=costs[kind]["calls"]-len(group))
    require(costs["offers"]["calls"] == len(offers)+costs["extra"]["calls"] and
            not menus["single"]["extra"], "unexplained extra calls")
    return menus, costs


def market(data, run, path, events=None, *, gates=audit.GATES):
    if events is None:
        events = observations(data)
    run = int(run)
    turns = [e for e in events if e["run"] == run and e["path"] == path]
    m = price.market(data, run, path, turns)
    requests = [r for r in data["choices"] if r["run"] == str(run) and r["path"] == path and int(r["term"]) >= 2]
    offers = opportunities(turns, requests, gates=gates)
    menus, costs = summarize(offers, requests)
    dual = [o["turn"] for o in offers if o["kind"] == "dual"]
    require(menus["single"]["offers"] == m["prices"]["one_store"] and
            menus["dual"]["offers"] == m["prices"]["equal"] + m["prices"]["opportunities"] and
            menus["dual"]["extra"] == (menus["dual"]["draws"] if path in gates else 0),
            "loan menu counts disagree")
    paid = sum(int(d[f"h{h}"].split("/")[3]) for d in data["days"]
               if d["run"] == str(run) and d["path"] == path and audit.active(int(d["term"]), int(d["day"]))
               for h in range(4) if d[f"h{h}"].split("/")[8] == "8")
    require(paid == menus["single"]["paid"] + menus["dual"]["paid"], "financed purchases do not reconcile")
    m.update(opportunities=offers, requests=requests, first_dual=dual[0] if dual else None, menus=menus, costs=costs)
    return m


def evaluate(data, events=None):
    return framing.evaluate(data, observations(data) if events is None else events, paths=PATHS, market_fn=market)


def first_comparison(markets, checks, before=PATHS[0], after=PATHS[1], *, dual=False):
    if not dual:
        return framing.first_comparison(markets, checks, before, after)
    require((before, after) in audit.PAIRS, "two-store comparison requires a matched wording pair")
    selected = {s: {p: dict(first_offer=m["first_dual"]) for p, m in group.items()} for s, group in markets.items()}
    flags = dict(checks, no_offer=checks["no_dual"], pre_offer=checks["pre_dual"])
    return framing.first_comparison(selected, flags, before, after)


def totals(markets, path):
    groups = [markets[s][path] for s in SETTINGS[:5]]
    menus, costs = summarize([o for m in groups for o in m["opportunities"]], [r for m in groups for r in m["requests"]])
    return *price.totals(markets, path), menus, costs


def report(data, calls, verbose=False):
    events = observations(data)
    checks = audit.alignment(data, events)
    markets = evaluate(data, events)
    print("Alignment flags", checks)
    framing.timing(data, calls)
    print("Market calls, meals and jobs cover terms 2–4. Loan analysis starts term 2 day 2.")
    print("Setting path | first offer / first dual | single offers draws | dual offers draws extras | "
          "cheaper costlier waits at unequal prices | meals T2 T3 T4 total | paid terms wages debt")
    for label, paths in markets.items():
        for path, m in paths.items():
            single, dual = m["menus"]["single"], m["menus"]["dual"]
            replies = [m[k]["reply"] if m[k] else "-" for k in ("first_offer", "first_dual")]
            print(label, path, "|", *replies, "|", single["offers"], single["draws"], "|",
                  dual["offers"], dual["draws"], dual["extra"], "|",
                  *(m["prices"][k] for k in ("cheaper", "costlier", "decline")), "|",
                  *m["meals_by_term"], m["sold"], "|", sum(m["paid_terms"]), sum(m["wages"]), sum(m["debt"]))
            if verbose:
                price.detail(label, path, m)
                print("  Menus", m["menus"], "service", m["costs"])
    print("Five settings excluding Repeat A. Only compare first offers with matched prior histories.")
    for joint, split in audit.PAIRS:
        for dual in (False, True):
            print(joint, "to", split, "first two-store" if dual else "first funded",
                  dict(first_comparison(markets, checks, joint, split, dual=dual)))
    print("Market times are per call. Offer times sum serial calls before computing percentiles.")
    print("Extra counts only store calls after acceptance. Times exclude queuing. None means unavailable.")
    for path in PATHS:
        outcomes, credit, access, prices, menus, costs = totals(markets, path)
        print(path, dict(outcomes), dict(credit), dict(access), "price comparisons", dict(prices))
        print("  Single", dict(menus["single"]), "dual", dict(menus["dual"]))
        for group, card in costs.items():
            print(" ", group, "units/calls", card["opportunities"], card["calls"], "input/output",
                  card["input"], card["output"], "total/p50/p95 ms", card["ms"], card["p50"], card["p95"])
    print("Later offers depend on prior decisions. Service costs describe completed runs only.")


def test_rules():
    price.test_rules()
    slow = dict(ms="30", input="120", output="0")
    fast = dict(ms="10", input="90", output="0")
    check = measure([(fast,), (fast, slow)])
    require(check == dict(opportunities=2, calls=3, ms=50, input=300, output=0, p50=25, p95=40),
            "incorrect serial cost")
    unknown = measure([(fast, dict(slow, input="-1", output="-1"))])
    require(unknown["input"] is None and unknown["output"] is None and measure([])["p95"] is None,
            "unknown cost treated as observed")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="show household records, prices and costs by setting")
    parser.add_argument("--test", action="store_true", help="check accounting of prices and serial service time")
    args = parser.parse_args()
    if args.test:
        test_rules()
    report(*load(), args.detail)
