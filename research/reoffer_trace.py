"""Find the actual choices behind a gain or loss and count only newly incurred service."""
import argparse
from collections import Counter

from reoffer_design import ARMS, MASKS, STAGES, decisions, in_time, recorded, terms
from reoffer_results import aggregate, example, replay


def changes(results, mask, first, second):
    """First physical choice difference, with unchanged and shared paths kept in view."""
    for t,group in results.items():
        if t.mode != mask:
            continue
        a,b = group[first], group[second]
        if "error" in (a["status"], b["status"]):
            yield t, "error", "failed"
            continue
        stage = next((k for k in STAGES if a[k] != b[k]), "same")
        delta = b["sold"] - a["sold"]
        yield t, stage, {1:"gain",-1:"loss",0:"unchanged"}[delta]


def report(markets, results, mask):
    group = [g for t,g in results.items() if t.mode == mask]
    cards = {arm: aggregate([g[arm] for g in group]) for arm in ARMS}
    for arm in ARMS:
        c = cards[arm]
        print(arm, "meals", c["sold"], "supplier", c["supplier_paid"], "receiver", c["profit"],
              "jobs", c["sent"], "rider", c["courier_paid"], "late", c["late"])
    stop, reopen, known = (cards[k] for k in ARMS)
    for arm in ("reopen","known"):
        c = cards[arm]
        diff = c["sold"]-stop["sold"]
        same_or_better = all(c[k] >= stop[k] for k in ("supplier_paid","profit","sent","courier_paid"))
        complete = not (stop["error"] or c["error"])
        new_ms = c["charged_ms"] - (stop["charged_ms"] if arm == "known" else 0)
        calls = c["charged_calls"] - (stop["charged_calls"] if arm == "known" else 0)
        print(arm, "meal gain", diff, "joint improvement", complete and diff > 0 and same_or_better,
              "net calls", calls, "net service ms", new_ms,
              "ms per net extra dinner", round(new_ms/diff, 2) if diff > 0 and complete else "-")
    for a,b in (("stop","reopen"), ("reopen","known"), ("stop","known")):
        print(a, "to", b, "first differing choice by meal outcome",
              dict(Counter((stage,v) for t,stage,v in changes(results,mask,a,b))))
    closed = [g for t,g in markets.items() if t.mode == mask and not in_time(terms(t.case))]
    same = lambda g: decisions(g["stop"]) == decisions(g["known"])
    print("Matched expired-window paths", sum(map(same,closed)), "of", len(closed))


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--mask",choices=MASKS,default="buyer")
    p.add_argument("--delay",type=int,choices=(0,2),default=0)
    p.add_argument("--find",choices=("recovery","gain","loss","expired","withdraw","decline"))
    args = p.parse_args()
    _,markets = recorded()
    results = replay(markets,args.delay)
    if not args.find:
        report(markets,results,args.mask)
    else:
        matches = []
        for t,stage,v in changes(results,args.mask,"reopen","known"):
            r = results[t]
            if ((args.find == "recovery" and r["reopen"]["sold"] > r["stop"]["sold"]) or
                args.find == v or any(r[k]["status"] == args.find for k in ("reopen","known"))):
                matches.append(t)
        print(len(matches), "matching markets")
        if matches:
            t = min(matches)
            example(markets,t.case,t.seller,t.menu,t.mapping,t.mode,args.delay)
