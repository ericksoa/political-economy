"""Separate failure age and list position. Reconcile five independent market paths."""
import argparse
from collections import Counter, defaultdict
from statistics import mean

import recency_design as design
from curiosity_results import access, totals
from transfer_results import timing
from trust_design import require

BLOCKS = tuple(range(1,9))
RANKS = range(1,6)
TARGET = {"lookup":"sure", "probe":"buy"}


def cube(calls,kind):
    cases = [r for r in calls if r["kind"]==kind and r["repeat"]=="0"]
    data = {(int(r["block"]),int(r["failure"]),r["order"]):int(r["answer"]==TARGET[kind])
            for r in cases}
    require(len(cases)==len(data)==4800,"incomplete isolation")
    return data


def matrix(data):
    result = [[0]*5 for _ in RANKS]
    size = Counter()
    for (b,f,order),pick in data.items():
        slot = order.index(str(f))
        result[f-1][slot] += pick
        size[b,f,slot] += 1
    require(len(size)==200 and set(size.values())=={24},"unbalanced cells")
    return result


def pairs(data,axis):
    """Oldest versus newest at fixed slot, or first versus last at fixed date."""
    require(axis in ("date","slot"),"axis")
    out = []
    for (b,f,order),first in data.items():
        if axis=="date" and f==1:
            second = data[b,5,order.translate(str.maketrans("15","51"))]
        elif axis=="slot" and order[0]==str(f):
            second = data[b,f,order[-1]+order[1:4]+order[0]]
        else:
            continue
        out.append((b,first,second))
    require(Counter(b for b,_,_ in out)=={b:120 for b in BLOCKS},"pairing gap")
    return out


def compare(data):
    result = {}
    by_axis = []
    for axis in ("date","slot"):
        contrasts = pairs(data,axis)
        contrib = [sum(y-x for b,x,y in contrasts if b==k) for k in BLOCKS]
        leave = [(sum(contrib)-v)*100/840 for v in contrib]
        by_axis.append(contrib)
        result[axis] = dict(first=sum(x for _,x,_ in contrasts),last=sum(y for _,_,y in contrasts),
                            toward=sum(x<y for _,x,y in contrasts),away=sum(x>y for _,x,y in contrasts),
                            net_pp=sum(contrib)*100/960,blocks=contrib,omit=(min(leave),max(leave)))
    # Keep the sign. A negative positional effect is not evidence of no presentation effect.
    diff = [a-b for a,b in zip(*by_axis)]
    leave = [(sum(diff)-x)*100/840 for x in diff]
    result["date_minus_slot"] = dict(net_pp=sum(diff)*100/960,omit=(min(leave),max(leave)))
    return result


def variation(data):
    by_history = defaultdict(set)
    within_cell = defaultdict(set)
    for (b,f,order),pick in data.items():
        by_history[b,f].add(pick)
        within_cell[b,f,order.index(str(f))].add(pick)
    return (sum(len(v)>1 for v in by_history.values()),sum(len(v)>1 for v in within_cell.values()))


def controls(calls,kind,data):
    plain = [r for r in calls if r["kind"]=="plain_"+kind and r["repeat"]=="0"]
    require(len(plain)==40,"plain count")
    return dict(plain=[sum(r["answer"]==TARGET[kind] for r in plain if int(r["failure"])==f)
                       for f in RANKS],
                forward=[sum(data[b,f,design.FORWARD] for b in BLOCKS) for f in RANKS],
                reverse=[sum(data[b,f,design.REVERSE] for b in BLOCKS) for f in RANKS])


def markets(rows):
    g = defaultdict(list)
    for r in rows:
        g[int(r["block"]),r["path"],r["arm"]].append(r)
    require(len(g)==240 and all([int(r["day"]) for r in a]==list(design.DAYS) for a in g.values()),
            "market gap")
    return g


def collect(g,arm,paths=design.PATHS,blocks=BLOCKS):
    return [r for b in blocks for p in paths for r in g[b,p,arm]]


def divergence(g,arm):
    """The first differing action can precede a different history. Count it once per path."""
    first = Counter()
    for b in BLOCKS:
        for path in design.PATHS:
            for a,r in zip(g[b,path,"forward"],g[b,path,arm]):
                require((a["prior"],a["remaining"],a["prob"],a["draw"])==
                        (r["prior"],r["remaining"],r["prob"],r["draw"]),"unequal starting state")
                if a["decision"]!=r["decision"]:
                    first["quote"] += 1
                    break
                if a["action"]!=r["action"]:
                    first["contract"] += 1
                    break
            else:
                first["unchanged"] += 1
    return dict(first)


