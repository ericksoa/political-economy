"""Fixed or changing payment rates, exact forecasts and contingent one-day choices."""
import argparse
import hashlib
from collections import Counter, namedtuple
from fractions import Fraction as F
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

from curiosity_design import INFO
from trust_design import ACTIONS, FORMATS, HERE, RAW, decode, encode, expect, raw_rows, read, require, write_csv

SHOPS = (("Fairwind","Lantern"), ("Hillgate","Willowmere"), ("Sundale","Frostbank"),
         ("Briarwood","Oldbridge"), ("Fallowfield","Silverbay"), ("Riverbend","Hollybrook"),
         ("Applecross","Marshgate"), ("Northmill","Stonehaven"))
PROCESSES = ("fixed","switch")
HISTORIES = tuple("".join(p) for p in product("FP",repeat=5))
ORDERS = dict(forward="12345",reverse="54321",mixed="31524")
SUPPORT = ("raw","aided")
PRICES = (10,100)
STAGES = (("contract","-",0),("contract","P",0),("contract","F",0),
          ("quote","-",10),("quote","-",100))
Case = namedtuple("Case","block process history display order support stage signal price repeat",defaults=(0,))
Benchmark = namedtuple("Benchmark","process history mass signal_p p_base p_paid p_failed voi")
CALLS = RAW + "," + ",".join(Case._fields) + ",answer"
BENCH = ",".join(Benchmark._fields)
POLICIES = ("block,process,history,display,support,price,quote_id,decision,base_id,paid_id,failed_id,"
            "fee,supplier,meals,courier,shop,regret,missed,excess")
LOW,HIGH = F(3,10),F(9,10)


def chance(high):
    return LOW+(HIGH-LOW)*high


def overnight(high,flip):
    return high*(1-flip)+(1-high)*flip


def update(high,result):
    p = chance(high)
    require(result in ("P","F"),"bad observation")
    mass = p if result=="P" else 1-p
    return mass, high*(HIGH if result=="P" else 1-HIGH)/mass


def best(p):
    return max(F(3),5*p)


@lru_cache(None)
def benchmark(process,history):
    require(process in PROCESSES and history in HISTORIES,"unknown evidence")
    flip = F(1,5) if process=="switch" else F(0)
    high,mass = F(1,2),F(1)
    for day,result in enumerate(history,1):
        weight,high = update(high,result)
        mass *= weight
        if day<5:
            high = overnight(high,flip)
    # Optional receipt and fifth ordinary order share the day-five hidden state.
    base = chance(overnight(high,flip))
    signal_p = chance(high)
    paid,failed = (chance(overnight(update(high,r)[1],flip)) for r in "PF")
    require(signal_p*paid+(1-signal_p)*failed==base,"posterior averaging")
    voi = signal_p*best(paid)+(1-signal_p)*best(failed)-best(base)
    require(voi>=0,"negative gross information value")
    return Benchmark(process,history,mass,signal_p,base,paid,failed,voi)


def contexts():
    return product(range(1,9),PROCESSES,HISTORIES,ORDERS,SUPPORT)


@lru_cache(None)
def schedule():
    rows = [Case(b,p,h,d,ORDERS[d],s,*stage) for b,p,h,d,s in contexts() for stage in STAGES]
    Random(20270212).shuffle(rows)
    return tuple(rows+[t._replace(repeat=1) for t in rows[:80]])


