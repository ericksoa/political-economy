"""Reconstruct the 240 planned effort trials and verify same-input pairs and independent settlements."""
import argparse
import hashlib
import json
import re
from collections import Counter, namedtuple

import deliberation_design as design
from deliberation_design import ACTIONS, CASES, SEED, SHOPS, Trial
from verify_learning import expect, read, require


BOOK = "shop advance spent meal wage due repaid loss cash bank n_stock s_stock points".split()
HEADER = ("index,profile,reverse,display,effort,repeat,limit,menu,prompt_sha256,status,choice,ms,input,"
          "output,cached," + ",".join(BOOK))
LIMIT = {"short": 32, "long": 256}
STATUSES = ("ok", "invalid", "late", "error", "truncated")
USAGE = ("input", "output", "cached")
Decision = namedtuple("Decision", "index status choice outcome success receipt ms input output cached prompt_sha256")


def load():
    return read("effort.csv", HEADER)


def identity(index, t):
    menu = ACTIONS[::-1] if t.reverse else ACTIONS
    return dict(index=index, profile=CASES.index(t.case), reverse=int(t.reverse), display=t.display,
                effort=t.effort, repeat=int(t.repeat), limit=LIMIT[t.effort], menu="/".join(menu))


def settle(c, choice):
    """Recompute seller, employer, bank and household postings from a single permitted action."""
    require(choice in ACTIONS, "invalid action")
    meal = int(choice != "wait")
    wage = 10-c.wallet
    price, fee = getattr(c, choice) if meal else (0, 0)
    advance = 8*meal
    due = advance+fee
    balance = c.wallet+advance-price+wage
    paid = min(balance, due)
    loss = due-paid
    cash, bank = balance-paid, 32-advance+paid
    points = 2 if not meal else 6 if loss else 12
    north, south = (int(choice != s) for s in SHOPS)
    require(c.wallet+advance >= price and cash+bank+price+16-wage == c.wallet+48 and
            north+south+meal == 2 and cash-loss == 10-price-fee and paid+loss == due,
            "cash, goods or claim mismatch")
    return dict(shop=choice, advance=advance, spent=price, meal=meal, wage=wage, due=due,
                repaid=paid, loss=loss, cash=cash, bank=bank, n_stock=north, s_stock=south, points=points)


def verify(rows):
    """Check digest equality and uniqueness. Prompt reconstruction requires the separate runner evidence."""
    planned = design.schedule(SEED)
    design.check(planned, fallback=False)
    require(len(rows) == len(planned) == 240, "expected all 240 paired requests")
    fields, hashes, inputs, panel = set(HEADER.split(",")), {}, {}, {}
    for index, (t, r) in enumerate(zip(planned, rows), 1):
        tag = f"effort request {index}"
        require(isinstance(r, dict) and r.keys() == fields and all(isinstance(v, str) for v in r.values()),
                f"{tag}: malformed record")
        expect(r, tag, **identity(index, t))
        context = t.case, t.reverse, t.display
        digest = r["prompt_sha256"]
        require(re.fullmatch("[0-9a-f]{64}", digest) and hashes.setdefault(context, digest) == digest,
                f"{tag}: malformed or mismatched prompt hash")
        status, ms = r["status"], int(r["ms"])
        expect(r, tag, ms=ms)
        require(status in STATUSES and ms >= 0 and (status != "ok" or ms < 20000) and
                (status != "late" or ms >= 20000), f"{tag}: invalid status or deadline")
        if all(r[k] == "-" for k in USAGE):
            require(status in ("error", "late", "invalid"), f"{tag}: missing usage")
            inp = out = cached = None
        else:
            inp, out, cached = (int(r[k]) for k in USAGE)
            expect(r, tag, input=inp, output=out, cached=cached)
            require(inp > 0 and 0 < out <= 384 and cached == 0, f"{tag}: invalid usage or cache hit")
            require(inputs.setdefault(context, inp) == inp, f"{tag}: input token count drift")
        if status == "ok":
            choice = r["choice"]
            book = settle(t.case, choice)
            expect(r, tag, **book)
            outcome = "wait" if choice == "wait" else "default" if book["loss"] else "full"
        else:
            expect(r, tag, choice="-", **dict.fromkeys(BOOK, "-"))
            choice = book = None
            outcome = status
        panel[t] = Decision(index, status, choice, outcome, outcome == "full", book, ms, inp, out, cached, digest)
    require(len(hashes) == len(set(hashes.values())) == 96 and len(panel) == 240,
            "prompt reused across contexts or missing trial")
    return panel


