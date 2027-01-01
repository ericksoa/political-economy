"""Exploratory continuations of earlier refusals. The customer's extra wait is imposed."""
import argparse
import base64
import csv
import hashlib
from collections import Counter
from functools import lru_cache
from pathlib import Path
from random import Random

import pairing_negotiation as old
from reoffer_design import (Market, OPTIONS, HERE, RAW, distribution, expect, identities, read, require,
                            simulate, style)
from transfer_results import timing
from verify_reoffer import route, verify_prefix

SOURCES = {
    "bargain-calls.csv":"42cea9e93600f4430492ed6e94898e3940d218c6ed290b59837dfb986399f668",
    "bargain-markets.csv":"81719fae1213cb5a17e255a89b76a000aae714707619c87fd546544905b153e3",
}
REFUSAL = dict(ask="offer",response="counter",final="refuse")
STEPS = ("renew","retry","job")
FIELDS = RAW + ",parent,original_calls,grace,stage,action"


@lru_cache(None)
def cohort():
    for name,digest in SOURCES.items():
        require(hashlib.sha256((HERE/name).read_bytes()).hexdigest() == digest, "historical data changed")
    _,books = old.process(read("bargain-calls.csv",old.FIELDS))
    previous = read("bargain-markets.csv", ",".join(next(iter(books.values()))))
    require(previous == [{k:str(v) for k,v in r.items()} for r in books.values()], "unmatched parent")
    parents = {}
    for i,(t,r) in enumerate(books.items(),1):
        if r["status"] == "refuse":
            require(t.case in (6,12) and {s:r[s] for s in REFUSAL} == REFUSAL and
                    r["job"] == "-" and r["supplier_stock"] == 1 and not r["sold"], "unexpected state")
            parents[i] = (t,r["calls"])
    require(len(parents) == 74, "cohort drift")
    return parents


@lru_cache(None)
def schedule():
    rng = Random(20270114)
    ids = list(cohort())
    rng.shuffle(ids)
    return [(i,g) for j,i in enumerate(ids) for g in ((2,4) if j%2 else (4,2))]


def terms(t, grace):
    require(type(grace) is int and grace in (0,2,4), "invalid customer wait")
    p,w,r,c,d,b = old.terms(t.case)
    return p,w,r,c,d+grace,b


def prompt(t, grace, stage):
    if stage == "job":
        return old.prompt(t,stage)
    masked = t._replace(mode="buyer" if t.mode == "roles" else "named")
    src,dst = identities(masked,stage)
    price,wage,trip,retail,deadline,till = terms(t,grace)
    owner = src if stage == "renew" else dst
    lines = [
        f"You manage the {owner} shop. Maximize your own shop's closing cash.",
        f"{src} has 15 credits and one spare meal worth zero if kept. {dst} has {till} credits and no meals.",
        f"{src} offered the meal for {price} credits. {dst} countered at 1. {src} refused and talks ended.",
        f"After that refusal the customer now agrees to wait {grace} more minutes.",
        f"The customer pays {retail} at {dst} if served by minute {deadline} inclusive.",
        f"One last deal at the original price dispatches at minute 6 and arrives at minute {6+trip}.",
        f"At pickup {dst} pays {src} {price} and pays a courier {wage} credits.",
        "No courier means no deal. No refunds. A late meal has no value. No further counteroffers.",
    ]
    if stage == "renew":
        lines.append(f"If you confirm, {dst} can buy or pass.")
        choices = [f"Confirm the original price of {price} credits.", "Withdraw the quote."]
    else:
        lines.append(f"{src} has confirmed the original price.")
        choices = [f"Buy at the original price of {price} credits.", "Pass and end talks."]
    menu,letters = style(t,stage)
    return "\n".join(lines+[f"{letters[int(j)]}: {choices[int(j)]}" for j in menu])


def plan():
    for i,(parent,grace) in enumerate(schedule()):
        t,_ = cohort()[parent]
        for j,stage in enumerate(STEPS):
            data = base64.b64encode(prompt(t,grace,stage).encode("ascii")).decode()
            yield f"{3*i+j+1}\t{parent}\t{stage}\t{grace}\t{style(t,stage)[1]}\t{data}\n"


def settle(t, grace, extra, delay):
    """Audit continuation against an independent accounting identity for these two deals."""
    require(t.case in (6,12) and extra.keys() <= set(STEPS), "historical actions changed")
    actions = dict(REFUSAL, **extra)
    verify_prefix(REFUSAL, actions)
    branch = route(actions, grace > 0)
    result = simulate(terms(t,grace), "reopen", actions, delay)
    price,wage,trip,retail,deadline,till = old.terms(t.case)
    sent = int(extra.get("job") == "take")
    sold = int(sent and grace >= 2+delay)
    due,paid,income = sent*price,sent*wage,sold*retail
    status = ("expired" if not grace else ("sold" if sold else "late") if sent else
              "decline" if extra.get("retry") == "pass" else next(extra[k] for k in reversed(STEPS) if k in extra))
    expected = dict(status=status, eligible=int(grace > 0), route=branch,
                    dispatch=6 if sent else -1, arrival=deadline+2+delay if sent else -1,
                    supplier_paid=due, courier_paid=paid, sold=sold, retail=income,
                    supplier_cash=15+due, receiver_cash=till+income-due-paid, customer_cash=retail-income,
                    supplier_stock=1-sent, receiver_stock=sent-sold, profit=income-due-paid)
    require(result == expected and 6+trip == deadline+2, "invalid inherited settlement")
    return result


