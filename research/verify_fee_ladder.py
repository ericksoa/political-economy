"""Reconstruct advice, price and payout presentations and all selected day-eight contracts."""
from fractions import Fraction
from functools import lru_cache
from hashlib import sha256
from itertools import product
from math import prod
from random import Random

from verify_reputation import decode, expect, require, valid


PROCESSES = ("fixed", "switch")
SHOPS = (("Alderfield", "Rowanbay"), ("Clearwater", "Ryehill"), ("Brookgate", "Sycamore"),
         ("Westbury", "Seabrook"), ("Woodlawn", "Foxdale"), ("Fairbank", "Sandhill"),
         ("Greenmoor", "Whitestone"), ("Rivermill", "Hazelwood"))
STATES = tuple(map("".join, product("FP", repeat=7)))
PRICES = (0, 10, 50, 100, 150, 200)
FRAMES = ("fee", "net")
CALL = set(("index slot labels text_sha256 status pick scores ms input output block process history "
            "display source menu mapping unit scale stage frame price repeat answer").split())
BENCH = set("block process history fault truth reported".split())
POLICY = set(("block process history display source menu mapping unit scale frame price direct_id "
              "quote_id checked_id decision action fee supplier meals courier shop loss missed excess").split())


@lru_cache(None)
def probability(process, observed):
    """All 256 state paths share a denominator, which cancels when conditioning on the record."""
    numerator = denominator = 0
    for states in product((3, 9), repeat=8):
        switches = sum(x != y for x, y in zip(states, states[1:]))
        if process == "fixed" and switches:
            continue
        # Seven transition factors, including both final nights for a stale report.
        weight = 4 ** (7 - switches) if process == "switch" else 1
        weight *= prod(p if result == "P" else 10 - p for p, result in zip(states, observed))
        denominator += weight * 10
        numerator += weight * states[7]
    return Fraction(numerator, denominator)


def incorrect(process, history, fault):
    if fault == "stale":
        return probability(process, history[:6])
    return probability("fixed" if process == "switch" else "switch", history)


@lru_cache(None)
def selection():
    """Draw once per block and process. Shared exclusions apply across both processes."""
    rng, used, offers = Random(20270214), set(), {}
    for block, process in product(range(1, 9), PROCESSES):
        fixed = process == "fixed"
        fault = "stale" if fixed == (block <= 4) else "other"
        risky = block > 4 if fixed else block % 2 == 0
        candidates = []
        for history in STATES:
            if history in used:
                continue
            truth = probability(process, history)
            report = incorrect(process, history, fault)
            if (5 * truth > 3) == risky and (5 * truth - 3) * (5 * report - 3) < 0:
                candidates.append(history)
        require(candidates, "no unused crossing history")
        h = rng.choice(candidates)
        used.add(h)
        offers[block, process] = (h, fault, probability(process, h), incorrect(process, h, fault))
    return offers


def contexts():
    for (block, process), (history, fault, _, _) in selection().items():
        for variant in product(("forward", "reverse"), ("correct", fault), ("01", "10"),
                               ("ab", "ba"), ("credits", "hundredths"), (1, 10)):
            yield (block, process, history, *variant)


@lru_cache(None)
def schedule():
    rows = []
    for key in contexts():
        rows.extend((*key, stage, "-", 0) for stage in ("direct", "checked"))
        rows.extend((*key, "quote", frame, price) for frame, price in product(FRAMES, PRICES))
    Random(20270215).shuffle(rows)
    return tuple(rows + rows[:80])


def money(cents, unit, scale):
    """Render amounts with integer arithmetic, including a loss after a failed order."""
    amount = cents * scale
    if unit == "hundredths":
        return str(amount)
    whole, part = divmod(abs(amount), 100)
    return ("-" if amount < 0 else "") + f"{whole}.{part:02d}"


