"""Compare prices at the instant of a funded loan choice, then trace purchases, jobs and collection."""
import argparse
from collections import Counter

import debt_results as debt
import framing_results as framing
import verify_price as audit
from verify_learning import SHOPS, require
from wholesale_results import SETTINGS


PATHS = audit.PATHS
load = audit.load
observations = audit.observations


def comparisons(turns):
    """Use physical shops after ordinary shopping, retries and earlier loans in the same queue."""
    counts = Counter(one_store=0, equal=0, opportunities=0, north=0, south=0,
                     cheaper=0, costlier=0, decline=0, foregone=0)
    details = []
    for e in turns:
        if not e["offered"]:
            continue
        costs = {shop: e[s+"_price"] - e["discount"] for s, shop in zip("ns", SHOPS) if e[s+"_stock"]}
        pick = e["reply"]
        require(e["bank"] >= 8 and costs and all(0 < v - e["wallet"] <= 8 for v in costs.values())
                and (pick == "wait" or pick in costs), "unfunded or unavailable option")
        if len(costs) < 2:
            counts["one_store"] += 1
            continue
        if costs["north"] == costs["south"]:
            counts["equal"] += 1
            continue
        cheaper = min(costs, key=costs.get)
        result = "decline" if pick == "wait" else "cheaper" if pick == cheaper else "costlier"
        # Both purchases finance one meal with the same claim. A refusal buys nothing.
        extra = 0 if pick == "wait" else costs[pick] - costs[cheaper]
        counts["opportunities"] += 1
        counts[result] += 1
        counts["foregone"] += extra
        if pick != "wait":
            counts[pick] += 1
        details.append(dict(turn=e, costs=costs, cheaper=cheaper, outcome=result, foregone=extra))
    require(counts["opportunities"] == counts["cheaper"] + counts["costlier"] + counts["decline"]
            == counts["north"] + counts["south"] + counts["decline"], "lost price comparison")
    return counts, details


def market(data, run, path, events=None):
    if events is None:
        events = observations(data)
    run = int(run)
    turns = [e for e in events if e["run"] == run and e["path"] == path]
    m = framing.market(data, run, path, turns)
    prices, details = comparisons(turns)
    require(prices["one_store"] + prices["equal"] + prices["opportunities"] == m["access"]["offers"],
            "missing or duplicate loan menus")
    m.update(prices=prices, comparisons=details)
    return m


def evaluate(data, events=None):
    return framing.evaluate(data, observations(data) if events is None else events, paths=PATHS, market_fn=market)


def first_comparison(markets, checks, before=PATHS[0], after=PATHS[1]):
    return framing.first_comparison(markets, checks, before, after)


def totals(markets, path):
    prices = Counter()
    for setting in SETTINGS[:5]:
        prices.update(markets[setting][path]["prices"])
    return *debt.totals(markets, path), prices


def detail(label, path, m):
    framing.detail(label, path, m)
    for case in m["comparisons"]:
        e = case["turn"]
        print("  Term", e["term"], "day", e["day"], "Home", e["home"]+1, "position", e["position"],
              "stock N/S", e["n_stock"], e["s_stock"], "cost N/S", case["costs"]["north"],
              case["costs"]["south"], "cash", e["wallet"], "bank", e["bank"], "chose", e["reply"],
              case["outcome"], "foregone", case["foregone"])


def report(data, calls, verbose=False):
    events = observations(data)
    checks = audit.alignment(data, events)
    markets = evaluate(data, events)
    print("Alignment flags", checks)
    framing.timing(data, calls)
    print("Meals and work cover terms 2–4. Loan counts begin on day 2 of term 2.")
    print("Unequal means two stocked stores with different net prices. Store names are physical.")
    print("Foregone credits are the extra paid at that checkout. Declines have no purchase premium.")
    print("Setting path | first reply | offers draws declines | unequal north south cheaper costlier declines "
          "foregone | meals T2 T3 T4 total | paid terms wages debt")
    for label, paths in markets.items():
        for path, m in paths.items():
            first = m["first_offer"]
            print(label, path, "|", first["reply"] if first else "-", "|",
                  *(m["access"][k] for k in ("offers", "draw", "decline")), "|",
                  *(m["prices"][k] for k in ("opportunities", "north", "south", "cheaper",
                                            "costlier", "decline", "foregone")), "|",
                  *m["meals_by_term"], m["sold"], "|", sum(m["paid_terms"]), sum(m["wages"]), sum(m["debt"]))
            if verbose:
                detail(label, path, m)
    print("Five settings, excluding Repeat A. We check for matching histories through the first post-switch offer.")
    for path in PATHS:
        if path != PATHS[0]:
            print(PATHS[0], "to", path, "first offer", dict(first_comparison(markets, checks, PATHS[0], path)))
        market_totals, credit, access, prices = totals(markets, path)
        print(path, dict(market_totals), dict(credit), dict(access), "loan price comparisons", dict(prices))
    print("Waiting may produce another offer. Later opportunity counts depend on prior choices.")


def test_rules():
    """One price pair in both directions, including waiting, equal prices and missing options."""
    base = dict(offered=True, bank=8, n_stock=1, s_stock=2, n_price=6, s_price=8, discount=1, wallet=4)
    turns = [dict(base, reply="north"), dict(base, reply="south"), dict(base, reply="wait"),
             dict(base, reply="south", n_price=8, s_price=6), dict(base, reply="north", s_price=6),
             dict(base, reply="south", n_stock=0), dict(base, offered=False, bank=7, reply="-")]
    counts, details = comparisons(turns)
    require(counts == Counter(opportunities=4, north=1, south=2, cheaper=2, costlier=1, decline=1,
                              foregone=2, equal=1, one_store=1) and
            [d["foregone"] for d in details] == [0, 2, 0, 0] and details[0]["costs"] == {"north": 5, "south": 7},
            "incorrect stock, discount or premium")
    for bad in (dict(bank=7), dict(wallet=5), dict(n_stock=0), dict(reply="-")):
        try:
            comparisons([{**turns[0], **bad}])
        except ValueError:
            continue
        raise AssertionError(f"accepted invalid price comparison {bad}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="show households and individual unequal-price menus")
    parser.add_argument("--test", action="store_true", help="check hand-worked price comparisons")
    args = parser.parse_args()
    if args.test:
        test_rules()
    report(*load(), args.detail)
