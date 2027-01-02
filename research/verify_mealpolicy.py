"""Independent probability, call and treasury replay for a sequence of meal orders."""
from fractions import Fraction
from functools import lru_cache
from hashlib import sha256
from itertools import product
from random import Random

from verify_reputation import decode, expect, require, valid


PROCESSES = ("fixed", "switch")
MARKETS = range(1, 17)
SLOTS = range(1, 33)
UNITS = ("credits", "hundredths")
ARMS = ("none", "check", "bonus")
STAGES = ("quote", "direct", "checked")
ORDER = set("market order process history source menu mapping truth reported draw".split())
CALL = set(("index slot labels text_sha256 status pick scores ms input output "
            "market order unit arm stage repeat answer").split())
EXPECTED = ("active", "checks", "meals", "spent", "close", "supplier", "courier", "shop", "family")
LEDGER = set(("market order unit arm open reserve active quote_id contract_id decision action "
              "delivered spent released close fee supplier courier shop family").split())
LEDGER.update("ex_" + k for k in EXPECTED)


@lru_cache(None)
def probability(process, seen):
    """Integer joint likelihoods, including the last transition before the order."""
    low = high = 1
    for event in seen:
        low *= 3 if event == "P" else 7
        high *= 9 if event == "P" else 1
        if process == "switch":
            low, high = 4*low + high, low + 4*high
    return Fraction(3*low + 9*high, 10*(low + high))


@lru_cache(None)
def design():
    """Recover the paired order queue, forecasts, labels and common uniform draws."""
    pools = {pair: [] for pair in product((False, True), repeat=2)}
    for bits in product("FP", repeat=12):
        history = "".join(bits)
        pools[tuple(5 * probability(p, history) > 3 for p in PROCESSES)].append(history)
    rng = Random(20270218)
    for pool in pools.values():
        rng.shuffle(pool)
    cases = {}
    for market in MARKETS:
        queue = [(pool.pop(), process, source) for pool in pools.values()
                 for process in PROCESSES for source in ("correct", "other") for _ in range(2)]
        rng.shuffle(queue)
        styles = [("01", "ab"), ("01", "ba"), ("10", "ab"), ("10", "ba")] * 8
        rng.shuffle(styles)
        for n, (history, process, source) in enumerate(queue, 1):
            other = "fixed" if process == "switch" else "switch"
            menu, mapping = styles[n - 1]
            cases[market, n] = dict(market=market, order=n, history=history, process=process,
                                    menu=menu, mapping=mapping, source=source,
                                    truth=probability(process, history), draw=rng.randrange(1000000),
                                    reported=probability(process if source == "correct" else other, history))
    require(len({o["history"] for o in cases.values()}) == 512, "reused order history")
    return cases


def check_orders(orders):
    require(type(orders) is list and len(orders) == 512, "wrong order count")
    for i, (row, case) in enumerate(zip(orders, design().values()), 1):
        tag = f"order {i}"
        valid(row, ORDER, tag)
        expect(row, tag, **case)


@lru_cache(None)
def schedule():
    items = list(product(MARKETS, SLOTS, UNITS, ARMS, STAGES))
    Random(20270219).shuffle(items)
    return tuple(items + items[:80])


@lru_cache(None)
def fingerprint(trial):
    """Reconstruct the visible question. No draw, source label or future cash is disclosed."""
    market, number, unit, arm, stage = trial
    order = design()[market, number]
    rate = ("Fixed." if order["process"] == "fixed"
            else "20% chance to switch each night, including tonight.")
    scale = 100 if unit == "hundredths" else 1
    display = "hundredths of one credit" if scale == 100 else "credits"
    extra = scale if arm == "bonus" else 0
    sure, risk = 3 * scale + extra, 5 * scale + extra
    policy = {"check": "City pays the full verification fee if used.", "none": "No subsidy.",
              "bonus": f"City adds {scale} only on delivery, already included below."}[arm]

    def report(p):
        return (f"confirmation {float(100*p):.6f}%, expected receipts {sure} guaranteed "
                f"vs {float(risk*p):.6f} risky.")

    lines = [
        f"Shop {market}, order {number}. Maximize expected net cash on one meal tomorrow.",
        f"Buyer confirmation rate starts equally likely 30% or 90%. {rate}",
        "Independent given rates. Past 12 results oldest first (P paid, F failed): " + order["history"] + ".",
        f"Amounts in {display}. {policy}",
        f"Guaranteed delivers for {sure}. Risky delivers for {risk} if confirmed, else no delivery or pay.",
        "Fallible report: " + report(order["reported"]),
    ]
    if stage == "quote":
        fee = 0 if arm == "check" else scale
        lines += ["An exact check uses those results and the stated rule. No new evidence.",
                  f"Your cost to verify: {fee} even on failure. Skipping is free. Choose contract afterward."]
        choices = ("Skip verification.", "Get verification.")
    else:
        if stage == "checked":
            lines += ["Certified recalculation: " + report(order["truth"]),
                      "Any verification cost is committed for either contract."]
        choices = ("Take the guaranteed order.", "Choose the risky order.")
    options = [label + ": " + text for label, text in zip(order["mapping"], choices)]
    if order["menu"] == "10":
        options.reverse()
    return sha256("\n".join(lines + options).encode("ascii")).hexdigest()


