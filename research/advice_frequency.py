"""Exploratory sensitivity to the frequency of adviser errors. Hold each recorded policy fixed."""
import argparse
from collections import Counter
from fractions import Fraction as F

from advice_results import FAULTS, d, index, response, weighted


def interpolate(clean,faulty,rate):
    d.require(0<=rate<=1,"error frequency outside [0,1]")
    return clean+(faulty-clean)*rate


def boundary(clean,faulty):
    """Only report a crossing in the feasible interval. The direction is given by the endpoints."""
    if clean==faulty:
        return "all" if clean==0 else "none"
    share = F(clean,clean-faulty)
    return share if 0<=share<=1 else "none"


def comparisons(panel):
    for p in d.PROCESSES:
        for price in d.PRICES:
            clean = weighted(panel,p,"correct",price)
            for source in FAULTS:
                faulty = weighted(panel,p,source,price)
                for new,base in (("optional","direct"),("recalculate","follow"),("unaided","follow")):
                    def gap(table):
                        return table[new]["supplier"]-table[base]["supplier"]
                    a,b = gap(clean),gap(faulty)
                    yield p,price,source,new,base,a,b,boundary(a,b)


def matched_checks(panel,price):
    """Hold context and fee fixed. Was a check ordered only for the harmful recommendation?"""
    counts = Counter()
    for b,p,h,o in d.contexts():
        clean = response(panel,b,p,h,o,"correct",price)
        for s in FAULTS:
            bad = response(panel,b,p,h,o,s,price)
            if bad["follow"]==bad["benchmark"]:
                continue
            pair = (clean["buy"],bad["buy"])
            counts[{(0,0):"neither",(1,0):"clean_only",(0,1):"wrong_only",(1,1):"both"}[pair]] += 1
    d.require(sum(counts.values())==528,"matched verification panel")
    return counts


def price_details(calls,panel):
    """Check the fee reversal by shop, order and source without mixing the two prices."""
    pairs = {t:r for t,r in zip(d.schedule(),calls) if t.stage=="quote" and not t.repeat}
    strata = {}
    equal_length = 0
    for t,r in pairs.items():
        if t.price!=10:
            continue
        high = t._replace(price=100)
        equal_length += r["input"]==pairs[high]["input"]
        d.require(d.question(t).replace("fee is 0.10","fee is 1.00")==d.question(high),
                  "unmatched price text")
        for k in ("block","display","source","process"):
            key = (k,getattr(t,k))
            strata.setdefault(key,Counter())[panel[t],panel[high]] += 1
    return equal_length,strata


def tests():
    d.require(boundary(-1,3)==F(1,4) and boundary(3,-1)==F(3,4),"direction")
    d.require(boundary(0,0)=="all" and boundary(-2,-2)=="none" and
              boundary(-2,-1)=="none" and boundary(0,1)==0 and boundary(1,0)==1,"boundary")
    calls = d.decode_calls(d.synthetic(),True)
    panel = index(calls)
    equal,strata = price_details(calls,panel)
    d.require(equal==3072 and len(strata)==11 and
              all(c["skip","buy"]==0 for c in strata.values()),"synthetic paired prices")
    for price,n in ((10,472),(100,80)):
        d.require(matched_checks(panel,price)==Counter(wrong_only=n,neither=528-n),
                  "synthetic selective checks")
    for _,price,_,new,_,a,b,tie in comparisons(panel):
        if new=="recalculate":
            d.require(a==-price*10,"clean verification not paid")
        if new=="optional":
            d.require(a==0 and b>=0,"synthetic cost gate drift")
        if isinstance(tie,F):
            d.require(interpolate(a,b,tie)==0,"wrong tie share")
    print("Endpoints, fee accounting and exact break-even shares verified")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--share",type=F,default=F(1,10),help="share of reports generated with the specified fault")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        if not 0<=args.share<=1:
            p.error("share must be in [0,1]")
        calls,_ = d.recorded()
        panel = index(calls)
        equal,strata = price_details(calls,panel)
        print("Same length in tokens",equal,"of 3072 price pairs")
        for label,c in strata.items():
            print(label,dict(c))
        for price in d.PRICES:
            print("Matched verification at",price,"hundredths",matched_checks(panel,price))
        print("Net supplier gain per 1,000 offers. Share is independent of history, shop and order.")
        print("Tie means equal expected receipts, holding observed choices fixed.")
        for process,price,fault,new,base,a,b,tie in comparisons(panel):
            at = interpolate(a,b,args.share)
            mark = f"{float(tie):.3%}" if isinstance(tie,F) else tie
            print(f"{process} {price/100:.2f} {fault} {new} minus {base}: clean {float(a):+.3f}, "
                  f"all faulty {float(b):+.3f}, at {float(args.share):.2%} {float(at):+.3f}, tie {mark}")
