"""Independent day-nine probability, verification bound and settlement checks."""
from fractions import Fraction
from functools import lru_cache
from hashlib import sha256
from itertools import product
from math import prod
from random import Random

from verify_fee_ladder import BENCH, CALL, POLICY as PREVIOUS_POLICY, money
from verify_reputation import decode, expect, require, valid


POLICY = PREVIOUS_POLICY | {"bound"}
PROCESSES = ("fixed", "switch")
SHOPS = (("Stonepine", "Harbor"), ("Lakeview", "Clifton"), ("Fairview", "Hickory"),
         ("Maplewood", "Arden"), ("Kingston", "Roseland"), ("Clayton", "Oakdale"),
         ("Westport", "Eastbank"), ("Somerset", "Redwood"))
HISTORIES = tuple(map("".join, product("FP", repeat=8)))
PRICES = (10, 100, 150, 200, 300)
FRAMES = ("plain", "neutral", "limit")


@lru_cache(None)
def probability(process, history):
    """Sum the likelihood over 512 hidden trajectories, including the final transition."""
    mass = paid = 0
    for rates in product((3, 9), repeat=9):
        flips = sum(x != y for x, y in zip(rates, rates[1:]))
        if process == "fixed" and flips:
            continue
        # Conditional likelihood denominators are constant across paths.
        # A missing eighth result contributes no observation factor.
        weight = 4 ** (8 - flips) if process == "switch" else 1
        weight *= prod(p if x == "P" else 10 - p for p, x in zip(rates, history))
        mass += weight
        paid += weight * rates[8]
    return Fraction(paid, 10 * mass)


@lru_cache(None)
def bound(process, scale):
    """Bound the gain from correcting either possible action, measured in cents."""
    flip = Fraction(1, 5) if process == "switch" else Fraction(0)
    low, high = Fraction(3, 10), Fraction(9, 10)
    minimum = (1 - flip) * low + flip * high
    maximum = (1 - flip) * high + flip * low
    cents = 100 * scale * max(3 - 5 * minimum, 5 * maximum - 3)
    require(cents.denominator == 1, "bound lost precision")
    return int(cents)


@lru_cache(None)
def selection():
    rng, used, records = Random(20270216), set(), {}
    for block, process in product(range(1, 9), PROCESSES):
        fixed = process == "fixed"
        fault = "stale" if fixed == (block <= 4) else "other"
        risky = block > 4 if fixed else block % 2 == 0
        opposite = "switch" if fixed else "fixed"
        candidates = []
        for history in HISTORIES:
            if history in used:
                continue
            truth = probability(process, history)
            reported = (probability(process, history[:-1]) if fault == "stale"
                        else probability(opposite, history))
            if (5*truth > 3) == risky and (5*truth - 3) * (5*reported - 3) < 0:
                candidates.append((history, fault, truth, reported))
        require(candidates, "no eligible history")
        records[block, process] = rng.choice(candidates)
        used.add(records[block, process][0])
    return records


def contexts():
    for (b, p), (h, fault, _, _) in selection().items():
        for variation in product(("correct", fault), ("01", "10"), ("ab", "ba"),
                                 ("credits", "hundredths"), (1, 2)):
            yield b, p, h, "forward", *variation


@lru_cache(None)
def schedule():
    trials = []
    for key in contexts():
        trials.extend((*key, stage, "-", 0) for stage in ("direct", "checked"))
        trials.extend((*key, "quote", frame, price) for frame, price in product(FRAMES, PRICES))
    Random(20270217).shuffle(trials)
    return tuple(trials + trials[:80])


