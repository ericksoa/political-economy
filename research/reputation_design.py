"""Matched buyer histories, blinded reliability switches and paid verification."""
import argparse
import hashlib
from base64 import b64decode
from collections import Counter, namedtuple
from functools import lru_cache
from pathlib import Path
from random import Random

from trust_design import (ACTIONS, BOOK, FORMATS, HERE, RAW, answer, decode, encode, expect,
                          ledger, question, raw_rows, read, require, write_csv)
from trust_history import TOKEN, estimate, receipt

SHOPS = (("Keswick","Briar"), ("Asterfall","Cairn"), ("Fennel","Beaconhill"),
         ("Rowanfield","Estuary"), ("Pinegate","Fairway"), ("Bluebell","Ravine"),
         ("Westmere","Suncrest"), ("Heatherby","Wheatley"), ("Nettle","Dovetail"),
         ("Woodrush","Elmbridge"), ("Rosebay","Oriole"), ("Whitethorn","Sandbar"))
BANDS = {"wide": (30,90), "near": (55,65)}
ARMS = ("full","recent","own","own5","audit","audit5")
SHORT = ("recent","own5","audit5")
PUBLIC = ("full","recent")
CHECKS = (2,6,10,14)
Trial = namedtuple("Trial","block band path seller receiver day arm before prob draw menu mapping")
FIELDS = (RAW + "," + ",".join(Trial._fields) +
          ",history,action,observed,fee,registry,net,net_ev,net_cash," + ",".join(BOOK))
AUDIT = "block,band,path,seller,receiver,period,prob,draw,result," + ",".join(BOOK)


@lru_cache(None)
def worlds():
    # Within each origin, the changed buyer and the stable twin get identical latent draws.
    private, external = Random(20270125), Random(20270126)
    out = {}
    for b, (seller,buyer) in enumerate(SHOPS,1):
        for band,(lo,hi) in BANDS.items():
            for start,end,paths in ((lo,hi,("up","low")), (hi,lo,("down","high"))):
                draws = [private.randint(1,100) for _ in range(16)]
                audit = [external.randint(1,100) for _ in range(28)]
                for path,prob in zip(paths,(end,start)):
                    out[b,band,path] = seller,buyer,start,prob,draws,audit
    return out


@lru_cache(None)
def references():
    archive, entries = {}, []
    for (b,band,path),(seller,buyer,before,prob,_,draws) in worlds().items():
        tape = ""
        for period,draw in enumerate(draws,-11):
            rate = before if period <= 0 else prob
            book = ledger(rate,8,draw,"risk")
            result = receipt(rate,draw)
            entries.append(dict(block=b,band=band,path=path,seller=seller,receiver=buyer,
                                period=period,prob=rate,draw=draw,result=result,**book))
            tape += result
        archive[b,band,path] = tape
    return entries,archive


@lru_cache(None)
def schedule():
    rng = Random(20270127)
    out = []
    for day in range(1,17):
        batch = [Trial(b,band,path,seller,buyer,day,arm,start,prob,draws[day-1],*FORMATS[(b-1)%4])
                 for (b,band,path),(seller,buyer,start,prob,draws,_) in worlds().items()
                 for arm in ARMS]
        rng.shuffle(batch)
        out.extend(batch)
    return tuple(out)


def prompt(t,shown):
    evidence = ("This buyer's confirmation chance is unknown and can change over time. "
                "Earlier backup orders with this buyer, oldest first (P = paid, F = failed): "
                +shown+".")
    return question(t.seller,t.receiver,8,evidence,t.menu,t.mapping)


def disclosure(t):
    tape = references()[1][t[:3]]
    if t.day == 1:
        return tape[:12]
    if t.arm in PUBLIC or (t.arm in ("audit","audit5") and t.day in CHECKS):
        return tape[10+t.day]  # index 12 is the first day, visible on the second
    return ""


def plan():
    # One stream per world and arm. Only field six, with earlier observations, goes to the model.
    for i,t in enumerate(schedule(),1):
        key = f"{t.block}-{t.band}-{t.path}-{t.arm}"
        initial = disclosure(t) if t.day == 1 else "-"
        incoming = disclosure(t) if t.day > 1 else ""
        private = receipt(t.prob,t.draw) if t.arm not in PUBLIC else "-"
        window = 5 if t.arm in SHORT else 0
        parts = (i,"own",key,initial,t.mapping,encode(prompt(t,TOKEN)),private,incoming or "-",window)
        yield "\t".join(map(str,parts))+"\n"


