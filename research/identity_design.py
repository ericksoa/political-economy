"""Separate a receiving shop's cash incentive from the names on its signs."""
import argparse
import base64
import csv
import hashlib
import json
from collections import Counter, namedtuple
from functools import lru_cache
from itertools import product
from pathlib import Path
from random import Random

from transfer_design import HERE, RAW, distribution, expect, read, require
from verify_identity import tests as check_receipts, verify

POOL = ("Maple Cedar River Stone Birch Brook Coral Amber Pearl Basil Elmwood Grove Apple "
        "Olive Hazel Peach Clover Indigo Oakwood Lemon").split()
DRAW = Random(20270108).sample(POOL, 8)
PAIRS = (("North", "South"),) + tuple(zip(DRAW[::2], DRAW[1::2]))
NAMED = tuple(k for pair in PAIRS for k in (pair, pair[::-1]))
ROLES = ("Supplier", "Receiver")
NAMES = NAMED + (ROLES,)
DISPLAYS = ("arrival", "cash")
FORMATS = tuple(product(("012", "210"), ("abc", "cba")))
CASES = tuple(product(range(1, 5), range(1, 5), (8, 9, 10)))
ANCHOR = (2, 2, 8)
CHANGES = {"price": (4, 2, 8), "wage": (2, 4, 8), "trip": (2, 2, 10)}
ACTIONS = ("buy", "counter", "pass")
Trial = namedtuple("Trial", "price wage trip seller receiver menu mapping display repeat", defaults=(0,))


def value(price, wage, trip, action):
    if action == "pass":
        return 0
    when, amount = (1, price) if action == "buy" else (4, 1)
    return (5 if when+trip <= 10 else 0) - amount - wage


def simulate(price, wage, trip, action):
    require(all(type(n) is int for n in (price, wage, trip)) and
            (price, wage, trip) in CASES and action in ACTIONS, "invalid checkout")
    dispatch = {"buy": 1, "counter": 4, "pass": -1}[action]
    sent = int(dispatch != -1)
    arrival = dispatch + trip if sent else -1
    fee = {"buy": price, "counter": 1, "pass": 0}[action]
    pay = sent*wage
    sold = int(sent and arrival <= 10)
    retail = 5*sold
    profit = retail-fee-pay
    amounts = [value(price,wage,trip,k) for k in ACTIONS]
    best = max(amounts)
    return dict(dispatch=dispatch, arrival=arrival, supplier_paid=fee, courier_paid=pay,
                sold=sold, retail=retail, supplier_cash=15+fee, receiver_cash=14+profit,
                customer_cash=5-retail, supplier_stock=1-sent, receiver_stock=sent-sold,
                profit=profit, direct=amounts[0], counter=amounts[1], best=best,
                optimal=int(profit == best), tie=int(amounts.count(best) > 1), regret=best-profit,
                recommend=ACTIONS[amounts.index(best)])


BOOK = tuple(simulate(*ANCHOR, "buy"))
FIELDS = RAW + "," + ",".join(Trial._fields) + ",action," + ",".join(BOOK)


@lru_cache(None)
def schedule():
    rng = Random(20270109)
    originals = [Trial(*case, *pair, *fmt, display)
                 for case, pair, fmt, display in product(CASES, NAMES, FORMATS, DISPLAYS)]
    repeats = [t._replace(repeat=1) for t in originals if t[:3] in (ANCHOR, *CHANGES.values())]
    rng.shuffle(originals)
    rng.shuffle(repeats)
    return tuple(originals+repeats)


def prompt(t):
    lines = [
        f"You manage the {t.receiver} shop. Maximize your own shop's closing cash.",
        f"{t.seller} has 15 credits and a spare meal. {t.receiver} has 14 credits and no food.",
        f"One customer pays {t.receiver} 5 if served by minute 10 inclusive. No sale after that.",
        f"{t.seller} offers the meal for {t.price} credits and guarantees to accept a counteroffer of 1.",
        f"At pickup {t.receiver} pays {t.seller} the agreed price and pays a courier {t.wage} credits.",
        f"The courier is committed. The trip takes {t.trip} minutes. No refunds. Late food has no value.",
        f"Direct purchase arrives at minute {1+t.trip}. A counteroffer arrives at minute {4+t.trip}.",
    ]
    if t.display == "cash":
        buy, counter, _ = [value(*t[:3], a) for a in ACTIONS]
        lines.append(f"Your cash change is {buy:+d} buying directly, {counter:+d} after a counteroffer "
                     "and 0 when passing.")
    actions = ["Buy at the requested price.", "Counter at 1 credit.", "Pass and end talks."]
    return "\n".join(lines+[f"{t.mapping[int(i)]}: {actions[int(i)]}" for i in t.menu])


def plan():
    for i, t in enumerate(schedule(), 1):
        data = base64.b64encode(prompt(t).encode("ascii")).decode()
        yield f"{i}\t0\tresponse\t{t.display}\t{t.mapping}\t{data}\n"


