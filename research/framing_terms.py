"""Audit the exploratory decomposition of framing masks 13 and 15 on the same 25 histories."""
import argparse
from math import ceil
from statistics import median

import framing_probes as probes
from framing_screen import screen
from verify_learning import expect, read, require
from verify_quality import distribution


HEADER = "run,term,day,home,form,fee,variant,menu,pick,scores,ms,input,output"
BITS = {1: "advance on actions", 2: "fee and due on actions", 4: "purchase and stock wording"}
ENDPOINTS = {0: 13, 7: 15}
FORMS = range(8)
CALLS = len(FORMS) * len(probes.SLOTS)


def schedule(j):
    step = 17 if j % 2 == 0 else -17
    for k in range(CALLS):
        form, slot = divmod((11*j + step*k) % CALLS, len(probes.SLOTS))
        yield form, *probes.SLOTS[slot]


def verify(rows, cases):
    """Reconstruct each request from the original market, including rotated and swapped labels."""
    require(len(cases) == 25 and len(rows) == CALLS * len(cases), "incomplete framing terms comparison")
    fields, stream, panel = set(HEADER.split(",")), iter(rows), {}
    for j, c in enumerate(cases):
        decode, labels = probes.debt.menu(c)
        for form, fee, variant in schedule(j):
            row = next(stream)
            tag = f"terms row {len(panel)+2}"
            require(isinstance(row, dict) and row.keys() == fields and all(isinstance(v, str) for v in row.values()),
                    f"{tag}: malformed record")
            menu = labels[1:] + labels[:1] if variant == "rotate" else labels
            expect(row, tag, run=c.run, term=c.term, day=c.day, home=c.home, form=form,
                   fee=fee, variant=variant, menu="/".join(menu))
            raw = distribution(row, menu, tuple(decode), tag)
            scores = {decode[label]: v for label, v in raw.items()}
            panel[c, form, fee, variant] = probes.Decision(decode[row["pick"]], scores, row["pick"],
                                                          int(row["ms"]), int(row["input"]), int(row["output"]))
    require(len(panel) == len(rows), "duplicate terms comparison")
    return panel


def drift(cases, frozen, panel):
    """A different valid choice is evidence to retain, including a change of store."""
    for form, mask in ENDPOINTS.items():
        for fee, variant in probes.SLOTS:
            changes = []
            for c in cases:
                old = frozen[c, mask, fee, variant].choice
                new = panel[c, form, fee, variant].choice
                if old != new:
                    changes.append((c[:4], old, new))
            yield mask, form, fee, variant, changes


def report(cases, frozen, panel):
    ms = sorted(a.ms for a in panel.values())
    known = [a for a in panel.values() if a.input >= 0]
    print(f"{len(cases)} reused histories, {len(ms)} isolated calls, {sum(ms)} ms total, "
          f"median {median(ms):g} ms, p95 {ms[ceil(.95*len(ms))-1]} ms")
    print(f"Usage on {len(known)} calls, {sum(a.input for a in known)} input and "
          f"{sum(a.output for a in known)} output tokens")
    print("Frozen mask to new form, changed physical choices by fee and menu")
    for mask, form, fee, variant, changes in drift(cases, frozen, panel):
        print(f"{mask}->{form} fee {fee} {variant} {len(changes)}/{len(cases)}")
        for key, old, new in changes:
            print("  run/term/day/home", "/".join(map(str, key)), old, "->", new)

    print("Draws at fees 0/1/4 and rotated/repeated fee 1. Rotation flips count changes in borrowing.")
    print("Form  draws          down up rotation stores repeat  pilot screen")
    for form in FORMS:
        choices = [[panel[c, form, fee, variant].choice for fee, variant in probes.SLOTS] for c in cases]
        ordered = [(free, base, high, rotate, repeat) for base, free, high, rotate, repeat in choices]
        counts, failures = screen(ordered)
        draws = "/".join(str(sum(v != "wait" for v in col)) for col in zip(*ordered))
        stores = probes.summary(probes.moves(cases, panel, (form, 1, "base"), (form, 1, "rotate")))["switches"]
        print(f"{form:4}  {draws:14} {counts['down']:4} {counts['up']:2} {counts['rotation']:8} "
              f"{stores:6} {counts['repeat']:6}  {', '.join(failures) or 'passes'}")

    def show(name, pairs):
        card = probes.contrast(cases, panel, pairs)
        print(f"{name:26} n={card['n']:3} +{card['gains']:2} -{card['losses']:2} stores={card['switches']} "
              f"draw {card['delta']:+.1%} score {card['soft']:+.1%}")

    print("Fee 1, original menu. + wait to draw, - draw to wait, stores = seller changes.")
    print("Each switch averages four comparisons holding the other two switches fixed.")
    show("Endpoints 0->7", [(0, 7)])
    for bit, label in BITS.items():
        pairs = [(m, m+bit) for m in FORMS if not m & bit]
        show(label, pairs)
        for left, right in pairs:
            show(f"  {left}->{right}", [(left, right)])
    print("Exploratory comparisons reuse the original offers. Scores are uncalibrated.")


def test_denials(rows, cases, frozen):
    count = 0

    def reject(bad):
        nonlocal count
        try:
            verify(bad, cases)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted damaged comparison {count+1}")

    def change(i, **changes):
        reject(rows[:i] + [dict(rows[i], **changes)] + rows[i+1:])

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    reject(rows[CALLS:2*CALLS] + rows[:CALLS] + rows[2*CALLS:])
    for field in rows[0]:
        change(0, **{field: "-2"})
    for fields in (dict(extra="0"), dict(pick=None), dict(form="7"), dict(fee="4"), dict(variant="repeat"),
                   dict(ms="20000"), dict(input="-1", output="0"), dict(output=str(2**31))):
        change(0, **fields)
    change(next(i for i, r in enumerate(rows) if r["variant"] == "rotate"), menu=rows[0]["menu"])
    labels = rows[0]["menu"].split("/")
    for scores in (["1"], ["nan", "0"], ["1.01", "-0.01"], ["0.9997", "0"], ["0", "1"]):
        values = scores if len(scores) == 1 else scores + ["0"]*(len(labels)-2)
        change(0, pick=labels[0], scores="/".join(values))

    # Exercise drift detection independently of the observed agreement rate.
    same = {(c, form, *slot): frozen[(c, mask, *slot)] for form, mask in ENDPOINTS.items()
            for c in cases for slot in probes.SLOTS}
    require(not any(d[-1] for d in drift(cases, frozen, same)), "spurious endpoint drift")
    for key, answer in same.items():
        if key[0] == cases[0]:
            other = next(x for x in answer.scores if x != answer.choice)
            same[key] = answer._replace(choice=other)
    require([len(d[-1]) for d in drift(cases, frozen, same)] == [1]*10, "missed endpoint drift")
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="test endpoint drift and reject damaged records")
    args = parser.parse_args()
    original, cases = probes.load()
    frozen = probes.verify(original, cases)
    rows = read("framing-terms.csv", HEADER)
    panel = verify(rows, cases)
    report(cases, frozen, panel)
    if args.test:
        print(test_denials(rows, cases, frozen), "damaged comparisons rejected, endpoint drift checks passed")
