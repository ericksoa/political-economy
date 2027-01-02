"""Verification demand, matched reversals and fee-inclusive outcomes on the balanced panel."""
import argparse
from collections import Counter
from fractions import Fraction as F
from itertools import product

import verifyprice_design as d
from transfer_results import timing
from trust_design import require

BLOCKS = tuple(range(1,9))
FORMATS = tuple(product(d.UNITS,d.SCALES,d.FRAMES))
PRIMARY = ("credits",1,"fee")


def panel(calls):
    require(len(calls)==14416 and all(r["status"]=="ok" for r in calls),"incomplete study")
    return {t:r["answer"] for t,r in zip(d.schedule(),calls) if not t.repeat}


def curves(g,fmt=PRIMARY,blocks=BLOCKS,subset="all"):
    unit,scale,frame = fmt
    result = {}
    for c in d.contexts():
        if c.unit!=unit or c.scale!=scale or c.block not in blocks:
            continue
        if subset!="all" and (c.source=="correct")!=(subset=="correct"):
            continue
        result[c] = tuple(int(g[d.Case(*c,"quote",frame,k)]=="buy") for k in d.PRICES)
    require(len(result)==len(blocks)*(32 if subset=="all" else 16),"missing price curves")
    return result


def paired(a,b):
    require(len(a)==len(b) and len(a)>0,"incomplete pairs")
    return dict(n=len(a),low=sum(a),high=sum(b),start=sum(x<y for x,y in zip(a,b)),
                stop=sum(x>y for x,y in zip(a,b)),net=sum(b)-sum(a))


def demand(rows):
    seq = list(rows.values())
    columns = list(zip(*seq))
    pair = paired(columns[1],columns[3])
    return dict(**pair,counts=list(map(sum,columns)),
                steps=[paired(x,y) for x,y in zip(columns,columns[1:])],
                ever_rise=sum(any(x<y for x,y in zip(s,s[1:])) for s in seq),
                constant=sum(len(set(s))==1 for s in seq))


def effects(rows):
    result = demand(rows)
    blocks = [sum(v[3]-v[1] for c,v in rows.items() if c.block==b) for b in BLOCKS]
    require(sum(blocks)==result["net"] and result["n"]==256,"matched block drift")
    omitted = [(sum(blocks)-x)*100/224 for x in blocks]
    return dict(points=sum(blocks)*100/256,blocks=blocks,omit=(min(omitted),max(omitted)))


def perturb(g,field):
    """Pair every price question with one change, all other fields held fixed."""
    a,b = {"unit":d.UNITS,"scale":d.SCALES,"frame":d.FRAMES,"display":d.DISPLAYS,
           "menu":d.MENUS,"mapping":d.MAPPINGS}[field]
    x,y = [],[]
    for t,v in g.items():
        if t.stage=="quote" and getattr(t,field)==a:
            x.append(int(v=="buy"))
            y.append(int(g[t._replace(**{field:b})]=="buy"))
    require(len(x)==6144,"unbalanced perturbation")
    return paired(x,y)


def outcomes(g,rows,fmt,price):
    """Score in base credits. A free check still uses the checked contract."""
    unit,scale,frame = fmt
    totals = Counter()
    for r in rows:
        if (r["unit"],int(r["scale"]),r["frame"],int(r["price"]))!=(*fmt,price):
            continue
        c = d.Context(int(r["block"]),r["process"],r["history"],r["display"],r["source"],
                      r["menu"],r["mapping"],unit,scale)
        truth = d.benchmarks()[c.block,c.process].truth
        baseline = d.settle(truth,g[d.Case(*c,"direct","-",0)],F(0))
        checked = d.settle(truth,g[d.Case(*c,"checked","-",0)],F(0))
        buy = r["decision"]=="buy"
        totals["n"] += 1
        totals["buy"] += buy
        totals["corrected"] += buy and checked["loss"]<baseline["loss"]
        totals["broken"] += buy and checked["loss"]>baseline["loss"]
        totals["worth"] += buy and F(r["loss"])<baseline["loss"]
        totals["wrong"] += int(r["missed"])+int(r["excess"])
        totals["initial_wrong"] += baseline["loss"]>0
        totals["direct"] += baseline["supplier"]
        totals["direct_meals"] += baseline["meals"]
        totals["always"] += checked["supplier"]-F(price,100)
        totals["best"] += d.best(truth)
        for field in ("supplier","fee","loss","meals","courier","shop","missed","excess"):
            totals[field] += F(r[field])
    require(totals["n"]==256 and totals["fee"]==totals["buy"]*F(price,100) and
            totals["initial_wrong"]-totals["corrected"]+totals["broken"]==totals["wrong"] and
            totals["loss"]==totals["best"]-totals["supplier"] and
            totals["supplier"]+totals["fee"]+totals["courier"]+totals["shop"]==8*totals["meals"],
            "unreconciled price condition")
    totals["gain"] = totals["supplier"]-totals["direct"]
    totals["meal_change"] = totals["meals"]-totals["direct_meals"]
    return dict(totals)


