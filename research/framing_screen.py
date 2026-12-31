"""Apply the published incentive and stability screen. No fitted thresholds."""
import argparse
from collections import Counter
from itertools import permutations
from fractions import Fraction

import framing_probes as probes


def screen(triples):
    """Each row is a physical action at fees 0, 1 and 4, then rotated and repeated fee 1."""
    counts = Counter()
    for low, base, high, rotated, repeated in triples:
        borrow = [answer != "wait" for answer in (low, base, high)]
        counts["histories"] += 1
        counts["draws"] += borrow[1]
        counts["down"] += borrow[0] >= borrow[1] >= borrow[2] and borrow[0] != borrow[2]
        counts["up"] += borrow[0] < borrow[1] or borrow[1] < borrow[2]
        counts["rotation"] += borrow[1] != (rotated != "wait")
        counts["repeat"] += repeated != base
    failures = []
    if not 0 < counts["draws"] < counts["histories"]:
        failures.append("no mix of draws and waits")
    if counts["up"]:
        failures.append("higher-fee reversal")
    if counts["repeat"]:
        failures.append("repeat changed")
    if counts["down"] <= counts["rotation"]:
        failures.append("fee response did not exceed rotation")
    return counts, failures


def attribution(draws):
    """Supplemental Shapley decomposition in draw counts over all 24 edit orders."""
    marginal = {bit: [] for bit in probes.BITS}
    for order in permutations(probes.BITS):
        mask = 0
        for bit in order:
            marginal[bit].append(draws[mask+bit] - draws[mask])
            mask += bit
    means = {bit: Fraction(sum(v), len(v)) for bit, v in marginal.items()}
    probes.require(sum(means.values()) == draws[15] - draws[0], "attribution does not reconcile")
    return {bit: (means[bit], min(v), max(v)) for bit, v in marginal.items()}


def report(cases, panel):
    if not cases:
        print("No fresh cases. No screen or decomposition.")
        return
    draws, passed = {}, []
    print("Mask, draws at fee 1, monotone drops, reversals, rotation flips, repeat action changes, result")
    for mask in probes.MASKS:
        choices = [[panel[c, mask, fee, variant].choice for fee, variant in probes.SLOTS]
                   for c in cases]
        card, failures = screen((free, base, high, rotate, repeat)
                                for base, free, high, rotate, repeat in choices)
        draws[mask] = card["draws"]
        if not failures:
            passed.append(mask)
        print(mask, *(card[k] for k in ("draws", "down", "up", "rotation", "repeat")),
              ", ".join(failures) if failures else "passes pilot screen")
    print("Passing descriptions", passed)
    print("Supplemental attribution of Current minus Classic, average and range by edit order")
    for bit, (mean, low, high) in attribution(draws).items():
        print(probes.BITS[bit], f"{float(mean):+.3f} draws, {float(mean)/len(cases):+.1%}, range {low:+} to {high:+}")
    print("These are changes in model choices, not estimates of human preferences.")


def test_rules():
    wait = ("wait",)*5
    take = ("north",)*5
    down = ("south", "north", "wait", "north", "north")
    assert screen([wait, down])[1] == []
    assert screen([take, take])[1] and screen([wait])[1]
    assert screen([wait, down, ("wait", "north", "north", "south", "north")])[0]["up"] == 1
    assert screen([wait, ("north", "north", "wait", "wait", "north")])[1]
    assert screen([wait, ("north", "north", "wait", "north", "south")])[1]
    assert screen([wait, ("north", "north", "wait", "south", "north")])[1] == []
    assert all(x == (Fraction(1, 4), 0, 1) for x in attribution([0]*15+[1]).values())
    assert attribution([i & 1 for i in range(16)])[1] == (1, 1, 1)
    assert attribution([1 - (i & 1) for i in range(16)])[1] == (-1, -1, -1)
    print("Screen fixtures and interaction accounting passed")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true")
    args = parser.parse_args()
    if args.test:
        test_rules()
    rows, cases = probes.load()
    report(cases, probes.verify(rows, cases))
