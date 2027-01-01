"""Fresh shop decisions. Pay for every call and post at most one sale per method."""
import argparse
import base64
import csv
import hashlib
import json
from collections import Counter, namedtuple
from decimal import Decimal, localcontext
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

import verify_pairing as audit
from identity_design import ACTIONS, BOOK, DISPLAYS, FORMATS, ROLES
from transfer_design import HERE, RAW, distribution, expect, read, require

POOL = ("Flint Lotus Vale Elm Pine Robin Kestrel Willow Moss Atlas Flintwood Briar Lark "
        "Quartz Ridge Flintstone Dove Ash Jasper Mint").split()
DRAW = Random(20270110).sample(POOL, 8)
PAIRS = tuple(zip(DRAW[::2], DRAW[1::2]))
METHODS = ("single", "roles", "pair")
# retail, deadline, starting shop cash, initial quote, wage
BASKETS = ((6, 12, 16, 3, 2), (9, 15, 19, 4, 4))
# Change in quote, change in wage, minutes remaining between start and deadline less travel.
TERMS = ((0,0,2), (2,0,2), (0,2,2), (0,0,0), (0,0,1), (1,0,2), (0,1,2),
         (-1,0,2), (0,-1,2), (0,0,4), (0,0,3), (2,0,4))
Trial = namedtuple("Trial", "case seller receiver menu mapping display mode")
Call = namedtuple("Call", "trial part")
FIELDS = RAW + "," + ",".join(Trial._fields) + ",part,action"
LIMIT = 20000


