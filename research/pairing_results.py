"""Choice-level cost, regret, responsiveness and reproducibility for the two-call pilot."""
import argparse
import csv
from collections import Counter
from itertools import combinations, product
from math import ceil
from pathlib import Path
from statistics import median

from pairing_design import (DISPLAYS, FORMATS, METHODS, PAIRS,
                            outcome, process, recorded, simulate, synthetic, terms)
from transfer_results import timing
from verify_learning import require


def metrics(population):
    """A family can receive one meal. Charge physical calls even without a decision."""
    rows = list(population)
    times = sorted(r["ms"] for r in rows)
    stats = Counter(assigned=len(rows), ms=sum(times), p50=median(times), p95=times[ceil(.95*len(times))-1])
    for r in rows:
        stats["calls"] += len(r["calls"].split("/"))
        for cap in (50,100):
            stats[f"expired{cap}"] += r["ms"] >= cap
        if r["action"] == "error":
            stats["failed"] += 1
            continue
        stats["valid"] += 1
        stats[r["action"]] += 1
        for key in ("regret","best","profit","sold","tie","optimal","courier_paid"):
            stats[key] += r[key]
        stats["late"] += r["arrival"] > terms(r["case"])[4]
        stats["tie_meals"] += r["tie"]*r["sold"]
        stats["positive"] += r["best"] > 0
        stats["positive_meals"] += r["sold"]*(r["best"] > 0)
        stats["one"] += r["best"] == 1
        stats["one_opt"] += r["optimal"]*(r["best"] == 1)
        stats["one_meals"] += r["sold"]*(r["best"] == 1)
        stats["loss"] += r["profit"] < 0
        stats["loss_cash"] += max(0,-r["profit"])
        stats["counter_best"] += r["recommend"] == "counter"
        stats["counter_hit"] += r["action"] == r["recommend"] == "counter"
        stats["strict_pass"] += r["recommend"] == "pass"
        stats["strict_pass_hit"] += r["action"] == r["recommend"] == "pass"
        stats["wrong_meal"] += r["sold"] and r["profit"] < 0
        for cap in (50,100):
            stats[f"meals{cap}"] += r["sold"] * (r["ms"] < cap)
    require(stats["best"] - stats["profit"] == stats["regret"] and
            stats["valid"] + stats["failed"] == len(rows), "regret or opportunity mismatch")
    return stats


def changes(comparisons):
    stats = Counter()
    for left,right in comparisons:
        stats["assigned"] += 1
        if "error" in (left["action"], right["action"]):
            stats["failed"] += 1
            continue
        stats["paired"] += 1
        stats["sale_flip"] += left["sold"] != right["sold"]
        stats["action_flip"] += left["action"] != right["action"]
        stats["improved"] += right["regret"] < left["regret"]
        stats["worse"] += right["regret"] > left["regret"]
        stats["both_optimal"] += left["optimal"] and right["optimal"]
        stats["buy_pass"] += left["action"] == "buy" and right["action"] == "pass"
        stats["buy_counter"] += left["action"] == "buy" and right["action"] == "counter"
        stats["pass_buy"] += left["action"] == "pass" and right["action"] == "buy"
    return stats


def paired_by_name(group, profitable, across=False):
    """Within pair: exchange the signs. Across pairs: replace both signs, same orientation."""
    for case, fmt in product(range(1,25), FORMATS):
        if profitable and simulate(*terms(case), "buy")["best"] <= 0:
            continue
        if across:
            namesets = ((p[::direction], q[::direction]) for p,q in combinations(PAIRS,2)
                        for direction in (1,-1))
        else:
            namesets = ((p, p[::-1]) for p in PAIRS)
        for first, second in namesets:
            yield group[(case,)+first+fmt], group[(case,)+second+fmt]


def conditions(group, number):
    for k, first in group.items():
        if k[0] in (1,13):
            yield first, group[(k[0]+number-1,)+k[1:]]


