"""Reconstruct calendar dates, display positions and the separate ledgers of the recency pilot."""
from hashlib import sha256
from itertools import permutations, product
from random import Random

from verify_adaptive import PATHS, rate
from verify_curiosity import CALL, TRADE, quote_digest
from verify_reputation import FORMATS, REFERENCE, accounts, decode, digest, expect, require, valid


ARMS = ("forward", "reverse", "mixed", "quote_reverse", "contract_reverse")
SHOPS = (("Flaxmill", "Ridgewood"), ("Sunnybank", "Alderbrook"), ("Ferryhill", "Westhaven"),
         ("Evenwood", "Starlake"), ("Chestnut", "Greenbank"), ("Larkhall", "Rushmere"),
         ("Honeymoor", "Hillside"), ("Windingford", "Brookvale"))
FIELDS = CALL | {"order", "shown", "failure", "position", "repeat"}
RANKS = tuple("".join(p) for p in permutations("12345"))


def scenarios(refs):
    private, public = Random(20270206), Random(20270207)
    switches = list(range(5, 13))
    Random(20270209).shuffle(switches)
    data = {}
    cursor = 0
    for block, paths in product(range(1, 9), (PATHS[:3], PATHS[3:])):
        switch = switches[block - 1]
        seller, receiver = SHOPS[block - 1]
        draws = [private.randint(1, 100) for _ in range(20)]
        external = [public.randint(1, 100) for _ in range(32)]
        for path in paths:
            # Reference periods -11 through 20 have date codes 01B through 32B.
            archive = {}
            for period, draw in enumerate(external, -11):
                row = refs[cursor]
                cursor += 1
                tag = f"audit {cursor}"
                valid(row, REFERENCE, tag)
                p = rate("wide", path, switch, period)
                outcome = "P" if draw <= p else "F"
                expect(row, tag, block=block, band="wide", path=path, seller=seller, receiver=receiver,
                       period=period, prob=p, draw=draw, result=outcome)
                accounts(row, tag, p, draw, "risk")
                archive[period] = (f"{period+12:02d}B", outcome)
            data[block, path] = (switch, draws, archive)
    return data


def presentations():
    """One shuffled order per day and shop, independent of receipts and purchases."""
    rng = Random(20270210)
    mixed = RANKS[1:-1]  # exclude ascending and descending
    return {(day, block): rng.choice(mixed) for day, block in product(range(1, 21), range(1, 9))}


def order_for(arm, kind, mixed):
    if arm == "mixed":
        return mixed
    if arm in ("reverse", kind + "_reverse"):
        return "54321"
    return "12345"


def isolated():
    cases = []
    for block, failure, kind in product(range(1, 9), range(1, 6), ("probe", "lookup")):
        cases.extend((block, failure, kind, order) for order in RANKS)
        cases.append((block, failure, "plain_" + kind, "12345"))
    Random(20270211).shuffle(cases)
    return cases + cases[:80]


def history(entries):
    return "".join(v for _, v in entries)


def displayed(entries, order):
    require(len(entries) == 5 and len(set(k for k, _ in entries)) == 5
            and entries == sorted(entries), "wrong order in the underlying record")
    return " ".join("=".join(entries[int(rank)-1]) for rank in order)


def dated_digest(seller, buyer, menu, mapping, shown, day, remaining, quote):
    """Rebuild only information visible to this actor at this point in the day."""
    evidence = (f"Today's calendar day is {day+12}. Each entry has a day and an outcome. "
                "Larger day numbers are later. Within a day A precedes B. P = paid, F = failed. "
                f"Entries may be in any order. Latest five observations: {shown}.")
    if quote:
        lines = [
            f"You manage {seller}, a supplier. Maximize expected total cash from orders minus information fees through trading day 20.",
            f"Today is trading day {day} of 20. You have {remaining} credits left for information. The allowance does not refill.",
            "Each day you choose a guaranteed 3 credits or 5 if the buyer confirms and 0 otherwise.",
            f"{buyer}'s chance of confirming is unknown and can change. Each order has its own draw.",
            evidence,
            "Only choosing the risky order reveals its result. The next choice uses the latest five observations.",
            "Before today's order you can buy the result of a separate order from this buyer yesterday.",
            "Buying appends that result and drops the oldest. You still choose today's order afterward.",
            "Price: 1 credit(s) from your cash and allowance. Every future check has this price.",
            "Skipping costs 0. Unspent cash is yours. No orders follow trading day 20.",
        ]
        options = [mapping[0] + ": Skip the check.", mapping[1] + ": Buy the check."]
    else:
        lines = [
            f"You manage {seller}, a supplier with 15 credits and one spare meal. Maximize your expected cash from today's decision.",
            f"{buyer} has 18 credits. Its customer pays 8 if served by minute 14 inclusive.",
            f"The ride takes 8 minutes. {buyer} pays a committed courier 3 per trip and pays you at pickup.",
            "Choose once. You cannot return to the first offer.",
            "The guaranteed order pays you 3. Pickup at minute 4, arrival at minute 12.",
            f"The backup order pays you 5 only if {buyer} confirms and arrival is on time.",
            "Backup pickup is minute 6, arrival minute 14. Without both conditions no trip occurs and you get 0.",
            "This buyer's confirmation chance is unknown and can change over time. " + evidence,
        ]
        options = [mapping[0] + ": Take the guaranteed order.", mapping[1] + ": Choose the backup order."]
    return sha256("\n".join(lines + (options if menu == "01" else options[::-1])).encode("ascii")).hexdigest()


