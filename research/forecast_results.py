"""Paired contract choices, the value of a check, and probability-weighted day-six outcomes."""
import argparse
from collections import Counter, defaultdict
from fractions import Fraction as F
from itertools import product

import forecast_design as d
from transfer_results import timing
from trust_design import require

BLOCKS = tuple(range(1,9))
DISPLAYS = tuple(d.ORDERS)
MEASURES = ("fee","supplier","meals","courier","shop","regret","missed","excess")


def preferred(p):
    return "risk" if 5*p>3 else "sure"


def optimal(v,price):
    return ("buy" if v.voi>F(price,100) else "skip",
            preferred(v.p_base),preferred(v.p_paid),preferred(v.p_failed))


def index(calls):
    require(all(r["status"]=="ok" for r in calls),"incomplete panel")
    return {t:r["answer"] for t,r in zip(d.schedule(),calls) if not t.repeat}


def choices(panel,b,p,h,display,support,price):
    return tuple(panel[d.Case(b,p,h,display,d.ORDERS[display],support,*stage)]
                 for stage in (("quote","-",price),*d.STAGES[:3]))


def pair_classes(panel,support,displays=DISPLAYS,blocks=BLOCKS,histories=d.HISTORIES):
    """Hold history, shop, menu, display and assistance fixed, change only the process."""
    result = Counter()
    for b,h,o in product(blocks,histories,displays):
        target = tuple(preferred(d.benchmark(p,h).p_base) for p in d.PROCESSES)
        answers = tuple(choices(panel,b,p,h,o,support,10)[1] for p in d.PROCESSES)
        if target[0]!=target[1]:
            result["different"] += 1
            result["correct_switch" if answers==target else "reverse_switch" if answers==target[::-1]
                   else "both_"+answers[0]] += 1
        else:
            result["same"] += 1
            result["correct_same" if answers==target else "needless_switch" if answers[0]!=answers[1]
                   else "wrong_same"] += 1
    return result


def sensitivity(panel,p,support):
    """Count display disagreements across all three renderings of the identical evidence."""
    result = Counter()
    for b,h in product(BLOCKS,d.HISTORIES):
        for i,k in enumerate(("base","paid","failed","check10","check100")):
            answers = [panel[d.Case(b,p,h,o,d.ORDERS[o],support,*d.STAGES[i])] for o in DISPLAYS]
            result[k] += len(set(answers))>1
    return result


def score(panel,p,support,price,displays=DISPLAYS,blocks=BLOCKS):
    """Integrate each policy over true histories and both possible reference outcomes."""
    totals = Counter()
    for b,h,o in product(blocks,d.HISTORIES,displays):
        v = d.benchmark(p,h)
        weight = v.mass/(len(blocks)*len(displays))
        target = optimal(v,price)
        policy = target if support=="optimal" else choices(panel,b,p,h,o,support,price)
        order,base,paid,failed = policy
        book = d.settle(v,price,*policy)
        for k in MEASURES:
            totals[k] += weight*book[k]
        totals["mass"] += weight
        totals["checks"] += weight*(order=="buy")
        totals["overbuy"] += weight*(order=="buy" and order!=target[0])
        totals["underbuy"] += weight*(order=="skip" and order!=target[0])
        totals["base_error"] += weight*(base!=target[1])
        totals["no_check_net"] += weight*(3 if base=="sure" else 5*v.p_base)
        totals["no_check_meals"] += weight*(1 if base=="sure" else v.p_base)
        totals["quote_loss"] += weight*(order!=target[0])*abs(v.voi-F(price,100))
        totals["contract_loss"] += weight*sum(w*(d.best(rate)-(3 if act=="sure" else 5*rate))
                                               for w,act,rate in d.contracts(v,*policy))
        totals["optimal_net"] += weight*(d.best(v.p_base)+max(F(0),v.voi-F(price,100)))
    require(totals["mass"]==1 and totals["quote_loss"]+totals["contract_loss"]==totals["regret"] and
            totals["supplier"]+totals["regret"]==totals["optimal_net"] and
            totals["supplier"]+totals["fee"]+totals["shop"]+totals["courier"]==8*totals["meals"],
            "inconsistent weighted policy")
    return {k:v*1000 for k,v in totals.items()}


