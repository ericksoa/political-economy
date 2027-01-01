"""Supplemental check of reused Price contexts, earlier endpoint choices, and first-stage scores."""
import argparse
from statistics import mean

import price_probes as earlier
import sequence_probes as study
from verify_learning import require


def context(c):
    """The three offer styles see the same normalized shelf, earnings and policy here."""
    return (c.day, c.wallet, c.missed, c.earned, getattr(c, "discount", 0),
            getattr(c, "tax", 0), getattr(c, "policy", "none"))


def overlap(cases, panel, prior_cases, prior):
    old = {context(c): c for c in prior_cases if c.eligible}
    common, changes, comparisons = set(), [], 0
    for c in cases:
        previous = old.get(context(c))
        if previous is None:
            continue
        common.add(c)
        for style, path in zip(study.STYLES, earlier.FORMS[:3]):
            for slot in range(12):
                for mode, offset in (("joint", 6), ("split", 18)):
                    decision = panel[c, style, mode, slot]
                    step = decision.first if mode == "joint" else decision.second
                    if step is None:
                        continue
                    original = prior[previous, path, offset+slot]
                    comparisons += 1
                    if original.pick != step.pick or original.scores != step.scores:
                        changes.append((c.profile, style, mode, slot))
    return common, comparisons, changes


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true")
    args = parser.parse_args()
    rows, cases = study.load()
    panel = study.verify(rows, cases)
    old_rows, old_cases = earlier.load()
    prior = earlier.verify(old_rows, old_cases)
    common, n, changed = overlap(cases, panel, old_cases, prior)
    print("Overlapping profiles", sorted(c.profile for c in common), "shared endpoint calls", n, "drift", changed)
    rest = [c for c in cases if c not in common]
    for style in study.STYLES:
        print("Without shared cases", style, study.paired(rest, panel, style))
        for mode in study.MODES:
            scores = []
            for first in (12, 0, 20):
                values = [1 - float(panel[c, style, mode, slot].first.scores["wait"])
                          for c in cases for slot in range(first, first+8)]
                scores.append(round(mean(values), 5))
            print(style, mode, "mean first-call nonwait score, fees 0 / 1 / 4", scores)
    gates = [d.first for d in panel.values() if d.first.stage == "loanGate"]
    print("Gate calls", len(gates), "waits", sum(a.pick == "wait" for a in gates),
          "largest wait score", max(a.scores["wait"] for a in gates))
    print("Scores do not estimate calibrated human probabilities.")
    if args.test:
        require(not overlap(cases, panel, [], {})[0], "phantom overlap")
        if common:
            c = next(iter(common))
            key = (c, study.STYLES[0], "joint", 0)
            d = panel[key]
            altered = panel.copy()
            altered[key] = d._replace(first=d.first._replace(pick="changed", scores={}))
            differences = overlap(cases, altered, old_cases, prior)[2]
            require((c.profile, key[1], key[2], key[3]) in differences, "missed altered selection")
        print("Overlap controls passed")


if __name__ == "__main__":
    main()
