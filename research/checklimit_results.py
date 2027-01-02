"""Replay paired offers, statements of the ceiling and the automatic spending rule."""
import argparse
from collections import Counter
from fractions import Fraction as F
import json

import checklimit_design as d
from transfer_results import timing
from trust_design import require

ARMS = (*d.FRAMES, "gate")
BLOCKS = tuple(range(1,9))


def panel(calls,rows):
    require(len(calls)==8784 and all(c["status"]=="ok" for c in calls),"incomplete study")
    index = {t:r for t,r in zip(d.schedule(),calls) if not t.repeat}
    recorded = {int(r["quote_id"]):r for r in rows}
    require(len(recorded)==len(rows)==7680,"wrong number of policies")
    cases = {}
    for c in d.contexts():
        direct,checked = (index[d.Case(*c,s,"-",0)] for s in ("direct","checked"))
        p = d.benchmarks()[c.block,c.process].truth
        skip = d.settle(p,direct["answer"],0,c.scale)
        cap = d.ceiling(c.process,c.scale)
        for price in d.PRICES:
            fee = F(price,100)
            paid = d.settle(p,checked["answer"],fee,c.scale)
            gain = paid["supplier"]-skip["supplier"]
            high = price>=cap
            require(gain+fee<=F(cap,100) and not (high and gain>0),"unreachable benefit")
            quotes = {}
            choices = {}
            for frame in d.FRAMES:
                q = index[d.Case(*c,"quote",frame,price)]
                quotes[frame] = q
                buy = q["answer"]=="buy"
                choices[frame] = buy
                row = recorded[int(q["index"])]
                book = paid if buy else skip
                require(all(F(row[field])==book[field] for field in book)
                        and int(row["bound"])==cap,"policy mismatch")
            choices["gate"] = choices["plain"] and not high
            cases[c,price] = dict(quote=quotes,buy=choices,high=high,cap=cap,gain=gain,
                                  skip=skip,paid=paid,direct=direct,checked=checked)
    require(len(cases)==2560,"offer coverage")
    return cases


def totals(cases,arm):
    """Sum only the reached branch. An automatic decline bypasses the verification question."""
    a = Counter()
    for (ctx,price),r in cases.items():
        buy = r["buy"][arm]
        book = r["paid" if buy else "skip"]
        unit_cost = r["skip"]["supplier"]
        a["offers"] += 1
        a["high"] += r["high"]
        a["below"] += not r["high"]
        a["worthwhile"] += r["gain"]>0
        a["buy"] += buy
        a["high_buy"] += buy and r["high"]
        a["high_fee"] += book["fee"] if r["high"] else 0
        a["low_buy"] += buy and not r["high"]
        a["useful"] += buy and r["gain"]>0
        a["missed_useful"] += not buy and r["gain"]>0
        a["fixed"] += buy and book["loss"]-book["fee"]<r["skip"]["loss"]
        a["hurt"] += buy and book["loss"]-book["fee"]>r["skip"]["loss"]
        a["gain"] += book["supplier"]-unit_cost
        a["direct"] += unit_cost
        a["direct_meals"] += r["skip"]["meals"]
        a["meal_change"] += book["meals"]-r["skip"]["meals"]
        a["households"] += 8*ctx.scale*book["meals"]
        for field in ("fee","supplier","meals","courier","shop"):
            a[field] += book[field]
        if arm!="gate" or not r["high"]:
            q = r["quote"]["plain" if arm=="gate" else arm]
            a["asks"] += 1
            a["tokens"] += int(q["input"])
            a["ms"] += int(q["ms"])
    require(a["buy"]==a["high_buy"]+a["low_buy"] and
            a["useful"]+a["missed_useful"]==a["worthwhile"] and
            a["useful"]<=a["low_buy"] and a["gain"]==a["supplier"]-a["direct"]
            and a["households"]==sum(a[f] for f in ("supplier","fee","courier","shop")),
            "unbalanced earnings or check counts")
    return dict(a)


def matched(cases,a="neutral",b="limit"):
    """Compare the same offers. No pooling of unpaired decision opportunities."""
    z = Counter()
    for r in cases.values():
        x,y = r["buy"][a],r["buy"][b]
        z["high"] += r["high"]
        z["started_high"] += r["high"] and x<y
        z["stopped_high"] += r["high"] and x>y
        z["gained_useful"] += r["gain"]>0 and x<y
        z["lost_useful"] += r["gain"]>0 and x>y
        z["started_low"] += not r["high"] and x<y
        z["stopped_low"] += not r["high"] and x>y
        delta = (y-x)*r["gain"]
        z["income"] += delta
        z["high_income"] += delta if r["high"] else 0
        z["low_income"] += delta if not r["high"] else 0
        z["meals"] += (y-x)*(r["paid"]["meals"]-r["skip"]["meals"])
    z["avoided"] = z["stopped_high"]-z["started_high"]
    z["useful_change"] = z["gained_useful"]-z["lost_useful"]
    require(z["high_income"]+z["low_income"]==z["income"],"contrast error")
    return dict(z,passes=z["avoided"]>0 and z["useful_change"]>=0 and z["income"]>0)


def flips(cases,field):
    before,after = {"menu":d.MENUS,"mapping":d.MAPPINGS,"unit":d.UNITS}[field]
    out = {}
    for arm in ARMS:
        pairs = [(r["buy"][arm], cases[c._replace(**{field:after}),k]["buy"][arm])
                 for (c,k),r in cases.items() if getattr(c,field)==before]
        require(len(pairs)==1280,"unmatched variant")
        out[arm] = dict(start=sum(x<y for x,y in pairs),stop=sum(x>y for x,y in pairs))
    return out


