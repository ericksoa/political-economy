"""What did the extra question cost? Separate path earnings from one-decision diagnostics."""
import argparse
from collections import Counter, defaultdict
from statistics import mean

import curiosity_design as design
from transfer_results import timing
from trust_design import require

BLOCKS = range(1,9)
PROFILES = ("agent","p1b2","p2b2","p2b4")


def subset(rows,band,arm,paths=design.PATHS):
    return [r for r in rows if r["band"]==band and r["arm"]==arm and r["path"] in paths]


def totals(rows):
    out = {k:sum(int(r[k]) for r in rows) for k in
           ("optimal","supplier_paid","fee","ev","net_ev","net","sold","courier_paid","profit")}
    out.update(n=len(rows),asked=sum(r["quote_id"]!="-" for r in rows),
               bought=sum(r["receipt"]!="-" for r in rows),
               empty=sum(r["decision"]=="empty" for r in rows),
               excluded=sum(int(r["prob"])>60 and r["action"]=="sure" for r in rows),
               exposed=sum(int(r["prob"])<60 and r["action"]=="risk" for r in rows))
    require(out["net_ev"]==out["ev"]-100*out["fee"] and
            out["sold"]*8==out["net"]+out["fee"]+out["courier_paid"]+out["profit"] and
            out["optimal"]+out["excluded"]+out["exposed"]==len(rows),"unbalanced group")
    return out


def paired(rows,band,base):
    gains = []
    for block in BLOCKS:
        group = [r for r in rows if int(r["block"])==block]
        a,b = (subset(group,band,k) for k in ("agent",base))
        require(len(a)==len(b)==120,"missing matched paths")
        gains.append((totals(a)["net_ev"]-totals(b)["net_ev"])/100)
    leave = [(sum(gains)-v)/42 for v in gains]
    return dict(gain=sum(gains),blocks=gains,per_relationship=mean(gains)/6,
                omission_range=(min(leave),max(leave)))


def access(rows):
    """Profitable intervals after a lasting improvement and after a temporary fall ends."""
    result = {}
    for path,offset in (("up",0),("dip",4)):
        intervals = [[r for r in rows if int(r["block"])==b and r["path"]==path and
                      int(r["day"])>=int(r["switch"])+offset] for b in BLOCKS]
        first = [next((i for i,r in enumerate(a) if r["action"]=="risk"),None) for a in intervals]
        result[path] = dict(no_offer=first.count(None),delays=first,
                            offers=sum(r["action"]=="risk" for a in intervals for r in a),
                            meals=sum(int(r["sold"]) for a in intervals for r in a))
    return result


def probes(calls):
    contracts = {(r["block"],r["history"]):r["answer"] for r in calls if r["kind"]=="lookup"}
    quotes = {(r["block"],r["history"],int(r["day"]),int(r["price"]),int(r["remaining"])):r["answer"]
              for r in calls if r["kind"]=="probe"}
    require(len(contracts)==256 and len(quotes)==2048,"incomplete isolated panel")
    return contracts,quotes


def alternatives(contracts,b,h):
    skip = contracts[b,h]
    paid = contracts[b,h[1:]+"P"]
    failed = contracts[b,h[1:]+"F"]
    return skip,paid,failed


def sensitivity(contracts,quotes):
    groups = defaultdict(Counter)
    for (b,h,d,p,m),result in quotes.items():
        skip,paid,failed = alternatives(contracts,b,h)
        tag = "conditional" if paid!=failed else "same" if paid==skip else "shift"
        groups[d,p,m][result] += 1
        groups[d,p,m][tag] += 1
        groups[d,p,m][tag+"_buy"] += result=="buy"
    return {k:dict(v) for k,v in sorted(groups.items())}


def changes(quotes):
    """Pair the exact same prior record, timing, menu and labels before changing one input."""
    out = {}
    for axis,lo,hi in ((2,2,20),(3,1,2),(4,2,4)):
        pairs = Counter()
        for k,v in quotes.items():
            if k[axis]==lo:
                other = k[:axis]+(hi,)+k[axis+1:]
                pairs[v+"_"+quotes[other]] += 1
        require(sum(pairs.values())==1024,"bad pairs")
        out[("day","price","remaining")[axis-2]]=dict(pairs)
    return out


