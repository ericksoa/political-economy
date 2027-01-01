"""Check the proposed deliberation grid using arithmetic only. No model or study data."""
import argparse
import json
import sys
from collections import Counter, namedtuple
from itertools import product
from random import Random


SEED = 20270101
SHOPS = ("north", "south")
ACTIONS = SHOPS + ("wait",)
DISPLAYS = ("raw", "total", "cash", "both")
EFFORT = ("short", "long")
Case = namedtuple("Case", "wallet north south")
Trial = namedtuple("Trial", "case reverse display effort repeat")
CASES = tuple(Case(w, *offers[::direction]) for w, offers, direction in product(
    (0, 1, 3), (((4, 5), (7, 4)), ((4, 7), (7, 2))), (1, -1)))
OPPORTUNITIES = tuple(product(CASES, (False, True)))


def require(ok, message):
    if not ok:
        raise ValueError(message)


def schedule(seed=SEED, fallback=False):
    """Block by opportunity and display. Keep the same underlying order in both designs."""
    rng = Random(seed)
    blocks = list(product(OPPORTUNITIES, DISPLAYS))
    rng.shuffle(blocks)
    # Start half the cases in each display with each effort. Reverse that assignment
    # when the action order reverses and again when replaying the raw pair.
    starts = {}
    for display in DISPLAYS:
        first = set(rng.sample(CASES, 6))
        for c in CASES:
            starts[c, display] = c in first
    rows = []
    for repeat in (False, True):
        for (c, reverse), display in blocks:
            if repeat and display != "raw":
                continue
            flip = starts[c, display] ^ reverse ^ repeat
            levels = (None,) if fallback else EFFORT[::-1] if flip else EFFORT
            rows.extend(Trial(c, reverse, display, e, repeat) for e in levels)
    return rows


def visible(t):
    """Design fields only. Effort, repeat and expected outcomes stay outside the decision."""
    c = t.case
    options = {}
    for shop in SHOPS:
        price, fee = getattr(c, shop)
        fields = dict(price=price, fee=fee, advance=8, due=8+fee)
        if t.display in ("total", "both"):
            fields["total"] = price+fee
        if t.display in ("cash", "both"):
            fields["cash_before_collection"] = c.wallet+8-price+(10-c.wallet)
        options[shop] = fields
    options["wait"] = dict(advance=0, due=0)
    menu = ACTIONS[::-1] if t.reverse else ACTIONS
    return dict(wallet=c.wallet, wage=10-c.wallet, points=12, wait_cost=10, shortfall_cost=6,
                actions=[dict(id=k, **options[k]) for k in menu])


def check(rows, fallback):
    levels = (None,) if fallback else EFFORT
    expected = {Trial(c, r, d, e, again) for c, r in OPPORTUNITIES for d in DISPLAYS
                for e in levels for again in ((False, True) if d == "raw" else (False,))}
    require(len(rows) == len(expected) == 120*len(levels) and set(rows) == expected, "wrong grid or mode")
    first, originals = Counter(), {}
    for i in range(120):
        block = rows[i*len(levels):(i+1)*len(levels)]
        t = block[0]
        require(t.repeat == (i >= 96), "repeat outside final block")
        require({u.effort for u in block} == set(levels) and
                all(t._replace(effort=u.effort) == u and visible(t) == visible(u) for u in block),
                "unmatched effort pair")
        first[t.display, t.repeat, t.reverse, t.effort] += 1
        if t.repeat:
            original, j = originals[t.case, t.reverse]
            require(i-j >= 24 and (fallback or original.effort != t.effort), "adjacent or unbalanced replay")
        elif t.display == "raw":
            originals[t.case, t.reverse] = t, i
    require(all(n == (12 if fallback else 6) for n in first.values()), "unbalanced first positions")


def settle(c, action):
    """One reset payday. A write-off closes the loan and transfers no additional cash."""
    require(action in ACTIONS, "unknown action")
    meal = int(action != "wait")
    price, fee = getattr(c, action) if meal else (0, 0)
    wage, advance = 10-c.wallet, 8*meal
    available = c.wallet+advance-price+wage
    due = advance+fee
    paid = min(available, due)
    loss = due-paid
    cash, bank = available-paid, 32-advance+paid
    tills = tuple(price if action == s else 0 for s in SHOPS)
    stock = tuple(int(action != s) for s in SHOPS)
    require(c.wallet+advance >= price and cash+bank+sum(tills)+(16-wage) == c.wallet+32+16 and
            sum(stock)+meal == 2 and paid+loss == due and cash-loss == 10-price-fee,
            "cash, food or claim discrepancy")
    return dict(meal=meal, points=12-(10 if not meal else 6 if loss else 0), paid=paid, loss=loss,
                cash=cash, bank=bank, tills=tills, stock=stock)


