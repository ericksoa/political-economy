"""Matched meal deliveries, fiscal cost and household effects over a fixed queue."""
import argparse
from collections import Counter
from fractions import Fraction as F
import json
from itertools import product

import mealpolicy_design as d
from transfer_results import timing
from trust_design import require

SETS = {"primary":d.MARKETS[:8],"held":d.MARKETS[8:]}
COMPARISONS = (("none","check"),("none","bonus"),("check","bonus"))
MONEY = ("spent","supplier","courier","shop","family")
FIELDS = ("active","checks","meals",*MONEY)


def panel(calls,rows):
    require(len(calls)==9296 and all(r["status"]=="ok" for r in calls),"incomplete requests")
    by_case = {t:r for t,r in zip(d.schedule(),calls) if not t.repeat}
    data = {}
    recorded = {(int(r["market"]),int(r["order"]),r["unit"],r["arm"]):r for r in rows}
    require(len(recorded)==len(rows)==3072,"incomplete ledger")
    for m,u,a in product(d.MARKETS,d.UNITS,d.ARMS):
        for n,ex in enumerate(d.expectations(by_case,m,u,a),1):
            row = recorded[m,n,u,a]
            require(all(f"{float(v):.10f}"==row["ex_"+k] for k,v in ex.items()),"expectation drift")
            path = dict(active=int(row["reserve"]),checks=int(row["fee"]),meals=int(row["delivered"]),
                        close=int(row["close"]),**{k:int(row[k]) for k in MONEY})
            data[m,n,u,a] = {"expected":ex,"draw":path,"row":row}
    return data


def summarize(data,markets,u,kind):
    arms = {}
    deltas = {}
    budget = d.BUDGET*len(markets)
    for a in d.ARMS:
        total = Counter()
        for m in markets:
            for n in d.SLOTS:
                x = data[m,n,u,a][kind]
                for k in FIELDS:
                    total[k] += x[k]
                total["first" if n<=16 else "last"] += x["meals"]
                if n==32:
                    total["left"] += x["close"]
        require(total["spent"]+total["left"]==budget and total["spent"]<=total["active"]
                and total["family"]==8*total["meals"]
                and total["family"]+total["spent"]==total["supplier"]+total["courier"]+
                    total["shop"]+total["checks"],"aggregate balance")
        arms[a] = dict(total)
    for a,b in COMPARISONS:
        gains = losses = 0
        by_market = {}
        for m in markets:
            pairs = [data[m,n,u,b][kind]["meals"]-data[m,n,u,a][kind]["meals"] for n in d.SLOTS]
            by_market[m] = sum(pairs)
            gains += sum(v>0 for v in pairs)
            losses += sum(v<0 for v in pairs)
        delta = arms[b]["meals"]-arms[a]["meals"]
        require(delta==sum(by_market.values()),"paired delta")
        cost = arms[b]["spent"]-arms[a]["spent"]
        omit = [delta-v for v in by_market.values()]
        deltas[a+"_"+b] = dict(meals=delta,cost=cost,gained=gains,lost=losses,
              same=32*len(markets)-gains-losses,markets=by_market,omit=[min(omit),max(omit)],
              first=arms[b]["first"]-arms[a]["first"],last=arms[b]["last"]-arms[a]["last"],
              cost_per_extra=F(cost)/delta if delta>0 and a=="none" else None)
    leader = max(d.ARMS,key=lambda a:arms[a]["meals"])
    if sum(arms[a]["meals"]==arms[leader]["meals"] for a in d.ARMS)>1:
        leader = "tie"
    return dict(budget=budget,arms=arms,contrasts=deltas,leader=leader,
                bonus_passes=leader=="bonus")


def sensitivity(data,markets):
    """Compare reached decisions in each monetary format on the shared draw."""
    arms = {}
    for arm in d.ARMS:
        tally = Counter()
        for m,n in product(markets,d.SLOTS):
            a,b = (data[m,n,u,arm] for u in d.UNITS)
            x,y = a["row"],b["row"]
            tally["reached_buy"] += x["decision"]!=y["decision"]
            tally["reached_contract"] += x["action"]!=y["action"]
            tally["funding"] += x["active"]!=y["active"]
            tally["served"] += x["delivered"]!=y["delivered"]
        arms[arm] = dict(tally)
    return arms