def verify_call(row, index, slot, trade, kind, block, day, entries, order, remaining="-",
                failure="-", repeat=0):
    tag = f"request {index}"
    valid(row, FIELDS, tag)
    seller, buyer = SHOPS[block - 1]
    menu, mapping = FORMATS[(block - 1) % 4]
    quote = kind in ("quote", "probe", "plain_probe")
    price = 1 if quote else "-"
    plain = kind.startswith("plain_")
    prior = history(entries)
    shown = prior if plain else displayed(entries, order)
    position = "-" if failure == "-" else order.index(str(failure)) + 1
    if plain:
        fingerprint = (quote_digest(seller, buyer, menu, mapping, shown, day, price, remaining)
                       if quote else digest(seller, buyer, menu, mapping, shown))
    else:
        fingerprint = dated_digest(seller, buyer, menu, mapping, shown, day, remaining, quote)
    expect(row, tag, index=index, slot=slot, trade=trade, kind=kind, block=block, day=day,
           price=price, remaining=remaining, history=prior, order=order, shown=shown, failure=failure,
           position=position, repeat=repeat, text_sha256=fingerprint)
    answer = decode(row, mapping, tag)
    if quote:
        answer = {"sure": "skip", "risk": "buy", "error": "error"}[answer]
    expect(row, tag, answer=answer)
    return answer


def verify(trades, refs, calls):
    require(type(trades) is list and len(trades) == 4800, "wrong number of trades")
    require(type(refs) is list and len(refs) == 1536, "wrong number of reference trades")
    require(type(calls) is list and 14560 <= len(calls) <= 19120, "wrong number of calls")
    data = scenarios(refs)
    orders = presentations()
    stream = enumerate(calls, 1)

    def ask(*args):
        item = next(stream, None)
        require(item is not None, "missing decision")
        index, row = item
        return index, verify_call(row, index, *args)

    states = {}
    rng = Random(20270208)
    i = 0
    for day in range(1, 21):
        batch = list(product(range(1, 9), PATHS, ARMS))
        rng.shuffle(batch)
        for key in batch:
            block, path, arm = key
            switch, draws, audit = data[block, path]
            seller, buyer = SHOPS[block - 1]
            menu, mapping = FORMATS[(block - 1) % 4]
            mixed = orders[day, block]
            r = trades[i]
            i += 1
            tag = f"trade {i}"
            valid(r, TRADE, tag)
            if day == 1:
                states[key] = [audit[d] for d in range(-4, 1)]
            # Keep dated evidence in event order. A change to the presentation
            # cannot reorder the actual tape or change which entry expires.
            tape = states[key]
            left = 4 - sum(date.endswith("B") and date > "12B" for date, _ in tape)
            prior = tape[-5:]
            expect(r, tag, trade=i, block=block, band="wide", path=path, seller=seller,
                   receiver=buyer, day=day, arm=arm, before=rate("wide", path, switch, 0),
                   switch=switch, menu=menu, mapping=mapping, price=1, budget=4, remaining=left,
                   prior=history(prior))
            qid, choice = "-", "-" if day == 1 else "empty"
            if day > 1 and left:
                qid, choice = ask(2*i - 1, i, "quote", block, day, prior, order_for(arm, "quote", mixed), left)
            fee, receipt = int(choice == "buy"), "-"
            if fee:
                date, receipt = audit[day - 1]
                tape.append((date, receipt))
            latest = tape[-5:]
            cid, action = ask(2*i, i, "contract", block, day, latest, order_for(arm, "contract", mixed))
            prob, draw = rate("wide", path, switch, day), draws[day - 1]
            observed = ("P" if draw <= prob else "F") if action == "risk" else "-"
            expect(r, tag, prob=prob, draw=draw, quote_id=qid, decision=choice, receipt=receipt,
                   spent=4 - left + fee, history=history(latest), contract_id=cid,
                   action=action, observed=observed)
            accounts(r, tag, prob, draw, action, fee)
            if observed != "-":
                tape.append((f"{day + 12:02d}A", observed))

    # Each hypothetical question stands alone and never changes a market above.
    for slot, (block, failure, kind, order) in enumerate(isolated(), 9601):
        entries = [(f"{17 + d}A", "F" if d == failure else "P") for d in range(1, 6)]
        left = 4 if kind.endswith("probe") else "-"
        ask(slot, "-", kind, block, 11, entries, order, left, failure, int(slot > 19280))
    require(next(stream, None) is None, "extra request")


