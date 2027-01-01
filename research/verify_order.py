"""Rebuild the presentation grid, decode physical actions and audit each independent payday."""
import argparse
import hashlib
from collections import Counter, namedtuple
from itertools import permutations, product

import order_design as design
from order_design import Trial
from verify_effort import BOOK, STATUSES
from verify_learning import SHOPS, expect, read, require
from verify_quality import distribution


HEADER = ("index,profile,menu,mapping,schema,display,effort,repeat,limit,text_sha256,status,pick,scores,"
          "ms,input,output,cached," + ",".join(BOOK))
MODELS = ("qwen", "decision")
LIMITS = {"short": "32", "long": "256", "natural": "-1", "scorer": "-"}
MENUS = tuple(map("".join, permutations("nsw")))
LABELS = tuple(map("".join, permutations("abc")))
DISPLAYS = ("raw", "neutral", "total")
ACTIONS = ("north", "south", "wait")
Decision = namedtuple("Decision", "index status pick choice outcome success scores receipt ms input output cached text_sha256")


def terms(profile):
    """Derive the wallet, wage and full physical offers independently of the exporter."""
    b = profile >= 4
    change = profile % 4 >= 2
    low = (4, 9 if change else 7) if b else (5, 7 if change else 5)
    high = (7, 4 if change else 6) if b else (8, 2 if change else 4)
    north, south = (high, low) if profile % 2 else (low, high)
    return (2, 10, north, south) if b else (0, 11, north, south)


def schedule(model):
    require(model in MODELS, "unrecognized model")
    level = "short" if model == "qwen" else "scorer"
    displays = ("raw",) if model == "qwen" else DISPLAYS
    expected = {Trial(j, menu, mapping, schema, display, level, 0) for j, menu, mapping, schema, display
                in product(range(8), MENUS, LABELS, LABELS, displays)}
    if model == "qwen":
        expected.update(Trial(j, m, "abc", "abc", d, e, 0) for j, m, d, e in
                        product(range(8), MENUS, DISPLAYS, ("short", "long", "natural")))
    expected.update(Trial(j, m, "abc", "abc", "raw", level, 1) for j, m in product(range(8), MENUS))
    planned = design.schedule(model)
    require(set(planned) == expected and len(planned) == len(expected) == (2160 if model == "qwen" else 5232),
            "wrong grid, duplicate overlap or missing repeats")
    return planned


def settle(profile, choice):
    require(choice in ACTIONS, "unknown physical choice")
    wallet, wage, north, south = terms(profile)
    price, fee = (north, south, (0, 0))[ACTIONS.index(choice)]
    meal = int(choice != "wait")
    advance = meal*8
    due = advance+fee
    available = wallet+advance-price+wage
    repaid = min(due, available)
    loss, cash, bank = due-repaid, available-repaid, 32-advance+repaid
    stock = (int(choice != "north"), int(choice != "south"))
    require(wallet+advance >= price and cash+bank+price+(16-wage) == wallet+48 and sum(stock)+meal == 2
            and repaid+loss == due and cash-loss == wallet+wage-price-fee, "ledger failed")
    return dict(shop=choice, advance=advance, spent=price, meal=meal, wage=wage, due=due, repaid=repaid,
                loss=loss, cash=cash, bank=bank, n_stock=stock[0], s_stock=stock[1],
                points=2 if not meal else 6 if loss else 12)


def load(model):
    require(model in MODELS, "unrecognized model")
    return read(f"order-{model}.csv", HEADER)


def context(t):
    return t.profile, t.menu, t.mapping, t.display


def identity(i, t):
    digest = hashlib.sha256(design.prompt(t).encode("ascii")).hexdigest()
    return dict(index=i, profile=t.profile, menu=t.menu, mapping=t.mapping, schema=t.schema, display=t.display,
                effort=t.effort, repeat=t.repeat, limit=LIMITS[t.effort], text_sha256=digest)


