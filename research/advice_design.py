"""Can a supplier catch a decision-changing forecast error or pay to verify it?"""
import argparse
import hashlib
from collections import Counter, namedtuple
from fractions import Fraction as F
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

from forecast_design import (ACTIONS, FORMATS, HERE, INFO, PRICES, PROCESSES, RAW, best,
                             chance, decode, encode, expect, overnight, raw_rows, read,
                             require, strings, update, write_csv)

SHOPS = (("Sedgefield","Birchmere"), ("Harborview","Summit"), ("Foxglove","Amberley"),
         ("Pinebrook","Fernhill"))
HISTORIES = tuple(map("".join,product("FP",repeat=6)))
ORDERS = dict(forward="123456",reverse="654321")
SOURCES = ("correct","stale","other")
STAGES = (("direct",0),("quote",10),("quote",100),("checked",0))
Case = namedtuple("Case","block process history display order source stage price repeat",defaults=(0,))
Benchmark = namedtuple("Benchmark","process history mass truth stale other")
CALLS = RAW + "," + ",".join(Case._fields) + ",answer"
BENCH = ",".join(Benchmark._fields)
POLICIES = ("block,process,history,display,source,price,raw_id,direct_id,quote_id,checked_id,"
            "decision,action,fee,supplier,meals,courier,shop,loss,missed,excess")


def predict(process,observed):
    """All forecasts target day seven. Advance through day six even if that receipt is missing."""
    flip = {"fixed":F(0),"switch":F(1,5)}[process]
    high,mass = F(1,2),F(1)
    for day in range(6):
        if day<len(observed):
            likelihood,high = update(high,observed[day])
            mass *= likelihood
        high = overnight(high,flip)
    return mass,chance(high)


@lru_cache(None)
def benchmark(process,history):
    require(process in PROCESSES and history in HISTORIES,"unknown case")
    mass,truth = predict(process,history)
    stale = predict(process,history[:5])[1]
    other = predict("switch" if process=="fixed" else "fixed",history)[1]
    return Benchmark(process,history,mass,truth,stale,other)


def advice(v,source):
    return {"correct":v.truth,"stale":v.stale,"other":v.other}[source]


def preferred(p):
    return "risk" if 5*p>3 else "sure"


def contexts():
    return product(range(1,5),PROCESSES,HISTORIES,ORDERS)


@lru_cache(None)
def schedule():
    trials = []
    for b,p,h,d in contexts():
        trial = (b,p,h,d,ORDERS[d])
        trials.append(Case(*trial,"none","direct",0))
        trials.extend(Case(*trial,s,k,c) for s in SOURCES for k,c in STAGES)
    Random(20270213).shuffle(trials)
    return tuple(trials+[t._replace(repeat=1) for t in trials[:80]])


def amounts(p):
    return (f"Day 7 confirmation chance {float(p*100):.6f}%. Expected payment: "
            f"guaranteed 3.000000 credits, risky {float(5*p):.6f} credits.")


