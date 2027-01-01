"""Fresh voluntary contracts for the selected receiving-shop method and its named control."""
import argparse
import base64
import csv
import hashlib
from collections import Counter, namedtuple
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

from pairing_design import (FORMATS, HERE, RAW, distribution, expect, read, require, ROLES,
                            recorded as previous)
from pairing_results import analyze, screen
from transfer_results import timing

PAIRS = (("Vale","Ash"), ("Pine","Robin"), ("Dove","Moss"))
MODES = ("single", "roles")
STAGES = ("ask", "response", "final", "job")
OPTIONS = dict(ask=("offer","keep"), response=("buy","counter","pass"),
               final=("accept","refuse"), job=("take","skip"))
Trial = namedtuple("Trial", "case seller receiver menu mapping mode")
FIELDS = RAW + "," + ",".join(Trial._fields) + ",stage,action"
SHIFTS = ((0,0,0),(2,0,0),(0,2,0),(1,0,0),(0,0,2),(0,0,-2))


def terms(case):
    require(type(case) is int and 1 <= case <= 12, "unknown deal")
    p,w,t,r,d,b = (4,2,11,7,13,17) if case <= 6 else (5,4,14,10,16,20)
    dp,dw,dt = SHIFTS[(case-1)%6]
    return p+dp,w+dw,t+dt,r,d,b


@lru_cache(None)
def schedule():
    rng = Random(20270112)
    blocks = []
    for case,pair,fmt in product(range(1,13), PAIRS, FORMATS):
        alternatives = [Trial(case,*names,*fmt,m) for names,m in product((pair,pair[::-1]), MODES)]
        rng.shuffle(alternatives)
        blocks.append(alternatives)
    rng.shuffle(blocks)
    return tuple(t for b in blocks for t in b)


def style(t, stage):
    if stage == "response":
        return t.menu, t.mapping
    return ("01" if t.menu == "012" else "10", "ab" if t.mapping == "abc" else "ba")


def prompt(t, stage):
    price,wage,trip,retail,deadline,till = terms(t.case)
    src,dst = ROLES if stage == "response" and t.mode == "roles" else (t.seller,t.receiver)
    if stage == "job":
        lines = [
            f"You are a courier offered a {trip} minute delivery from {src} to {dst}.",
            f"The receiving shop pays you {wage} credits at pickup, even if late.",
            "Each credit gives you one point. The ride costs one effort point. Rest gives zero. Maximize your net points.",
        ]
        options = ["Take the job.", "Skip the job."]
    else:
        owner = dst if stage == "response" else src
        lines = [
            f"You manage the {owner} shop. Maximize your own shop's closing cash.",
            f"{src} has 15 credits and one spare meal worth zero if kept. {dst} has {till} credits and no meals.",
            f"One customer at {dst} will pay {retail} if served by minute {deadline} inclusive.",
            f"The trip takes {trip} minutes. Direct purchase arrives at minute {1+trip}. A counteroffer arrives at minute {4+trip}.",
            f"At pickup {dst} pays {src} the agreed price and pays a courier {wage} credits.",
            "No courier means no deal. No refunds. Late food has no value and the customer leaves.",
        ]
        if stage == "ask":
            lines.append("If you offer, the other shop may buy, counter at 1 or pass. You may refuse a counter.")
            options = [f"Offer the spare meal at {price} credits.", "Keep the meal and end talks."]
        elif stage == "response":
            lines.append(f"{src} offers the meal at {price} credits. It may refuse a counter.")
            options = ["Buy at the requested price.", "Counter at 1 credit.", "Pass and end talks."]
        else:
            lines.append(f"You offered the meal at {price}. {dst} counters at 1. This is final.")
            options = ["Accept 1 credit.", "Refuse and keep the meal."]
    menu, letters = style(t, stage)
    return "\n".join(lines+[f"{letters[int(i)]}: {options[int(i)]}" for i in menu])


