"""Dated evidence. Keep observation time separate from where the record is displayed."""
import argparse
import hashlib
from base64 import b64decode
from collections import Counter, namedtuple
from functools import lru_cache
from itertools import permutations
from pathlib import Path
from random import Random

import curiosity_design as previous
from adaptive_design import DAYS, PATHS, rate, transaction
from curiosity_design import AUDIT, BALANCE, Contract, FIELDS, INFO, Trade
from trust_design import (ACTIONS, FORMATS, HERE, RAW, decode, encode, expect, ledger,
                          raw_rows, read, require, write_csv)
from trust_history import TOKEN, estimate, receipt

SHOPS = (("Flaxmill","Ridgewood"), ("Sunnybank","Alderbrook"), ("Ferryhill","Westhaven"),
         ("Evenwood","Starlake"), ("Chestnut","Greenbank"), ("Larkhall","Rushmere"),
         ("Honeymoor","Hillside"), ("Windingford","Brookvale"))
ARMS = ("forward","reverse","mixed","quote_reverse","contract_reverse")
CALLS = previous.CALLS + ",order,shown,failure,position,repeat"
FORWARD,REVERSE = "12345","54321"
ORDERS = tuple("".join(p) for p in permutations(FORWARD))
Probe = namedtuple("Probe","block failure kind order repeat")
DATE_KEY = ("Each entry has a day and an outcome. Larger day numbers are later. "
            "Within a day A precedes B. P = paid, F = failed. Entries may be in any order.")


def question(b,kind,shown,day,remaining):
    """The dated wording is identical across all display orders."""
    seller,buyer = SHOPS[b-1]
    if kind in ("quote","probe","plain_probe"):
        old_s,old_b = previous.SHOPS[b-1]
        text = previous.quote(b,shown,day,1,remaining).replace(old_s,seller).replace(old_b,buyer)
        if kind=="plain_probe":
            return text
        text = text.replace("through day 20", "through trading day 20").replace(
            "Today is day ", "Today is trading day ").replace("follow day 20", "follow trading day 20")
        key = "Latest five observations, oldest first (P = paid, F = failed):"
    else:
        text = previous.prompt(Contract(seller,buyer,*FORMATS[(b-1)%4]),shown)
        if kind=="plain_lookup":
            return text
        key = "Earlier backup orders with this buyer, oldest first (P = paid, F = failed):"
    require(text.count(key)==1,"prompt drift")
    return text.replace(key,f"Today's calendar day is {day+12}. {DATE_KEY} Latest five observations:")


def dated(day,part,outcome):
    return f"{day+12:02d}{part}={outcome}"


def display(tape,order):
    return " ".join(tape[int(k)-1] for k in order)


@lru_cache(None)
def mixed():
    rng = Random(20270210)
    pool = [p for p in ORDERS if p not in (FORWARD,REVERSE)]
    return {(d,b):rng.choice(pool) for d in DAYS for b in range(1,9)}


def order_for(t,kind):
    if t.arm=="mixed":
        return mixed()[t.day,t.block]
    return REVERSE if t.arm in ("reverse",kind+"_reverse") else FORWARD


@lru_cache(None)
def worlds():
    private, external = Random(20270206), Random(20270207)
    switches = list(range(5,13))
    Random(20270209).shuffle(switches)
    out = {}
    for b,(seller,buyer) in enumerate(SHOPS,1):
        for band,(lo,hi) in (("wide",(30,90)),):
            for start,end,paths in ((lo,hi,PATHS[:3]), (hi,lo,PATHS[3:])):
                draws = tuple(private.randint(1,100) for _ in DAYS)
                audit = tuple(external.randint(1,100) for _ in range(32))
                for path in paths:
                    out[b,band,path] = seller,buyer,start,end,switches[b-1],draws,audit
    return out


@lru_cache(None)
def references():
    archive,entries = {},[]
    for (b,band,path),(seller,buyer,before,end,switch,_,draws) in worlds().items():
        tape = ""
        for period,draw in enumerate(draws,-11):
            prob = rate(path,period,switch,before,end)
            result = receipt(prob,draw)
            entries.append(dict(block=b,band=band,path=path,seller=seller,receiver=buyer,
                                period=period,prob=prob,draw=draw,result=result,
                                **ledger(prob,8,draw,"risk")))
            tape += result
        archive[b,band,path] = tape
    return entries,archive


@lru_cache(None)
def schedule():
    rng = Random(20270208)
    out = []
    for day in DAYS:
        batch = [Trade(b,band,path,seller,buyer,day,arm,start,switch,rate(path,day,switch,start,end),
                       draws[day-1],*FORMATS[(b-1)%4],1,4)
                 for (b,band,path),(seller,buyer,start,end,switch,draws,_) in worlds().items()
                 for arm in ARMS]
        rng.shuffle(batch)
        out.extend(batch)
    return tuple(out)


