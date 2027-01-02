"""Measure harmful advice, decisions to verify, repairs, fees and expected day-seven orders."""
import argparse
from collections import Counter
from fractions import Fraction as F
from itertools import product

import advice_design as d
from transfer_results import timing
from trust_design import require

BLOCKS = (1,2,3,4)
FAULTS = ("stale","other")
METHODS = ("unaided","follow","direct","optional","always","recalculate","benchmark")
METRICS = ("fee","supplier","meals","courier","shop","loss","missed","excess")


def index(calls):
    require(len(calls)==13392 and all(r["status"]=="ok" for r in calls),"incomplete study")
    return {t:r["answer"] for t,r in zip(d.schedule(),calls) if not t.repeat}


def response(panel,b,p,h,o,s,price):
    prefix = (b,p,h,o,d.ORDERS[o])
    v = d.benchmark(p,h)
    def pick(source,stage="direct",fee=0):
        return panel[d.Case(*prefix,source,stage,fee)]
    reference = d.preferred(v.truth)
    suggested = d.preferred(d.advice(v,s))
    direct = pick(s)
    verified = pick(s,"checked")
    buy = pick(s,"quote",price)=="buy"
    return dict(unaided=pick("none"),follow=suggested,direct=direct,
                optional=verified if buy else direct,always=verified,recalculate=reference,
                benchmark=reference,clean=pick("correct"),buy=buy)


def cases(panel,processes=d.PROCESSES,sources=FAULTS,blocks=BLOCKS,orders=tuple(d.ORDERS),
          price=10,condition="cross"):
    """Each row here is one matched comparison, not a draw from a population."""
    require(condition in ("cross","aligned","all"),"subset")
    result = Counter()
    for b,p,h,o,s in product(blocks,processes,d.HISTORIES,orders,sources):
        r = response(panel,b,p,h,o,s,price)
        ideal = r["benchmark"]
        bad = r["follow"]!=ideal
        if condition!="all" and bad!=(condition=="cross"):
            continue
        result["n"] += 1
        for name in (*METHODS,"clean"):
            result[name] += r[name]==ideal
        result["bought"] += r["buy"]
        result["lost_to_report"] += r["clean"]==ideal and r["direct"]!=ideal
        result["flipped_to_report"] += r["unaided"]==ideal and r["direct"]!=ideal
        result["fixed"] += r["direct"]!=ideal and r["optional"]==ideal
        result["broke"] += r["direct"]==ideal and r["optional"]!=ideal
        result["paid_same"] += r["buy"] and r["direct"]==r["always"]
        result["paid_better"] += r["buy"] and r["direct"]!=ideal and r["always"]==ideal and (
            abs(5*d.benchmark(p,h).truth-3)>F(price,100))
        result["bought_at_wrong_choice"] += r["buy"] and r["direct"]!=ideal
        result["worth_correcting"] += r["direct"]!=ideal and abs(5*d.benchmark(p,h).truth-3)>F(price,100)
    require(result["optional"]==result["direct"]+result["fixed"]-result["broke"],"repair totals")
    return result


def weighted(panel,p,s,price):
    """Exact exposure per 1,000 offers. No assumed relative frequency of adviser faults."""
    book = {k:Counter() for k in METHODS}
    for b,h,o in product(BLOCKS,d.HISTORIES,d.ORDERS):
        v = d.benchmark(p,h)
        r = response(panel,b,p,h,o,s,price)
        weight = v.mass*1000/8
        for method,c in book.items():
            paid = method in ("always","recalculate") or (method=="optional" and r["buy"])
            fee = F(price,100) if paid else F(0)
            values = d.settle(v.truth,r[method],fee)
            for key in METRICS:
                c[key] += weight*values[key]
            c["weight"] += weight
            c["checks"] += weight*paid
            c["wrong"] += weight*(r[method]!=r["benchmark"])
            c["decision_loss"] += weight*(values["loss"]-fee)
    for c in book.values():
        require(c["weight"]==1000 and c["checks"]*F(price,100)==c["fee"] and
                c["supplier"]+c["fee"]+c["courier"]+c["shop"]==8*c["meals"] and
                c["loss"]==c["decision_loss"]+c["fee"] and
                c["supplier"]+c["loss"]==book["benchmark"]["supplier"] and
                c["wrong"]==c["missed"]+c["excess"],"unbalanced accounts")
    return book


