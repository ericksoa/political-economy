"""Replay each shop pair under both rules. Replays consume no additional model calls."""
import argparse
import csv
import json
from collections import Counter, defaultdict
from functools import lru_cache
from itertools import product
from pathlib import Path
from statistics import median

from allocation import CHEAP, DEMAND, SIGNALS, forecast, margins, simulate
from allocation_design import CREDIT, LABELS, MENUS, Trial, recorded, synthetic, verify
from effort_results import timing
from verify_allocation import verify as check_day
from verify_learning import require

ROUTES = ("decision", "short", "long")
RULES = ("first", "even")


def calls(panel, route, scene, menu, mapping):
    who = "0123" if scene == "buyer" else "NS"
    return [panel[Trial(route, scene, name, menu, mapping)] for name in who]


def details(d):
    return dict(index=d.index, pick=d.pick, ms=d.ms, input=d.input, output=d.output)


def collect(panel):
    rows, buyers = [], []
    for route, scene, menu, mapping in product(ROUTES, SIGNALS, MENUS, LABELS):
        pair = calls(panel, route, scene, menu, mapping)
        if all(x.status == "ok" for x in pair):
            rows.append(dict(route=route, scene=scene, menu=menu, mapping=mapping,
                             orders=[int(d.action) for d in pair], calls=list(map(details, pair))))
    for menu, mapping in product(CREDIT, LABELS):
        for j, d in enumerate(calls(panel, "decision", "buyer", menu, mapping)):
            if d.status == "ok":
                buyers.append(dict(type=j, menu=menu, mapping=mapping, choice=d.action, call=details(d)))
    for scene, signals in SIGNALS.items():
        rows.append(dict(route="forecast", scene=scene, menu="234", mapping="abc",
                         orders=list(map(forecast, signals)), calls=[]))
    rows.append(dict(route="script", scene="busy", menu="234", mapping="abc", orders=[4, 4], calls=[]))
    return dict(pairs=rows, buyers=buyers, signals=SIGNALS)


@lru_cache(maxsize=None)
def day(orders, priority, rule, demand=(3, 3), reverse=False, choices=CHEAP):
    record = simulate(orders, demand, priority, rule, reverse, choices)
    check_day(record)
    return record


def score(record):
    ledger, shops, homes = (record[k] for k in ("ledger", "shops", "households"))
    return dict(meals=ledger["meals"], empty=sum(h["action"] == "empty" for h in homes),
                wait=sum(h["action"] == "wait" for h in homes), leftover=sum(s["leftover"] for s in shops),
                stock=ledger["stock"], profit=sum(s["profit"] for s in shops), due=ledger["due"],
                repaid=ledger["repaid"], loss=ledger["loss"], open=ledger["open"],
                full=sum(h["meal"] and not h["loss"] for h in homes))


def compare(pairs, demand=(3, 3), reverse=False, intentions=(CHEAP,)):
    """Use each shop pair once per priority and buyer panel. Tally linked household outcomes."""
    totals = {r: Counter() for r in RULES}
    missed = {r: Counter() for r in RULES}
    impact = Counter()
    for row, priority, choices in product(pairs, "NS", intentions):
        eaten = []
        for rule in RULES:
            market = day(tuple(row["orders"]), priority, rule, demand, reverse, choices)
            totals[rule].update(score(market))
            eaten.append(market["ledger"]["meals"])
            missed[rule].update(h["wallet"] for h in market["households"] if not h["meal"])
        impact[eaten[1] - eaten[0]] += 1
    for key, t in totals.items():
        n = sum(impact.values())
        require(t["meals"] + t["empty"] + t["wait"] == 6*n and
                t["meals"] + t["leftover"] + t["stock"] == 6*n and
                t["due"] == t["loss"] + t["repaid"] and t["open"] == 0 and
                sum(missed[key].values()) == 6*n-t["meals"], "inconsistent aggregate")
    return impact, totals, missed


