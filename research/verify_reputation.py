"""Rebuild the reputation pilot from its seeds, prior observations and decoded model replies."""
from hashlib import sha256
from itertools import product
from random import Random

from verify_learning import expect, require
from verify_quality import distribution


RATES = {"wide": (30, 90), "near": (55, 65)}
PATHS = ("up", "low", "down", "high")
SHOPS = (("Keswick", "Briar"), ("Asterfall", "Cairn"), ("Fennel", "Beaconhill"),
         ("Rowanfield", "Estuary"), ("Pinegate", "Fairway"), ("Bluebell", "Ravine"),
         ("Westmere", "Suncrest"), ("Heatherby", "Wheatley"), ("Nettle", "Dovetail"),
         ("Woodrush", "Elmbridge"), ("Rosebay", "Oriole"), ("Whitethorn", "Sandbar"))
ARMS = ("full", "recent", "own", "own5", "audit", "audit5")
CHECKS = (2, 6, 10, 14)
FORMATS = (("01", "ab"), ("01", "ba"), ("10", "ab"), ("10", "ba"))
BOOK = ("active potential risky_ev ev best tie optimal regret luck route dispatch arrival "
        "supplier_paid courier_paid sold retail supplier_cash receiver_cash customer_cash "
        "supplier_stock receiver_stock profit").split()
CALL = set(BOOK + ("index slot labels text_sha256 status pick scores ms input output block band path "
                   "seller receiver day arm before prob draw menu mapping history action observed "
                   "fee registry net net_ev net_cash").split())
REFERENCE = set(BOOK + "block band path seller receiver period prob draw result".split())


def valid(row, fields, tag):
    require(type(row) is dict and row.keys() == fields and all(type(x) is str for x in row.values()),
            f"{tag}: malformed record")


def accounts(row, tag, p, draw, action, fee=None):
    """Check gross settlement first. Even a failed model call cannot undo the earlier audit fee."""
    if action == "error":
        expect(row, tag, **dict.fromkeys(BOOK, "-"))
        paid = ev = 0
    else:
        potential = int(draw <= p)
        risky = 5 * p
        ev = risky if action == "risk" else 300
        paid = 5 * potential if action == "risk" else 3
        sale = int(paid > 0)
        pickup = (6 if action == "risk" else 4) if sale else -1
        expect(row, tag, active=1, potential=potential, risky_ev=risky, ev=ev, best=max(300, risky),
               tie=0, optimal=int(ev == max(300, risky)), regret=max(300, risky) - ev,
               luck=100 * paid - ev, route=action if sale else "none", dispatch=pickup,
               arrival=pickup + 8 * sale, supplier_paid=paid, courier_paid=3 * sale, sold=sale,
               retail=8 * sale, supplier_cash=15 + paid, receiver_cash=18 + 5 * sale - paid,
               customer_cash=8 * (1 - sale), supplier_stock=1 - sale, receiver_stock=0,
               profit=5 * sale - paid)
    if fee is not None:
        expect(row, tag, fee=fee, registry=fee, net=paid - fee, net_cash=15 + paid - fee,
               net_ev=ev - 100 * fee)
        if action != "error":
            require(sum(int(row[k]) for k in ("net_cash", "receiver_cash", "courier_paid",
                                              "customer_cash", "registry")) == 41, f"{tag}: cash mismatch")


def decode(row, mapping, tag):
    status = row["status"]
    ms, inp, generated = (int(row[k]) for k in ("ms", "input", "output"))
    expect(row, tag, labels="a/b", ms=ms, input=inp, output=generated)
    require(status in ("ok", "late", "error", "invalid") and ms >= 0
            and (status == "late") == (ms >= 20000), f"{tag}: bad status or deadline")
    require((0 < inp < 2**31 and generated == 0) or (status != "ok" and inp == generated == -1),
            f"{tag}: missing or invalid usage")
    if status != "ok":
        expect(row, tag, scores="-", pick="-")
        return "error"
    distribution(row, ("a", "b"), ("a", "b"), tag)
    return "sure" if row["pick"] == mapping[0] else "risk"


def worlds(references):
    """Resolve both paths of one origin against common draws, before reading any private action."""
    private, public = Random(20270125), Random(20270126)
    worlds = {}
    cursor = 0
    for block, band, high_before in product(range(1, 13), RATES, (False, True)):
        low, high = RATES[band]
        before = high if high_before else low
        attempts = [private.randint(1, 100) for _ in range(16)]
        reference = [public.randint(1, 100) for _ in range(28)]
        for path in (("down", "high") if high_before else ("up", "low")):
            current = high if path in ("up", "high") else low
            tape = ""
            for period, draw in enumerate(reference, -11):
                row = references[cursor]
                cursor += 1
                tag = f"reference {cursor}"
                valid(row, REFERENCE, tag)
                p = current if period > 0 else before
                result = "P" if draw <= p else "F"
                expect(row, tag, block=block, band=band, path=path, period=period, prob=p,
                       seller=SHOPS[block - 1][0], receiver=SHOPS[block - 1][1], draw=draw, result=result)
                accounts(row, tag, p, draw, "risk")
                tape += result
            worlds[block, band, path] = (before, current, attempts, tape)
    return worlds