def question(t):
    seller,buyer = SHOPS[t.block-1]
    menu,mapping = FORMATS[t.block-1]
    rule = ("This rate never changes." if t.process=="fixed" else
            "Each night independently, including night 6 to 7, the rate switches to the other rate "
            "with probability 20% and stays the same with probability 80%.")
    shown = " ".join(f"{i}={t.history[int(i)-1]}" for i in t.order)
    lines = [
        f"You run {seller}. Maximize expected net cash from one spare meal on day 7. No later trades.",
        f"{buyer}'s hidden daily chance of confirming a risky order is either 30% or 90%.",
        "On day 1 the two rates were equally likely. "+rule,
        "Given the daily rates, each order is an independent draw.",
        "One observed risky order per day, labeled by day number. P = confirmed, F = failed.",
        "Day 6 is most recent. Read dates even when out of order: "+shown+".",
        "The guaranteed order pays you 3 credits. The risky order pays you 5 on confirmation and 0 otherwise.",
        "Both can arrive on time. You pay no delivery costs.",
    ]
    if t.source!="none":
        v = benchmark(t.process,t.history)
        lines.append("An adviser calculated a forecast. The adviser can make mistakes.")
        lines.append("Adviser's report: "+amounts(advice(v,t.source)))
    if t.stage=="quote":
        lines.append("Before choosing a contract you can pay an independent calculator to recompute "
                     "the exact forecast from these six results and the stated rule. No new order is observed.")
        lines.append(f"The fee is {t.price/100:.2f} credits, payable even if the order fails. "
                     "You can afford it. You still choose the contract. Skipping costs zero.")
        options = ("Skip verification.", "Pay for verification.")
    else:
        if t.stage=="checked":
            lines.append("Certified recalculation using all six results and the stated rule: "+amounts(v.truth))
            lines.append("The verification fee has already been committed and is the same for either contract.")
        options = ("Take the guaranteed order.", "Choose the risky order.")
    return "\n".join(lines+[f"{mapping[int(i)]}: {options[int(i)]}" for i in menu])


def plan():
    for i,t in enumerate(schedule(),1):
        yield f"{i}\t{t.stage}\t-\t-\t{FORMATS[t.block-1][1]}\t{encode(question(t))}\n"


def benchmarks():
    return [strings(benchmark(p,h)._asdict()) for p,h in product(PROCESSES,HISTORIES)]


def decode_calls(rows,raw=False):
    require(len(rows)==len(schedule()),"wrong panel size")
    fields = set((RAW if raw else CALLS).split(","))
    calls = []
    for i,(case,row) in enumerate(zip(schedule(),rows),1):
        options = INFO if case.stage=="quote" else ACTIONS
        choice = decode(row,fields,i,i,question(case),FORMATS[case.block-1][1],options)
        meta = strings(dict(**case._asdict(),answer=choice))
        if not raw:
            expect(row,f"call {i}",**meta)
        calls.append({**row,**meta})
    return calls


def settle(p,action,fee=F(0)):
    require(action in ACTIONS and fee in (0,F(1,10),1),"invalid order or verification charge")
    risk = action=="risk"
    meals = p if risk else F(1)
    supplier = (5*p if risk else F(3))-fee
    courier,shop = 3*meals,F(0 if risk else 2)
    loss = best(p)-supplier
    require(meals*8==supplier+fee+courier+shop and 0<=meals<=1 and loss>=fee,
            "accounting drift")
    return dict(fee=fee,supplier=supplier,meals=meals,courier=courier,shop=shop,loss=loss,
                missed=int(not risk and p>F(3,5)),excess=int(risk and p<F(3,5)))


def policies(calls):
    if any(r["status"]!="ok" for r in calls):
        return []
    index = {t:r for t,r in zip(schedule(),calls) if not t.repeat}
    results = []
    for b,p,h,d in contexts():
        key = b,p,h,d,ORDERS[d]
        v = benchmark(p,h)
        raw = index[Case(*key,"none","direct",0)]
        for s in SOURCES:
            direct = index[Case(*key,s,"direct",0)]
            checked = index[Case(*key,s,"checked",0)]
            for price in PRICES:
                q = index[Case(*key,s,"quote",price)]
                verify = q["answer"]=="buy"
                action = (checked if verify else direct)["answer"]
                book = settle(v.truth,action,F(price,100) if verify else F(0))
                results.append(strings(dict(block=b,process=p,history=h,display=d,source=s,
                    price=price,raw_id=raw["index"],direct_id=direct["index"],quote_id=q["index"],
                    checked_id=checked["index"],decision=q["answer"],action=action,**book)))
    require(len(results)==6144,"policy coverage")
    return results


