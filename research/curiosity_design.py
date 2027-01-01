"""Price of curiosity. A supplier can pay for yesterday's record before choosing today's order."""
import argparse
import hashlib
from base64 import b64decode
from collections import Counter, namedtuple
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

from adaptive_design import DAYS, PATHS, purchase, rate, transaction
from reputation_design import AUDIT, BANDS, prompt
from trust_design import (ACTIONS, BOOK, FORMATS, HERE, RAW, decode, encode, expect, ledger,
                          raw_rows, read, require, write_csv)
from trust_history import TOKEN, estimate, receipt

SHOPS = (("Oatfield","Hawthorn"), ("Rowlock","Cloudberry"), ("Russet","Windfall"),
         ("Shoreline","Teasel"), ("Granary","Belltower"), ("Windmill","Poplar"),
         ("Bluejay","Redwood"), ("Ashford","Moorland"))
ARMS = ("own","scheduled","selective","agent","p1b2","p2b2","p2b4")
AGENTS = ARMS[3:]
TERMS = dict(zip(ARMS, [(1,4)]*4 + [(1,2),(2,2),(2,4)]))
INFO = ("skip","buy")
BALANCE = "__BALANCE__"
Trade = namedtuple("Trade","block band path seller receiver day arm before switch prob draw menu mapping price budget")
Probe = namedtuple("Probe","block history day price remaining")
FIELDS = ("trade," + ",".join(Trade._fields) +
          ",remaining,prior,quote_id,decision,receipt,spent,history,contract_id,action,observed,"
          "fee,registry,net,net_ev,net_cash," + ",".join(BOOK))
CALLS = RAW + ",trade,kind,block,day,price,remaining,history,answer"


def quote(block,history,day,price,remaining):
    seller,buyer = SHOPS[block-1]
    menu,mapping = FORMATS[(block-1)%4]
    lines = [
        f"You manage {seller}, a supplier. Maximize expected total cash from orders minus information fees through day 20.",
        f"Today is day {day} of 20. You have {remaining} credits left for information. The allowance does not refill.",
        "Each day you choose a guaranteed 3 credits or 5 if the buyer confirms and 0 otherwise.",
        f"{buyer}'s chance of confirming is unknown and can change. Each order has its own draw.",
        f"Latest five observations, oldest first (P = paid, F = failed): {history}.",
        "Only choosing the risky order reveals its result. The next choice uses the latest five observations.",
        "Before today's order you can buy the result of a separate order from this buyer yesterday.",
        "Buying appends that result and drops the oldest. You still choose today's order afterward.",
        f"Price: {price} credit(s) from your cash and allowance. Every future check has this price.",
        "Skipping costs 0. Unspent cash is yours. No orders follow day 20.",
    ]
    options = ("Skip the check.", "Buy the check.")
    return "\n".join(lines+[f"{mapping[int(i)]}: {options[int(i)]}" for i in menu])


@lru_cache(None)
def worlds():
    private, external = Random(20270201), Random(20270202)
    switches = list(range(5,13))
    Random(20270204).shuffle(switches)
    out = {}
    for b,(seller,buyer) in enumerate(SHOPS,1):
        for band,(lo,hi) in BANDS.items():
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
    rng = Random(20270203)
    out = []
    for day in DAYS:
        batch = [Trade(b,band,path,seller,buyer,day,arm,start,switch,rate(path,day,switch,start,end),
                       draws[day-1],*FORMATS[(b-1)%4],*TERMS[arm])
                 for (b,band,path),(seller,buyer,start,end,switch,draws,_) in worlds().items()
                 for arm in (ARMS if band=="wide" else ARMS[:4])]
        rng.shuffle(batch)
        out.extend(batch)
    return tuple(out)


@lru_cache(None)
def probes():
    # These isolated decisions never affect orders, histories or fees.
    out = []
    for b in range(1,9):
        for history in product("FP",repeat=5):
            tape = "".join(history)
            out.append(Probe(b,tape,"-","-","-"))
            out.extend(Probe(b,tape,*terms) for terms in product((2,20),(1,2),(2,4)))
    Random(20270205).shuffle(out)
    return tuple(out)


def probe_text(p):
    if p.price!="-":
        return quote(*p)
    return prompt(Contract(*SHOPS[p.block-1],*FORMATS[(p.block-1)%4]),p.history)


Contract = namedtuple("Contract","seller receiver menu mapping")


def plan():
    # Slot pairs give each possible decision its own address even if it is not reached.
    for n,t in enumerate(schedule(),1):
        tape = references()[1][t[:3]]
        key = f"{t.block}-{t.band}-{t.path}-{t.arm}"
        initial = tape[7:12] if t.day==1 else "-"
        potential = tape[t.day+10] if t.day>1 and t.arm!="own" else "-"
        text = quote(t.block,TOKEN,t.day,t.price,BALANCE) if t.arm in AGENTS and t.day>1 else ""
        ask = (2*n-1,t.arm,key,initial,t.mapping,encode(text),t.day,t.price,t.budget)
        sale = (2*n,"sale",key,"-",t.mapping,encode(prompt(t,TOKEN)),potential,receipt(t.prob,t.draw))
        for line in (ask,sale):
            yield "\t".join(map(str,line))+"\n"
    for i,p in enumerate(probes(),2*len(schedule())+1):
        yield f"{i}\tprobe\t-\t-\t{FORMATS[(p.block-1)%4][1]}\t{encode(probe_text(p))}\n"


