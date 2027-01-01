"""Report sequential bargaining, matched alternative settlements and conditional probes."""
import argparse
import csv
from collections import Counter, defaultdict
from itertools import product
from math import ceil
from pathlib import Path
from statistics import median

from transfer import STAGES, TRIPS, WAGES, fixed, negotiate, opening, simulate
from transfer_design import markets, process, recorded, synthetic
from verify_learning import require
from verify_transfer import verify


def checked(base, result):
    verify(base, result)
    return result


def replays(rows):
    """All 288 markets stay in the denominator. No second call when replaying the same history."""
    linked = defaultdict(list)
    for r in rows:
        if r["market"] != "0":
            linked[int(r["market"])].append(r)
    require(set(linked) == {k for k, r in markets().items() if r["leftover"]}, "eligibility mismatch")
    for market, row in markets().items():
        calls = linked.get(market, [])
        base = opening([row["n_order"], row["s_order"]], priority=row["priority"])
        opposite = opening(base["orders"], priority=row["priority"], reverse=True)
        actions = {r["stage"]: r["action"] for r in calls}
        require(len(actions) == len(calls), "duplicate actor decision")
        branches = {
            "off": simulate(base),
            "direct": fixed(base),
            "boundary": fixed(base, counter=True),
            "delayed": fixed(base, delay=4),
            "live": simulate(base, **actions),
            "shock": simulate(base, **actions, delay=4),
            "reverse": simulate(opposite, **actions),
        }
        for key, outcome in branches.items():
            checked(opposite if key == "reverse" else base, outcome)
        require(branches["off"]["ledger"]["meals"] == row["meals"] and
                branches["off"]["ledger"]["loss"] == row["loss"], "unmatched no-trade baseline")
        require(branches["shock"]["pay"] == branches["live"]["pay"] and
                branches["shock"]["price"] == branches["live"]["price"], "surprise changed prepayment")
        yield market, calls, base, branches


def receipt(market, calls, base, paths):
    """One matched record with call IDs and each realized ledger, including inactive markets."""
    original = markets()[market]
    head = dict(market=market, priority=base["priority"], north_call=original["north_call"],
                south_call=original["south_call"], episode=calls[0]["episode"] if calls else 0,
                linked_calls="/".join(r["index"] for r in calls) or "-")
    for path, r in paths.items():
        if path in ("off", "direct", "boundary", "delayed"):
            selected = "-"
        else:
            selected = head["linked_calls"]
        h = next((x for x in r["households"] if x["id"] == r["family"]), {})
        n, s = r["shops"]
        yield dict(**head, path=path, used_calls=selected,
                   charged_ms=sum(int(r['ms']) for r in calls) if path == 'live' else 0,
                   **{k:r[k] for k in STAGES},
                   status=r["status"], seller=r["seller"], buyer=r["buyer"], family=r["family"],
                   price=r["price"], pay=r["pay"], dispatch=r["dispatch"], arrival=r["arrival"],
                   minutes=r["minutes"], extra=r["extra"], n_cash=n["cash"], s_cash=s["cash"],
                   n_left=n["leftover"], s_left=s["leftover"], advance=h.get("advance", "-"),
                   spent=h.get("spent", "-"), family_paid=h.get("repaid", "-"),
                   cash=h.get("cash", "-"), points=h.get("points", "-"), **r["ledger"])


def timing(rows):
    times = sorted(int(r["ms"]) for r in rows)
    return dict(calls=len(times), ms=sum(times), p50=median(times) if times else None,
                p95=times[ceil(.95*len(times))-1] if times else None,
                known=sum(r["input"] != "-1" for r in rows),
                inputs=sum(max(int(r["input"]), 0) for r in rows),
                outputs=sum(max(int(r["output"]), 0) for r in rows))


def totals(r):
    s = r["shops"]
    return Counter(meals=r["ledger"]["meals"], extra=r["extra"], sent=r["delivered"],
                   courier=r["pay"], minutes=r["minutes"], seller=r["price"],
                   recipient=5*r["extra"]-r["price"]-r["pay"],
                   profit=sum(x["profit"] for x in s), unsold=sum(x["leftover"] for x in s),
                   due=r["ledger"]["due"], repaid=r["ledger"]["repaid"], loss=r["ledger"]["loss"],
                   stock=r["ledger"]["stock"], open=r["ledger"]["open"])


