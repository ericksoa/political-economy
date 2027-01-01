"""Learn from the past without disclosing a buyer’s current rate or change date."""
import argparse
import hashlib
from base64 import b64decode
from collections import Counter, namedtuple
from functools import lru_cache
from pathlib import Path
from random import Random

from trust_design import (ACTIONS, BOOK, FORMATS, HERE, RAW, answer, decode, encode, expect,
                          ledger, raw_rows, read, require, write_csv)
from trust_history import TOKEN, estimate, receipt
from reputation_design import AUDIT, BANDS, prompt

SHOPS = (("Bracken","Alderwick"), ("Tamarack","Moonbay"), ("Frostmill","Kestrel"),
         ("Longmere","Hillcrest"), ("Redgate","Marigold"), ("Cedarbank","Mistral"),
         ("Lockwood","Plover"), ("Highfield","Bridgely"))
PATHS = ("up","boost","low","down","dip","high")
PUBLIC = ("full","recent","adaptive")
PRIVATE = ("own","scheduled","selective")
ARMS = PUBLIC + PRIVATE
CHECKS = (3,8,13,18)
DAYS = range(1,21)
Trial = namedtuple("Trial","block band path seller receiver day arm before switch prob draw menu mapping")
FIELDS = (RAW + "," + ",".join(Trial._fields) +
          ",available,trigger,check,spent,history,action,observed,fee,registry,net,net_ev,net_cash,"
          + ",".join(BOOK))


def rate(path,day,switch,start,end):
    changed = path in ("up","down") or (path in ("boost","dip") and day < switch+4)
    return end if day >= switch and changed else start


@lru_cache(None)
def worlds():
    private, external = Random(20270128), Random(20270129)
    switches = list(range(5,13))
    Random(20270131).shuffle(switches)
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
    rng = Random(20270130)
    out = []
    for day in DAYS:
        batch = [Trial(b,band,path,seller,buyer,day,arm,start,switch,rate(path,day,switch,start,end),
                       draws[day-1],*FORMATS[(b-1)%4])
                 for (b,band,path),(seller,buyer,start,end,switch,draws,_) in worlds().items()
                 for arm in ARMS]
        rng.shuffle(batch)
        out.extend(batch)
    return tuple(out)


def window(arm,past):
    """Public memory can expand again. No action, fee or hidden variable enters this test."""
    if arm == "full":
        return past,"-"
    if arm == "adaptive":
        old = estimate(past[:-5])
        paid = past[-5:].count("P")
        if old == "sure" and paid >= 4:
            return past[-5:],"up"
        if old == "risk" and paid <= 2:
            return past[-5:],"down"
        return past,"-"
    require(arm in PRIVATE or arm=="recent","unknown arm")
    return past[-5:],"-"


def purchase(arm,day,actions,dates):
    """Decide first. The policy never receives the result it is about to buy."""
    if arm == "scheduled" and day in CHECKS:
        return "calendar"
    if arm == "selective" and actions and len(dates)<4 and (not dates or day-dates[-1]>=4):
        if actions[-1][1]=="F":
            return "failure"
        if len(actions)>=2 and actions[-1][0]==actions[-2][0]=="sure":
            return "silence"
    return "-"


def plan():
    # Public questions are independent of choices. Private disclosure runs in the client.
    for i,t in enumerate(schedule(),1):
        tape = references()[1][t[:3]]
        key = f"{t.block}-{t.band}-{t.path}-{t.arm}"
        if t.arm in PUBLIC:
            shown,_ = window(t.arm,tape[:11+t.day])
            initial,prior,post = "-","-","-"
        else:
            shown = TOKEN
            initial = tape[:12] if t.day==1 else "-"
            prior = tape[t.day+10] if t.day>1 and t.arm!="own" else "-"
            post = receipt(t.prob,t.draw)
        parts = (i,t.arm,key,initial,t.mapping,encode(prompt(t,shown)),post,prior,t.day)
        yield "\t".join(map(str,parts))+"\n"


def transaction(t,action,fee):
    book = ledger(t.prob,8,t.draw,action)
    observed = receipt(t.prob,t.draw) if action=="risk" else "-"
    net = (book["supplier_paid"] if action!="error" else 0)-fee
    value = (book["ev"] if action!="error" else 0)-100*fee
    return dict(action=action,observed=observed,fee=fee,registry=fee,net=net,
                net_ev=value,net_cash=15+net,**book)


