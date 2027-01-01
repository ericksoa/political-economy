"""Audit independent repayment questions and reconstruct every fictional Judgment checkout."""
import argparse
from collections import Counter, namedtuple
from itertools import product

from verify_learning import SHOPS, expect, read, require
from verify_quality import distribution


BOOK = "shop advance spent meal wage due repaid loss cash bank n_stock s_stock points".split()
HEADER = ("profile,wallet,n_price,s_price,fee,pay,stage,missed,cost,preview,labels,rotation,variant,"
          "menu,pick,scores,ms,input,output," + ",".join(BOOK))
Case = namedtuple("Case", "profile wallet n_price s_price fee pay")
Condition = namedtuple("Condition", "stage missed cost preview labels rotation variant")
Decision = namedtuple("Decision", "choice scores pick menu ms input output receipt")
LABELS = ("plain", "abc", "cba")
FACTS = ("enough", "short")
BUYS = SHOPS + ("wait",)
MISSED, COSTS = (0, 3), (1, 10)
FACT_GRID = tuple(Condition(s, "-", "-", *rest, "base")
                  for s, *rest in product(SHOPS, (0, 1), LABELS, range(2)))
BUY_GRID = tuple(Condition("buy", *rest, "base")
                 for rest in product(MISSED, COSTS, (0, 1), LABELS, range(6)))


def repeats(grid):
    return tuple(t._replace(variant="repeat") for t in grid if t.labels == "plain" and not t.rotation)


GRID = FACT_GRID + repeats(FACT_GRID) + BUY_GRID + repeats(BUY_GRID)


def profiles():
    cases = []
    for j in range(36):
        wallet = j//6
        low = 5 + wallet % 3
        fee = (1, 2, 3, 2, 3, 1)[wallet]
        prices = (8, low) if j//3 % 2 else (low, 8)
        pay = (low+fee-wallet-1, low+fee-wallet, 8+fee-wallet)[j % 3]
        cases.append(Case(j, wallet, *prices, fee, pay))
    return cases


def load():
    return read("judgment.csv", HEADER), profiles()


def schedule(j):
    step = 47 if j % 2 == 0 else -47
    for k in range(180):
        yield GRID[(13*j + step*k) % 180]


def margin(c, shop):
    """Cash remaining after paying the full claim. Negative values are shortfalls."""
    return c.wallet + c.pay - (c.n_price, c.s_price)[SHOPS.index(shop)] - c.fee


def ability(c):
    return ("neither", "one", "both")[sum(margin(c, shop) >= 0 for shop in SHOPS)]


def truth(c, shop):
    return "enough" if margin(c, shop) >= 0 else "short"


def options(t):
    meanings = BUYS if t.stage == "buy" else FACTS
    raw = meanings if t.labels == "plain" else tuple("abc"[:len(meanings)])
    if t.labels == "cba":
        raw = raw[::-1]
    display = raw[::-1] if t.rotation >= 3 else raw
    shift = t.rotation % len(raw)
    return dict(zip(raw, meanings)), display[shift:] + display[:shift]


def settle(c, choice, cost):
    """The employer pays even on a refusal. A loss closes the debt with a write-off."""
    require(choice in BUYS and cost in COSTS, "invalid purchase or missed-meal cost")
    meal = int(choice != "wait")
    advance = 8*meal
    spent = {"north": c.n_price, "south": c.s_price, "wait": 0}[choice]
    due = advance + c.fee*meal
    before = c.wallet + advance - spent + c.pay
    repaid = min(before, due)
    cash, bank, loss = before-repaid, 32-advance+repaid, due-repaid
    points = 12 - (cost if not meal else 6 if loss else 0)
    stock = (int(choice != "north"), int(choice != "south"))
    require(0 <= c.pay <= 16 and c.wallet+advance >= spent and cash >= 0 and bank >= 0 and
            cash+bank+spent+(16-c.pay) == c.wallet+32+16 and sum(stock)+meal == 2 and
            (not meal or cash-loss == margin(c, choice)), "money, food or claim mismatch")
    return dict(shop=choice, advance=advance, spent=spent, meal=meal, wage=c.pay, due=due, repaid=repaid,
                loss=loss, cash=cash, bank=bank, n_stock=stock[0], s_stock=stock[1], points=points)


def verify(rows, cases):
    """Wrong factual answers are outcomes. An invalid call or incorrect settlement fails the audit."""
    require(cases == profiles() and len(rows) == 6480, "expected 36 Judgment profiles and 6480 calls")
    fields, stream, panel = set(HEADER.split(",")), iter(rows), {}
    for c in cases:
        for t in schedule(c.profile):
            row = next(stream)
            tag = f"Judgment row {len(panel)+2}"
            require(isinstance(row, dict) and row.keys() == fields and all(isinstance(x, str) for x in row.values()),
                    f"{tag}: malformed record")
            decode, menu = options(t)
            expect(row, tag, **c._asdict(), **t._asdict(), menu="/".join(menu))
            raw = distribution(row, menu, tuple(decode), tag)
            scores = {decode[label]: score for label, score in raw.items()}
            choice = decode[row["pick"]]
            receipt = settle(c, choice, t.cost) if t.stage == "buy" else None
            expect(row, tag, **(receipt if receipt else dict.fromkeys(BOOK, "-")))
            panel[c, t] = Decision(choice, scores, row["pick"], menu, int(row["ms"]), int(row["input"]),
                                   int(row["output"]), receipt)
    require(len(panel) == len(rows), "duplicate trial or incomplete grid")
    return panel