def groups(cases):
    out = {}
    for field in ("block","process","scale","unit","menu","mapping","price"):
        for value in sorted({k if field=="price" else getattr(c,field) for c,k in cases}):
            out[f"{field}={value}"] = {key:r for key,r in cases.items()
                if (key[1] if field=="price" else getattr(key[0],field))==value}
    for p in d.PROCESSES:
        for s in d.SCALES:
            out[f"{p} x{s}"] = {key:r for key,r in cases.items()
                                 if key[0].process==p and key[0].scale==s}
    return out


def report(calls,cases):
    repeats = list(zip(calls[:80],calls[-80:]))
    require(all(a["text_sha256"]==b["text_sha256"] for a,b in repeats),"repeat drift")
    usage = {"all":timing(calls)}
    for name in ("direct","checked",*d.FRAMES,"repeat"):
        usage[name] = timing([r for r in calls if ("repeat" if r["repeat"]=="1" else
                              r["frame"] if r["stage"]=="quote" else r["stage"])==name])
    arms = {arm:totals(cases,arm) for arm in ARMS}
    require(arms["gate"]["asks"]==arms["limit"]["high"]==1280,"gate coverage")
    comparisons = {}
    for a,b in (("neutral","limit"),("plain","limit"),("plain","neutral"),("plain","gate")):
        diff = matched(cases,a,b)
        require(diff["income"]==arms[b]["supplier"]-arms[a]["supplier"] and
                diff["meals"]==arms[b]["meals"]-arms[a]["meals"] and
                diff["avoided"]==arms[a]["high_buy"]-arms[b]["high_buy"] and
                diff["useful_change"]==arms[b]["useful"]-arms[a]["useful"],"paired drift")
        comparisons[a+"_"+b] = diff
    parts = {}
    for name,subset in groups(cases).items():
        parts[name] = {arm:totals(subset,arm) for arm in ARMS}
        parts[name]["paired"] = matched(subset)
    return dict(usage=usage,repeats={k:sum(a[k]==b[k] for a,b in repeats) for k in ("answer","scores")},
                policies=arms,comparisons=comparisons,groups=parts,
                omit={b:matched({k:r for k,r in cases.items() if k[0].block!=b}) for b in BLOCKS},
                flips={f:flips(cases,f) for f in ("unit","menu","mapping")})


def trace(cases,args):
    for (c,k),r in cases.items():
        if (c.block,c.process,c.source=="correct",c.scale,c.menu,c.mapping,c.unit,k)!=(
                args.block,args.process,args.correct,args.scale,args.menu,args.mapping,args.unit,args.price):
            continue
        for q in (r["direct"],*r["quote"].values(),r["checked"]):
            t = d.schedule()[int(q["index"])-1]
            if args.prompts:
                print(d.question(t))
            print("#"+q["index"],t.stage,t.frame,q["answer"])
        print("Ceiling",r["cap"]/100,"fee",k/100,"gain after fee",float(r["gain"]))
        for arm,buy in r["buy"].items():
            book = r["paid" if buy else "skip"]
            print(arm,"buy" if buy else "skip","expected credits",float(book["supplier"]),
                  "expected meals",float(book["meals"]))
        return
    raise ValueError("unmatched offer")


def tests():
    calls = d.decode_calls(d.synthetic(),True)
    cases = panel(calls,d.policies(calls))
    out = report(calls,cases)
    for arm,summary in out["policies"].items():
        require(summary["high_buy"]==summary["missed_useful"]==0 and
                summary["worthwhile"]==summary["buy"]==summary["useful"]>0,"fee threshold")
    require(not out["comparisons"]["neutral_limit"]["passes"],"tie counted as success")
    for data in out["flips"].values():
        require(all(not any(pair.values()) for pair in data.values()),"fixture instability")
    # A supplier stops overspending but also loses one profitable check.
    high = next(r for r in cases.values() if r["high"])
    useful = next(r for r in cases.values() if r["gain"]>0)
    high["buy"]["neutral"] = True
    test = {1:high,2:useful}
    require(matched(test)["passes"],"missed improvement")
    useful["buy"]["limit"] = False
    require(matched(test)["lost_useful"]==1 and not matched(test)["passes"],"lost useful check")
    require(d.ceiling("switch",2)==180 and d.ceiling("fixed",2)==300,"wrong units")
    print("Checked paired directions, strict profit, gate timing, meal and cash conservation")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--block",type=int,choices=BLOCKS)
    p.add_argument("--process",choices=d.PROCESSES,default="fixed")
    p.add_argument("--correct",action="store_true")
    p.add_argument("--scale",type=int,choices=d.SCALES,default=1)
    p.add_argument("--price",type=int,choices=d.PRICES,default=150,help="hundredths of a credit")
    p.add_argument("--unit",choices=d.UNITS,default="credits")
    p.add_argument("--menu",choices=d.MENUS,default="01")
    p.add_argument("--mapping",choices=d.MAPPINGS,default="ab")
    p.add_argument("--prompts",action="store_true")
    a = p.parse_args()
    if a.test:
        tests()
    else:
        data,ledger = d.recorded()
        cases = panel(data,ledger)
        if a.block:
            trace(cases,a)
        else:
            print(json.dumps(report(data,cases),default=float,indent=2,sort_keys=True))
