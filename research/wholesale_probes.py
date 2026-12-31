"""Audit isolated wholesale bids. No probe is a market order or a settlement."""
import argparse
import csv
from collections import Counter
from itertools import product
from math import ceil
from pathlib import Path
from statistics import median


PROBES = "variant,shop,cash,stock,sold,revenue,quote,counter,menu,pick,choice,ms,input,output"
VARIANTS = ("base", "rotate", "rename", "repeat")
PRICES = (3, 5, 7)
RENAME = {"take": "accept", "revise": "counter", "pass": "reject"}
STATES = tuple(product((0, 1), (48, 120), (0, 3), (0, 1)))  # shop, cash, stock, counter allowed


def read(stream):
    reader = csv.DictReader(stream, strict=True)
    if reader.fieldnames != PROBES.split(","):
        raise ValueError("wrong wholesale probe columns")
    return list(reader)


def verify(rows):
    """Rebuild the complete export grid in execution order, including labeled menus."""
    fields = set(PROBES.split(","))
    cases = product(VARIANTS, (0, 1), (48, 120), (0, 3), PRICES, (0, 1))
    if len(rows) != 192:
        raise ValueError(f"expected 192 isolated bids, got {len(rows)}")
    panel = {}
    for i, (r, case) in enumerate(zip(rows, cases), 2):
        variant, shop, cash, stock, quote, counter = case
        if not isinstance(r, dict) or r.keys() != fields or not all(isinstance(v, str) for v in r.values()):
            raise ValueError(f"row {i}: malformed probe")
        labels = ("accept", "counter", "reject") if counter else ("accept", "reject")
        if variant == "rotate":
            labels = labels[1:] + labels[:1]
        elif variant == "rename":
            labels = ("take", "revise", "pass") if counter else ("take", "pass")
        expected = dict(variant=variant, shop=shop, cash=cash, stock=stock, sold=12, revenue=72,
                        quote=quote, counter=counter, menu="/".join(labels))
        for key, value in expected.items():
            if r[key] != str(value):
                raise ValueError(f"row {i}: expected {key}={value}, got {r[key]!r}")
        if r["pick"] not in labels or r["choice"] != RENAME.get(r["pick"], r["pick"]):
            raise ValueError(f"row {i}: unavailable label or incorrect normalized bid")
        raw = r["ms"], r["input"], r["output"]
        ms, inp, out = map(int, raw)
        if (tuple(map(str, (ms, inp, out))) != raw or not 0 <= ms < 20000 or
                not ((inp, out) == (-1, -1) or 0 <= inp < 2**31 and 0 <= out < 2**31)):
            raise ValueError(f"row {i}: invalid latency or token usage")
        panel[variant, (shop, cash, stock, counter), quote] = r["choice"]
    return panel


def compare(panel, counter=None):
    """Compare normalized actions with every other economic input held fixed."""
    states = [s for s in STATES if counter is None or s[-1] == counter]
    changed = sum(panel["base", s, 3] != panel["base", s, 7] for s in states)
    results = {"3 vs 7": (changed, len(states))}
    for v in VARIANTS[1:]:
        changed = sum(panel["base", s, p] != panel[v, s, p] for s in states for p in PRICES)
        results[v] = changed, len(states) * len(PRICES)
    return results


def report(rows, panel):
    ms = sorted(int(r["ms"]) for r in rows)
    print(f"{len(rows)} isolated bids, median {median(ms):g} ms, p95 {ms[ceil(.95 * len(ms)) - 1]} ms")
    known = [r for r in rows if r["input"] != "-1"]
    print(f"Usage reported on {len(known)}/{len(rows)} calls")
    if known:
        print("Reported tokens", sum(int(r["input"]) for r in known), "input,",
              sum(int(r["output"]) for r in known), "output")
    print("Changed normalized bids / matched comparisons")
    print("3 vs 7 uses base bids. Rotate, rename and repeat compare to base at each of the three quotes.")
    print("Offer".ljust(18), *(f"{key:>11}" for key in compare(panel)))
    groups = (("Accept or reject", 0), ("Counter allowed", 1), ("All", None))
    for name, counter in groups:
        counts = [f"{n}/{d}" for n, d in compare(panel, counter).values()]
        print(name.ljust(18), *(f"{value:>11}" for value in counts))
    print("Base counts by quote, in accept / counter / reject order")
    for name, counter in groups:
        for price in PRICES:
            counts = Counter(panel["base", s, price] for s in STATES if counter is None or s[-1] == counter)
            print(name.ljust(18), price, "  ", "/".join(str(counts[k]) for k in ("accept", "counter", "reject")))
    print("Matched comparisons reuse states. The repeat is a single check per bid.")


def test_denials(rows):
    count = 0

    def reject(bad):
        nonlocal count
        try:
            verify(bad)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    def change(i, **fields):
        reject(rows[:i] + [dict(rows[i], **fields)] + rows[i + 1:])

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    reject(rows[:48] + rows[:48] + rows[96:])
    for key in rows[0]:
        change(0, **{key: "-2"})
    for fields in (dict(extra="0"), dict(shop=None), dict(ms="20000"), dict(ms="01"),
                   dict(input="-1", output="0"), dict(input="0", output="-1"),
                   dict(input=str(2**31)), dict(output=str(2**31)), dict(pick="counter", choice="counter")):
        change(0, **fields)
    change(48, menu="accept/reject")
    change(49, menu="counter/accept/reject")
    change(96, pick="accept", choice="accept")
    change(97, pick="revise", choice="reject")
    change(144, variant="base")
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject deliberately corrupted probes")
    parser.add_argument("--pilot", action="store_true", help="read pre-amendment buyer prompts")
    args = parser.parse_args()
    root = Path(__file__).parent
    if args.pilot:
        root = root / "wholesale-pilot"
    with (root / "wholesale-probes.csv").open(encoding="utf-8-sig", newline="") as stream:
        rows = read(stream)
    panel = verify(rows)
    report(rows, panel)
    if args.test:
        print(test_denials(rows), "damaged probe sets rejected")
