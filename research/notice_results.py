"""Decompose notice of a possible return to the original price, one actor at a time."""
import argparse
import csv
from collections import Counter
from pathlib import Path

from notice_design import ARMS, MASKS, prior, process, recorded, require, settle, synthetic, write_csv
from reoffer_results import aggregate, compare
from transfer_results import timing

EDGES = (("neither","seller"),("buyer","both"),("neither","buyer"),
         ("seller","both"),("neither","both"))


def replay(markets):
    results = {}
    used = set()
    for t,g in markets.items():
        branches = {}
        for arm in ARMS:
            calls = g[arm]
            for r in calls.values():
                require(r["index"] not in used,"reused model call")
                used.add(r["index"])
            elapsed = sum(int(r["ms"]) for r in calls.values())
            branches[arm] = dict(case=t.case,seller=t.seller,receiver=t.receiver,menu=t.menu,
                mapping=t.mapping,mask=t.mode,notice=arm,calls="/".join(r["index"] for r in calls.values()),
                path_ms=elapsed,charged_ms=elapsed,charged_calls=len(calls),
                **{s:calls[s]["action"] if s in calls else "-" for s in prior.STAGES},
                **settle(t,calls))
        results[t] = branches
    require(used == {str(k) for k in range(1,len(used)+1)},"missing request")
    return results


def differences(group, a, b):
    """Find the first physical change, even if the customer eats in both histories."""
    changes = Counter()
    for arms in group.values():
        x,y = arms[a],arms[b]
        if "error" in (x["status"],y["status"]):
            changes["incomplete"] += 1
            continue
        changes[next((s for s in prior.STAGES if x[s]!=y[s]),"same")] += 1
    return changes


def effects(group):
    cards = {k:aggregate([g[k] for g in group.values()]) for k in ARMS}
    meals = {a:c["sold"] for a,c in cards.items()}
    deltas = {f"{a}->{b}":meals[b]-meals[a] for a,b in EDGES}
    deltas["interaction"] = meals["both"] - meals["buyer"] - meals["seller"] + meals["neither"]
    return cards,deltas


def analyze(rows,markets):
    results = replay(markets)
    print("Physical requests",timing(rows),dict(Counter(r["status"] for r in rows)))
    print("Distinct prompts",len({r["text_sha256"] for r in rows}))
    _, earlier = prior.recorded()
    for mask in MASKS:
        group = {t:g for t,g in results.items() if t.mode==mask}
        require(len(group)==288, "market count")
        print("Label setting",mask)
        cards,deltas = effects(group)
        print("Meal differences",deltas)
        for arm,c in cards.items():
            print(arm,dict(c))
            count,first = compare((g[arm],group[t._replace(seller=t.receiver,receiver=t.seller)][arm])
                                for t,g in group.items() if (t.seller,t.receiver) in prior.PAIRS)
            print("Sign flips",count["gain"]+count["loss"],"of",count["valid"],dict(first))
        for a,b in EDGES:
            stats,stages = compare((g[a],g[b]) for g in group.values())
            print(a,b,dict(stats),"first change",dict(differences(group,a,b)),"meal changes",dict(stages))
        for target,old in (("neither","reopen"),("both","known")):
            matches = 0
            for t in group:
                x,y = markets[t][target],earlier[t][old]
                if x.keys() == y.keys() and all(x[s]["status"] == y[s]["status"] == "ok" and
                        all(x[s][k]==y[s][k] for k in ("text_sha256","pick","scores")) for s in x):
                    matches += 1
            print("Exact prior paths including scores",target,matches,"of",len(group))
        for timely in (True,False):
            part = {t:g for t,g in group.items() if prior.in_time(prior.terms(t.case))==timely}
            print("Window",timely, "n",len(part),"meals",
                  {a:sum(g[a]["sold"] for g in part.values()) for a in ARMS})
            if not timely:
                print("All four action paths matched", sum(len({tuple(g[a][s] for s in prior.STAGES)
                      for a in ARMS})==1 for g in part.values()))
        for case in range(1,13):
            part = [g for t,g in group.items() if t.case==case]
            print("Offer",case,{a:sum(g[a]["sold"] for g in part) for a in ARMS})
    flat = [g[a] for g in results.values() for a in ARMS]
    require(sum(r["charged_calls"] for r in flat)==len(rows) and
            sum(r["charged_ms"] for r in flat)==sum(int(r["ms"]) for r in rows), "uncharged request")
    return flat


def tests():
    rows,markets=process(synthetic(),True)
    results=replay(markets)
    for mask in MASKS:
        g = {t:x for t,x in results.items() if t.mode==mask}
        cards,changes=effects(g)
        # In cases 6 and 12 even an accepted counter arrives two minutes after closing.
        require(all(cards[a]["late"] == 48 for a in ARMS), "late counter credited")
        require([cards[a]["sold"] for a in ARMS]==[240,144,144,96], "incorrect synthetic sale counts")
        require(changes["interaction"]==48 and changes["neither->both"]==-144, "incorrect interaction")
        require(differences(g,"neither","seller") == {"same":96,"final":192}, "lost first decision")
        require(differences(g,"neither","buyer")=={"same":192,"response":96},"buyer notice leaked")
    print("Notice contrasts, interaction, first divergence and two mask settings verified")


if __name__ == "__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    mode=p.add_mutually_exclusive_group()
    mode.add_argument("--export",type=Path)
    mode.add_argument("--check",type=Path)
    args=p.parse_args()
    if args.test:
        tests()
    else:
        flat=analyze(*recorded())
        if args.export:
            write_csv(args.export,flat)
        if args.check:
            with args.check.open(encoding="ascii",newline="") as f:
                reader=csv.DictReader(f,strict=True)
                require(reader.fieldnames==list(flat[0]) and list(reader)==
                        [{k:str(v) for k,v in r.items()} for r in flat], "changed market record")
            print(len(flat),"negotiations reproduced")