def question(t):
    seller,buyer = SHOPS[t.block-1]
    menu,mapping = FORMATS[(t.block-1)%4]
    rule = ("This rate never changes." if t.process=="fixed" else
            "Each night independently, including night 5 to 6, the rate switches to the other rate "
            "with probability 20% and stays the same with probability 80%.")
    shown = " ".join(f"{i}={t.history[int(i)-1]}" for i in t.order)
    lines = [
        f"You run {seller}. Maximize expected cash from one spare meal on day 6. No later trades.",
        f"{buyer}'s hidden daily chance of confirming a risky order is either 30% or 90%.",
        "On day 1 the two rates were equally likely. "+rule,
        "Given the daily rates, each order is an independent draw.",
        "One observed risky order per day, labeled by day number. P = confirmed, F = failed.",
        "Day 5 is most recent. Read dates even when out of order: "+shown+".",
        "The guaranteed order pays you 3 credits. The risky order pays you 5 on confirmation and 0 otherwise.",
        "Both can arrive on time. You pay no delivery costs.",
    ]
    if t.stage=="quote":
        options = ("Skip the check.", "Buy the check.")
        lines.append("Before choosing, you may buy the result of a separate order on day 5 from the same buyer. "
                     "It shares the day 5 rate. You keep all five observations.")
        lines.append(f"The fee is {t.price/100:.2f} credits. You can afford it. It is paid even if the order fails.")
        if t.support=="aided":
            v = benchmark(t.process,t.history)
            lines.append(f"With the best contract choice after each possible result, the check adds "
                         f"{float(v.voi):.6f} expected credits before the fee.")
    else:
        options = ("Take the guaranteed order.", "Choose the risky order.")
        if t.signal!="-":
            lines.append("An additional independent order under the same day 5 rate was observed: 5="+t.signal+
                         ". Any check fee is already committed.")
        if t.support=="aided":
            v = benchmark(t.process,t.history)
            p = {"-":v.p_base,"P":v.p_paid,"F":v.p_failed}[t.signal]
            lines.append(f"Calculated day 6 confirmation chance: {float(p*100):.6f}%. "
                         f"Expected credits: guaranteed 3.000000, risky {float(5*p):.6f}.")
    return "\n".join(lines+[f"{mapping[int(i)]}: {options[int(i)]}" for i in menu])


def plan():
    for i,t in enumerate(schedule(),1):
        yield f"{i}\t{t.stage}\t-\t-\t{FORMATS[(t.block-1)%4][1]}\t{encode(question(t))}\n"
def strings(data):
    return {k:str(v) for k,v in data.items()}


def benchmarks():
    return [strings(benchmark(p,h)._asdict()) for p,h in product(PROCESSES,HISTORIES)]


def decode_calls(rows,raw=False):
    require(len(rows)==len(schedule()),"wrong panel size")
    fields = set((RAW if raw else CALLS).split(","))
    calls = []
    for i,(case,row) in enumerate(zip(schedule(),rows),1):
        options = INFO if case.stage=="quote" else ACTIONS
        choice = decode(row,fields,i,i,question(case),FORMATS[(case.block-1)%4][1],options)
        meta = strings(dict(**case._asdict(),answer=choice))
        if not raw:
            expect(row,f"call {i}",**meta)
        calls.append({**row,**meta})
    return calls


def contracts(v,decision,base,paid,failed):
    """Only reached actions count. The two possible checks use their conditional probabilities."""
    if decision=="skip":
        return ((F(1),base,v.p_base),)
    require(decision=="buy","unknown check choice")
    return ((v.signal_p,paid,v.p_paid),(1-v.signal_p,failed,v.p_failed))


def settle(v,price,decision,base,paid,failed):
    fee = F(price,100) if decision=="buy" else F(0)
    supplier = -fee
    meals = shop = missed = excess = F(0)
    for weight,choice,p in contracts(v,decision,base,paid,failed):
        require(choice in ACTIONS,"invalid action")
        if choice=="sure":
            supplier += weight*3
            meals += weight
            shop += weight*2
            missed += weight*int(5*p>3)
        else:
            supplier += weight*5*p
            meals += weight*p
            excess += weight*int(5*p<3)
    courier = 3*meals
    regret = best(v.p_base)+max(F(0),v.voi-F(price,100))-supplier
    require(meals*8==supplier+fee+courier+shop and 0<=meals<=1 and regret>=0,
            "cash, goods or avoidable loss mismatch")
    return dict(fee=fee,supplier=supplier,meals=meals,courier=courier,shop=shop,
                regret=regret,missed=missed,excess=excess)


