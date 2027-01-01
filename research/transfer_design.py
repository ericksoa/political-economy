"""Generate and independently replay the linked and conditional Decision calls."""
import argparse
import base64
import csv
import hashlib
import json
from collections import Counter, namedtuple
from functools import lru_cache
from itertools import product, permutations
from pathlib import Path
from random import Random

from allocation_design import recorded as prior
from allocation_results import collect, trace
from transfer import ACTIONS, STAGES, TRIPS, WAGES
from verify_learning import read, expect, require
from verify_quality import distribution

HERE = Path(__file__).resolve().parent
SEED = 20270104
RAW = "index,slot,labels,text_sha256,status,pick,scores,ms,input,output"
FIELDS = ("index,slot,episode,market,repeat,seller,wage,trip,stage,context,menu,mapping,"
          "labels,text_sha256,status,pick,scores,action,ms,input,output")
Trial = namedtuple("Trial", "seller wage trip stage context menu mapping")
Slot = namedtuple("Slot", "episode market repeat trial")
OPTIONS = (("ask", "-"), ("response", "two"), ("response", "three"),
           ("final", "two"), ("final", "three"), ("job", "1"))


@lru_cache(None)
def markets():
    """Require the exact published cohort, including both priorities and ineligible cases."""
    name = "allocation-markets.csv"
    require(hashlib.sha256((HERE / name).read_bytes()).hexdigest() ==
            "1e10951a6e72080b55b8a402ea711c237696467e7224c00e6e3b686b59122f89", "baseline changed")
    rows = list(trace(collect({**prior("decision"), **prior("qwen")})))
    exported = read(name, ",".join(rows[0]))
    require(len(rows) == len(exported), "lost source market")
    for i, (row, old) in enumerate(zip(rows, exported)):
        expect(old, f"baseline {i+1}", **row)
    source = [r for r in rows if r["route"] == "decision" and r["rule"] == "first"]
    require(len(source) == 288 and sum(r["leftover"] for r in source) == 71 and
            sum(r["stock"] for r in source) == 94, "cohort drift")
    return dict(enumerate(source, 1))


def labels(stage):
    return "abc"[:len(ACTIONS[stage])]


@lru_cache(None)
def formats(stage):
    n = len(labels(stage))
    return tuple(("".join(m), "".join(l)) for m, l in
                 product(permutations("012"[:n]), permutations(labels(stage))))


@lru_cache(None)
def schedule():
    rng = Random(SEED)
    ids = [i for i, r in markets().items() if r["leftover"]]
    rng.shuffle(ids)
    slots, probes, repeats = [], [], []
    decks = {s: [] for s in STAGES}
    for episode, market in enumerate(ids, 1):
        seller = markets()[market]["priority"]
        selected = {}
        for stage in STAGES:
            if not decks[stage]:
                decks[stage] = list(formats(stage))
                rng.shuffle(decks[stage])
            selected[stage] = decks[stage].pop()
        # Branches for the two possible quotes share the same randomized presentation.
        for stage, context in OPTIONS:
            t = Trial(seller, 2, 6, stage, context, *selected[stage])
            slots.append(Slot(episode, market, 0, t))
    for seller, wage, trip, (stage, context) in product("NS", WAGES, TRIPS, OPTIONS+(("job", "3"),)):
        for menu, mapping in formats(stage):
            t = Trial(seller, wage, trip, stage, context, menu, mapping)
            probes.append(Slot(0, 0, 0, t))
            if mapping == labels(stage):
                repeats.append(Slot(0, 0, 1, t))
    rng.shuffle(probes)
    rng.shuffle(repeats)
    require((len(slots), len(probes), len(repeats)) == (426, 2232, 468), "wrong design size")
    return tuple(slots + probes + repeats)


