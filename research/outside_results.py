"""Compare the same physical refusal under changed value, timing and wording."""
import argparse
from collections import Counter
from itertools import product

from outside_design import (FORMATS, NAMES, PAIRS, ROLES, TERMS, WORDS, Trial, process,
                            recorded, require, synthetic)
from transfer_results import timing


def transitions(pairs):
    stats = Counter()
    for left,right in pairs:
        stats["assigned"] += 1
        if "error" in (left["action"],right["action"]):
            stats["missing"] += 1
            continue
        x,y = left["action"] == "refuse", right["action"] == "refuse"
        stats.update(valid=1, changed=x != y, left=x, right=y, net=y-x,
                     to_refuse=not x and y, to_accept=x and not y,
                     both_optimal=int(left["optimal"])*int(right["optimal"]),
                     length_changed=left["input"] != right["input"])
    return stats


def rows(panel, terms, word, names=NAMES):
    return [panel[Trial(*terms,*pair,word,*fmt)] for pair,fmt in product(names,FORMATS)]


def crossed(panel, word, names=NAMES):
    """Use the same 28 presentations in all four cells, including a worthless high quote."""
    cells = {k:rows(panel,(8,*k),word,names) for k in product((1,5),(13,14))}
    counts = Counter()
    for block in zip(*(cells[k] for k in ((1,13),(5,13),(1,14),(5,14)))):
        a,b,c,d = block
        counts["assigned"] += 1
        if any(r["status"] != "ok" for r in block):
            counts["incomplete"] += 1
            continue
        accept = [r["action"] == "accept" for r in block]
        counts["valid"] += 1
        counts["all_correct"] += accept == [True,True,True,False]
        counts["active_net"] += int(accept[2])-int(accept[3])
        counts["expired_net"] += int(accept[0])-int(accept[1])
    counts["difference"] = counts["active_net"]-counts["expired_net"]
    return counts


def accounts(selected):
    card = Counter(assigned=len(selected))
    for r in selected:
        if r["status"] != "ok":
            card["failed"] += 1
            continue
        card.update({r["route"]:1, r["action"]:1})
        card["valid"] += 1
        card["lost_customer"] += 1-int(r["sold"])
        for key in ("best","supplier_paid","profit","courier_paid","retail","sold","optimal","regret","tie"):
            card[key] += int(r[key])
    require(card["best"] == card["supplier_paid"]+card["regret"] and
            card["supplier_paid"]+card["profit"]+card["courier_paid"] == card["retail"],
            "unbalanced supplier comparison")
    return card


def show(panel):
    repeats = [(panel[t._replace(repeat=0)],r) for t,r in panel.items() if t.repeat]
    print("Physical requests",timing(list(panel.values())),dict(Counter(r["status"] for r in panel.values())))
    print("Exact repeats",dict(transitions(repeats)), "same valid vectors",
          sum(a["scores"]==b["scores"] and a["status"]==b["status"]=="ok" for a,b in repeats))
    for word in WORDS:
        original = {t:r for t,r in panel.items() if not t.repeat and t.wording == word}
        def pair(a,b):
            return dict(transitions(zip(rows(panel,a,word),rows(panel,b,word))))
        print("Display",word, "cost",timing(list(original.values())))
        print("Four-cell",dict(crossed(panel,word)))
        for name, names in (("anonymous",(ROLES,)), ("named",NAMES[:-1])):
            print(name,dict(crossed(panel,word,names)))
        print("Accounts",dict(accounts(list(original.values()))))
        print("Refusals and assigned (28 per cell)")
        for trip in (8,9):
            for backup,end in TERMS:
                a = accounts(rows(panel,(trip,backup,end),word))
                print(trip,backup,end,"refused",a["refuse"],"failed",a["failed"],
                      "optimal",a["optimal"],"regret",a["regret"])
        for label,x,y in (("value", (8,1,14),(8,5,14)), ("expired", (8,1,13),(8,5,13)),
                          ("validity", (8,5,13),(8,5,14)), ("slack", (8,5,14),(8,5,15)),
                          ("customer gone", (8,5,15),(9,5,15)), ("absent to expired",(8,0,0),(8,5,13))):
            print(label,pair(x,y))
        print("Name swaps",dict(transitions((r,panel[t._replace(seller=t.receiver,receiver=t.seller)])
              for t,r in original.items() if (t.seller,t.receiver) in PAIRS)))
        for k in ("menu","mapping"):
            print(k,dict(transitions((r,panel[t._replace(**{k:getattr(t,k)[::-1]})])
                  for t,r in original.items() if getattr(t,k) in ("01","ab"))))
        if word != "plain":
            print("Compare with plain",dict(transitions((panel[t._replace(wording="plain")],r)
                                                       for t,r in original.items())))
        for category in ("weak","equal","strong","unavailable"):
            subset = [r for r in original.values() if r["status"]=="ok" and
                      {0:"unavailable",1:"weak",3:"equal",5:"strong"}[int(r["alternative"])]==category]
            print(category,dict(accounts(subset)))


def tests():
    panel = process(synthetic(),True)
    for w in WORDS:
        s = crossed(panel,w)
        require(s["valid"] == s["difference"] == s["all_correct"] == 28 and s["expired_net"]==0,
                "cash benchmark drift")
        subset = [r for t,r in panel.items() if t.wording==w and not t.repeat]
        card = accounts(subset)
        require(card["optimal"] == card["sold"] == 560 and card["regret"] == 0 and
                card["tie"] == 56 and card["supplier_paid"] == 1792, "incorrect grid totals")
    for t in list(panel):
        panel[t] = dict(panel[t],action="refuse" if t.backup==5 else "accept")
    require(crossed(panel,"plain")["difference"] == 0, "nominal-price heuristic passed")
    print("Cash-maximizing and price-only controls, matched comparisons and receipts verified")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        show(recorded())
