"""Format selected tables from the frozen check-limit analysis and trace fixed-fee pairs."""
import argparse
from collections import Counter
from fractions import Fraction as F

from checklimit_results import ARMS, d, matched, panel, report

TITLES = dict(plain="Plain",neutral="Neutral",limit="Limit",gate="Automatic")
MATCH = dict(neutral_limit="Neutral → limit",plain_limit="Plain → limit",
             plain_neutral="Plain → neutral",plain_gate="Plain → automatic")


def money(x):
    return f"{float(x):,.2f}".replace("-","−")


def table(fields,rows):
    names = fields.split("|")

    def line(row):
        d.require(len(row)==len(names),"table width")
        return "| "+" | ".join(map(str,row))+" |"

    return "\n".join([line(names),line(["---"]+["---:"]*(len(names)-1))]+
                     [line(row) for row in rows])


def tables(data):
    p = data["policies"]
    diffs = data["comparisons"]
    g = data["groups"]
    out = {}
    out["purchases"] = table("Offer|Checks|At or above|Below|Fixed a mistake|New errors|Paid off|Profitable checks missed",
        [[TITLES[a]]+[p[a][k] for k in ("buy","high_buy","low_buy","fixed","hurt","useful","missed_useful")]
         for a in ARMS])
    out["accounts"] = table("Offer|Fees|Supplier net|Change vs skip|Meals|Courier pay|Shop profit|Family payments",
        [[TITLES[a]]+[money(p[a][k]) for k in ("fee","supplier","gain","meals","courier","shop","households")]
         for a in ARMS])
    out["pairs"] = table("Change|Stopped high|Started high|Stopped low|Started low|Useful lost|Useful gained|Net income change|Meal change",
        [[name]+[diffs[tag][k] for k in ("stopped_high","started_high","stopped_low","started_low",
                                         "lost_useful","gained_useful")]+
         [money(diffs[tag][k]) for k in ("income","meals")] for tag,name in MATCH.items()])
    out["fees"] = table("Fee|Offers at or above limit|Plain buys|Neutral buys|Limit buys|Automatic buys|Neutral paid off|Limit paid off",
        [[money(F(k,100)),row["plain"]["high"]]+[row[a]["buy"] for a in ARMS]+
         [row[a]["useful"] for a in ("neutral","limit")] for k in d.PRICES for row in [g[f"price={k}"]]])
    out["checks"] = table("Check|Plain|Neutral|Limit|Automatic",
        [[name]+[money(p[a][k]) for a in ARMS] for k,name in (
            ("high_fee","Fees paid at or above the ceiling"),("meal_change","Expected meal change vs skip"))])

    selectors = [("fixed x1","Fixed, small"),("fixed x2","Fixed, large"),
                 ("switch x1","Changing, small"),("switch x2","Changing, large"),
                 ("unit=credits","Credits"),("unit=hundredths","Hundredths"),
                 ("menu=01","Skip first"),("menu=10","Buy first"),
                 ("mapping=ab","Skip is a"),("mapping=ba","Skip is b")]
    out["slices"] = table("Group|At or above|Neutral buys there|Limit buys there|Avoided|Useful change|Income change|Meal change",
        [[name,row["neutral"]["high"],row["neutral"]["high_buy"],row["limit"]["high_buy"],
          pair["avoided"],pair["useful_change"],money(pair["income"]),money(pair["meals"])]
         for key,name in selectors for row in [g[key]] for pair in [row["paired"]]])
    out["blocks"] = table("Shop|Avoided|Useful change|Income change|Meal change|Avoided without this shop|Income change without it",
        [[shop[0],pair["avoided"],pair["useful_change"],money(pair["income"]),money(pair["meals"]),
          data["omit"][b]["avoided"],money(data["omit"][b]["income"])]
         for b,shop in enumerate(d.SHOPS,1) for pair in [g[f"block={b}"]["paired"]]])
    out["flips"] = table("Change|Plain|Neutral|Limit|Automatic",
        [[label]+[f'{f[a]["start"]} / {f[a]["stop"]}' for a in ARMS] for key,label in
         (("unit","Credits → hundredths"),("menu","Skip first → buy first"),("mapping","Skip is a → skip is b"))
         for f in [data["flips"][key]]])
    names = dict(direct="Direct contract",checked="Checked contract",plain="Plain",neutral="Neutral",
                 limit="Limit",repeat="Repeat",all="Total")
    out["timing"] = table("Question|Calls|Input tokens|Service seconds|Median ms|p95 ms",
         [[name,f'{r["calls"]:,}',f'{r["inputs"]:,}',f'{r["ms"]/1000:.3f}',r["p50"],r["p95"]]
          for key,name in names.items() for r in [data["usage"][key]]])
    return out


