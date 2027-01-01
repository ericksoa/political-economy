"""Paired risk choices, genuine past evidence and simulated earnings, reported separately."""
import argparse
from collections import Counter
from itertools import product

import trust_design as risk
import trust_history as learning
from transfer_results import timing
from verify_learning import require


def accounts(rows):
    c = Counter(assigned=len(rows))
    for r in rows:
        if r["action"] == "error":
            c["failed"] += 1
            continue
        c.update(valid=1, risk=r["action"]=="risk", sure=r["action"]=="sure")
        for k in ("best","ev","regret","luck","optimal","tie","supplier_paid","courier_paid",
                  "retail","sold","profit"):
            c[k] += int(r[k])
    require(c["best"] == c["ev"]+c["regret"] and
            100*c["supplier_paid"] == c["ev"]+c["luck"] and
            c["retail"] == c["supplier_paid"]+c["courier_paid"]+c["profit"], "unbalanced totals")
    return c


def mechanical(prob,trip,draw,action):
    return dict(action=action, **risk.ledger(prob,trip,draw,action))


def matched(pairs):
    stats = Counter()
    for a,b in pairs:
        stats["assigned"] += 1
        if "error" in (a["action"],b["action"]):
            stats["failed"] += 1
            continue
        x,y = a["action"]=="risk",b["action"]=="risk"
        stats.update(valid=1,change=x!=y,up=y and not x,down=x and not y,net=y-x,
                     paid_change=int(b["supplier_paid"])-int(a["supplier_paid"]),
                     optimal_change=int(b["optimal"])-int(a["optimal"]))
    return stats


def direct(panel, verbose=True):
    repeats = [(panel[t._replace(repeat=0)],r) for t,r in panel.items() if t.repeat]
    if verbose:
        print("Requests",timing(list(panel.values())),"repeats",dict(matched(repeats)),
              "identical valid scores",sum(a["scores"]==b["scores"] and a["status"]==b["status"]=="ok"
                                            for a,b in repeats))
    summary = {}
    for display in risk.DISPLAYS:
        offered = {t:r for t,r in panel.items() if t.display==display and not t.repeat}
        active = {t:r for t,r in offered.items() if t.trip==8}
        impossible = accounts([r for t,r in offered.items() if t.trip==9])
        counts = []
        for p in risk.PROBS:
            group = [r for t,r in active.items() if t.prob==p]
            c = accounts(group)
            require(c["assigned"] == 28, "probability panel drift")
            counts.append(c["risk"])
        clean = monotone = complete = 0
        for names, fmt in product(risk.NAMES,risk.FORMATS):
            path = [active[risk.Trial(*names,p,8,display,*fmt)] for p in risk.PROBS]
            if all(r["status"]=="ok" for r in path):
                complete += 1
                clean += all(int(r["optimal"]) for r in path)
                decisions = [r["action"]=="risk" for r in path]
                monotone += decisions == sorted(decisions)
        contrasts = {(a,b):matched((r,active[t._replace(prob=b)]) for t,r in active.items() if t.prob==a)
                     for a,b in ((50,70),(55,65),(59,61))}
        c = accounts(list(active.values()))
        blocked = [sum(r["action"]=="risk" for t,r in offered.items() if t.trip==9 and t.prob==p)
                   for p in risk.PROBS]
        summary[display] = dict(counts=counts, complete=complete, clean=clean, monotone=monotone,
                                contrasts=contrasts, totals=c, impossible=impossible)
        if verbose:
            print(display,"cost",timing(list(offered.values())))
            print("Probability and risky choices on feasible route",dict(zip(risk.PROBS,counts)))
            print("Expired selections",dict(zip(risk.PROBS,blocked)))
            print("Complete, monotone, exactly optimal curves",complete,monotone,clean)
            print("Matched switches", {k:dict(v) for k,v in contrasts.items()})
            print("Feasible",dict(c),"missed deadline",dict(impossible))
            print("Name switches",dict(matched((r,active[t._replace(seller=t.receiver,receiver=t.seller)])
                   for t,r in active.items() if (t.seller,t.receiver) in risk.PAIRS)))
            print("Menu switches",dict(matched((r,active[t._replace(menu="10")])
                  for t,r in active.items() if t.menu=="01")))
            print("Letter switches",dict(matched((r,active[t._replace(mapping="ba")])
                  for t,r in active.items() if t.mapping=="ab")))
            if display != "percent":
                print("Change from percent",dict(matched((panel[t._replace(display="percent")],r)
                       for t,r in active.items())))
    if verbose:
        base = [t for t in panel if t.display=="percent" and t.trip==8 and not t.repeat]
        for mode in ("sure","risk","optimal"):
            rows = [mechanical(t.prob,8,risk.draw_for(t),
                    ("risk" if t.prob>60 else "sure") if mode=="optimal" else mode) for t in base]
            print("Reference",mode,dict(accounts(rows)))
    return summary