def replay(rows=None,raw=False,policy=None):
    """Rebuild the supplier's information separately for every adaptive policy and path."""
    if policy is None:
        require(len(rows)==len(schedule()),"incomplete panel")
    fields = set((RAW if raw else FIELDS).split(","))
    out,prior = {},{}
    for i,t in enumerate(schedule(),1):
        reference = references()[1][t[:3]]
        key = t[:3]+(t.arm,)
        actions,dates = prior.setdefault(key,([],[]))
        require(len(actions)+1==t.day,"private clock mismatch")
        check = purchase(t.arm,t.day,actions,dates)
        if check!="-":
            dates.append(t.day)
        if t.arm in PUBLIC:
            tape = reference[:11+t.day]
        else:
            tape = reference[:12]
            for day,(_,result) in enumerate(actions,1):
                if result!="-":
                    tape += result
                if day+1 in dates:
                    tape += reference[day+11]
        shown,trigger = window(t.arm,tape)
        if policy is None:
            r = rows[i-1]
            action = decode(r,fields,i,i,prompt(t,shown),t.mapping,ACTIONS)
        else:
            r = {}
            action = policy(shown)
        meta = dict(**t._asdict(),available=tape,trigger=trigger,check=check,spent=len(dates),
                    history=shown,**transaction(t,action,int(check!="-")))
        if policy is None and not raw:
            expect(r,f"call {i}",**meta)
        out[t] = {**r,**{k:str(v) for k,v in meta.items()}}
        actions.append((action,meta["observed"]))
    require(len(out)==11520 and len(prior)==576,"stream drift")
    return out


def synthetic():
    """Emulate the client with a counting rule. Use only the instructions in the schedule."""
    rows,states = [],{}
    for line in plan():
        n,arm,key,opening,mapping,data,post,extra,day = line.strip().split("\t")
        day = int(day)
        text = b64decode(data).decode("ascii")
        if arm in PRIVATE:
            if opening!="-":
                require(key not in states,"duplicate opening")
                states[key] = opening,0,False,-4,0
            tape,quiet,failed,last,spent = states[key]
            scheduled = arm=="scheduled" and day in CHECKS
            selective = arm=="selective" and (failed or quiet>=2) and day-last>=4 and spent<4
            if scheduled or selective:
                require(extra in ("P","F"),"missing evidence")
                tape += extra
                last,spent = day,spent+1
            shown = tape[-5:]
            text = text.replace(TOKEN,shown)
        else:
            shown = text.split("F = failed): ")[1].split(".")[0]
        action = estimate(shown)
        rows.append(answer(n,text,mapping,action))
        if arm in PRIVATE:
            risk = action=="risk"
            states[key] = (tape+post if risk else tape,0 if risk else quiet+1,risk and post=="F",last,spent)
    return [{k:r[k] for k in RAW.split(",")} for r in rows]


def records():
    return [{k:str(v) for k,v in r.items()} for r in references()[0]]


def recorded():
    import verify_adaptive as audit
    refs = read("adaptive-audit.csv",AUDIT)
    require(refs == records(), "reference drift")
    rows = read("adaptive-calls.csv",FIELDS)
    audit.verify(rows,refs)
    return replay(rows)


def export(target,rows,fixture=False):
    panel = replay(rows,raw=True)
    calls = list(panel.values())
    if not fixture:
        import verify_adaptive as audit
        audit.verify(calls,records())
        require(target == HERE,"export location")
    for name in ("calls","audit"):
        require(not (target/f"adaptive-{name}.csv").exists(), "existing file")
    write_csv(target/"adaptive-calls.csv",calls)
    write_csv(target/"adaptive-audit.csv",records())
    print(len(calls),dict(Counter(r["status"] for r in calls)))


def tests():
    import verify_adaptive as audit
    raw = synthetic()
    panel = replay(raw,True)
    rows = list(panel.values())
    require(replay(rows)==panel, "round trip")
    expected = replay(policy=estimate)
    for t,r in panel.items():
        require(all(r[k]==v for k,v in expected[t].items()),"rule record drift")
        require(prompt(t,r["history"])==prompt(t._replace(prob=1,draw=2,path="x",day=0),r["history"]),
                "hidden state in question")
    require(sum(int(r["fee"]) for t,r in panel.items() if t.arm=="scheduled")==384,"audit calendar")
    require(len(records())==3072,"reference size")
    require(transaction(schedule()[0],"error",1)["net"]==-1,"failure lost registry fee")
    require(window("adaptive","FFFFFFFPPPPF")==("PPPPF","up") and
            window("adaptive","PPPPPPPFFPFP")==("FFPFP","down") and
            window("adaptive","FFFFFFFPPPFF")[1]=="-","trigger boundary")
    require(purchase("selective",2,[("risk","F")],[])=="failure" and
            purchase("selective",5,[("sure","-")]*4,[2])=="-" and
            purchase("selective",6,[("sure","-")]*5,[2])=="silence" and
            purchase("selective",19,[("sure","-")]*18,[2,6,10,14])=="-","check limits")
    audit.verify(rows,records())
    print("Matched streams, schedule, private histories, blinded text, fees and failure controls checked")
    print("Independent corruption tests",audit.tests(rows,records()))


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
        print(len(schedule()),hashlib.sha256(data).hexdigest())
    if args.fixture:
        require(args.fixture.resolve()!=HERE.resolve(), "fixtures must stay outside research")
        export(args.fixture,synthetic(),fixture=True)
    if args.ingest:
        export(HERE,raw_rows(args.ingest))
    if not any(vars(args).values()):
        print("Verified",len(recorded()),"decisions")