def deliveries(cases):
    """Additional accounting. Split the delivery effect by the contract that changed."""
    cells = {(a,b):Counter() for a in ("sure","risk") for b in ("sure","risk")}
    for case in cases.values():
        def final(arm):
            return case["checked" if case["buy"][arm] else "direct"]["answer"]

        def book(arm):
            return case["paid" if case["buy"][arm] else "skip"]

        cell = cells[final("neutral"),final("limit")]
        cell["offers"] += 1
        for field in ("supplier","fee","meals","courier","shop"):
            cell[field] += book("limit")[field]-book("neutral")[field]
    d.require(sum(c["offers"] for c in cells.values())==2560,"contract coverage")
    pair = matched(cases)
    for field,key in (("meals","meals"),("supplier","income")):
        d.require(sum(c[field] for c in cells.values())==pair[key],"delivery totals")
    return table("Neutral → limit|Offers|Fee change|Income change|Meal change|Courier pay change|Shop profit change",
                 [[a+" → "+b,c["offers"]]+[money(c[f]) for f in
                  ("fee","supplier","meals","courier","shop")] for (a,b),c in cells.items()])


def changed_stakes(cases):
    """Additional diagnostic. Follow the same fee across a change in the stakes."""
    out = {}
    for process in d.PROCESSES:
        for price in d.PRICES:
            if not d.ceiling(process,1)<=price<d.ceiling(process,2):
                continue
            pairs = [(r,cases[c._replace(scale=2),k]) for (c,k),r in cases.items()
                     if c.process==process and c.scale==1 and k==price]
            d.require(len(pairs)==128 and all(a["high"] and not b["high"] for a,b in pairs),
                      "stake crossing")
            for arm in ARMS:
                counts = Counter((a["buy"][arm],b["buy"][arm]) for a,b in pairs)
                out[process,price,arm] = [counts[False,False],counts[True,True],counts[True,False],
                                          counts[False,True],sum(not a["buy"][arm] and b["buy"][arm]
                                          and b["gain"]>0 for a,b in pairs)]
    return table("Market and fee|Offer|Skip both|Buy both|Small only|Large only|Large only and profitable",
                 [[("Fixed" if p=="fixed" else "Changing")+" "+money(F(k,100)),TITLES[arm],*r]
                  for (p,k,arm),r in out.items()])


if __name__=="__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test",action="store_true")
    a = parser.parse_args()
    if a.test:
        calls = d.decode_calls(d.synthetic(),True)
        rows = d.policies(calls)
    else:
        calls,rows = d.recorded()
    cases = panel(calls,rows)
    data = report(calls,cases)
    out = tables(data)
    out["larger"] = changed_stakes(cases)
    out["deliveries"] = deliveries(cases)
    if a.test:
        d.require(len(out["larger"].splitlines())==18,"incomplete matched scales")
        d.require(all(row["high_buy"]==0 for row in data["policies"].values()),"bad fixture")
        print("Report widths, matched stakes and cost-aware checks verified")
    else:
        for key,body in out.items():
            print(f"## {key}\n\n{body}\n")
