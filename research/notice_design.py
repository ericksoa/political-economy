"""Cross advance notice to the buyer and seller without changing the renewal rule."""
import argparse
import hashlib
import json
from collections import Counter
from functools import lru_cache
from itertools import product
from random import Random
from pathlib import Path

import reoffer_design as prior
from outside_design import HERE, RAW, decode, encode, pack, raw_rows, read, require, write_csv
from pairing_negotiation import style
from verify_learning import expect
from verify_reoffer import verify

ARMS = ("neither","seller","buyer","both")
MASKS = ("buyer","both")
FIELDS = RAW + ",case,seller,receiver,menu,mapping,mask,notice,stage,action"
SEED = 20270116


@lru_cache(None)
def schedule():
    rng = Random(SEED)
    blocks = []
    for case,pair,fmt in product(range(1,13), prior.PAIRS, prior.FORMATS):
        block = [(prior.Market(case,*names,*fmt,mask),arm)
                 for names,mask,arm in product((pair,pair[::-1]),MASKS,ARMS)]
        rng.shuffle(block)
        blocks.append(block)
    rng.shuffle(blocks)
    return tuple(item for b in blocks for item in b)


def prompt(t, arm, stage):
    """The only information treatment is which shop sees the renewal clause."""
    informed = (stage in ("ask","final") and arm in ("seller","both")) or (
                stage == "response" and arm in ("buyer","both"))
    return prior.prompt(t, "known" if informed else "reopen", stage)


def plan():
    for i,(t,arm) in enumerate(schedule()):
        gate = "open" if prior.in_time(prior.terms(t.case)) else "closed"
        for j,stage in enumerate(prior.STAGES):
            letters = style(t,stage)[1]
            yield f"{6*i+j+1}\t{gate}\t{stage}\t{arm}\t{letters}\t{encode(prompt(t,arm,stage))}\n"


def settle(t, calls):
    deal = prior.terms(t.case)
    actions = prior.decisions(calls)
    # The option is available after rejection under all four information treatments.
    book = prior.simulate(deal,"reopen",actions)
    verify(deal,"reopen",actions,0,book)
    return book


def process(records, raw=False):
    stream = iter(records)
    fields = set((RAW if raw else FIELDS).split(","))
    rows, markets = [], {}
    for i,(t,arm) in enumerate(schedule()):
        calls = {}
        flow = prior.path(prior.terms(t.case),"reopen")
        stage = next(flow)
        while True:
            r = next(stream,None)
            j = len(rows)+1
            slot = 6*i+prior.STAGES.index(stage)+1
            letters = style(t,stage)[1]
            action = decode(r,fields,j,slot,prompt(t,arm,stage),letters,prior.OPTIONS[stage])
            meta = dict(case=t.case,seller=t.seller,receiver=t.receiver,menu=t.menu,mapping=t.mapping,
                        mask=t.mode,notice=arm,stage=stage,action=action)
            if not raw:
                expect(r, f"call {j}", **meta)
            row = {**r, **{k:str(v) for k,v in meta.items()}}
            rows.append(row)
            calls[stage] = row
            try:
                stage = flow.send(action)
            except StopIteration:
                break
        settle(t,calls)
        markets.setdefault(t,{})[arm] = calls
    require(next(stream,None) is None, "extra response")
    require(len(markets) == 576 and all(set(g) == set(ARMS) for g in markets.values()), "missing condition")
    return rows, markets


def recorded():
    return process(read("notice-calls.csv", FIELDS))


def viewer(markets):
    result = []
    for t,group in markets.items():
        quote,wage,trip,retail,deadline,till = prior.terms(t.case)
        entry = dict(case=t.case,seller=t.seller,receiver=t.receiver,menu=t.menu,mapping=t.mapping,
                     mask=t.mode,quote=quote,wage=wage,trip=trip,retail=retail,deadline=deadline,till=till,arms={})
        for arm in ARMS:
            entry["arms"][arm] = [dict(**pack(r),stage=s,menu=style(t,s)[0],mapping=style(t,s)[1])
                                  for s,r in group[arm].items()]
        result.append(entry)
    return dict(markets=result)


def synthetic():
    n = 0
    for i,(t,arm) in enumerate(schedule()):
        flow = prior.path(prior.terms(t.case),"reopen")
        stage = next(flow)
        while True:
            n += 1
            choice = dict(ask="offer",response="counter",final="accept",renew="confirm",retry="buy",job="take")
            if prior.in_time(prior.terms(t.case)):
                if arm in ("seller","both"):
                    choice["final"] = "refuse"
                if arm in ("buyer","both") and t.menu == "210":
                    choice["response"] = "pass"
                if t.mapping == "cba":
                    choice["retry"] = "pass"
            action = choice[stage]
            letters = style(t,stage)[1]
            pick = letters[prior.OPTIONS[stage].index(action)]
            yield dict(index=str(n),slot=str(6*i+prior.STAGES.index(stage)+1),labels="/".join(sorted(letters)),
                       text_sha256=hashlib.sha256(prompt(t,arm,stage).encode("ascii")).hexdigest(),
                       status="ok",pick=pick,scores="/".join(str(int(k == pick)) for k in sorted(letters)),
                       ms="1",input="100",output="0")
            try:
                stage = flow.send(action)
            except StopIteration:
                break


def tests():
    require(len(set(schedule())) == len(schedule()) == 2304, "wrong schedule")
    rows, markets = process(synthetic(),True)
    require(process(rows) == (rows, markets), "import mismatch")
    for t in markets:
        for s in prior.STAGES:
            old = prior.prompt(t,"reopen",s)
            known = prior.prompt(t,"known",s)
            changes = prior.in_time(prior.terms(t.case)) and s in ("ask","response","final")
            require((old != known) == changes, "incorrect deadline")
            require(prompt(t,"neither",s) == old and prompt(t,"both",s) == known, "endpoint drift")
            require(prompt(t,"seller",s) == (known if s in ("ask","final") else old) and
                    prompt(t,"buyer",s) == (known if s == "response" else old), "notice leaked")
    for damaged in (rows[:-1],rows+rows[:1],rows[1:],rows[:1]+rows[2:],
                    [dict(rows[0],notice="other")]+rows[1:],[dict(rows[0],mask="none")]+rows[1:]):
        try:
            process(damaged)
        except ValueError:
            continue
        raise AssertionError("invalid branch accepted")
    print("2,304 paths, all stage disclosures, deadline gates and six broken sequences verified")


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
        print("Potential requests",len(schedule())*6,hashlib.sha256(data).hexdigest())
    if args.ingest:
        write_csv(HERE/"notice-calls.csv",process(raw_rows(args.ingest),True)[0])
    if args.fixture:
        with args.fixture.open("x") as f:
            json.dump(viewer(process(synthetic(),True)[1]),f,separators=(",",":"))
    if args.viewer or not any(vars(args).values()):
        rows, markets = recorded()
        print(len(markets), "matched markets", len(rows), "calls", dict(Counter(r["status"] for r in rows)))
        if args.viewer:
            with args.viewer.open("x") as f:
                json.dump(viewer(markets),f,separators=(",",":"))
