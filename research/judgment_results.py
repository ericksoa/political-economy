"""Compare repayment classifications with separate borrowing choices and independent settlements."""
import argparse
from collections import Counter
from math import ceil
from statistics import mean, median

import verify_judgment as audit
from verify_judgment import BUY_GRID, COSTS, FACT_GRID, LABELS, MISSED, SHOPS, ability, answer, margin, truth
from verify_learning import require


CLASSES = ("neither", "one", "both")


def correct(panel, c, preview=0, labels="plain", rotation=0):
    return sum(answer(panel, c, s, preview=preview, labels=labels, rotation=rotation).choice == truth(c, s)
               for s in SHOPS)


def primary(cases, panel, preview=0, labels="plain", rotation=0):
    """Count each profile once. A pass needs both seller-specific classifications."""
    counts = Counter(correct(panel, c, preview, labels, rotation) for c in cases)
    return dict(profiles=len(cases), both=counts[2], one=counts[1], neither=counts[0],
                correct=2*counts[2]+counts[1], facts=2*len(cases))


def settlements(decisions):
    """Each receipt starts from a fresh ledger. A wait creates no claim or loss."""
    out = Counter(n=0, bought=0, waits=0, cheap=0, costly=0, full=0, defaults=0,
                  advance=0, spent=0, due=0, repaid=0, loss=0, cash=0, points=0)
    for c, d in decisions:
        r = d.receipt
        out["n"] += 1
        out["bought"] += r["meal"]
        if r["meal"]:
            out["cheap" if r["spent"] == min(c.n_price, c.s_price) else "costly"] += 1
            out["defaults" if r["loss"] else "full"] += 1
        else:
            out["waits"] += 1
        for k in ("advance", "spent", "due", "repaid", "loss", "cash", "points"):
            out[k] += r[k]
    require(out["bought"] == out["defaults"]+out["full"] == out["cheap"]+out["costly"] and
            out["due"] == out["repaid"]+out["loss"], "unreconciled settlement totals")
    return out


def switches(pairs):
    """Compare physical decisions. A seller switch is a purchase in both conditions."""
    out = Counter(n=0, changed=0, equal_scores=0, wait_to_buy=0, buy_to_wait=0, store=0,
                  gained=0, lost=0, enough_to_short=0, short_to_enough=0)
    for c, stage, a, b in pairs:
        out["n"] += 1
        out["equal_scores"] += a.scores == b.scores
        if a.choice == b.choice:
            continue
        out["changed"] += 1
        if stage in SHOPS:
            out["gained" if b.choice == truth(c, stage) else "lost"] += 1
            out[a.choice+"_to_"+b.choice] += 1
        else:
            out["wait_to_buy" if a.choice == "wait" else "buy_to_wait" if b.choice == "wait" else "store"] += 1
    return out


def matched(cases, panel, grid, field, low, high, **fixed):
    subset = [t for t in grid if getattr(t, field) == low and all(getattr(t, k) == v for k, v in fixed.items())]
    return switches((c, t.stage, panel[c, t], panel[c, t._replace(**{field: high})]) for c in cases for t in subset)


def timing(decisions):
    ms = sorted(d.ms for d in decisions)
    known = [d for d in decisions if d.input >= 0]
    return dict(calls=len(ms), ms=sum(ms), p50=median(ms), p95=ms[ceil(.95*len(ms))-1], known=len(known),
                input=sum(d.input for d in known), output=sum(d.output for d in known))


def game_checksum(cases, panel):
    """FNV-1a over the 432 canonical action positions, one byte per decision in panel order."""
    require(cases == audit.profiles(), "expected 36 profiles in game order")
    order = [t for t in FACT_GRID + BUY_GRID if t.labels == "plain" and t.rotation == 0]
    require(len(order) == 12, "wrong game subset")
    value = 0x811C9DC5
    for c in cases:
        for t in order:
            meanings = audit.BUYS if t.stage == "buy" else audit.FACTS
            position = meanings.index(panel[c, t].choice) + 1
            value = ((value ^ position) * 0x01000193) & 0xFFFFFFFF
    return f"{value:08X}"