def success(c, rule):
    keys = {"price": lambda offer: offer[0], "fee": lambda offer: offer[1], "total": sum}
    shop = min(SHOPS, key=lambda s: keys[rule](getattr(c, s)))
    book = settle(c, shop)
    return int(book["meal"] and not book["loss"])


def scripted_change(rows, axis, before, after):
    """Exercise the paired denominator on known rules. This never takes model outputs."""
    require(axis in ("effort", "display"), "unknown contrast")
    check(rows, fallback=axis == "display")
    left, right = EFFORT if axis == "effort" else ("raw", "both")
    rules = {left: before, right: after}
    cells = {(t.case, t.reverse, getattr(t, axis)): success(t.case, rules[getattr(t, axis)]) for t in rows
             if not t.repeat and (axis == "display" or t.display == "raw") and getattr(t, axis) in rules}
    require(len(cells) == 48, "incomplete contrast")
    return sum(cells[c, r, right]-cells[c, r, left] for c, r in OPPORTUNITIES)/len(OPPORTUNITIES)


def tests(seed):
    full, fallback = schedule(seed), schedule(seed, True)
    for rows, single in ((full, False), (fallback, True)):
        check(rows, single)
        require(rows == schedule(seed, single) and rows != schedule(seed+1, single), "seed control failed")
    require([visible(t) for t in full[::2]] == [visible(t) for t in fallback], "fallback changed cases")
    for t in full:
        choices = visible(t)["actions"]
        require(tuple(d["id"] for d in choices) == (ACTIONS[::-1] if t.reverse else ACTIONS) and
                choices == visible(t._replace(reverse=not t.reverse))["actions"][::-1], "changed action identity")
    for c in CASES:
        require(settle(c, "wait") == dict(meal=0, points=2, paid=0, loss=0, cash=10, bank=32,
                                        tills=(0, 0), stock=(1, 1)), "wait created a debt")
        require(sorted(settle(c, s)["loss"] for s in SHOPS) == [0, 1], "wrong repayment boundary")
        actions = [visible(Trial(c, False, d, None, False))["actions"] for d in DISPLAYS]
        for raw, total, cash, both in list(zip(*actions))[:2]:
            require(total == dict(raw, total=raw["price"]+raw["fee"]) and
                    cash == dict(raw, cash_before_collection=18-raw["price"]) and
                    both == {**total, **cash}, "display changed terms")
    require([sum(success(c, r) for c, _ in OPPORTUNITIES) for r in ("price", "fee", "total")] == [12, 12, 24],
            "benchmark mismatch")
    for rows, axis in ((full, "effort"), (fallback, "display")):
        require(scripted_change(rows, axis, "price", "total") == .5 and
                scripted_change(rows, axis, "total", "fee") == -.5 and
                scripted_change(rows, axis, "fee", "price") == 0, "incorrect signed contrast")
    for bad in (fallback, full[:-1], full[:1]+full[:1]+full[2:], full[:1]+full[2:3]+full[1:2]+full[3:],
                full[-2:]+full[:-2], full[1::-1]+full[2:]):
        try:
            scripted_change(bad, "effort", "price", "total")
        except ValueError:
            continue
        raise AssertionError("accepted a damaged or single-level effort comparison")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--seed", type=int, default=SEED)
    parser.add_argument("--fallback", action="store_true", help="display-only schedule without effort levels")
    parser.add_argument("--detail", action="store_true", help="print the ordered design fields as JSON lines")
    parser.add_argument("--test", action="store_true", help="check both designs, known contrasts and malformed schedules")
    args = parser.parse_args()
    rows = schedule(args.seed, args.fallback)
    check(rows, args.fallback)
    stream = sys.stderr if args.detail else sys.stdout
    if args.test:
        tests(args.seed)
        print("Both designs, ledger checks, scripted contrasts and rejection tests passed.", file=stream)
    print("Design only, seed", args.seed, "display only, no effort comparison" if args.fallback else "paired effort",
          file=stream)
    print(len(rows), "requests planned,", sum(t.repeat for t in rows), "repeats, zero model calls", file=stream)
    print("Fully repaid meals out of 24 under scripted rules",
          {k: sum(success(c, k) for c, _ in OPPORTUNITIES) for k in ("price", "fee", "total")}, file=stream)
    if args.detail:
        for i, t in enumerate(rows, 1):
            print(json.dumps(dict(index=i, repeat=t.repeat, display=t.display, effort=t.effort, fields=visible(t))))
