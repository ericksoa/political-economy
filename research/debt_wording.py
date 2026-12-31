"""Replay the exploratory current / Banking / current comparisons on verified Eight turns."""
import argparse
from collections import Counter
from math import ceil
from statistics import median

import debt_probes as probes
from verify_learning import expect, read, require
from verify_quality import distribution


HEADER = "run,term,day,home,variant,menu,pick,scores,ms,input,output"


def check(rows, cases):
    require(len(cases) == 30 and len(rows) == 3 * len(cases), "incomplete wording comparison")
    decisions = []
    for n, c in enumerate(cases):
        decode, labels = probes.menu(c)
        triple = [c.source]
        for i, variant in enumerate(("current", "legacy", "repeat")):
            r = rows[3*n+i]
            tag = f"wording row {3*n+i+2}"
            require(set(r) == set(HEADER.split(",")) and all(isinstance(v, str) for v in r.values()),
                    "malformed wording row")
            expect(r, tag, run=c.run, term=c.term, day=c.day, home=c.home, variant=variant, menu="/".join(labels))
            distribution(r, labels, tuple(decode), tag)
            triple.append(decode[r["pick"]])
        decisions.append(triple)
    return decisions


def test(rows, cases):
    count = 0
    for damaged in [rows[:-1], rows[::-1], rows+rows[:1]] + [
        [dict(rows[0], **{k: "invalid"})] + rows[1:] for k in rows[0]
    ]:
        try:
            check(damaged, cases)
        except ValueError:
            count += 1
        else:
            raise AssertionError("accepted damaged comparison")
    return count


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true")
    args = parser.parse_args()
    original, cases = probes.load()
    probes.verify(original, cases)
    rows = read("debt-wording.csv", HEADER)
    choices = check(rows, cases)
    for i, j, label in ((0, 1, "source/current"), (1, 2, "current/Banking"), (1, 3, "current/repeat")):
        pairs = Counter((t[i], t[j]) for t in choices)
        print(label, "same / draw to wait / wait to draw / shop switch",
              sum(a == b for a, b in ((t[i], t[j]) for t in choices)),
              sum(t[i] != "wait" and t[j] == "wait" for t in choices),
              sum(t[i] == "wait" and t[j] != "wait" for t in choices),
              sum(t[i] != t[j] and "wait" not in (t[i], t[j]) for t in choices), dict(pairs))
    ms = sorted(int(r["ms"]) for r in rows)
    print(len(rows), "calls, p50 / p95 ms", median(ms), ms[ceil(.95*len(ms))-1])
    for field in ("input", "output"):
        usage = [int(r[field]) for r in rows]
        print(field, sum(usage) if min(usage) >= 0 else "unknown")
    if args.test:
        print(test(rows, cases), "damaged comparisons rejected")


if __name__ == "__main__":
    main()
