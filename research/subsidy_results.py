"""Compare private, seller-funded and municipal terms on the exact same orders."""
import argparse
import csv
from collections import Counter
from itertools import product
from pathlib import Path
from statistics import median

from subsidy import CAP, POLICIES, run
from subsidy_design import DISPLAYS, NAMES, index, markets, process, queue, recorded, synthetic
from transfer import STAGES
from transfer_results import timing
from verify_learning import require


def actions(calls):
    return {r["stage"]: r["action"] for r in calls}


def series(groups, names="original", display="arrival", budget=CAP, delay=0,
           reverse=False, backwards=False, policies=POLICIES):
    """Reuse the matched private path when there is no longer a city guarantee."""
    def choose(m, terms):
        return actions(groups[m, terms, names, display])

    order = queue()[::-1] if backwards else queue()
    return {policy: run(order, policy, budget, choose, delay, reverse) for policy in policies}


def report(rows, private):
    require(len(rows) == len(private) == 288, "lost markets")
    result = Counter()
    for r, p in zip(rows, private):
        require(r["market"] == p["market"] and p["policy"] == "private", "unmatched market")
        a, b = r["trade"], p["trade"]
        served = a["extra"]
        change = served-b["extra"]
        result.update({a["status"]: 1})
        result.update(meals=a["ledger"]["meals"], served=served, sent=a["delivered"],
                      seller=a["price"], receiver=5*served+r["paid"]-a["price"]-a["pay"],
                      courier=a["pay"], treasury=r["paid"], gains=int(change > 0),
                      losses=int(change < 0), net=change, also_paid=r["paid"]*b["extra"],
                      paid_gain=r["paid"]*int(change > 0), dues=a["ledger"]["due"],
                      repaid=a["ledger"]["repaid"], written_off=a["ledger"]["loss"],
                      unsold=sum(s["leftover"] for s in a["shops"]), warehouse=a["ledger"]["stock"],
                      profit=sum(s["profit"] for s in a["shops"]),
                      fallback=int(r["policy"] == "city" and r["terms"] == "private"))
        if served:
            result[a["family"]] += 1
    require(result["meals"] == 1563+result["served"] and
            result["warehouse"] == 94 and result["unsold"]+result["served"] == 71 and
            result["treasury"] == result["paid_gain"]+result["also_paid"] and
            result["profit"] == 4547+result["seller"]+result["receiver"] and
            result["dues"] == result["repaid"]+result["written_off"], "mismatched aggregate")
    return result


def table(groups, names, display, policies):
    for policy, rows in policies.items():
        for pos, (r, private) in enumerate(zip(rows, policies["private"]), 1):
            m = r["market"]
            src = markets()[m]
            t = r["trade"]
            calls = groups.get((m, r["terms"], names, display), [])
            require(actions(calls) == {k:t[k] for k in STAGES if t[k] not in ("-", "off")},
                    "missing provenance for executed action")
            require(private["market"] == m, "wrong comparison")
            change = t["extra"]-private["trade"]["extra"]
            home = next((h for h in t["households"] if h["id"] == t["family"]), {})
            n, s = t["shops"]
            yield dict(position=pos, market=m, episode=calls[0]["episode"] if calls else 0,
                       names=names, display=display, policy=policy, terms=r["terms"],
                       north_call=src["north_call"], south_call=src["south_call"],
                       calls="/".join(c["index"] for c in calls) or "-",
                       **{k:t[k] for k in STAGES}, status=t["status"], seller=t["seller"],
                       buyer=t["buyer"], family=t["family"], price=t["price"], pay=t["pay"],
                       arrival=t["arrival"], extra=t["extra"], change=change,
                       opening=r["opening"], paid=r["paid"], closing=r["closing"],
                       n_cash=n["cash"], s_cash=s["cash"], n_left=n["leftover"], s_left=s["leftover"],
                       advance=home.get("advance","-"), household_paid=home.get("repaid","-"),
                       household_cash=home.get("cash","-"), points=home.get("points","-"), **t["ledger"])


def frontier(funded, private, reverse=False):
    """At cap b follow backed decisions up to the b-th sale, then private, including lost sales."""
    prefix = [(0, 0, 0, 0)]
    gain = loss = same = 0
    pairs = list(zip(funded, private))
    for r, p in pairs[::-1] if reverse else pairs:
        a, b = r["trade"]["extra"], p["trade"]["extra"]
        require(r["market"] == p["market"] and r["paid"] == a, "not a fully funded replay")
        gain += a > b
        loss += a < b
        same += a == b == 1
        if a:
            prefix.append((gain-loss, gain, loss, same))
    return prefix + [(gain-loss, gain, loss, same)]*(72-len(prefix))


def diagnostic(groups, panels, backwards=False):
    original = panels["private"]
    funded = series(groups, budget=71, policies=("city",))["city"]
    curve = frontier(funded, original, backwards)
    require(len(curve) == 72, "budget sweep lost a cap")
    print("Budget sweep", "reversed" if backwards else "assigned",
          "cap:(net, gained, lost, paid for private success)",
          {b: curve[b] for b in (0, 1, 5, 10, 20, 40, 71)})
    print("All budget net changes", [x[0] for x in curve])
    if backwards:
        capped = series(groups, backwards=True, policies=("city",))["city"]
        before = original[::-1]
    else:
        capped, before = panels["city"], original
    card = report(capped, before)
    require(curve[CAP] == tuple(card[k] for k in ("net", "gains", "losses", "also_paid")),
            "prefix disagrees with actual budget")
    print("Cap", CAP, dict(card))
    return {r["market"] for r in capped if r["trade"]["extra"]}