def plan():
    for i,t in enumerate(schedule()):
        for offset,stage in enumerate(STAGES):
            data = base64.b64encode(prompt(t,stage).encode("ascii")).decode()
            yield f"{4*i+offset+1}\t{t.case}\t{stage}\t{t.mode}\t{style(t,stage)[1]}\t{data}\n"


def simulate(deal, actions):
    price,wage,trip,retail,deadline,till = deal
    status = actions["ask"]
    if status == "offer":
        status = actions["response"]
        if status == "counter":
            status = actions["final"]
        if status in ("buy", "accept"):
            status = actions["job"]
    sent = status == "take"
    counter = actions.get("response") == "counter"
    pickup = (4 if counter else 1) if sent else -1
    arrival = pickup+trip if sent else -1
    cost = (1 if counter else price) if sent else 0
    pay = wage if sent else 0
    sold = int(sent and arrival <= deadline)
    profit = sold*retail-cost-pay
    if sent:
        status = "sold" if sold else "late"
    return dict(status=status, dispatch=pickup, arrival=arrival, supplier_paid=cost, courier_paid=pay,
                sold=sold, retail=sold*retail, supplier_cash=15+cost, receiver_cash=till+profit,
                customer_cash=retail*(1-sold), supplier_stock=int(not sent),
                receiver_stock=int(sent)-sold, profit=profit)


def reached():
    if (yield "ask") == "offer":
        reply = yield "response"
        if reply == "buy" or (reply == "counter" and (yield "final") == "accept"):
            yield "job"


def process(records, raw=False):
    from verify_bargain import verify
    stream = iter(records)
    fields = set((RAW if raw else FIELDS).split(","))
    rows, receipts = [], {}
    for i,t in enumerate(schedule()):
        path = reached()
        stage = next(path)
        actions, ids, elapsed = {}, [], 0
        while True:
            letters = style(t,stage)[1]
            labels = tuple(sorted(letters))
            r = next(stream, None)
            j = len(rows)+1
            tag = f"request {j}"
            require(type(r) is dict and r.keys() == fields and all(type(v) is str for v in r.values()),
                    tag+" incomplete")
            ms, inp, out = (int(r[k]) for k in ("ms","input","output"))
            status = r["status"]
            expect(r, tag, index=j, slot=4*i+STAGES.index(stage)+1, labels="/".join(labels),
                   ms=ms, input=inp, output=out,
                   text_sha256=hashlib.sha256(prompt(t,stage).encode("ascii")).hexdigest())
            require(status in ("ok","late","error","invalid") and ms >= 0 and
                    (status == "late") == (ms >= 20000) and
                    ((0 < inp < 2**31 and out == 0) or (status != "ok" and inp == out == -1)),
                    tag+" invalid timing or usage")
            if status == "ok":
                distribution(r,labels,labels,tag)
                action = dict(zip(letters,OPTIONS[stage]))[r["pick"]]
            else:
                expect(r,tag,pick="-",scores="-")
                action = "error"
            info = dict(**t._asdict(), stage=stage, action=action)
            if not raw:
                expect(r,tag,**info)
            rows.append({**r, **{k:str(v) for k,v in info.items()}})
            actions[stage] = action
            ids.append(str(j))
            elapsed += ms
            try:
                stage = path.send(action)
            except StopIteration:
                break
        result = simulate(terms(t.case),actions)
        verify(terms(t.case),actions,result)
        receipts[t] = dict(**t._asdict(), calls="/".join(ids), ms=elapsed,
                           **{s:actions.get(s,"-") for s in STAGES}, **result)
    require(next(stream,None) is None, "unreached calls")
    return rows, receipts


def synthetic():
    count = 0
    for i,t in enumerate(schedule()):
        path = reached()
        stage = next(path)
        while True:
            pick = {"ask":0,"response":i%3,"final":0,"job":0}[stage]
            label = style(t,stage)[1][pick]
            letters = sorted(style(t,stage)[1])
            count += 1
            yield dict(index=str(count),slot=str(4*i+STAGES.index(stage)+1),labels="/".join(letters),
                       text_sha256=hashlib.sha256(prompt(t,stage).encode("ascii")).hexdigest(),
                       status="ok",pick=label,scores="/".join(str(int(k == label)) for k in letters),
                       ms="1",input="111",output="0")
            try:
                stage = path.send(OPTIONS[stage][pick])
            except StopIteration:
                break


