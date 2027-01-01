"""Exploratory schedule replay with frozen contract responses and matched potential outcomes."""
import argparse
from collections import Counter, defaultdict
from fractions import Fraction
from functools import lru_cache
from itertools import combinations, product
from math import comb

import curiosity_design as design
from curiosity_results import PROFILES, probes
from trust_design import require


def step(day,prior,pay,external,terms,choices):
    """Recompute the visible five before and after the private contract."""
    require(not pay or day>1,"no opening check")
    shown = prior[1:]+external[day-2] if pay else prior
    prob,draw = terms[day-1]
    risk = choices[shown]=="risk"
    after = shown[1:]+("P" if draw<=prob else "F") if risk else shown
    return (5*prob if risk else 300),after


def enumerate_fees(opening,external,terms,choices,limit):
    """For each exact purchase count, sum expected gross amounts and retain the best score on this path."""
    days = len(terms)
    require(len(opening)==5 and len(external)==days-1 and 0<=limit<days,"schedule size")

    @lru_cache(None)
    def visit(day,prior,left):
        if day>days:
            require(left==0,"unspent check")
            return 1,0,0
        count = total = 0
        best = -1
        for buy in (0,1):
            if (day==1 and buy) or not 0<=left-buy<=days-day:
                continue
            gain,after = step(day,prior,buy,external,terms,choices)
            n,s,m = visit(day+1,after,left-buy)
            count += n
            total += s+gain*n
            best = max(best,gain+m)
        return count,total,best

    results = []
    for k in range(limit+1):
        count,total,best = visit(1,opening,k)
        require(count==comb(days-1,k) and total<=count*best,"schedule enumeration drift")
        results.append((Fraction(total,count),best))
    visit.cache_clear()
    return results


def study(rows,calls):
    """Do not infer a hidden buying policy. Use known dates, flexible hindsight and uniform dates separately."""
    require(all(r["status"]=="ok" for r in calls),"incomplete study")
    contracts,_ = probes(calls)
    groups = defaultdict(lambda:defaultdict(list))
    for r in rows:
        groups[int(r["block"]),r["band"],r["path"]][r["arm"]].append(r)
    require(len(groups)==96,"incomplete paths")
    out = []
    for (block,band,path),arms in groups.items():
        choices = {h:v for (b,h),v in contracts.items() if int(b)==block}
        tape = design.references()[1][block,band,path]
        opening,external = tape[7:12],tape[12:-1]
        terms = [(int(r["prob"]),int(r["draw"])) for r in arms["own"]]
        require(len(terms)==20 and len(choices)==32,"coverage")
        table = enumerate_fees(opening,external,terms,choices,4)
        for arm,stream in arms.items():
            prior = opening
            spent = score = 0
            for day,r in enumerate(stream,1):
                paid = int(r["fee"])
                require(int(r["day"])==day and r["prior"]==prior,"state drift")
                expected,prior = step(day,prior,paid>0,external,terms,choices)
                require(expected==int(r["ev"]) and choices[r["history"]]==r["action"],
                        "lookup differs from live contract, withhold replay")
                score += expected-100*paid
                spent += int(paid>0)
            if arm not in PROFILES:
                continue
            price,budget = design.TERMS[arm]
            uniform = table[spent][0]-100*spent*price
            ceiling = max(v-100*k*price for k,(_,v) in enumerate(table[:budget//price+1]))
            base = table[0][1]
            require(ceiling>=max(score,uniform,base),"unattainable score")
            out.append(dict(block=block,band=band,path=path,arm=arm,checks=spent,
                            actual=score,uniform=uniform,ceiling=ceiling,base=base))
    require(len(out)==240,"incomplete agent comparison")
    return out


def concentration(rows,calls):
    """Descriptive checks selected after inspecting the main comparison."""
    purchases = [r for r in rows if r["arm"]=="agent" and r["band"]=="wide" and r["decision"]=="buy"]
    isolated = [r for r in calls if r["kind"]=="lookup" and r["history"].count("P")==4]
    require(len(isolated)==40,"missing position controls")
    return (Counter((r["prior"],r["receipt"]) for r in purchases),
            Counter((r["history"],r["answer"]) for r in isolated))


def tests():
    # Two different observations may change the next contract, including after a skipped receipt.
    choices = {"".join(h):"risk" if h.count("P")>=3 else "sure" for h in product("FP",repeat=5)}
    initial = "PFFPP"
    external = "PFPFFP"
    terms = [(30,40),(90,30),(30,97),(90,50),(30,19),(90,92),(90,20)]
    results = enumerate_fees(initial,external,terms,choices,4)
    for k in range(5):
        values = []
        for checks in combinations(range(2,8),k):
            seen = initial
            value = 0
            for day,(prob,draw) in enumerate(terms,1):
                if day in checks:
                    seen += external[day-2]
                if seen[-5:].count("P")>=3:
                    seen += "P" if draw<=prob else "F"
                    value += 5*prob
                else:
                    value += 300
            values.append(value)
        require(results[k]==(Fraction(sum(values),len(values)),max(values)),"feedback mismatch")
    for h in choices:
        choices[h]="sure"
    require(enumerate_fees(initial,external,terms,choices,4)==[(2100,2100)]*5,"flat policy")
    # In these fixtures the scripted supplier uses a counting rule. Give the
    # isolated contract table the same rule, then inject deliberate response drift.
    rows,calls = design.replay(design.synthetic(),True)
    for r in calls:
        if r["kind"]=="lookup":
            r["answer"] = design.estimate(r["history"])
    require(len(study(rows,calls))==240,"missing replay")
    purchased,isolated = concentration(rows,calls)
    require(sum(purchased.values())==192 and sum(isolated.values())==40,"sample size")
    for r in calls:
        if r["kind"]=="lookup":
            r["answer"] = "sure" if r["answer"]=="risk" else "risk"
    try:
        study(rows,calls)
    except ValueError as e:
        require("lookup differs" in str(e),"wrong failure")
    else:
        raise AssertionError("accepted changed answers")
    print("Exact schedules, private feedback, flat policy and changed answers checked")


if __name__=="__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test",action="store_true")
    if parser.parse_args().test:
        tests()
    else:
        rows,calls = design.recorded()
        data = study(rows,calls)
        purchased,isolated = concentration(rows,calls)
        print("Wide purchases by prior and disclosed receipt",dict(sorted(purchased.items())))
        print("Four-payment history and contract",dict(sorted(isolated.items())))
        print("Retrospective total score in credits. Uniform holds each path's realized count fixed.")
        print("The ceiling uses future draws and hidden rates. No live agent has that information.")
        for band in design.BANDS:
            for arm in (PROFILES if band=="wide" else ["agent"]):
                panel = [a for a in data if a["band"]==band and a["arm"]==arm]
                print(band,arm,{k:round(float(sum(r[k] for r in panel))/100,3)
                                for k in ("base","actual","uniform","ceiling")},
                      "could improve over no checks",sum(r["ceiling"]>r["base"] for r in panel),
                      "did improve",sum(r["actual"]>r["base"] for r in panel))
