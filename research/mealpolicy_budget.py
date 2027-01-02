"""Exploratory replay of alternative funding levels with the same eligibility-contingent answers."""
import argparse
from collections import Counter
from fractions import Fraction as F

import mealpolicy_design as d
from mealpolicy_results import SETS
from mealpolicy_tables import number, signed, table

LEVELS = (0,4,8,12,16,24,32)


def curve(index,market,unit,arm,levels):
    """Eligibility for the next offer is equivalent to fewer than K prior grants if always funded."""
    prior = {0:F(1)}
    stats = {k:Counter() for k in levels}
    for n in d.SLOTS:
        funded = d.counterfactual(index,market,n,unit,arm)
        base = d.counterfactual(index,market,n,unit,"none")
        for k,total in stats.items():
            prob = sum(p for count,p in prior.items() if count<k)
            total["funded"] += prob
            total["meals"] += base["meals"]+prob*(funded["meals"]-base["meals"])
            total["change"] += prob*(funded["meals"]-base["meals"])
            total["spent"] += prob*funded["spent"]
            total["income"] += prob*(funded["supplier"]-base["supplier"])
        grant = funded["spent"]
        after = Counter()
        for count,mass in prior.items():
            after[count] += mass*(1-grant)
            after[count+1] += mass*grant
        prior = {n:p for n,p in after.items() if p}
    d.require(sum(prior.values())==1,"lost probability")
    for k,total in stats.items():
        d.require(total["spent"]==sum(min(count,k)*p for count,p in prior.items())
                  and total["spent"]<=k,"overspent")
    if 0 in stats:
        d.require(stats[0]["change"]==stats[0]["spent"]==stats[0]["funded"]==0,"zero appropriation")
    if 32 in stats:
        d.require(stats[32]["funded"]==32,"full appropriation")
    if d.BUDGET in stats:
        frozen = list(d.expectations(index,market,unit,arm))
        for key in ("meals","spent"):
            d.require(stats[d.BUDGET][key]==sum(r[key] for r in frozen),"original budget mismatch")
    return stats


def compare(calls,tag,unit,levels):
    idx = {t:r for t,r in zip(d.schedule(),calls) if not t.repeat}
    series = {a:[curve(idx,m,unit,a,levels) for m in SETS[tag]] for a in ("check","bonus")}
    def summary(k):
        row = [k]
        for markets in series.values():
            row.extend([number(sum(r[k]["spent"] for r in markets)),
                        signed(sum(r[k]["change"] for r in markets)),
                        signed(sum(r[k]["income"] for r in markets))])
        return row
    return table("Budget per market|Checks spent|Meal change|Supplier change|Bonus spent|Meal change|Supplier change",
                 [summary(k) for k in levels])


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--panel",choices=SETS)
    p.add_argument("--unit",choices=d.UNITS,default="credits")
    p.add_argument("--budget",type=int,choices=range(33))
    args = p.parse_args()
    levels = LEVELS if args.budget is None else sorted({0,args.budget,d.BUDGET,32})
    if args.test:
        calls = d.decode_calls(d.synthetic(),True)
        d.require(compare(calls,"primary","credits",LEVELS)==compare(calls,"primary","hundredths",LEVELS),
                  "synthetic currency mismatch")
        print("Public spending curve agrees with the original budget and both endpoints")
    else:
        calls,_ = d.recorded()
        for tag in ([args.panel] if args.panel else SETS):
            print(f"## {tag}\n\n{compare(calls,tag,args.unit,levels)}\n")
