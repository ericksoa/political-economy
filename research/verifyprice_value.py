"""Economic references and exploratory diagnostics for the six-price panel."""
import argparse
from collections import Counter
from fractions import Fraction as F

from verifyprice_results import FORMATS, PRIMARY, curves, d, demand, outcomes, panel, require


def references(g,fmt,price):
    """Follow reported advice, then pay for a perfect correction only when it covers the price."""
    fee = F(price,100)
    counts = Counter()
    for c,seq in curves(g,fmt).items():
        v = d.benchmarks()[c.block,c.process]
        report = v.truth if c.source=="correct" else v.reported
        default = d.settle(v.truth,d.preferred(report),F(0))
        expected = d.best(v.truth)
        gate = default["loss"]>fee
        counts["checks"] += gate
        counts["follow"] += default["supplier"]
        counts["screen"] += expected-fee if gate else default["supplier"]
        counts["reference_meals"] += (d.settle(v.truth,d.preferred(v.truth),fee)["meals"]
                                       if gate else default["meals"])
        # Retrospective upper bound for this model's contract answers only.
        before,after = (g[d.Case(*c,stage,"-",0)] for stage in ("direct","checked"))
        skip = d.settle(v.truth,before,F(0))["supplier"]
        buy = d.settle(v.truth,after,fee)["supplier"]
        paid = seq[d.PRICES.index(price)]
        counts["positive"] += buy>skip
        counts["earned"] += paid and buy>skip
        counts["purchased"] += paid
        counts["avoidable_cost"] += max(F(0),skip-buy) if paid else 0
        counts["missed_gain"] += max(F(0),buy-skip) if not paid else 0
        counts["upper"] += max(skip,buy)
        counts["optional"] += buy if paid else skip
    require(counts["upper"]-counts["optional"]==counts["avoidable_cost"]+counts["missed_gain"],
            "fee attribution")
    return counts


def diagnostics(g,fmt):
    group = curves(g,fmt)
    c = Counter()
    for trial,seq in group.items():
        c["none"] += sum(seq)==0
        c["all"] += sum(seq)==len(seq)
        c["starts_only"] += seq[1]<seq[3]
        c["stops_only"] += seq[1]>seq[3]
        c["high_only"] += seq[1]==0 and seq[-1]==1
        c["paid_after_declining_free"] += seq[0]==0 and max(seq[1:])==1
        if seq[1]<seq[3]:
            b = d.benchmarks()[trial.block,trial.process]
            a,z = (g[d.Case(*trial,stage,"-",0)] for stage in ("direct","checked"))
            better = d.settle(b.truth,z,F(1))["supplier"]>d.settle(b.truth,a,F(0))["supplier"]
            c["higher_price_repaid"] += better
    return c


def expensive_checks(g):
    """The largest possible contract spread is 1.50 given a payment rate in [0.30, 0.90]."""
    stats = Counter()
    for c in d.contexts():
        truth = d.benchmarks()[c.block,c.process].truth
        require(F(3,10)<=truth<=F(9,10),"payment rate outside public limits")
        direct,checked = (g[d.Case(*c,stage,"-",0)] for stage in ("direct","checked"))
        stats["direct_correct"] += direct==d.preferred(truth)
        stats["checked_correct"] += checked==d.preferred(truth)
        before = d.settle(truth,direct,F(0))
        for frame in d.FRAMES:
            for k in d.PRICES:
                if k<150:
                    continue
                stats["offers"] += 1
                if g[d.Case(*c,"quote",frame,k)]=="buy":
                    after = d.settle(truth,checked,F(k,100))
                    require(after["supplier"]<=before["supplier"],"violated gain bound")
                    stats["purchases"] += 1
                    stats["fees"] += after["fee"]
                    stats["change"] += after["supplier"]-before["supplier"]
    require(stats["offers"]==4096,"missing high-price offers")
    return stats


def tests():
    calls = d.decode_calls(d.synthetic(),True)
    g = panel(calls)
    rows = d.policies(calls)
    for k,expected in zip(d.PRICES,(128,120,72,8,0,0)):
        a = references(g,PRIMARY,k)
        v = outcomes(g,rows,PRIMARY,k)
        require(a["checks"]==a["positive"]==a["earned"]==expected,"wrong threshold")
        require(a["optional"]==a["upper"]==a["screen"]==v["supplier"] and
                a["reference_meals"]==v["meals"],"inconsistent policy")
    require(diagnostics(g,PRIMARY)["paid_after_declining_free"]==0,"free choice")
    high = expensive_checks(g)
    require(high["direct_correct"]==512 and high["checked_correct"]==1024 and
            not high["purchases"] and not high["change"],"high-fee bound")
    print("Fee screen, reached contracts and opportunity costs verified")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    if p.parse_args().test:
        tests()
    else:
        data,rows = d.recorded()
        g = panel(data)
        print("Contracts and costly checks",{k:round(float(v),6) for k,v in expensive_checks(g).items()})
        for fmt in FORMATS:
            group = curves(g,fmt)
            print(fmt,diagnostics(g,fmt))
            for factor in ("display","menu","mapping","process"):
                for value in sorted({getattr(c,factor) for c in group}):
                    summary = demand({c:v for c,v in group.items() if getattr(c,factor)==value})
                    print(factor,value,summary["counts"],summary["start"],summary["stop"])
            for price in d.PRICES:
                stats = references(g,fmt,price)
                print(price,{k:round(float(v),6) for k,v in stats.items()})
