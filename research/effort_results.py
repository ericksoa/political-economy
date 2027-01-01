"""Compare paired decisions, service costs and payments in the isolated deliberation pilot."""
import argparse
from collections import Counter
from math import ceil
from statistics import median

import deliberation_design as design
import verify_effort as audit
from deliberation_design import CASES, DISPLAYS, EFFORT, OPPORTUNITIES, Trial, require


def opportunities(panel, condition):
    level, display, repeat = condition
    return [panel[Trial(c, reverse, display, level, repeat)] for c, reverse in OPPORTUNITIES]


def transitions(pairs):
    """Retain all assigned opportunities, including failures that never became choices."""
    pairs = list(pairs)
    require(pairs, "no matched opportunities")
    outcomes = Counter((a.outcome, b.outcome) for a, b in pairs)
    actions = Counter((a.choice or a.outcome, b.choice or b.outcome) for a, b in pairs)
    gains = sum(not a.success and b.success for a, b in pairs)
    losses = sum(a.success and not b.success for a, b in pairs)
    before, after = (sum(d.success for d in cells) for cells in zip(*pairs))
    require(after-before == gains-losses, "paired difference does not reconcile")
    valid = [(a, b) for a, b in pairs if a.status == b.status == "ok"]
    return dict(n=len(pairs), before=before, after=after, gains=gains, losses=losses,
                delta=(after-before)/len(pairs), outcomes=outcomes, actions=actions,
                valid_pairs=len(valid), switches=sum(a.choice != b.choice for a, b in valid),
                wait_to_buy=sum(a.choice == "wait" and b.choice != "wait" for a, b in valid),
                buy_to_wait=sum(a.choice != "wait" and b.choice == "wait" for a, b in valid),
                seller_switch=sum(a.choice != b.choice and "wait" not in (a.choice, b.choice) for a, b in valid),
                changed=sum(n for (a, b), n in actions.items() if a != b))


def compare(panel, left, right):
    return transitions(zip(opportunities(panel, left), opportunities(panel, right)))


def primary_pair(panel):
    require(set(panel) == set(design.schedule()), "missing or mixed effort settings")
    return ("short", "raw", False), ("long", "raw", False)


def primary(panel):
    left, right = primary_pair(panel)
    return dict(compare(panel, left, right), axis="effort")


def dose(pairs):
    """Output includes generation, internal work and control tokens. Do not infer hidden token counts."""
    pairs = list(pairs)
    diff = [b.output-a.output for a, b in pairs if a.output is not None and b.output is not None]
    return dict(n=len(pairs), known=len(diff), higher=sum(v > 0 for v in diff), lower=sum(v < 0 for v in diff),
                equal=diff.count(0), delta=sum(diff) if diff else None, median_delta=median(diff) if diff else None,
                ms_delta=sum(b.ms-a.ms for a, b in pairs))


def settlement(decisions):
    """Only actual decisions have a receipt. Never assign points or a wait to a failed call."""
    counts = Counter(d.outcome for d in decisions)
    valid = [d.receipt for d in decisions if d.receipt is not None]
    for k in ("meal", "spent", "due", "repaid", "loss", "cash", "points"):
        counts[k] = sum(r[k] for r in valid)
    counts.update(n=len(decisions), settled=len(valid), failures=len(decisions)-len(valid))
    require(counts["full"]+counts["default"] == counts["meal"] and
            counts["meal"]+counts["wait"] == len(valid) and counts["due"] == counts["repaid"]+counts["loss"],
            "cohort ledger mismatch")
    return counts


def timing(decisions):
    """Executed time includes unsuccessful attempts. Unknown usage remains separate from zero."""
    times = sorted(d.ms for d in decisions if d.ms is not None)
    stats = dict(timed=len(times), ms=sum(times), p50=median(times) if times else None,
                 p95=times[ceil(.95*len(times))-1] if times else None)
    for field in ("input", "output"):
        values = [getattr(d, field) for d in decisions]
        valid = [v for v in values if v is not None and v >= 0]
        stats[field+"_known"] = len(valid)
        stats[field] = sum(valid) if valid else None
        if field == "output":
            stats["median_output"] = median(valid) if valid else None
    return stats


def show(name, result, detail=False):
    print(f"{name:28} {result['before']:2} -> {result['after']:2} of {result['n']:2}, "
          f"gains {result['gains']}, losses {result['losses']}, delta {100*result['delta']:+.1f} pp, "
          f"action/status changes {result['changed']}/{result['n']}, "
          f"valid switches {result['switches']}/{result['valid_pairs']} valid pairs "
          f"({result['switches']}/{result['n']} assigned)")
    if detail:
        print("  Outcomes", dict(result["outcomes"]), "physical actions or failures", dict(result["actions"]))


