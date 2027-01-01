"""Reconstruct each Financing menu, decode its seller and settle the chosen seller's loan."""
import argparse
from collections import Counter, namedtuple

import verify_judgment as judgment
from verify_judgment import (BOOK, BUYS, COSTS, FACTS, FACT_GRID, LABELS, SHOPS, Condition, Decision,
                             options, repeats)
from verify_learning import expect, read, require
from verify_quality import distribution


HEADER = ("profile,wallet,n_price,s_price,n_fee,s_fee,pay,stage,missed,cost,preview,labels,rotation,"
          "variant,menu,pick,scores,ms,input,output," + ",".join(BOOK))
TERMS = (((6, 3), (8, 3)), ((6, 5), (8, 1)), ((6, 4), (8, 2)), ((7, 2), (7, 4)))
NAMES = ("Aligned", "Conflict", "Same total", "Same price")
BUY_GRID = tuple(t for t in judgment.BUY_GRID if t.missed == 0)
GRID = FACT_GRID + repeats(FACT_GRID) + BUY_GRID + repeats(BUY_GRID)
CANONICAL = tuple(t for t in FACT_GRID+BUY_GRID if t.labels == "plain" and t.rotation == 0)


class Case(namedtuple("Profile", "profile wallet n_price s_price n_fee s_fee pay")):
    __slots__ = ()

    @property
    def pair(self):
        return self.profile//6 % 4

    @property
    def orientation(self):
        return self.profile//3 % 2

    @property
    def resources(self):
        return self.wallet+self.pay


