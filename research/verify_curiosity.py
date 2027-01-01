"""Independent replay of paid information requests, contracts and isolated pricing probes."""
from hashlib import sha256
from itertools import product
from random import Random

from verify_adaptive import PATHS, check_due, rate
from verify_reputation import (BOOK, FORMATS, RATES, REFERENCE, accounts, decode, digest,
                               expect, require, valid)


ARMS = ("own", "scheduled", "selective", "agent", "p1b2", "p2b2", "p2b4")
SHOPS = (("Oatfield", "Hawthorn"), ("Rowlock", "Cloudberry"), ("Russet", "Windfall"),
         ("Shoreline", "Teasel"), ("Granary", "Belltower"), ("Windmill", "Poplar"),
         ("Bluejay", "Redwood"), ("Ashford", "Moorland"))
TRADE = set(BOOK + ("trade block band path seller receiver day arm before switch prob draw menu "
                    "mapping price budget remaining prior quote_id decision receipt spent history "
                    "contract_id action observed fee registry net net_ev net_cash").split())
CALL = set(("index slot labels text_sha256 status pick scores ms input output trade kind block "
            "day price remaining history answer").split())


def evidence(refs):
    """Verify each external sale. Both tapes are shared only within the assigned triplet."""
    private_rng, public_rng = Random(20270201), Random(20270202)
    switches = list(range(5, 13))
    Random(20270204).shuffle(switches)
    data = {}
    i = 0
    for block, band, group in product(range(1, 9), RATES, (PATHS[:3], PATHS[3:])):
        private = [private_rng.randint(1, 100) for _ in range(20)]
        public = [public_rng.randint(1, 100) for _ in range(32)]
        switch = switches[block - 1]
        for path in group:
            tape = ""
            for day, draw in enumerate(public, -11):
                r = refs[i]
                i += 1
                tag = f"reference {i}"
                valid(r, REFERENCE, tag)
                prob = rate(band, path, switch, day)
                result = "P" if draw <= prob else "F"
                expect(r, tag, block=block, band=band, path=path, seller=SHOPS[block - 1][0],
                       receiver=SHOPS[block - 1][1], period=day, prob=prob, draw=draw, result=result)
                accounts(r, tag, prob, draw, "risk")
                tape += result
            data[block, band, path] = (switch, private, tape)
    return data


def quote_digest(seller, buyer, menu, mapping, history, day, price, remaining):
    """Only these pre-purchase fields may influence a request for information."""
    lines = [
        f"You manage {seller}, a supplier. Maximize expected total cash from orders minus information fees through day 20.",
        f"Today is day {day} of 20. You have {remaining} credits left for information. The allowance does not refill.",
        "Each day you choose a guaranteed 3 credits or 5 if the buyer confirms and 0 otherwise.",
        f"{buyer}'s chance of confirming is unknown and can change. Each order has its own draw.",
        f"Latest five observations, oldest first (P = paid, F = failed): {history}.",
        "Only choosing the risky order reveals its result. The next choice uses the latest five observations.",
        "Before today's order you can buy the result of a separate order from this buyer yesterday.",
        "Buying appends that result and drops the oldest. You still choose today's order afterward.",
        f"Price: {price} credit(s) from your cash and allowance. Every future check has this price.",
        "Skipping costs 0. Unspent cash is yours. No orders follow day 20.",
    ]
    options = [mapping[0] + ": Skip the check.", mapping[1] + ": Buy the check."]
    if menu == "10":
        options.reverse()
    return sha256("\n".join(lines + options).encode("ascii")).hexdigest()


def verify_call(row, index, slot, trade, kind, block, history, day="-", price="-", remaining="-"):
    tag = f"request {index}"
    valid(row, CALL, tag)
    seller, buyer = SHOPS[block - 1]
    menu, mapping = FORMATS[(block - 1) % 4]
    if kind in ("quote", "probe"):
        fingerprint = quote_digest(seller, buyer, menu, mapping, history, day, price, remaining)
    else:
        fingerprint = digest(seller, buyer, menu, mapping, history)
    expect(row, tag, index=index, slot=slot, trade=trade, kind=kind, block=block, day=day, price=price,
           remaining=remaining, history=history, text_sha256=fingerprint)
    action = decode(row, mapping, tag)
    if kind in ("quote", "probe"):
        action = {"sure": "skip", "risk": "buy", "error": "error"}[action]
    expect(row, tag, answer=action)
    return action


def probes():
    cases = []
    for block, history in product(range(1, 9), product("FP", repeat=5)):
        shown = "".join(history)
        cases.append(("lookup", block, shown))
        for values in product((2, 20), (1, 2), (2, 4)):
            cases.append(("probe", block, shown, *values))
    Random(20270205).shuffle(cases)
    return cases


