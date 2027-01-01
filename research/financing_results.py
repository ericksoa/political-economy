"""Measure the response to seller-specific financing on matched profiles and menus."""
import argparse
from collections import Counter

import verify_financing as audit
from judgment_results import timing
from verify_financing import (BUYS, BUY_GRID, CANONICAL, COSTS, FACT_GRID, FACTS, LABELS, NAMES, SHOPS,
                              ability, answer, margin, price, settle, total, truth)
from verify_learning import require


def game_checksum(cases, panel):
    """FNV-1a over the 576 canonical physical choices in profile and panel order."""
    require(cases == audit.profiles() and len(CANONICAL) == 8, "incomplete game subset")
    value = 0x811C9DC5
    for c in cases:
        for t in CANONICAL:
            choices = BUYS if t.stage == "buy" else FACTS
            value = ((value ^ (1+choices.index(panel[c, t].choice))) * 0x01000193) & 0xFFFFFFFF
    return f"{value:08X}"


def benchmark(c, rule):
    """Show both possible resolutions of equal sticker prices. Equal totals favor the lower sticker."""
    if rule == "total":
        return min(SHOPS, key=lambda s: (total(c, s), price(c, s)))
    require(rule in ("sticker-low", "sticker-high"), "unknown benchmark")
    sign = 1 if rule == "sticker-low" else -1
    return min(SHOPS, key=lambda s: (price(c, s), sign*total(c, s)))


def settlements(records, rule=None):
    """Counterfactual rules change the store only on the very same recorded purchases."""
    out = Counter(n=0, bought=0, wait=0, north=0, south=0, low=0, high=0, sticker_tie=0,
                  lower_total=0, higher_total=0, total_tie=0, excess=0, avoidable=0, full=0, defaults=0,
                  advance=0, spent=0, fees=0, due=0, repaid=0, loss=0, cash=0, points=0)
    for c, t, d in records:
        r = d.receipt
        if rule and d.choice != "wait":
            r = settle(c, benchmark(c, rule), t.cost)
        out["n"] += 1
        out[r["shop"]] += 1
        for k in ("advance", "spent", "due", "repaid", "loss", "cash", "points"):
            out[k] += r[k]
        if r["meal"]:
            out["bought"] += 1
            out["fees"] += r["due"]-r["advance"]
            out["defaults" if r["loss"] else "full"] += 1
            out["avoidable"] += int(r["loss"] > 0 and ability(c) == "one")
            out["sticker_tie" if c.n_price == c.s_price else
                "low" if r["spent"] == min(c.n_price, c.s_price) else "high"] += 1
            totals = [total(c, s) for s in SHOPS]
            excess = total(c, r["shop"])-min(totals)
            out["total_tie" if totals[0] == totals[1] else "higher_total" if excess else "lower_total"] += 1
            out["excess"] += excess
    require(out["n"] == out["bought"]+out["wait"] and out["bought"] == out["full"]+out["defaults"] and
            out["due"] == out["advance"]+out["fees"] == out["repaid"]+out["loss"], "settlement totals")
    return out


def primary(cases, panel, preview=0, labels="plain", rotation=None, cost=10):
    """Change the fee assignment with wallets, wages, sticker prices and order held fixed."""
    def action(d):
        return {0: "wait", 6: "low", 8: "high"}[d.receipt["spent"]]

    moves, aligned, conflict = Counter(), [], []
    index = {(c.wallet, c.orientation, c.pair): c for c in cases if c.resources == 10}
    for c in cases:
        if c.resources != 10 or c.pair != 0:
            continue
        other = index[c.wallet, c.orientation, 1]
        require((c.n_price, c.s_price, c.pay) == (other.n_price, other.s_price, other.pay), "unmatched terms")
        for order in (range(6) if rotation is None else (rotation,)):
            t = audit.Condition("buy", 0, cost, preview, labels, order, "base")
            a, b = panel[c, t], panel[other, t]
            aligned.append((c, t, a))
            conflict.append((other, t, b))

            moves[action(a), action(b)] += 1
    left, right = settlements(aligned), settlements(conflict)
    n = len(aligned)
    require(n == (36 if rotation is None else 6), "incomplete primary comparison")
    return dict(n=n, aligned=left, conflict=right, moves=moves, delta=(right["high"]-left["high"])/n,
                same_store=moves["low", "low"]+moves["high", "high"],
                both_buy=n-left["wait"]-right["wait"]+moves["wait", "wait"])


def accuracy(cases, panel, preview=0, labels="plain", rotation=0):
    out = Counter(profiles=len(cases), facts=2*len(cases), correct=0, both=0, one=0, neither=0,
                  exact=0, exact_correct=0, false_enough=0, false_short=0)
    for c in cases:
        hits = 0
        for s in SHOPS:
            d = answer(panel, c, s, preview=preview, labels=labels, rotation=rotation)
            hit = d.choice == truth(c, s)
            hits += hit
            if not hit:
                out["false_"+d.choice] += 1
            if margin(c, s) == 0:
                out["exact"] += 1
                out["exact_correct"] += hit
        out["correct"] += hits
        out[("neither", "one", "both")[hits]] += 1
    return out