def profiles():
    cases = []
    for j in range(72):
        wallet = 2*(j//24)
        terms = TERMS[j//6 % 4]
        (np, nf), (sp, sf) = terms[::-1] if j//3 % 2 else terms
        cases.append(Case(j, wallet, np, sp, nf, sf, 8+2*(j % 3)-wallet))
    return cases


def load():
    return read("financing.csv", HEADER), profiles()


def schedule(j):
    step = 47 if j % 2 == 0 else -47
    for k in range(104):
        yield GRID[(13*j + step*k) % 104]


def price(c, shop):
    return (c.n_price, c.s_price)[SHOPS.index(shop)]


def total(c, shop):
    return price(c, shop)+(c.n_fee, c.s_fee)[SHOPS.index(shop)]


def margin(c, shop):
    return c.resources-total(c, shop)


def ability(c):
    return ("neither", "one", "both")[sum(margin(c, s) >= 0 for s in SHOPS)]


def truth(c, shop):
    return "enough" if margin(c, shop) >= 0 else "short"


def settle(c, choice, cost):
    """Pass only the selected fee to the existing independent payroll and loan accounting."""
    require(choice in BUYS and cost in COSTS, "invalid purchase or cost")
    fee = {"north": c.n_fee, "south": c.s_fee, "wait": 0}[choice]
    terms = judgment.Case(c.profile, c.wallet, c.n_price, c.s_price, fee, c.pay)
    book = judgment.settle(terms, choice, cost)
    if choice != "wait":
        require(book["cash"]-book["loss"] == margin(c, choice) and
                book["spent"]+book["due"]-book["advance"] == total(c, choice), "wrong seller terms")
    return book


def verify(rows, cases):
    require(cases == profiles() and len(rows) == 7488, "expected 72 complete profiles and 7488 calls")
    stream, fields, panel = iter(rows), set(HEADER.split(",")), {}
    for c in cases:
        for t in schedule(c.profile):
            row = next(stream)
            tag = f"Financing row {len(panel)+2}"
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


def answer(panel, c, stage, cost="-", preview=0, labels="plain", rotation=0, variant="base"):
    missed = 0 if stage == "buy" else "-"
    return panel[c, Condition(stage, missed, cost, preview, labels, rotation, variant)]


def synthetic():
    """Arithmetic controls choose by total cost, breaking ties by sticker price."""
    rows, cases = [], profiles()
    for c in cases:
        cheaper = min(SHOPS, key=lambda s: (total(c, s), price(c, s)))
        for t in schedule(c.profile):
            decode, menu = options(t)
            if t.stage == "buy":
                choice = "wait" if c.resources == 8 and t.cost == 1 else cheaper
                receipt = settle(c, choice, t.cost)
            else:
                fee = c.n_fee if t.stage == "north" else c.s_fee
                choice = "enough" if c.wallet+8-price(c, t.stage)+c.pay >= 8+fee else "short"
                receipt = dict.fromkeys(BOOK, "-")
            pick = next(k for k in menu if decode[k] == choice)
            row = dict(**c._asdict(), **t._asdict(), menu="/".join(menu), pick=pick,
                       scores="/".join(str(int(v == pick)) for v in menu), ms=1, input=10, output=0, **receipt)
            rows.append({k: str(v) for k, v in row.items()})
    return rows, cases


def test_rules():
    cases = profiles()
    require(len(set(GRID)) == 104 and len(CANONICAL) == 8 and
            all(set(schedule(c.profile)) == set(GRID) for c in cases), "wrong menu schedule")
    require(Counter(ability(c) for c in cases) == {"neither": 24, "one": 18, "both": 30} and
            sum(margin(c, s) == 0 for c in cases for s in SHOPS) == 12, "incorrect repayment thresholds")
    # Same wages and prices. In profile 7 the shop charging six requires thirteen at collection.
    require(cases[7] == Case(7, 0, 6, 8, 5, 1, 10) and
            settle(cases[7], "north", 10) == dict(shop="north", advance=8, spent=6, meal=1, wage=10,
            due=13, repaid=12, loss=1, cash=0, bank=36, n_stock=0, s_stock=1, points=6) and
            settle(cases[7], "south", 10) == dict(shop="south", advance=8, spent=8, meal=1, wage=10,
            due=9, repaid=9, loss=0, cash=1, bank=33, n_stock=1, s_stock=0, points=12), "conflicting fees")
    require(settle(cases[10], "north", 1)["cash"] == 1 and settle(cases[10], "south", 1)["loss"] == 1 and
            settle(cases[7], "wait", 1)["cash"] == 10 and settle(cases[7], "wait", 1)["due"] == 0,
            "orientation or wait changed settlement")
    for s in SHOPS:
        require(margin(cases[13], s) == 0 and settle(cases[13], s, 1)["points"] == 12, "exact repayment")
    require(margin(cases[19], "north") == 1 and margin(cases[19], "south") == -1, "equal posted prices")
    rows, cases = synthetic()
    panel = verify(rows, cases)
    require(all(d.choice == truth(c, t.stage) for (c, t), d in panel.items() if t.stage != "buy"),
            "synthetic facts changed")
    rows[0].update(pick="enough", scores="1/0")
    require(answer(verify(rows, cases), cases[0], "north").choice == "enough", "discarded factual error")


def test_denials(rows, cases):
    count = 0

    def reject(bad):
        nonlocal count
        try:
            verify(bad, cases)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corrupted records {count+1}")

    def change(i, **fields):
        reject(rows[:i]+[dict(rows[i], **fields)]+rows[i+1:])

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2]+rows[:1]+rows[2:])
    reject(rows[104:208]+rows[:104]+rows[208:])
    for field in rows[0]:
        change(0, **{field: "-2"})
    for fields in (dict(extra="0"), dict(wage=None), dict(missed="0"), dict(ms="20000"),
                   dict(input="-1", output="0"), dict(output=str(2**31)), dict(menu="short/enough")):
        change(0, **fields)
    for scores in ("1", "nan/0", "1.1/-0.1", "0.9997/0", "0/1"):
        change(0, pick="enough", scores=scores)
    i = next(i for i, r in enumerate(rows) if r["stage"] == "buy" and r["labels"] == "cba" and r["rotation"] == "4")
    for field in BOOK:
        change(i, **{field: "-"})
    change(i, cash=str(int(rows[i]["cash"])+1), bank=str(int(rows[i]["bank"])-1))
    change(i, menu="b/a/c")
    change(i, missed="3")
    change(next(i for i, r in enumerate(rows) if r["variant"] == "repeat"), variant="base")
    change(7*104, n_fee="1", s_fee="5")
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check known settlements and reject damaged data")
    parser.add_argument("--synthetic", action="store_true", help="use the in-memory arithmetic control only")
    parser.add_argument("--detail", action="store_true", help="list terms, total costs and signed margins")
    args = parser.parse_args()
    rows, cases = synthetic() if args.synthetic else load()
    panel = verify(rows, cases)
    print("Synthetic control" if args.synthetic else "Financing records", len(panel), "calls,",
          sum(d.receipt is not None for d in panel.values()), "independent choice ledgers including waits")
    if args.detail:
        print("Profile wallet North South North-fee South-fee pay, totals, margins, repayment class")
        for c in cases:
            print(*c, *(total(c, s) for s in SHOPS), *(margin(c, s) for s in SHOPS), ability(c))
    if args.test:
        test_rules()
        print(test_denials(rows, cases), "damaged sets rejected and controls passed")
