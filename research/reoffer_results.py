"""Follow a rejected counter and reconcile its linked alternative with a fresh announced rule."""
import argparse
import csv
from collections import Counter
from math import ceil
from pathlib import Path
from statistics import median

from reoffer_design import (ARMS, MASKS, PAIRS, STAGES, Market, decisions, in_time, process,
                            recorded, require, simulate, synthetic, terms)
from transfer_results import timing
from verify_reoffer import verify, verify_prefix


def replay(markets, delay=0):
    results = {}
    billed = set()
    for t, group in markets.items():
        deal = terms(t.case)
        verify_prefix(decisions(group["stop"]), decisions(group["reopen"]))
        for s,r in group["stop"].items():
            require(r == group["reopen"][s], "previous response was rerolled")
        outcomes = {}
        for arm in ARMS:
            calls = group[arm]
            actions = decisions(calls)
            record = simulate(deal, arm, actions, delay)
            verify(deal, arm, actions, delay, record)
            # Stop owns the shared prefix. Reopen pays only for the extra steps.
            new = [r for s,r in calls.items() if arm != "reopen" or s not in group["stop"]]
            for r in new:
                require(r["index"] not in billed, "charged twice")
                billed.add(r["index"])
            outcomes[arm] = dict(case=t.case, seller=t.seller, receiver=t.receiver, menu=t.menu,
                                 mapping=t.mapping, mask=t.mode, arm=arm,
                                 calls="/".join(r["index"] for r in calls.values()),
                                 charged_calls=len(new), charged_ms=sum(int(r["ms"]) for r in new),
                                 path_ms=sum(int(r["ms"]) for r in calls.values()),
                                 **{s:actions.get(s,"-") for s in STAGES}, **record)
        require(outcomes["reopen"]["sold"] >= outcomes["stop"]["sold"], "lost initial sale")
        results[t] = outcomes
    require(billed == {str(i+1) for i in range(len(billed))}, "missing request")
    return results


def aggregate(rows):
    result = Counter(markets=len(rows))
    times = []
    for r in rows:
        result.update({r["status"]:1})
        times.append(r["path_ms"])
        for k in ("supplier_paid","courier_paid","retail","eligible","profit","charged_ms","charged_calls"):
            result[k] += r[k]
        result.update(offered=r["ask"] == "offer", direct=r["response"] == "buy",
                      counter=r["response"] == "counter", accepted=r["final"] == "accept",
                      refused=r["final"] == "refuse", renew=r["renew"] == "confirm",
                      retries=r["retry"] == "buy", sent=r["dispatch"] >= 0,
                      losing_sales=r["sold"] and r["profit"] < 0,
                      retry_sold=r["sold"] and r["route"] == "retry",
                      counter_sold=r["sold"] and r["route"] == "counter",
                      direct_sold=r["sold"] and r["route"] == "direct")
    times.sort()
    result.update(path_p50=median(times), path_p95=times[ceil(.95*len(times))-1])
    require(result["sold"]+result["late"] == result["sent"] and
            result["sold"] == result["direct_sold"]+result["counter_sold"]+result["retry_sold"] and
            result["retail"] == result["profit"]+result["supplier_paid"]+result["courier_paid"],
            "aggregate mismatch")
    return result


def compare(pairs):
    totals = Counter()
    changes = Counter()
    for a,b in pairs:
        totals["assigned"] += 1
        if "error" in (a["status"],b["status"]):
            totals["incomplete"] += 1
            continue
        totals["valid"] += 1
        gain = b["sold"] - a["sold"]
        totals["gain" if gain > 0 else "loss" if gain < 0 else "same"] += 1
        totals["net"] += gain
        for k in ("profit","sent","supplier_paid","courier_paid","late"):
            def amount(r):
                if k == "sent":
                    return int(r["dispatch"] >= 0)
                if k == "late":
                    return int(r["status"] == "late")
                return r[k]
            totals[k] += amount(b)-amount(a)
        if gain:
            first = next(k for k in STAGES if a[k] != b[k])
            changes[first, gain] += 1
    require(totals["gain"]-totals["loss"] == totals["net"], "transition mismatch")
    return totals, changes


def show(results, stress=False):
    for mask in MASKS:
        part = {t:r for t,r in results.items() if t.mode == mask}
        require(len(part) == 288, "wrong mask size")
        print("Mask", mask, "delay", 2 if stress else 0)
        for arm in ARMS:
            rows = [g[arm] for g in part.values()]
            print(arm, dict(aggregate(rows)))
            if not stress:
                flips, stages = compare((g[arm],part[t._replace(seller=t.receiver,receiver=t.seller)][arm])
                                        for t,g in part.items() if (t.seller,t.receiver) in PAIRS)
                print("  sign swaps",flips["gain"]+flips["loss"],"of",flips["valid"],dict(stages))
        for a,b in (("stop","reopen"),("reopen","known"),("stop","known")):
            totals,first = compare((g[a],g[b]) for g in part.values())
            print(a,"to",b,dict(totals),dict(first))
        if mask == "buyer" and not stress:
            for ix in range(6):
                cases = [g for t,g in part.items() if (t.case-1)%6 == ix]
                print("Cases",ix+1,ix+7,"meals/profit/pay/refusals/retry sales")
                for arm in ARMS:
                    card = aggregate([g[arm] for g in cases])
                    print(" ",arm,*(card[k] for k in ("sold","profit","courier_paid","refused","retry_sold")))
            closed = [g for t,g in part.items() if not in_time(terms(t.case))]
            print("Expired route negative control",
                  dict(compare((g["stop"],g["known"]) for g in closed)[0]))
        if stress:
            break