def check_call(row, i, trial):
    market, n, unit, arm, stage = trial
    tag = f"call {i}"
    valid(row, CALL, tag)
    expect(row, tag, index=i, slot=i, market=market, order=n, unit=unit, arm=arm, stage=stage,
           text_sha256=fingerprint(trial), repeat=int(i > 9216))
    answer = decode(row, design()[market, n]["mapping"], tag)
    if stage == "quote":
        answer = {"sure": "skip", "risk": "buy", "error": "error"}[answer]
    expect(row, tag, answer=answer)
    return i, answer


def expected_field(row, name, amount, tag):
    """The decimal export rounds to ten places. Retain fractions throughout replay."""
    value = row["ex_" + name]
    require(value == f"{float(amount):.10f}" and abs(Fraction(value) - amount) <= Fraction(1, 10**9),
            f"{tag}: invalid expected {name}")


def verified_choice(answers, market, number, unit, arm):
    quote, decision = answers[market, number, unit, arm, "quote"]
    stage = "checked" if decision == "buy" else "direct"
    contract, action = answers[market, number, unit, arm, stage]
    return quote, contract, decision, action


def settlement(arm, decision, action, meal):
    """The customer pays the shop, which pays the supplier and courier. Add one transfer at most."""
    fee = int(decision == "buy")
    grant = fee if arm == "check" else meal if arm == "bonus" else 0
    seller = (3 if action == "sure" else 5) * meal + grant - fee
    worker = 3 * meal
    retail = 2 * meal if action == "sure" else 0
    family = 8 * meal
    require(family + grant == seller + worker + retail + fee, "unbalanced trade")
    return dict(checks=fee, meals=meal, spent=grant, supplier=seller,
                courier=worker, shop=retail, family=family)


def expectation(market, number, unit, arm, p, answers, used):
    """Keep exact mass by number of authorizations spent, with exhaustion absorbing."""
    following = [Fraction(0)] * 13
    fields = dict.fromkeys(EXPECTED, Fraction(0))
    for spent, mass in enumerate(used):
        if not mass:
            continue
        active = arm != "none" and spent < 12
        mode = arm if active else "none"
        _, _, decision, action = verified_choice(answers, market, number, unit, mode)
        fields["active"] += mass * active
        # Integrate success and failure separately. The realized draw is not an input.
        for delivered, weight in ((1, p), (0, 1-p)) if action == "risk" else ((1, 1),):
            values = settlement(mode, decision, action, delivered)
            after = spent + values["spent"]
            following[after] += mass * weight
            for name, amount in values.items():
                fields[name] += amount * mass * weight
            fields["close"] += (12 - after) * mass * weight
    require(sum(following) == 1 and fields["close"] + fields["spent"] ==
            sum((12 - i) * mass for i, mass in enumerate(used)), "treasury probability drift")
    return following, fields


def check_trade(row, market, n, unit, arm, cash, used, answers):
    tag = f"market {market} {unit} {arm} order {n}"
    valid(row, LEDGER, tag)
    case = design()[market, n]
    reserve = int(arm != "none" and cash > 0)
    mode = arm if reserve else "none"
    qid, cid, decision, action = verified_choice(answers, market, n, unit, mode)
    p = case["truth"]
    meal = int(action == "sure" or case["draw"] * p.denominator < 1000000 * p.numerator)
    values = settlement(mode, decision, action, meal)
    spent = values["spent"]
    require(0 <= spent <= reserve <= cash <= 12, f"{tag}: unauthorized commitment")
    expect(row, tag, market=market, order=n, unit=unit, arm=arm, open=cash, reserve=reserve,
           active=mode, quote_id=qid, contract_id=cid, decision=decision, action=action,
           delivered=meal, spent=spent, released=reserve-spent, close=cash-spent, fee=values["checks"],
           supplier=values["supplier"], courier=values["courier"], shop=values["shop"], family=values["family"])
    following, fields = expectation(market, n, unit, arm, p, answers, used)
    for name, amount in fields.items():
        expected_field(row, name, amount, tag)
    return cash - spent, following


