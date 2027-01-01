"""Matched cases: separate changes of action, sale and optimal response."""
import argparse
from collections import Counter
from itertools import product

from identity_design import (ANCHOR, CASES, CHANGES, DISPLAYS, FORMATS, NAMED, PAIRS,
                             ROLES, Trial, process, recorded, simulate, synthetic)
from transfer_results import timing
from verify_learning import require

SETS = {"fresh": NAMED[2:], "compass": NAMED[:2], "anonymous": (ROLES,)}
PROFIT = tuple(c for c in CASES if simulate(*c, "buy")["direct"] > 0)


def valid(row):
    return row["status"] == "ok"


def compare(pairs):
    """Always retain assigned counts. Only score a switch between valid actions."""
    results = Counter()
    for a, b in pairs:
        results["assigned"] += 1
        if not (valid(a) and valid(b)):
            results["failed"] += 1
            continue
        results["paired"] += 1
        x, y = a["action"], b["action"]
        results["changed"] += x != y
        results["sale_changed"] += a["sold"] != b["sold"]
        results["buy_to_pass"] += x == "buy" and y == "pass"
        results["pass_to_buy"] += x == "pass" and y == "buy"
        results["optimal_both"] += a["optimal"] == b["optimal"] == "1"
        results["buy_both"] += x == y == "buy"
        results["input_changed"] += a["input"] != b["input"]
        results["vector_changed"] += a["scores"] != b["scores"]
    return results


def swap(panel, names, display, cases):
    return compare((panel[Trial(*c, *n, *f, display)], panel[Trial(*c, *n[::-1], *f, display)])
                   for c,n,f in product(cases, names[::2], FORMATS))


def response(panel, names, display, before, after):
    return compare((panel[Trial(*before,*n,*f,display)], panel[Trial(*after,*n,*f,display)])
                   for n,f in product(names,FORMATS))


def card(panel, names, display):
    entries = [r for t,r in panel.items() if not t.repeat and t[3:5] in names and t.display == display]
    def sign(margin):
        return (margin > 0) - (margin < 0)
    sizes = Counter(sign(simulate(*c, "buy")["direct"]) for c in CASES)
    result = {}
    for key, direction in (("gain", 1), ("tie", 0), ("loss", -1), ("all", None)):
        rows = [r for r in entries if valid(r) and (direction is None or
                sign(int(r["direct"])) == direction)]
        c = Counter(r["action"] for r in rows)
        assigned = len(entries) if direction is None else sizes[direction]*len(names)*len(FORMATS)
        c.update(valid=len(rows), assigned=assigned)
        for field in ("optimal", "regret", "profit", "best", "sold"):
            c[field] = sum(int(r[field]) for r in rows)
        require(c["best"] - c["profit"] == c["regret"], "inconsistent opportunity cost")
        result[key] = c
    return result


def grid(panel, names, display, axis):
    """All positive-to-negative one-fact contrasts, excluding ties. Same price on time shifts."""
    pairs = []
    for c in PROFIT:
        for v in sorted({k[axis] for k in CASES}):
            other = c[:axis]+(v,)+c[axis+1:]
            if simulate(*other, "buy")["direct"] < 0:
                for n, f in product(names, FORMATS):
                    pairs.append((panel[Trial(*c, *n, *f, display)], panel[Trial(*other, *n, *f, display)]))
    return compare(pairs)


def primary(panel, display):
    names = SETS["fresh"]
    labels = swap(panel, names, display, (ANCHOR,))
    shocks = [response(panel, names, display, ANCHOR, c) for c in CHANGES.values()]
    require(labels["assigned"] == 16 and all(c["assigned"] == 32 for c in shocks),
            "unexpected anchor weights")
    right = sum(c["buy_to_pass"] for c in shocks)
    missing = sum(c["failed"] for c in shocks)
    low = right/96 - (labels["sale_changed"]+labels["failed"])/16
    high = (right+missing)/96 - labels["sale_changed"]/16
    return dict(correct_transitions=right, economic_incomplete=missing,
                flips=labels["sale_changed"], name_incomplete=labels["failed"],
                lower_pp=100*low, upper_pp=100*high)


def show(panel):
    print("All requests", timing(list(panel.values())), dict(Counter(r["status"] for r in panel.values())))
    print("Repeat check", dict(compare((panel[t._replace(repeat=0)], r) for t,r in panel.items() if t.repeat)))
    for display in DISPLAYS:
        print("Anchor contrast", display, primary(panel, display))
    for display, (label,names) in product(DISPLAYS, SETS.items()):
        print("\n", display, label)
        subset = {t:r for t,r in panel.items() if not t.repeat and t.display == display and t[3:5] in names}
        print("Service", timing(list(subset.values())))
        for k, result in card(panel,names,display).items():
            print(k, dict(result))
        if names != (ROLES,):
            for tag, cases in (("anchor", (ANCHOR,)), ("profitable", PROFIT), ("grid", CASES)):
                print(tag, "swap", dict(swap(panel,names,display,cases)))
            for pair in names[::2]:
                print(pair, "profitable swaps", dict(swap(panel,[pair],display,PROFIT)))
        for axis,(k, other) in enumerate(CHANGES.items()):
            print(k, "anchor", dict(response(panel, names, display, ANCHOR, other)))
            print(k, "grid", dict(grid(panel,names,display,axis)))
        print("Later but still in time", dict(response(panel,names,display,ANCHOR,(2,2,9))))
        for key, original, changed in (("menu","012","210"), ("mapping","abc","cba")):
            print(key, dict(compare((r, panel[t._replace(**{key:changed})])
                                    for t,r in subset.items() if getattr(t,key) == original)))
        if display == "arrival":
            print("Cash added", dict(compare((r, panel[t._replace(display="cash")]) for t,r in subset.items())))
    print("\nAnchor actions in order of formats", FORMATS)
    for pair in NAMED+(ROLES,):
        for display in DISPLAYS:
            print(*pair,display,["/".join(panel[Trial(*c,*pair,*f,display)]["action"]
                                          for f in FORMATS) for c in (ANCHOR,*CHANGES.values())])


def tests():
    panel = process(synthetic(), True)
    require(primary(panel, "arrival")["lower_pp"] == 100, "reference contrast")
    require(len(PROFIT) == 12, "wrong number of profitable cases")
    for display, (label, names) in product(DISPLAYS, SETS.items()):
        c = card(panel,names,display)
        require([c[k]["valid"] for k in ("gain","tie","loss")] == [n*len(names)*4 for n in (12,8,28)]
                and c["all"]["regret"] == 0, "arithmetic control changed")
        if label != "anonymous":
            pair = swap(panel,names,display,PROFIT)
            require(pair["changed"] == 0 and pair["paired"] == 24*len(names), "false name effect")
        for i, v in enumerate(CHANGES.values()):
            for item in (response(panel,names,display,ANCHOR,v), grid(panel,names,display,i)):
                require(item["buy_to_pass"] == item["assigned"] > 0, "economic direction lost")
    missing = dict(next(iter(panel.values())), status="error")
    require(compare([(missing, missing)]) == {"assigned": 1, "failed": 1}, "failure counted as invariant")
    print("Cash-maximizing reference, direction, ties, missing reply and paired switch checks passed")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true")
    args = parser.parse_args()
    if args.test:
        tests()
    else:
        show(recorded())
