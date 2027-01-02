"""Reader-facing tables for the fiscal and household comparisons."""
import argparse

from mealpolicy_results import SETS, d, report
from mealpolicy_chart import NAMES, PANELS, signed


def number(x):
    return "—" if x is None else f"{float(x):,.2f}".replace("-","−")


def table(fields,rows,left=1):
    names = fields.split("|")

    def line(row):
        d.require(len(row)==len(names),"table width")
        return "| "+" | ".join(map(str,row))+" |"

    return "\n".join([line(names),line(["---"]*left+["---:"]*(len(names)-left))]+
                     [line(row) for row in rows])


def tables(data):
    out = {}
    comparisons = {"none_check":"Checks vs none","none_bonus":"Bonus vs none",
                   "check_bonus":"Bonus vs checks"}
    cases = [(tag,u,name,data[tag][u]["expected"]) for tag,u,name in PANELS]
    primary = data["primary"]["credits"]["expected"]
    out["primary"] = table("Policy|Meals|Change|Checks bought|Spent|Left|Credits per extra meal",
        [[NAMES[a],number(row["meals"]),signed(row["meals"]-primary["arms"]["none"]["meals"]),
          number(row["checks"]),number(row["spent"]),number(row["left"]),
          number(primary["contrasts"].get("none_"+a,{}).get("cost_per_extra"))]
         for a,row in primary["arms"].items()])
    out["meals"] = table("Markets and units|No subsidy|Checks|Bonus|Checks vs none|Bonus vs none|Bonus vs checks",
        [[name]+[number(r["arms"][a]["meals"]) for a in d.ARMS]+
         [signed(r["contrasts"][key]["meals"]) for key in comparisons] for tag,u,name,r in cases])
    out["treasury"] = table("Markets and units|Policy|Spent|Left|Credits per extra meal|Funded offers",
        [[name,NAMES[a],number(r["arms"][a]["spent"]),number(r["arms"][a]["left"]),
          number(r["contrasts"]["none_"+a]["cost_per_extra"]),number(r["arms"][a]["active"])]
         for tag,u,name,r in cases for a in ("check","bonus")],2)
    out["money"] = table("Markets|Policy|Family payments|City spending|Supplier net|Courier pay|Shop profit|Verifier",
        [[tag,NAMES[a]]+[number(r["arms"][a][k]) for k in
            ("family","spent","supplier","courier","shop","checks")]
         for tag,u,_,r in cases if u=="credits" for a in d.ARMS],2)
    out["families"] = table("Markets|Comparison|Higher|Lower|Same|Meal change 1–16|Meal change 17–32",
        [[tag,label,row["gained"],row["lost"],row["same"],signed(row["first"]),signed(row["last"])]
         for tag,u,_,r in cases if u=="credits" for key,label in comparisons.items()
         for row in [r["contrasts"][key]]],2)
    out["changes"] = table("Market|Checks vs none|Bonus vs none|Bonus vs checks",
        [[m]+[signed(r["contrasts"][k]["markets"][m]) for k in comparisons]
         for tag,u,_,r in cases if u=="credits" for m in SETS[tag]])
    out["omit"] = table("Markets|Comparison|More meals|Fewer|Tied|Change omitting one market",
        [[tag,label,sum(x>0 for x in v),sum(x<0 for x in v),sum(x==0 for x in v),
          " to ".join(signed(x) for x in row["omit"])] for tag,u,_,r in cases if u=="credits"
         for key,label in comparisons.items() for row in [r["contrasts"][key]]
         for v in [row["markets"].values()]],2)
    out["replay"] = table("Markets|Policy|Delivered|Gained|Lost|Spent|Left|Supplier|Courier|Shop|Verifier|Families",
        [[tag,NAMES[a],row["meals"],delta.get("gained","—"),delta.get("lost","—"),
          *[row[k] for k in ("spent","left","supplier","courier","shop","checks","family")]]
         for tag in SETS for a in d.ARMS for draw in [data[tag]["credits"]["draw"]]
         for row in [draw["arms"][a]] for delta in [draw["contrasts"].get("none_"+a,{})]],2)
    out["flips"] = table("Markets|Policy|Funding changed|Check changed|Contract changed|Delivery changed",
        [[tag,NAMES[a]]+[row[k] for k in ("funding","reached_buy","reached_contract","served")]
         for tag in SETS for a,row in data[tag]["sensitivity"].items()],2)
    out["timing"] = table("Request|Calls|Input tokens|Timed seconds|Median ms|p95 ms",
        [[label,f'{v["calls"]:,}',f'{v["inputs"]:,}',f'{v["ms"]/1000:.3f}',v["p50"],v["p95"]]
         for key,label in (("quote","Check decision"),("direct","Direct contract"),
                           ("checked","Checked contract"),("repeat","Repeat"),("all","Total"))
         for v in [data["usage"][key]]])
    return out


def households(rows,tag):
    """Number the orders that changed service on the shared draw, within each queue."""
    ledger = {(int(r["market"]),r["arm"],int(r["order"])):r
              for r in rows if r["unit"]=="credits"}

    def change(m,a):
        def delta(n):
            return int(ledger[m,a,n]["delivered"])-int(ledger[m,"none",n]["delivered"])
        end = next((n for n in d.SLOTS if ledger[m,a,n]["close"]=="0"),"—")
        return [end]+[", ".join(str(n) for n in d.SLOTS if delta(n)==v) or "—" for v in (1,-1)]

    return table("Market|Check funds end|Check gains|Check losses|Bonus funds end|Bonus gains|Bonus losses",
                 [[m,*change(m,"check"),*change(m,"bonus")] for m in SETS[tag]])


def trace(rows,market,order):
    picked = [r for r in rows if (r["market"],r["order"],r["unit"])==
              (str(market),str(order),"credits")]
    d.require(len(picked)==3,"missing illustration")
    return table("Policy|Opening|Check call|Contract call|Delivered|City pays|Closing|Supplier net",
        [[NAMES[r["arm"]],r["open"],r["decision"]+" #"+r["quote_id"],
          r["action"]+" #"+r["contract_id"],r["delivered"],r["spent"],r["close"],r["supplier"]]
         for r in picked])


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    args = p.parse_args()
    if args.test:
        calls = d.decode_calls(d.synthetic(),True)
        rows = d.ledger(calls)
    else:
        calls,rows = d.recorded()
    full = report(calls,rows)
    views = tables(full)
    views["order"] = trace(rows,6,6)
    for tag in SETS:
        views[tag+"_changes"] = households(rows,tag)
    if args.test:
        d.require(len(views["changes"].splitlines())==18 and "—" in views["primary"],"wrong units")
        print("Household pairs, queue panels, totals and undefined ratios formatted")
    else:
        for k,value in views.items():
            print(f"## {k}\n\n{value}\n")