def controls(calls):
    print("Usage",timing(calls),Counter(r["status"] for r in calls))
    for name in ("direct","checked","fee","net","repeat"):
        group = [r for r in calls if ("repeat" if r["repeat"]=="1" else
                 r["frame"] if r["stage"]=="quote" else r["stage"])==name]
        print(name,timing(group))
    pairs = list(zip(calls[:80],calls[-80:]))
    require(all(a["text_sha256"]==b["text_sha256"] for a,b in pairs),"repeat drift")
    print("Exact repeats",sum(a["answer"]==b["answer"] for a,b in pairs),
          "choices and",sum(a["scores"]==b["scores"] for a,b in pairs),"score vectors")


def report(calls,rows):
    controls(calls)
    g = panel(calls)
    for field in ("unit","scale","frame","menu","mapping","display"):
        print("Perturb",field,perturb(g,field))
    for fmt in FORMATS:
        group = curves(g,fmt)
        print("Display",fmt,effects(group),demand(group))
        for subset in ("correct","faulty"):
            sub = demand(curves(g,fmt,subset=subset))
            print(subset,sub["counts"],"starts",sub["start"],"stops",sub["stop"])
        for k in d.PRICES:
            o = outcomes(g,rows,fmt,k)
            print("Price",k,{a:round(float(x),5) if isinstance(x,F) else x for a,x in o.items()})


def trace(calls,rows,args):
    for r in rows:
        if int(r["block"])!=args.block or r["process"]!=args.process or r["display"]!=args.display:
            continue
        if (r["source"]=="correct")!=args.correct or r["mapping"]!=args.mapping or r["menu"]!=args.menu:
            continue
        if (r["unit"],int(r["scale"]),r["frame"])!=(args.unit,args.scale,args.frame):
            continue
        call = calls[int(r["quote_id"])-1]
        t = d.schedule()[int(call["index"])-1]
        if args.prompts:
            print(d.question(t))
        print(f"#{call['index']} {r['history']} {r['source']} fee {d.money(t,F(t.price,100))} {t.unit} "
              f"{r['decision']} -> {r['action']} expected net {float(F(r['supplier'])):.5f} base credits")


def tests():
    calls = d.decode_calls(d.synthetic(),True)
    g,rows = panel(calls),d.policies(calls)
    for fmt in FORMATS:
        observed = curves(g,fmt)
        s = demand(observed)
        require(s["counts"]==[128,120,72,8,0,0] and s["ever_rise"]==0,"cost gate")
        require(effects(observed)["points"]==-43.75,"price contrast")
        for k in d.PRICES:
            v = outcomes(g,rows,fmt,k)
            require(v["gain"]>=0 and v["corrected"]==v["worth"]==v["buy"],"recovery")
    for name in ("frame","menu","mapping","unit","display","scale"):
        require(perturb(g,name)["start"]==perturb(g,name)["stop"]==0,"presentation leak")
    require(paired([0,1,0,0],[1,0,1,0])==dict(n=4,low=1,high=2,start=2,stop=1,net=1),"direction")
    print("Matched units, price steps, display/label controls, fees, repairs and expected accounts verified")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--block",type=int,choices=BLOCKS)
    p.add_argument("--process",choices=d.PROCESSES,default="fixed")
    p.add_argument("--display",choices=d.DISPLAYS,default="forward")
    p.add_argument("--correct",action="store_true")
    p.add_argument("--frame",choices=d.FRAMES,default="fee")
    p.add_argument("--unit",choices=d.UNITS,default="credits")
    p.add_argument("--scale",type=int,choices=d.SCALES,default=1)
    p.add_argument("--menu",choices=d.MENUS,default="01")
    p.add_argument("--mapping",choices=d.MAPPINGS,default="ab")
    p.add_argument("--prompts",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        calls,rows = d.recorded()
        if args.block:
            trace(calls,rows,args)
        else:
            report(calls,rows)