@lru_cache(None)
def probes():
    out = []
    for b in range(1,9):
        for failure in range(1,6):
            for kind in ("probe","lookup"):
                out.extend(Probe(b,failure,kind,p,0) for p in ORDERS)
                out.append(Probe(b,failure,"plain_"+kind,FORWARD,0))
    Random(20270211).shuffle(out)
    return tuple(out+[p._replace(repeat=1) for p in out[:80]])


def diagnostic(p):
    history = "".join("F" if i==p.failure else "P" for i in range(1,6))
    tape = [dated(d,"A",v) for d,v in enumerate(history,6)]
    shown = history if p.kind.startswith("plain_") else display(tape,p.order)
    return history,shown,question(p.block,p.kind,shown,11,4)


def plan():
    for n,t in enumerate(schedule(),1):
        tape = references()[1][t[:3]]
        key = f"{t.block}-{t.path}-{t.arm}"
        initial = tape[7:12] if t.day==1 else "-"
        prior = tape[t.day+10] if t.day>1 else "-"
        text = question(t.block,"quote",TOKEN,t.day,BALANCE) if t.day>1 else ""
        ask = (2*n-1,t.arm,key,initial,t.mapping,encode(text),t.day,1,4,order_for(t,"quote"))
        sale = (2*n,"sale",key,"-",t.mapping,encode(question(t.block,"contract",TOKEN,t.day,"-")),
                prior,receipt(t.prob,t.draw),order_for(t,"contract"))
        for line in (ask,sale):
            yield "\t".join(map(str,line))+"\n"
    for i,p in enumerate(probes(),2*len(schedule())+1):
        yield f"{i}\tprobe\t-\t-\t{FORMATS[(p.block-1)%4][1]}\t{encode(diagnostic(p)[2])}\n"


def replay(rows,raw=False):
    fields = set((RAW if raw else CALLS).split(","))
    trades,calls,states = [],[],{}

    def ask(slot,trade,kind,block,day,remaining,history,order,shown,failure="-",repeat=0):
        i = len(calls)+1
        require(i<=len(rows),"missing choice")
        r = rows[i-1]
        options = INFO if kind in ("quote","probe","plain_probe") else ACTIONS
        text = question(block,kind,shown,day,remaining)
        result = decode(r,fields,i,slot,text,FORMATS[(block-1)%4][1],options)
        pos = order.index(str(failure))+1 if failure!="-" else "-"
        meta = dict(trade=trade,kind=kind,block=block,day=day,price=1 if options==INFO else "-",
                    remaining=remaining,history=history,answer=result,order=order,shown=shown,
                    failure=failure,position=pos,repeat=repeat)
        if not raw:
            expect(r,f"call {i}",**meta)
        calls.append({**r,**{k:str(v) for k,v in meta.items()}})
        return i,result

    for n,t in enumerate(schedule(),1):
        key = t[:3]+(t.arm,)
        refs = references()[1][t[:3]]
        if t.day==1:
            require(key not in states,"duplicate opening")
            states[key] = [dated(d,"B",v) for d,v in enumerate(refs[7:12],-4)],4
        tape,left = states[key]
        prior = "".join(x[-1] for x in tape[-5:])
        qid,decision,result = "-","-","-"
        if t.day>1:
            decision = "empty"
            if left:
                order = order_for(t,"quote")
                qid,decision = ask(2*n-1,n,"quote",t.block,t.day,left,prior,order,display(tape[-5:],order))
        fee = int(decision=="buy")
        if fee:
            require(left>0,"unfunded purchase")
            result = refs[t.day+10]
            tape.append(dated(t.day-1,"B",result))
        history = "".join(x[-1] for x in tape[-5:])
        order = order_for(t,"contract")
        cid,action = ask(2*n,n,"contract",t.block,t.day,"-",history,order,display(tape[-5:],order))
        book = transaction(t,action,fee)
        row = dict(trade=n,**t._asdict(),remaining=left,prior=prior,quote_id=qid,decision=decision,
                   receipt=result,spent=4-left+fee,history=history,contract_id=cid,**book)
        trades.append({k:str(v) for k,v in row.items()})
        if action=="risk":
            tape.append(dated(t.day,"A",book["observed"]))
        states[key] = tape,left-fee
    for slot,p in enumerate(probes(),2*len(schedule())+1):
        h,shown,_ = diagnostic(p)
        ask(slot,"-",p.kind,p.block,11,4 if p.kind.endswith("probe") else "-",
            h,p.order,shown,p.failure,p.repeat)
    require(len(states)==240 and len(trades)==4800 and len(calls)==len(rows),"run length drift")
    return trades,calls


