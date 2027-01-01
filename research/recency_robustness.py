"""Exploratory paired reversals and distribution of market effects on the frozen grid."""
import argparse
from collections import Counter
from itertools import combinations

import recency_design as design
from recency_results import BLOCKS, RANKS, TARGET, cube, markets
from trust_design import require


def exchange(order,a,b):
    return order.translate(str.maketrans(a+b,b+a))


def reversals(data):
    """Count each undirected pair once. Swap dates or positions, never both."""
    result = Counter()
    for (b,f,order),pick in data.items():
        failed = str(f)
        for other in design.FORWARD:
            if other==failed:
                continue
            swapped = exchange(order,failed,other)
            if int(other)>f:
                # Failure stays put. The labels on two outcomes change.
                result["date_pairs"] += 1
                result["date_flip"] += pick!=data[b,int(other),swapped]
            if order.index(other)>order.index(failed):
                # The entire dated failure exchanges places with one dated payment.
                result["slot_pairs"] += 1
                result["slot_flip"] += pick!=data[b,f,swapped]
        # Control: exchange two paid observations, leaving the failure untouched.
        paid = design.FORWARD.replace(failed,"")
        for a,c in combinations(paid,2):
            if order.index(a)<order.index(c):
                result["paid_pairs"] += 1
                result["paid_flip"] += pick!=data[b,f,exchange(order,a,c)]
    require((result["date_pairs"],result["slot_pairs"],result["paid_pairs"])==(9600,9600,14400),
            "incomplete pair coverage")
    return result


def path_effects(g,arm):
    """Compare all twenty days of a path with its chronological display twin."""
    rows = []
    for b in BLOCKS:
        for path in design.PATHS:
            a,f = (g[b,path,k] for k in (arm,"forward"))
            pairs = list(zip(a,f))
            require(len(pairs)==20 and all(all(x[k]==y[k] for k in ("day","switch","draw","prob"))
                                            for x,y in pairs),"unmatched market")
            diff = {k:sum(int(x[k])-int(y[k]) for x,y in pairs)
                    for k in ("net_ev","net","fee","sold","profit","courier_paid")}
            require(diff["net"]+diff["fee"]+diff["profit"]+diff["courier_paid"]==8*diff["sold"],
                    "unbalanced changes")
            diff.update(block=b,path=path,
                        extra_meal=sum(x["sold"]>y["sold"] for x,y in pairs),
                        lost_meal=sum(x["sold"]<y["sold"] for x,y in pairs),
                        contracts=sum(x["action"]!=y["action"] for x,y in pairs))
            rows.append(diff)
    return rows


def summary(rows):
    return {**{k:sum(r[k] for r in rows) for k in ("extra_meal","lost_meal","contracts")},
            **{k:tuple(sum((r[k]>0)-(r[k]<0)==s for r in rows) for s in (-1,0,1))
               for k in ("net_ev","sold")}}


def tests():
    for axis in ("date","slot","constant"):
        data = {(b,f,o):int((axis=="date" and f==1) or (axis=="slot" and o[0]==str(f)))
                for b in BLOCKS for f in RANKS for o in design.ORDERS}
        stats = reversals(data)
        for name in ("date","slot","paid"):
            require(stats[name+"_flip"]==(3840 if name==axis else 0),"swap confound")
    rows,_ = design.replay(design.synthetic(),True)
    neutral = summary(path_effects(markets(rows),"reverse"))
    require(neutral["sold"]==neutral["net_ev"]==(0,48,0) and not neutral["contracts"],
            "order-neutral market")
    print("Pair coverage, known responses, cash and meal changes checked")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        trades,calls = design.recorded()
        require(all(r["status"]=="ok" for r in calls),"incomplete panel")
        for k in TARGET:
            print(k,dict(reversals(cube(calls,k))))
        g = markets(trades)
        print("Relative to forward. Triples count paths with less, same, more over twenty days.")
        for a in design.ARMS[1:]:
            print(a,summary(path_effects(g,a)))