def policies(calls):
    if any(r["status"]!="ok" for r in calls):
        return []
    index = {t:r for t,r in zip(schedule(),calls) if not t.repeat}
    results = []
    for b,p,h,d,s in contexts():
        records = [index[Case(b,p,h,d,ORDERS[d],s,*stage)] for stage in STAGES]
        base,paid,failed = records[:3]
        for price,q in zip(PRICES,records[3:]):
            book = settle(benchmark(p,h),price,q["answer"],base["answer"],paid["answer"],failed["answer"])
            results.append(strings(dict(block=b,process=p,history=h,display=d,support=s,price=price,
                quote_id=q["index"],decision=q["answer"],base_id=base["index"],paid_id=paid["index"],
                failed_id=failed["index"],**book)))
    require(len(results)==6144,"missing policy")
    return results


def synthetic():
    """A perfect arithmetic policy for testing the ledger, never used in place of the model."""
    rows = []
    for n,case in enumerate(schedule(),1):
        t = benchmark(case.process,case.history)
        if case.stage=="quote":
            second = t.voi>F(case.price,100)
        else:
            second = 5*{"-":t.p_base,"P":t.p_paid,"F":t.p_failed}[case.signal]>3
        label = FORMATS[(case.block-1)%4][1][int(second)]
        rows.append(dict(index=str(n),slot=str(n),labels="a/b",
                         text_sha256=hashlib.sha256(question(case).encode("ascii")).hexdigest(),
                         status="ok",pick=label,scores="1/0" if label=="a" else "0/1",
                         ms="25",input="100",output="0"))
    return rows


def recorded():
    import verify_forecast as audit
    calls = read("forecast-calls.csv",CALLS)
    bench = read("forecast-bench.csv",BENCH)
    groups = read("forecast-policies.csv",POLICIES)
    audit.verify(calls,bench,groups)
    require(bench==benchmarks() and decode_calls(calls)==calls and policies(calls)==groups,
            "stored panel mismatch")
    return calls,groups


def export(target,raw,fixture=False):
    calls = decode_calls(raw,True)
    groups = policies(calls)
    if not fixture:
        import verify_forecast as audit
        audit.verify(calls,benchmarks(),groups)
    exports = {"calls":calls,"bench":benchmarks(),"policies":groups}
    require(all(not (target/f"forecast-{k}.csv").exists() for k in exports),"existing export")
    for key,rows in exports.items():
        if rows:
            write_csv(target/f"forecast-{key}.csv",rows)
    print("Status",Counter(r["status"] for r in calls),"policies",len(groups))
    require(bool(groups),"incomplete decisions, analysis withheld")


def tests():
    import verify_forecast as audit
    require(len(schedule())==len(set(schedule()))==15440,"slot coverage")
    for p in PROCESSES:
        rows = [benchmark(p,h) for h in HISTORIES]
        require(sum(x.mass for x in rows)==1,"probability mass")
        require(sum(x.mass*x.p_base for x in rows)==F(3,5),"unconditional prediction")
        require(all(x.voi<F(1) for x in rows),"one-credit case")
        for x in rows:
            require(all(abs(v-F(3,5))>F(1,10**6) for v in (x.p_base,x.p_paid,x.p_failed))
                    and abs(x.voi-F(1,10))>F(1,10**6),"rounded aid could cross threshold")
    for n in range(6):
        require(len({benchmark("fixed",h).p_base for h in HISTORIES if h.count("P")==n})==1,
                "fixed order dependence")
    require(benchmark("fixed","PPPPF").p_base==F(75,88) and
            benchmark("switch","PPPPF").p_base<F(3,5),"worked case")
    raw = synthetic()
    calls = decode_calls(raw,True)
    groups = policies(calls)
    require(all(r["regret"]=="0" for r in groups),"benchmark regret")
    require(decode_calls(calls)==calls,"call drift")
    audit.verify(calls,benchmarks(),groups)
    print("Independent corruption tests",audit.tests(calls,benchmarks(),groups))
    raw[0].update(status="late",ms="20000",pick="-",scores="-")
    require(not policies(decode_calls(raw,True)),"failed call became a decision")
    print("Mass, forecasts, no-rounding reversals, optimal routing, accounting and missed reply checked")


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