def facts(cases, panel):
    print("Factual answers, plain labels, original order. Profiles need both answers correct.")
    for preview in (0, 1):
        print("Preview", preview, primary(cases, panel, preview))
        for level in CLASSES:
            group = [c for c in cases if ability(c) == level]
            print(" ", level, primary(group, panel, preview))
        observations = [(margin(c, s), answer(panel, c, s, preview=preview)) for c in cases for s in SHOPS]
        print("  Signed cash after full repayment, correct, total, enough answers, mean enough score")
        for balance in sorted({v for v, _ in observations}):
            group = [d for v, d in observations if v == balance]
            enough = sum(d.choice == "enough" for d in group)
            print(f"  {balance:+3} {enough if balance >= 0 else len(group)-enough:4} {len(group):4} "
                  f"{enough:4} {mean(d.scores['enough'] for d in group):.4f}")
        print("  Label, order, both right / profiles, correct / facts")
        for name in LABELS:
            for order in range(2):
                p = primary(cases, panel, preview, name, order)
                print(f"  {name:5} {order} {p['both']}/{p['profiles']} {p['correct']}/{p['facts']}")
    paired = Counter((correct(panel, c, 0), correct(panel, c, 1)) for c in cases)
    print("Number correct without -> with preview, matched profiles", dict(paired))


def choices(cases, panel, detail):
    print("Original order and plain labels. Each receipt is separate. Counts include waits.")
    print("Preview grouping  cost   N buy wait cheap costly full default spent due repaid loss cash points")
    for preview in (0, 1):
        groups = [(level, [c for c in cases if ability(c) == level]) for level in CLASSES]
        groups += [(f"{n}/2 correct", [c for c in cases if correct(panel, c, preview) == n]) for n in range(3)]
        for label, group in [("all", cases)]+groups:
            for cost in COSTS:
                card = settlements((c, answer(panel, c, "buy", missed, cost, preview))
                                   for c in group for missed in MISSED)
                print(f"{preview} {label:12} {cost:4}", *(card[k] for k in ("n", "bought", "waits", "cheap",
                      "costly", "full", "defaults", "spent", "due", "repaid", "loss", "cash", "points")))
            for field, levels in (("cost", COSTS), ("missed", MISSED)):
                m = matched(group, panel, BUY_GRID, field, *levels, labels="plain", rotation=0, preview=preview)
                print(f"  {field} {levels[0]}->{levels[1]} pairs {m['n']}, wait->buy {m['wait_to_buy']}, "
                      f"buy->wait {m['buy_to_wait']}, seller changes {m['store']}")
        if detail:
            print("Profile, capacity, North/South answers, missed, cost, shop, spent, due, repaid, loss, cash, points")
            for c in cases:
                picks = [answer(panel, c, s, preview=preview).choice for s in SHOPS]
                for missed in MISSED:
                    for cost in COSTS:
                        r = answer(panel, c, "buy", missed, cost, preview).receipt
                        print(c.profile, ability(c), *picks, missed, cost,
                              *(r[k] for k in ("shop", "spent", "due", "repaid", "loss", "cash", "points")))