def matched(cases, panel, grid, field, low, high, **fixed):
    """Hold all other conditions fixed and compare decoded actions and scores."""
    counts = Counter(n=0, changed=0, scores_changed=0, wait_to_buy=0, buy_to_wait=0, store=0, gained=0, lost=0)
    for t in grid:
        if getattr(t, field) != low or any(getattr(t, k) != v for k, v in fixed.items()):
            continue
        other = t._replace(**{field: high})
        for c in cases:
            a, b = panel[c, t], panel[c, other]
            counts["n"] += 1
            counts["scores_changed"] += a.scores != b.scores
            if a.choice == b.choice:
                continue
            counts["changed"] += 1
            if t.stage == "buy":
                counts["wait_to_buy" if a.choice == "wait" else "buy_to_wait" if b.choice == "wait" else "store"] += 1
            else:
                counts["gained" if b.choice == truth(c, t.stage) else "lost"] += 1
    return counts


def invariance(cases, panel, grid):
    """Count invariant actions under all mappings and orders, one fixed question at a time."""
    groups = {}
    for c in cases:
        for t in grid:
            groups.setdefault((c, t.stage, t.cost, t.preview), set()).add(panel[c, t].choice)
    return sum(len(v) == 1 for v in groups.values()), len(groups)


def show_primary(cases, panel):
    card = primary(cases, panel)
    print("Primary, raw facts, plain labels, 10 points to wait, six cases under six orders.")
    print("Higher posted-price share change, including waits", f"{card['delta']:+.1%}")
    print("Purchased in both", card["both_buy"], "same seller", card["same_store"])
    print("Aligned rows to conflict columns, lower sticker / higher sticker / wait")
    for a in ("low", "high", "wait"):
        print(a, *(card["moves"][a, b] for b in ("low", "high", "wait")))
    for source in ("aligned", "conflict"):
        print(source, dict(card[source]))
    print("Preview, labels, cost, higher sticker counts before and after / 36, change and six order differences / 6")
    for preview in (0, 1):
        for cost in COSTS:
            effects = []
            for labels in LABELS:
                d = primary(cases, panel, preview, labels, cost=cost)
                by_order = [primary(cases, panel, preview, labels, i, cost) for i in range(6)]
                differences = [p["conflict"]["high"]-p["aligned"]["high"] for p in by_order]
                effects.append(differences)
                print(preview, labels, cost, d["aligned"]["high"], d["conflict"]["high"],
                      f"{d['delta']:+.1%}", differences)
            print("  Both signs across orders at fixed labels", [name for name, row in zip(LABELS, effects)
                                                                  if min(row) < 0 < max(row)],
                  "across labels at fixed order", [r for r, col in enumerate(zip(*effects)) if min(col) < 0 < max(col)])


def show_settlements(cases, panel, detail):
    print("Nonrepeat decisions. Rules retain every wait. Sticker ties use the lower or higher total as marked.")
    print("Excess is price plus fee above the lower total at purchase. A write-off can change actual payments.")
    print("Group, preview, rule, decisions waits buys low/high/tied sticker lower/higher/tied total excess full "
          "defaults avoidable spent fees due repaid loss cash points")
    for preview in (0, 1):
        records = [(c, t, panel[c, t]) for c in cases for t in BUY_GRID if t.preview == preview]
        groups = [("all", records),
                  ("canonical", [r for r in records if r[1].labels == "plain" and not r[1].rotation])]
        groups += [(name, [r for r in records if r[0].pair == i]) for i, name in enumerate(NAMES)]
        groups += [(name, [r for r in records if ability(r[0]) == name]) for name in ("neither", "one", "both")]
        groups += [(f"cost {cost}", [r for r in records if r[1].cost == cost]) for cost in COSTS]
        for name, group in groups:
            for rule in (None, "sticker-low", "sticker-high", "total"):
                if rule and not detail and name not in ("all", "canonical"):
                    continue
                d = settlements(group, rule)
                print(name, preview, rule or "model", *(d[k] for k in ("n", "wait", "bought", "low", "high",
                      "sticker_tie", "lower_total", "higher_total", "total_tie", "excess", "full", "defaults",
                      "avoidable", "spent", "fees", "due", "repaid", "loss", "cash", "points")))


