"""Supplemental tabulations for the prespecified presentation controls. No new model calls."""
import argparse
from collections import Counter
from itertools import groupby
from statistics import median

import order_results as stats
import verify_order as audit
from order_design import DISPLAYS, MENUS, ACTIONS
from verify_learning import require


def voted(panel, model, display):
    """Hold one budget, mapping and schema fixed, then give each menu exactly one vote."""
    cells = stats.groups(stats.grid(panel, model, display), "menu")
    result = {}
    for t, ds in cells.items():
        choice = stats.winner(ds)
        result[t] = choice
    for axis in ("schema", "mapping"):
        def key(t):
            return (t.profile, t.mapping if axis == "schema" else t.schema)
        changed = complete = invariant = 0
        for _, group in groupby(sorted(result, key=key), key=key):
            votes = [result[t] for t in group]
            require(len(votes) == 6, "incomplete voting group")
            if all(x in ACTIONS for x in votes):
                complete += 1
                changed += len(set(votes)) > 1
                invariant += len(set(votes)) == 1
        print("After plurality", axis, "changed", changed, "same", invariant,
              "unresolved", 48-complete, "out of 48")
    print("All votes", dict(Counter(result.values())))
    return result


def report(panel, model):
    base = "short" if model == "qwen" else "scorer"
    for d in DISPLAYS:
        if model == "decision" or d == "raw":
            g = stats.grid(panel,model,d)
            print(model, d, "full grid by profile, wins over 216 menus",
                  [sum(x.success for t,x in g.items() if t.profile == j) for j in range(8)])
            print("Profiles with a single physical action in all 216 combinations",
                  [j for j in range(8) if len({x.choice for t,x in g.items() if t.profile == j}) == 1
                   and all(x.status == "ok" for t,x in g.items() if t.profile == j)])
            print("Groups with full repayment in all six orders",
                  sum(all(x.success for x in ds) for ds in stats.groups(g, "menu").values()), "/ 288")
            voted(panel,model,d)
        for effort in (("short","long","natural") if model == "qwen" else ("scorer",)):
            h = stats.fixed(panel,effort,d)
            print(d, effort, "fully repaid by profile / 6",
                  [sum(x.success for t,x in h.items() if t.profile == j) for j in range(8)])
            print("Fully repaid by menu / 8",
                  [sum(x.success for t,x in h.items() if t.menu == m) for m in MENUS])
            print("End status", dict(Counter(x.status for x in h.values())))
            print("elapsed", stats.timing(list(h.values())))
    g = (stats.fixed(panel,base,"neutral") if model=="qwen" else stats.grid(panel,model,"neutral"))
    print("Token differences, total minus stock ID",
          dict(Counter(panel[t._replace(display="total")].input-x.input for t,x in g.items()
                       if x.input is not None and panel[t._replace(display="total")].input is not None)))
    if model == "qwen":
        for d in DISPLAYS:
            g = stats.fixed(panel, "short",d)
            for level in ("long", "natural"):
                pairs = [(x,panel[t._replace(effort=level)]) for t,x in g.items()]
                valid = [(a,b) for a,b in pairs if a.status==b.status=="ok"]
                print("Valid pairs",d,level,len(valid),"short and comparison full",
                      sum(a.success for a,b in valid),sum(b.success for a,b in valid))
                for key, sample in (("all", pairs), ("both valid", valid)):
                    deltas = [b.output-a.output for a,b in sample
                              if a.output is not None and b.output is not None]
                    print(key, "higher total output", sum(x>0 for x in deltas), "of", len(deltas),
                          "known pairs, median change", median(deltas) if deltas else None)
    for j in (4,5):
        print("Example profile",j,"in order",MENUS)
        for d in DISPLAYS:
            h = stats.fixed(panel,base,d)
            print(d,[x.choice or x.status for t,x in h.items() if t.profile==j])


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--model", choices=audit.MODELS)
    p.add_argument("--synthetic", action="store_true")
    args = p.parse_args()
    for key in ([args.model] if args.model else audit.MODELS):
        report(audit.verify(key, audit.synthetic(key) if args.synthetic else audit.load(key)),key)
