"""Compare actual and illustrative point-maximizing choices on the same Judgment menus."""
from collections import Counter
from itertools import product

import verify_judgment as study
from judgment_results import settlements
from verify_learning import require


def benchmark(cases, panel, rule, preview, plain):
    pairs = [(c, decision, rule[c, t]) for (c, t), decision in panel.items()
             if t.variant == "base" and t.stage == "buy" and t.preview == preview
             and (not plain or (t.labels == "plain" and t.rotation == 0))]
    actual = settlements((c, a) for c, a, _ in pairs)
    control = settlements((c, b) for c, _, b in pairs)
    require(len(pairs) == len(cases) * (4 if plain else 72), "incomplete benchmark")
    same = sum(a.choice == b.choice for _, a, b in pairs)
    costs = Counter(b.receipt["points"] - a.receipt["points"] for _, a, b in pairs)
    require(min(costs) >= 0 and same <= costs[0] and
            sum(n * k for k, n in costs.items()) == control["points"] - actual["points"],
            "point comparison does not reconcile")
    return actual, control, same, costs


def main():
    rows, cases = study.load()
    panel = study.verify(rows, cases)
    controls, cases2 = study.synthetic()
    require(cases == cases2, "control profiles changed")
    rule = study.verify(controls, cases2)
    for k, d in rule.items():
        c, t = k
        if t.stage != "buy":
            continue
        options = [study.settle(c, s, t.cost) for s in study.BUYS]
        require(d.receipt == max(options, key=lambda r: (r["points"], -r["spent"])), "incorrect control")
    for plain, preview in product((True, False), (0, 1)):
        actual, control, same, costs = benchmark(cases, panel, rule, preview, plain)
        print("Original" if plain else "All menus", "preview", preview, "same action", same,
              "points missed per decision", dict(costs))
        print("  recorded", dict(actual))
        print("  illustrative", dict(control))
    for label in ("neither", "one", "both"):
        print(label, dict(settlements((c, d) for (c, t), d in panel.items()
                                      if t.variant == "base" and t.stage == "buy" and study.ability(c) == label)))
    print("The rule uses the study's artificial costs. Its choices are not human ground truth.")


if __name__ == "__main__":
    main()
