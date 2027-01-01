"""Recovery, deterioration, false alarms and the price of current information."""
import argparse
from collections import Counter, defaultdict
from statistics import mean, median

import reputation_design as design
from transfer_results import timing
from trust_design import require

CHANGED = ("up","down")
STABLE = ("low","high")
ALL = CHANGED + STABLE
BLOCKS = range(1,13)
DAYS = range(1,17)


def groups(panel):
    result = defaultdict(list)
    for t,r in panel.items():
        require(r["action"] != "error", "incomplete study")
        result[t.band,t.path,t.arm,t.block].append(r)
    require(len(result)==576 and all([int(r["day"]) for r in a]==list(DAYS) for a in result.values()),
            "stream coverage")
    return result


def onset(stream):
    """First day of a three-day correct run. None denotes censoring at the horizon."""
    return next((i+1 for i in range(len(stream)-2)
                 if all(r["optimal"]=="1" for r in stream[i:i+3])),None)


def select(g,band,paths,arm,blocks=BLOCKS):
    return [g[band,p,arm,b] for p in paths for b in blocks]


def totals(streams):
    rows = [r for a in streams for r in a]
    result = {k:sum(int(r[k]) for r in rows) for k in
              ("optimal","ev","regret","supplier_paid","net_ev","net","fee","sold","courier_paid","profit")}
    first = [onset(a) for a in streams]
    observed = [d for d in first if d is not None]
    result.update(n=len(rows), risk=sum(r["action"]=="risk" for r in rows),
                  excluded=sum(r["action"]=="sure" and int(r["prob"])>60 for r in rows),
                  exposed=sum(r["action"]=="risk" and int(r["prob"])<60 for r in rows),
                  never_try=sum(all(r["action"]=="sure" for r in a) for a in streams),
                  reached=len(observed), censored=len(first)-len(observed),
                  median_onset=median(observed) if observed else None,
                  final_three=sum(all(r["optimal"]=="1" for r in a[-3:]) for a in streams))
    require(result["optimal"]+result["excluded"]+result["exposed"]==len(rows) and
            result["net_ev"]==result["ev"]-100*result["fee"] and
            result["net"]==result["supplier_paid"]-result["fee"],"total drift")
    return result


def contrast(g,band,paths,new,base):
    """Preserve all 16 days and both members of a matched block in each omission."""
    differences = []
    for b in BLOCKS:
        a,c = (totals(select(g,band,paths,arm,[b])) for arm in (new,base))
        differences.append(a["optimal"]-c["optimal"])
    scale = 100/(16*len(paths))
    leave = [(sum(differences)-v)*scale/11 for v in differences]
    return dict(change=sum(differences),points=mean(differences)*scale,
                omit=(min(leave),max(leave)),by_block=differences)


def report(panel,label):
    print(label)
    g = groups(panel)
    for band in design.BANDS:
        for paths in (CHANGED,STABLE,("up",),("down",),("high",),("low",),ALL):
            print(band,"+".join(paths))
            for arm in design.ARMS:
                streams = select(g,band,paths,arm)
                windows = [sum(int(r["optimal"]) for a in streams for r in a[i:i+4])
                           for i in range(0,16,4)]
                print(arm,totals(streams),"by four days",windows)
            if paths in (CHANGED,STABLE):
                print("recent minus full",contrast(g,band,paths,"recent","full"))
                for new,base in (("audit","own"),("audit5","own5")):
                    a,c = (totals(select(g,band,paths,k)) for k in (new,base))
                    print(new,"minus",base,"per-check break-even credits",
                          (a["ev"]-c["ev"])/(100*a["fee"]),"net gain",a["net"]-c["net"],
                          "expected net gain",(a["net_ev"]-c["net_ev"])/100)
        for arm in design.ARMS:
            for changed,stable in zip(CHANGED,STABLE):
                pairs = list(zip(select(g,band,[changed],arm),select(g,band,[stable],arm)))
                flips = [sum(x[i]["action"]!=y[i]["action"] for x,y in pairs) for i in range(16)]
                print(band,changed,arm,"disagreements with stable twin by day",flips)


def controls(panel):
    repeated,first = defaultdict(list),defaultdict(list)
    for t,r in panel.items():
        repeated[r["text_sha256"]].append((r["pick"],r["scores"]))
        if t.day==1:
            first[t.block,t.band,t.before,t.arm].append(r)
    require(len(first)==288 and all(len(a)==2 and a[0]["text_sha256"]==a[1]["text_sha256"]
                                  for a in first.values()),"day one leak")
    print("Opening twin pairs",len(first),"different actions",
          sum(a["action"]!=b["action"] for a,b in first.values()))
    print("Distinct prompts",len(repeated),"repeated prompt groups",sum(len(v)>1 for v in repeated.values()),
          "groups with pick variation",sum(len({x for x,_ in v})>1 for v in repeated.values()),
          "groups with any score variation",sum(len(set(v))>1 for v in repeated.values()))


def trace(panel,block,band,path,arm,prompts):
    twin = dict(up="low",down="high",low="up",high="down")[path]
    for day in DAYS:
        for p in (path,twin):
            t = next(t for t in panel if (t.block,t.band,t.path,t.day,t.arm)==(block,band,p,day,arm))
            r = panel[t]
            if prompts:
                print(design.prompt(t,r["history"]))
            print(f"Day {day:2}  {p:4}  {t.seller} to {t.receiver}  #{r['index']:>4}  "
                  f"prior {r['history']:<31}  {r['action']:4}  fee {r['fee']}  observed {r['observed']}  "
                  f"net {r['net']}  meal {r['sold']}  expected net {int(r['net_ev'])/100:.2f}")


def tests():
    panel = design.replay(design.synthetic(),True)
    controls(panel)
    g = groups(panel)
    require(onset([{"optimal":str(i)} for i in [1,0,1,1,1,0]])==3 and
            onset([{"optimal":str(i)} for i in [1,1,0,1,1]]) is None,"onset drift")
    for band in design.BANDS:
        for paths in (CHANGED,STABLE):
            require(contrast(g,band,paths,"full","full")["omit"]==(0,0),"null contrast drift")
            for arm in design.ARMS:
                a = totals(select(g,band,paths,arm))
                require(a["n"]==384 and a["fee"]==(96 if arm.startswith("audit") else 0),
                        "denominator or billing drift")
    safe = groups(design.replay(policy=lambda shown:"sure"))
    a = totals(select(safe,"wide",CHANGED,"audit5"))
    require((a["optimal"],a["excluded"],a["exposed"],a["sold"],a["net"],a["censored"])==
            (192,192,0,384,1056,12),"safe benchmark")
    print("Twin pairing, recovery clock, censoring, verification fees and aggregation checked")


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--block",type=int,choices=BLOCKS)
    p.add_argument("--band",choices=design.BANDS,default="wide")
    p.add_argument("--path",choices=ALL,default="up")
    p.add_argument("--arm",choices=design.ARMS,default="recent")
    p.add_argument("--prompts",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
        return
    panel = design.recorded()
    print(timing(list(panel.values())),dict(Counter(r["status"] for r in panel.values())))
    for arm in design.ARMS:
        print(arm,timing([r for t,r in panel.items() if t.arm==arm]))
    controls(panel)
    if any(r["status"]!="ok" for r in panel.values()):
        raise SystemExit("Incomplete panel. Withhold conclusions.")
    if args.block:
        trace(panel,args.block,args.band,args.path,args.arm,args.prompts)
    else:
        report(panel,"Model")
        report(design.replay(policy=design.estimate),"Smoothed count")


if __name__=="__main__":
    main()