def replay(rows,raw=False):
    fields = set((RAW if raw else CALLS).split(","))
    trades,calls,states = [],[],{}

    def ask(slot,trade,kind,block,day,price,remaining,history,text):
        i = len(calls)+1
        require(i<=len(rows),"missing live choice")
        r = rows[i-1]
        options = INFO if kind in ("quote","probe") else ACTIONS
        result = decode(r,fields,i,slot,text,FORMATS[(block-1)%4][1],options)
        meta = dict(trade=trade,kind=kind,block=block,day=day,price=price,remaining=remaining,
                    history=history,answer=result)
        if not raw:
            expect(r,f"call {i}",**meta)
        calls.append({**r,**{k:str(v) for k,v in meta.items()}})
        return i,result

    for n,t in enumerate(schedule(),1):
        key = t[:3]+(t.arm,)
        tape = references()[1][t[:3]]
        past,actions,dates = states.setdefault(key,(tape[:12],[],[]))
        require(len(actions)+1==t.day,"bad sequence")
        left = t.budget-len(dates)*t.price
        prior = past[-5:]
        qid = "-"
        if t.day==1:
            decision = "-"
        elif t.arm in AGENTS:
            decision = "empty"
            if left>=t.price:
                qid,decision = ask(2*n-1,n,"quote",t.block,t.day,t.price,left,prior,
                                   quote(t.block,prior,t.day,t.price,left))
        else:
            decision = purchase(t.arm,t.day,actions,dates)
        bought = decision in ("calendar","failure","silence","buy")
        fee = t.price if bought else 0
        require(left>=fee,"unfunded audit")
        result = "-"
        if bought:
            dates.append(t.day)
            result = tape[t.day+10]
            past += result
        shown = past[-5:]
        cid,action = ask(2*n,n,"contract",t.block,t.day,"-","-",shown,prompt(t,shown))
        book = transaction(t,action,fee)
        row = dict(trade=n,**t._asdict(),remaining=left,prior=prior,quote_id=qid,decision=decision,
                   receipt=result,spent=t.budget-left+fee,history=shown,contract_id=cid,**book)
        trades.append({k:str(v) for k,v in row.items()})
        actions.append((action,book["observed"]))
        if action=="risk":
            past += book["observed"]
        states[key] = past,actions,dates
    for slot,p in enumerate(probes(),2*len(schedule())+1):
        ask(slot,"-","lookup" if p.price=="-" else "probe",
            p.block,p.day,p.price,p.remaining,p.history,probe_text(p))
    require(len(states)==528 and len(trades)==10560 and len(calls)==len(rows),"run length drift")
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
            emit(line,int(slot)%2)
            continue
        day,price,budget = map(int,line[6:])
        if day==1:
            require(key not in states,"duplicate fixture")
            states[key] = opening,0,False,-4,0
        tape,quiet,failed,last,spent = states[key]
        sale = next(instructions).rstrip("\n").split("\t")
        buy = False
        if day>1 and budget-spent>=price:
            if arm in AGENTS:
                buy = (day+int(key.split("-")[0]))%3==0
                emit(line,int(buy),tape[-5:],budget-spent)
            if arm=="scheduled":
                buy = day in (3,8,13,18)
            if arm=="selective":
                buy = (failed or quiet>=2) and day-last>=4
        if buy:
            tape += sale[6]
            last,spent = day,spent+price
        risk = estimate(tape[-5:])=="risk"
        emit(sale,int(risk),tape[-5:])
        states[key] = (tape+sale[7] if risk else tape,0 if risk else quiet+1,
                       risk and sale[7]=="F",last,spent)
    return rows


def records():
    return [{k:str(v) for k,v in r.items()} for r in references()[0]]


def recorded():
    import verify_curiosity as audit
    trades = read("curiosity-trades.csv",FIELDS)
    refs = read("curiosity-audit.csv",AUDIT)
    calls = read("curiosity-calls.csv",CALLS)
    audit.verify(trades,refs,calls)
    require(refs==records() and replay(calls)==(trades,calls),"trade or prompt drift")
    return trades,calls


def export(target,rows,fixture=False):
    trades,calls = replay(rows,raw=True)
    refs = records()
    if not fixture:
        import verify_curiosity as audit
        audit.verify(trades,refs,calls)
        require(target==HERE,"wrong directory")
    files = {"trades":trades,"audit":refs,"calls":calls}
    require(all(not (target/f"curiosity-{name}.csv").exists() for name in files),"existing export")
    for name,data in files.items():
        write_csv(target/f"curiosity-{name}.csv",data)
    print(len(trades),"orders",Counter(r["kind"] for r in calls),Counter(r["status"] for r in calls))


def tests():
    import verify_curiosity as audit
    raw = synthetic()
    trades,calls = replay(raw,True)
    require(replay(calls)==(trades,calls),"round trip")
    for p,r in zip(probes(),calls[-len(probes()):]):
        expect(r,"isolated question",**p._asdict())
    require(len(probes())==len(set(probes()))==2304,"probe coverage")
    require(len(records())==3072 and len(set(schedule()))==10560,"assignment drift")
    require(sum(r["kind"]=="contract" for r in calls)==10560,"missing contract")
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