def market_report(runs):
    stats, endings = defaultdict(Counter), defaultdict(Counter)
    deals, destinations, margins, times = Counter(), Counter(), Counter(), []
    for market, calls, base, paths in runs:
        for path, r in paths.items():
            stats[path].update(totals(r))
            endings[path][r["status"]] += 1
        if calls:
            r = paths["live"]
            deals[tuple(r[s] for s in STAGES)] += 1
            destinations[r["family"], r["status"]] += 1
            if r["delivered"]:
                margins[5*r["extra"]-r["price"]-r["pay"]] += 1
            times.append(sum(int(c["ms"]) for c in calls))
    for path, card in stats.items():
        require(card["meals"] + card["unsold"] + card["stock"] == 1728 and
                card["profit"] == stats["off"]["profit"] + card["seller"] + card["recipient"] and
                card["due"] == card["repaid"]+card["loss"] and card["open"] == 0, "market totals")
        print(path, dict(endings[path]), dict(card))
    print("Negotiations", dict(deals))
    print("Destination", dict(destinations), "recipient margin when dispatched", dict(margins))
    print("Total request ms per eligible episode median/p95", median(times), sorted(times)[ceil(.95*len(times))-1])


def context(stage, ask, effort):
    return "-" if stage == "ask" else str(effort) if stage == "job" else ask


def conditional(rows):
    """Index original probe requests only. Never count a repeat as a fresh presentation."""
    return {(r["seller"], int(r["wage"]), int(r["trip"]), r["stage"], r["context"], r["menu"], r["mapping"]): r
            for r in rows if r["episode"] == "0" and r["repeat"] == "0"}


def probes(rows):
    cells = defaultdict(Counter)
    for key, r in conditional(rows).items():
        cells[key[:5]][r["action"]] += 1
    return cells


def compose(cells, seller, wage, trip, effort):
    """Count all 36 × 36 × 4 × 4 independent display assignments exactly, including unused slots."""
    # Unused response/final choices have the same number of possible formats regardless of quote.
    conditions = lambda stage, quoted: cells[seller, wage, trip, stage, context(stage, quoted, effort)]
    paths = Counter()
    for ask, n in conditions("ask", "-").items():
        for reply, m in (conditions("response", ask) if ask in ("two", "three") else {"-":36}).items():
            for final, f in (conditions("final", ask) if reply == "counter" else {"-":4}).items():
                for job, j in conditions("job", ask).items():
                    actions, _, _ = negotiate(True, 14, wage, lambda s, _: dict(
                        ask=ask, response=reply, final=final, job=job)[s])
                    paths[tuple(actions.values())] += n*m*f*j
    require(sum(paths.values()) == 20736, "lost presentation assignments")
    return paths


def sensitivity(rows):
    cells = probes(rows)
    outcomes = {}
    for trip, wage, effort in product(TRIPS, WAGES, (1, 3)):
        for seller in "NS":
            base = opening([4, 4], priority=seller)
            counts = Counter()
            for path, weight in compose(cells, seller, wage, trip, effort).items():
                r = checked(base, simulate(base, *path, trip=trip, wage=wage))
                counts[r["status"]] += weight
                if r["delivered"]:
                    counts["counter" if r["response"] == "counter" else "direct"] += weight
                    counts["negative"] += weight*(5*r["extra"] < r["price"]+r["pay"])
                    counts["wages"] += weight*r["pay"]
                    counts["margin"] += weight*(5*r["extra"]-r["price"]-r["pay"])
            outcomes[seller, wage, trip, effort] = counts
            print("Conditional", seller, wage, trip, effort, dict(counts))
        print("Both directions, equal weight", wage, trip, effort, "sold of 41472",
              sum(outcomes[s, wage, trip, effort]["sold"] for s in "NS"))
    return outcomes


def reliability(rows):
    orig = conditional(rows)
    key = lambda r: (r["seller"], int(r["wage"]), int(r["trip"]), r["stage"],
                     r["context"], r["menu"], r["mapping"])
    for name, selected in (("linked", [r for r in rows if r["episode"] != "0"]),
                           ("repeat", [r for r in rows if r["repeat"] == "1"])):
        pairs = [(r, orig[key(r)]) for r in selected]
        valid = [(r, d) for r, d in pairs if r["status"] == d["status"] == "ok"]
        print(name, "matched probes, valid, changed choices, changed scores", len(pairs), len(valid),
              sum(r["action"] != d["action"] for r,d in valid), sum(r["scores"] != d["scores"] for r,d in valid))
    for stage in STAGES:
        for axis in (5, 6):
            groups = defaultdict(list)
            for k, r in orig.items():
                if k[3] == stage:
                    groups[k[:axis]+k[axis+1:]].append(r["action"])
            complete = [g for g in groups.values() if "error" not in g]
            print(stage, "menu" if axis == 5 else "letters", "all/valid/changed", len(groups), len(complete),
                  sum(len(set(g)) > 1 for g in complete))
    for wage, effort in product(WAGES, (1, 3)):
        print("Jobs", wage, effort, dict(Counter(r["action"] for k, r in orig.items()
              if k[3] == "job" and k[1] == wage and k[4] == str(effort))))