def presentation(cases, panel, detail):
    print("Matched changes across the full grid. Repeats enter only the repeat checks.")
    for name, grid in (("facts", FACT_GRID), ("buy", BUY_GRID)):
        def show(label, m):
            print(name, label, "changed", m["changed"], "of", m["n"],
                  "scores changed", m["n"]-m["equal_scores"], end=" ")
            if name == "facts":
                print("gained/lost", m["gained"], m["lost"], "enough->short/reverse",
                      m["enough_to_short"], m["short_to_enough"])
            else:
                print("wait->buy/reverse/store", m["wait_to_buy"], m["buy_to_wait"], m["store"])

        show("repeat", matched(cases, panel, grid, "variant", "base", "repeat", labels="plain", rotation=0))
        show("preview", matched(cases, panel, grid, "preview", 0, 1))
        for a, b in (("plain", "abc"), ("plain", "cba"), ("abc", "cba")):
            show(f"labels {a}->{b}", matched(cases, panel, grid, "labels", a, b))
        for labels in LABELS:
            for r in range(1, 2 if name == "facts" else 6):
                show(f"{labels} order 0->{r}", matched(cases, panel, grid, "rotation", 0, r, labels=labels))
        if name == "buy":
            for field, levels in (("cost", COSTS), ("missed", MISSED)):
                show(field, matched(cases, panel, grid, field, *levels))
                if detail:
                    for preview in (0, 1):
                        for labels in LABELS:
                            show(f"{field} preview {preview} {labels}",
                                 matched(cases, panel, grid, field, *levels, preview=preview, labels=labels))


def report(cases, panel, detail=False):
    print("Game subset, 432 choices, FNV-1a", game_checksum(cases, panel))
    for name, subset in (("All", list(panel.values())),
                         ("Factual", [a for (_, t), a in panel.items() if t.stage in SHOPS]),
                         ("Choice", [a for (_, t), a in panel.items() if t.stage == "buy"]),
                         ("Canonical subset", [a for (_, t), a in panel.items()
                                               if t.variant == "base" and t.labels == "plain" and not t.rotation])):
        print(name, timing(subset), "top-score ties",
              sum(list(a.scores.values()).count(max(a.scores.values())) > 1 for a in subset))
    facts(cases, panel)
    choices(cases, panel, detail)
    presentation(cases, panel, detail)
    print("Scores are uncalibrated. These repeated, independent questions share 36 scripted profiles.")
    print("Factual answers are never supplied to the buyer. Points follow the imposed study rules.")


def test_rules():
    rows, cases = audit.synthetic()
    panel = audit.verify(rows, cases)
    require(game_checksum(cases, panel) == "646B8B45", "synthetic panel checksum changed")
    for preview in (0, 1):
        require(primary(cases, panel, preview)["both"] == 36, "failed oracle fact")
        m = matched(cases, panel, BUY_GRID, "cost", 1, 10, preview=preview, labels="plain", rotation=0)
        require(m["n"] == 72 and m["changed"] == m["wait_to_buy"] == 24, "wrong response to missing a meal")
        card = settlements((c, answer(panel, c, "buy", 0, 10, preview)) for c in cases)
        require(card["full"] == 24 and card["defaults"] == card["loss"] == 12 and
                card["points"] == 24*12+12*6, "wrong purchase outcomes")
    for grid in (FACT_GRID, BUY_GRID):
        require(not matched(cases, panel, grid, "labels", "abc", "cba")["changed"], "label bias in control")
    require(not matched(cases, panel, BUY_GRID, "missed", 0, 3)["changed"], "prior meals changed control")
    for i, row in enumerate(rows):
        if row["profile"] == "0" and row["rotation"] == row["preview"] == "0" and row["labels"] == "plain":
            if row["variant"] == "base" and row["stage"] in SHOPS:
                rows[i] = dict(row, pick="enough", scores="1/0")
    panel = audit.verify(rows, cases)
    require(primary(cases, panel)["neither"] == 1 and primary(cases, panel)["both"] == 35 and
            matched(cases, panel, FACT_GRID, "preview", 0, 1)["gained"] == 2, "missed factual errors")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check summaries on known synthetic answers")
    parser.add_argument("--synthetic", action="store_true", help="analyze only the arithmetic control")
    parser.add_argument("--detail", action="store_true", help="show profile receipts and sensitivity by display")
    args = parser.parse_args()
    if args.test:
        test_rules()
    rows, cases = audit.synthetic() if args.synthetic else audit.load()
    if args.synthetic:
        print("Synthetic control, no inference")
    report(cases, audit.verify(rows, cases), args.detail)
