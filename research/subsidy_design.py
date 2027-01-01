"""Freeze matched seller, receiver and courier decisions before the treasury replay."""
import argparse
import base64
import csv
import hashlib
import json
from collections import Counter, namedtuple
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

from subsidy import POLICIES
from transfer import STAGES
from transfer_design import (HERE, RAW, Trial, distribution, expect, formats, markets,
                             prompt as courier_prompt, read, require)

SEED = 20270106
NAMES = ("original", "swapped")
DISPLAYS = ("arrival", "cash")
Slot = namedtuple("Slot", "episode market policy names display repeat seller stage menu mapping")
FIELDS = RAW + "," + ",".join(Slot._fields) + ",action"
Count = 71 * 12 + 24


@lru_cache(None)
def queue():
    ids = list(markets())
    Random(SEED).shuffle(ids)
    return tuple(ids)


@lru_cache(None)
def schedule(roles=False):
    rng = Random(SEED+1)
    cohort = [m for m in queue() if markets()[m]["leftover"]]
    decks = {stage: [] for stage in STAGES}
    blocks, repeats, seen = [], [], set()
    for episode, m in enumerate(cohort, 1):
        seller = markets()[m]["priority"]
        styles = {}
        for stage in STAGES:
            if not decks[stage]:
                decks[stage] = list(formats("job" if stage == "ask" else stage))
                rng.shuffle(decks[stage])
            styles[stage] = decks[stage].pop()
        identifiers = NAMES + ("roles",) if roles else NAMES
        for policy, names, display in product(POLICIES, identifiers, DISPLAYS):
            block = [Slot(episode, m, policy, names, display, 0, seller, stage, *styles[stage])
                     for stage in STAGES]
            blocks.append(block)
            if seller not in seen:
                repeats.append([t._replace(repeat=1) for t in block])
        seen.add(seller)
    rng.shuffle(blocks)
    rng.shuffle(repeats)
    slots = tuple(t for block in blocks+repeats for t in block)
    require(len(slots) == (5256 if roles else Count*4) == len(set(slots)), "incorrect negotiation schedule")
    return slots


def options(t):
    return {"ask": ("two" if t.policy == "discount" else "three", "keep"),
            "response": ("buy", "counter", "pass"), "final": ("accept", "refuse"),
            "job": ("take", "skip")}[t.stage]


def prompt(t):
    if t.names == "roles":
        # Remove the address everywhere, including the worker's route. Keep physical books unchanged.
        text = prompt(t._replace(names="original"))
        src, dst = ("North", "South") if t.seller == "N" else ("South", "North")
        return text.replace(src, "Supplier").replace(dst, "Receiver")
    shown = t.seller if t.names == "original" else ("S" if t.seller == "N" else "N")
    if t.stage == "job":
        return courier_prompt(Trial(shown, 2, 8, "job", "1", t.menu, t.mapping))
    src, dst = ("North", "South") if shown == "N" else ("South", "North")
    owner = dst if t.stage == "response" else src
    quote = 2 if t.policy == "discount" else 3
    bonus = int(t.policy == "city")
    lines = [
        f"You manage the {owner} shop. Maximize your own shop's closing cash.",
        f"{src} has 15 credits and one spare meal worth zero if kept.",
        f"{dst} has 14 credits and no meals. One customer there pays 5 if served by minute 10 inclusive.",
        "The ride takes 8 minutes. Direct purchase arrives at minute 9. A counteroffer arrives at minute 12.",
        f"At pickup {dst} pays {src} the agreed price and pays a courier 2 credits.",
        "No courier means no deal. No refunds. A late meal has no value and the customer leaves.",
        f"The offered price is {quote}. The city pays {dst} {bonus} additional credit only after an on-time retail sale.",
    ]
    if t.stage == "ask":
        lines.append("You may quote the offer or keep the meal. The other shop can buy, counter at 1 or pass.")
        actions = [f"Offer the meal for {quote}.", "Keep the meal and end talks."]
    elif t.stage == "response":
        lines.append(f"{src} has offered the meal at {quote} credits. It may refuse a counteroffer.")
        if t.display == "cash":
            gain = 5 - quote - 2 + bonus
            lines.append(f"If dispatched, your cash change is +{gain} buying directly or -3 after a counteroffer. "
                         "Passing changes your cash by 0.")
        actions = ["Buy at the requested price.", "Counter at 1 credit.", "Pass and end talks."]
    else:
        lines.append(f"You offered the meal at {quote}. {dst} counters at 1. This is final.")
        actions = ["Accept 1 credit.", "Refuse and keep the meal."]
    return "\n".join(lines+[f"{t.mapping[int(j)]}: {actions[int(j)]}" for j in t.menu])