def matched_report(panel, detail):
    left, right = primary_pair(panel)
    print("Primary, raw long minus short. Gains and losses count success transitions on all opportunities.")
    show("Primary", primary(panel), True)
    pairs = list(zip(opportunities(panel, left), opportunities(panel, right)))
    for j, name in enumerate(("Original menu", "Reversed menu")):
        show(name, transitions(pairs[j::2]), detail)
    for level in EFFORT:
        show(level+" first", transitions((a, b) for a, b in pairs if (a.index < b.index) == (level == "short")), detail)
    print("Profile wallet North(price,fee) South(price,fee). Actions in original and reversed order, success change / 2.")
    for i, c in enumerate(CASES):
        group = pairs[2*i:2*i+2]
        print(i, *c, *(f"{a.choice or a.outcome}->{b.choice or b.outcome}" for a, b in group),
              sum(int(b.success)-int(a.success) for a, b in group))

    for display in DISPLAYS[1:]:
        show("Long minus short "+display,
             compare(panel, ("short", display, False), ("long", display, False)), detail)
    show("Repeated raw effort", compare(panel, ("short", "raw", True), ("long", "raw", True)), detail)
    for level in EFFORT:
        print("Setting", level)
        for a, b in (("raw", "total"), ("raw", "cash"), ("cash", "both"), ("total", "both"),
                     ("raw", "both")):
            show(a+" -> "+b, compare(panel, (level, a, False), (level, b, False)), detail)
        show("Raw -> exact repeat", compare(panel, (level, "raw", False), (level, "raw", True)), True)
        for display in DISPLAYS:
            items = opportunities(panel, (level, display, False))
            show("Menu reversal "+display, transitions(zip(items[::2], items[1::2])), detail)


def report(panel, detail=False):
    left, right = primary_pair(panel)
    matched_report(panel, detail)
    print("Scripted fully repaid meals / 24", {rule: sum(design.success(c, rule) for c, _ in OPPORTUNITIES)
                                               for rule in ("price", "fee", "total")})
    print("Long minus short. Output includes hidden, final and control tokens. Exact reasoning tokens are unknown.")
    original = [(a, panel[t._replace(effort="long")]) for t, a in panel.items()
                if t.effort == "short" and not t.repeat]
    print("Original 96", dose(original))
    for display, repeat in [(d, False) for d in DISPLAYS]+[("raw", True)]:
        a, b = (opportunities(panel, (level, display, repeat)) for level in EFFORT)
        print(display, "repeat" if repeat else "original", dose(zip(a, b)))
    print("Calls by setting, including waits and execution failures. Only valid actions settle cash and points.")
    print("Total elapsed, median and nearest-rank p95 are milliseconds. Known counts show token coverage.")
    for level in EFFORT:
        originals = [d for t, d in panel.items() if t.effort == level and not t.repeat]
        print(level, "all originals", dict(settlement(originals)), timing(originals))
        for display, repeat in [(d, False) for d in DISPLAYS]+[("raw", True)]:
            items = opportunities(panel, (level, display, repeat))
            print(level, display, "repeat" if repeat else "original",
                  dict(settlement(items)), timing(items))
    a, b = opportunities(panel, left), opportunities(panel, right)
    extra = sum(d.success for d in b)-sum(d.success for d in a)
    if extra > 0 and all(d.ms is not None for d in a+b):
        print("Incremental elapsed ms per extra fully repaid meal",
              (sum(d.ms for d in b)-sum(d.ms for d in a))/extra)
    print("All scheduled rows including raw repeats", timing(list(panel.values())))
    print("The 24 comparisons reuse 12 related budgets in two orders. Repeats measure stability.")
    print("No population interval, human preference or private reasoning follows from these choices.")


def test_rules():
    rows = audit.synthetic()
    panel = audit.verify(rows)
    baseline = primary(panel)
    require(baseline["n"] == 24 and baseline["gains"] == baseline["seller_switch"] == 12 and
            baseline["losses"] == 0 and baseline["delta"] == .5, "scripted primary")
    require(compare(panel, ("short", "raw", False), ("short", "both", False))["delta"] == .5 and
            compare(panel, ("short", "both", False), ("short", "cash", False))["delta"] == -.5,
            "incorrect display effects")
    left, right = primary_pair(panel)
    a, b = opportunities(panel, left), opportunities(panel, right)
    require(dose(zip(a, b))["higher"] == 24 and dose(zip(a, b))["median_delta"] == 224, "wrong output contrast")
    rows[b[0].index-1] = audit.failed(rows[b[0].index-1], "late", True)
    rows[b[1].index-1].update(choice="wait", **{k: str(v) for k, v in audit.settle(CASES[0], "wait").items()})
    changed = audit.verify(rows)
    card = primary(changed)
    require(card["after"] == 22 and card["n"] == 24 and card["valid_pairs"] == 23 and
            card["buy_to_wait"] == 1 and card["changed"] == card["switches"]+1, "failure counted as a choice")
    c = opportunities(changed, right)
    require(settlement(c)["wait"] == settlement(c)["failures"] == 1 and timing(c)["output_known"] == 23 and
            dose(zip(a, c))["known"] == 23, "unknown usage miscounted")
    repeat = compare(changed, right, ("long", "raw", True))
    require(repeat["n"] == 24 and repeat["changed"] == 2 and repeat["switches"] == 1 and
            repeat["valid_pairs"] == 23, "invalid repeat comparison")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--synthetic", action="store_true", help="use only the in-memory control")
    parser.add_argument("--test", action="store_true", help="check known contrasts and failures")
    parser.add_argument("--detail", action="store_true", help="show each transition matrix")
    args = parser.parse_args()
    if args.test:
        test_rules()
    if args.synthetic:
        print("Synthetic control, no model calls")
    report(audit.verify(audit.synthetic() if args.synthetic else audit.load()), args.detail)
