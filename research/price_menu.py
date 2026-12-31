"""Audit the exploratory wait-menu and purchase-instruction comparisons on scripted profiles."""
import argparse
from collections import Counter
from math import ceil
from statistics import median

import price_cash as cash
from price_stability import diagnose
from verify_learning import SHOPS, expect, read, require
from verify_quality import distribution


HEADER = "profile,day,wallet,missed,style,test,n_offer,s_offer,swap,rotation,menu,pick,scores,ms,input,output"
STYLES = ("price", "balance", "priceClassic", "priceCurrent", "shortForm")
TESTS = ("pair", "bare", "buy")
SLOTS = 8 * len(TESTS)
CALLS = SLOTS * len(STYLES)


def load():
    return read("price-menu.csv", HEADER), cash.profiles()


def schedule(j):
    step = 17 if j % 2 == 0 else -17
    for k in range(CALLS):
        style, slot = divmod((13*j + step*k) % CALLS, SLOTS)
        yield STYLES[style], TESTS[slot//8], slot % 8


def verify(rows, cases):
    """Rebuild exported inputs. Exact prompt text and other loan facts require checking the runner."""
    require(cases == cash.profiles() and len(cases) == 24 and len(rows) == CALLS*len(cases),
            "incomplete menu comparison")
    fields, stream, panel = set(HEADER.split(",")), iter(rows), {}
    for j, c in enumerate(cases):
        for style, test, a in schedule(j):
            row = next(stream)
            tag = f"menu row {len(panel)+2}"
            require(isinstance(row, dict) and row.keys() == fields and all(isinstance(v, str) for v in row.values()),
                    f"{tag}: malformed record")
            wallet = c.wallet if style in cash.STYLES else (0, 1, 3, 5)[j % 4]
            north, south = (6, 8) if a < 4 else (8, 6)
            swap, rotation = (a//2) % 2, a % 2
            decode = dict(zip(SHOPS[::-1] if swap else SHOPS, SHOPS))
            if test == "pair":
                decode["wait"] = "wait"
            labels = tuple(decode)
            menu = labels[rotation:] + labels[:rotation]
            expect(row, tag, profile=j, day=c.day, wallet=wallet, missed=c.missed, style=style, test=test,
                   n_offer=north, s_offer=south, swap=swap, rotation=rotation, menu="/".join(menu))
            raw = distribution(row, menu, labels, tag)
            scores = {decode[k]: v for k, v in raw.items()}
            panel[c, style, test, a] = cash.Decision(decode[row["pick"]], scores, row["pick"],
                                                     int(row["ms"]), int(row["input"]), int(row["output"]))
    require(len(panel) == len(rows), "duplicate or missing menu result")
    return panel


def drift(cases, panel, original):
    """Skip the four equal-price slots after each block of eight published cash decisions."""
    for style in cash.STYLES:
        for test, offset in (("pair", 0), ("buy", 12)):
            changes = []
            for c in cases:
                for a in range(8):
                    old = original[c, style, offset+a].choice
                    new = panel[c, style, test, a].choice
                    if old != new:
                        changes.append((c.profile, a, old, new))
            yield style, test, changes


def summary(cases, panel, style, test):
    out = Counter()
    for c in cases:
        out.update(diagnose([panel[c, style, test, a] for a in range(8)]))
    require(out["cheap"] + out["costly"] + out["wait"] == 8*len(cases), "unclassified decision")
    return out


def transitions(cases, panel, style, before, after):
    """Keep both seller-switch directions and both destinations of a former wait."""
    def outcome(c, test, a):
        pick = panel[c, style, test, a].choice
        return "wait" if pick == "wait" else "cheap" if pick == SHOPS[a//4] else "costly"
    return Counter((outcome(c, before, a), outcome(c, after, a)) for c in cases for a in range(8))


def report(cases, panel, original, detail=False):
    ms = sorted(a.ms for a in panel.values())
    known = [a for a in panel.values() if a.input >= 0]
    print(f"{len(ms)} calls, {sum(ms)} ms total service, median {median(ms):g} ms, p95 {ms[ceil(.95*len(ms))-1]} ms")
    print(f"Usage on {len(known)} calls, {sum(a.input for a in known)} input, {sum(a.output for a in known)} output")
    for style, test, changes in drift(cases, panel, original):
        print(f"Published cash to replay {style} {test}, {len(changes)}/{8*len(cases)} changed actions")
        if detail:
            for j, a, old, new in changes:
                print(f"  profile {j}, unequal-price slot {a}, {old} -> {new}")

    print("Perfect = cheaper on all eight calls in a profile. Counts include waits.")
    print("Each order or label comparison uses 96 matched pairs. Flips distinguish store changes from waiting.")
    print("Style          test  cheap costly wait  perfect  order store/wait  label store/wait  cheaper first/last")
    for style in STYLES:
        for test in TESTS:
            m = summary(cases, panel, style, test)
            print(f"{style:14} {test:4} {m['cheap']:5} {m['costly']:6} {m['wait']:4}  {m['perfect']:3}/24"
                  f"       {m['order_seller_flip']:3}/{m['order_borrow_flip']:<3}"
                  f"           {m['labels_seller_flip']:3}/{m['labels_borrow_flip']:<3}"
                  f"             {m['first_cheap']:3}/{m['last_cheap']:<3}")
    print("Pair to bare removes waiting. Bare to buy adds the purchase instruction.")
    print("Matched decisions per row 192. C = cheap, E = expensive, W = wait.")
    print("Style          change        C->C  E->E  C->E  E->C  W->C  W->E")
    for style in STYLES:
        for before, after in zip(TESTS, TESTS[1:]):
            counts = transitions(cases, panel, style, before, after)
            cells = [counts["cheap", "cheap"], counts["costly", "costly"],
                     counts["cheap", "costly"], counts["costly", "cheap"],
                     counts["wait", "cheap"], counts["wait", "costly"]]
            require(sum(cells) == 8*len(cases), "unexpected wait in a purchase menu")
            print(f"{style:14} {before+'->'+after:12}", " ".join(f"{v:5}" for v in cells))
    print("Profiles repeat across contrasts. These scripted decisions settle no purchases.")


def test_denials(rows, cases, original):
    count = 0

    def reject(bad):
        nonlocal count
        try:
            verify(bad, cases)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted damaged comparison {count+1}")

    def change(i, **fields):
        reject(rows[:i] + [dict(rows[i], **fields)] + rows[i+1:])

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    reject(rows[CALLS:2*CALLS] + rows[:CALLS] + rows[2*CALLS:])
    for key in rows[0]:
        change(0, **{key: "-2"})
    for fields in (dict(extra="0"), dict(pick=None), dict(ms="20000"), dict(input="-1", output="0"),
                   dict(input=str(2**31)), dict(n_offer="6", s_offer="6"), dict(menu="north/south")):
        change(0, **fields)
    for scores in ("1", "nan/0/1", "1.1/-0.1/0", "0.9997/0/0", "0/1/0"):
        change(0, scores=scores, pick="north")
    for test in TESTS:
        i = next(i for i, r in enumerate(rows) if r["style"] == "shortForm" and r["test"] == test
                 and r["swap"] == r["rotation"] == "1")
        change(i, wallet="8")
        change(i, swap="0")
        change(i, rotation="0")
        change(i, test="bare" if test != "bare" else "buy")
        if test != "pair":
            change(i, pick="wait")

    # A price-following buyer must be unaffected by both label and order changes.
    fixture = []
    for row in rows:
        shop = "north" if row["n_offer"] == "6" else "south"
        if row["swap"] == "1":
            shop = "south" if shop == "north" else "north"
        scores = "/".join(str(int(label == shop)) for label in row["menu"].split("/"))
        fixture.append(dict(row, pick=shop, scores=scores))
    panel = verify(fixture, cases)
    for style in STYLES:
        for test in TESTS:
            m = summary(cases, panel, style, test)
            require(m["perfect"] == 24 and m["order_same"] == m["labels_same"] == 96, "wrong seller")
        require(transitions(cases, panel, style, "bare", "buy") == {("cheap", "cheap"): 192},
                "false price switch")
    for c in cases:
        for style in cash.STYLES:
            for a in range(8):
                panel[c, style, "pair", a] = original[c, style, a]
                panel[c, style, "buy", a] = original[c, style, 12+a]
    require(not any(d[-1] for d in drift(cases, panel, original)), "spurious endpoint drift")
    for style in cash.STYLES:
        for test in ("pair", "buy"):
            key = cases[0], style, test, 7
            answer = panel[key]
            other = "north" if answer.choice != "north" else "south"
            panel[key] = answer._replace(choice=other)
    require([len(d[-1]) for d in drift(cases, panel, original)] == [1]*4, "missed endpoint drift")
    for a, choice in enumerate(("wait", "wait", "south", "north")):
        key = cases[0], "shortForm", "pair", a
        panel[key] = panel[key]._replace(choice=choice)
    for a in (1, 3):
        key = cases[0], "shortForm", "bare", a
        panel[key] = panel[key]._replace(choice="south")
    changes = transitions(cases, panel, "shortForm", "pair", "bare")
    require(changes == {("wait", "cheap"): 1, ("wait", "costly"): 1, ("costly", "cheap"): 1,
                        ("cheap", "costly"): 1, ("cheap", "cheap"): 188}, "misclassified menu changes")
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check price-following controls and damaged records")
    parser.add_argument("--detail", action="store_true", help="list changed cash endpoint choices")
    args = parser.parse_args()
    prior, profiles = cash.load()
    original = cash.verify(prior, profiles)
    rows, cases = load()
    panel = verify(rows, cases)
    report(cases, panel, original, args.detail)
    if args.test:
        print(test_denials(rows, cases, original), "damaged sets rejected and controls passed")
