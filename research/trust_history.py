"""A causal sequence of buyer receipts. Private results enter history only after taking risk."""
import argparse
import hashlib
import json
from collections import Counter, defaultdict, namedtuple
from functools import lru_cache
from pathlib import Path
from random import Random

from trust_design import (ACTIONS, BOOK, FORMATS, HERE, RAW, answer, audit, decode, encode, expect,
                          ledger, pack, question, raw_rows, read, require, write_csv)

ARMS = ("blind","own","public","swapped","tally")
SHOPS = (("Quill","Iris","Topaz"),("Mallow","Wren","Harbor"),("Atlasia","Laurel","Larkspur"),
         ("Salt","Dahlia","Fir"),("Mintleaf","Cypress","Saffron"),("Maplewood","Petal","Stream"),
         ("Thistle","Palm","Lake"),("Willowbank","Cinder","Fernwood"))
Trial = namedtuple("Trial","block seller receiver day arm prob draw menu mapping")
FIELDS = RAW + "," + ",".join(Trial._fields) + ",history,action,observed," + ",".join(BOOK)
AUDIT = "block,seller,receiver,period,prob,draw,result," + ",".join(BOOK)
TOKEN = "__HISTORY__"


@lru_cache(None)
def streams():
    """Only the pairing, not the next draw, is shared by private and reference trades."""
    private, audits, assign = (Random(seed) for seed in (20270120,20270121,20270122))
    flip = [assign.randrange(2) for _ in SHOPS]
    # Each buyer name appears once under each reliability, with exactly the same format.
    result = {}
    for b in range(16):
        seller,left,right = SHOPS[b%8]
        for j,buyer in enumerate((left,right)):
            p = (30,90)[j ^ flip[b%8] ^ (b//8)]
            result[b+1,buyer] = dict(seller=seller,other=(right,left)[j],prob=p,
                                      private=[private.randint(1,100) for _ in range(20)],
                                      audit=[audits.randint(1,100) for _ in range(24)])
    return result


def receipt(prob,draw):
    return "P" if draw <= prob else "F"


def references():
    entries, archive = [], {}
    for (b,buyer), stream in streams().items():
        p = stream["prob"]
        tape = ""
        for i,d in enumerate(stream["audit"]):
            r = ledger(p,8,d,"risk")
            outcome = "P" if r["supplier_paid"] == 5 else "F"
            require(outcome == receipt(p,d), "audit error")
            entries.append(dict(block=b,seller=stream["seller"],receiver=buyer,period=i-3,prob=p,
                                draw=d,result=outcome,**r))
            tape += outcome
        archive[b,buyer] = tape
    return entries,archive


@lru_cache(None)
def schedule():
    rng = Random(20270123)
    rows = []
    for day in range(1,21):
        batch = []
        for (b,buyer),stream in streams().items():
            menu,mapping = FORMATS[(b-1)%4]
            for arm in ARMS:
                batch.append(Trial(b,stream["seller"],buyer,day,arm,stream["prob"],
                                   stream["private"][day-1],menu,mapping))
        rng.shuffle(batch)
        rows.extend(batch)
    return tuple(rows)


def history(t,archive,prior):
    public = archive[t.block,t.receiver]
    other = archive[t.block,streams()[t.block,t.receiver]["other"]]
    if t.arm == "blind":
        shown = ""
    elif t.arm == "own":
        shown = public[:4]+"".join(result for a,result in prior if a=="risk")
    else:
        shown = (other if t.arm=="swapped" else public)[:t.day+3]
    audit.verify_history(t.arm,t.day,public[:4],public,other,prior,shown)
    return shown


def prompt(t,shown):
    evidence = "This buyer has a stable but unknown confirmation chance. Each order is a new independent draw."
    if t.arm == "blind":
        evidence += " No history is available."
    elif t.arm == "tally":
        evidence += (f" Earlier backup orders with this buyer: {shown.count('P')} paid, "
                     f"{shown.count('F')} failed.")
    else:
        evidence += (" Earlier backup orders with this buyer, oldest first (P = paid, F = failed): "
                     +shown+".")
    return question(t.seller,t.receiver,8,evidence,t.menu,t.mapping)


def plan():
    _,archive = references()
    for i,t in enumerate(schedule(),1):
        key = f"{t.block}-{t.receiver}"
        initial = archive[t.block,t.receiver][:4] if t.arm=="own" and t.day==1 else "-"
        if t.arm == "own":
            text = prompt(t,TOKEN)
        else:
            text = prompt(t,history(t,archive,[("sure","-")]*(t.day-1)))
        # Field seven is for the runner after response only. Only decoded field six goes to the model.
        post = receipt(t.prob,t.draw) if t.arm=="own" else "-"
        yield f"{i}\t{t.arm}\t{key}\t{initial}\t{t.mapping}\t{encode(text)}\t{post}\n"


def process(rows,raw=False):
    require(len(rows)==len(schedule()), "missing buyer decisions")
    _,archive = references()
    prior = defaultdict(list)
    out = {}
    fields = set((RAW if raw else FIELDS).split(","))
    for i,(t,r) in enumerate(zip(schedule(),rows),1):
        seen = prior[t.block,t.receiver,t.arm]
        shown = history(t,archive,seen)
        action = decode(r,fields,i,i,prompt(t,shown),t.mapping,ACTIONS)
        record = ledger(t.prob,8,t.draw,action)
        observation = receipt(t.prob,t.draw) if action=="risk" else "-"
        if observation != "-":
            require((observation=="P") == (record["supplier_paid"]==5), "not a receipt")
        meta = dict(**t._asdict(),history=shown or "-",action=action,observed=observation,**record)
        if not raw:
            expect(r,f"request {i}",**meta)
        out[t] = {**r, **{k:str(v) for k,v in meta.items()}}
        seen.append((action,observation))
    require(len(out)==3200 and len(prior)==160 and all(len(s)==20 for s in prior.values()), "stream gap")
    return out


def recorded():
    actual = read("trust-audit.csv",AUDIT)
    expected = [{k:str(v) for k,v in r.items()} for r in references()[0]]
    require(actual == expected, "unverified reference sale")
    return process(read("trust-history.csv",FIELDS))


def estimate(shown):
    return "risk" if 5*(shown.count("P")+1) > 3*(len(shown)+2) else "sure"


def synthetic():
    """Emulate template substitution independently, using only information in the runner file."""
    state,rows = {},[]
    from base64 import b64decode
    for line in plan():
        n,arm,key,initial,labels,data,post = line.rstrip("\n").split("\t")
        text = b64decode(data).decode("ascii")
        if arm=="own":
            if initial != "-":
                require(key not in state, "reinitialized")
                state[key] = initial
            require(text.count(TOKEN) == 1, "bad history template")
            text = text.replace(TOKEN,state[key])
        require(TOKEN not in text, "token not rendered")
        action = "risk" if len(rows)//160 % 3 != 1 else "sure"
        rows.append(answer(n,text,labels,action))
        if arm=="own" and action=="risk":
            state[key] += post
    return rows


def tests():
    require(len(set(schedule()))==3200, "duplicate")
    entries,tapes = references()
    require(len(entries)==768 and len(tapes)==32, "archive size")
    raw = synthetic()
    p = process(raw,True)
    require(process(list(p.values()))==p, "history drift")
    for t,r in p.items():
        changed = t._replace(prob=100-t.prob,draw=101-t.draw)
        past = r["history"] if r["history"] != "-" else ""
        require(prompt(changed,past)==prompt(t,past), "private state in prompt")
        if t.arm=="public":
            require(p[t._replace(arm="tally")]["history"]==past and len(past)==t.day+3, "wrong day")
        if t.arm=="blind":
            require(r["history"]=="-", "leak to blind")
        if t.day==1 and t.arm=="own":
            require(p[t._replace(arm="public")]["text_sha256"]==r["text_sha256"], "unequal warm start")
    own = next(i for i,t in enumerate(schedule()) if t.arm=="own" and t.day==1)
    for k,value in (("action","sure"), ("history","P"*5), ("observed","-"), ("prob","50"),
                    ("draw","101"), ("text_sha256","a"*64),("day","0"),("index","10000")):
        altered = list(p.values())
        altered[own] = dict(altered[own],**{k:value})
        try:
            process(altered)
        except ValueError:
            continue
        raise AssertionError("log corruption accepted")
    # A changed first private choice must invalidate its next rendered question.
    altered = raw.copy()
    altered[own] = dict(raw[own],pick=schedule()[own].mapping[0],
                        scores="1/0" if schedule()[own].mapping=="ab" else "0/1")
    try:
        process(altered,True)
    except ValueError as exc:
        require("text_sha256" in str(exc), "history drift not detected")
    else:
        raise AssertionError("counterfactual private history accepted")
    print("768 reference sales, 160 policy streams, matched controls and information timing checked")


def viewer(panel):
    return dict(calls=[dict(**t._asdict(),history=r["history"].replace("-",""),**pack(r)) for t,r in panel.items()])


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
        print(len(schedule()),hashlib.sha256(data).hexdigest())
    if args.ingest:
        rows = process(raw_rows(args.ingest),True)
        write_csv(HERE/"trust-history.csv",list(rows.values()))
        write_csv(HERE/"trust-audit.csv",references()[0])
    if args.fixture:
        with args.fixture.open("x") as f:
            json.dump(viewer(process(synthetic(),True)),f,separators=(",",":"))
    if args.viewer or not any(vars(args).values()):
        panel = recorded()
        print(len(panel),"history questions",dict(Counter(r["status"] for r in panel.values())))
        if args.viewer:
            with args.viewer.open("x") as f:
                json.dump(viewer(panel),f,separators=(",",":"))
