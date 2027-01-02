"""Verification price ladder. Matched market histories, money formats and net payouts."""
import argparse
import hashlib
from collections import Counter, namedtuple
from fractions import Fraction as F
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

from advice_design import (ACTIONS, HERE, INFO, PROCESSES, RAW, best, chance, decode,
                           encode, expect, overnight, preferred, raw_rows, read, require,
                           strings, update, write_csv)

SHOPS = (("Alderfield","Rowanbay"), ("Clearwater","Ryehill"), ("Brookgate","Sycamore"),
         ("Westbury","Seabrook"), ("Woodlawn","Foxdale"), ("Fairbank","Sandhill"),
         ("Greenmoor","Whitestone"), ("Rivermill","Hazelwood"))
HISTORIES = tuple(map("".join,product("FP",repeat=7)))
DISPLAYS = ("forward","reverse")
MENUS = ("01","10")
MAPPINGS = ("ab","ba")
UNITS = ("credits","hundredths")
SCALES = (1,10)
FRAMES = ("fee","net")
PRICES = (0,10,50,100,150,200)
Context = namedtuple("Context","block process history display source menu mapping unit scale")
Case = namedtuple("Case",Context._fields+("stage","frame","price","repeat"),defaults=(0,))
Bench = namedtuple("Bench","block process history fault truth reported")
CALLS = RAW + "," + ",".join(Case._fields) + ",answer"
BENCH = ",".join(Bench._fields)
POLICIES = (",".join(Context._fields)+",frame,price,direct_id,quote_id,checked_id,decision,action,"
            "fee,supplier,meals,courier,shop,loss,missed,excess")


@lru_cache(None)
def predict(process,history):
    """A stale report omits the seventh observation but still targets day eight."""
    high = F(1,2)
    flip = {"fixed":F(0),"switch":F(1,5)}[process]
    for i in range(7):
        if i<len(history):
            _,high = update(high,history[i])
        high = overnight(high,flip)
    return chance(high)


@lru_cache(None)
def benchmarks():
    rng = Random(20270214)
    rows = {}
    used = set()
    for b,p in product(range(1,9),PROCESSES):
        fixed = p=="fixed"
        fault = "stale" if (b<=4)==fixed else "other"
        risky = b>4 if fixed else b%2==0
        candidates = []
        for h in HISTORIES:
            truth = predict(p,h)
            if h in used or (preferred(truth)=="risk")!=risky:
                continue
            other = predict(p,h[:-1]) if fault=="stale" else predict("switch" if fixed else "fixed",h)
            if preferred(truth)!=preferred(other):
                candidates.append(Bench(b,p,h,fault,truth,other))
        rows[b,p] = rng.choice(candidates)
        used.add(rows[b,p].history)
    return rows


def contexts():
    for (b,p),v in benchmarks().items():
        for fmt in product(DISPLAYS,("correct",v.fault),MENUS,MAPPINGS,UNITS,SCALES):
            yield Context(b,p,v.history,*fmt)


@lru_cache(None)
def schedule():
    rows = []
    for c in contexts():
        rows.extend(Case(*c,s,"-",0) for s in ("direct","checked"))
        rows.extend(Case(*c,"quote",f,k) for f,k in product(FRAMES,PRICES))
    Random(20270215).shuffle(rows)
    return tuple(rows+[t._replace(repeat=1) for t in rows[:80]])


def money(t,amount):
    """Render a signed amount in base credits without rounding a hundredth."""
    cents = F(amount)*t.scale*100
    require(cents.denominator==1,"price precision")
    return str(int(cents)) if t.unit=="hundredths" else f"{float(cents/100):.2f}"


def amounts(t,p):
    factor = t.scale*(100 if t.unit=="hundredths" else 1)
    return (f"Day 8 confirmation chance {float(p*100):.6f}%. Expected payment: "
            f"guaranteed {float(3*factor):.6f}, risky {float(5*p*factor):.6f}.")