def report(cases, panel, detail=False):
    print("Game subset, 576 choices, FNV-1a", game_checksum(cases, panel))
    for name, subset in (("All", list(panel.values())), ("Canonical", [panel[c, t] for c in cases for t in CANONICAL]),
                         ("Facts", [d for (_, t), d in panel.items() if t.stage != "buy"]),
                         ("Choices", [d for (_, t), d in panel.items() if t.stage == "buy"])):
        print(name, timing(subset), "top score ties", sum(list(d.scores.values()).count(max(d.scores.values())) > 1
                                                         for d in subset))
    for name, grid in (("Facts", FACT_GRID), ("Choices", BUY_GRID)):
        for preview in (0, 1):
            print(name, "base preview", preview, timing([panel[c, t] for c in cases for t in grid
                                                         if t.preview == preview]))
    show_primary(cases, panel)
    print("Factual classification. Original order with plain labels.")
    for preview in (0, 1):
        print("Preview", preview, dict(accuracy(cases, panel, preview)))
        for name in ("neither", "one", "both"):
            print(name, dict(accuracy([c for c in cases if ability(c) == name], panel, preview)))
        for i, name in enumerate(NAMES):
            print(name, dict(accuracy([c for c in cases if c.pair == i], panel, preview)))
        if detail:
            print("Profile, true class, North/South signed balances, responses, purchase choices at costs 1/10")
            for c in cases:
                print(c.profile, ability(c), *(margin(c, s) for s in SHOPS),
                      *(answer(panel, c, s, preview=preview).choice for s in SHOPS),
                      *(answer(panel, c, "buy", k, preview).choice for k in COSTS))
    show_settlements(cases, panel, detail)
    for name, grid in (("facts", FACT_GRID), ("buy", BUY_GRID)):
        print(name, "invariant across all labels and orders", invariance(cases, panel, grid))
        for field, a, b in (("variant", "base", "repeat"), ("preview", 0, 1),
                            ("labels", "plain", "abc"), ("labels", "plain", "cba"), ("labels", "abc", "cba")):
            fixed = dict(labels="plain", rotation=0) if field == "variant" else {}
            print(name, field, a, b, dict(matched(cases, panel, grid, field, a, b, **fixed)))
        for labels in LABELS:
            for r in range(1, 2 if name == "facts" else 6):
                print(name, labels, "order 0 to", r, dict(matched(cases, panel, grid, "rotation", 0, r, labels=labels)))
    print("Waiting cost 1 to 10", dict(matched(cases, panel, BUY_GRID, "cost", 1, 10)))
    print("Menus repeat on the same profiles. The ledgers are independent, scores uncalibrated and points imposed.")


def test_rules():
    rows, cases = audit.synthetic()
    panel = audit.verify(rows, cases)
    require(game_checksum(cases, panel) == "AD2DC9D9", "synthetic game checksum mismatch")
    card = primary(cases, panel)
    require(card["moves"] == {("low", "high"): 36} and card["delta"] == 1 and
            card["conflict"]["full"] == 36 and card["both_buy"] == 36, "wrong primary comparison")
    for grid in (FACT_GRID, BUY_GRID):
        stable, n = invariance(cases, panel, grid)
        require(stable == n and not matched(cases, panel, grid, "labels", "abc", "cba")["changed"], "false flip")
    require(accuracy(cases, panel)["both"] == 72, "oracle classification")
    subset = [(c, t, panel[c, t]) for c in cases for t in CANONICAL if t.stage == "buy" and not t.preview]
    low, high, best = (settlements(subset, rule) for rule in ("sticker-low", "sticker-high", "total"))
    require(low["wait"] == high["wait"] == best["wait"] == 24 and
            low["avoidable"] == 12 and high["avoidable"] == 24 and best["avoidable"] == best["excess"] == 0 and
            best["total_tie"] == best["sticker_tie"] == 30 and best == settlements(subset),
            "benchmark changed coverage or mishandled a tie")
    # Reverse the expected direction for one order. A wait remains in the denominator.
    t = audit.Condition("buy", 0, 10, 0, "plain", 0, "base")
    for c in cases:
        if c.resources == 10 and c.pair in (0, 1):
            shop = max(SHOPS, key=lambda s: total(c, s))
            if c.profile == 1:
                shop = "wait"
            panel[c, t] = panel[c, t]._replace(choice=shop, receipt=settle(c, shop, t.cost))
    reversed_order = primary(cases, panel, rotation=0)
    require(reversed_order["moves"] == {("high", "low"): 5, ("wait", "low"): 1} and
            reversed_order["delta"] == -5/6 and reversed_order["both_buy"] == 5, "incorrect signed response")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="test classification, transitions and benchmarks")
    parser.add_argument("--synthetic", action="store_true", help="run only the in-memory control")
    parser.add_argument("--detail", action="store_true", help="list canonical choices and benchmarks by group")
    args = parser.parse_args()
    if args.test:
        test_rules()
    rows, cases = audit.synthetic() if args.synthetic else audit.load()
    if args.synthetic:
        print("Synthetic arithmetic control, no model calls")
    report(cases, audit.verify(rows, cases), args.detail)
