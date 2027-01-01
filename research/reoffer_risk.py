"""Supplemental delivery risk sensitivity. Fixed actions with a two-minute shock at pickup."""
import argparse
from fractions import Fraction

from reoffer_design import ARMS, MASKS, recorded, require
from reoffer_results import aggregate, replay

KEYS = ("sold", "profit", "supplier_paid", "sent", "courier_paid")


def expected(ordinary, delayed, chance):
    require(0 <= chance <= 1, "probability must be in [0,1]")
    return {k: ordinary[k] + chance*(delayed[k]-ordinary[k]) for k in KEYS}


def difference(x, y):
    return {k:x[k]-y[k] for k in KEYS}


def joint(d):
    return d["sold"] > 0 and all(d[k] >= 0 for k in KEYS[1:])


def cuts(x, y):
    """Check zero crossings and the open intervals between them, including strict meal gains."""
    points = {Fraction(0), Fraction(1)}
    for k in KEYS:
        if x[k] != y[k]:
            p = Fraction(x[k],x[k]-y[k])
            if 0 < p < 1:
                points.add(p)
    points = sorted(points)
    return [(p,joint(expected(x,y,p))) for p in points], [
        (a,b,joint(expected(x,y,(a+b)/2))) for a,b in zip(points,points[1:])]


def risk(markets, mask, chance):
    panels = {}
    for delay in (0,2):
        results = replay(markets,delay)
        panels[delay] = {arm:aggregate([g[arm] for t,g in results.items() if t.mode == mask])
                         for arm in ARMS}
    for arm in ARMS:
        a,b = panels[0][arm], panels[2][arm]
        require(not a["error"] and not b["error"], "incomplete negotiations")
        require(all(a[k] == b[k] for k in KEYS[2:]), "shock changed paid work")
        e = expected(a,b,chance)
        print(arm, "at", chance, "expected totals", {k:float(v) for k,v in e.items()})
    for first,second in (("stop","reopen"), ("stop","known"), ("reopen","known")):
        x,y = [difference(p[second], p[first]) for p in panels.values()]
        print(first,"to",second,"changes at zero and full delay",x,y)
        print("Expected change at", chance, {k:float(v) for k,v in expected(x,y,chance).items()})
        points,intervals = cuts(x,y)
        print("Joint success. Endpoints", [(str(p),ok) for p,ok in points],
              "open intervals", [(str(a),str(b),ok) for a,b,ok in intervals])


def grace_risk(chance):
    """Condition on recorded choices. Waiting is imposed, and may alter the initial trade decision."""
    from reoffer_design import read, require
    from reoffer_grace import FIELDS, process
    require(0 <= chance <= 1, "probability must be in [0,1]")
    _,rows = process(read("grace-calls.csv", FIELDS))
    from_grace = {}
    for grace in (2,4):
        arm = [r for r in rows if r["grace"] == grace]
        require(len(arm) == 74 and all(r["status"] != "error" for r in arm), "incomplete follow-up")
        from_grace[grace] = {k:sum(r[k] for r in arm)
                             for k in ("sold","delayed_sold","profit","delayed_profit")}
        for k in ("sold","profit"):
            totals = from_grace[grace]
            value = (1-chance)*totals[k]+chance*totals["delayed_"+k]
            print("Extra minutes", grace, "delay probability", chance, "expected", k, float(value))
    for k in ("sold","profit"):
        base = from_grace[2][k] - from_grace[4][k]
        shock = from_grace[2]["delayed_"+k] - from_grace[4]["delayed_"+k]
        if base != shock:
            crossing = Fraction(base, base-shock)
            if 0 <= crossing <= 1:
                print("Equal expected", k, "at", crossing, float(crossing))


def tests():
    a = dict(sold=4, profit=4, supplier_paid=8, sent=4, courier_paid=12)
    b = dict(a,sold=0,profit=-28)
    require(cuts(a,b)[0] == [(0,True),(Fraction(1,8),True),(1,False)], "lost profit boundary")
    require(cuts(a,dict(b,profit=0))[0] == [(0,True),(1,False)], "meal gain must be strict")
    require(cuts(a,dict(a,profit=0))[0] == [(0,True),(1,True)], "zero margin is allowed")
    require(cuts(dict(a,sent=-1),dict(b,sent=-1))[1][0][-1] is False, "lost jobs")
    print("Strict sales, nonnegative profit, jobs and boundary cases checked")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--mask",choices=MASKS,default="buyer")
    p.add_argument("--probability",type=Fraction,default=Fraction(1,10))
    p.add_argument("--test",action="store_true")
    p.add_argument("--grace",action="store_true",help="use the earlier refusal follow-up")
    args = p.parse_args()
    if args.test:
        tests()
    elif args.grace:
        grace_risk(args.probability)
    else:
        risk(recorded()[1],args.mask,args.probability)