def paired_limits(rows):
    def matched(route):
        return {(x["scene"], x["menu"], x["mapping"]): tuple(x["orders"])
                for x in rows if x["route"] == route}
    short, long = matched("short"), matched("long")
    keys = short.keys() & long.keys()
    for rule in RULES:
        diffs = Counter()
        by_menu = Counter()
        by_scene = Counter()
        for key, p in product(sorted(keys), "NS"):
            delta = (day(long[key], p, rule)["ledger"]["meals"] -
                     day(short[key], p, rule)["ledger"]["meals"])
            diffs[delta] += 1
            by_menu[key[1]] += delta
            by_scene[key[0]] += delta
        print("Long minus short", rule, "meals", dict(diffs), "net by menu", dict(by_menu),
              "net by scene", dict(by_scene))


def evidence(panel):
    for route in ROUTES:
        for is_buyer in ([False, True] if route == "decision" else [False]):
            cases = {t: c for t, c in panel.items() if t.route == route and (t.scene == "buyer") == is_buyer}
            print(route, "buyers" if is_buyer else "shops", dict(Counter(c.status for c in cases.values())),
                  timing(list(cases.values())))
            repeats = [(d, panel[t._replace(repeat=0)]) for t, d in cases.items() if t.repeat]
            ok = [(x, y) for x, y in repeats if x.status == y.status == "ok"]
            print("Repeat attempts, completed pairs, same action, same scores when available", len(repeats),
                  len(ok), sum(x.action == y.action for x, y in ok),
                  sum(x.scores is not None and x.scores == y.scores for x, y in ok))
            for axis in ("menu", "mapping"):
                cells = defaultdict(list)
                for t, c in cases.items():
                    if not t.repeat:
                        cells[t._replace(**{axis: None})].append(c)
                require(all(len(ds) == 6 for ds in cells.values()), "missing exposure")
                valid = [ds for ds in cells.values() if all(d.status == "ok" for d in ds)]
                print("Vary", axis, "groups, complete, switched", len(cells), len(valid),
                      sum(len({d.action for d in ds}) > 1 for ds in valid))
            originals = {t: d for t, d in cases.items() if not t.repeat and d.status == "ok"}
            if is_buyer:
                for who in "0123":
                    print("Type", who, dict(Counter(d.action for t, d in originals.items() if t.who == who)))
            else:
                gaps = []
                for t, d in originals.items():
                    margin = margins(SIGNALS[t.scene]["NS".index(t.who)])
                    gaps.append(max(margin.values()) - margin[int(d.action)])
                print("Optimal under forecast", gaps.count(0), "of", len(gaps),
                      "expected profit forgone summed over valid shops", sum(gaps)/5)
                for scene in SIGNALS:
                    print(scene, dict(Counter(d.action for t, d in originals.items() if t.scene == scene)))
    pairs = [(d, panel[t._replace(route="long")]) for t, d in panel.items()
             if t.route == "short" and not t.repeat]
    valid = [(x, y) for x, y in pairs if x.status == y.status == "ok"]
    changes = [b.output-a.output for a, b in valid]
    print("Qwen paired, higher output, median increase, order changes", len(valid),
          sum(c > 0 for c in changes), median(changes) if changes else None,
          sum(a.action != b.action for a, b in valid))


def scope(data):
    for route in ROUTES + ("forecast", "script"):
        selected = [r for r in data["pairs"] if r["route"] == route]
        print("\nRoute", route, "complete pairs", len(selected), "orders", dict(Counter(
            "".join(map(str, p["orders"])) for p in selected)))
        for demand, reverse in [((3, 3), False), ((3, 3), True), ((4, 2), False), ((2, 4), False)]:
            impacts, cards, missed = compare(selected, demand, reverse)
            print(demand, "reversed" if reverse else "forward", "even minus first", dict(impacts))
            for r in RULES:
                print(r, dict(cards[r]), "misses by wallet", dict(missed[r]))
        for scene in SIGNALS:
            subset = [p for p in selected if p["scene"] == scene]
            if subset:
                impacts, cards, _ = compare(subset)
                print(scene, "delta", dict(impacts), "meals", [cards[r]["meals"] for r in RULES])
    paired_limits(data["pairs"])
    grouped = defaultdict(dict)
    for b in data["buyers"]:
        grouped[b["menu"], b["mapping"]][b["type"]] = b["choice"]
    intentions = [tuple(v[i] for i in range(4)) for v in grouped.values() if len(v) == 4]
    print("Complete buyer panels", len(intentions), "of 36")
    for route in ("script", "decision"):
        shops = [r for r in data["pairs"] if r["route"] == route]
        for label, buyers in (("cheap", [CHEAP]*len(intentions)), ("buyer", intentions)):
            impacts, cards, missed = compare(shops, intentions=buyers)
            print(route, label, "even minus first", dict(impacts))
            for r in RULES:
                print(r, dict(cards[r]), "misses by wallet", dict(missed[r]))


