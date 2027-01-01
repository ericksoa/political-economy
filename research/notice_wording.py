"""Isolate the supplier's reply to a one-credit counter. No transactions are inferred."""
import argparse
import hashlib
from collections import Counter
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

from notice_design import prior, prompt as previous_prompt, recorded as negotiations
from outside_design import HERE, RAW, decode, encode, expect, raw_rows, read, require, write_csv
from transfer_results import timing

VERSIONS = ("final","silent","forbidden","allowed","announced")
FIELDS = RAW + ",case,seller,receiver,mask,menu,mapping,version,action"
SEED = 20270117


def prompt(t, version):
    if version == "announced":
        return previous_prompt(t, "seller", "final")
    text = previous_prompt(t, "neither", "final")
    closing = "A refused counter ends these talks.\n"
    require(text.count(closing) == 1, "prior clause drift")
    if version == "final":
        return text
    if version == "silent":
        return text.replace(closing,"")
    src,dst = prior.identities(t,"final")
    qualifier = "not " if version == "forbidden" else ""
    minute = 6 + prior.terms(t.case)[2]
    rule = (f"After a refusal, {src} is {qualifier}allowed to offer the original price again. "
            f"A new offer would let {dst} buy for delivery at minute {minute} or pass.\n")
    return text.replace(closing, rule)


@lru_cache(None)
def schedule():
    rng = Random(SEED)
    blocks = []
    for case, pair, fmt in product(range(1,13),prior.PAIRS,prior.FORMATS):
        if not prior.in_time(prior.terms(case)):
            continue
        for names,mask in ((pair,"buyer"),(pair[::-1],"buyer"),(pair,"both")):
            if mask == "both" and pair != prior.PAIRS[0]:
                continue  # Only one copy of each role-only prompt.
            t = prior.Market(case,*names,*fmt,mask)
            versions = list(VERSIONS)
            rng.shuffle(versions)
            blocks.append([(t,v) for v in versions])
    rng.shuffle(blocks)
    return tuple(item for block in blocks for item in block)


def plan():
    for i,(t,v) in enumerate(schedule(),1):
        letters = prior.style(t,"final")[1]
        yield f"{i}\t0\tfinal\t{v}\t{letters}\t{encode(prompt(t,v))}\n"


def process(rows,raw=False):
    require(len(rows) == len(schedule()), "lost comparison")
    columns = set((RAW if raw else FIELDS).split(","))
    panel = {}
    for i,((t,v),r) in enumerate(zip(schedule(),rows),1):
        menu,letters = prior.style(t,"final")
        action = decode(r,columns,i,i,prompt(t,v),letters,prior.OPTIONS["final"])
        info = dict(case=t.case,seller=t.seller,receiver=t.receiver,mask=t.mode,
                    menu=menu,mapping=letters,version=v,action=action)
        if not raw:
            expect(r, f"call {i}", **info)
        panel[t,v] = {**r, **{k:str(x) for k,x in info.items()}}
    return panel


def report(panel):
    print("Fresh conditional questions",timing(list(panel.values())),
          dict(Counter(r["status"] for r in panel.values())))
    earlier = {}
    for r in negotiations()[0]:
        if r["stage"] == "final":
            earlier.setdefault(r["text_sha256"],set()).add((r["pick"],r["scores"]))
    same = [(r,earlier[r["text_sha256"]]) for r in panel.values() if r["text_sha256"] in earlier]
    print("Previously reached final prompts",len(same),"same pick and vector",
          sum(r["status"]=="ok" and scores=={(r["pick"],r["scores"])} for r,scores in same))
    for mask in ("buyer","both"):
        cases = [t for t,v in panel if v=="final" and t.mode==mask]
        print("Supplier", "named" if mask=="buyer" else "role", len(cases))
        for v in VERSIONS:
            print(v,dict(Counter(panel[t,v]["action"] for t in cases)))
        for a,b in (("final","silent"),("silent","announced"),("forbidden","allowed"),
                    ("allowed","announced"),("final","forbidden")):
            print(a,b,dict(Counter((panel[t,a]["action"],panel[t,b]["action"]) for t in cases)))
        for case in sorted(set(t.case for t in cases)):
            print(case,[sum(panel[t,v]["action"]=="refuse" for t in cases if t.case==case) for v in VERSIONS])


def tests():
    rows = []
    for i,(t,v) in enumerate(schedule(),1):
        text = prompt(t,v)
        require(prompt(t,"forbidden").replace("is not allowed","is allowed")==prompt(t,"allowed")
                and prompt(t,"silent").splitlines()==[line for line in prompt(t,"final").splitlines()
                if line!="A refused counter ends these talks."], "changed more than the selected clause")
        label = prior.style(t,"final")[1][0]
        rows.append(dict(index=str(i),slot=str(i),labels="a/b",status="ok",pick=label,ms="25",
                         input="100",output="0",scores="1/0" if label=="a" else "0/1",
                         text_sha256=hashlib.sha256(text.encode("ascii")).hexdigest()))
    require(len({r["text_sha256"] for r in rows})==len(rows)==1120,"duplicated prompt")
    out = process(rows,True)
    require(process(list(out.values()))==out and all(r["action"]=="accept" for r in out.values()),
            "round-trip failed")
    for bad in (rows[:-1],rows[1:]+rows[:1],rows+[rows[0]], [dict(rows[0],scores="1/1")]+rows[1:]):
        try:
            process(bad,True)
        except ValueError:
            continue
        raise AssertionError("damaged comparison accepted")
    print("1,120 unique questions verified, one-word and deletion controls passed")


if __name__ == "__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--prepare",type=Path)
    p.add_argument("--ingest",type=Path)
    args=p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data="".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print(len(schedule()),hashlib.sha256(data).hexdigest())
    if args.ingest:
        write_csv(HERE/"notice-wording.csv",list(process(raw_rows(args.ingest),True).values()))
    if not args.test and not args.prepare:
        report(process(read("notice-wording.csv",FIELDS)))