def test_cross():
    """Compare compressed weights with literal menu assignments, including incomplete paths."""
    cells, menus = {}, {}
    for stage, quote in (("ask", "-"), ("response", "two"), ("response", "three"),
                         ("final", "two"), ("final", "three"), ("job", "1")):
        n = 36 if stage in ("ask", "response") else 4
        options = {"ask": ("two", "three", "keep", "error"), "response": ("buy", "pass", "counter"),
                   "final": ("accept", "refuse"), "job": ("take", "skip", "error")}[stage]
        values = [options[j % len(options)] for j in range(n)]
        if quote == "three":
            values[0] = "error"
        menus[stage, quote] = values
        cells["N", 2, 6, stage, quote] = Counter(values)
    expected = Counter()
    for a, r, f, j in product(range(36), range(36), range(4), range(4)):
        ask = menus["ask", "-"][a]
        reply = menus["response", ask][r] if ask in ("two", "three") else "-"
        end = menus["final", ask][f] if reply == "counter" else "-"
        job = menus["job", "1"][j] if reply == "buy" or end == "accept" else "-"
        expected[ask, reply, end, job] += 1
    require(expected == compose(cells, "N", 2, 6, 1), "conditional weights changed")


def run(args):
    rows = process(synthetic(), True) if args.synthetic else recorded()
    require(not args.synthetic or not args.export, "cannot publish synthetic calls")
    runs = list(replays(rows))
    if args.episode:
        selected = [r for r in runs if r[1] and int(r[1][0]["episode"]) == args.episode]
        require(len(selected) == 1, "unknown episode")
        market, calls, base, paths = selected[0]
        print("Episode", args.episode, "market", market, "orders", base["orders"], "priority", base["priority"])
        for c in calls:
            print(c["index"], c["stage"], "menu", c["menu"], "letters", c["mapping"],
                  c["pick"], "->", c["action"], c["ms"], "ms")
        for name, r in paths.items():
            family = next(h for h in r["households"] if h["id"] == r["family"])
            print(name, r["status"], "arrival", r["arrival"], "price", r["price"],
                  "tills", [s["cash"] for s in r["shops"]], r["ledger"], family)
        return
    print("All attempts", dict(Counter(r["status"] for r in rows)), timing(rows))
    for part in ("live", "conditional", "repeat"):
        group = [r for r in rows if ("live" if r["episode"] != "0" else
                 "repeat" if r["repeat"] == "1" else "conditional") == part]
        print(part, dict(Counter(r["status"] for r in group)), timing(group))
    market_report(runs)
    reliability(rows)
    outcomes = sensitivity(rows)
    if args.synthetic:
        test_cross()
        for (seller, wage, trip, effort), counts in outcomes.items():
            require(counts["sold" if trip == 6 else "late"] == 20736 and counts["counter"] == 20736,
                    "wrong synthetic deadline")
        require(sum(p["live"]["extra"] for _, _, _, p in runs) == 71, "unrecovered eligible cases")
    table = [r for run in runs for r in receipt(*run)]
    require(sum(r["charged_ms"] for r in table) == sum(int(r["ms"]) for r in rows if r["episode"] != "0"),
            "service time charged more or less than once")
    if args.export:
        with args.export.open("x", encoding="ascii", newline="") as f:
            w = csv.DictWriter(f, list(table[0]), lineterminator="\n")
            w.writeheader()
            w.writerows(table)
    if args.check:
        with args.check.open(encoding="ascii", newline="") as f:
            reader = csv.DictReader(f, strict=True)
            require(reader.fieldnames == list(table[0]) and list(reader) ==
                    [{k: str(v) for k, v in r.items()} for r in table], "market record mismatch")
    print(len(table), "matched market records reconstructed")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--episode", type=int, choices=range(1, 72), metavar="1..71")
    p.add_argument("--synthetic", action="store_true")
    mode = p.add_mutually_exclusive_group()
    mode.add_argument("--export", type=Path)
    mode.add_argument("--check", type=Path)
    run(p.parse_args())