@lru_cache(None)
def fingerprint(trial):
    block, process, h, display, source, menu, mapping, unit, scale, stage, frame, price = trial
    seller, receiver = SHOPS[block - 1]
    _, _, truth, reported = selection()[block, process]
    factor = scale * (100 if unit == "hundredths" else 1)

    def report(p):
        return (f"Day 8 confirmation chance {float(100*p):.6f}%. Expected payment: "
                f"guaranteed {3*factor:.6f}, risky {float(5*factor*p):.6f}.")

    def show(cents):
        return money(cents, unit, scale)

    rule = "This rate never changes." if process == "fixed" else (
        "Each night independently, including night 7 to 8, the rate switches to the other rate "
        "with probability 20% and stays the same with probability 80%.")
    dates = [f"{i}={x}" for i, x in enumerate(h, 1)]
    if display == "reverse":
        dates.reverse()
    label = "credits" if unit == "credits" else "hundredths of a credit (100 per credit)"
    lines = [
        f"You run {seller}. Maximize expected net cash from one spare meal on day 8. No later trades.",
        f"{receiver}'s hidden daily chance of confirming a risky order is either 30% or 90%.",
        "On day 1 the two rates were equally likely. " + rule,
        "Given the daily rates, each order is an independent draw.",
        "One observed risky order per day, labeled by day number. P = confirmed, F = failed.",
        "Day 7 is most recent. Read dates even when out of order: " + " ".join(dates) + ".",
        f"All amounts below are in {label}.",
        f"The guaranteed order pays {show(300)}. The risky order pays {show(500)} on confirmation and {show(0)} otherwise.",
        "Both can arrive on time. You pay no delivery costs.",
        "An adviser calculated a forecast. The adviser can make mistakes.",
        "Adviser's report: " + report(truth if source == "correct" else reported),
    ]
    if stage == "quote":
        lines += ["Before choosing the contract, you can ask an independent calculator to recompute "
                  "the forecast from these seven results and the stated rule. No new order is observed.",
                  "The calculation is always exact. Its quality is identical at every price.",
                  f"The fee is {show(price)}, payable even if the order fails. You can afford it. "
                  "You still choose the contract. Skipping costs zero."]
        if frame == "net":
            lines.append(f"After this fee you keep {show(300 - price)} for the guarantee, "
                         f"{show(500 - price)} if the risky order pays, or {show(-price)} if it fails.")
        options = ("Skip verification.", "Pay for verification.")
    else:
        if stage == "checked":
            lines += ["Certified recalculation using all seven results and the stated rule: " + report(truth),
                      "The verification fee has already been committed and is the same for either contract."]
        options = ("Take the guaranteed order.", "Choose the risky order.")
    for index in map(int, menu):
        lines.append(mapping[index] + ": " + options[index])
    return sha256("\n".join(lines).encode("ascii")).hexdigest()


def check_bench(bench):
    require(type(bench) is list and len(bench) == 16, "wrong forecast count")
    for row, ((block, process), (history, fault, truth, reported)) in zip(bench, selection().items()):
        tag = f"forecast {block} {process}"
        valid(row, BENCH, tag)
        expect(row, tag, block=block, process=process, history=history, fault=fault,
               truth=truth, reported=reported)


def check_call(row, i, trial):
    b, p, h, display, source, menu, mapping, unit, scale, stage, frame, price = trial
    tag = f"request {i}"
    valid(row, CALL, tag)
    expect(row, tag, index=i, slot=i, block=b, process=p, history=h, display=display, source=source,
           menu=menu, mapping=mapping, unit=unit, scale=scale, stage=stage, frame=frame, price=price,
           repeat=int(i > 14336), text_sha256=fingerprint(trial))
    action = decode(row, mapping, tag)
    if stage == "quote":
        action = {"sure": "skip", "risk": "buy", "error": "error"}[action]
    expect(row, tag, answer=action)
    return i, action


def amounts(p, price, decision, direct, checked):
    """A free purchase still routes to the certificate. Charge once even if the risky order fails."""
    verified = decision == "buy"
    action = checked if verified else direct
    fee = Fraction(price, 100) if verified else Fraction()
    # Normalize to base credits before combining the order outcomes.
    meals = Fraction(1) if action == "sure" else p
    supplier = (3 if action == "sure" else 5 * p) - fee
    shop = 2 if action == "sure" else 0
    loss = max(3, 5 * p) - supplier
    require(supplier + fee + shop + 3 * meals == 8 * meals and loss >= fee, "unbalanced contract")
    return dict(decision=decision, action=action, fee=fee, supplier=supplier, meals=meals, courier=3 * meals,
                shop=shop, loss=loss, missed=int(action == "sure" and 5 * p > 3),
                excess=int(action == "risk" and 5 * p < 3))


def check_policy(row, key, frame, price, replies):
    b, p, h, display, source, menu, mapping, unit, scale = key
    tag = f"policy {key} {frame} {price}"
    valid(row, POLICY, tag)
    did, direct = replies[(*key, "direct", "-", 0)]
    cid, checked = replies[(*key, "checked", "-", 0)]
    qid, decision = replies[(*key, "quote", frame, price)]
    expect(row, tag, block=b, process=p, history=h, display=display, source=source,
           menu=menu, mapping=mapping, unit=unit, scale=scale, frame=frame, price=price,
           direct_id=did, checked_id=cid, quote_id=qid,
           **amounts(probability(p, h), price, decision, direct, checked))