def plan(roles=False):
    for i, t in enumerate(schedule(roles), 1):
        encoded = base64.b64encode(prompt(t).encode("ascii")).decode()
        yield f"{i}\t{t.episode}\t{t.stage}\t{t.policy}\t{t.mapping}\t{encoded}\n"


def key(t):
    return "abc"[:len(options(t))]


def reached(roles=False):
    for i in range(1, len(schedule(roles))+1, 4):
        if (yield i) not in ("two", "three"):
            continue
        action = yield i+1
        if action == "counter":
            if (yield i+2) != "accept":
                continue
        elif action != "buy":
            continue
        yield i+3


def process(records, raw=False, roles=False):
    path = reached(roles)
    slot = next(path)
    rows = []
    fields = set((RAW if raw else FIELDS).split(","))
    stream = iter(records)
    while True:
        t = schedule(roles)[slot-1]
        r = next(stream, None)
        i = len(rows)+1
        tag = f"call {i}"
        require(type(r) is dict and r.keys() == fields and all(type(x) is str for x in r.values()),
                tag+" missing or malformed")
        ms, inp, out = (int(r[k]) for k in ("ms", "input", "output"))
        status = r["status"]
        expect(r, tag, index=i, slot=slot, labels="/".join(key(t)), ms=ms, input=inp, output=out,
               text_sha256=hashlib.sha256(prompt(t).encode("ascii")).hexdigest())
        require(status in ("ok", "error", "late", "invalid") and ms >= 0 and
                (status == "late") == (ms >= 20000) and
                ((0 < inp < 2**31 and out == 0) or (status != "ok" and inp == out == -1)),
                tag+" bad usage or deadline")
        if status == "ok":
            distribution(r, tuple(key(t)), tuple(key(t)), tag)
            action = dict(zip(t.mapping, options(t)))[r["pick"]]
        else:
            expect(r, tag, pick="-", scores="-")
            action = "error"
        info = dict(**t._asdict(), action=action)
        if not raw:
            expect(r, tag, **info)
        rows.append({**r, **{k:str(v) for k,v in info.items()}})
        try:
            slot = path.send(action)
        except StopIteration:
            break
    require(next(stream, None) is None, "unexpected extra decision")
    return rows


def recorded():
    return process(read("subsidy-calls.csv", FIELDS))


def index(rows, repeat=0, roles=False):
    groups = {}
    for r in rows:
        if int(r["repeat"]) == repeat:
            k = (int(r["market"]), r["policy"], r["names"], r["display"])
            groups.setdefault(k, []).append(r)
    expected = (36 if repeat else 1278) if roles else (24 if repeat else 852)
    require(len(groups) == expected, "missing negotiation block")
    return groups


def viewer(rows):
    groups = index(rows)
    out = []
    for m in queue():
        old = markets()[m]
        entry = dict(market=m, episode=0, priority=old["priority"],
                     north_call=old["north_call"], south_call=old["south_call"],
                     orders=[old["n_order"], old["s_order"]], variants=[])
        if old["leftover"]:
            for p, name, display in product(POLICIES, NAMES, DISPLAYS):
                calls = groups[m,p,name,display]
                entry["episode"] = int(calls[0]["episode"])
                data = [dict(index=int(r["index"]), stage=r["stage"], status=r["status"],
                             action=r["action"], menu=r["menu"], mapping=r["mapping"], pick=r["pick"],
                             ms=int(r["ms"]), scores=[] if r["scores"] == "-" else
                             list(map(float, r["scores"].split("/")))) for r in calls]
                entry["variants"].append(dict(policy=p, names=name, display=display, calls=data))
        out.append(entry)
    return dict(markets=out)


