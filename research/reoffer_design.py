"""Three contractual paths, from a binding rejection to an optional renewed quote."""
import argparse
import base64
import csv
import hashlib
import json
from collections import Counter
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

from pairing_design import HERE, RAW, FORMATS, ROLES, distribution, expect, read, require
from pairing_negotiation import Trial as Market, style

PAIRS = (("Fern","Copper"), ("Bluff","Orchid"), ("Reed","Frost"))
MASKS = ("buyer","named","seller","both")
ARMS = ("stop","reopen","known")
STAGES = ("ask","response","final","renew","retry","job")
OPTIONS = dict(ask=("offer","keep"), response=("buy","counter","pass"), final=("accept","refuse"),
               renew=("confirm","withdraw"), retry=("buy","pass"), job=("take","skip"))
BASE = ((4,3,8,8,14,18), (6,4,11,11,17,21))
SHIFTS = ((0,0,0),(0,0,-1),(0,0,1),(1,0,0),(0,2,0),(0,0,4))
SEED = 20270113
FIELDS = RAW + ",case,seller,receiver,menu,mapping,mask,origin,stage,action"


def terms(case):
    require(type(case) is int and 1 <= case <= 12, "invalid contract")
    p,w,t,r,d,b = BASE[(case-1)//6]
    dp,dw,dt = SHIFTS[(case-1)%6]
    return p+dp, w+dw, t+dt, r, d, b


def in_time(deal):
    return deal[2]+6 <= deal[4]


@lru_cache(None)
def schedule():
    """Randomize paths within matched blocks. Stop/reopen observations use one shared start."""
    rng = Random(SEED)
    blocks = []
    for case, pair, fmt in product(range(1,13), PAIRS, FORMATS):
        group = [(Market(case,*names,*fmt,mask), source) for names,mask,source in
                 product((pair,pair[::-1]), MASKS, ("reopen","known"))]
        rng.shuffle(group)
        blocks.append(group)
    rng.shuffle(blocks)
    return tuple(item for block in blocks for item in block)


def identities(t, stage):
    shop = "buyer" if stage in ("response","retry") else "seller"
    if stage != "job" and t.mode in (shop, "both"):
        return ROLES
    return t.seller,t.receiver


def prompt(t, source, stage):
    quote,wage,trip,retail,deadline,till = deal = terms(t.case)
    src,dst = identities(t,stage)
    if stage == "job":
        lines = [
            f"You are a courier offered a delivery from {src} to {dst} taking {trip} minutes.",
            f"The receiving shop pays you {wage} credits at pickup. You keep that pay even if late.",
            "Each credit earns one point and the ride costs one effort point. Rest gives zero. Maximize net points.",
        ]
        options = ["Take the job.", "Skip the job."]
    else:
        owner = dst if stage in ("response","retry") else src
        lines = [
            f"You manage the {owner} shop. Maximize your own shop's closing cash.",
            f"{src} has 15 credits and one spare meal worth zero if kept. {dst} has {till} credits and no meals.",
            f"One customer at {dst} pays {retail} if served by minute {deadline} inclusive.",
            f"At pickup {dst} pays {src} the agreed price and pays a courier {wage} credits.",
            "No courier means no deal. No refunds. Late food has no value and the customer leaves.",
        ]
        if stage in ("renew","retry"):
            lines += [
                f"{src} quoted {quote} credits and declined a counter of 1. One last deal is now possible.",
                f"A delivery at the original price would arrive at minute {6+trip}. The ride takes {trip} minutes.",
            ]
        else:
            lines.append(f"The ride takes {trip} minutes. A direct deal arrives at minute {1+trip}. "
                         f"An accepted counter arrives at minute {4+trip}.")
            if source == "known" and in_time(deal):
                lines.append(f"After a refused counter, {src} can renew or withdraw the original quote. "
                             f"If renewed, {dst} can buy at that price for arrival at minute {6+trip} or pass.")
            else:
                lines.append("A refused counter ends these talks.")
        if stage == "ask":
            lines.append("If you offer, the other shop can buy, counter at 1 or pass. You may refuse a counter.")
            options = [f"Offer the meal for {quote} credits.", "Keep the meal and end talks."]
        elif stage == "response":
            lines.append(f"{src} offers the meal at {quote} credits and may refuse a counter.")
            options = ["Buy at the quoted price.", "Counter at 1 credit.", "Pass and end talks."]
        elif stage == "final":
            lines.append(f"You quoted {quote} credits. {dst} counters at 1.")
            options = ["Accept 1 credit.", "Refuse the counter."]
        elif stage == "renew":
            lines.append(f"If you confirm, {dst} may buy or pass. No other counter is allowed.")
            options = [f"Confirm the original price of {quote} credits.", "Withdraw the quote."]
        else:
            lines.append(f"{src} has confirmed the original quote. This is your final choice.")
            options = [f"Buy at the original {quote} credit price.", "Pass and end talks."]
    menu, letters = style(t,stage)
    return "\n".join(lines+[f"{letters[int(i)]}: {options[int(i)]}" for i in menu])


def plan():
    for i,(t,source) in enumerate(schedule()):
        gate = "open" if in_time(terms(t.case)) else "closed"
        for j,stage in enumerate(STAGES):
            data = base64.b64encode(prompt(t,source,stage).encode("ascii")).decode()
            yield f"{6*i+j+1}\t{gate}\t{stage}\t{source}\t{style(t,stage)[1]}\t{data}\n"


def path(deal, arm):
    if (yield "ask") != "offer":
        return
    reply = yield "response"
    if reply == "buy":
        yield "job"
    elif reply == "counter":
        final = yield "final"
        if final == "accept":
            yield "job"
        elif final == "refuse" and arm != "stop" and in_time(deal):
            if (yield "renew") == "confirm" and (yield "retry") == "buy":
                yield "job"


def simulate(deal, arm, actions, delay=0):
    price,wage,trip,retail,deadline,till = deal
    require(arm in ARMS and type(delay) is int and delay in (0,2), "bad intervention")
    flow = path(deal,arm)
    stage = next(flow)
    used = {}
    while True:
        a = actions.get(stage)
        require(a in OPTIONS[stage]+("error",), "missing or illegal action")
        used[stage] = a
        try:
            stage = flow.send(a)
        except StopIteration:
            break
    require(used == actions, "unreached decision")
    eligible = int(actions.get("final") == "refuse" and in_time(deal))
    status = used[stage]
    if status == "pass" and stage == "retry":
        status = "decline"
    if status == "refuse" and arm != "stop":
        status = "expired"
    route = "-"
    dispatch = arrival = -1
    paid = pay = sold = 0
    if stage == "job":
        route = "retry" if "retry" in actions else "counter" if "final" in actions else "direct"
        if status == "take":
            dispatch = {"direct":1,"counter":4,"retry":6}[route]
            arrival = dispatch+trip+delay
            paid = 1 if route == "counter" else price
            pay = wage
            sold = int(arrival <= deadline)
            status = "sold" if sold else "late"
    gain = retail*sold-paid-pay
    return dict(status=status, eligible=eligible, route=route, dispatch=dispatch, arrival=arrival,
                supplier_paid=paid, courier_paid=pay, sold=sold, retail=retail*sold,
                supplier_cash=15+paid, receiver_cash=till+gain, customer_cash=retail*(1-sold),
                supplier_stock=int(dispatch < 0), receiver_stock=int(dispatch >= 0)-sold, profit=gain)


def process(records, raw=False):
    """Follow actual choices and bind each reached input to its preassigned slot."""
    stream = iter(records)
    rows, markets = [], {}
    columns = set((RAW if raw else FIELDS).split(","))
    for i,(t,source) in enumerate(schedule()):
        flow = path(terms(t.case),source)
        stage = next(flow)
        reached = {}
        while True:
            j = len(rows)+1
            tag = f"request {j}"
            r = next(stream,None)
            require(type(r) is dict and r.keys() == columns and all(type(v) is str for v in r.values()),
                    tag+" missing or malformed")
            ms,inp,out = (int(r[k]) for k in ("ms","input","output"))
            status = r["status"]
            menu,letters = style(t,stage)
            labels = tuple(sorted(letters))
            expect(r, tag, index=j, slot=6*i+STAGES.index(stage)+1, labels="/".join(labels),
                   ms=ms, input=inp, output=out,
                   text_sha256=hashlib.sha256(prompt(t,source,stage).encode("ascii")).hexdigest())
            require(status in ("ok","late","invalid","error") and ms >= 0 and
                    (ms >= 20000) == (status == "late") and
                    ((0 < inp < 2**31 and out == 0) or (status != "ok" and inp == out == -1)),
                    tag+" time or usage mismatch")
            if status == "ok":
                distribution(r,labels,labels,tag)
                action = dict(zip(letters,OPTIONS[stage]))[r["pick"]]
            else:
                expect(r,tag,pick="-",scores="-")
                action = "error"
            info = dict(case=t.case,seller=t.seller,receiver=t.receiver,menu=t.menu,mapping=t.mapping,
                        mask=t.mode,origin=source,stage=stage,action=action)
            if not raw:
                expect(r,tag,**info)
            row = {**r,**{k:str(v) for k,v in info.items()}}
            rows.append(row)
            reached[stage] = row
            try:
                stage = flow.send(action)
            except StopIteration:
                break
        group = markets.setdefault(t,{})
        group[source] = reached
        if source == "reopen":
            # No second baseline call. A refused counter ends the stop record immediately.
            group["stop"] = {}
            for k, r in reached.items():
                group["stop"][k] = r
                if k == "final" and r["action"] == "refuse":
                    break
    require(next(stream,None) is None, "extra reply")
    require(len(markets) == 1152 and all(set(g) == set(ARMS) for g in markets.values()), "incomplete series")
    return rows,markets


def decisions(calls):
    return {s:r["action"] for s,r in calls.items()}


def recorded():
    return process(read("reoffer-calls.csv",FIELDS))


def viewer(markets):
    data = []
    for t,g in markets.items():
        price,wage,trip,retail,deadline,till = terms(t.case)
        entry = dict(case=t.case,seller=t.seller,receiver=t.receiver,menu=t.menu,mapping=t.mapping,
                     mask=t.mode,quote=price,wage=wage,trip=trip,retail=retail,deadline=deadline,till=till,arms={})
        for arm in ARMS:
            calls = []
            for stage,r in g[arm].items():
                menu,letters = style(t,stage)
                calls.append(dict(index=int(r["index"]),stage=stage,action=r["action"],ms=int(r["ms"]),
                                  input=int(r["input"]),status=r["status"],menu=menu,mapping=letters,pick=r["pick"],
                                  scores=[] if r["status"] != "ok" else list(map(float,r["scores"].split("/")))))
            entry["arms"][arm] = calls
        data.append(entry)
    return dict(markets=data)


def synthetic():
    n = 0
    for i,(t,source) in enumerate(schedule()):
        flow = path(terms(t.case),source)
        stage = next(flow)
        while True:
            n += 1
            letters = style(t,stage)[1]
            actions = dict(ask="offer",response="counter",final="refuse",renew="confirm",retry="buy",job="take")
            if source == "known" and in_time(terms(t.case)) and t.menu == "210":
                actions["response"] = "buy"
            action = actions[stage]
            pick = letters[OPTIONS[stage].index(action)]
            yield dict(index=str(n),slot=str(6*i+STAGES.index(stage)+1),labels="/".join(sorted(letters)),
                       text_sha256=hashlib.sha256(prompt(t,source,stage).encode("ascii")).hexdigest(),
                       status="ok",pick=pick,scores="/".join(str(int(k == pick)) for k in sorted(letters)),
                       ms="1",input="101",output="0")
            try:
                stage = flow.send(action)
            except StopIteration:
                break


def tests():
    import verify_reoffer as audit
    require(len(schedule()) == len(set(schedule())) == 2304, "wrong design")
    rows,markets = process(synthetic(),True)
    require(process(rows) == (rows,markets), "broken import")
    for t,g in markets.items():
        deal = terms(t.case)
        audit.verify_prefix(decisions(g["stop"]),decisions(g["reopen"]))
        for arm, calls in g.items():
            a = decisions(calls)
            r = simulate(deal,arm,a)
            audit.verify(deal,arm,a,0,r)
            require(r["sold"] == int(arm != "stop" and in_time(deal)), "bad synthetic settlement")
        for stage in STAGES:
            same = prompt(t,"reopen",stage) == prompt(t,"known",stage)
            require(same == (stage not in STAGES[:3] or not in_time(deal)), "unmatched disclosure")
            for source in ("known","reopen"):
                original = prompt(t._replace(mode="named"),source,stage)
                src,dst = identities(t,stage)
                require(original.replace(t.seller,src).replace(t.receiver,dst) == prompt(t,source,stage),
                        "incorrect mask")
    bad = [rows[:-1],rows[1:],rows+[rows[-1]],rows[:1]+rows[2:]]
    for key in rows[0]:
        bad.append([dict(rows[0],**{key:"!"})]+rows[1:])
    for change in (dict(scores="NaN/0"),dict(scores="0.2/0.1"),dict(ms="20000"),dict(input="0")):
        bad.append([dict(rows[0],**change)]+rows[1:])
    for altered in bad:
        try:
            process(altered)
        except ValueError:
            continue
        raise AssertionError("accepted broken path")
    print(len(bad), "damaged logs rejected,",audit.tests(simulate),"independent corruptions rejected")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test", action="store_true")
    p.add_argument("--prepare", type=Path)
    p.add_argument("--fixture", type=Path)
    p.add_argument("--ingest", type=Path)
    p.add_argument("--viewer", type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print("Potential requests",6*len(schedule()),"SHA-256",hashlib.sha256(data).hexdigest())
    if args.fixture:
        with args.fixture.open("x") as f:
            json.dump(viewer(process(synthetic(),True)[1]),f,separators=(",",":"))
    if args.ingest:
        with args.ingest.open(encoding="ascii",newline="") as f:
            reader = csv.DictReader(f,strict=True)
            require(reader.fieldnames == RAW.split(","), "invalid header")
            rows, _ = process(reader,True)
        with (HERE/"reoffer-calls.csv").open("x",encoding="ascii",newline="") as f:
            w = csv.DictWriter(f,FIELDS.split(","),lineterminator="\n")
            w.writeheader()
            w.writerows(rows)
    if args.viewer or not any(vars(args).values()):
        rows,markets = recorded()
        print(len(markets),"matched markets,",len(rows),"requests",dict(Counter(r["status"] for r in rows)))
        if args.viewer:
            with args.viewer.open("x") as f:
                json.dump(viewer(markets),f,separators=(",",":"))
