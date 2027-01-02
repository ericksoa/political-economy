"""Meal policy. Compare paying to verify forecasts and rewarding delivery under a capped budget."""
import argparse
from collections import Counter, namedtuple
from fractions import Fraction as F
from functools import lru_cache
import hashlib
from itertools import product
from pathlib import Path
from random import Random

from forecast_design import (ACTIONS, HERE, INFO, PROCESSES, RAW, chance, decode, encode,
                             expect, overnight, raw_rows, read, require, strings, update, write_csv)

CONTEXT = "market order unit"
Case = namedtuple("Case",CONTEXT+" arm stage repeat",defaults=(0,))
Order = namedtuple("Order","market order process history source menu mapping truth reported draw")
CALLS = RAW + "," + ",".join(Case._fields) + ",answer"
ORDERS = ",".join(Order._fields)
LEDGER = ("market,order,unit,arm,open,reserve,active,quote_id,contract_id,decision,action,delivered,spent,"
          "released,close,fee,supplier,courier,shop,family,ex_active,ex_checks,ex_meals,ex_spent,ex_close,"
          "ex_supplier,ex_courier,ex_shop,ex_family")
UNITS = ("credits","hundredths")
ARMS = ("none","check","bonus")
STAGES = ("quote","direct","checked")
MARKETS = tuple(range(1,17))
SLOTS = tuple(range(1,33))
BUDGET = 12


@lru_cache(None)
def predict(process,h):
    high = F(1,2)
    flip = {"fixed":F(0),"switch":F(1,5)}[process]
    for event in h:
        _,high = update(high,event)
        high = overnight(high,flip)
    return chance(high)


@lru_cache(None)
def orders():
    pools = {(a,b):[] for a,b in product((False,True),repeat=2)}
    for h in map("".join,product("FP",repeat=12)):
        pools[tuple(predict(p,h)>F(3,5) for p in PROCESSES)].append(h)
    rng = Random(20270218)
    for pool in pools.values():
        rng.shuffle(pool)
    result = {}
    for market in MARKETS:
        queue = []
        for pool in pools.values():
            for p,source,i in product(PROCESSES,("correct","other"),range(2)):
                queue.append((p,source,pool.pop()))
        rng.shuffle(queue)
        labels = list(product(("01","10"),("ab","ba")))*8
        rng.shuffle(labels)
        for n,((p,source,h),(menu,mapping)) in enumerate(zip(queue,labels),1):
            truth = predict(p,h)
            other = predict("switch" if p=="fixed" else "fixed",h)
            result[market,n] = Order(market,n,p,h,source,menu,mapping,truth,
                                     truth if source=="correct" else other,rng.randrange(1000000))
    return result


@lru_cache(None)
def schedule():
    items = [Case(m,n,u,a,s) for m,n,u,a,s in product(MARKETS,SLOTS,UNITS,ARMS,STAGES)]
    Random(20270219).shuffle(items)
    return tuple(items+[t._replace(repeat=1) for t in items[:80]])


def question(t):
    order = orders()[t.market,t.order]
    mult = 1 if t.unit=="credits" else 100
    unit = "credits" if mult==1 else "hundredths of one credit"
    bonus = int(t.arm=="bonus")
    sure,risk = (3+bonus)*mult,(5+bonus)*mult
    policy = {"none":"No subsidy.",
              "check":"City pays the full verification fee if used.",
              "bonus":f"City adds {mult} only on delivery, already included below."}[t.arm]
    rule = ("Fixed." if order.process=="fixed" else
            "20% chance to switch each night, including tonight.")
    def forecast(p):
        return f"confirmation {float(p*100):.6f}%, expected receipts {sure} guaranteed vs {float(p*risk):.6f} risky."
    lines = [
        f"Shop {t.market}, order {t.order}. Maximize expected net cash on one meal tomorrow.",
        f"Buyer confirmation rate starts equally likely 30% or 90%. {rule}",
        "Independent given rates. Past 12 results oldest first (P paid, F failed): "+order.history+".",
        f"Amounts in {unit}. "+policy,
        f"Guaranteed delivers for {sure}. Risky delivers for {risk} if confirmed, else no delivery or pay.",
        "Fallible report: "+forecast(order.reported),
    ]
    if t.stage=="quote":
        cost = 0 if t.arm=="check" else mult
        lines.extend(["An exact check uses those results and the stated rule. No new evidence.",
                      f"Your cost to verify: {cost} even on failure. Skipping is free. Choose contract afterward."])
        options = ("Skip verification.", "Get verification.")
    else:
        if t.stage=="checked":
            lines.append("Certified recalculation: "+forecast(order.truth))
            lines.append("Any verification cost is committed for either contract.")
        options = ("Take the guaranteed order.", "Choose the risky order.")
    return "\n".join(lines+[f"{order.mapping[int(i)]}: {options[int(i)]}" for i in order.menu])