def controls(calls):
    pairs = list(zip(calls[:80],calls[-80:]))
    require(len(pairs)==80 and all(x["text_sha256"]==y["text_sha256"] for x,y in pairs),
            "wrong repeats")
    print("Exact repeats: actions",sum(x["answer"]==y["answer"] for x,y in pairs),
          "scores",sum(x["scores"]==y["scores"] for x,y in pairs))
    for stage in ("contract","quote"):
        print(stage,timing([r for r in calls if r["stage"]==stage]))


def report(calls):
    panel = index(calls)
    print("All",timing(calls))
    controls(calls)
    for s in d.SUPPORT:
        print("Paired",s,dict(pair_classes(panel,s)))
        correct = [pair_classes(panel,s,blocks=[b])["correct_switch"] for b in BLOCKS]
        omissions = [(sum(correct)-n)/168 for n in correct]
        print("By block",correct,"omission range",min(omissions),max(omissions))
        for o in DISPLAYS:
            print("Display",s,o,dict(pair_classes(panel,s,[o])))
        for h in d.HISTORIES:
            c = pair_classes(panel,s,histories=[h])
            if c["different"]:
                print(h,dict(c))
    for p in d.PROCESSES:
        for s in d.SUPPORT:
            print("Varying answers out of 256",p,s,dict(sensitivity(panel,p,s)))
        for price in d.PRICES:
            for s in (*d.SUPPORT,"optimal"):
                v = score(panel,p,s,price)
                print("Per 1000",p,price,s,{k:round(float(x),5) for k,x in v.items()})
                if s!="optimal":
                    for o in DISPLAYS:
                        a = score(panel,p,s,price,[o])
                        print(o,{k:round(float(a[k]),4) for k in ("supplier","regret","checks","meals")})


def trace(calls,args):
    for p in d.PROCESSES:
        v = d.benchmark(p,args.history)
        print(p,args.history,"base / if paid / if failed",*[float(x) for x in v[4:7]],
              "check worth",float(v.voi),"optimal",optimal(v,args.price))
        for t,r in zip(d.schedule(),calls):
            if (not t.repeat and t.block==args.block and t.process==p and t.history==args.history and
                    t.display==args.display and t.support==args.support and t.price in (0,args.price)):
                if args.prompts:
                    print(d.question(t))
                print("#"+r["index"],t.stage,t.signal,r["answer"])


def tests():
    panel = index(d.decode_calls(d.synthetic(),True))
    for s in d.SUPPORT:
        counts = pair_classes(panel,s)
        require(counts["correct_switch"]==counts["different"]==192 and
                counts["correct_same"]==counts["same"]==576,"oracle pairing")
        for p in d.PROCESSES:
            require(not any(sensitivity(panel,p,s).values()),"order-dependent benchmark")
            for price in d.PRICES:
                a = score(panel,p,s,price)
                require(a==score(panel,p,"optimal",price) and a["regret"]==0,"wrong ceiling")
                if price==100:
                    require(a["checks"]==0,"expensive check")
    constant = {k:"skip" if k.stage=="quote" else "sure" for k in panel}
    for p in d.PROCESSES:
        a = score(constant,p,"raw",10)
        require(a["supplier"]==3000 and a["meals"]==1000 and a["regret"]>0,"safe-only totals")
    require(pair_classes(constant,"raw")["both_sure"]==192,"constant action")
    print("Paired switch, constant action, exact mass and regret decomposition checked")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--history",choices=d.HISTORIES)
    p.add_argument("--display",choices=DISPLAYS,default="forward")
    p.add_argument("--support",choices=d.SUPPORT,default="raw")
    p.add_argument("--price",choices=d.PRICES,type=int,default=10)
    p.add_argument("--block",type=int,choices=BLOCKS,default=1)
    p.add_argument("--prompts",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        calls,_ = d.recorded()
        if args.history:
            trace(calls,args)
        else:
            report(calls)