def immediate(rows,contracts):
    """Matched one-step comparison. No substitution for the live multi-day ledger."""
    c = Counter()
    for r in rows:
        if r["quote_id"]=="-":
            continue
        skip,p,f = alternatives(contracts,r["block"],r["prior"])
        tag = "conditional" if p!=f else "same" if p==skip else "shift"
        c[tag] += 1
        if r["decision"]!="buy":
            continue
        c[tag+"_buy"] += 1
        c["fee"] += int(r["fee"])
        c["terminal"] += r["day"]=="20"
        pre = 300 if skip=="sure" else int(r["risky_ev"])
        gain = int(r["ev"])-pre
        c["helped" if gain>0 else "hurt" if gain<0 else "unchanged"] += 1
        c["gross"] += gain
        c["net"] += gain-100*int(r["fee"])
        c["covered_today"] += gain>=100*int(r["fee"])
    return dict(c)


def controls(trades,calls,contracts):
    repeated = defaultdict(set)
    for r in calls:
        repeated[r["text_sha256"]].add((r["pick"],r["scores"]))
    print("distinct prompts",len(repeated),"choice drift",sum(len({a for a,_ in s})>1 for s in repeated.values()),
          "score drift",sum(len(s)>1 for s in repeated.values()))
    return sum(r["action"]!=contracts[r["block"],r["history"]] for r in trades)


def report(trades,calls):
    print("Status",Counter(r["status"] for r in calls))
    for kind in ("contract","quote","probe","lookup"):
        print(kind,timing([r for r in calls if r["kind"]==kind]))
    if any(r["status"]!="ok" for r in calls):
        raise SystemExit("Incomplete. No conclusions.")
    contracts,quotes = probes(calls)
    drift = controls(trades,calls,contracts)
    print("Contract lookup discrepancies",drift)
    for band in design.BANDS:
        for base in ("own","scheduled","selective"):
            print(band,"agent minus",base,paired(trades,band,base))
        for arm in (design.ARMS if band=="wide" else design.ARMS[:4]):
            rows = subset(trades,band,arm)
            print(band,arm,totals(rows),access(rows))
            for paths in (("up","down"),("boost","dip"),("low","high")):
                print(band,arm,paths,totals(subset(rows,band,arm,paths)))
            if arm in PROFILES:
                print(band,arm,"terminal",totals([r for r in rows if r["day"]=="20"]))
                if not drift:
                    print(band,arm,"immediate in hundredths",immediate(rows,contracts))
    print("Controlled transitions",changes(quotes))
    for k,v in sensitivity(contracts,quotes).items():
        print("Isolated",k,v)


def trace(rows,block,path,show):
    for r in rows:
        if int(r["block"])!=block or r["path"]!=path:
            continue
        if show:
            if r["quote_id"]!="-":
                print(design.quote(block,r["prior"],r["day"],r["price"],r["remaining"]))
            t = design.schedule()[int(r["trade"])-1]
            print(design.prompt(t,r["history"]))
        print(f"Day {r['day']:>2} {r['seller']} to {r['receiver']}  before {r['prior']}  "
              f"left {r['remaining']}  quote #{r['quote_id']} {r['decision']}  fee {r['fee']}  "
              f"revealed {r['receipt']}  contract #{r['contract_id']} {r['history']} {r['action']}  "
              f"net {r['net']} meal {r['sold']}  evaluator probability {r['prob']}%")


def tests():
    rows,calls = design.replay(design.synthetic(),True)
    contract,q = probes(calls)
    require(len(changes(q))==3 and len(sensitivity(contract,q))==8,"test factorial")
    for band in design.BANDS:
        a = totals(subset(rows,band,"agent"))
        b = totals(subset(rows,band,"own"))
        require(a["n"]==b["n"]==960 and a["fee"]==192 and b["fee"]==0,"cost")
        require(paired(rows,band,"own")["gain"]==(a["net_ev"]-b["net_ev"])/100,"pairing")
        require(len(access(subset(rows,band,"agent"))["up"]["delays"])==8,"recovery")
    r = dict(block="1",prior="FFPPP",decision="buy",quote_id="1",fee="2",day="20",
             risky_ev="450",ev="450")
    result = immediate([r],{("1","FFPPP"):"sure",("1","FPPPP"):"risk",("1","FPPPF"):"sure"})
    require(result["net"]==-50 and result["conditional_buy"]==1 and result["terminal"]==1,
            "last-day ceiling")
    print("Paired results, check fees, repricing and terminal value checked")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--block",type=int,choices=BLOCKS)
    p.add_argument("--band",choices=design.BANDS,default="wide")
    p.add_argument("--path",choices=design.PATHS,default="up")
    p.add_argument("--arm",choices=design.ARMS,default="agent")
    p.add_argument("--prompts",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        rows,calls = design.recorded()
        if args.block:
            panel = subset(rows,args.band,args.arm)
            if not panel:
                p.error("Additional price and allowance arms exist only in the wide comparison")
            trace(panel,args.block,args.path,args.prompts)
        else:
            report(rows,calls)