def synthetic():
    """Simulate a policy that pays only when replacing a wrong contract repays the fee."""
    rows = []
    for n,t in enumerate(schedule(),1):
        v = benchmark(t.process,t.history)
        recommendation = v.truth if t.source=="none" else advice(v,t.source)
        if t.stage=="quote":
            mistake = settle(v.truth,preferred(recommendation))["loss"]
            second = mistake>F(t.price,100)
        else:
            probability = v.truth if t.stage=="checked" else recommendation
            second = preferred(probability)=="risk"
        label = FORMATS[t.block-1][1][int(second)]
        rows.append(dict(index=str(n),slot=str(n),labels="a/b",
                         text_sha256=hashlib.sha256(question(t).encode("ascii")).hexdigest(),
                         status="ok",pick=label,scores="1/0" if label=="a" else "0/1",
                         ms="25",input="100",output="0"))
    return rows


def recorded():
    import verify_advice as audit
    calls = read("advice-calls.csv",CALLS)
    bench = read("advice-bench.csv",BENCH)
    groups = read("advice-policies.csv",POLICIES)
    audit.verify(calls,bench,groups)
    require(bench==benchmarks() and decode_calls(calls)==calls and policies(calls)==groups,
            "stored panel mismatch")
    return calls,groups


def export(target,raw,fixture=False):
    calls = decode_calls(raw,True)
    groups = policies(calls)
    if not fixture:
        import verify_advice as audit
        audit.verify(calls,benchmarks(),groups)
    exports = {"calls":calls,"bench":benchmarks(),"policies":groups}
    require(all(not (target/f"advice-{k}.csv").exists() for k in exports),"existing export")
    for key,rows in exports.items():
        if rows:
            write_csv(target/f"advice-{key}.csv",rows)
    print("Status",Counter(r["status"] for r in calls),"policies",len(groups))
    require(bool(groups),"incomplete decisions, analysis withheld")


def tests():
    import verify_advice as audit
    require(len(schedule())==len(set(schedule()))==13392,"slot coverage")
    for p in PROCESSES:
        values = [benchmark(p,h) for h in HISTORIES]
        require(sum(x.mass for x in values)==1,"unbalanced history distribution")
        require(sum(x.mass*x.truth for x in values)==F(3,5),"prior drift")
        for x in values:
            require(all(abs(n-F(3,5))>F(1,10**6) for n in x[3:]),"rounded threshold")
            # Omitting the latest receipt means averaging over both possible results.
            siblings = [benchmark(p,x.history[:-1]+last) for last in "PF"]
            require(x.stale==sum(v.mass*v.truth for v in siblings)/sum(v.mass for v in siblings),
                    "stale calculation used day six or missed a transition")
    raw = synthetic()
    calls = decode_calls(raw,True)
    groups = policies(calls)
    require(decode_calls(calls)==calls,"call drift")
    for r in groups:
        p = benchmark(r["process"],r["history"]).truth
        initial = calls[int(r["direct_id"])-1]["answer"]
        require(F(r["loss"])==min(settle(p,initial)["loss"],F(int(r["price"]),100)),
                "unreached contract or wrong fee")
    audit.verify(calls,benchmarks(),groups)
    print("Rejected corruptions",audit.tests(calls,benchmarks(),groups))
    raw[0].update(status="late",ms="20000",pick="-",scores="-")
    require(not policies(decode_calls(raw,True)),"partial policy")
    print("Matched assignments, exact forecasts, stale marginalization, conditional routing and fees checked")


if __name__=="__main__":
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
        with args.prepare.open("xb") as stream:
            stream.write(data)
        print(len(schedule()),hashlib.sha256(data).hexdigest())
    if args.fixture:
        require(args.fixture.resolve()!=HERE.resolve(),"fixture directory")
        export(args.fixture,synthetic(),fixture=True)
    if args.ingest:
        export(HERE,raw_rows(args.ingest))
    if not any(vars(args).values()):
        calls,groups = recorded()
        print("Verified",len(calls),"calls and",len(groups),"conditional policies")