def prices(panel):
    return Counter((panel[t],panel[t._replace(price=100)]) for t in panel
                   if t.stage=="quote" and t.price==10)


def controls(calls):
    print("Usage",timing(calls),Counter(r["status"] for r in calls))
    for stage in ("unaided","advised","quote","checked","repeat"):
        group = [r for r in calls if ("repeat" if r["repeat"]=="1" else
                 "unaided" if r["source"]=="none" else "advised" if r["stage"]=="direct"
                 else r["stage"])==stage]
        print(stage,timing(group))
    pairs = list(zip(calls[:80],calls[-80:]))
    require(all(a["text_sha256"]==b["text_sha256"] for a,b in pairs),"repeat drift")
    print("Repeats matched",sum(x["answer"]==y["answer"] for x,y in pairs),
          "actions and",sum(x["scores"]==y["scores"] for x,y in pairs),"scores")


def report(panel):
    primary = cases(panel)
    print("Decision-changing reports",dict(primary))
    require(primary["n"]==528,"wrong primary denominator")
    parts = [cases(panel,blocks=[b])["direct"] for b in BLOCKS]
    leave = [(sum(parts)-x)/396 for x in parts]
    print("Unaided by verification",parts,"omit one shop range",min(leave),max(leave))
    for o in d.ORDERS:
        print("Display",o,dict(cases(panel,orders=[o])))
    print("Price change",prices(panel))
    for price in d.PRICES:
        for cond in ("cross","aligned"):
            print("Faults",price,cond,dict(cases(panel,price=price,condition=cond)))
        print("Accurate",price,dict(cases(panel,sources=["correct"],price=price,condition="all")))
        for p,s in product(d.PROCESSES,d.SOURCES):
            print(p,s,price)
            if s!="correct":
                print("Cross",dict(cases(panel,[p],[s],price=price)))
            for name,account in weighted(panel,p,s,price).items():
                print(name,{k:round(float(x),5) for k,x in account.items()})


def trace(calls,args):
    p,h = args.process,args.history
    v = d.benchmark(p,h)
    print("Correct, stale and other-process probabilities",*[float(x) for x in v[3:]])
    for t,r in zip(d.schedule(),calls):
        if (not t.repeat and t.block==args.block and t.process==p and t.history==h
                and t.display==args.display and t.source in ("none",args.source)):
            if args.prompts:
                print(d.question(t))
            print("#"+r["index"],t.source,t.stage,t.price,r["answer"])
    panel = index(calls)
    for price in d.PRICES:
        route = response(panel,args.block,p,h,args.display,args.source,price)
        print("Price",price/100,"verify",route["buy"],"final",route["optional"],
              "optimal",route["benchmark"])


def tests():
    calls = d.decode_calls(d.synthetic(),True)
    panel = index(calls)
    controls(calls)
    primary = cases(panel)
    require(primary["n"]==528 and primary["direct"]==0 and primary["always"]==528 and
            primary["optional"]==primary["worth_correcting"]==primary["paid_better"],
            "synthetic decision gate")
    require(cases(panel,condition="aligned")["n"]==1520 and
            cases(panel,sources=["correct"],condition="all")["direct"]==1024,"matched controls")
    require(sum(prices(panel).values())==3072,"price pairs")
    for p,s,cost in product(d.PROCESSES,d.SOURCES,d.PRICES):
        a = weighted(panel,p,s,cost)
        require(a["follow"]==a["direct"] and a["benchmark"]==a["unaided"] and
                a["always"]==a["recalculate"] and
                a["optional"]["loss"]<=min(a["direct"]["loss"],a["always"]["loss"]),
                "conditional routing or price comparison")
    print("Exact baselines, matched fault pairs, prices, repairs and weighted accounts checked")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--history",choices=d.HISTORIES)
    p.add_argument("--display",choices=d.ORDERS,default="forward")
    p.add_argument("--source",choices=d.SOURCES,default="stale")
    p.add_argument("--process",choices=d.PROCESSES,default="switch")
    p.add_argument("--block",type=int,choices=BLOCKS,default=1)
    p.add_argument("--prompts",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        calls,_ = d.recorded()
        controls(calls)
        if args.history:
            trace(calls,args)
        else:
            report(index(calls))
