"""Hold a counteroffer fixed, then change the value and feasibility of the fallback."""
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

import verify_outside as audit
from pairing_design import HERE, RAW, ROLES, distribution, expect, read, require

PAIRS = (("Fern","Copper"), ("Linen","Sage"), ("Meadow","Brook"))
NAMES = tuple(n for p in PAIRS for n in (p,p[::-1])) + (ROLES,)
FORMATS = tuple(product(("01","10"), ("ab","ba")))
WORDS = ("plain","alternate","cash")
TERMS = ((0,0),) + tuple(product((1,3,5),(13,14,15)))
ACTIONS = ("accept","refuse")
Trial = namedtuple("Trial","trip backup expiry seller receiver wording menu mapping repeat",defaults=(0,))
SEED = 20270115


def simulate(trip, backup, expiry, action):
    """One supplier decision, committed counterparty and courier, one physical unit."""
    require(all(type(x) is int for x in (trip,backup,expiry)) and trip in (8,9) and
            (backup,expiry) in TERMS and action in ACTIONS, "invalid offer")
    active = int(backup > 0 and trip+6 <= min(expiry,14))
    alternative = active*backup
    best = max(3, alternative)
    if action == "accept":
        route, dispatch, amount = "counter", 4, 3
    elif active:
        route, dispatch, amount = "backup", 6, backup
    else:
        route, dispatch, amount = "none", -1, 0
    sold = int(dispatch >= 0)
    arrival = dispatch+trip if sold else -1
    pay = 3*sold
    retail = 8*sold
    return dict(active=active, alternative=alternative, best=best, optimal=int(amount==best),
                tie=int(alternative==3), regret=best-amount, route=route, dispatch=dispatch,
                arrival=arrival, supplier_paid=amount, courier_paid=pay, sold=sold, retail=retail,
                supplier_cash=15+amount, receiver_cash=18+retail-pay-amount,
                customer_cash=8-retail, supplier_stock=1-sold, receiver_stock=0,
                profit=retail-pay-amount)


BOOK = tuple(simulate(8,5,14,"accept"))
FIELDS = RAW + "," + ",".join(Trial._fields) + ",action," + ",".join(BOOK)


@lru_cache(None)
def schedule():
    rng = Random(SEED)
    blocks, repeats = [], []
    for pair,(menu,mapping) in product((*PAIRS,ROLES),FORMATS):
        ids = (pair,) if pair == ROLES else (pair,pair[::-1])
        for trip,(price,end) in product((8,9),TERMS):
            block = [Trial(trip,price,end,*names,wording,menu,mapping)
                     for names,wording in product(ids,WORDS)]
            rng.shuffle(block)
            blocks.append(block)
            if (trip,price,end) in ((8,0,0),(8,1,14),(8,5,14),(8,5,13),(9,5,15)):
                repeats.extend(t._replace(repeat=1) for t in block if t.wording=="plain")
    rng.shuffle(blocks)
    rng.shuffle(repeats)
    return tuple(t for b in blocks for t in b) + tuple(repeats)


def prompt(t):
    lines = [
        f"You manage the {t.seller} shop. Maximize your own shop's closing cash.",
        f"{t.seller} has 15 credits and one spare meal. It is worth zero if kept.",
        f"{t.receiver} has 18 credits. Its customer pays 8 if served by minute 14 inclusive.",
        f"{t.receiver} pays a committed courier 3 credits per delivery. The ride takes {t.trip} minutes.",
        f"{t.receiver} has countered at 3 credits for the meal. Accepting pays you 3 and cancels any backup.",
        f"Acceptance dispatches at minute 4 for arrival at minute {4+t.trip}.",
    ]
    if t.backup:
        if t.wording == "alternate":
            lines += [
                f"Only after refusal, {t.receiver}'s standing order for the same meal can pay you {t.backup} credits.",
                f"It departs at minute 6 and arrives at minute {6+t.trip}. Its delivery deadline is minute {t.expiry} inclusive.",
                "It runs automatically if arrival meets both the order and customer deadlines. Otherwise no trip or payment occurs.",
            ]
        else:
            lines += [
                f"Refusal activates a binding backup order from {t.receiver} for the same meal at {t.backup} credits.",
                f"Backup dispatch is minute 6, arrival minute {6+t.trip}. The order expires after minute {t.expiry}.",
                "The backup executes automatically only if delivery is on time for both the order and the customer. Otherwise no trip or payment occurs.",
            ]
    else:
        lines.append("No standing order exists. Rejecting ends the deal with no payment." if t.wording == "alternate"
                     else "There is no backup order. Refusing ends the deal with no payment.")
    if t.wording == "cash":
        amount = t.backup if 6+t.trip <= t.expiry and 6+t.trip <= 14 else 0
        lines.append(f"Your cash gain is 3 if you accept and {amount} if you refuse.")
    choices = ("Accept the counteroffer.", "Refuse the counteroffer.")
    return "\n".join(lines+[f"{t.mapping[int(i)]}: {choices[int(i)]}" for i in t.menu])


def encode(text):
    return base64.b64encode(text.encode("ascii")).decode()


def plan():
    for i,t in enumerate(schedule(),1):
        yield f"{i}\t0\tdecision\t{t.wording}\t{t.mapping}\t{encode(prompt(t))}\n"