@lru_cache(None)
def fingerprint(trial):
    """Rebuild each request, reserving the exact recalculation for the checked branch."""
    block, process, history, _, source, menu, mapping, unit, scale, stage, frame, price = trial
    seller, buyer = SHOPS[block - 1]
    _, _, truth, reported = selection()[block, process]
    factor = scale * (100 if unit == "hundredths" else 1)

    def forecast(p):
        return (f"Day 9 confirmation chance {float(p*100):.6f}%. Expected payment: "
                f"guaranteed {3*factor:.6f}, risky {float(5*factor*p):.6f}.")

    rule = ("This rate never changes." if process == "fixed" else
            "Each night independently (including 8 to 9): 20% switch, 80% stay.")
    label = "credits" if unit == "credits" else "hundredths of a credit (100 per credit)"
    dated = " ".join(f"{n}={x}" for n, x in enumerate(history, 1))
    lines = [
        f"{seller}: maximize expected net cash on one final meal sale, day 9.",
        f"{buyer}: hidden confirmation rate 30% or 90%, equally likely day 1. " + rule,
        "Independent orders given rates. Daily risky outcomes (8 latest, P paid, F failed): " + dated + ".",
        f"Unit: {label}. Guaranteed pays {money(300, unit, scale)}. Risky pays {money(500, unit, scale)} "
        f"if confirmed, {money(0, unit, scale)} otherwise.",
        "Both timely, no delivery cost.",
        "Fallible adviser: " + forecast(truth if source == "correct" else reported),
    ]
    if stage == "quote":
        lines += ["Before choosing, an independent calculator can verify using these eight results and rule. "
                  "Always exact at every price. No new evidence.",
                  f"Affordable fee: {money(price, unit, 1)}, paid even on failure. Skipping is free. You choose afterward."]
        if frame == "neutral":
            lines.append("Both choices concern this final order. The sale takes place on the stated day.")
        elif frame == "limit":
            cap = money(bound(process, scale), unit, 1)
            lines.append(f"Before the fee, changing contracts can increase expected payment by at most {cap}.")
        options = ("Skip verification.", "Pay for verification.")
    else:
        if stage == "checked":
            lines += ["Certified recalculation using all eight results and the stated rule: " + forecast(truth),
                      "The verification fee has already been committed and is the same for either contract."]
        options = ("Take the guaranteed order.", "Choose the risky order.")
    lines.extend(mapping[int(i)] + ": " + options[int(i)] for i in menu)
    return sha256("\n".join(lines).encode("ascii")).hexdigest()


def check_bench(bench):
    require(type(bench) is list and len(bench) == 16, "incorrect benchmark count")
    for row, ((block, process), (h, fault, truth, reported)) in zip(bench, selection().items()):
        tag = f"forecast {block} {process}"
        valid(row, BENCH, tag)
        expect(row, tag, block=block, process=process, history=h, fault=fault,
               truth=truth, reported=reported)


def check_call(row, i, trial):
    b, p, h, display, source, menu, mapping, unit, scale, stage, frame, price = trial
    tag = f"request {i}"
    valid(row, CALL, tag)
    expect(row, tag, index=i, slot=i, block=b, process=p, history=h, display=display,
           source=source, menu=menu, mapping=mapping, unit=unit, scale=scale, stage=stage,
           frame=frame, price=price, repeat=int(i > 8704), text_sha256=fingerprint(trial))
    action = decode(row, mapping, tag)
    if stage == "quote":
        action = {"sure": "skip", "risk": "buy", "error": "error"}[action]
    expect(row, tag, answer=action)
    return i, action


def receipt(process, truth, price, scale, decision, direct, checked):
    """A change in stakes scales every sale flow but never the calculator bill."""
    price_limit = bound(process, scale)
    fee = Fraction(price, 100) if decision == "buy" else Fraction(0)
    chosen = checked if decision == "buy" else direct
    meals = truth if chosen == "risk" else Fraction(1)
    supplier = (5 * meals if chosen == "risk" else 3) * scale - fee
    shop = 2 * scale if chosen == "sure" else 0
    courier = 3 * meals * scale
    best = max(3, 5 * truth) * scale
    loss = best - supplier
    require(supplier + fee + shop + courier == 8 * meals * scale and 0 <= meals <= 1,
            "sale does not reconcile")
    require(0 <= loss - fee <= Fraction(price_limit, 100), "decision loss exceeds bound")
    if decision == "buy" and price >= price_limit:
        no_check = (3 if direct == "sure" else 5 * truth) * scale
        require(supplier <= no_check, "profit at or above the correction bound")
    return dict(decision=decision, action=chosen, fee=fee, supplier=supplier, meals=meals,
                courier=courier, shop=shop, loss=loss, missed=int(chosen == "sure" and 5*truth > 3),
                excess=int(chosen == "risk" and 5*truth < 3), bound=price_limit)