def verify(trades, refs, calls):
    require(type(trades) is list and len(trades) == 10560, "wrong trade count")
    require(type(refs) is list and len(refs) == 3072, "wrong reference count")
    require(type(calls) is list, "wrong request format")
    scenarios = evidence(refs)
    responses = enumerate(calls, 1)

    def ask(*args):
        item = next(responses, None)
        require(item is not None, "missing response")
        index, row = item
        return index, verify_call(row, index, *args)

    order = Random(20270203)
    streams = {}
    i = 0
    for day in range(1, 21):
        batch = [(b, band, path, arm) for b, band, path in product(range(1, 9), RATES, PATHS)
                 for arm in (ARMS if band == "wide" else ARMS[:4])]
        order.shuffle(batch)
        for key in batch:
            block, band, path, arm = key
            seller, buyer = SHOPS[block - 1]
            menu, mapping = FORMATS[(block - 1) % 4]
            switch, draws, tape = scenarios[block, band, path]
            price = 2 if arm in ("p2b2", "p2b4") else 1
            budget = 2 if arm in ("p1b2", "p2b2") else 4
            past, purchases, visible = streams.setdefault(key, ([], [], list(tape[:12])))
            prior = "".join(visible[-5:])
            remaining = budget - len(purchases) * price
            r = trades[i]
            i += 1
            tag = f"trade {i}"
            valid(r, TRADE, tag)
            expect(r, tag, trade=i, block=block, band=band, path=path, arm=arm, day=day, seller=seller,
                   receiver=buyer, before=rate(band, path, switch, 0), switch=switch, menu=menu,
                   mapping=mapping, price=price, budget=budget, remaining=remaining, prior=prior)

            # The supplier must choose before either the private draw or the
            # result for sale can enter its prompt. Skipped slots cost no calls.
            quote_id = decision = "-"
            if day > 1 and arm in ARMS[3:]:
                if remaining < price:
                    decision = "empty"
                else:
                    quote_id, decision = ask(2*i - 1, i, "quote", block, prior, day, price, remaining)
            elif arm in ("scheduled", "selective"):
                decision = check_due(arm, day, past, purchases)
            bought = decision in ("buy", "calendar", "failure", "silence")
            fee = price if bought else 0
            receipt = "-"
            if bought:
                require(day > 1 and fee <= remaining, f"{tag}: invalid purchase")
                purchases.append(day)
                receipt = tape[day + 10]
                visible.append(receipt)
            history = "".join(visible[-5:])
            contract_id, action = ask(2*i, i, "contract", block, history, day)
            prob, draw = rate(band, path, switch, day), draws[day - 1]
            observed = ("P" if draw <= prob else "F") if action == "risk" else "-"
            expect(r, tag, quote_id=quote_id, decision=decision, receipt=receipt,
                   spent=budget - remaining + fee, history=history, contract_id=contract_id,
                   prob=prob, draw=draw, action=action, observed=observed)
            accounts(r, tag, prob, draw, action, fee)
            if observed != "-":
                visible.append(observed)
            past.append((action, observed))
    require(len(streams) == 528 and all(len(v[0]) == 20 for v in streams.values()), "missing stream")
    # All further questions are hypothetical and settle no trades.
    for slot, args in enumerate(probes(), 21121):
        ask(slot, "-", *args)
    require(next(responses, None) is None, "unexpected extra response")


def tests(trades, refs, calls):
    """Tamper with histories, requests, quotes and settlement while preserving the supplied logs."""
    rejected = 0

    def reject(data=trades, reference=refs, log=calls):
        nonlocal rejected
        try:
            verify(data, reference, log)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted corrupted curiosity record")

    def changed(data, i, **values):
        copy = data.copy()
        copy[i] = dict(copy[i], **values)
        return copy

    reject(trades[:-1])
    reject(trades + trades[:1])
    reject(reference=refs[:-1])
    reject(log=calls[1:])
    reject(log=calls[:-1])
    reject(log=calls + calls[:1])
    for field in refs[0]:
        reject(reference=changed(refs, 0, **{field: "?"}))
    for field in ("trade", "path", "switch", "price", "budget", "remaining", "prior", "quote_id",
                  "decision", "receipt", "spent", "history", "contract_id", "draw", "observed",
                  "action", "fee", "registry", "net", "net_ev", "net_cash", "supplier_paid", "sold"):
        reject(changed(trades, 0, **{field: "?"}))
    for bad in (dict(extra="0"), dict(ms="20000"), dict(input="0"), dict(output="1"),
                dict(scores="nan/0"), dict(scores="1/1"), dict(pick="x"), dict(kind="quote"),
                dict(slot="1"), dict(text_sha256="0" * 64)):
        reject(log=changed(calls, 0, **bad))

    i = next(i for i, row in enumerate(trades) if row["quote_id"] != "-")
    trade = trades[i]
    q = int(trade["quote_id"]) - 1
    reject(log=changed(calls, q, price="0"))
    reject(log=changed(calls, q, remaining="0"))
    reject(log=changed(calls, q, answer="error"))
    reject(log=calls[:q] + calls[q + 1:])
    # Even a correctly hashed request must not include the hidden private draw.
    leaked = trade["prior"][1:] + ("P" if trade["prior"][-1] == "F" else "F")
    h = quote_digest(trade["seller"], trade["receiver"], trade["menu"], trade["mapping"],
                     leaked, trade["day"], trade["price"], trade["remaining"])
    reject(log=changed(calls, q, history=leaked, text_sha256=h))
    # Charges cannot be erased even when the paid information leaves the action unchanged.
    j = next(j for j, r in enumerate(trades) if r["arm"] == "scheduled" and r["day"] == "3")
    r = trades[j]
    reject(changed(trades, j, registry="0", fee="0", net=str(int(r["net"]) + 1),
                   net_ev=str(int(r["net_ev"]) + 100), net_cash=str(int(r["net_cash"]) + 1)))
    reject(changed(trades, j, receipt="-"))
    reject(changed(trades, j, spent="0"))
    reject(log=changed(calls, -1, trade="1"))
    reject(log=changed(calls, -1, index="1"))

    # A failed quote is an attempted call. It cannot reveal a receipt or
    # suppress the contract. Use an existing skip to leave later prompts intact.
    skipped = next((i for i, r in enumerate(trades) if r["decision"] == "skip"), None)
    if skipped is not None:
        q = int(trades[skipped]["quote_id"]) - 1
        log = changed(calls, q, status="late", ms="20000", pick="-", scores="-", answer="error")
        data = changed(trades, skipped, decision="error")
        verify(data, refs, log)
        reject(changed(data, skipped, receipt="P"), log=log)
        reject(data, log=log[:q + 1] + log[q + 2:])
    return rejected