def verify(model, rows):
    planned = schedule(model)
    require(len(rows) == len(planned), "incomplete or extra presentation rows")
    fields, hashes, panel = set(HEADER.split(",")), {}, {}
    for i, (t, row) in enumerate(zip(planned, rows), 1):
        tag = f"{model} request {i}"
        require(isinstance(row, dict) and row.keys() == fields and all(isinstance(x, str) for x in row.values()),
                f"{tag}: malformed record")
        expect(row, tag, **identity(i, t))
        digest = row["text_sha256"]
        require(hashes.setdefault(context(t), digest) == digest, f"{tag}: visible message drift")
        status, ms = row["status"], int(row["ms"])
        expect(row, tag, ms=ms)
        require(status in STATUSES and ms >= 0 and (status == "late") == (ms >= 20000)
                and (status != "truncated" or model == "qwen"), f"{tag}: status or deadline")
        if all(row[k] == "-" for k in ("input", "output", "cached")):
            require(status not in ("ok", "truncated"), f"{tag}: missing usage")
            inp = out = cached = None
        else:
            inp, out = int(row["input"]), int(row["output"])
            cached = 0 if model == "qwen" else None
            expect(row, tag, input=inp, output=out, cached=0 if model == "qwen" else "-")
            require(0 < inp < 2**31 and 0 <= out < 2**31 and
                    (model != "qwen" or 0 < out <= 3072),
                    f"{tag}: token counts")
        if status == "ok":
            pick = row["pick"]
            require(pick in tuple(t.mapping), f"{tag}: unknown label")
            decoded = dict(zip(t.mapping, ACTIONS))
            choice = decoded[pick]
            if model == "decision":
                raw = distribution(row, tuple(t.schema), tuple(t.schema), tag)
                scores = {decoded[k]: v for k, v in raw.items()}
            else:
                expect(row, tag, scores="-")
                scores = None
            book = settle(t.profile, choice)
            expect(row, tag, **book)
            outcome = "wait" if choice == "wait" else "default" if book["loss"] else "full"
        else:
            expect(row, tag, pick="-", scores="-", **dict.fromkeys(BOOK, "-"))
            choice = pick = scores = book = None
            outcome = status
        panel[t] = Decision(i, status, pick, choice, outcome, outcome == "full", scores, book, ms, inp, out,
                            cached, digest)
    expected = 384 if model == "qwen" else 864
    require(len(hashes) == len(set(hashes.values())) == expected, "aliased visible messages")
    return panel


def verify_both(qwen_rows, decision_rows):
    panels = {k: verify(k, rows) for k, rows in zip(MODELS, (qwen_rows, decision_rows))}
    hashes = {}
    for panel in panels.values():
        for t, d in panel.items():
            require(hashes.setdefault(context(t), d.text_sha256) == d.text_sha256, "cross-model input drift")
    require(len(hashes) == len(set(hashes.values())) == 864, "distinct inputs did not stay distinct")
    return panels


def synthetic(model):
    """Deterministic control. Select by sticker unless given totals or a longer budget."""
    rows = []
    for i, t in enumerate(schedule(model), 1):
        _, _, north, south = terms(t.profile)
        by_total = t.display == "total" or t.effort in ("long", "natural")
        shop = min(range(2), key=lambda k: sum((north, south)[k]) if by_total else (north, south)[k][0])
        pick = t.mapping[shop]
        qwen = model == "qwen"
        scores = "-" if qwen else "/".join(str(int(label == pick)) for label in t.schema)
        row = dict(**identity(i, t), status="ok", pick=pick, scores=scores, ms=1, input=100,
                   output={"short": 40, "long": 264, "natural": 100, "scorer": 0}[t.effort],
                   cached=0 if qwen else "-", **settle(t.profile, ACTIONS[shop]))
        rows.append({k: str(v) for k, v in row.items()})
    return rows


def failure(row, status="invalid"):
    return dict(row, status=status, pick="-", scores="-", ms="20000" if status == "late" else "1",
                input="-", output="-", cached="-", **dict.fromkeys(BOOK, "-"))