def market_delta(g,arm):
    gains = []
    for b in BLOCKS:
        new,old = (totals(collect(g,k,blocks=[b])) for k in (arm,"forward"))
        gains.append((new["net_ev"]-old["net_ev"])/100)
    leave = [(sum(gains)-v)/42 for v in gains]
    return dict(blocks=gains,per_relationship=mean(gains)/6,omit=(min(leave),max(leave)))


def report(rows,calls):
    print("All",timing(calls),Counter(r["status"] for r in calls))
    for kind in ("contract","quote","lookup","probe","plain_lookup","plain_probe"):
        print(kind,timing([r for r in calls if r["kind"]==kind]))
    if any(r["status"]!="ok" for r in calls):
        raise SystemExit("Incomplete. Withhold results.")
    seen = defaultdict(set)
    for r in calls:
        seen[r["text_sha256"]].add((r["answer"],r["scores"]))
    print("Distinct",len(seen),"choice drift",sum(len({x for x,_ in v})>1 for v in seen.values()),
          "score drift",sum(len(v)>1 for v in seen.values()))
    repeats = list(zip(calls[-9760:-9680],calls[-80:]))
    require(all(a["text_sha256"]==b["text_sha256"] and b["repeat"]=="1" for a,b in repeats),"repeat drift")
    print("Repeated action matches",sum(a["answer"]==b["answer"] for a,b in repeats),
          "score matches",sum(a["scores"]==b["scores"] for a,b in repeats))
    for kind in TARGET:
        data = cube(calls,kind)
        print(kind,TARGET[kind],"counts per 192, oldest to newest rows, first to last columns")
        for line in matrix(data):
            print(line)
        print(compare(data))
        print("Varying histories / 40 and varying cells / 200",variation(data))
        print(controls(calls,kind,data))
    g = markets(rows)
    for arm in design.ARMS:
        group = collect(g,arm)
        print(arm,totals(group),access(group))
        print("First divergence",divergence(g,arm),market_delta(g,arm))
        for p in design.PATHS:
            print(arm,p,totals(collect(g,arm,[p])))


def tests():
    for target in ("date","slot","constant"):
        data = {(b,f,p):int((target=="date" and f==5) or (target=="slot" and p[-1]==str(f)))
                for b in BLOCKS for f in RANKS for p in design.ORDERS}
        require(sum(map(sum,matrix(data)))==(0 if target=="constant" else 960),"margin")
        result = compare(data)
        for axis in ("date","slot"):
            expected = 100 if axis==target else 0
            require(result[axis]["net_pp"]==expected and result[axis]["omit"]==(expected,expected),
                    "confounded date and position")
        require(variation(data)==((40,0) if target=="slot" else (0,0)),"other entries")
    rows,calls = design.replay(design.synthetic(),True)
    g = markets(rows)
    for arm in design.ARMS:
        require(divergence(g,arm)=={"unchanged":48} and market_delta(g,arm)["per_relationship"]==0,
                "synthetic order leak")
    for k in TARGET:
        data = cube(calls,k)
        controls(calls,k,data)
        matrix(data)
    print("Pure date, pure position, constant answers, repeated controls and order-neutral markets checked")


def trace(rows,calls,args):
    if args.order:
        require(args.order in design.ORDERS,"use each of 12345 once")
        for r in calls:
            if (r["kind"] in TARGET and int(r["block"])==args.block and r["order"]==args.order
                    and int(r["failure"])==args.failure and r["repeat"]=="0"):
                print(r["kind"],"#"+r["index"],r["shown"],"->",r["answer"])
                if args.prompts:
                    print(design.question(args.block,r["kind"],r["shown"],11,r["remaining"]))
        return
    for r in markets(rows)[args.block,args.path,args.arm]:
        for key in ("quote_id","contract_id"):
            if r[key]=="-":
                continue
            c = calls[int(r[key])-1]
            if args.prompts:
                print(design.question(args.block,c["kind"],c["shown"],int(c["day"]),c["remaining"]))
            print(f"Day {r['day']:>2}  #{c['index']:>5}  {c['kind']:8}  {c['shown']}  {c['answer']}")
        print("Receipt",r["receipt"],"fee",r["fee"],"net",r["net"],"meal",r["sold"])


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--block",type=int,choices=BLOCKS)
    p.add_argument("--arm",choices=design.ARMS,default="forward")
    p.add_argument("--path",choices=design.PATHS,default="up")
    p.add_argument("--order",help="show an isolated dated comparison in this permutation")
    p.add_argument("--failure",type=int,choices=RANKS,default=5)
    p.add_argument("--prompts",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        rows,calls = design.recorded()
        if args.block:
            trace(rows,calls,args)
        else:
            report(rows,calls)