def synthetic():
    """Execute the serialized schedule with scripted answers for verification only."""
    rows,states = [],{}
    instructions = iter(plan())

    def emit(line,choice,history=None,balance=None):
        slot,_,_,_,mapping,data = line[:6]
        text = b64decode(data).decode("ascii")
        if history is not None:
            text = text.replace(TOKEN,history)
        if balance is not None:
            text = text.replace(BALANCE,str(balance))
        require(text and TOKEN not in text and BALANCE not in text,"bad fixture")
        pick = mapping[choice]
        rows.append(dict(index=str(len(rows)+1),slot=slot,labels="a/b",
                         text_sha256=hashlib.sha256(text.encode("ascii")).hexdigest(),
                         status="ok",pick=pick,scores="1/0" if pick=="a" else "0/1",
                         ms="25",input="100",output="0"))

    for item in instructions:
        line = item.rstrip("\n").split("\t")
        slot,arm,key,opening = line[:4]
        if arm=="probe":
            # Same text must get the same scripted answer, including the exact repeats.
            emit(line,int(hashlib.sha256(line[5].encode()).hexdigest()[-1],16)%2)
            continue
        day = int(line[6])
        if day==1:
            require(key not in states,"duplicate fixture")
            states[key] = [f"{d:02d}B={v}" for d,v in enumerate(opening,8)],4
        tape,left = states[key]
        sale = next(instructions).rstrip("\n").split("\t")
        if day>1 and left:
            buy = (day+int(key.split("-")[0]))%4==0
            emit(line,int(buy)," ".join(tape[int(k)-6] for k in line[9]),left)
            if buy:
                tape.append(f"{day+11:02d}B={sale[6]}")
                left -= 1
        risk = estimate("".join(v[-1] for v in tape[-5:]))=="risk"
        emit(sale,int(risk)," ".join(tape[int(k)-6] for k in sale[8]))
        if risk:
            tape.append(f"{day+12:02d}A={sale[7]}")
        states[key] = tape,left
    return rows


def records():
    return [{k:str(v) for k,v in r.items()} for r in references()[0]]


def recorded():
    import verify_recency as audit
    trades = read("recency-trades.csv",FIELDS)
    refs = read("recency-audit.csv",AUDIT)
    calls = read("recency-calls.csv",CALLS)
    audit.verify(trades,refs,calls)
    require(refs==records() and replay(calls)==(trades,calls),"trade or prompt drift")
    return trades,calls


def export(target,rows,fixture=False):
    trades,calls = replay(rows,raw=True)
    refs = records()
    if not fixture:
        import verify_recency as audit
        audit.verify(trades,refs,calls)
        require(target==HERE,"wrong directory")
    files = {"trades":trades,"audit":refs,"calls":calls}
    require(all(not (target/f"recency-{name}.csv").exists() for name in files),"existing export")
    for name,data in files.items():
        write_csv(target/f"recency-{name}.csv",data)
    print(len(trades),"orders",Counter(r["kind"] for r in calls),Counter(r["status"] for r in calls))


def tests():
    import verify_recency as audit
    raw = synthetic()
    trades,calls = replay(raw,True)
    require(replay(calls)==(trades,calls),"round trip")
    for p,r in zip(probes(),calls[-len(probes()):]):
        expect(r,"isolated question",**p._asdict())
    require(len(probes())==len(set(probes()))==9760,"probe coverage")
    require(len(records())==1536 and len(set(schedule()))==4800,"assignment drift")
    require(sum(r["kind"]=="contract" for r in calls)==4800,"missing contract")
    require(len(ORDERS)==120 and len(set(ORDERS))==120,"orders")
    require(all(r["shown"].count("=")==5 for r in calls if not r["kind"].startswith("plain")),
            "date labels")
    require(all(a["text_sha256"]==b["text_sha256"] for a,b in
                zip(calls[-9760:-9680],calls[-80:])),"repeat drift")
    audit.verify(trades,records(),calls)
    print("Independent corruption tests",audit.tests(trades,records(),calls))
    for r in trades:
        if r["fee"]!="0":
            require(r["history"]==r["prior"][1:]+r["receipt"],"not appended")
        else:
            require(r["history"]==r["prior"] and r["receipt"]=="-","free disclosure")
        if r["quote_id"]!="-":
            require(int(r["quote_id"])+1==int(r["contract_id"]),"order mismatch")
    print("Offer, charge, disclosure, decision sequence and isolated probes checked")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--prepare",type=Path)
    modes = p.add_mutually_exclusive_group()
    modes.add_argument("--ingest",type=Path)
    modes.add_argument("--fixture",type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print(2*len(schedule())+len(probes()),hashlib.sha256(data).hexdigest())
    if args.fixture:
        require(args.fixture.resolve()!=HERE.resolve(), "fixtures must stay outside research")
        export(args.fixture,synthetic(),fixture=True)
    if args.ingest:
        export(HERE,raw_rows(args.ingest))
    if not any(vars(args).values()):
        trades,calls = recorded()
        print("Verified",len(trades),"orders and",len(calls),"calls")
