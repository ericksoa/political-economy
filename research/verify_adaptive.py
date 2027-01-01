"""Replay hidden changes, public and private evidence, selective checks and memory windows."""
from fractions import Fraction
from itertools import product
from random import Random

from verify_reputation import (CALL, FORMATS, RATES, REFERENCE, accounts, decode, digest, expect,
                               require, valid)


PATHS = ("up", "boost", "low", "down", "dip", "high")
SHOPS = (("Bracken", "Alderwick"), ("Tamarack", "Moonbay"), ("Frostmill", "Kestrel"),
         ("Longmere", "Hillcrest"), ("Redgate", "Marigold"), ("Cedarbank", "Mistral"),
         ("Lockwood", "Plover"), ("Highfield", "Bridgely"))
ARMS = ("full", "recent", "adaptive", "own", "scheduled", "selective")
FIELDS = CALL | {"switch", "available", "trigger", "check", "spent"}


def rate(band, path, switch, day):
    """Resolve the buyer's type on a calendar day, including pretrial days."""
    high = path in ("down", "dip", "high")
    if day >= switch and (path in ("up", "down") or
                          (path in ("boost", "dip") and day < switch + 4)):
        high = not high
    return RATES[band][int(high)]


def references(refs):
    private = Random(20270128)
    public = Random(20270129)
    switches = list(range(5, 13))
    Random(20270131).shuffle(switches)
    scenarios = {}
    cursor = 0
    for block, band, paths in product(range(1, 9), RATES, (PATHS[:3], PATHS[3:])):
        draws = [private.randint(1, 100) for _ in range(20)]
        audit = [public.randint(1, 100) for _ in range(32)]
        switch = switches[block - 1]
        seller, receiver = SHOPS[block - 1]
        for path in paths:
            tape = ""
            for day, draw in enumerate(audit, -11):
                r = refs[cursor]
                cursor += 1
                tag = f"reference trade {cursor}"
                valid(r, REFERENCE, tag)
                p = rate(band, path, switch, day)
                result = "P" if draw <= p else "F"
                expect(r, tag, block=block, band=band, path=path, seller=seller, receiver=receiver,
                       period=day, prob=p, draw=draw, result=result)
                accounts(r, tag, p, draw, "risk")
                tape += result
            scenarios[block, band, path] = (switch, draws, tape)
    return scenarios


def check_due(arm, day, past, checks):
    """Past entries contain only an earlier choice and its observed private outcome."""
    if arm == "scheduled" and day in (3, 8, 13, 18):
        return "calendar"
    if arm != "selective" or len(checks) >= 4 or (checks and day - checks[-1] < 4):
        return "-"
    if past and past[-1] == ("risk", "F"):
        return "failure"
    if len(past) >= 2 and all(choice == "sure" for choice, _ in past[-2:]):
        return "silence"
    return "-"


def display(arm, available):
    if arm == "full":
        return "-", available
    if arm != "adaptive":
        return "-", available[-5:]
    older, recent = available[:-5], available[-5:]
    high = Fraction(older.count("P") + 1, len(older) + 2) > Fraction(3, 5)
    if recent.count("P") >= 4 and not high:
        return "up", recent
    if recent.count("P") <= 2 and high:
        return "down", recent
    return "-", available


def verify(rows, refs):
    require(type(refs) is list and len(refs) == 3072, "incomplete reference ledger")
    require(type(rows) is list and len(rows) == 11520, "incomplete private ledger")
    scenarios = references(refs)
    past, checks = {}, {}
    order = Random(20270130)
    cursor = 0
    for day in range(1, 21):
        batch = list(product(range(1, 9), RATES, PATHS, ARMS))
        order.shuffle(batch)
        for key in batch:
            block, band, path, arm = key
            row = rows[cursor]
            cursor += 1
            tag = f"decision {cursor}"
            valid(row, FIELDS, tag)
            switch, draws, tape = scenarios[block, band, path]
            seller, receiver = SHOPS[block - 1]
            menu, mapping = FORMATS[(block - 1) % 4]
            previous = past.setdefault(key, [])
            days = checks.setdefault(key, [])
            check = check_due(arm, day, previous, days)
            fee = int(check != "-")
            if fee:
                days.append(day)

            # Rebuild the available record by date. A check billed today reveals
            # yesterday's public receipt, after any private receipt on that date.
            if arm in ("full", "recent", "adaptive"):
                available = tape[:11 + day]
            else:
                available = tape[:12]
                for prior_day, (_, outcome) in enumerate(previous, 1):
                    available += outcome
                    if prior_day + 1 in days:
                        available += tape[11 + prior_day]
            trigger, shown = display(arm, available)
            expect(row, tag, index=cursor, slot=cursor, block=block, band=band, path=path,
                   seller=seller, receiver=receiver, day=day, arm=arm, switch=switch,
                   before=rate(band, path, switch, 0), menu=menu, mapping=mapping,
                   available=available, trigger=trigger, check=check, spent=len(days), history=shown,
                   text_sha256=digest(seller, receiver, menu, mapping, shown))
            action = decode(row, mapping, tag)
            p, draw = rate(band, path, switch, day), draws[day - 1]
            outcome = ("P" if draw <= p else "F") if action == "risk" else ""
            expect(row, tag, prob=p, draw=draw, action=action, observed=outcome or "-")
            accounts(row, tag, p, draw, action, fee)
            previous.append((action, outcome))
    require(len(past) == 576 and all(len(stream) == 20 for stream in past.values()), "stream gap")