def report(calls,rows):
    data = panel(calls,rows)
    pairs = list(zip(calls[:80],calls[-80:]))
    require(all(x["text_sha256"]==y["text_sha256"] for x,y in pairs),"repeat mismatch")
    usage = {"all":timing(calls)}
    for name in (*d.STAGES,"repeat"):
        usage[name] = timing([r for r in calls if ("repeat" if r["repeat"]=="1" else r["stage"])==name])
    result = dict(usage=usage,repeats={k:sum(x[k]==y[k] for x,y in pairs) for k in ("answer","scores")})
    for tag,markets in SETS.items():
        result[tag] = {u:{kind:summarize(data,markets,u,kind) for kind in ("expected","draw")}
                       for u in d.UNITS}
        result[tag]["sensitivity"] = sensitivity(data,markets)
    winners = [result[tag][u]["expected"]["leader"] for tag,u in product(SETS,d.UNITS)]
    result["robust_lead"] = winners[0] if len(set(winners))==1 and winners[0] in ("bonus","check") else None
    return result


def trace(calls,rows,args):
    data = panel(calls,rows)
    for n in (d.SLOTS if args.order is None else [args.order]):
        o = d.orders()[args.market,n]
        print(f"Market {o.market}, household {n}, {o.process}, {o.history}, "
              f"true {float(o.truth):.6f}, reported {float(o.reported):.6f}, draw {o.draw:06}")
        for arm in d.ARMS:
            case = data[args.market,n,args.unit,arm]
            r,e = case["row"],case["expected"]
            print(arm, "treasury",r["open"],"reserved",r["reserve"],"using",r["active"],
                  "check #"+r["quote_id"],r["decision"],"contract #"+r["contract_id"],r["action"],
                  "delivered",r["delivered"],"paid by city",r["spent"],"closing",r["close"],
                  "delivery probability over prior budgets",round(float(e["meals"]),6))
            if args.prompts:
                for key in ("quote_id","contract_id"):
                    print(d.question(d.schedule()[int(r[key])-1]))


def tests():
    calls = d.decode_calls(d.synthetic(),True)
    rows = d.ledger(calls)
    out = report(calls,rows)
    for tag in SETS:
        require(out[tag]["credits"]==out[tag]["hundredths"],"fixture units")
        for kind in ("expected","draw"):
            summary = out[tag]["credits"][kind]
            arms = summary["arms"]
            require(arms["check"]["spent"]==96 and arms["none"]["left"]==96,"test budget")
            require(summary["contrasts"]["none_check"]["cost_per_extra"] is None,"zero gain ratio")
            require(arms["bonus"]["spent"]<=96,"unfunded delivery")
    # Twelve early guarantees force all later bonus contracts to revert.
    idx = {t:r.copy() for t,r in zip(d.schedule(),calls) if not t.repeat}
    for t,row in idx.items():
        if t.arm=="bonus" and t.stage!="quote":
            row["answer"] = "sure"
    ex = list(d.expectations(idx,1,"credits","bonus"))
    require(ex[11]["close"]==0 and ex[12]["active"]==0 and
            ex[12]["meals"]==d.counterfactual(idx,1,13,"credits","none")["meals"],"exhaustion")
    print("Checked exact market pairs, withheld orders, unit controls, zero gains and exhaustion")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--market",type=int,choices=d.MARKETS)
    p.add_argument("--order",type=int,choices=d.SLOTS)
    p.add_argument("--unit",choices=d.UNITS,default="credits")
    p.add_argument("--prompts",action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    else:
        if args.market is None and (args.order or args.prompts):
            p.error("provide --market to inspect households")
        calls,rows = d.recorded()
        if args.market:
            trace(calls,rows,args)
        else:
            print(json.dumps(report(calls,rows),default=float,indent=2,sort_keys=True))