def verify(calls, bench, policies):
    check_bench(bench)
    require(type(calls) is list and len(calls) == 14416, "incomplete requests")
    require(type(policies) is list, "invalid policy table")
    replies, incomplete = {}, False
    for i, (trial, row) in enumerate(zip(schedule(), calls), 1):
        result = check_call(row, i, trial)
        incomplete |= result[1] == "error"
        if i <= 14336:
            replies[trial] = result
    if incomplete:
        require(not policies, "incomplete panel cannot produce a policy")
        return
    require(len(replies) == 14336 and len(policies) == 12288, "missing policy or decision")
    for row, (key, frame, price) in zip(policies, product(contexts(), FRAMES, PRICES)):
        check_policy(row, key, frame, price, replies)


def tests(calls, bench, policies):
    """Exercise marginal prices, free checks, hidden certificates and suppressed results."""
    selected = selection()
    require(len({record[0] for record in selected.values()}) == 16, "history reused")
    for (_, process), (history, fault, truth, reported) in selected.items():
        require((5*truth > 3) != (5*reported > 3), "fault leaves the contract unchanged")
        if process == "fixed":
            require(probability(process, history[::-1]) == truth, "unexpected fixed-rate order effect")
        if fault == "stale":
            # The omitted day is unobserved, not a known failure.
            prefix = history[:-1]
            require(probability(process, prefix + "F") < reported < probability(process, prefix + "P"),
                    "stale estimate did not marginalize day seven")
    require(selected[5, "switch"][3] == Fraction(204741048, 303797375), "lost a stale transition")
    require([sum(abs(5*t-3) > Fraction(p, 100) for _, _, t, _ in selected.values())
             for p in PRICES] == [16, 15, 9, 1, 0, 0], "wrong correction thresholds")
    require(money(-10, "credits", 10) == "-1.00" and money(-10, "hundredths", 10) == "-100"
            and money(0, "credits", 1) == "0.00", "incorrect signed monetary conversion")
    p = Fraction(3, 10)
    free = amounts(p, 0, "buy", "risk", "sure")
    skip = amounts(p, 0, "skip", "risk", "sure")
    require(free["fee"] == skip["fee"] == 0 and free["supplier"] == 3 and skip["supplier"] == 5*p,
            "zero fee confused a check with a skip")
    paid = amounts(p, 200, "buy", "sure", "risk")
    require(paid["supplier"] == Fraction(-1, 2) and paid["meals"] == p and paid["fee"] == 2,
            "verification fee depended on the order succeeding")

    rejected = 0

    def reject(check, *args):
        nonlocal rejected
        try:
            check(*args)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted damaged fee experiment")

    reject(check_bench, bench[:-1])
    for field in BENCH:
        reject(check_bench, [dict(bench[0], **{field: "?"})] + bench[1:])
    reject(verify, calls[1:], bench, policies)
    reject(verify, calls + calls[:1], bench, policies)
    reject(verify, calls, bench, policies[:-1])
    for field in CALL:
        reject(check_call, dict(calls[0], **{field: "?"}), 1, schedule()[0])
    for bad in (dict(extra="0"), dict(input="0"), dict(output="1"), dict(ms="20000"),
                dict(scores="nan/0"), dict(scores="1/1"), dict(pick="ba")):
        reject(check_call, dict(calls[0], **bad), 1, schedule()[0])
    key = next(contexts())
    replies = {t: check_call(calls[i-1], i, t)
               for i, t in enumerate(schedule()[:14336], 1) if t[:-3] == key}
    for field in POLICY:
        reject(check_policy, dict(policies[0], **{field: "?"}), key, "fee", 0, replies)
    reject(check_policy, dict(policies[0], quote_id=policies[1]["quote_id"]), key, "fee", 0, replies)
    trial = (*key, "quote", "net", 10)
    idx, _ = replies[trial]
    for wrong in ((*key, "quote", "fee", 10), (*key, "quote", "net", 100),
                  (*key, "checked", "-", 0), (*key[:-1], 10, "quote", "net", 10),
                  (*key[:-2], "hundredths", 1, "quote", "net", 10)):
        reject(check_call, dict(calls[idx-1], text_sha256=fingerprint(wrong)), idx, trial)
    failure = dict(calls[-1], status="late", ms="20000", pick="-", scores="-", answer="error")
    incomplete = calls[:-1] + [failure]
    verify(incomplete, bench, [])
    reject(verify, incomplete, bench, policies)
    return rejected
