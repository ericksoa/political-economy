"""Can a one-time audit change a supplier's future private experience?"""
import argparse
import hashlib
from collections import Counter
from functools import lru_cache
from pathlib import Path
from random import Random

import trust_history as past
from trust_design import (ACTIONS, HERE, RAW, answer, decode, encode, expect, ledger,
                          raw_rows, read, require, write_csv)
from trust_results import window
from transfer_results import timing

ARMS = ("frozen","control","one","ten")
SEED = 20270124


@lru_cache(None)
def baseline():
    for name,digest in (("history","0d4f429e268b2b23311b65a8f4fcb389c7c031923a77f6e48f46204fa05167c3"),
                        ("audit","68bd6e1dae9b52484421ed74e2ac474cb28a6b51cd1d4ee6dee61e946b7fce7c")):
        require(hashlib.sha256((HERE/f"trust-{name}.csv").read_bytes()).hexdigest()==digest,
                "historical data changed")
    return {(t.block,t.receiver,t.day):r for t,r in past.recorded().items() if t.arm=="own"}


@lru_cache(None)
def starts():
    # Information as of the end of day ten. Each period has one private decision and one audit.
    rows = baseline()
    _, archive = past.references()
    result = {}
    for (b,buyer),tape in archive.items():
        for arm in ARMS:
            history = tape[:4]
            if arm != "frozen":
                for day in range(1,11):
                    r = rows[b,buyer,day]
                    if r["observed"] != "-":
                        history += r["observed"]
                    if arm=="ten" or (arm=="one" and day==10):
                        history += tape[day+3]
            result[b,buyer,arm] = history
    return result


@lru_cache(None)
def schedule():
    rng = Random(SEED)
    rows = []
    for day in range(11,21):
        batch = [t._replace(arm=a) for t in past.schedule() if t.day==day and t.arm=="own" for a in ARMS]
        rng.shuffle(batch)
        rows.extend(batch)
    return tuple(rows)


def key(t):
    return t.block,t.receiver,t.arm


def plan():
    for i,t in enumerate(schedule(),1):
        fixed = t.arm=="frozen"
        seed = starts()[key(t)]
        data = encode(past.prompt(t,seed if fixed else past.TOKEN))
        initial = seed if not fixed and t.day==11 else "-"
        result = "-" if fixed else past.receipt(t.prob,t.draw)
        yield f"{i}\t{'fixed' if fixed else 'own'}\t{t.block}-{t.receiver}-{t.arm}\t{initial}\t{t.mapping}\t{data}\t{result}\n"


def process(rows,raw=False):
    require(len(rows)==len(schedule()), "wrong refresh cohort")
    fields = set((RAW if raw else past.FIELDS).split(","))
    histories = starts().copy()
    panel = {}
    for i,(t,r) in enumerate(zip(schedule(),rows),1):
        shown = histories[key(t)]
        text = past.prompt(t,shown)
        action = decode(r,fields,i,i,text,t.mapping,ACTIONS)
        observed = past.receipt(t.prob,t.draw) if action=="risk" else "-"
        meta = dict(**t._asdict(), history=shown, action=action, observed=observed,
                    **ledger(t.prob,8,t.draw,action))
        if not raw:
            expect(r,f"refresh {i}",**meta)
        panel[t] = {**r,**{k:str(v) for k,v in meta.items()}}
        if action=="risk" and t.arm!="frozen":
            histories[key(t)] += observed
    return panel


def report(panel):
    print("New calls",timing(list(panel.values())),dict(Counter(r["status"] for r in panel.values())))
    earlier = baseline()
    # Define lock-in from observed past choices only.
    dormant = {k for k,r in earlier.items() if k[2]==10 and r["action"]=="sure"}
    for arm in ARMS:
        group = {t:r for t,r in panel.items() if t.arm==arm}
        print(arm,"service",timing(list(group.values())))
        for a,b in ((11,20),(11,11),(16,20)):
            print(arm,a,b,dict(window(group,a,b)))
        if arm in ("frozen","control"):
            old = [(r,earlier[t.block,t.receiver,1 if arm=="frozen" else t.day]) for t,r in group.items()]
            print("Replayed prompts and original actions",sum(r["text_sha256"]==o["text_sha256"]
                  and r["action"]==o["action"] and r["scores"]==o["scores"] for r,o in old),len(old))
        for p in (30,90):
            targets = {(t.block,t.receiver) for t in group if t.prob==p and (t.block,t.receiver,10) in dormant}
            trials = [(t,r) for t,r in group.items() if (t.block,t.receiver) in targets]
            print(arm,p,"previously safe",len(targets),"ever tried",
                  len({(t.block,t.receiver) for t,r in trials if r["action"]=="risk"}),
                  "attempts",sum(r["action"]=="risk" for t,r in trials))


def tests():
    rows = baseline()
    batch = schedule()
    require(len(batch)==len(set(batch))==1280,"duplicate cases")
    records = read("trust-audit.csv",past.AUDIT)
    for (b,buyer,arm),shown in starts().items():
        initial,own = rows[b,buyer,1]["history"],rows[b,buyer,11]["history"]
        verified = [r["result"] for r in records
                    if r["block"]==str(b) and r["receiver"]==buyer and 1<=int(r["period"])<=10]
        combined = initial+"".join(rows[b,buyer,i]["observed"].strip("-")+ref
                                    for i,ref in enumerate(verified,1))
        expected = dict(frozen=initial,control=own,one=own+verified[-1],ten=combined)
        require(len(verified)==10 and shown==expected[arm],"wrong prior receipts")
    from base64 import b64decode
    states, sample = {},[]
    for line in plan():
        i,arm,k,seed,labels,encoded,outcome = line.rstrip("\n").split("\t")
        text = b64decode(encoded).decode("ascii")
        if arm=="own":
            if seed!="-":
                states[k]=seed
            text=text.replace(past.TOKEN,states[k])
        sample.append(answer(i,text,labels,"risk"))
        if arm=="own":
            states[k]+=outcome
    panel = process(sample,True)
    require(process(list(panel.values()))==panel,"replay drift")
    for t,r in panel.items():
        require(len(r["history"])==len(starts()[key(t)])+(t.day-11 if t.arm!="frozen" else 0),
                "history leak")
    print("128 initial records and 1,280 disclosures verified")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--prepare",type=Path)
    p.add_argument("--ingest",type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data="".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print(len(schedule()),hashlib.sha256(data).hexdigest())
    if args.ingest:
        write_csv(HERE/"trust-refresh.csv",list(process(raw_rows(args.ingest),True).values()))
    if not args.test and not args.prepare:
        report(process(read("trust-refresh.csv",past.FIELDS)))
