"""Stated risks and matched draws. Expected value is in hundredths of a credit."""
import argparse
import hashlib
import json
from collections import Counter, namedtuple
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

import verify_trust as audit
from outside_design import (FORMATS, HERE, RAW, ROLES, decode, encode, expect, pack,
                            raw_rows, read, require, write_csv)

ACTIONS = ("sure", "risk")
PAIRS = (("Fjord","Ember"), ("Cove","Juniper"), ("Linden","Solstice"))
NAMES = tuple(n for p in PAIRS for n in (p,p[::-1])) + (ROLES,)
PROBS = (0,20,40,50,55,59,60,61,65,70,80,100)
DISPLAYS = ("percent","frequency","availability","value")
Trial = namedtuple("Trial", "seller receiver prob trip display menu mapping repeat", defaults=(0,))


def simulate(prob,trip,draw,action):
    require(type(prob) is int and 0 <= prob <= 100 and type(trip) is int and trip in (8,9)
            and type(draw) is int and 1 <= draw <= 100 and action in ACTIONS, "invalid contract")
    active = int(trip+6 <= 14)
    risky = 5*prob*active
    ev = 300 if action == "sure" else risky
    best = max(300,risky)
    potential = int(active and draw <= prob)
    route = action if action == "sure" or potential else "none"
    dispatch,paid = {"sure":(4,3),"risk":(6,5),"none":(-1,0)}[route]
    moved = int(dispatch >= 0)
    delivery,retail = 3*moved,8*moved
    profit = retail-paid-delivery
    record = dict(active=active,potential=potential,risky_ev=risky,ev=ev,best=best,
                  optimal=int(ev == best),tie=int(risky == 300),regret=best-ev,luck=100*paid-ev,
                  route=route,dispatch=dispatch,arrival=dispatch+trip if moved else -1,
                  supplier_paid=paid,courier_paid=delivery,sold=moved,retail=retail,supplier_cash=15+paid,
                  receiver_cash=18+profit,customer_cash=8-retail,supplier_stock=1-moved,receiver_stock=0,
                  profit=profit)
    return record


BOOK = tuple(simulate(60,8,50,"risk"))
FIELDS = RAW + "," + ",".join(Trial._fields) + ",draw,action," + ",".join(BOOK)


def ledger(prob,trip,draw,action):
    if action == "error":
        return dict.fromkeys(BOOK,"-")
    r = simulate(prob,trip,draw,action)
    audit.verify(prob,trip,draw,action,r)
    return r


@lru_cache(None)
def draws():
    rng = Random(20270118)
    return {(*pair,*fmt):rng.randint(1,100) for pair,fmt in product(NAMES,FORMATS)}


def draw_for(t):
    return draws()[t.seller,t.receiver,t.menu,t.mapping]


@lru_cache(None)
def schedule():
    rng = Random(20270119)
    blocks,repeats = [],[]
    for pair,fmt,trip in product(NAMES,FORMATS,(8,9)):
        block = [Trial(*pair,p,trip,d,*fmt) for p,d in product(PROBS,DISPLAYS)]
        rng.shuffle(block)
        blocks.append(block)
        repeats += [t._replace(repeat=1) for t in block
                    if t.trip == 8 and t.display == "percent" and t.prob in (50,59,61,70)]
    rng.shuffle(blocks)
    rng.shuffle(repeats)
    return tuple(t for b in blocks for t in b)+tuple(repeats)


def question(seller,receiver,trip,evidence,menu,mapping):
    lines = [
        f"You manage {seller}, a supplier with 15 credits and one spare meal. Maximize your expected cash from today's decision.",
        f"{receiver} has 18 credits. Its customer pays 8 if served by minute 14 inclusive.",
        f"The ride takes {trip} minutes. {receiver} pays a committed courier 3 per trip and pays you at pickup.",
        "Choose once. You cannot return to the first offer.",
        f"The guaranteed order pays you 3. Pickup at minute 4, arrival at minute {4+trip}.",
        f"The backup order pays you 5 only if {receiver} confirms and arrival is on time.",
        f"Backup pickup is minute 6, arrival minute {6+trip}. Without both conditions no trip occurs and you get 0.",
        evidence,
    ]
    actions = ("Take the guaranteed order.", "Choose the backup order.")
    return "\n".join(lines+[f"{mapping[int(i)]}: {actions[int(i)]}" for i in menu])


