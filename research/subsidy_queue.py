"""Exploratory sensitivity to all application orders, conditional on the observed choices."""
from collections import Counter
from fractions import Fraction
from itertools import permutations, product
from math import comb, factorial

from subsidy import CAP
from subsidy_design import DISPLAYS, NAMES, index, recorded
from subsidy_results import series
from verify_learning import require


def splits(items, boxes):
    """Number of ways to put identical items into ordered boxes, including empty ones."""
    return int(items == 0) if boxes == 0 else comb(items + boxes - 1, items)


def distribution(gain, overlap, lost, start, stop):
    """Exact change in net meals as one queue moves from cap start to cap stop.

    Retain cases where either branch sold. In a uniform permutation, labels
    on the funded sales are independent of the gaps in which private-only
    sales land. All gaps are exchangeable, including the two outside gaps.
    """
    require(all(type(n) is int and n >= 0 for n in (gain, overlap, lost, start, stop))
            and start <= stop, "invalid counts or budgets")
    sales = gain + overlap
    paid = min(stop, sales) - min(start, sales)
    gaps = min(stop, sales+1) - min(start, sales+1)
    weights = Counter()
    for acquired in range(max(0, paid-overlap), min(paid, gain)+1):
        choose = comb(gain, acquired)*comb(overlap, paid-acquired)
        for missed in range(lost+1):
            ways = splits(missed, gaps)*splits(lost-missed, sales+1-gaps)
            if ways:
                weights[acquired-missed] += choose*ways
    denominator = comb(sales, paid)*splits(lost, sales+1)
    require(sum(weights.values()) == denominator, "probability mass lost")
    return {k: Fraction(w, denominator) for k,w in sorted(weights.items())}


def brute(cases, cap):
    delta = 0
    for supported, private in cases:
        if not cap:
            break
        delta += supported-private
        cap -= supported
    return delta


def tests():
    for a, b, c in product(range(3), repeat=3):
        cases = [(1, 0)]*a + [(1, 1)]*b + [(0, 1)]*c + [(0, 0)]
        size = len(cases)
        for start in range(a+b+2):
            for stop in {start, start+1, a+b+2}:
                counts = Counter(brute(q, stop)-brute(q, start) for q in permutations(cases))
                require(distribution(a,b,c,start,stop) ==
                        {k:Fraction(v,factorial(size)) for k,v in counts.items()},
                        "queue formula disagrees with enumeration")
    print("All small-queue permutations checked, including exhaustion, skipped sales and empty funds")


def show(a, b, c, start, stop):
    mass = distribution(a, b, c, start, stop)
    expected = sum(k*p for k,p in mass.items())
    lower = sum(p for k,p in mass.items() if k < 0)
    same = mass.get(0, 0)
    print(start, "to", stop, "mean net", expected, float(expected),
          "lower, same, higher", *(float(x) for x in (lower, same, 1-lower-same)),
          "range", min(mass), max(mass))
    if expected > 0:
        print("Spend / expected net meal", float((min(stop, a+b)-min(start, a+b))/expected))


def report():
    groups = index(recorded())
    for names, display in product(NAMES, DISPLAYS):
        panels = series(groups, names, display, budget=71, policies=("city", "private"))
        outcomes = Counter((u["trade"]["extra"], v["trade"]["extra"])
                           for u, v in zip(panels["city"], panels["private"]) if u["terms"] != "none")
        a, b, c = outcomes[1,0], outcomes[1,1], outcomes[0,1]
        print(names, display, "gain, overlap, lost, neither", a, b, c, outcomes[0,0])
        show(a,b,c,0,CAP)
        show(a,b,c,40,41)


if __name__ == "__main__":
    tests()
    report()