def plan():
    for i,t in enumerate(schedule(),1):
        labels = orders()[t.market,t.order].mapping
        yield f"{i}\t{t.stage}\t-\t-\t{labels}\t{encode(question(t))}\n"


def order_rows():
    return [strings(o._asdict()) for o in orders().values()]


def decode_calls(rows,raw=False):
    require(len(rows)==len(schedule()),"wrong number of requests")
    fields = set((RAW if raw else CALLS).split(","))
    calls = []
    for i,(t,row) in enumerate(zip(schedule(),rows),1):
        mapping = orders()[t.market,t.order].mapping
        options = INFO if t.stage=="quote" else ACTIONS
        result = decode(row,fields,i,i,question(t),mapping,options)
        meta = strings(dict(**t._asdict(),answer=result))
        if not raw:
            expect(row,f"call {i}",**meta)
        calls.append({**row,**meta})
    return calls


def decision(index,m,n,u,a):
    q = index[Case(m,n,u,a,"quote")]
    c = index[Case(m,n,u,a,"checked" if q["answer"]=="buy" else "direct")]
    return q,c


def cash(active,checking,action,delivered):
    """The verifier gets one even if an order fails. A bonus is paid only on delivery."""
    require(active in ARMS and action in ACTIONS and 0<=delivered<=1,"invalid terms")
    require(action!="sure" or delivered==1,"missing guaranteed meal")
    fee = int(checking)
    spent = fee if active=="check" else delivered if active=="bonus" else 0
    supplier = (3 if action=="sure" else 5)*delivered+spent-fee
    courier = 3*delivered
    shop = 2*delivered if action=="sure" else 0
    family = 8*delivered
    require(family+spent==supplier+courier+shop+fee,"cash mismatch")
    return dict(spent=spent,fee=fee,supplier=supplier,courier=courier,shop=shop,family=family)


def counterfactual(index,m,n,u,arm):
    q,c = decision(index,m,n,u,arm)
    delivered = 1 if c["answer"]=="sure" else orders()[m,n].truth
    return dict(meals=delivered,**cash(arm,q["answer"]=="buy",c["answer"],delivered))


def expectations(index,m,u,arm):
    """Marginalize risky deliveries over the whole distribution of remaining budgets."""
    balances = {BUDGET:F(1)}
    for n in SLOTS:
        before = sum(amount*mass for amount,mass in balances.items())
        available = 1-balances.get(0,0) if arm!="none" else 0
        funded = counterfactual(index,m,n,u,arm)
        base = counterfactual(index,m,n,u,"none")
        means = {k:funded[k]*available+base[k]*(1-available) for k in funded}
        after = Counter()
        for amount,mass in balances.items():
            pay = funded["spent"] if amount else 0
            require(0<=pay<=min(1,amount),"reservation exceeded")
            after[amount] += mass*(1-pay)
            if pay:
                after[amount-1] += mass*pay
        balances = {x:v for x,v in after.items() if v}
        close = sum(amount*mass for amount,mass in balances.items())
        require(sum(balances.values())==1 and min(balances)>=0 and
                close==before-means["spent"] and means["spent"]<=available,"treasury drift")
        yield dict(active=available,checks=means["fee"],meals=means["meals"],
                   spent=means["spent"],close=close,
                   **{k:means[k] for k in ("supplier","courier","shop","family")})