def analyze(groups):
    data = []
    for names, display in product(NAMES, DISPLAYS):
        panels = series(groups, names, display)
        print("Display", names, display)
        for p, runs in panels.items():
            print(p, dict(report(runs, panels["private"])))
            if p == "city":
                paid = [r["market"] for r in runs if r["paid"]]
                print("Last payment", paid[-1] if paid else "-", "paid markets", paid)
        data.extend(table(groups, names, display, panels))
        if (names, display) == ("original", "arrival"):
            primary = panels
    a = diagnostic(groups, primary)
    b = diagnostic(groups, primary, backwards=True)
    print("Extra sales only in forward / only in reverse", len(a-b), len(b-a))
    for label, params in (("Late", dict(delay=4)), ("Family line reversed", dict(reverse=True))):
        runs = series(groups, **params)
        for p, results in runs.items():
            print(label, p, dict(report(results, runs["private"])))
    return data


def checks(rows, groups):
    repeat = index(rows, 1)
    print("All calls", timing(rows), dict(Counter(r["status"] for r in rows)))
    for variant in (0, 1):
        selected = [r for r in rows if int(r["repeat"]) == variant]
        print("repeat", variant, timing(selected))
    for stage in STAGES:
        print(stage, timing([r for r in rows if r["stage"] == stage]))
    print("Repeated negotiations", len(repeat), "same actions",
          sum(actions(groups[k]) == actions(v) for k,v in repeat.items()))
    pairs = [(x,y) for k, reps in repeat.items() for x,y in zip(groups[k], reps)
             if x["text_sha256"] == y["text_sha256"] and x["status"] == y["status"] == "ok"]
    print("Matched valid repeat calls", len(pairs), "same actions and scores",
          sum(x["action"] == y["action"] and x["scores"] == y["scores"] for x,y in pairs))
    for p, display in product(POLICIES, DISPLAYS):
        base = {k[0]:v for k,v in groups.items() if k[1:] == (p, "original", display)}
        swapped = {k[0]:v for k,v in groups.items() if k[1:] == (p, "swapped", display)}
        require(len(base) == len(swapped) == 71, "missing name control")
        def got_meal(cs):
            d = actions(cs)
            return d.get("response") == "buy" and d.get("job") == "take"
        print(p, display, "all backed", Counter(tuple(actions(v).values()) for v in base.values()),
              "meal status original/swapped", Counter((got_meal(x), got_meal(swapped[m])) for m,x in base.items()),
              "median ms", median(sum(int(c["ms"]) for c in v) for v in base.values()))


def inspect(groups, market, budget, names, display):
    require(market in markets(), "unknown market")
    src = markets()[market]
    print("Orders", src["n_order"], src["s_order"], "priority", src["priority"], "market", market)
    panels = series(groups, names, display, budget)
    for p, runs in panels.items():
        r = next(x for x in runs if x["market"] == market)
        t = r["trade"]
        print(p, "terms", r["terms"], "treasury", r["opening"], "paid", r["paid"], "left", r["closing"])
        for c in groups.get((market, r["terms"], names, display), []):
            print(c["index"], c["stage"], c["menu"], c["mapping"], c["pick"], c["action"], c["ms"], "ms")
        print(t["status"], "arrival", t["arrival"], "price", t["price"], "courier", t["pay"],
              "N and S tills", [s["cash"] for s in t["shops"]], "meals", t["ledger"]["meals"])
        if t["family"] != "-":
            print(next(h for h in t["households"] if h["id"] == t["family"]))


def test():
    groups = index(process(synthetic(), True))
    panels = series(groups, budget=71)
    for reverse in (False, True):
        curve = frontier(panels["city"], panels["private"], reverse)
        private = panels["private"][::-1] if reverse else panels["private"]
        for cap in (0, 1, 20, 71):
            city = series(groups, budget=cap, backwards=reverse, policies=("city",))["city"]
            stats = report(city, private)
            require(curve[cap] == tuple(stats[k] for k in ("net","gains","losses","also_paid")),
                    "wrong exhausted comparison")
    same = index(process(synthetic("direct"), True))
    controls = series(same)
    c = report(controls["city"], controls["private"])
    require(c["also_paid"] == CAP and c["net"] == c["paid_gain"] == 0, "counted a redundant payment")
    print("Matched cohorts, both budget orders, payment for a private sale and exhaustion checked")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test", action="store_true")
    p.add_argument("--market", type=int)
    p.add_argument("--budget", type=int, choices=range(72), default=CAP, metavar="0..71")
    p.add_argument("--names", choices=NAMES, default="original")
    p.add_argument("--display", choices=DISPLAYS, default="arrival")
    mode = p.add_mutually_exclusive_group()
    mode.add_argument("--export", type=Path)
    mode.add_argument("--check", type=Path)
    args = p.parse_args()
    if args.test:
        test()
    elif args.market is not None:
        inspect(index(recorded()), args.market, args.budget, args.names, args.display)
    else:
        if args.budget != CAP or args.names != "original" or args.display != "arrival":
            p.error("use --market with individual replay settings")
        calls = recorded()
        groups = index(calls)
        checks(calls, groups)
        table_rows = analyze(groups)
        if args.export:
            with args.export.open("x", encoding="ascii", newline="") as f:
                writer = csv.DictWriter(f, list(table_rows[0]), lineterminator="\n")
                writer.writeheader()
                writer.writerows(table_rows)
        if args.check:
            with args.check.open(encoding="ascii", newline="") as f:
                reader = csv.DictReader(f, strict=True)
                require(reader.fieldnames == list(table_rows[0]) and list(reader) ==
                        [{k: str(v) for k,v in r.items()} for r in table_rows], "market record mismatch")
        print(len(table_rows), "matched outcomes reconstructed")