def summarize(panel, decisions, display, mode, verbose=True):
    group = {t[:5]:row for t,row in decisions.items() if t.display == display and t.mode == mode}
    require(len(group) == 768, "lost decisions")
    stats = metrics(group.values())
    requests = [r for t,calls in panel.items() if t.display == display and t.mode == mode for r in calls]
    cost = timing(requests)
    require(stats["calls"] == len(requests) and stats["ms"] == cost["ms"], "uncharged request")
    sw = changes(paired_by_name(group, True))
    require(sw["assigned"] == 224, "profitable cohort drift")
    if verbose:
        print("\n", display, mode)
        print("Summary", dict(stats))
        print("Calls", cost)
        print("Profitable swaps", dict(sw))
        print("All swaps", dict(changes(paired_by_name(group, False))))
        print("Replace both signs", dict(changes(paired_by_name(group, True, True))))
        for i, name in ((2,"price"), (3,"wage"), (4,"late"), (5,"on boundary"), (10,"counter fits")):
            print(name, dict(changes(conditions(group,i))))
        if mode != "single":
            pairs = [(decisions[t._replace(mode="single")], row) for t,row in decisions.items()
                     if t.display == display and t.mode == mode]
            print("Against single", dict(changes(pairs)))
        for budget in (0,1):
            part = metrics(r for k,r in group.items() if (k[0]-1)//12 == budget)
            print("Retail", (6,9)[budget], "regret", part["regret"], "meals", part["sold"])
    return dict(flips=sw["sale_flip"], regret=stats["regret"], failures=stats["failed"], ms=cost["ms"])


def screen(cards):
    """Primary display only. A complete panel and both improvements are required."""
    if any(c["failures"] for c in cards.values()):
        return "none"
    ref = cards["single"]
    eligible = [m for m in ("roles","pair") if cards[m]["flips"] < ref["flips"]
                and cards[m]["regret"] < ref["regret"]]
    return min(eligible, key=lambda m: (cards[m]["regret"], cards[m]["ms"], m)) if eligible else "none"


def analyze(panel, verbose=True):
    decisions = {t:outcome(t,rows) for t,rows in panel.items()}
    stats = {}
    for display in DISPLAYS:
        stats[display] = {m:summarize(panel, decisions, display, m, verbose) for m in METHODS}
        if verbose:
            pairs = [(panel[t._replace(mode="single")][0], calls[0]) for t, calls in panel.items()
                     if t.display == display and t.mode == "pair"]
            require(all(a["text_sha256"] == b["text_sha256"] for a,b in pairs), "first call drift")
            print("Matched first calls", len(pairs), "valid identical score and pick",
                  sum(a["status"] == b["status"] == "ok" and a["scores"] == b["scores"]
                      and a["pick"] == b["pick"] for a,b in pairs))
    if verbose:
        rows = [r for calls in panel.values() for r in calls]
        print("All requests", timing(rows), dict(Counter(r["status"] for r in rows)))
        print("Screen", stats)
        print("Candidate", screen(stats["arrival"]))
    return list(decisions.values()), stats


def tests():
    panel = process(synthetic(), raw=True)
    rows, stats = analyze(panel, False)
    require(len(rows) == 4608 and all(r["optimal"] and not r["regret"] for r in rows), "control error")
    require(screen(stats["arrival"]) == "none", "constant performance promoted")
    baseline = {m:dict(flips=f,regret=r,failures=0,ms=cost)
                for m,f,r,cost in (("single",9,8,10),("roles",0,9,10),("pair",0,7,20))}
    require(screen(baseline) == "pair", "qualified candidate missed")
    baseline["pair"]["regret"] = 8
    require(screen(baseline) == "none", "name invariance alone passed")
    baseline["roles"]["regret"] = 1
    baseline["roles"]["failures"] = 1
    require(screen(baseline) == "none", "missing choices hidden")
    pair = metrics(r for r in rows if r["display"] == "arrival" and r["mode"] == "pair")
    require(pair["calls"] == 1536 and pair["ms"] == 38400 and pair["expired50"] == 768
            and pair["meals50"] == 0 and pair["sold"] == pair["meals100"] == 576,
            "paired costs drifted")
    print("Matched comparisons, exact deadlines, reference receipts and candidate selection verified")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test", action="store_true")
    mode = p.add_mutually_exclusive_group()
    mode.add_argument("--export", type=Path)
    mode.add_argument("--check", type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    else:
        rows, _ = analyze(recorded())
        if args.export:
            with args.export.open("x", encoding="ascii", newline="") as f:
                writer = csv.DictWriter(f,list(rows[0]),lineterminator="\n")
                writer.writeheader()
                writer.writerows(rows)
        if args.check:
            with args.check.open(encoding="ascii", newline="") as f:
                reader = csv.DictReader(f, strict=True)
                require(reader.fieldnames == list(rows[0]) and list(reader) ==
                        [{k:str(v) for k,v in r.items()} for r in rows], "receipt drift")
            print(len(rows), "decisions reconstructed")