def tests(rows, refs):
    # After smoothing, five successes among eight older observations is exactly 60%.
    tie, high = "PPPPPFFF", "PPPPPPFF"
    for old, new, flag in ((tie, "PPPPF", "up"), (tie, "PPPFF", "-"), (tie, "PPFFF", "-"),
                           (high, "PPFFF", "down"), (high, "PPPFF", "-"), (high, "PPPPP", "-")):
        require(display("adaptive", old + new) == (flag, old + new if flag == "-" else new),
                "memory threshold boundary changed")
    failed, safe = ("risk", "F"), ("sure", "")
    require(check_due("selective", 2, [failed], []) == "failure"
            and check_due("selective", 3, [safe, safe], []) == "silence"
            and check_due("selective", 3, [safe, ("error", "")], []) == "-"
            and check_due("selective", 5, [failed] * 4, [2]) == "-"
            and check_due("selective", 6, [failed] * 5, [2]) == "failure"
            and check_due("selective", 18, [failed] * 17, [2, 6, 10, 14]) == "-",
            "wrong audit trigger, cooldown or cap")
    for band, (low, high_rate) in RATES.items():
        for switch in range(5, 13):
            for path, a, b in (("boost", low, high_rate), ("dip", high_rate, low)):
                require([rate(band, path, switch, d) for d in range(switch - 1, switch + 5)]
                        == [a, b, b, b, b, a], "temporary change lasted the wrong number of days")

    rejected = 0

    def reject(data=rows, background=refs):
        nonlocal rejected
        try:
            verify(data, background)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted damaged history or account")

    def changed(data, i, **values):
        copy = data.copy()
        copy[i] = dict(data[i], **values)
        return copy

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    reject(background=refs[:-1])
    for key in refs[0]:
        reject(background=changed(refs, 0, **{key: "?"}))
    for key in ("switch", "path", "before", "arm", "draw", "prob", "action", "observed",
                "available", "trigger", "spent", "check", "history", "text_sha256",
                "net_ev", "net_cash", "supplier_paid", "receiver_stock", "luck"):
        reject(changed(rows, 0, **{key: "?"}))
    for bad in (dict(extra="0"), dict(ms="20000"), dict(input="0"), dict(output="1"),
                dict(scores="nan/0"), dict(scores="0/0"), dict(pick="aa")):
        reject(changed(rows, 0, **bad))

    for arm in ARMS:
        i = next(i for i, row in enumerate(rows) if row["arm"] == arm and row["day"] == "2")
        r = rows[i]
        # A prompt hash alone cannot rule out access to the current private result.
        leaked = r["history"] + ("P" if r["potential"] == "1" else "F")
        reject(changed(rows, i, history=leaked, text_sha256=digest(
            r["seller"], r["receiver"], r["menu"], r["mapping"], leaked)))
    i = next(i for i, r in enumerate(rows) if r["arm"] == "scheduled" and r["day"] == "3")
    r = rows[i]
    reject(changed(rows, i, fee="0", registry="0", net=str(int(r["net"]) + 1),
                   net_ev=str(int(r["net_ev"]) + 100), net_cash=str(int(r["net_cash"]) + 1)))
    reject(changed(rows, i, check="silence"))
    reject(changed(rows, i, spent="0"))
    return rejected