def synthetic():
    """Known rule change. The synthetic digest covers fixture fields only, never a model prompt."""
    rows = []
    for index, t in enumerate(design.schedule(SEED), 1):
        fields = design.visible(t)
        digest = hashlib.sha256(json.dumps(fields, sort_keys=True).encode()).hexdigest()
        use_total = t.effort == "long" or t.display in ("total", "both")
        choice = min(SHOPS, key=lambda s: sum(getattr(t.case, s)) if use_total else getattr(t.case, s)[0])
        row = dict(**identity(index, t), prompt_sha256=digest, status="ok", choice=choice,
                   ms=LIMIT[t.effort], input=100, output=LIMIT[t.effort]+3, cached=0, **settle(t.case, choice))
        rows.append({k: str(v) for k, v in row.items()})
    return rows


def failed(row, status, missing=False):
    item = dict(row, status=status, choice="-", ms="20000" if status == "late" else "10",
                **dict.fromkeys(BOOK, "-"))
    if missing:
        item.update(dict.fromkeys(USAGE, "-"))
    return item


def test_rules():
    design.tests(SEED)
    for c in CASES:
        for action in ACTIONS:
            receipt = settle(c, action)
            other = design.settle(c, action)
            require(all(receipt[k] == other[k] for k in ("meal", "cash", "loss", "bank", "points")) and
                    other["paid"] == receipt["repaid"] and sum(other["tills"]) == receipt["spent"] and
                    other["stock"] == (receipt["n_stock"], receipt["s_stock"]), "scripted receipt mismatch")
        require(sorted(settle(c, s)["loss"] for s in SHOPS) == [0, 1], "one unique repayable seller required")
    rows = synthetic()
    for i, status in enumerate(STATUSES[1:]):
        rows[i] = failed(rows[i], status, missing=status != "truncated")
    c = CASES[int(rows[4]["profile"])]
    rows[4].update(choice="wait", **{k: str(v) for k, v in settle(c, "wait").items()})
    cases = list(verify(rows).values())
    require([d.outcome for d in cases[:5]] == [*STATUSES[1:], "wait"] and
            all(d.receipt is None and not d.success for d in cases[:4]) and
            cases[4].receipt["points"] == 2 and not cases[4].success, "fault counted as a wait")


def test_denials():
    rows, rejected = synthetic(), 0

    def reject(bad):
        nonlocal rejected
        try:
            verify(bad)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged set {rejected+1}")

    def change(i, **fields):
        reject(rows[:i]+[dict(rows[i], **fields)]+rows[i+1:])

    reject(rows[:-1])
    reject(rows+rows[:1])
    reject(rows[1:2]+rows[:1]+rows[2:])
    for k in rows[0]:
        change(0, **{k: "-2"})
    for fields in (dict(extra="0"), dict(choice=None), dict(status="error"), dict(status="truncated"),
                   dict(ms="20000"), dict(input="0"), dict(output="0"), dict(output="385"), dict(cached="1"),
                   dict(prompt_sha256="C"*64), dict(input="-"), dict.fromkeys(USAGE, "-")):
        change(0, **fields)
    for i in (1, 192, 239):
        change(i, prompt_sha256="0"*64)
        change(i, input="101")
    reject([dict(r, prompt_sha256="0"*64) for r in rows])
    for r in (dict(failed(rows[0], "late"), ms="19999"), failed(rows[0], "truncated", True),
              dict(failed(rows[0], "invalid"), shop="wait"), dict(failed(rows[0], "error"), choice="wait")):
        reject([r]+rows[1:])
    change(0, bank=str(int(rows[0]["bank"])-1), cash=str(int(rows[0]["cash"])+1))
    return rejected


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true")
    parser.add_argument("--synthetic", action="store_true", help="use only the in-memory control")
    parser.add_argument("--detail", action="store_true")
    args = parser.parse_args()
    panel = verify(synthetic() if args.synthetic else load())
    print("Synthetic control" if args.synthetic else "Effort records", len(panel), "requests, 96 distinct prompts")
    print("Status", dict(Counter(d.status for d in panel.values())), "paired inputs agree where reported")
    if args.detail:
        for t, d in panel.items():
            print(d.index, CASES.index(t.case), t.display, t.effort, "repeat" if t.repeat else "original",
                  d.choice or "-", d.outcome, d.receipt or "-")
    if args.test:
        test_rules()
        print(test_denials(), "damaged controls rejected")