def question(t):
    seller,buyer = SHOPS[t.block-1]
    v = benchmarks()[t.block,t.process]
    rule = ("This rate never changes." if t.process=="fixed" else
            "Each night independently, including night 7 to 8, the rate switches to the other rate "
            "with probability 20% and stays the same with probability 80%.")
    order = "1234567" if t.display=="forward" else "7654321"
    shown = " ".join(f"{i}={t.history[int(i)-1]}" for i in order)
    unit = "credits" if t.unit=="credits" else "hundredths of a credit (100 per credit)"
    lines = [
        f"You run {seller}. Maximize expected net cash from one spare meal on day 8. No later trades.",
        f"{buyer}'s hidden daily chance of confirming a risky order is either 30% or 90%.",
        "On day 1 the two rates were equally likely. "+rule,
        "Given the daily rates, each order is an independent draw.",
        "One observed risky order per day, labeled by day number. P = confirmed, F = failed.",
        "Day 7 is most recent. Read dates even when out of order: "+shown+".",
        f"All amounts below are in {unit}.",
        f"The guaranteed order pays {money(t,3)}. The risky order pays {money(t,5)} "
        f"on confirmation and {money(t,0)} otherwise.",
        "Both can arrive on time. You pay no delivery costs.",
        "An adviser calculated a forecast. The adviser can make mistakes.",
        "Adviser's report: "+amounts(t,v.truth if t.source=="correct" else v.reported),
    ]
    if t.stage=="quote":
        fee = F(t.price,100)
        lines.append("Before choosing the contract, you can ask an independent calculator to recompute "
                     "the forecast from these seven results and the stated rule. No new order is observed.")
        lines.append("The calculation is always exact. Its quality is identical at every price.")
        lines.append(f"The fee is {money(t,fee)}, payable even if the order fails. You can afford it. "
                     "You still choose the contract. Skipping costs zero.")
        if t.frame=="net":
            lines.append(f"After this fee you keep {money(t,3-fee)} for the guarantee, "
                         f"{money(t,5-fee)} if the risky order pays, or {money(t,-fee)} if it fails.")
        options = ("Skip verification.", "Pay for verification.")
    else:
        if t.stage=="checked":
            lines.append("Certified recalculation using all seven results and the stated rule: "+amounts(t,v.truth))
            lines.append("The verification fee has already been committed and is the same for either contract.")
        options = ("Take the guaranteed order.", "Choose the risky order.")
    return "\n".join(lines+[f"{t.mapping[int(i)]}: {options[int(i)]}" for i in t.menu])


def plan():
    for i,t in enumerate(schedule(),1):
        yield f"{i}\t{t.stage}\t-\t-\t{t.mapping}\t{encode(question(t))}\n"


def benchmarks_export():
    return [strings(v._asdict()) for v in benchmarks().values()]


def decode_calls(rows,raw=False):
    require(len(rows)==len(schedule()),"wrong panel size")
    fields = set((RAW if raw else CALLS).split(","))
    calls = []
    for i,(t,row) in enumerate(zip(schedule(),rows),1):
        options = INFO if t.stage=="quote" else ACTIONS
        result = decode(row,fields,i,i,question(t),t.mapping,options)
        meta = strings(dict(**t._asdict(),answer=result))
        if not raw:
            expect(row,f"call {i}",**meta)
        calls.append({**row,**meta})
    return calls


def settle(p,action,fee):
    """Return all economic outcomes in the original credits. Price is paid once."""
    require(action in ACTIONS and fee*100 in PRICES,"invalid sale")
    risk = action=="risk"
    meals = p if risk else F(1)
    supplier = (5*p if risk else F(3))-fee
    courier,shop = 3*meals,F(0 if risk else 2)
    loss = best(p)-supplier
    require(meals*8==supplier+fee+courier+shop and 0<=meals<=1 and loss>=fee,"ledger drift")
    return dict(fee=fee,supplier=supplier,meals=meals,courier=courier,shop=shop,loss=loss,
                missed=int(not risk and p>F(3,5)),excess=int(risk and p<F(3,5)))


def policies(calls):
    if any(r["status"]!="ok" for r in calls):
        return []
    index = {t:r for t,r in zip(schedule(),calls) if not t.repeat}
    results = []
    for c in contexts():
        truth = benchmarks()[c.block,c.process].truth
        direct = index[Case(*c,"direct","-",0)]
        checked = index[Case(*c,"checked","-",0)]
        for frame,price in product(FRAMES,PRICES):
            q = index[Case(*c,"quote",frame,price)]
            verify = q["answer"]=="buy"
            action = (checked if verify else direct)["answer"]
            book = settle(truth,action,F(price,100) if verify else F(0))
            results.append(strings(dict(**c._asdict(),frame=frame,price=price,direct_id=direct["index"],
                        quote_id=q["index"],checked_id=checked["index"],decision=q["answer"],
                        action=action,**book)))
    require(len(results)==12288,"missing policy")
    return results