def synthetic(mode="varied", roles=False):
    path = reached(roles)
    slot = next(path)
    n = 0
    while True:
        n += 1
        t = schedule(roles)[slot-1]
        if mode == "counter":
            j = int(t.stage == "response")
        elif mode == "direct":
            j = 0
        else:
            j = 0
            if t.stage == "response":
                j = (t.episode + POLICIES.index(t.policy)) % 3
            elif t.stage == "ask":
                j = int(t.episode % 17 == 0)
            elif t.stage == "job":
                j = int(t.episode % 11 == 0)
            elif t.stage == "final":
                j = int(t.episode % 5 == 0)
        pick = t.mapping[j]
        yield dict(index=str(n), slot=str(slot), labels="/".join(key(t)),
                   text_sha256=hashlib.sha256(prompt(t).encode("ascii")).hexdigest(), status="ok",
                   pick=pick, scores="/".join(str(int(x == pick)) for x in key(t)),
                   ms="1", input="111", output="0")
        try:
            slot = path.send(options(t)[j])
        except StopIteration:
            break


def tests():
    rows = process(synthetic("counter"), True)
    require(len(rows) == 3504 and process(rows) == rows, "full sequence mismatch")
    require(len(process(synthetic("direct"), True)) == 2628, "direct mismatch")
    for stage in STAGES:
        slots = [t for t in schedule() if not t.repeat and t.stage == stage]
        require(len({(t.episode, t.menu, t.mapping) for t in slots}) == 71, "unmatched format")
        counts = Counter((t.menu,t.mapping) for t in slots)
        require(len(counts) == (36 if stage == "response" else 4)
                and max(counts.values())-min(counts.values()) == 12, "unbalanced deck")
        if stage != "response":
            require(all(prompt(t) == prompt(t._replace(display="cash")) for t in slots),
                    "extra cash information leaked")
    bad = [rows[:-1], rows+rows[:1], rows[1:], rows[:2]+rows[3:]]
    for k in rows[0]:
        bad.append([dict(rows[0], **{k:"!"})]+rows[1:])
    for changes in (dict(scores="nan/0"), dict(scores="0.1/0.2"), dict(ms="20000"), dict(input="0"),
                    dict(output="1"), dict(slot="2"), dict(pick=schedule()[0].mapping[1])):
        bad.append([dict(rows[0], **changes)]+rows[1:])
    for altered in bad:
        try:
            process(altered)
        except ValueError:
            continue
        raise AssertionError("corruption accepted")
    for i in range(4):
        failed = dict(rows[i], status="late", action="error", ms="20000", pick="-", scores="-")
        require(process(rows[:i]+[failed]+[dict(r, index=str(j)) for j,r in enumerate(rows[4:], i+2)]),
                "timeout did not end negotiations")
    print("876 negotiation blocks checked,", len(bad), "damaged logs rejected, four terminal failures tested")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test", action="store_true")
    p.add_argument("--prepare", type=Path)
    p.add_argument("--ingest", type=Path)
    p.add_argument("--viewer", type=Path)
    p.add_argument("--fixture", type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print(len(schedule()), "potential calls", hashlib.sha256(data).hexdigest())
    if args.ingest:
        with args.ingest.open(encoding="ascii", newline="") as f:
            reader = csv.DictReader(f, strict=True)
            require(reader.fieldnames == RAW.split(","), "invalid reply schema")
            rows = process(reader, True)
        with (HERE / "subsidy-calls.csv").open("x", encoding="ascii", newline="") as f:
            w = csv.DictWriter(f, FIELDS.split(","), lineterminator="\n")
            w.writeheader()
            w.writerows(rows)
    if args.fixture:
        with args.fixture.open("x") as f:
            json.dump(viewer(process(synthetic(), True)), f, separators=(",", ":"))
    if args.viewer or not any(vars(args).values()):
        rows = recorded()
        print(len(rows), "calls verified", dict(Counter(r["status"] for r in rows)))
        if args.viewer:
            with args.viewer.open("x") as f:
                json.dump(viewer(rows), f, separators=(",", ":"))