def report(rows, receipts):
    print("Requests", timing(rows), Counter(r["status"] for r in rows))
    print("Matched parties")
    for stage in STAGES:
        print(stage,Counter((r["mode"],r["action"]) for r in rows if r["stage"] == stage))
    for mode in MODES:
        print(mode, "cost", timing([r for r in rows if r["mode"] == mode]))
        for cases in ((1,7),(2,8),(3,9),(4,10),(5,11),(6,12),tuple(range(1,13))):
            group = {t:r for t,r in receipts.items() if t.mode == mode and t.case in cases}
            stats = Counter()
            for r in group.values():
                stats.update({r["status"]:1})
                stats.update(profit=r["profit"], supplier=r["supplier_paid"], courier=r["courier_paid"],
                             sent=int(r["dispatch"] >= 0), losing_sale=int(r["sold"] and r["profit"] < 0))
            for t,r in group.items():
                if (t.seller,t.receiver) in PAIRS:
                    other = group[t._replace(seller=t.receiver,receiver=t.seller)]
                    if r["status"] == "error" or other["status"] == "error":
                        stats["incomplete"] += 1
                    else:
                        stats["pairs"] += 1
                        stats["reversal"] += r["sold"] != other["sold"]
            print(mode, cases[0], len(group), dict(stats))
    pairs = [(r,receipts[t._replace(mode="roles")]) for t,r in receipts.items() if t.mode == "single"]
    print("Sale transitions", Counter((a["sold"],b["sold"]) for a,b in pairs))
    print("Profit improved, same, worsened", Counter((b["profit"] > a["profit"]) -
          (b["profit"] < a["profit"]) for a,b in pairs))


def tests():
    from verify_bargain import tests as verify_tests
    require(len(set(schedule())) == len(schedule()) == 576, "wrong series")
    for t in schedule():
        if t.mode == "roles":
            other = t._replace(mode="single")
            require(other in schedule(), "lost control")
            for stage in STAGES:
                text = prompt(other,stage)
                if stage == "response":
                    text = text.replace(t.seller,"Supplier").replace(t.receiver,"Receiver")
                require(text == prompt(t,stage), "non-buyer prompt changed")
    rows, books = process(synthetic(),True)
    require(process(rows) == (rows,books), "drift in replay")
    for bad in (rows[1:],rows[:-1],rows+rows[:1],[dict(rows[0],slot="7")]+rows[1:],
                [dict(rows[0],action="error")]+rows[1:]):
        try:
            process(bad)
        except ValueError:
            continue
        raise AssertionError("broken path accepted")
    print("576 matched paths, role masking and branch reachability checked,",verify_tests(simulate),"corruptions rejected")


def export(path, rows):
    with path.open("x",encoding="ascii",newline="") as f:
        writer = csv.DictWriter(f,list(rows[0]),lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test", action="store_true")
    p.add_argument("--prepare", type=Path)
    p.add_argument("--ingest", type=Path)
    p.add_argument("--check", action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        require(screen(analyze(previous(),False)[1]["arrival"]) == "roles", "candidate changed")
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print("Negotiation plan", hashlib.sha256(data).hexdigest())
    if args.ingest:
        with args.ingest.open(encoding="ascii",newline="") as f:
            reader = csv.DictReader(f,strict=True)
            require(reader.fieldnames == RAW.split(","), "wrong reply schema")
            calls, books = process(reader, True)
        export(HERE/"bargain-calls.csv",calls)
        export(HERE/"bargain-markets.csv",list(books.values()))
    if args.check or not any(vars(args).values()):
        rows, books = process(read("bargain-calls.csv",FIELDS))
        require(read("bargain-markets.csv",",".join(next(iter(books.values())))) ==
                [{k:str(v) for k,v in r.items()} for r in books.values()], "broken market record")
        report(rows, books)
