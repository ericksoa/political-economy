"""Exploratory timing check using only matched public decisions, with no new inference."""
import argparse
from fractions import Fraction
from itertools import combinations

import adaptive_design as design
from adaptive_results import BLOCKS, PATHS, PERMANENT, STABLE, TEMPORARY, groups
from trust_design import require


def uniform_gain(gaps,count):
    """Expected gain over full memory from a uniformly chosen subset of this size."""
    require(gaps and 0 <= count <= len(gaps), "invalid number of short windows")
    return Fraction(sum(gaps)*count,len(gaps))


def contrast(g,band,paths):
    # Public outcomes arrive independently of the selected action. This substitution
    # would be invalid in a private stream because the next prompt depends on the choice.
    all_gaps = []
    matched_gain = Fraction()
    gain = short = better = worse = 0
    for path in paths:
        for block in BLOCKS:
            gaps = []
            count = 0
            for f,r,a in zip(*(g[band,k,path,block] for k in design.PUBLIC)):
                chosen = r if a["trigger"]!="-" else f
                require(all(f[k]==a[k]==r[k] for k in ("available","prob","day","draw")) and
                        all(a[k]==chosen[k] for k in ("history","action","net_ev","sold","net")),
                        "cannot replay a different choice or different public input")
                gap = int(r["net_ev"])-int(f["net_ev"])
                gaps.append(gap)
                if a["trigger"]!="-":
                    count += 1
                    gain += gap
                    better += gap>0
                    worse += gap<0
            matched_gain += uniform_gain(gaps,count)
            all_gaps.extend(gaps)
            short += count
    pooled = uniform_gain(all_gaps,short)
    return dict(days=len(all_gaps),short=short,helped=better,hurt=worse,
                same=short-better-worse,actual=gain/100,uniform=float(pooled/100),
                per_stream=float(matched_gain/100),timing_difference=float((gain-matched_gain)/100))


def tests():
    gaps = [-150,0,0,150,150,150]
    for n in range(len(gaps)+1):
        possibilities = [sum(t) for t in combinations(gaps,n)]
        require(uniform_gain(gaps,n)==Fraction(sum(possibilities),len(possibilities)),
                "subset expectation")
    g = groups(design.replay(policy=lambda shown:"sure"))
    test = contrast(g,"wide",PATHS)
    require(test["days"]==960 and test["same"]==test["short"] and
            test["actual"]==test["per_stream"]==test["uniform"]==0,"identical actions")
    g["wide","adaptive","up",1][0]["net_ev"]="0"
    try:
        contrast(g,"wide",PATHS)
    except ValueError:
        print("Uniform subset enumeration and substitution guards verified")
        return
    raise AssertionError("accepted a mismatched public decision")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    if p.parse_args().test:
        tests()
    else:
        g = groups(design.recorded())
        print("Supplier gains in expected credits relative to full public memory.")
        print("Uniform preserves the total number of short windows. Per stream preserves each buyer path's count.")
        for band in design.BANDS:
            for paths in (PATHS,PERMANENT,TEMPORARY,STABLE):
                print(band,"+".join(paths),contrast(g,band,paths))