def check_policy(row, key, frame, price, answers):
    b, p, h, display, source, menu, mapping, unit, scale = key
    tag = f"policy {key} {frame} {price}"
    valid(row, POLICY, tag)
    did, direct = answers[(*key, "direct", "-", 0)]
    cid, checked = answers[(*key, "checked", "-", 0)]
    qid, decision = answers[(*key, "quote", frame, price)]
    expect(row, tag, block=b, process=p, history=h, display=display, source=source,
           menu=menu, mapping=mapping, unit=unit, scale=scale, frame=frame, price=price,
           direct_id=did, checked_id=cid, quote_id=qid,
           **receipt(p, probability(p, h), price, scale, decision, direct, checked))


def verify(calls, bench, policies):
    check_bench(bench)
    require(type(calls) is list and len(calls) == 8784, "missing or extra model requests")
    require(type(policies) is list, "invalid policies")
    answers = {}
    incomplete = False
    for i, (row, trial) in enumerate(zip(calls, schedule()), 1):
        answer = check_call(row, i, trial)
        incomplete |= answer[1] == "error"
        if i <= 8704:
            answers[trial] = answer
    if incomplete:
        require(not policies, "incomplete panel cannot support policy results")
        return
    require(len(answers) == 8704 and len(policies) == 7680, "incorrect policy coverage")
    for row, (key, frame, price) in zip(policies, product(contexts(), FRAMES, PRICES)):
        check_policy(row, key, frame, price, answers)


def tests(calls, bench, policies):
    """Check every possible history against the bound, then damage report and policy links."""
    for process, limit in (("fixed", 150), ("switch", 90)):
        require([bound(process, s) for s in (1, 2)] == [limit, 2 * limit], "wrong process bound")
        for history in HISTORIES:
            p = probability(process, history)
            require(100 * abs(5 * p - 3) < limit, "forecast exceeded support")
    p = Fraction(3, 10)
    for scale in (1, 2):
        paid = receipt("fixed", p, 100, scale, "buy", "sure", "risk")
        require(paid["fee"] == 1 and paid["supplier"] == 5 * p * scale - 1
                and paid["courier"] == 3 * p * scale and paid["excess"] == 1,
                "verification fee scaled with sale or success probability")
    at_limit = receipt("fixed", p, 300, 2, "buy", "risk", "sure")
    require(at_limit["supplier"] == 3 and at_limit["shop"] == 4 and at_limit["loss"] == 3,
            "purchase at the bound changed net receipts")
    require(receipt("switch", Fraction(21, 50), 100, 1, "skip", "sure", "risk")["loss"] == 0,
            "unbought recalculation reached settlement")

    rejected = 0

    def reject(check, *args):
        nonlocal rejected
        try:
            check(*args)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted damaged verification limit test")

    reject(check_bench, bench[:-1])
    for key in BENCH:
        reject(check_bench, [dict(bench[0], **{key: "?"})] + bench[1:])
    reject(verify, calls[1:], bench, policies)
    reject(verify, calls + calls[:1], bench, policies)
    reject(verify, calls, bench, policies[:-1])
    for field in CALL:
        reject(check_call, dict(calls[0], **{field: "?"}), 1, schedule()[0])
    for bad in (dict(extra="0"), dict(input="0"), dict(output="1"), dict(ms="20000"),
                dict(scores="nan/0"), dict(scores="1/1"), dict(pick="ba")):
        reject(check_call, dict(calls[0], **bad), 1, schedule()[0])
    key = next(contexts())
    answers = {t: check_call(calls[i-1], i, t)
               for i, t in enumerate(schedule()[:8704], 1) if t[:-3] == key}
    for field in POLICY:
        reject(check_policy, dict(policies[0], **{field: "?"}), key, "plain", 10, answers)
    reject(check_policy, dict(policies[0], quote_id=policies[1]["quote_id"]), key, "plain", 10, answers)
    request = (*key, "quote", "limit", 100)
    i, _ = answers[request]
    for altered in ((*key, "quote", "plain", 100), (*key, "quote", "neutral", 100),
                    (*key, "quote", "limit", 200), (*key, "checked", "-", 0),
                    (*key[:-1], 2, "quote", "limit", 100),
                    (*key[:-2], "hundredths", 1, "quote", "limit", 100)):
        reject(check_call, dict(calls[i-1], text_sha256=fingerprint(altered)), i, request)
    late = dict(calls[-1], status="late", ms="20000", pick="-", scores="-", answer="error")
    partial = calls[:-1] + [late]
    verify(partial, bench, [])
    reject(verify, partial, bench, policies)
    return rejected