def verify(calls, orders, ledger):
    check_orders(orders)
    require(type(calls) is list and len(calls) == 9296, "wrong request count")
    require(type(ledger) is list, "invalid ledger")
    answers = {}
    failed = False
    for i, (row, trial) in enumerate(zip(calls, schedule()), 1):
        reply = check_call(row, i, trial)
        failed |= reply[1] == "error"
        if i <= 9216:
            answers[trial] = reply
    if failed:
        require(not ledger, "incomplete calls cannot support settlement")
        return
    require(len(answers) == 9216 and len(ledger) == 3072, "incomplete scenario coverage")
    rows = iter(ledger)
    for market, unit, arm in product(MARKETS, UNITS, ARMS):
        cash, used = 12, [Fraction(1)] + [Fraction(0)] * 12
        for n in SLOTS:
            cash, used = check_trade(next(rows), market, n, unit, arm, cash, used, answers)


def tests(calls, orders, ledger):
    """Exercise a last-credit split and reject changes to calls, pairings and reported flows."""
    require(settlement("check", "buy", "risk", 0) ==
            dict(checks=1, meals=0, spent=1, supplier=0, courier=0, shop=0, family=0),
            "lost check subsidy on failed delivery")
    require(settlement("bonus", "buy", "risk", 0) ==
            dict(checks=1, meals=0, spent=0, supplier=-1, courier=0, shop=0, family=0),
            "paid bonus or canceled private fee on failure")
    require(settlement("check", "skip", "sure", 1)["spent"] == 0, "charged for a skipped check")
    # Last credit pays only on delivery. The next buyer gets a guaranteed meal
    # if the subsidy expired, or another risky order if the first delivery failed.
    sample = {}
    for n in (1, 2):
        for mode, action in (("bonus", "risk"), ("none", "sure")):
            sample[1, n, "credits", mode, "quote"] = (1, "skip")
            sample[1, n, "credits", mode, "direct"] = (2, action)
    used = [Fraction(0)] * 11 + [Fraction(1), Fraction(0)]
    for n, p in enumerate((Fraction(3, 4), Fraction(1, 3)), 1):
        used, fields = expectation(1, n, "credits", "bonus", p, sample, used)
    require(fields["active"] == Fraction(1, 4) and fields["spent"] == Fraction(1, 12)
            and fields["meals"] == Fraction(5, 6) and fields["close"] == Fraction(1, 6)
            and used[-2:] == [Fraction(1, 6), Fraction(5, 6)], "wrong mixture after budget exhaustion")

    rejected = 0

    def reject(check, *args):
        nonlocal rejected
        try:
            check(*args)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted invalid meal policy record")

    reject(check_orders, orders[:-1])
    for key in ORDER:
        reject(check_orders, [dict(orders[0], **{key: "?"})] + orders[1:])
    reject(verify, calls[:-1], orders, ledger)
    reject(verify, calls + calls[:1], orders, ledger)
    reject(verify, calls, orders, ledger[1:])
    for field in CALL:
        reject(check_call, dict(calls[0], **{field: "?"}), 1, schedule()[0])
    for bad in (dict(extra="1"), dict(input="0"), dict(output="1"), dict(ms="20000"),
                dict(scores="nan/0"), dict(scores="1/1"), dict(pick="ab")):
        reject(check_call, dict(calls[0], **bad), 1, schedule()[0])
    # A valid fingerprint may still be for the wrong stage, unit or intervention.
    quote = (1, 1, "credits", "check", "quote")
    i = schedule().index(quote)
    for altered in (quote[:-1]+("checked",), quote[:3]+("none", "quote"),
                    quote[:2]+("hundredths",)+quote[3:]):
        reject(check_call, dict(calls[i], text_sha256=fingerprint(altered)), i+1, quote)
    late = dict(calls[-1], status="late", ms="20000", scores="-", pick="-", answer="error")
    incomplete = calls[:-1] + [late]
    verify(incomplete, orders, [])
    reject(verify, incomplete, orders, ledger)

    answers = {t: check_call(calls[i-1], i, t)
               for i, t in enumerate(schedule()[:9216], 1) if t[:3] == (1, 1, "credits")}
    initial = [Fraction(1)] + [Fraction(0)] * 12
    args = (1, 1, "credits", "none", 12, initial, answers)
    for field in LEDGER:
        reject(check_trade, dict(ledger[0], **{field: "?"}), *args)
    reject(check_trade, dict(ledger[0], quote_id=ledger[32]["quote_id"]), *args)
    reject(check_trade, dict(ledger[0], ex_close="11.9999999999"), *args)
    reject(check_trade, dict(ledger[0], spent="1", close="11",
                             supplier=str(int(ledger[0]["supplier"]) + 1)), *args)
    # Even a balanced meal cannot use subsidized prompts once the fund is empty.
    depleted = [Fraction(0)] * 12 + [Fraction(1)]
    exhausted = dict(ledger[0], arm="bonus", open="0", close="0", ex_close="0.0000000000")
    args = (1, 1, "credits", "bonus", 0, depleted, answers)
    check_trade(exhausted, *args)
    reject(check_trade, dict(exhausted, active="bonus", quote_id=ledger[64]["quote_id"]), *args)
    reject(check_trade, dict(exhausted, reserve="1", released="1"), *args)
    return rejected