def ledger(calls):
    if any(r["status"]!="ok" for r in calls):
        return []
    index = {t:r for t,r in zip(schedule(),calls) if not t.repeat}
    rows = []
    for m,u,arm in product(MARKETS,UNITS,ARMS):
        balance = BUDGET
        for n,means in enumerate(expectations(index,m,u,arm),1):
            o = orders()[m,n]
            reserve = int(arm!="none" and balance>0)
            active = arm if reserve else "none"
            q,c = decision(index,m,n,u,active)
            delivered = int(c["answer"]=="sure" or F(o.draw,1000000)<o.truth)
            a = cash(active,q["answer"]=="buy",c["answer"],delivered)
            released = reserve-a["spent"]
            close = balance-reserve+released
            require(0<=released<=reserve<=balance and close>=0,"overdrawn")
            row = dict(market=m,order=n,unit=u,arm=arm,open=balance,reserve=reserve,
                       active=active,quote_id=q["index"],contract_id=c["index"],
                       decision=q["answer"],action=c["answer"],delivered=delivered,
                       spent=a["spent"],released=released,close=close,fee=a["fee"],
                       supplier=a["supplier"],courier=a["courier"],shop=a["shop"],family=a["family"])
            row.update({"ex_"+k:f"{float(v):.10f}" for k,v in means.items()})
            rows.append(strings(row))
            balance = close
    require(len(rows)==3072,"missing accounts")
    return rows


def synthetic():
    """Exercise refunds, depletion and fallback using deliberately varied fixture actions."""
    rows = []
    for i,t in enumerate(schedule(),1):
        o = orders()[t.market,t.order]
        if t.stage=="quote":
            second = t.order%3!=0
        else:
            p = o.truth if t.stage=="checked" else o.reported
            b = int(t.arm=="bonus")
            second = p*(5+b)>3+b
        pick = o.mapping[int(second)]
        rows.append(dict(index=str(i),slot=str(i),labels="a/b",
                         text_sha256=hashlib.sha256(question(t).encode("ascii")).hexdigest(),
                         status="ok",pick=pick,scores="1/0" if pick=="a" else "0/1",
                         ms="25",input="100",output="0"))
    return rows


def recorded():
    import verify_mealpolicy as audit
    calls = read("mealpolicy-calls.csv",CALLS)
    offers = read("mealpolicy-orders.csv",ORDERS)
    rows = read("mealpolicy-ledger.csv",LEDGER)
    audit.verify(calls,offers,rows)
    require(offers==order_rows() and decode_calls(calls)==calls and ledger(calls)==rows,
            "recorded orders, choices or ledger differ")
    return calls,rows


def export(target,raw,fixture=False):
    calls = decode_calls(raw,True)
    rows = ledger(calls)
    if not fixture:
        import verify_mealpolicy as audit
        audit.verify(calls,order_rows(),rows)
    data = {"calls":calls,"orders":order_rows(),"ledger":rows}
    require(all(not (target/f"mealpolicy-{k}.csv").exists() for k in data),"existing exports")
    print("Status",Counter(r["status"] for r in calls),"accounts",len(rows))
    require(bool(rows),"incomplete study, all results withheld")
    for k,v in data.items():
        write_csv(target/f"mealpolicy-{k}.csv",v)


def tests():
    import verify_mealpolicy as audit
    require(len(schedule())==len(set(schedule()))==9296,"slot coverage")
    require(len({o.history for o in orders().values()})==512,"history reused")
    require(len(set(question(t) for t in schedule()))==9216,"unexpected prompt reuse")
    require(cash("check",True,"risk",0)==dict(spent=1,fee=1,supplier=0,courier=0,shop=0,family=0),
            "failed verified order")
    require(cash("bonus",True,"risk",0)["supplier"]==-1 and
            cash("bonus",False,"sure",1)["supplier"]==4,"bonus settlement")
    raw = synthetic()
    calls = decode_calls(raw,True)
    rows = ledger(calls)
    require(decode_calls(calls)==calls and len(rows)==3072,"fixture coverage")
    check = [r for r in rows if r["market"]=="1" and r["unit"]=="credits" and r["arm"]=="check"]
    require(check[2]["released"]=="1" and check[16]["close"]=="0" and
            check[17]["active"]=="none","refund or fallback")
    audit.verify(calls,order_rows(),rows)
    print("Independent corruption tests",audit.tests(calls,order_rows(),rows))
    raw[0].update(status="late",ms="20000",pick="-",scores="-")
    require(not ledger(decode_calls(raw,True)),"failed call accepted")
    print("Fresh cases, conditional subsidies, common draws, spending and balances verified")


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
        export(args.fixture,synthetic(),True)
    if args.ingest:
        export(HERE,raw_rows(args.ingest))
    if not any(vars(args).values()):
        calls,rows = recorded()
        print("Verified",len(calls),"calls and",len(rows),"paired accounts")
