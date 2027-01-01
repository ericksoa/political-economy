"""Tabulate pay and fee responses within each display and label assignment."""
from itertools import product

import capacity_probes as study
from verify_learning import require


def paths(panel, cases, field, levels, **fixed):
    """Each triple varies one factor only. Repeats have a separate drift check."""
    keys = [t for t in study.BASE if getattr(t, field) == levels[0]
            and all(getattr(t, k) == v for k, v in fixed.items())]
    triples = [tuple(panel[c, t._replace(**{field: v})].choice == "take" for v in levels)
               for c in cases for t in keys]
    up = sum(a < b or b < d for a, b, d in triples)
    down = sum(a > b or b > d for a, b, d in triples)
    both = sum(a == d and a != b for a, b, d in triples)
    flat = sum(a == b == d for a, b, d in triples)
    require(up + down - both + flat == len(triples), "nonmonotone choices counted incorrectly")
    summary = study.matched(cases, panel, field, levels[0], levels[-1], **fixed)
    counts = tuple(map(sum, zip(*triples)))
    require((counts[0], counts[-1], len(triples)) == (summary["low"], summary["high"], summary["n"]),
            "inconsistent endpoints")
    return counts, up, down, both, summary


def report(rows, cases):
    panel = study.verify(rows, cases)
    print("Base calls only. Each row holds the indicated factors fixed.")
    print("Group | field | triples | acceptances at each level | any rise / any fall / both | "
          "endpoint gains / losses | mean endpoint score change")
    groups = [(name, dict(words=w, math=m)) for (w, m), name in
              zip(product((0, 1), (0, 1)), ("Base", "Math", "Words", "Both"))]
    groups += [(name, dict(labels=name)) for name in study.LABELS]
    for group, fixed in groups:
        for field, levels in (("pay", study.PAY), ("fee", study.FEES)):
            counts, up, down, both, d = paths(panel, cases, field, levels, **fixed)
            print(group, field, d["n"], counts, up, down, both, d["gains"], d["losses"], f"{d['soft']:+.4f}")
    for name in study.LABELS:
        for order in (0, 1):
            for field, end in (("pay", 16), ("fee", 4)):
                fixed = dict(labels=name, rotation=order)
                if field == "pay":
                    fixed["fee"] = 1
                study.show(f"Both {name} {order} {field}",
                           study.matched(cases, panel, field, 0, end, words=1, math=1, **fixed))
    print("Words only, zero pay, borrowing action first. Change the fee from one to four.")
    for name in study.LABELS:
        study.show(name, study.matched(cases, panel, "fee", 1, 4, pay=0, words=1, math=0,
                                      labels=name, rotation=0))
    repeats = [(a, panel[c, t._replace(variant="base")]) for (c, t), a in panel.items()
               if t.variant == "repeat"]
    print("Exact repeats", len(repeats), "changed choices", sum(a.choice != b.choice for a, b in repeats),
          "changed scores", sum(a.scores != b.scores for a, b in repeats))
    print("Total service milliseconds including repeats", sum(a.ms for a in panel.values()))


if __name__ == "__main__":
    report(*study.load())