def trace(data):
    """Public table for both priorities on balanced demand. The raw files keep every failure."""
    for p, priority, rule in product(data["pairs"], "NS", RULES):
        market = day(tuple(p["orders"]), priority, rule)
        ids = [d["index"] for d in p["calls"]] or ["-", "-"]
        n, s = market["shops"]
        missed = "/".join(h["id"] for h in market["households"] if not h["meal"])
        yield dict(route=p["route"], scene=p["scene"], menu=p["menu"], mapping=p["mapping"],
                   north_call=ids[0], south_call=ids[1], priority=priority, rule=rule,
                   n_order=p["orders"][0], s_order=p["orders"][1], n_delivery=n["delivered"],
                   s_delivery=s["delivered"], missed=missed or "-", **score(market))


def tests():
    for orders, expected in (((4, 4), {1: 2}), ((4, 3), {0: 1, 1: 1}), ((4, 2), {0: 2})):
        rows = [dict(orders=orders)]
        impact, cards, _ = compare(rows)
        require(dict(impact) == expected, "wrong effect")
        require(compare(rows, reverse=True)[0] == impact, "queue changed number fed")
        require(cards["first"]["meals"] == 10 + int(orders == (4, 3)), "first-come error")
    both = [dict(orders=[4, 4])]
    require(all(compare(both, demand=d)[0] == {-1: 1, 1: 1} for d in DEMAND[1:]),
            "uneven-demand counterexample lost")
    skip = compare(both, intentions=[("wait",)*4])
    require(skip[1]["even"]["wait"] == 12 and skip[1]["even"]["due"] == 0, "wait charged")
    panel = {t: d for m in ("decision", "qwen") for t, d in verify(m, list(synthetic(m))).items()}
    t = Trial("decision", "busy", "N", "234", "abc")
    before = collect(panel)
    require(len(before["pairs"]) == 437 and len(before["buyers"]) == 144, "missing panels")
    panel[t] = panel[t]._replace(status="late", action="-", pick="-", scores=None)
    panel[Trial("decision", "buyer", "0", "lhw", "abc")] = panel[t]
    subset = collect(panel)
    require(len(subset["pairs"]) == 436 and len(subset["buyers"]) == 143 and
            len(list(trace(subset))) == 1744, "failed choice leaked into a market")
    print("Both priorities, uneven demand, queue, wait and missing-pair tests passed")


def run(args):
    if args.test:
        tests()
        if not args.synthetic:
            return
    require(not args.synthetic or not args.export, "never export a synthetic table as evidence")
    panel = {}
    for m in ("decision", "qwen"):
        group = verify(m, list(synthetic(m))) if args.synthetic else recorded(m)
        print(m, "total", timing(list(group.values())))
        panel.update(group)
    data = collect(panel)
    evidence(panel)
    scope(data)
    if args.json:
        with args.json.open("x") as f:
            json.dump(data, f, separators=(",", ":"))
    rows = list(trace(data))
    if args.export:
        with args.export.open("x", encoding="ascii", newline="") as f:
            w = csv.DictWriter(f, fieldnames=list(rows[0]), lineterminator="\n")
            w.writeheader()
            w.writerows(rows)
    if args.check:
        with args.check.open(encoding="ascii", newline="") as f:
            reader = csv.DictReader(f, strict=True)
            require(reader.fieldnames == list(rows[0]) and list(reader) ==
                    [{k: str(v) for k, v in r.items()} for r in rows], "market export changed")
        print(len(rows), "market records reconstructed")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="test only scripted cases")
    parser.add_argument("--synthetic", action="store_true", help="exercise the report with scripted orders")
    parser.add_argument("--export", type=Path)
    parser.add_argument("--check", type=Path)
    parser.add_argument("--json", type=Path)
    run(parser.parse_args())
