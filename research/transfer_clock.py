"""Exploratory disclosure check at the eight-minute route. Only the receiving shop answers."""
import argparse
import base64
import csv
import hashlib
from collections import Counter
from itertools import product, permutations
from pathlib import Path
from random import Random

from transfer_design import (HERE, RAW, Trial, decode, formats, prompt, recorded,
                             read, require, expect, distribution)
from transfer_results import conditional, timing

SEED = 20270105
ARMS = ("departure", "arrival", "margin")
FIELDS = RAW + ",seller,quote,menu,mapping,arm,action"


def schedule():
    rng = Random(SEED)
    blocks = []
    orders = list(permutations(ARMS))
    for seller, quote in product("NS", ("two", "three")):
        pool = orders * 6
        rng.shuffle(pool)
        for menu, mapping in formats("response"):
            t = Trial(seller, 2, 8, "response", quote, menu, mapping)
            blocks.append([(t, arm) for arm in pool.pop()])
    rng.shuffle(blocks)
    return [x for block in blocks for x in block]


def render(t, arm):
    text = prompt(t)
    if arm == "departure":
        return text
    old = "A direct deal leaves at minute 1. A counteroffer leaves at minute 4."
    require(text.count(old) == 1, "lost clock")
    text = text.replace(old, "A direct deal arrives at minute 9. A counteroffer arrives at minute 12.")
    if arm == "margin":
        gain = 1 if t.context == "two" else 0
        insert = (f"If dispatched, your cash change is +{gain} buying directly or -3 after a counteroffer. "
                  "Passing changes your cash by 0.")
        parts = text.splitlines()
        parts.insert(-3, insert)
        text = "\n".join(parts)
    return text


def plan():
    for i, (t, arm) in enumerate(schedule(), 1):
        data = base64.b64encode(render(t, arm).encode("ascii")).decode()
        yield f"{i}\t0\tresponse\t{t.context}\t{t.mapping}\t{data}\n"


def verify(rows, raw=False):
    out = {}
    require(len(rows) == 432, "missing answers")
    for i, ((t, arm), row) in enumerate(zip(schedule(), rows), 1):
        tag = f"request {i}"
        require(row.keys() == set((RAW if raw else FIELDS).split(",")) and
                all(isinstance(v, str) for v in row.values()), "invalid columns")
        status, ms = row["status"], int(row["ms"])
        inp, generated = int(row["input"]), int(row["output"])
        expect(row, tag, index=i, slot=i, labels="a/b/c", input=inp, output=generated, ms=ms,
               text_sha256=hashlib.sha256(render(t, arm).encode("ascii")).hexdigest())
        require(status in ("ok", "error", "invalid", "late") and ms >= 0 and
                (ms >= 20000) == (status == "late") and
                ((0 < inp < 2**31 and generated == 0) or (status != "ok" and inp == generated == -1)),
                "status, clock or usage")
        if status == "ok":
            distribution(row, tuple("abc"), tuple("abc"), tag)
            action = decode(t, row["pick"])
        else:
            expect(row, tag, pick="-", scores="-")
            action = "error"
        meta = dict(seller=t.seller, quote=t.context, menu=t.menu, mapping=t.mapping, arm=arm, action=action)
        if not raw:
            expect(row, tag, **meta)
        out[t, arm] = {**row, **meta}
    return out


def report(panel):
    original = conditional(recorded())
    print("All receiver questions", timing(list(panel.values())))
    for quote in ("three", "two"):
        keys = [t for t, a in panel if t.context == quote and a == "departure"]
        probes = [original[tuple(t)] for t in keys]
        fresh = [panel[t, "departure"] for t in keys]
        require(all(a["text_sha256"] == b["text_sha256"] for a, b in zip(probes, fresh)), "control drift")
        print(quote, "valid repeated actions and score vectors",
              sum(a["status"] == b["status"] == "ok" and a["action"] == b["action"] and
                  a["scores"] == b["scores"] for a,b in zip(probes,fresh)), "of", len(keys))
        for arm in ARMS:
            rows = [panel[t, arm] for t in keys]
            print(quote, arm, dict(Counter(r["action"] for r in rows)), timing(rows))
            print("By seller", {s: dict(Counter(r["action"] for r in rows if r["seller"] == s)) for s in "NS"})
        print("Matched choices", dict(Counter(tuple(panel[t, a]["action"] for a in ARMS) for t in keys)))


def tests():
    seq = schedule()
    require(len(set(seq)) == 432 and all(len(set(t for t, _ in seq[i:i+3])) == 1
            for i in range(0, len(seq), 3)), "broken pair")
    for seller, quote in product("NS", ("two", "three")):
        orders = Counter(tuple(a for _, a in seq[i:i+3]) for i in range(0, len(seq), 3)
                         if seq[i][0].seller == seller and seq[i][0].context == quote)
        require(len(orders) == 6 and set(orders.values()) == {6}, "arm order imbalance")
    rows = []
    for i, (t, arm) in enumerate(seq, 1):
        text = render(t, arm)
        require(text.splitlines()[-3:] == prompt(t).splitlines()[-3:], "menu drift")
        pick = t.mapping[0]
        rows.append(dict(index=str(i), slot=str(i), labels="a/b/c", status="ok", pick=pick, ms="1",
                         text_sha256=hashlib.sha256(text.encode("ascii")).hexdigest(),
                         scores="/".join(str(int(k == pick)) for k in "abc"), input="123", output="0"))
    exported = list(verify(rows, True).values())
    require(all(r["action"] == "buy" for r in verify(exported).values()), "bad decoding")
    for k in exported[0]:
        try:
            verify([dict(exported[0], **{k:"!"})] + exported[1:])
        except ValueError:
            continue
        raise AssertionError("accepted damaged " + k)
    print("432 prompts checked, all three conditions balanced within seller and quote")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test", action="store_true")
    p.add_argument("--prepare", type=Path)
    p.add_argument("--ingest", type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print(hashlib.sha256(data).hexdigest())
    if args.ingest:
        with args.ingest.open(encoding="ascii", newline="") as f:
            reader = csv.DictReader(f, strict=True)
            require(reader.fieldnames == RAW.split(","), "wrong columns")
            panel = verify(list(reader), True)
        with (HERE / "transfer-clock.csv").open("x", encoding="ascii", newline="") as f:
            w = csv.DictWriter(f, FIELDS.split(","), lineterminator="\n")
            w.writeheader()
            w.writerows(panel.values())
    if not args.test and not args.prepare:
        report(verify(read("transfer-clock.csv", FIELDS)))