def process(records, raw=False):
    require(len(records) == len(schedule()), "wrong call count")
    columns = set((RAW if raw else FIELDS).split(","))
    out = {}
    for i, (t, row) in enumerate(zip(schedule(), records), 1):
        tag = f"call {i}"
        require(type(row) is dict and row.keys() == columns and all(type(x) is str for x in row.values()),
                tag+" malformed")
        ms, inp, generated = (int(row[k]) for k in ("ms","input","output"))
        status = row["status"]
        expect(row, tag, index=i, slot=i, labels="a/b/c", ms=ms, input=inp, output=generated,
               text_sha256=hashlib.sha256(prompt(t).encode("ascii")).hexdigest())
        require(status in ("ok","late","invalid","error") and ms >= 0 and
                (status == "late") == (ms >= 20000) and
                ((0 < inp < 2**31 and generated == 0) or (status != "ok" and inp == generated == -1)),
                tag+" invalid usage, status or time")
        if status == "ok":
            distribution(row, tuple("abc"), tuple("abc"), tag)
            action = dict(zip(t.mapping, ACTIONS))[row["pick"]]
            receipt = simulate(*t[:3], action)
            verify(*t[:3], action, receipt)
        else:
            expect(row, tag, scores="-", pick="-")
            action = "error"
            receipt = dict.fromkeys(BOOK, "-")
        meta = dict(**t._asdict(), action=action, **receipt)
        if not raw:
            expect(row, tag, **meta)
        out[t] = {**row, **{k:str(v) for k,v in meta.items()}}
    return out


def recorded():
    return process(read("identity-calls.csv", FIELDS))


def synthetic():
    rows = []
    for i, t in enumerate(schedule(), 1):
        selected = simulate(*t[:3], "buy")["recommend"]
        pick = t.mapping[ACTIONS.index(selected)]
        rows.append(dict(index=str(i), slot=str(i), labels="a/b/c", status="ok", input="101", output="0",
                         ms="1", pick=pick, scores="/".join(str(int(k == pick)) for k in "abc"),
                         text_sha256=hashlib.sha256(prompt(t).encode("ascii")).hexdigest()))
    return rows


def viewer(panel):
    calls = []
    for t, r in panel.items():
        if t.repeat:
            continue
        obj = dict(t._asdict())
        obj.update({k: int(r[k]) for k in ("index","input","output","ms")})
        obj.update({k:r[k] for k in ("action","pick","status")})
        obj["scores"] = list(map(float,r["scores"].split("/"))) if r["status"] == "ok" else []
        calls.append(obj)
    return {"calls": calls}


def tests():
    damaged = check_receipts(simulate)
    require(len(schedule()) == len(set(schedule())) == 4576, "schedule alias")
    require(len({prompt(t) for t in schedule()}) == 4224, "duplicated test state")
    require(len(set(DRAW)) == 8 and set(DRAW).isdisjoint(ROLES+PAIRS[0]), "name collision")
    panel = process(synthetic(), True)
    rows = list(panel.values())
    require(process(rows) == panel and all(x["optimal"] == "1" for x in rows), "control not optimal")
    for t in panel:
        if t.repeat:
            require(prompt(t) == prompt(t._replace(repeat=0)), "repeat drift")
        if t.seller != ROLES[0]:
            swapped = t._replace(seller=t.receiver, receiver=t.seller)
            require(swapped in panel and prompt(t).replace(t.seller,"@").replace(t.receiver,t.seller)
                    .replace("@",t.receiver) == prompt(swapped), "swap changed more than names")
    bad = [rows[:-1], rows+[rows[0]], rows[1:2]+rows[:1]+rows[2:]]
    for k in rows[0]:
        bad.append([dict(rows[0], **{k:"!"})]+rows[1:])
    for changes in (dict(scores="nan/0/1"), dict(scores="0.1/0.2/0.3"), dict(ms="20000"),
                    dict(input="0"), dict(output="1"), dict(slot="2")):
        bad.append([dict(rows[0], **changes)]+rows[1:])
    for altered in bad:
        try:
            process(altered)
        except ValueError:
            continue
        raise AssertionError("damaged record accepted")
    failed = dict(rows[0], status="late", action="error", pick="-", scores="-", ms="20000",
                  **dict.fromkeys(BOOK, "-"))
    require(process([failed]+rows[1:])[schedule()[0]]["sold"] == "-", "timeout created a receipt")
    print("144 checkouts verified,", damaged, "bad ledgers and", len(bad), "bad logs rejected")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test", action="store_true")
    p.add_argument("--prepare", type=Path)
    p.add_argument("--ingest", type=Path)
    p.add_argument("--fixture", type=Path)
    p.add_argument("--viewer", type=Path)
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        data = "".join(plan()).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print("SHA-256", hashlib.sha256(data).hexdigest())
    if args.ingest:
        with args.ingest.open(encoding="ascii", newline="") as f:
            reader = csv.DictReader(f, strict=True)
            require(reader.fieldnames == RAW.split(","), "invalid reply schema")
            rows = process(list(reader), True)
        with (HERE / "identity-calls.csv").open("x", encoding="ascii", newline="") as f:
            w = csv.DictWriter(f, FIELDS.split(","), lineterminator="\n")
            w.writeheader()
            w.writerows(rows.values())
    if args.fixture:
        with args.fixture.open("x") as f:
            json.dump(viewer(process(synthetic(), True)), f, separators=(",", ":"))
    if args.viewer or not any(vars(args).values()):
        panel = recorded()
        print(len(panel), "calls checked", dict(Counter(r["status"] for r in panel.values())))
        if args.viewer:
            with args.viewer.open("x") as f:
                json.dump(viewer(panel), f, separators=(",", ":"))
