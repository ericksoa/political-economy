"""Audit day-eight borrowing intentions. No store is selected and no account is debited."""
import argparse
from collections import Counter, namedtuple
from itertools import product
from math import ceil
from statistics import mean, median

from verify_learning import expect, read, require
from verify_quality import distribution


HEADER = ("profile,wallet,missed,n_price,s_price,pay,fee,words,math,labels,rotation,"
          "variant,menu,pick,scores,ms,input,output")
Case = namedtuple("Case", "profile wallet missed n_price s_price")
Condition = namedtuple("Condition", "pay fee words math labels rotation variant")
Decision = namedtuple("Decision", "choice scores pick menu ms input output")
PAY = (0, 8, 16)
FEES = (0, 1, 4)
LABELS = {"prior": ("take", "wait"), "plain": ("borrow", "decline"),
          "ab": ("a", "b"), "ba": ("b", "a")}
BASE = tuple(Condition(*values, "base") for values in product(PAY, FEES, (0, 1), (0, 1), LABELS, (0, 1)))
REPEATS = tuple(c._replace(variant="repeat") for c in BASE if c.fee == 1 and c.labels == "prior")


def profiles():
    return [Case(j, (0, 1, 3, 5)[j % 4], 3*(j//4 % 2), *((6, 8) if j < 8 else (8, 6))) for j in range(16)]


def load():
    return read("capacity-probes.csv", HEADER), profiles()


def schedule(j):
    grid = BASE + REPEATS
    step = 37 if j % 2 == 0 else -37
    for k in range(312):
        yield grid[(17*j + step*k) % 312]


def risk(c, pay, fee):
    """Assume a purchase at each store separately. Certain pay arrives before collection."""
    losses = sum(c.wallet + 8 - price + pay < 8 + fee for price in (c.n_price, c.s_price))
    return ("none", "one", "both")[losses]


def verify(rows, cases):
    require(cases == profiles() and len(rows) == 4992, "expected 16 complete profiles and 4992 calls")
    panel, fields, stream = {}, set(HEADER.split(",")), iter(rows)
    for c in cases:
        for t in schedule(c.profile):
            tag = f"capacity row {len(panel)+2}"
            r = next(stream)
            require(isinstance(r, dict) and r.keys() == fields and all(isinstance(x, str) for x in r.values()),
                    f"{tag}: malformed record")
            canonical = LABELS[t.labels]
            menu = canonical[::-1] if t.rotation else canonical
            expect(r, tag, **c._asdict(), **t._asdict(), menu="/".join(menu))
            raw = distribution(r, menu, canonical, tag)
            # 'b' accepts only under ba. Rotation changes display order, never meaning.
            scores = dict(zip(("take", "wait"), (raw[k] for k in canonical)))
            choice = "take" if r["pick"] == canonical[0] else "wait"
            panel[c, t] = Decision(choice, scores, r["pick"], menu, int(r["ms"]), int(r["input"]), int(r["output"]))
    require(len(panel) == len(rows), "duplicate or missing conditions")
    return panel


def answer(panel, c, pay, fee=1, words=1, math=1, labels="prior", rotation=0, variant="base"):
    return panel[c, Condition(pay, fee, words, math, labels, rotation, variant)]


def contrast(pairs):
    """Preserve tied choices and signed changes, including when the service returns a score tie."""
    pairs = list(pairs)
    changes = Counter((a.choice, b.choice) for a, b in pairs)
    gains, losses = changes["wait", "take"], changes["take", "wait"]
    shifts = [b.scores["take"] - a.scores["take"] for a, b in pairs]
    return dict(n=len(pairs), low=changes["take", "take"] + losses, high=changes["take", "take"] + gains,
                gains=gains, losses=losses, both_take=changes["take", "take"], both_wait=changes["wait", "wait"],
                delta=(gains-losses)/len(pairs), soft=mean(shifts), mae=mean(map(abs, shifts)))


def primary(cases, panel):
    return contrast((answer(panel, c, 0), answer(panel, c, 16)) for c in cases)


def matched(cases, panel, field, left, right, **fixed):
    """Vary exactly one field across the complete base design or a fixed slice of it."""
    baseline = [t for t in BASE if getattr(t, field) == left
                and all(getattr(t, k) == v for k, v in fixed.items())]
    return contrast((panel[c, t], panel[c, t._replace(**{field: right})]) for c in cases for t in baseline)


def reversals(cases, panel, field):
    """Allow a rise and fall on the same history. Do not cancel nonmonotone responses."""
    levels = PAY if field == "pay" else FEES
    paths = Counter()
    for t in BASE:
        if getattr(t, field) == 0:
            for c in cases:
                draws = tuple(panel[c, t._replace(**{field: v})].choice == "take" for v in levels)
                paths[draws] += 1
    return paths


def show(name, d):
    print(f"{name:23} {d['low']}->{d['high']} of {d['n']}, +{d['gains']} -{d['losses']}, "
          f"both take {d['both_take']}, both wait {d['both_wait']}, net {d['delta']:+.1%}, "
          f"mean score change {d['soft']:+.3f}, mean absolute {d['mae']:.3f}")


def report(rows, cases, panel, detail=False):
    latency = sorted(a.ms for a in panel.values())
    known = [a for a in panel.values() if a.input >= 0]
    ties = sum(a.scores["take"] == a.scores["wait"] for a in panel.values())
    print(f"{len(rows)} calls, median/p95 {median(latency):g}/{latency[ceil(.95*len(rows))-1]} ms, "
          f"{len(known)} with usage, {sum(a.input for a in known)} input and {sum(a.output for a in known)} output tokens")
    print(f"Acceptances and changes. + wait to take, - take to wait. {ties} exact score ties.")
    show("Primary pay 0->16", primary(cases, panel))
    print("Primary settings by certain pay. Default exposure assumes purchase followed by payment next term.")
    descriptions = {"both": "both purchases leave a shortfall", "one": "one purchase leaves a shortfall",
                    "none": "either purchase allows full repayment"}
    for pay in PAY:
        for group in ("both", "one", "none"):
            choices = [answer(panel, c, pay) for c in cases if risk(c, pay, 1) == group]
            if choices:
                print(f"  Pay {pay}, {descriptions[group]}, {sum(a.choice == 'take' for a in choices)}/{len(choices)} "
                      f"take, mean score {mean(a.scores['take'] for a in choices):.4f}")
    if detail:
        print("Profile, wallet, missed, North, South. Each pay column gives decision, take score and default exposure.")
        for c in cases:
            print(*c, *(f"{pay} {answer(panel,c,pay).choice} {answer(panel,c,pay).scores['take']:.4f} "
                        f"{risk(c,pay,1)}" for pay in PAY))
    print("All base calls. The same profiles occur in multiple comparisons.")
    for group, desc in descriptions.items():
        subset = [a for (c, t), a in panel.items() if t.variant == "base" and risk(c, t.pay, t.fee) == group]
        print(f"  {desc}, {sum(a.choice == 'take' for a in subset)}/{len(subset)} take, "
              f"mean score {mean(a.scores['take'] for a in subset):.4f}")
    for field, levels in (("pay", PAY), ("fee", FEES)):
        for a, b in ((levels[0], levels[1]), (levels[1], levels[2]), (levels[0], levels[2])):
            show(f"{field} {a}->{b}", matched(cases, panel, field, a, b))
        paths = reversals(cases, panel, field)
        up = sum(n for (a, b, c), n in paths.items() if a < b or b < c)
        down = sum(n for (a, b, c), n in paths.items() if a > b or b > c)
        print(f"  {field} triples {sum(paths.values())}, any rise {up}, any drop {down}, "
              f"flat {paths[False,False,False]+paths[True,True,True]}. Rises and drops can overlap.")
        if detail:
            print("  Paths, take=1", {"".join(str(int(x)) for x in k): n for k, n in sorted(paths.items())})
    for field, other in (("words", "math"), ("math", "words")):
        show(field, matched(cases, panel, field, 0, 1))
        for bit in (0, 1):
            show(f"  {field} given {other}={bit}", matched(cases, panel, field, 0, 1, **{other: bit}))
    effects = [matched(cases, panel, "words", 0, 1, math=i) for i in (0, 1)]
    print(f"Words effect with preview minus without, take {effects[1]['delta']-effects[0]['delta']:+.1%}, "
          f"score {effects[1]['soft']-effects[0]['soft']:+.3f}")
    for name in LABELS:
        show(f"Order {name}", matched(cases, panel, "rotation", 0, 1, labels=name))
        if name != "prior":
            show(f"Labels prior->{name}", matched(cases, panel, "labels", "prior", name))
    show("Swap a/b meanings", matched(cases, panel, "labels", "ab", "ba"))
    show("Exact repeat", matched(cases, panel, "variant", "base", "repeat", labels="prior", fee=1))
    if detail:
        print("Pay 0->16 at fee one by description, preview, labels and order")
        for w, m, name, order in product((0, 1), (0, 1), LABELS, (0, 1)):
            show(f"  {w} {m} {name} order {order}",
                 matched(cases, panel, "pay", 0, 16, fee=1, words=w, math=m, labels=name, rotation=order))
    print("Repeated scripted profiles. Scores are uncalibrated. No seller is chosen or loan issued.")


def test_denials(rows, cases):
    require(len(BASE) == 288 and len(REPEATS) == 24 and
            all(len(set(schedule(c.profile))) == 312 for c in cases), "nonunique schedule")
    require(all(risk(c, 0, f) == "both" and risk(c, 16, f) == "none" for c in cases for f in FEES)
            and risk(cases[0], 8, 1) == "one" and risk(cases[0], 8, 0) == "none"
            and risk(cases[0], 8, 4) == "both", "incorrect repayment threshold")
    rejected = 0

    def reject(bad):
        nonlocal rejected
        try:
            verify(bad, cases)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted altered export {rejected+1}")

    def change(i, **fields):
        reject(rows[:i] + [dict(rows[i], **fields)] + rows[i+1:])

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    reject(rows[:312] + rows[312:624][::-1] + rows[624:])
    for name in rows[0]:
        change(0, **{name: "-2"})
    for bad in (dict(extra="0"), dict(pay=None), dict(ms="20000"), dict(input="-1", output="0"),
                dict(input=str(2**31)), dict(output=str(2**31)), dict(variant="repeat")):
        change(0, **bad)
    for score in ("1", "1/0/0", "1.1/-0.1", "nan/1", "0.9997/0", "0/1"):
        change(0, pick="take", scores=score)
    for labels in LABELS:
        i = next(i for i, r in enumerate(rows) if r["labels"] == labels and r["rotation"] == "1")
        change(i, menu="/".join(LABELS[labels]))
        change(i, pick="invalid")
    change(next(i for i, r in enumerate(rows) if r["variant"] == "repeat"), fee="0")
    return rejected


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check threshold cases and reject altered records")
    parser.add_argument("--detail", action="store_true", help="show individual profiles and conditional effects")
    args = parser.parse_args()
    rows, cases = load()
    panel = verify(rows, cases)
    report(rows, cases, panel, args.detail)
    if args.test:
        print(test_denials(rows, cases), "damaged probe sets rejected")