def process(records, raw=False):
    stream = iter(records)
    rows,receipts = [],[]
    columns = set((RAW if raw else FIELDS).split(","))
    for i,(parent,grace) in enumerate(schedule()):
        t,original = cohort()[parent]
        ids,extra = [],{}
        for j,stage in enumerate(STEPS):
            r = next(stream,None)
            n = len(rows)+1
            tag = f"request {n}"
            require(type(r) is dict and r.keys() == columns and all(type(v) is str for v in r.values()),
                    tag+" missing call")
            ms,inp,out = (int(r[k]) for k in ("ms","input","output"))
            expect(r,tag,index=n,slot=3*i+j+1,labels="a/b",ms=ms,input=inp,output=out,
                   text_sha256=hashlib.sha256(prompt(t,grace,stage).encode("ascii")).hexdigest())
            status = r["status"]
            require(status in ("ok","error","late","invalid") and ms >= 0 and
                    (status == "late") == (ms >= 20000) and
                    ((0 < inp < 2**31 and out == 0) or (status != "ok" and inp == out == -1)),
                    tag+" timing or usage")
            if status == "ok":
                distribution(r,tuple("ab"),tuple("ab"),tag)
                a = dict(zip(style(t,stage)[1], OPTIONS[stage]))[r["pick"]]
            else:
                expect(r,tag,pick="-",scores="-")
                a = "error"
            info = dict(parent=parent, original_calls=original, grace=grace, stage=stage, action=a)
            if not raw:
                expect(r,tag,**info)
            rows.append({**r,**{k:str(v) for k,v in info.items()}})
            ids.append(str(n))
            extra[stage] = a
            if a != OPTIONS[stage][0]:
                break
        for g in ([0,grace] if i%2 == 0 else [grace]):
            choices = extra if g else {}
            result = settle(t,g,choices,0)
            shock = settle(t,g,choices,2)
            receipts.append(dict(parent=parent,original_calls=original,**t._asdict(),grace=g,
                                 calls="/".join(ids) if g else "-",
                                 **{s:choices.get(s,"-") for s in STEPS},**result,
                                 delayed_sold=shock["sold"],delayed_profit=shock["profit"]))
    require(next(stream,None) is None and len({(r["parent"],r["grace"]) for r in receipts}) == 222,
            "unexpected record count")
    return rows,receipts


def report(rows,receipts):
    print("New calls",timing(rows),Counter(r["status"] for r in rows))
    for g in (0,2,4):
        for mode in ("single","roles","both"):
            arm = [r for r in receipts if r["grace"] == g and (mode=="both" or r["mode"] == mode)]
            totals = Counter()
            for r in arm:
                totals[r["status"]] += 1
                totals.update(confirmed=r["renew"]=="confirm", agreed=r["retry"]=="buy",
                              sender=r["supplier_paid"], courier=r["courier_paid"], buyer=r["profit"],
                              delayed=r["delayed_sold"], delayed_buyer=r["delayed_profit"])
            print(g,mode,len(arm),dict(totals))
    by_id = {(r["parent"],r["grace"]):r for r in receipts}
    print("Sales two to four",dict(Counter((by_id[i,2]["sold"],by_id[i,4]["sold"]) for i in cohort())))


def tests():
    require(len(schedule()) == len(set(schedule())) == 148, "wrong schedule")
    rows = []
    for i,(parent,g) in enumerate(schedule()):
        t,_ = cohort()[parent]
        for stage in STEPS:
            pick = style(t,stage)[1][0]
            n = len(rows)+1
            rows.append(dict(index=str(n),slot=str(n),labels="a/b",status="ok",ms="1",input="123",
                             output="0",pick=pick,scores="1/0" if pick=="a" else "0/1",
                             text_sha256=hashlib.sha256(prompt(t,g,stage).encode("ascii")).hexdigest()))
        for extra in (dict(renew="withdraw"), dict(renew="confirm",retry="pass"),
                      dict(renew="confirm",retry="buy",job="skip"), dict(renew="error")):
            require(settle(t,g,extra,0)["supplier_cash"] == 15, "unearned payment")
    exported,books = process(rows,True)
    require(process(exported) == (exported,books) and sum(r["sold"] for r in books)==148 and
            sum(r["delayed_sold"] for r in books)==74, "incorrect delay or control counts")
    for bad in (exported[1:],exported[:-1],exported+exported[:1],
                [dict(exported[0],original_calls="0")]+exported[1:],
                [dict(exported[0],grace="9")]+exported[1:]):
        try:
            process(bad)
        except ValueError:
            continue
        raise AssertionError("broken continuation accepted")
    print("74 original refusals, 222 matched continuation controls and prepayment checks passed")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--prepare",type=Path)
    p.add_argument("--ingest",type=Path)
    p.add_argument("--check",action="store_true")
    args=p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data="".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print(len(schedule())*3,hashlib.sha256(data).hexdigest())
    if args.ingest:
        with args.ingest.open(encoding="ascii",newline="") as f:
            reader=csv.DictReader(f,strict=True)
            require(reader.fieldnames == RAW.split(","), "wrong header")
            rows,books=process(reader,True)
        old.export(HERE/"grace-calls.csv",rows)
        old.export(HERE/"grace-markets.csv",books)
    if args.check or not any(vars(args).values()):
        rows,books=process(read("grace-calls.csv",FIELDS))
        require(read("grace-markets.csv",",".join(books[0])) ==
                [{k:str(v) for k,v in r.items()} for r in books], "grace receipt mismatch")
        report(rows,books)