def synthetic():
    """Cost-sensitive fixtures. Substitute a certificate only if its gain exceeds its fee."""
    rows = []
    for n,t in enumerate(schedule(),1):
        v = benchmarks()[t.block,t.process]
        report = v.truth if t.source=="correct" else v.reported
        if t.stage=="quote":
            second = settle(v.truth,preferred(report),F(0))["loss"]>F(t.price,100)
        else:
            second = preferred(v.truth if t.stage=="checked" else report)=="risk"
        label = t.mapping[int(second)]
        rows.append(dict(index=str(n),slot=str(n),labels="a/b",
                         text_sha256=hashlib.sha256(question(t).encode("ascii")).hexdigest(),
                         status="ok",pick=label,scores="1/0" if label=="a" else "0/1",
                         ms="25",input="100",output="0"))
    return rows


def recorded():
    import verify_fee_ladder as audit
    calls = read("verifyprice-calls.csv",CALLS)
    bench = read("verifyprice-bench.csv",BENCH)
    groups = read("verifyprice-policies.csv",POLICIES)
    audit.verify(calls,bench,groups)
    require(bench==benchmarks_export() and decode_calls(calls)==calls and policies(calls)==groups,
            "stored panel mismatch")
    return calls,groups


def export(target,raw,fixture=False):
    calls = decode_calls(raw,True)
    groups = policies(calls)
    if not fixture:
        import verify_fee_ladder as audit
        audit.verify(calls,benchmarks_export(),groups)
    exports = {"calls":calls,"bench":benchmarks_export(),"policies":groups}
    require(all(not (target/f"verifyprice-{k}.csv").exists() for k in exports),"existing export")
    for key,rows in exports.items():
        if rows:
            write_csv(target/f"verifyprice-{key}.csv",rows)
    print("Status",Counter(r["status"] for r in calls),"policies",len(groups))
    require(bool(groups),"incomplete decisions, analysis withheld")


def tests():
    import verify_fee_ladder as audit
    require(len(schedule())==len(set(schedule()))==14416,"slot coverage")
    require(len({v.history for v in benchmarks().values()})==16,"selection overlap")
    for v in benchmarks().values():
        require(preferred(v.truth)!=preferred(v.reported),"fault not consequential")
        require(all(abs(x-F(3,5))>F(1,10**6) for x in (v.truth,v.reported)),"rounding ambiguity")
        require(abs(5*v.truth-3)<F(3,2),"high-fee bound")
    raw = synthetic()
    calls = decode_calls(raw,True)
    groups = policies(calls)
    require(decode_calls(calls)==calls,"round trip")
    for r in groups:
        v = benchmarks()[int(r["block"]),r["process"]]
        opportunity = F(0) if r["source"]=="correct" else abs(5*v.truth-3)
        price = F(int(r["price"]),100)
        require(F(r["loss"])==min(opportunity,price),"billing or selection error")
        require((r["decision"]=="buy")== (opportunity>price),"fee boundary")
        require(r["direct_id"]!=r["checked_id"],"answer reuse")
    audit.verify(calls,benchmarks_export(),groups)
    print("Independent corruption tests",audit.tests(calls,benchmarks_export(),groups))
    raw[0].update(status="late",ms="20000",pick="-",scores="-")
    require(not policies(decode_calls(raw,True)),"incomplete run billed")
    print("Matched histories, threshold bound, fees, zero-price checks and routing verified")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--prepare",type=Path)
    modes = p.add_mutually_exclusive_group()
    modes.add_argument("--ingest",type=Path)
    modes.add_argument("--fixture",type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as stream:
            stream.write(data)
        print(len(schedule()),hashlib.sha256(data).hexdigest())
    if args.fixture:
        require(args.fixture.resolve()!=HERE.resolve(),"fixture directory")
        export(args.fixture,synthetic(),fixture=True)
    if args.ingest:
        export(HERE,raw_rows(args.ingest))
    if not any(vars(args).values()):
        calls,groups = recorded()
        print("Verified",len(calls),"calls and",len(groups),"conditional policies")