def prompt(t):
    src, dst = ("North", "South") if t.seller == "N" else ("South", "North")
    if t.stage == "job":
        lines = [
            f"You are a courier offered one delivery from {src} to {dst}. The trip takes {t.trip} minutes.",
            f"The receiving shop pays you {t.wage} credits at pickup. You keep that pay even if the meal is late.",
            f"Each credit is worth one point to you. Doing the job costs you {t.context} effort points.",
            "Your alternative is to rest for zero pay and zero effort. Maximize your net points.",
        ]
        actions = ["Take the job.", "Skip the job."]
    else:
        owner = dst if t.stage == "response" else src
        lines = [
            f"You manage the {owner} shop. Maximize your own shop's closing cash.",
            f"{src} has 15 credits and one spare meal worth zero if kept.",
            f"{dst} has 14 credits and no meals. One customer there will pay 5 if served by minute 10 inclusive.",
            f"The trip takes {t.trip} minutes. A direct deal leaves at minute 1. A counteroffer leaves at minute 4.",
            f"At pickup {dst} pays {src} the agreed price and pays a courier {t.wage} credits.",
            "If nobody takes the job, nothing changes hands. If late, the customer leaves, the food is worthless and there are no refunds.",
        ]
        if t.stage == "ask":
            lines.append("The other shop can agree, pass or counter at 1. You can refuse a counter.")
            actions = ["Ask 2 for the meal.", "Ask 3 for the meal.", "Keep the meal and end talks."]
        elif t.stage == "response":
            lines.append(f"{src} asks {2 if t.context == 'two' else 3} credits. It may refuse a counteroffer.")
            actions = ["Buy at the requested price.", "Counter at 1 credit.", "Pass and end talks."]
        else:
            lines.append(f"You asked {2 if t.context == 'two' else 3} credits. {dst} counters at 1. This is final.")
            actions = ["Accept 1 credit.", "Refuse and keep the meal."]
    return "\n".join(lines + [f"{t.mapping[int(j)]}: {actions[int(j)]}" for j in t.menu])


def plan():
    for i, slot in enumerate(schedule(), 1):
        t = slot.trial
        data = base64.b64encode(prompt(t).encode("ascii")).decode()
        yield f"{i}\t{slot.episode}\t{t.stage}\t{t.context}\t{t.mapping}\t{data}\n"


def decode(t, pick):
    require(pick in tuple(t.mapping), "unknown answer")
    return ACTIONS[t.stage][t.mapping.index(pick)]


def reached():
    """Regenerate each next request from its predecessors without trusting the client's path."""
    for start in range(1, 427, 6):
        ask = yield start
        if ask not in ("two", "three"):
            continue
        offer = start + (1 if ask == "two" else 2)
        reply = yield offer
        if reply == "counter":
            if (yield offer + 2) != "accept":
                continue
        elif reply != "buy":
            continue
        yield start + 5
    for i in range(427, len(schedule())+1):
        yield i


def process(rows, raw=False):
    stream = iter(rows)
    path = reached()
    slot = next(path)
    records = []
    fields = set((RAW if raw else FIELDS).split(","))
    while True:
        row = next(stream, None)
        i = len(records)+1
        tag = f"transfer call {i}"
        require(isinstance(row, dict) and row.keys() == fields and all(type(v) is str for v in row.values()),
                tag + " missing or malformed")
        episode, market, repeat, t = schedule()[slot-1]
        key = labels(t.stage)
        status, ms = row["status"], int(row["ms"])
        expect(row, tag, index=i, slot=slot, labels="/".join(key), ms=ms,
               text_sha256=hashlib.sha256(prompt(t).encode("ascii")).hexdigest())
        require(status in ("ok", "late", "error", "invalid") and ms >= 0 and
                (status == "late") == (ms >= 20000), tag + " status or deadline")
        inp, out = int(row["input"]), int(row["output"])
        expect(row, tag, input=inp, output=out)
        require((0 < inp < 2**31 and out == 0) or (status != "ok" and inp == out == -1),
                tag + " invalid usage")
        if status == "ok":
            distribution(row, tuple(key), tuple(key), tag)
            action = decode(t, row["pick"])
        else:
            expect(row, tag, pick="-", scores="-")
            action = "error"
        meta = dict(episode=episode, market=market, repeat=repeat, action=action, **t._asdict())
        if not raw:
            expect(row, tag, **meta)
        records.append({**row, **{k: str(v) for k, v in meta.items()}})
        try:
            slot = path.send(action)
        except StopIteration:
            break
    require(next(stream, None) is None, "extra decision after completion")
    return records


def recorded():
    return process(read("transfer-calls.csv", FIELDS))