def transaction(t,action):
    book = ledger(t.prob,8,t.draw,action)
    observed = receipt(t.prob,t.draw) if action == "risk" else "-"
    # The registry bills at close even if the attempted decision failed.
    fee = int(t.arm in ("audit","audit5") and t.day in CHECKS)
    net = (book["supplier_paid"] if action != "error" else 0) - fee
    value = (book["ev"] if action != "error" else 0) - 100*fee
    return dict(action=action,observed=observed,fee=fee,registry=fee,net=net,
                net_ev=value,net_cash=15+net,**book)


def replay(rows=None,raw=False,policy=None):
    """With a rule, recompute its private record from its own decisions."""
    if policy is None:
        require(len(rows) == len(schedule()), "missing decisions")
    fields = set((RAW if raw else FIELDS).split(","))
    out, prior = {}, {}
    for i,t in enumerate(schedule(),1):
        key = t[:3]+(t.arm,)
        tape = prior.get(key,"")+disclosure(t)
        shown = tape[-5:] if t.arm in SHORT else tape
        if policy is None:
            r = rows[i-1]
            action = decode(r,fields,i,i,prompt(t,shown),t.mapping,ACTIONS)
        else:
            r = {}
            action = policy(shown)
        meta = dict(**t._asdict(),history=shown,**transaction(t,action))
        if policy is None and not raw:
            expect(r,f"call {i}",**meta)
        out[t] = {**r, **{k:str(v) for k,v in meta.items()}}
        if t.arm not in PUBLIC and action == "risk":
            tape += meta["observed"]
        prior[key] = tape
    require(len(out)==9216 and len(prior)==576, "missing stream")
    return out


def synthetic():
    """Exercise the Windows template using only the serialized instructions."""
    rows,state = [],{}
    for line in plan():
        n,_,key,initial,mapping,data,post,extra,width = line.strip().split("\t")
        if initial != "-":
            require(key not in state, "duplicate opening")
            state[key] = initial
        if extra != "-":
            state[key] += extra
        shown = state[key][-int(width):]
        text = b64decode(data).decode("ascii").replace(TOKEN,shown)
        action = estimate(shown)
        rows.append(answer(n,text,mapping,action))
        if action == "risk" and post != "-":
            state[key] += post
    return [{k:r[k] for k in RAW.split(",")} for r in rows]


def records():
    return [{k:str(v) for k,v in r.items()} for r in references()[0]]


def recorded():
    import verify_reputation as audit
    refs = read("reputation-audit.csv",AUDIT)
    require(refs == records(), "reference drift")
    rows = read("reputation-calls.csv",FIELDS)
    audit.verify(rows,refs)
    return replay(rows)


def export(target,rows,fixture=False):
    panel = replay(rows,raw=True)
    calls = list(panel.values())
    if not fixture:
        import verify_reputation as audit
        audit.verify(calls,records())
        require(target == HERE,"export location")
    for name in ("calls","audit"):
        require(not (target/f"reputation-{name}.csv").exists(), "existing file")
    write_csv(target/"reputation-calls.csv",calls)
    write_csv(target/"reputation-audit.csv",records())
    print(len(calls),dict(Counter(r["status"] for r in calls)))


def tests():
    import verify_reputation as audit
    raw = synthetic()
    panel = replay(raw,True)
    rows = list(panel.values())
    require(replay(rows)==panel, "round trip")
    expected = replay(policy=estimate)
    for t,r in panel.items():
        require(all(r[k]==v for k,v in expected[t].items()),"rule record drift")
        require(prompt(t,r["history"])==prompt(t._replace(prob=1,draw=2,path="x",day=0),r["history"]),
                "hidden state in question")
    require(sum(int(r["fee"]) for r in rows)==768,"fee mismatch")
    require(len(records())==2688,"reference size")
    require(transaction(next(t for t in panel if t.arm=="audit" and t.day==2),"error")["net"]==-1,
            "failure lost registry fee")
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