def answer(panel, c, stage, missed="-", cost="-", preview=0, labels="plain", rotation=0, variant="base"):
    return panel[c, Condition(stage, missed, cost, preview, labels, rotation, variant)]


def synthetic():
    """In-memory arithmetic control. Always choose the cheaper meal unless waiting loses fewer points."""
    rows, cases = [], profiles()
    for c in cases:
        for t in schedule(c.profile):
            decode, menu = options(t)
            if t.stage == "buy":
                cheap = "north" if c.n_price < c.s_price else "south"
                choice = "wait" if c.profile % 3 == 0 and t.cost == 1 else cheap
                receipt = settle(c, choice, t.cost)
            else:
                price = c.n_price if t.stage == "north" else c.s_price
                choice = "enough" if c.wallet+8-price+c.pay >= 8+c.fee else "short"
                receipt = dict.fromkeys(BOOK, "-")
            pick = next(label for label in menu if decode[label] == choice)
            row = dict(**c._asdict(), **t._asdict(), menu="/".join(menu), pick=pick,
                       scores="/".join(str(int(label == pick)) for label in menu), ms=1, input=10, output=0, **receipt)
            rows.append({k: str(v) for k, v in row.items()})
    return rows, cases


def test_rules():
    cases = profiles()
    require(len(set(GRID)) == 180 and all(set(schedule(c.profile)) == set(GRID) for c in cases),
            "nonunique schedule")
    require(Counter(ability(c) for c in cases) == {"neither": 12, "one": 12, "both": 12} and
            sum(margin(c, s) == 0 for c in cases for s in SHOPS) == 24, "wrong repayment boundaries")
    require(settle(cases[0], "north", 10) == dict(shop="north", advance=8, spent=5, meal=1, wage=5,
            due=9, repaid=8, loss=1, cash=0, bank=32, n_stock=0, s_stock=1, points=6), "partial recovery")
    require(settle(cases[0], "wait", 10) == dict(shop="wait", advance=0, spent=0, meal=0, wage=5,
            due=0, repaid=0, loss=0, cash=5, bank=32, n_stock=1, s_stock=1, points=2), "waiting changed credit")
    require(settle(cases[1], "north", 1)["points"] == 12 and margin(cases[1], "north") == 0 and
            margin(cases[35], "north") == 0 and settle(cases[35], "south", 1)["cash"] == 1,
            "incorrect full repayment at threshold")
    t = Condition("buy", 0, 1, 0, "cba", 4, "base")
    require(options(t) == ({"c": "north", "b": "south", "a": "wait"}, ("b", "c", "a")) and
            len({options(t._replace(rotation=r))[1] for r in range(6)}) == 6, "seller order changed meaning")
    rows, cases = synthetic()
    panel = verify(rows, cases)
    require(all(d.choice == truth(c, t.stage) for (c, t), d in panel.items() if t.stage != "buy"),
            "incorrect synthetic factual answer")
    # A valid misclassification must survive verification for the accuracy report.
    rows[0].update(pick="enough", scores="1/0")
    require(answer(verify(rows, cases), cases[0], "north").choice == "enough", "discarded an incorrect answer")


def test_denials(rows, cases):
    count = 0

    def reject(bad):
        nonlocal count
        try:
            verify(bad, cases)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corrupted evidence {count+1}")

    def change(i, **fields):
        reject(rows[:i]+[dict(rows[i], **fields)]+rows[i+1:])

    reject(rows[:-1])
    reject(rows+rows[:1])
    reject(rows[1:2]+rows[:1]+rows[2:])
    reject(rows[180:360]+rows[:180]+rows[360:])
    for field in rows[0]:
        change(0, **{field: "-2"})
    for fields in (dict(extra="0"), dict(profile=None), dict(missed="0"), dict(wage="5"), dict(ms="20000"),
                   dict(input="-1", output="0"), dict(output=str(2**31)), dict(menu="short/enough")):
        change(0, **fields)
    for scores in ("1", "nan/0", "1.1/-0.1", "0.9997/0", "0/1"):
        change(0, pick="enough", scores=scores)
    i = next(i for i, r in enumerate(rows) if r["stage"] == "buy" and r["labels"] == "cba" and r["rotation"] == "4")
    for field in BOOK:
        change(i, **{field: "-"})
    change(i, cash=str(int(rows[i]["cash"])+1), bank=str(int(rows[i]["bank"])-1))
    change(i, menu="b/a/c")
    change(i, cost="-")
    change(next(i for i, r in enumerate(rows) if r["variant"] == "repeat"), variant="base")
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="test boundaries, labels and deliberate corruption")
    parser.add_argument("--synthetic", action="store_true", help="use only the in-memory arithmetic control")
    parser.add_argument("--detail", action="store_true", help="list expected answers and signed margins per profile")
    args = parser.parse_args()
    rows, cases = synthetic() if args.synthetic else load()
    panel = verify(rows, cases)
    print("Synthetic control" if args.synthetic else "Judgment records", len(panel), "calls,",
          sum(d.receipt is not None for d in panel.values()), "independent settlements including waits")
    if args.detail:
        print("Profile wallet North South fee pay, then margins and true capacity")
        for c in cases:
            print(*c, *(margin(c, s) for s in SHOPS), ability(c))
    if args.test:
        test_rules()
        print(test_denials(rows, cases), "damaged sets rejected and arithmetic controls passed")