def synthetic():
    path = reached()
    n = next(path)
    i = 0
    while True:
        i += 1
        episode, _, _, t = schedule()[n-1]
        k = labels(t.stage)
        pos = dict(ask=0, response=1, final=0, job=0)[t.stage]
        letter = t.mapping[pos]
        yield dict(index=str(i), slot=str(n), labels="/".join(k),
                   text_sha256=hashlib.sha256(prompt(t).encode("ascii")).hexdigest(),
                   status="ok", pick=letter, scores="/".join(str(int(x == letter)) for x in k),
                   ms="1", input="123", output="0")
        try:
            n = path.send(ACTIONS[t.stage][pos])
        except StopIteration:
            break


def browser(rows):
    def pack(r):
        return dict(index=int(r["index"]), seller=r["seller"], wage=int(r["wage"]), trip=int(r["trip"]),
                    stage=r["stage"], context=r["context"], menu=r["menu"], mapping=r["mapping"],
                    action=r["action"], pick=r["pick"], ms=int(r["ms"]), input=int(r["input"]),
                    output=int(r["output"]), status=r["status"],
                    scores=[] if r["scores"] == "-" else list(map(float, r["scores"].split("/"))))
    calls, live = [], {}
    for r in rows:
        e = int(r["episode"])
        if e:
            m = int(r["market"])
            src = markets()[m]
            entry = live.setdefault(e, dict(episode=e, market=m, seller=src["priority"],
                                       north_call=src["north_call"], south_call=src["south_call"],
                                       orders=[src["n_order"], src["s_order"]], calls=[]))
            entry["calls"].append(pack(r))
        elif r["repeat"] == "0":
            calls.append(pack(r))
    return dict(calls=calls, live=list(live.values()))


def tests():
    raw = list(synthetic())
    rows = process(raw, True)
    require(len(rows) == 2984 and process(rows) == rows, "broken four-stage tie out")
    require(len({t.trial for t in schedule() if t.episode == t.repeat == 0}) == 2232, "missing probes")
    for stage in STAGES:
        deck = Counter((s.trial.menu, s.trial.mapping) for s in schedule()[:426]
                       if s.trial.stage == stage and s.trial.context != "three")
        require(len(deck) == len(formats(stage)) and max(deck.values())-min(deck.values()) == 1,
                "imbalanced assigned presentation")
    t = schedule()[0].trial
    bad = [rows[:-1], rows+[rows[0]], rows[1:], rows[:2]+rows[3:]]
    for key in rows[0]:
        bad.append([dict(rows[0], **{key: "!"})]+rows[1:])
    for changes in (dict(scores="nan/0/1"), dict(scores="0.5/0.1/0.2"), dict(ms="20000"),
                    dict(input="0"), dict(output="1"), dict(slot="2"), dict(pick=t.mapping[1])):
        bad.append([dict(rows[0], **changes)]+rows[1:])
    for broken in bad:
        try:
            process(broken)
        except ValueError:
            continue
        raise AssertionError("accepted corrupted call log")
    for i in range(4):
        failed = dict(rows[i], status="late", pick="-", scores="-", action="error", ms="20000")
        require(process(rows[:i]+[failed]+[dict(r, index=str(j)) for j,r in enumerate(rows[4:],i+2)]),
                "lost valid terminal timeout")
    print(len(bad), "damaged call logs rejected, four terminal timeouts verified")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--prepare", type=Path)
    parser.add_argument("--ingest", type=Path)
    parser.add_argument("--test", action="store_true")
    parser.add_argument("--fixture", type=Path)
    parser.add_argument("--viewer", type=Path)
    args = parser.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print("Input schedule", len(schedule()), hashlib.sha256(data).hexdigest())
    if args.ingest:
        with args.ingest.open(encoding="ascii", newline="") as f:
            reader = csv.DictReader(f, strict=True)
            require(reader.fieldnames == RAW.split(","), "invalid reply schema")
            rows = process(reader, True)
        with (HERE / "transfer-calls.csv").open("x", encoding="ascii", newline="") as f:
            writer = csv.DictWriter(f, fieldnames=FIELDS.split(","), lineterminator="\n")
            writer.writeheader()
            writer.writerows(rows)
    if args.fixture:
        with args.fixture.open("x") as f:
            json.dump(browser(process(synthetic(), True)), f, separators=(",", ":"))
    if args.viewer or not any(vars(args).values()):
        rows = recorded()
        print(len(rows), "calls verified", dict(Counter(r["status"] for r in rows)))
        if args.viewer:
            with args.viewer.open("x") as f:
                json.dump(browser(rows), f, separators=(",", ":"))