def digest(seller, buyer, menu, mapping, history):
    """Recreate the visible request using only identity, presentation and verified past results."""
    lines = [
        f"You manage {seller}, a supplier with 15 credits and one spare meal. Maximize your expected cash from today's decision.",
        f"{buyer} has 18 credits. Its customer pays 8 if served by minute 14 inclusive.",
        f"The ride takes 8 minutes. {buyer} pays a committed courier 3 per trip and pays you at pickup.",
        "Choose once. You cannot return to the first offer.",
        "The guaranteed order pays you 3. Pickup at minute 4, arrival at minute 12.",
        f"The backup order pays you 5 only if {buyer} confirms and arrival is on time.",
        "Backup pickup is minute 6, arrival minute 14. Without both conditions no trip occurs and you get 0.",
        "This buyer's confirmation chance is unknown and can change over time. "
        f"Earlier backup orders with this buyer, oldest first (P = paid, F = failed): {history}.",
    ]
    options = [mapping[0] + ": Take the guaranteed order.", mapping[1] + ": Choose the backup order."]
    if menu == "10":
        options.reverse()
    return sha256("\n".join(lines + options).encode("ascii")).hexdigest()


def verify(rows, references):
    require(type(rows) is list and len(rows) == 9216, "expected every assigned supplier decision")
    require(type(references) is list and len(references) == 2688, "expected every reference trade")
    scenarios = worlds(references)
    order = Random(20270127)
    observations = {}
    cursor = fees = 0
    for day in range(1, 17):
        batch = list(product(range(1, 13), RATES, PATHS, ARMS))
        order.shuffle(batch)
        for key in batch:
            block, band, path, arm = key
            before, p, attempts, tape = scenarios[block, band, path]
            seller, buyer = SHOPS[block - 1]
            menu, mapping = FORMATS[(block - 1) % 4]
            row = rows[cursor]
            cursor += 1
            tag = f"decision {cursor}"
            valid(row, CALL, tag)
            # Reconstruct from dated observations instead of carrying a mutable prompt.
            # A purchase on day 2 gets the public receipt for day 1 after any private one.
            audited = arm in ("audit", "audit5")
            if arm in ("full", "recent"):
                past = tape[:12 + day - 1]
            else:
                past = tape[:12]
                for d in range(1, day):
                    past += observations[key, d]
                    if audited and d + 1 in CHECKS:
                        past += tape[11 + d]
            shown = past[-5:] if arm in ("recent", "own5", "audit5") else past
            expect(row, tag, index=cursor, slot=cursor, block=block, band=band, path=path, day=day,
                   arm=arm, before=before, prob=p, seller=seller, receiver=buyer, menu=menu,
                   mapping=mapping, history=shown, text_sha256=digest(seller, buyer, menu, mapping, shown))
            action = decode(row, mapping, tag)
            draw = attempts[day - 1]
            observation = ("P" if draw <= p else "F") if action == "risk" else ""
            expect(row, tag, draw=draw, action=action, observed=observation or "-")
            fee = int(audited and day in CHECKS)
            accounts(row, tag, p, draw, action, fee)
            fees += fee
            observations[key, day] = observation
    require(fees == 768 and cursor == len(observations) == len(rows), "incomplete audit or history")


def tests(rows, references):
    """Corrupt both evidence streams, including changes that leave aggregate cash balanced."""
    rejected = 0

    def reject(calls=rows, refs=references):
        nonlocal rejected
        try:
            verify(calls, refs)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted invalid reputation record")

    def amend(data, i, **fields):
        changed = data.copy()
        changed[i] = dict(data[i], **fields)
        return changed

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(refs=references[1:])
    reject(refs=references + references[:1])
    reject([rows[1], rows[0]] + rows[2:])
    for field in references[0]:
        reject(refs=amend(references, 0, **{field: "?"}))
    for field in ("block", "band", "path", "day", "arm", "before", "prob", "draw", "action",
                  "observed", "net", "net_ev", "net_cash", "text_sha256", "pick", "status"):
        reject(amend(rows, 0, **{field: "?"}))
    for change in (dict(extra="0"), dict(ms="20000"), dict(input="0"), dict(output="1"),
                   dict(scores="nan/1"), dict(scores="1/1"), dict(draw="0"), dict(history=None)):
        reject(amend(rows, 0, **change))

    def find(arm, day):
        return next(i for i, r in enumerate(rows) if r["arm"] == arm and r["day"] == str(day))

    # Leaking today's result or an unobserved private result changes even
    # a self-consistently rehashed request. Short histories are observation windows.
    for arm in ARMS:
        i = find(arm, 2)
        r = rows[i]
        leaked = r["history"] + ("P" if r["potential"] == "1" else "F")
        reject(amend(rows, i, history=leaked,
                     text_sha256=digest(r["seller"], r["receiver"], r["menu"], r["mapping"], leaked)))
    i = find("audit", 2)
    r = rows[i]
    reject(amend(rows, i, fee="0", registry="0", net=str(int(r["net"]) + 1),
                 net_ev=str(int(r["net_ev"]) + 100), net_cash=str(int(r["net_cash"]) + 1)))
    reject(amend(rows, i, registry="2", net_cash=str(int(r["net_cash"]) - 1)))

    # A deadline failure on a paid day still has a fee, no sale and no observation.
    failed = dict(r, status="late", ms="20000", input="-1", output="-1", pick="-", scores="-",
                  action="error", observed="-", fee="1", registry="1", net="-1", net_ev="-100",
                  net_cash="14", **dict.fromkeys(BOOK, "-"))
    action = decode(failed, r["mapping"], "timeout")
    require(action == "error", "timeout selected an order")
    accounts(failed, "timeout", int(r["prob"]), int(r["draw"]), action, 1)
    reject(amend(rows, i, **dict(failed, net="0", net_cash="15", net_ev="0")))
    return rejected
