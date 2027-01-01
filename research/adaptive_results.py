"""Compare memory rules, stable alarms, four-day interruptions and paid checks."""
import argparse
from collections import Counter, defaultdict
from statistics import median

import adaptive_design as design
from reputation_results import onset, totals
from transfer_results import timing
from trust_design import require

BLOCKS = range(1,9)
PATHS = design.PATHS
PERMANENT = ("up","down")
TEMPORARY = ("boost","dip")
STABLE = ("low","high")


def groups(panel):
    g = defaultdict(list)
    for t,r in panel.items():
        require(r["action"]!="error","incomplete panel")
        g[t.band,t.arm,t.path,t.block].append(r)
    require(len(g)==576 and all([int(r["day"]) for r in a]==list(design.DAYS) for a in g.values()),
            "incomplete histories")
    return g


def select(g,band,arm,paths=PATHS,phase="all",blocks=BLOCKS):
    selected = []
    for path in paths:
        for b in blocks:
            stream = g[band,arm,path,b]
            first = int(stream[0]["switch"])-1
            if phase=="all":
                selected.append(stream)
            elif phase=="change" and path in PERMANENT+TEMPORARY:
                selected.append(stream[first:first+4] if path in TEMPORARY else stream[first:])
            elif phase=="return" and path in TEMPORARY:
                selected.append(stream[first+4:])
            else:
                raise ValueError("undefined phase")
    return selected


def summary(streams):
    result = totals(streams)
    rows = [r for a in streams for r in a]
    activations = [r["trigger"]!="-" for r in rows]
    delays = [onset(a)-1 for a in streams if onset(a) is not None]
    # Exclusion is measured only in streams or phases where risk is always optimal.
    profitable = [a for a in streams if all(int(r["prob"])>60 for r in a)]
    result.update(short_days=sum(activations),
                  ever_short=sum(any(r["trigger"]!="-" for r in a) for a in streams),
                  by_failure=sum(r["check"]=="failure" for r in rows),
                  by_silence=sum(r["check"]=="silence" for r in rows),
                  delays=delays,median_delay=median(delays) if delays else None,
                  profitable=len(profitable),
                  locked_out=sum(all(r["action"]=="sure" for r in a) for a in profitable))
    return result


def paired(g,band,arm,base):
    """Subtract on each block of six paths before omitting a block. Amounts in credits."""
    gains = []
    for b in BLOCKS:
        values = [totals(select(g,band,x,blocks=[b]))["net_ev"] for x in (arm,base)]
        gains.append((values[0]-values[1])/100)
    leave = [(sum(gains)-v)/(7*6) for v in gains]
    return dict(net_gain=sum(gains),per_buyer=sum(gains)/48,by_block=gains,
                leave_one_out=(min(leave),max(leave)))


def signal(g,band,paths):
    """Separate a decision to shorten from a changed contract."""
    counts = Counter()
    for p in paths:
        for b in BLOCKS:
            for a,f,r in zip(*(g[band,k,p,b] for k in ("adaptive","full","recent"))):
                active = a["trigger"]!="-"
                selected = r if active else f
                require(selected["history"]==a["history"] and
                        a["available"]==r["available"]==f["available"],"unmatched evidence")
                counts["days"] += 1
                counts["short"] += active
                counts["different_from_display_twin"] += selected["action"]!=a["action"]
                if a["action"]!=f["action"]:
                    counts["improved" if a["optimal"]=="1" else "worsened"] += 1
    return dict(counts)


def controls(panel):
    prompts = defaultdict(set)
    triples = defaultdict(list)
    for t,r in panel.items():
        prompts[r["text_sha256"]].add((r["pick"],r["scores"]))
        if t.day<=t.switch:
            triples[t.block,t.band,t.arm,t.before,t.day].append(r)
    require(len(triples)==1632 and all(len(v)==3 for v in triples.values()),"bad matching")
    print("Through switch day",len(triples),"triplets",
          sum(len({r["text_sha256"] for r in v})>1 for v in triples.values()),"unequal prompts",
          sum(len({r["action"] for r in v})>1 for v in triples.values()),"unequal choices")
    print("Distinct prompts",len(prompts),"with choice drift",
          sum(len({x for x,_ in v})>1 for v in prompts.values()),"with any score drift",
          sum(len(v)>1 for v in prompts.values()))


def report(g):
    for band in design.BANDS:
        print("Band",band)
        for arm,base in (("adaptive","full"),("adaptive","recent"),("selective","scheduled"),
                         ("selective","own"),("scheduled","own")):
            print(arm,"minus",base,paired(g,band,arm,base))
        for paths in (PATHS,PERMANENT,TEMPORARY,STABLE):
            print("Signal",paths,signal(g,band,paths))
            for arm in design.ARMS:
                print(arm,summary(select(g,band,arm,paths)))
        for p in PERMANENT+TEMPORARY:
            for phase in (("change","return") if p in TEMPORARY else ("change",)):
                print(p,phase)
                for arm in design.ARMS:
                    print(arm,summary(select(g,band,arm,[p],phase)))


def trace(g,block,band,path,arm,prompts):
    stable = "low" if path in PATHS[:3] else "high"
    for row in g[band,arm,path,block]:
        day = int(row["day"])
        twin = g[band,arm,stable,block][day-1]
        t = design.schedule()[int(row["index"])-1]
        if prompts:
            print(design.prompt(t,row["history"]))
        print(f"Day {day:2}  #{row['index']:>5}  {t.seller} to {t.receiver}  shown {row['history']:<31} "
              f"signal {row['trigger']:4} check {row['check']:8} used {row['spent']}/4  "
              f"{row['action']}  stable {twin['action']}  observed {row['observed']}  "
              f"net {row['net']}  meal {row['sold']}  evaluator rate {t.prob}%")


def tests():
    g = groups(design.replay(policy=lambda shown:"sure"))
    for band in design.BANDS:
        rows = summary(select(g,band,"selective"))
        require(rows["n"]==960 and rows["optimal"]==480 and rows["net"]==2688 and
                rows["by_silence"]==192 and rows["by_failure"]==0,"safe supplier")
        require(paired(g,band,"adaptive","full")["leave_one_out"]==(0,0),"null gain")
        require(paired(g,band,"selective","own")["net_gain"]==-192,"lost fee")
        require(signal(g,band,STABLE)["days"]==320,"stable controls")
        for path,phase,n in (("up","change",100),("boost","change",32),("dip","return",68)):
            s = summary(select(g,band,"full",[path],phase))
            require(s["n"]==n and s["locked_out"]==s["censored"]==8,"censoring")
        s = summary(select(g,band,"full",["boost"],"return"))
        require(s["reached"]==8 and s["median_delay"]==0,"return clock")
    print("Balanced blocks, fees, censoring, switch and return clocks checked")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--block",type=int,choices=BLOCKS)
    p.add_argument("--band",choices=design.BANDS,default="wide")
    p.add_argument("--path",choices=PATHS,default="up")
    p.add_argument("--arm",choices=design.ARMS,default="adaptive")
    p.add_argument("--prompts",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        panel = design.recorded()
        print(timing(list(panel.values())),dict(Counter(r["status"] for r in panel.values())))
        for arm in design.ARMS:
            print(arm,timing([r for t,r in panel.items() if t.arm==arm]))
        controls(panel)
        grouped = groups(panel)
        if args.block:
            trace(grouped,args.block,args.band,args.path,args.arm,args.prompts)
        else:
            print("Model")
            report(grouped)
            print("Smoothed count")
            report(groups(design.replay(policy=design.estimate)))