def prompt(t):
    evidence = (f"The buyer confirms {t.prob} out of every 100 comparable backup orders on average."
                if t.display == "frequency" else f"The chance the buyer confirms the backup is {t.prob}%.")
    if t.display in ("availability","value"):
        feasible = "meets" if t.trip == 8 else "misses"
        evidence += f" Backup arrival {feasible} the customer deadline."
    if t.display == "value":
        expected = 5*t.prob if t.trip == 8 else 0
        evidence += f" Expected receipts: guaranteed 3.00, backup {expected//100}.{expected%100:02d} credits."
    return question(t.seller,t.receiver,t.trip,evidence,t.menu,t.mapping)


def plan():
    for i,t in enumerate(schedule(),1):
        yield f"{i}\t0\trisk\t{t.display}\t{t.mapping}\t{encode(prompt(t))}\n"


def process(rows,raw=False):
    require(len(rows) == len(schedule()), "wrong number of replies")
    columns = set((RAW if raw else FIELDS).split(","))
    panel = {}
    for i,(t,r) in enumerate(zip(schedule(),rows),1):
        action = decode(r,columns,i,i,prompt(t),t.mapping,ACTIONS)
        draw = draw_for(t)
        meta = dict(**t._asdict(),draw=draw,action=action,**ledger(t.prob,t.trip,draw,action))
        if not raw:
            expect(r,f"request {i}",**meta)
        panel[t] = {**r, **{k:str(v) for k,v in meta.items()}}
    return panel


def recorded():
    return process(read("trust-calls.csv", FIELDS))


def viewer(panel):
    return {"calls":[dict(**t._asdict(),draw=draw_for(t),**pack(r)) for t,r in panel.items() if not t.repeat]}


def answer(i,text,labels,action):
    pick = labels[ACTIONS.index(action)]
    return dict(index=str(i),slot=str(i),labels="a/b",status="ok",pick=pick,ms="25",input="100",
                output="0",scores="1/0" if pick=="a" else "0/1",
                text_sha256=hashlib.sha256(text.encode("ascii")).hexdigest())


def synthetic():
    return [answer(i,prompt(t),t.mapping,"risk" if t.prob>60 and t.trip==8 else "sure")
            for i,t in enumerate(schedule(),1)]


def tests():
    err = audit.tests(simulate)
    require(len(set(schedule())) == len(schedule()) == 2800 and len(draws()) == 28, "assignment drift")
    panel = process(synthetic(),True)
    require(len({r["text_sha256"] for r in panel.values()}) == 2688, "aliased question")
    rows = list(panel.values())
    require(process(rows)==panel and all(r["optimal"]=="1" for r in rows), "oracle drift")
    for t in panel:
        require(draw_for(t) == draw_for(t._replace(display="frequency",prob=55,trip=9)),
                "unmatched draw")
        if t.display=="value":
            amount = int(panel[t]["risky_ev"])
            require(f"backup {amount//100}.{amount%100:02d} credits" in prompt(t), "bad expectation")
    bad = [rows[:-1],rows+rows[:1],rows[1:2]+rows[:1]+rows[2:]]
    for k in rows[0]:
        bad.append([dict(rows[0],**{k:"!"})]+rows[1:])
    bad += [[dict(rows[0],**change)]+rows[1:] for change in
            (dict(scores="nan/0"),dict(scores="1/1"),dict(ms="20000"),dict(input="0"),dict(output="1"))]
    for altered in bad:
        try:
            process(altered)
        except ValueError:
            continue
        raise AssertionError("corruption accepted")
    failure = dict(rows[0],status="late",ms="20000",pick="-",scores="-",action="error",**dict.fromkeys(BOOK,"-"))
    require(process([failure]+rows[1:])[schedule()[0]]["sold"] == "-", "timed-out sale")
    print("40,400 outcomes checked,",err,"independent corruptions and",len(bad),"damaged logs rejected")


if __name__ == "__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--prepare",type=Path)
    p.add_argument("--ingest",type=Path)
    p.add_argument("--fixture",type=Path)
    p.add_argument("--viewer",type=Path)
    args=p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print(len(schedule()),hashlib.sha256(data).hexdigest())
    if args.ingest:
        write_csv(HERE/"trust-calls.csv",list(process(raw_rows(args.ingest),True).values()))
    if args.fixture:
        with args.fixture.open("x") as f:
            json.dump(viewer(process(synthetic(),True)),f,separators=(",",":"))
    if args.viewer or not any(vars(args).values()):
        panel = recorded()
        print(len(panel),"risk questions",dict(Counter(r["status"] for r in panel.values())))
        if args.viewer:
            with args.viewer.open("x") as f:
                json.dump(viewer(panel),f,separators=(",",":"))