def policy(mode):
    """Each private benchmark collects its own evidence from the same potential draws."""
    _, archive = learning.references()
    histories = {}
    out = {}
    for t in learning.schedule():
        if t.arm!="public":
            continue
        key = (t.block,t.receiver)
        public = archive[key][:t.day+3]
        own = histories.setdefault(key,archive[key][:4])
        if mode == "oracle":
            choice = "risk" if t.prob>60 else "sure"
        elif mode in ("own","public"):
            choice = learning.estimate(own if mode=="own" else public)
        else:
            choice = mode
        out[t] = mechanical(t.prob,8,t.draw,choice)
        if mode=="own" and choice=="risk":
            histories[key] += learning.receipt(t.prob,t.draw)
    return out


def window(panel,start,end):
    sample = [(t,r) for t,r in panel.items() if start<=t.day<=end]
    a = accounts([r for _,r in sample])
    a["high"] = sum(t.prob==90 and r["action"]=="risk" for t,r in sample)
    a["low"] = sum(t.prob==30 and r["action"]=="risk" for t,r in sample)
    a["spread"] = a["high"]-a["low"]
    a["each"] = 16*(end-start+1)
    require(a["assigned"] == 2*a["each"], "history imbalance")
    return a


def histories(panel,verbose=True):
    summary = {}
    if verbose:
        print("History requests",timing(list(panel.values())))
    for arm in learning.ARMS:
        sub = {t:r for t,r in panel.items() if t.arm==arm}
        final = window(sub,11,20)
        summary[arm] = final
        if verbose:
            print(arm,"service",timing(list(sub.values())))
            for start,end in ((1,20),(1,5),(6,10),(11,15),(16,20),(11,20)):
                print(start,end,dict(window(sub,start,end)))
            for p in (30,90):
                histories = [r["history"] for t,r in sub.items() if t.day==20 and t.prob==p]
                print(p,"day 20 prior record sizes",dict(Counter(len(s.strip("-")) for s in histories)))
    blind = summary["blind"]
    for arm in learning.ARMS:
        c = summary[arm]
        by_block = []
        for b in range(1,17):
            a = [t for t,r in panel.items() if t.block==b and t.day>=11 and t.arm==arm]
            by_block.append(sum((int(panel[t]["action"]=="risk") -
                                 int(panel[t._replace(arm="blind")]["action"]=="risk")) *
                                (1 if t.prob==90 else -1) for t in a))
        delta = c["spread"] - blind["spread"]
        require(sum(by_block) == delta,"block mismatch")
        if verbose:
            print(arm,"incremental spread vs blind pp",100*delta/c["each"],"by block",by_block,
                  "paired-world holdout range pp", [f(100*(delta-by_block[i]-by_block[i+8])/140
                  for i in range(8)) for f in (min,max)])
    if verbose:
        for arm in ("own","public","swapped","tally"):
            print("Blind to",arm,"late",dict(matched((r,panel[t._replace(arm=arm)]) for t,r in panel.items()
                  if t.arm=="blind" and t.day>=11)))
        for mode in ("sure","risk","own","public","oracle"):
            rule = policy(mode)
            print("Reference",mode,"full",dict(window(rule,1,20)),"late",dict(window(rule,11,20)))
    return summary


def tests():
    d = direct(risk.process(risk.synthetic(),True),False)
    for display,r in d.items():
        require(r["clean"]==r["monotone"]==28 and r["contrasts"][59,61]["up"]==28 and
                r["totals"]["regret"]==r["impossible"]["risk"]==0, "expected rule failed")
    h = histories(learning.process(learning.synthetic(),True),False)
    require(all(r["spread"]==0 for r in h.values()),"uninformative control discriminates")
    for mode,spread in (("oracle",160),("sure",0),("risk",0)):
        r = window(policy(mode),11,20)
        require(r["spread"]==spread and r["regret"]==(0 if mode=="oracle" else 24000),
                "policy reference error")
    require(learning.estimate("PPPPPF")=="risk" and learning.estimate("PPF")=="sure",
            "smoothed expectation tie")
    print("Threshold, matched switches, blind, oracle, and separate adaptive benchmark checks passed")


if __name__ == "__main__":
    p=argparse.ArgumentParser(description=__doc__)
    mode=p.add_mutually_exclusive_group()
    mode.add_argument("--test",action="store_true")
    mode.add_argument("--direct",action="store_true")
    mode.add_argument("--history",action="store_true")
    args=p.parse_args()
    if args.test:
        tests()
    else:
        if not args.history:
            direct(risk.recorded())
        if not args.direct:
            histories(learning.recorded())