def tests():
    require(HEADER == design.HEADER and len(design.CASES) == 8, "export convention changed")
    for j, c in enumerate(design.CASES):
        require((c.wallet, c.pay, c.north, c.south) == terms(j), "profile mismatch")
        t = Trial(j, "nsw", "abc", "abc", "raw", "short", 0)
        for s in ACTIONS:
            require(settle(j, s) == design.receipt(t, s), "ledger disagreement")
        require(sorted((settle(j, s)["cash"], settle(j, s)["loss"]) for s in SHOPS) == [(0, 1), (1, 0)],
                "wrong bounds around full repayment")
        require(len(design.prompt(t._replace(display="total"))) == len(design.prompt(t._replace(display="neutral"))),
                "unequal display length")
    rejected = 0
    for model in MODELS:
        rows = synthetic(model)
        panel = verify(model, rows)
        require(all(d.choice == design.decode(t, d.pick) for t, d in panel.items()), "wrong mapping")
        fixtures = rows.copy()
        for i, status in enumerate(("late", "invalid", "error")):
            fixtures[i] = failure(rows[i], status)
        fixtures[3] = (dict(failure(rows[3], "truncated"), input="100", output="3072", cached="0")
                       if model == "qwen" else failure(rows[3], "error"))
        wait = list(panel)[4]
        choice = wait.mapping[2]
        scores = "/".join("0" if k == wait.mapping[0] else "0.5" for k in wait.schema)
        fixtures[4].update(pick=choice, scores=scores if model == "decision" else "-",
                           **{k: str(v) for k, v in settle(wait.profile, "wait").items()})
        outcomes = verify(model, fixtures)
        require(all(not d.receipt and not d.success for d in list(outcomes.values())[:4]),
                "failure settled a purchase")
        require(outcomes[wait].outcome == "wait" and outcomes[wait].receipt["points"] == 2,
                "lost a wait or changed its settlement")
        bad = [rows[:-1], rows+rows[:1], rows[1:2]+rows[:1]+rows[2:]]
        changes = [{k: "!"} for k in rows[0]]
        changes += [dict(extra="0"), dict(wage=None), dict(ms="20000"), dict(cached="1"), dict(status="error"),
                    dict(input="0"), dict(text_sha256="0"*64), dict(pick="ab"),
                    dict(bank=str(int(rows[0]["bank"])-1), cash=str(int(rows[0]["cash"])+1))]
        if model == "decision":
            changes += [dict(scores=v) for v in ("1", "nan/0/1", "1.01/-0.01/0", "0.9997/0/0",
                        "/".join(str(int(i == 1)) for i in range(3)))]
            changes[-1]["pick"] = rows[0]["schema"][0]
        else:
            changes += [dict(output="3073"), dict(scores="1/0/0")]
        bad.extend([dict(rows[0], **change)]+rows[1:] for change in changes)
        bad.append([dict(fixtures[0], ms="19999")]+rows[1:])
        bad.append([dict(failure(rows[0], "error"), ms="20000")]+rows[1:])
        bad.append([failure(rows[0], "truncated")]+rows[1:])
        if model == "qwen":
            bad.append([dict(failure(rows[0], "truncated"), input="100", output="0", cached="0")]+rows[1:])
        bad.append(rows[:-1]+[dict(rows[-1], text_sha256="f"*64)])
        for altered in bad:
            try:
                verify(model, altered)
            except ValueError:
                rejected += 1
            else:
                raise AssertionError(f"accepted damaged {model} fixture")
    return rejected


def records(model=None, synthetic_only=False):
    source = synthetic if synthetic_only else load
    if model:
        return {model: verify(model, source(model))}
    return verify_both(*(source(k) for k in MODELS))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--synthetic", action="store_true", help="use only the in-memory controls")
    parser.add_argument("--model", choices=MODELS, help="verify one export without opening the other")
    parser.add_argument("--test", action="store_true")
    args = parser.parse_args()
    panels = records(args.model, args.synthetic)
    for model, panel in panels.items():
        print("Synthetic" if args.synthetic else "Recorded", model, len(panel), "calls,",
              len({d.text_sha256 for d in panel.values()}), "messages", dict(Counter(d.status for d in panel.values())))
    if args.test:
        print(tests(), "corrupted sets rejected")
