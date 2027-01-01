"""Exploratory reweighting of matched outcomes. No new decisions or changes in incentives."""
import argparse
from fractions import Fraction

import reputation_design as design
from reputation_results import CHANGED, STABLE, groups, select, totals
from trust_design import require

COMPARISONS = (("recent","full"), ("audit","own"), ("audit5","own5"))


def mix(stable,changed,share):
    require(0 <= share <= 1, "change share must be in [0,1]")
    return (1-share)*stable + share*changed


def crossover(stable,changed):
    """Share where both have equal expected net receipts, if unique and in range."""
    if stable == changed:
        return "all" if stable == 0 else "none"
    at = Fraction(stable,stable-changed)
    return at if 0 <= at <= 1 else "none"


def deltas(g,band,new,base):
    endpoints = []
    for paths in (STABLE,CHANGED):
        a,b = (totals(select(g,band,paths,arm)) for arm in (new,base))
        require(a["n"]==b["n"]==384, "incomplete group")
        gross = Fraction(a["ev"]-b["ev"],2400)  # hundredths over 24 relationships
        fees = Fraction(a["fee"]-b["fee"],24)
        require(fees in (0,4) and gross-fees==Fraction(a["net_ev"]-b["net_ev"],2400),
                "price mismatch")
        endpoints.append((gross,fees,Fraction(a["sold"]-b["sold"],24)))
    return endpoints


def show(g,share):
    for band in design.BANDS:
        for new,base in COMPARISONS:
            stable,changed = deltas(g,band,new,base)
            a,b = stable[0]-stable[1],changed[0]-changed[1]
            gross,checks,meals = [mix(x,y,share) for x,y in zip(stable,changed)]
            price = f"  price per check at tie {float(gross/checks):+.3f}" if checks else ""
            print(f"{band:4} {new:6} minus {base:4}  stable {float(a):+.3f}  switched {float(b):+.3f}"
                  f"  tie share {crossover(a,b)}  at {float(share):.1%} switched"
                  f"  expected net {float(gross-checks):+.3f}  meals {float(meals):+.3f}{price}")


def tests():
    require(crossover(-1,3)==Fraction(1,4) and crossover(3,-1)==Fraction(3,4) and
            crossover(2,1)=="none" and crossover(2,2)=="none" and crossover(0,0)=="all" and
            crossover(0,2)==0 and crossover(2,0)==1, "bad tie")
    require(mix(-1,3,Fraction(1,4))==0, "weights")
    for outside in (Fraction(-1,10),Fraction(11,10)):
        try:
            mix(-1,3,outside)
        except ValueError:
            continue
        raise AssertionError("invalid switch share")
    safe = groups(design.replay(policy=lambda shown:"sure"))
    for new,base in COMPARISONS:
        fees = 0 if new=="recent" else 4
        require(deltas(safe,"wide",new,base)==[(0,fees,0)]*2, "free information")
    print("Share bounds, ties and registry cost checked")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--share",type=Fraction,default=Fraction(1,10),
                   help="fraction of buyers switching once, such as 0.10 or 1/4")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        if not 0 <= args.share <= 1:
            p.error("share must be between zero and one")
        print("Differences per 16-day relationship. Positive means more for the first policy.")
        print("Equal weight on improvement and deterioration, and on stable high and low buyers.")
        print("The tie share equalizes expected net receipts at the study prices.")
        print("Meals use observed draws. Negative break-even prices would require a subsidy.")
        show(groups(design.recorded()),args.share)