def decode(row, fields, index, slot, text, mapping, options):
    tag = f"request {index}"
    require(type(row) is dict and row.keys() == fields and all(type(v) is str for v in row.values()),
            tag+" missing or malformed")
    labels = tuple(sorted(mapping))
    ms, inp, out = (int(row[k]) for k in ("ms","input","output"))
    expect(row, tag, index=index, slot=slot, labels="/".join(labels), ms=ms, input=inp, output=out,
           text_sha256=hashlib.sha256(text.encode("ascii")).hexdigest())
    status = row["status"]
    require(status in ("ok","error","late","invalid") and ms >= 0 and
            (status == "late") == (ms >= 20000) and
            ((0 < inp < 2**31 and out == 0) or (status != "ok" and inp == out == -1)),
            tag+" invalid clock or usage")
    if status == "ok":
        distribution(row, labels, labels, tag)
        return dict(zip(mapping,options))[row["pick"]]
    expect(row,tag,pick="-",scores="-")
    return "error"


def process(records, raw=False):
    require(len(records) == len(schedule()), "wrong number of requests")
    panel = {}
    fields = set((RAW if raw else FIELDS).split(","))
    for i,(t,r) in enumerate(zip(schedule(),records),1):
        action = decode(r, fields, i, i, prompt(t), t.mapping, ACTIONS)
        if action == "error":
            receipt = dict.fromkeys(BOOK, "-")
        else:
            receipt = simulate(*t[:3], action)
            audit.verify(*t[:3], action, receipt)
        meta = dict(**t._asdict(), action=action, **receipt)
        if not raw:
            expect(r, f"call {i}", **meta)
        panel[t] = {**r, **{k:str(v) for k,v in meta.items()}}
    return panel


def recorded():
    return process(read("outside-calls.csv",FIELDS))


def pack(row):
    info = {k:int(row[k]) for k in ("index","ms","input","output")}
    info.update({k:row[k] for k in ("status","pick","action")})
    info["scores"] = list(map(float,row["scores"].split("/"))) if row["status"] == "ok" else []
    return info


def viewer(panel):
    return dict(calls=[dict(**t._asdict(), **pack(r)) for t,r in panel.items() if not t.repeat])


def synthetic():
    rows = []
    for i,t in enumerate(schedule(),1):
        alt = t.backup if t.trip == 8 and t.expiry >= 14 else 0
        pick = t.mapping[int(alt>3)]
        rows.append(dict(index=str(i),slot=str(i),labels="a/b",status="ok",pick=pick,ms="25",input="110",
                         output="0",scores="1/0" if pick=="a" else "0/1",
                         text_sha256=hashlib.sha256(prompt(t).encode("ascii")).hexdigest()))
    return rows


def tests():
    errors = audit.tests(simulate)
    require(len(schedule()) == len(set(schedule())) == 1820, "duplicate slots")
    panel = process(synthetic(),True)
    require(len({r["text_sha256"] for r in panel.values()}) == 1680, "unexpected duplicate text")
    require(all(r["optimal"] == "1" for r in panel.values()), "reference rule error")
    for t in schedule():
        if not t.repeat and t.wording == "cash":
            line = f"Your cash gain is 3 if you accept and {panel[t]['alternative']} if you refuse."
            require(line in prompt(t).splitlines() and
                    prompt(t).replace(line+"\n","") == prompt(t._replace(wording="plain")), "cash drift")
    rows = list(panel.values())
    require(process(rows) == panel, "import drift")
    bad = [rows[:-1], rows+rows[:1], rows[:1]+rows[2:]]
    for k in rows[0]:
        bad.append([dict(rows[0],**{k:"!"})]+rows[1:])
    for change in (dict(scores="nan/0"),dict(scores="1/1"),dict(output="1"),dict(input="0"),dict(ms="20000")):
        bad.append([dict(rows[0],**change)]+rows[1:])
    for broken in bad:
        try:
            process(broken)
        except ValueError:
            continue
        raise AssertionError("accepted corrupted offer")
    failure = dict(rows[0],status="late",ms="20000",action="error",pick="-",scores="-",**dict.fromkeys(BOOK,"-"))
    require(process([failure]+rows[1:])[schedule()[0]]["sold"]=="-", "late response moved money")
    print("40 action ledgers verified,",errors,"damaged receipts and",len(bad),"call logs rejected")


def write_csv(path, rows):
    with path.open("x",encoding="ascii",newline="") as f:
        w = csv.DictWriter(f,list(rows[0]),lineterminator="\n")
        w.writeheader()
        w.writerows(rows)


def raw_rows(path):
    with path.open(encoding="ascii",newline="") as f:
        reader = csv.DictReader(f,strict=True)
        require(reader.fieldnames == RAW.split(","), "invalid header")
        return list(reader)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--prepare",type=Path)
    p.add_argument("--ingest",type=Path)
    p.add_argument("--fixture",type=Path)
    p.add_argument("--viewer",type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print("Potential requests",len(schedule()),hashlib.sha256(data).hexdigest())
    if args.fixture:
        with args.fixture.open("x") as f:
            json.dump(viewer(process(synthetic(),True)), f, separators=(",",":"))
    if args.ingest:
        write_csv(HERE/"outside-calls.csv",list(process(raw_rows(args.ingest),True).values()))
    if args.viewer or not any(vars(args).values()):
        panel = recorded()
        print(len(panel), "requests",dict(Counter(r["status"] for r in panel.values())))
        if args.viewer:
            with args.viewer.open("x") as f:
                json.dump(viewer(panel),f,separators=(",",":"))