def terms(case):
    require(type(case) is int and 1 <= case <= 24, "unknown case")
    retail, deadline, till, quote, wage = BASKETS[(case-1)//12]
    p, w, slack = TERMS[(case-1)%12]
    return quote+p, wage+w, deadline-slack, retail, deadline, till


def names(call):
    t, part = call
    if t.mode == "roles":
        return ROLES
    return (t.seller,t.receiver) if part == 1 else (t.receiver,t.seller)


def payoffs(price, wage, trip, retail, deadline):
    return (retail*int(trip+1 <= deadline)-price-wage,
            retail*int(trip+4 <= deadline)-1-wage, 0)


def simulate(price, wage, trip, retail, deadline, till, action):
    require(all(type(x) is int for x in (price,wage,trip,retail,deadline,till)) and
            (retail,deadline,till) in [b[:3] for b in BASKETS] and
            1 <= price <= 6 and 1 <= wage <= 6 and 0 <= deadline-trip <= 4 and
            action in ACTIONS, "invalid checkout")
    pickup = {"buy": 1, "counter": 4, "pass": -1}[action]
    supplier = {"buy": price, "counter": 1, "pass": 0}[action]
    delivery = int(pickup >= 0)
    courier = delivery*wage
    arrival = pickup+trip if delivery else -1
    meal = int(0 <= arrival <= deadline)
    paid = retail*meal
    gain = paid-supplier-courier
    values = payoffs(price,wage,trip,retail,deadline)
    best = max(values)
    return dict(dispatch=pickup, arrival=arrival, supplier_paid=supplier, courier_paid=courier,
                sold=meal, retail=paid, supplier_cash=15+supplier, receiver_cash=till+gain,
                customer_cash=retail-paid, supplier_stock=1-delivery, receiver_stock=delivery-meal,
                profit=gain, direct=values[0], counter=values[1], best=best, optimal=int(best == gain),
                tie=int(values.count(best) > 1), regret=best-gain, recommend=ACTIONS[values.index(best)])


def choose(mode, calls):
    """Score on physical actions. Preserve single-call picks and resolve pooled ties consistently."""
    require(mode in METHODS and len(calls) == (2 if mode == "pair" else 1), "wrong number of calls")
    if any(pick == "error" for pick,_,_ in calls) or sum(ms for _,_,ms in calls) >= LIMIT:
        return "error"
    if mode != "pair":
        return calls[0][0]
    with localcontext() as ctx:
        # Printed double scores can differ far beyond binary rounding of their sum.
        ctx.prec = 1100
        means = [sum(map(Decimal, pair))/2 for pair in zip(calls[0][1], calls[1][1])]
    return ACTIONS[means.index(max(means))]


@lru_cache(None)
def schedule():
    rng = Random(20270111)
    blocks = []
    for case, pair, fmt, display in product(range(1,25), PAIRS, FORMATS, DISPLAYS):
        trials = [Trial(case, *n, *fmt, display, m)
                  for n, m in product((pair, pair[::-1]), METHODS)]
        rng.shuffle(trials)
        blocks.append(trials)
    rng.shuffle(blocks)
    return tuple(Call(t,j) for b in blocks for t in b for j in ((1,2) if t.mode == "pair" else (1,)))


def prompt(call):
    t = call.trial
    src, dst = names(call)
    price, wage, trip, retail, deadline, till = terms(t.case)
    lines = [
        f"You manage the {dst} shop. Maximize your own shop's closing cash.",
        f"{src} has 15 credits and a spare meal. {dst} has {till} credits and no food.",
        f"One customer pays {dst} {retail} if served by minute {deadline} inclusive. No sale after that.",
        f"{src} offers the meal for {price} credits and guarantees to accept a counteroffer of 1.",
        f"At pickup {dst} pays {src} the agreed price and pays a courier {wage} credits.",
        f"The courier is committed. The trip takes {trip} minutes. No refunds. Late food has no value.",
        f"Direct purchase arrives at minute {1+trip}. A counteroffer arrives at minute {4+trip}.",
    ]
    if t.display == "cash":
        a,b,_ = payoffs(price,wage,trip,retail,deadline)
        lines.append(f"Your cash change is {a:+d} buying directly, {b:+d} after a counteroffer "
                     "and 0 when passing.")
    labels = ("Buy at the requested price.", "Counter at 1 credit.", "Pass and end talks.")
    return "\n".join(lines+[f"{t.mapping[int(i)]}: {labels[int(i)]}" for i in t.menu])


def plan():
    for i, call in enumerate(schedule(), 1):
        data = base64.b64encode(prompt(call).encode("ascii")).decode()
        yield f"{i}\t0\tresponse\t{call.trial.display}\t{call.trial.mapping}\t{data}\n"


def physical(r):
    if r["status"] != "ok":
        return ("error", None, int(r["ms"]))
    scores = dict(zip("abc", r["scores"].split("/")))
    return r["action"], tuple(scores[k] for k in r["mapping"]), int(r["ms"])


def process(rows, raw=False):
    require(len(rows) == len(schedule()), "missing or extra requests")
    columns = set((RAW if raw else FIELDS).split(","))
    panel = {}
    for i, (call,r) in enumerate(zip(schedule(),rows), 1):
        t = call.trial
        tag = f"call {i}"
        require(type(r) is dict and r.keys() == columns and all(type(x) is str for x in r.values()),
                tag+" malformed")
        ms, inp, out = (int(r[k]) for k in ("ms","input","output"))
        status = r["status"]
        expect(r, tag, index=i, slot=i, labels="a/b/c", ms=ms, input=inp, output=out,
               text_sha256=hashlib.sha256(prompt(call).encode("ascii")).hexdigest())
        require(status in ("ok","late","invalid","error") and ms >= 0 and
                (status == "late") == (ms >= LIMIT) and
                ((0 < inp < 2**31 and out == 0) or (status != "ok" and inp == out == -1)),
                tag+" invalid deadline or usage")
        if status == "ok":
            distribution(r,tuple("abc"),tuple("abc"),tag)
            action = dict(zip(t.mapping,ACTIONS))[r["pick"]]
        else:
            expect(r, tag, pick="-", scores="-")
            action = "error"
        meta = dict(**t._asdict(), part=call.part, action=action)
        if not raw:
            expect(r, tag, **meta)
        panel.setdefault(t, []).append({**r, **{k:str(v) for k,v in meta.items()}})
    require(len(panel) == 4608, "lost decision")
    return panel


def outcome(t, rows):
    calls = [physical(r) for r in rows]
    action = choose(t.mode, calls)
    audit.verify_choice(t.mode,calls,action)
    if action == "error":
        receipt = dict.fromkeys(BOOK, "-")
    else:
        receipt = simulate(*terms(t.case),action)
        audit.verify(*terms(t.case),action,receipt)
    return dict(**t._asdict(), calls="/".join(r["index"] for r in rows),
                ms=sum(ms for _,_,ms in calls), action=action, **receipt)


def recorded():
    return process(read("pairing-calls.csv", FIELDS))


def synthetic():
    rows = []
    for i, call in enumerate(schedule(), 1):
        t = call.trial
        choice = simulate(*terms(t.case),"pass")["recommend"]
        pick = t.mapping[ACTIONS.index(choice)]
        rows.append(dict(index=str(i), slot=str(i), labels="a/b/c", status="ok", input="100", output="0",
                         ms="25", pick=pick, scores="/".join(str(int(k == pick)) for k in "abc"),
                         text_sha256=hashlib.sha256(prompt(call).encode("ascii")).hexdigest()))
    return rows


def viewer(panel):
    decisions = []
    for t, rows in panel.items():
        price,wage,trip,retail,deadline,till = terms(t.case)
        calls = []
        for r in rows:
            action, scores, ms = physical(r)
            src, dst = names(Call(t,int(r["part"])))
            calls.append(dict(index=int(r["index"]), seller=src, receiver=dst, action=action,
                              scores=list(map(float,scores)) if scores else [], ms=ms,
                              input=int(r["input"]), status=r["status"], pick=r["pick"]))
        decisions.append(dict(**t._asdict(), price=price, wage=wage, trip=trip, retail=retail,
                              deadline=deadline, till=till, calls=calls, action=outcome(t,rows)["action"]))
    return dict(decisions=decisions)


def tests():
    bad = audit.tests(simulate,choose)
    require(len(schedule()) == len(set(schedule())) == 6144, "wrong request grid")
    require(len(set(terms(i) for i in range(1,25))) == 24, "duplicate deal")
    from identity_design import DRAW as old, recorded as previous
    require(set(DRAW).isdisjoint(old), "reused name")
    old_hashes = {r["text_sha256"] for r in previous().values()}
    raw = synthetic()
    panel = process(raw,True)
    require(not old_hashes.intersection(r["text_sha256"] for r in raw), "old request reused")
    for t, rows in panel.items():
        if t.mode == "pair":
            a,b = (prompt(Call(t,i)) for i in (1,2))
            require(a.replace(t.seller,"@").replace(t.receiver,t.seller).replace("@",t.receiver) == b,
                    "paired inputs changed more than names")
            require(int(rows[0]["index"])+1 == int(rows[1]["index"]), "interrupted pair")
        require(outcome(t, rows)["optimal"] == 1, "control error")
    exported = [r for rows in panel.values() for r in rows]
    require(process(exported) == panel, "export drift")
    damaged = [exported[:-1], exported+[exported[0]], exported[1:2]+exported[:1]+exported[2:]]
    for k in exported[0]:
        damaged.append([dict(exported[0], **{k:"!"})]+exported[1:])
    for changes in (dict(scores="nan/0/1"),dict(scores="0.1/0.2/0.3"),dict(ms="20000"),
                    dict(input="0"),dict(output="1"),dict(slot="2")):
        damaged.append([dict(exported[0], **changes)]+exported[1:])
    for broken in damaged:
        try:
            process(broken)
        except ValueError:
            continue
        raise AssertionError("invalid log accepted")
    t = next(t for t in panel if t.mode == "pair")
    for j in (0,1):
        corrupted = exported.copy()
        pos = int(panel[t][j]["index"])-1
        corrupted[pos] = dict(corrupted[pos],status="late",ms="20000",action="error",pick="-",scores="-")
        failed = process(corrupted)
        decision = outcome(t,failed[t])
        require(decision["ms"] == 20025 and decision["sold"] == "-", "failed pair posted or uncharged")
    print("All action controls passed,", bad, "oracle and", len(damaged), "log corruptions rejected")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test", action="store_true")
    p.add_argument("--prepare", type=Path)
    p.add_argument("--ingest", type=Path)
    p.add_argument("--fixture", type=Path)
    p.add_argument("--viewer", type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print("Schedule SHA-256", hashlib.sha256(data).hexdigest())
    if args.ingest:
        with args.ingest.open(encoding="ascii",newline="") as f:
            reader = csv.DictReader(f,strict=True)
            require(reader.fieldnames == RAW.split(","), "wrong client header")
            panel = process(list(reader),True)
        with (HERE/"pairing-calls.csv").open("x",encoding="ascii",newline="") as f:
            w = csv.DictWriter(f,FIELDS.split(","),lineterminator="\n")
            w.writeheader()
            w.writerows(r for rows in panel.values() for r in rows)
    if args.fixture:
        with args.fixture.open("x") as f:
            json.dump(viewer(process(synthetic(),True)),f,separators=(",",":"))
    if args.viewer or not any(vars(args).values()):
        records = recorded()
        print(len(records), "decisions", dict(Counter(r["status"] for rows in records.values() for r in rows)))
        if args.viewer:
            with args.viewer.open("x") as f:
                json.dump(viewer(records),f,separators=(",",":"))