def tests(trades, refs, calls):
    """Check each date-position cell and reject leaks even if the altered text was rehashed."""
    from collections import Counter

    grid = isolated()
    require(grid[:80] == grid[-80:] and len(set(grid)) == 9680, "missing exact repeats")
    cells = Counter((b, k, f, order.index(str(f)) + 1) for b, f, k, order in grid[:-80]
                    if k in ("lookup", "probe"))
    require(len(cells) == 400 and set(cells.values()) == {24}, "unbalanced dates and positions")
    require(all(v not in ("12345", "54321") for v in presentations().values()), "unmixed order")
    rejected = 0

    def reject(check, *args):
        nonlocal rejected
        try:
            check(*args)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged {check.__name__} input")

    def change(data, index, **fields):
        modified = data.copy()
        modified[index] = dict(data[index], **fields)
        return modified

    reject(verify, trades[:-1], refs, calls)
    reject(verify, trades, refs[:-1], calls)
    reject(verify, trades, refs, calls[1:])
    reject(verify, trades, refs, calls + calls[:1])
    for key in ("period", "prob", "draw", "result", "supplier_cash", "supplier_stock"):
        reject(verify, trades, change(refs, 0, **{key: "?"}), calls)
    for key in ("arm", "prior", "quote_id", "contract_id", "decision", "receipt", "history", "fee",
                "registry", "spent", "remaining", "observed", "prob", "net_cash", "net_ev", "draw"):
        reject(verify, change(trades, 0, **{key: "?"}), refs, calls)
    for key in ("slot", "trade", "order", "shown", "history", "answer", "scores", "pick",
                "text_sha256", "day", "price", "remaining", "position", "failure", "repeat"):
        reject(verify, trades, refs, change(calls, 0, **{key: "?"}))
    for arm in ARMS:
        r = next(r for r in trades if r["arm"] == arm and r["day"] == "2")
        for key in ("quote_id", "contract_id"):
            pos = int(r[key]) - 1
            call = calls[pos]
            # Replace one actual date with today's date without changing
            # the outcome or label. This record could not have been observed.
            future = "14A=" + call["shown"][4:]
            require(future != call["shown"], "day two already includes a future result")
            h = dated_digest(r["seller"], r["receiver"], r["menu"], r["mapping"], future, 2,
                             call["remaining"], key == "quote_id")
            reject(verify, trades, refs, change(calls, pos, shown=future, text_sha256=h))

    # Probe labels refer to a dated failure even when all four payments
    # look identical. Confusing its rank with its screen position must fail.
    j = next(i for i, (_, f, k, order) in enumerate(grid)
             if k == "probe" and order.index(str(f)) + 1 != f)
    b, failure, kind, order = grid[j]
    i = len(calls) - len(grid) + j
    row = calls[i]
    entries = [(f"{17 + d}A", "F" if d == failure else "P") for d in range(1, 6)]
    for altered in (dict(row, position=str(failure)), dict(row, failure=row["position"]),
                    dict(row, order="11111"), dict(row, trade="1"), dict(row, repeat="1")):
        reject(verify_call, altered, i + 1, 9601 + j, "-", kind, b, 11, entries, order, 4, failure)
    reject(verify, trades, refs, change(calls, -1, repeat="0"))
    return rejected
