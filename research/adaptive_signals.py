"""Exploratory probability check on the display rule alone. No choices or draws required."""
import argparse
from fractions import Fraction
from functools import lru_cache
from itertools import product
from math import prod

from adaptive_design import BANDS, DAYS, PATHS, rate, require, window


@lru_cache(None)
def counts(chances):
    """Exact mass of each payment count for independent orders with potentially unequal rates."""
    weights = [1]
    for p in chances:
        require(type(p) is int and 0 <= p <= 100,"bad payment rate")
        weights = [f*(100-p)+s*p for f,s in zip(weights+[0],[0]+weights)]
    denom = 100**len(chances)
    require(sum(weights)==denom,"lost probability")
    return tuple(Fraction(w,denom) for w in weights)


def chance(prior):
    """The older and recent windows are disjoint, so their counts are independent."""
    require(len(prior)>=12,"short record")
    older,recent = counts(prior[:-5]),counts(prior[-5:])
    low = sum(w for k,w in enumerate(older) if 5*(k+1)<=3*(len(prior)-5+2))
    return low*sum(recent[4:]), (1-low)*sum(recent[:3])


def expected(band,path):
    a,b = BANDS[band]
    start,end = (a,b) if path in PATHS[:3] else (b,a)
    # Every date appears in one block. The date is irrelevant on a stable path.
    up,down = Fraction(),Fraction()
    for switch in range(5,13):
        for day in DAYS:
            prior = tuple(rate(path,d,switch,start,end) for d in range(-11,day))
            u,v = chance(prior)
            up += u
            down += v
    return up,down


def tests():
    # Enumerate all 4,096 possible opening histories for a mixed-rate example.
    rates = (30,)*7+(90,)*5
    mass = {"up":0,"down":0,"-":0}
    for tape in product("PF",repeat=12):
        w = prod(p if ch=="P" else 100-p for p,ch in zip(rates,tape))
        mass[window("adaptive","".join(tape))[1]] += w
    require(chance(rates)==tuple(Fraction(mass[k],100**12) for k in ("up","down")),
            "threshold probabilities differ from enumeration")
    require(chance((100,)*12)==(0,0) and chance((0,)*12)==(0,0) and
            chance((100,)*7+(0,)*5)==(0,1) and chance((0,)*7+(100,)*5)==(1,0),
            "deterministic transition")
    print("All opening records checked against exact trigger probabilities")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    if p.parse_args().test:
        tests()
    else:
        print("Expected public signal days out of 160 per path. These probabilities exclude model actions.")
        for band in BANDS:
            for path in PATHS:
                up,down = expected(band,path)
                print(f"{band} {path}  up {float(up):.3f}  down {float(down):.3f}  "
                      f"either {float(up+down):.3f} ({float(up+down)/160:.2%})")
