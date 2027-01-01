"""Audit the financing follow-up where the smallest fee stays at price 8 as the lowest total changes."""
import argparse
from collections import Counter

from financing_results import accuracy, invariance, matched, settlements
from judgment_results import timing
from verify_financing import (BOOK, BUY_GRID, CANONICAL, COSTS, FACT_GRID, HEADER, LABELS, SHOPS,
                              Case, Condition, Decision, options, price, schedule, settle, total, truth)
from verify_learning import expect, read, require
from verify_quality import distribution


TERMS = (((5, 4), (8, 3)), ((5, 6), (8, 1)))
PRICES = (5, 8, 0)  # zero means wait


class Crossing(Case):
    __slots__ = ()

    @property
    def pair(self):
        return self.profile//4 % 2

    @property
    def orientation(self):
        return self.profile//2 % 2


def profiles():
    cases = []
    for j in range(24):
        wallet = 2*(j//8)
        terms = TERMS[j//4 % 2]
        (np, nf), (sp, sf) = terms[::-1] if j//2 % 2 else terms
        cases.append(Crossing(j, wallet, np, sp, nf, sf, 10+2*(j % 2)-wallet))
    return cases


def load():
    return read("fee-cross.csv", HEADER), profiles()


def verify(rows, cases):
    """The original audit fixes 72 cases. Here reconstruct the same 104 calls for each new profile."""
    require(cases == profiles() and len(rows) == 2496, "expected 24 profiles and 2496 calls")
    stream, fields, panel = iter(rows), set(HEADER.split(",")), {}
    for c in cases:
        for t in schedule(c.profile):
            row = next(stream)
            tag = f"Fee crossing row {len(panel)+2}"
            require(isinstance(row, dict) and row.keys() == fields and all(isinstance(v, str) for v in row.values()),
                    f"{tag}: malformed record")
            decode, menu = options(t)
            expect(row, tag, **c._asdict(), **t._asdict(), menu="/".join(menu))
            raw = distribution(row, menu, tuple(decode), tag)
            scores = {decode[k]: v for k, v in raw.items()}
            choice = decode[row["pick"]]
            receipt = settle(c, choice, t.cost) if t.stage == "buy" else None
            expect(row, tag, **(receipt if receipt else dict.fromkeys(BOOK, "-")))
            panel[c, t] = Decision(choice, scores, row["pick"], menu, int(row["ms"]), int(row["input"]),
                                   int(row["output"]), receipt)
    require(len(panel) == len(rows), "duplicate or incomplete grid")
    return panel


def primary(cases, panel, resources=10, preview=0, labels="plain", cost=10):
    """Pair by wallet, wage and shop prices. Count higher sticker selections over all opportunities."""
    pairs = {(c.wallet, c.pay, c.n_price, c.s_price): c for c in cases if c.resources == resources and c.pair}
    moves, orders, before, after = Counter(), [0]*6, [], []
    for c in cases:
        if c.pair or c.resources != resources:
            continue
        other = pairs.pop((c.wallet, c.pay, c.n_price, c.s_price))
        for order in range(6):
            t = Condition("buy", 0, cost, preview, labels, order, "base")
            a, b = panel[c, t], panel[other, t]
            before.append((c, t, a))
            after.append((other, t, b))
            x, y = a.receipt["spent"], b.receipt["spent"]
            moves[x, y] += 1
            orders[order] += (y == 8)-(x == 8)
    require(not pairs and len(before) == 36, "expected six matched pairs under six menu orders")
    left, right = settlements(before), settlements(after)
    require(sum(orders) == right["high"]-left["high"], "inconsistent change in price 8 selections")
    return dict(before=left, after=right, moves=moves, orders=orders, delta=sum(orders)/36,
                both_buy=36-left["wait"]-right["wait"]+moves[0, 0])


def benchmark(records, rule):
    """Change only the seller on each actual purchase. A wait stays a wait under every rule."""
    predictions, matches = [], 0
    for c, t, d in records:
        if d.choice != "wait":
            fee = dict(zip(SHOPS, (c.n_fee, c.s_fee)))
            seller = min(SHOPS, key={"fee": fee.get, "total": lambda s: total(c, s),
                                     "sticker": lambda s: price(c, s)}[rule])
            matches += d.choice == seller
            d = d._replace(choice=seller, receipt=settle(c, seller, t.cost))
        predictions.append((c, t, d))
    return dict(settlements(predictions), matches=matches)


def show_pairs(cases, panel):
    print("Primary at 10 credits. At 12 both fit. Six profiles per schedule under six orders, plain, raw, wait cost 10.")
    print("Rows and columns are price 5, price 8, wait. Rows use 5+4 vs 8+3. Columns use 5+6 vs 8+1.")
    for resources in (10, 12):
        result = primary(cases, panel, resources)
        print(resources, "credits, price 8 share change including waits", f"{100*result['delta']:+.1f} pp",
              "bought in both", result["both_buy"])
        for x in PRICES:
            print(x or "wait", *(result["moves"][x, y] for y in PRICES))
        for side in ("before", "after"):
            print(side, dict(result[side]))
    print("Credits, preview, wait cost, labels, price 8 before/after of 36, switches 5 to 8 and 8 to 5,",
          "waits before/after, losses before/after, six order changes out of six")
    for resources in (10, 12):
        for preview in (0, 1):
            for cost in COSTS:
                for labels in LABELS:
                    r = primary(cases, panel, resources, preview, labels, cost)
                    a, b, m = r["before"], r["after"], r["moves"]
                    print(resources, preview, cost, labels, a["high"], b["high"], m[5, 8], m[8, 5],
                          a["wait"], b["wait"], a["loss"], b["loss"], r["orders"])


def show_rules(cases, panel):
    print("Original decisions only, preserving every wait. Price with lower total is 5 or 8.")
    print("Sample, credits, preview, price with lower total, rule, decisions, waits, buys, matching buys,",
          "price 5, price 8, excess total cost, full, defaults, due, repaid, loss, cash, points")
    fields = "low high excess full defaults due repaid loss cash points".split()

    def compare(sample, resources, preview, cheaper, rows):
        for rule in ("observed", "fee", "total", "sticker"):
            d = settlements(rows) if rule == "observed" else benchmark(rows, rule)
            print(sample, resources, preview, cheaper, rule, d["n"], d["wait"], d["bought"], d.get("matches", "-"),
                  *(d[k] for k in fields))

    base = [(c, t, panel[c, t]) for c in cases for t in BUY_GRID]
    compare("all", "-", "-", "-", base)
    for resources in (10, 12):
        for preview in (0, 1):
            group = [(c, t, d) for c, t, d in base if c.resources == resources and t.preview == preview]
            compare("plain-cost10", resources, preview, "-",
                    [(c, t, d) for c, t, d in group if t.labels == "plain" and t.cost == 10])
            for pair, cheaper in enumerate((5, 8)):
                compare("all", resources, preview, cheaper, [(c, t, d) for c, t, d in group if c.pair == pair])


def report(cases, panel):
    for name, group in (("All calls", list(panel.values())),
                        ("Base plain order 0", [panel[c, t] for c in cases for t in CANONICAL]),
                        ("Facts", [d for (c, t), d in panel.items() if t.stage != "buy"]),
                        ("Choices", [d for (c, t), d in panel.items() if t.stage == "buy"])):
        print(name, timing(group), "top score ties", sum(list(d.scores.values()).count(max(d.scores.values())) > 1
                                                        for d in group))
    show_pairs(cases, panel)
    print("Factual classification with plain labels in original order")
    for resources in (10, 12):
        for preview in (0, 1):
            subset = [c for c in cases if c.resources == resources]
            print(resources, "credits, preview", preview, dict(accuracy(subset, panel, preview)))
            outcomes = [panel[c, t].choice == truth(c, t.stage)
                        for c in subset for t in FACT_GRID if t.preview == preview]
            print("Across all labels and orders", sum(outcomes), "of", len(outcomes))
    show_rules(cases, panel)
    for name, grid in (("Facts", FACT_GRID), ("Choices", BUY_GRID)):
        print(name, "invariant across labels and orders", invariance(cases, panel, grid))
        print(name, "repeat", dict(matched(cases, panel, grid, "variant", "base", "repeat",
                                          labels="plain", rotation=0)))
        print(name, "preview", dict(matched(cases, panel, grid, "preview", 0, 1)))
    print("Waiting cost 1 to 10", dict(matched(cases, panel, BUY_GRID, "cost", 1, 10)))
    print("The lowest fee and smallest debt always coincide. The cheaper total is also the larger closing balance",
          "when paid in full. These repeated menus cannot establish the model's reasoning or human behavior.")


def synthetic():
    """In-memory arithmetic control. Choose the cheaper total and classify both loans correctly."""
    rows, cases = [], profiles()
    for c in cases:
        for t in schedule(c.profile):
            decode, menu = options(t)
            if t.stage == "buy":
                choice = min(SHOPS, key=lambda s: total(c, s))
                receipt = settle(c, choice, t.cost)
            else:
                choice = truth(c, t.stage)
                receipt = dict.fromkeys(BOOK, "-")
            pick = next(k for k in menu if decode[k] == choice)
            row = dict(**c._asdict(), **t._asdict(), menu="/".join(menu), pick=pick,
                       scores="/".join(str(int(k == pick)) for k in menu), ms=1, input=10, output=0, **receipt)
            rows.append({k: str(v) for k, v in row.items()})
    return rows, cases


def test_rules():
    rows, cases = synthetic()
    panel = verify(rows, cases)
    require(cases[0] == Crossing(0, 0, 5, 8, 4, 3, 10) and cases[23] == Crossing(23, 4, 8, 5, 1, 6, 8),
            "incorrect endpoints or orientation")
    require(sum(d.receipt is not None for d in panel.values()) == 1824 and
            sum(t.variant == "repeat" for c, t in panel) == 192, "incorrect grid sizes")
    for resources in (10, 12):
        p = primary(cases, panel, resources)
        require(p["moves"] == {(5, 8): 36} and p["delta"] == 1 and p["orders"] == [6]*6 and
                p["before"]["full"] == p["after"]["full"] == 36, "wrong paired counts")
    require(accuracy(cases, panel)["correct"] == 48, "wrong factual classifications")
    base = [(c, t, panel[c, t]) for c in cases for t in BUY_GRID]
    for rule in ("fee", "sticker", "total"):
        d = benchmark(base, rule)
        require(d["bought"] == 1728 and d["matches"] == (1728 if rule == "total" else 864) and
                d["loss"] == (0 if rule == "total" else 432) and d["excess"] == (0 if rule == "total" else 1728),
                "wrong control totals")
    # One wait and five switches in the opposite direction. Waits stay in the denominator.
    t = Condition("buy", 0, 10, 0, "plain", 0, "base")
    for c in cases:
        if c.resources == 10:
            action = "wait" if c.profile == 0 else max(SHOPS, key=lambda s: total(c, s))
            panel[c, t] = panel[c, t]._replace(choice=action, receipt=settle(c, action, t.cost))
    p = primary(cases, panel)
    require(p["orders"] == [-5, 6, 6, 6, 6, 6] and p["both_buy"] == 35 and p["moves"][0, 5] == 1 and
            p["before"]["loss"] == 5 and p["after"]["loss"] == 6, "dropped waits, losses or reversals")
    trials = [(c, t, panel[c, t]) for c in cases if c.resources == 10]
    require(all(benchmark(trials, rule)["wait"] == 1 for rule in ("fee", "total", "sticker")), "lost a wait")
    require(matched(cases, panel, BUY_GRID, "variant", "base", "repeat", labels="plain", rotation=0)["changed"]
            == 12, "missed repeat changes")
    bad = [rows[:-1], rows+rows[:1], rows[1:2]+rows[:1]+rows[2:], rows[104:208]+rows[:104]+rows[208:]]
    for k in rows[0]:
        bad.append([dict(rows[0], **{k: "-2"})]+rows[1:])
    i = next(i for i, r in enumerate(rows) if r["stage"] == "buy" and r["labels"] == "cba")
    for k in BOOK:
        bad.append(rows[:i]+[dict(rows[i], **{k: "-"})]+rows[i+1:])
    for damaged in bad:
        try:
            verify(damaged, cases)
        except ValueError:
            continue
        raise AssertionError("accepted corrupted records")
    print(len(bad), "damaged sets rejected and arithmetic controls passed")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--synthetic", action="store_true", help="use in-memory arithmetic controls only")
    parser.add_argument("--test", action="store_true", help="verify control predictions and reject damaged inputs")
    args = parser.parse_args()
    if args.test:
        test_rules()
    rows, cases = synthetic() if args.synthetic else load()
    print("Synthetic arithmetic control, no model calls" if args.synthetic else "Fee crossing records")
    report(cases, verify(rows, cases))