def audit(rows, markets):
    results = replay(markets)
    flat = [group[arm] for group in results.values() for arm in ARMS]
    require(len(flat) == 3456 and sum(r["charged_calls"] for r in flat) == len(rows) and
            sum(r["charged_ms"] for r in flat) == sum(int(r["ms"]) for r in rows),
            "charges disagree with log")
    print("Total cost", timing(rows), dict(Counter(r["status"] for r in rows)))
    for arm in ARMS:
        ids = {r["index"] for g in markets.values() for r in g[arm].values()}
        print("Standalone path cost", arm, timing([r for r in rows if r["index"] in ids]))
    for stage in STAGES:
        stage_rows = [r for r in rows if r["stage"] == stage]
        print(stage, timing(stage_rows), dict(Counter(r["action"] for r in stage_rows)))
    matches = {}
    drift = 0
    for r in rows:
        if r["status"] == "ok":
            reply = r["pick"], r["scores"]
            drift += matches.setdefault(r["text_sha256"],reply) != reply
    print("Distinct completed prompts",len(matches),"pick or score changes vs first",drift)
    show(results)
    delayed = replay(markets,2)
    for t,group in results.items():
        for arm in ARMS:
            a,b = group[arm],delayed[t][arm]
            require(all(a[k] == b[k] for k in ("calls","eligible","supplier_paid","courier_paid","dispatch")),
                    "delay changed an earlier event")
    show(delayed,True)
    return flat


def tests():
    rows, markets = process(synthetic(),True)
    results = replay(markets)
    late = replay(markets,2)
    for mask in MASKS:
        groups = [r for t,r in results.items() if t.mode == mask]
        cards = [aggregate([g[arm] for g in groups]) for arm in ARMS]
        require([c["sold"] for c in cards] == [0,192,192] and
                [c["retry_sold"] for c in cards] == [0,192,96] and
                cards[1]["charged_calls"] == 576 and cards[1]["expired"] == 96, "scripted paths drifted")
        require(all(g["reopen"]["sold"] == 0 for g in late.values()), "late customer paid")
        require(compare((g["stop"],g["reopen"]) for g in groups)[0]["gain"] == 192, "missing recovery")
    require(sum(r["charged_calls"] for g in results.values() for r in g.values()) == len(rows),
            "prefix double charged")
    print("All 3,456 scripted paths and delays verified. Shared decisions charged once.")


def example(markets, case, seller, menu, mapping, mask, delay):
    pair = next(q for p in PAIRS for q in (p,p[::-1]) if q[0] == seller)
    t = Market(case,*pair,menu,mapping,mask)
    deal = terms(case)
    print(t,"quote, wage, travel, retail, deadline, till",deal)
    for arm in ARMS:
        group = markets[t][arm]
        print(arm)
        for k,r in group.items():
            print(" ",r["index"],k,r["pick"],"->",r["action"],r["ms"],"ms")
        result = simulate(deal,arm,decisions(group),delay)
        verify(deal,arm,decisions(group),delay,result)
        print(result)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    mode = p.add_mutually_exclusive_group()
    mode.add_argument("--test",action="store_true")
    mode.add_argument("--export",type=Path)
    mode.add_argument("--check",type=Path)
    mode.add_argument("--case",type=int,choices=range(1,13))
    p.add_argument("--seller",choices=sum(PAIRS,()),default=PAIRS[0][0])
    p.add_argument("--menu",choices=("012","210"),default="012")
    p.add_argument("--mapping",choices=("abc","cba"),default="abc")
    p.add_argument("--mask",choices=MASKS,default="buyer")
    p.add_argument("--delay",type=int,choices=(0,2),default=0)
    args = p.parse_args()
    if args.test:
        tests()
    elif args.case:
        example(recorded()[1],args.case,args.seller,args.menu,args.mapping,args.mask,args.delay)
    else:
        flat = audit(*recorded())
        if args.export:
            with args.export.open("x",encoding="ascii",newline="") as f:
                w = csv.DictWriter(f,list(flat[0]),lineterminator="\n")
                w.writeheader()
                w.writerows(flat)
        if args.check:
            with args.check.open(encoding="ascii",newline="") as f:
                reader = csv.DictReader(f,strict=True)
                require(reader.fieldnames == list(flat[0]) and list(reader) ==
                        [{k:str(v) for k,v in row.items()} for row in flat], "outcome drift")
            print(len(flat),"matched paths reconstructed")
