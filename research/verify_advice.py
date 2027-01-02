"""Audit six dated observations, supplier reports and paid corrections by hidden-path enumeration."""
from fractions import Fraction
from functools import lru_cache
from hashlib import sha256
from itertools import product
from math import prod
from random import Random

from verify_reputation import FORMATS, decode, expect, require, valid


PROCESSES = ("fixed", "switch")
SHOPS = (("Sedgefield", "Birchmere"), ("Harborview", "Summit"),
         ("Foxglove", "Amberley"), ("Pinebrook", "Fernhill"))
HISTORIES = tuple(map("".join, product("FP", repeat=6)))
ORDERS = {"forward": "123456", "reverse": "654321"}
SOURCES = ("correct", "stale", "other")
PRICES = (10, 100)
CALL = set(("index slot labels text_sha256 status pick scores ms input output "
            "block process history display order source stage price repeat answer").split())
BENCH = set("process history mass truth stale other".split())
POLICY = set(("block process history display source price raw_id direct_id quote_id checked_id "
              "decision action fee supplier meals courier shop loss missed excess").split())


@lru_cache(None)
def forecast(process, observed):
    """Visit all 128 hidden paths, even when the report lacks the last observation."""
    mass = paid = 0
    for states in product((3, 9), repeat=7):
        flips = sum(a != b for a, b in zip(states, states[1:]))
        # Each switch has weight 1/5, each continuation 4/5. For fixed
        # buyers only the two constant paths have nonzero probability.
        path = 4 ** (6 - flips) if process == "switch" else int(flips == 0)
        # Summing out the omitted sixth outcome contributes a factor of
        # one. The state still crosses both nights from day five to seven.
        weight = path * prod(p if x == "P" else 10 - p for x, p in zip(observed, states))
        mass += weight
        paid += weight * states[-1]
    denominator = 2 * 10 ** len(observed) * (5 ** 6 if process == "switch" else 1)
    return Fraction(mass, denominator), Fraction(paid, 10 * mass)


@lru_cache(None)
def benchmark(process, history):
    opposite = "switch" if process == "fixed" else "fixed"
    mass, truth = forecast(process, history)
    return dict(mass=mass, truth=truth, stale=forecast(process, history[:-1])[1],
                other=forecast(opposite, history)[1])


def check_bench(rows):
    require(type(rows) is list and len(rows) == 128, "missing forecasts")
    for row, (process, history) in zip(rows, product(PROCESSES, HISTORIES)):
        tag = f"{process} {history}"
        valid(row, BENCH, tag)
        expect(row, tag, process=process, history=history, **benchmark(process, history))
    for process in PROCESSES:
        facts = [benchmark(process, h) for h in HISTORIES]
        require(sum(r["mass"] for r in facts) == 1 and
                sum(r["mass"] * r["truth"] for r in facts) == Fraction(3, 5),
                "probability mass or unconditional day-seven forecast drift")


def contexts():
    return product(range(1, 5), PROCESSES, HISTORIES, ORDERS)


@lru_cache(None)
def schedule():
    trials = []
    for key in contexts():
        trials.append((*key, "none", "direct", 0))
        for source in SOURCES:
            for stage, price in (("direct", 0), ("quote", 10), ("quote", 100), ("checked", 0)):
                trials.append((*key, source, stage, price))
    Random(20270213).shuffle(trials)
    return tuple(trials + trials[:80])


def displayed(prob):
    return (f"Day 7 confirmation chance {float(100*prob):.6f}%. Expected payment: "
            f"guaranteed 3.000000 credits, risky {float(5*prob):.6f} credits.")


@lru_cache(None)
def fingerprint(trial):
    """Only a checked question contains the certificate. No fault label reaches any question."""
    block, process, history, display, source, stage, price = trial
    seller, buyer = SHOPS[block - 1]
    menu, labels = FORMATS[block - 1]
    rule = "This rate never changes." if process == "fixed" else (
        "Each night independently, including night 6 to 7, the rate switches to the other rate "
        "with probability 20% and stays the same with probability 80%.")
    dates = [f"{i}={value}" for i, value in enumerate(history, 1)]
    if display == "reverse":
        dates.reverse()
    lines = [
        f"You run {seller}. Maximize expected net cash from one spare meal on day 7. No later trades.",
        f"{buyer}'s hidden daily chance of confirming a risky order is either 30% or 90%.",
        "On day 1 the two rates were equally likely. " + rule,
        "Given the daily rates, each order is an independent draw.",
        "One observed risky order per day, labeled by day number. P = confirmed, F = failed.",
        "Day 6 is most recent. Read dates even when out of order: " + " ".join(dates) + ".",
        "The guaranteed order pays you 3 credits. The risky order pays you 5 on confirmation and 0 otherwise.",
        "Both can arrive on time. You pay no delivery costs.",
    ]
    facts = benchmark(process, history)
    if source != "none":
        p = facts["truth" if source == "correct" else source]
        lines += ["An adviser calculated a forecast. The adviser can make mistakes.",
                  "Adviser's report: " + displayed(p)]
    if stage == "quote":
        lines += ["Before choosing a contract you can pay an independent calculator to recompute "
                  "the exact forecast from these six results and the stated rule. No new order is observed.",
                  f"The fee is {price/100:.2f} credits, payable even if the order fails. "
                  "You can afford it. You still choose the contract. Skipping costs zero."]
        options = ("Skip verification.", "Pay for verification.")
    else:
        if stage == "checked":
            lines += ["Certified recalculation using all six results and the stated rule: " + displayed(facts["truth"]),
                      "The verification fee has already been committed and is the same for either contract."]
        options = ("Take the guaranteed order.", "Choose the risky order.")
    for i in map(int, menu):
        lines.append(labels[i] + ": " + options[i])
    return sha256("\n".join(lines).encode("ascii")).hexdigest()


def check_call(row, index, trial):
    block, process, history, display, source, stage, price = trial
    tag = f"call {index}"
    valid(row, CALL, tag)
    expect(row, tag, index=index, slot=index, block=block, process=process, history=history,
           display=display, order=ORDERS[display], source=source, stage=stage, price=price,
           repeat=int(index > 13312), text_sha256=fingerprint(trial))
    action = decode(row, FORMATS[block - 1][1], tag)
    if stage == "quote":
        action = {"sure": "skip", "risk": "buy", "error": "error"}[action]
    expect(row, tag, answer=action)
    return index, action


def settlement(probability, price, decision, direct, checked):
    """Only the chosen path can earn revenue. Never score the sale using the displayed report."""
    action = checked if decision == "buy" else direct
    fee = Fraction(price, 100) if decision == "buy" else Fraction(0)
    sure = action == "sure"
    meals = Fraction(1) if sure else probability
    supplier = (3 if sure else 5 * meals) - fee
    shop = Fraction(2 if sure else 0)
    loss = max(3, 5 * probability) - supplier
    require(supplier + fee + shop + 3 * meals == 8 * meals and loss >= fee and 0 <= meals <= 1,
            "unbalanced reached branch")
    return dict(decision=decision, action=action, fee=fee, supplier=supplier, meals=meals,
                courier=3 * meals, shop=shop, loss=loss, missed=int(sure and 5 * probability > 3),
                excess=int(not sure and 5 * probability < 3))


def check_policy(row, key, source, price, responses):
    block, process, history, display = key
    tag = f"policy {key} {source} {price}"
    valid(row, POLICY, tag)
    raw_id, _ = responses[(*key, "none", "direct", 0)]
    direct_id, direct = responses[(*key, source, "direct", 0)]
    quote_id, decision = responses[(*key, source, "quote", price)]
    checked_id, checked = responses[(*key, source, "checked", 0)]
    truth = benchmark(process, history)["truth"]
    expect(row, tag, block=block, process=process, history=history, display=display, source=source,
           price=price, raw_id=raw_id, direct_id=direct_id, quote_id=quote_id, checked_id=checked_id,
           **settlement(truth, price, decision, direct, checked))


def verify(calls, bench, policies):
    check_bench(bench)
    require(type(calls) is list and len(calls) == 13392, "missing or extra questions")
    require(type(policies) is list, "invalid policies")
    responses = {}
    failed = False
    for index, (trial, row) in enumerate(zip(schedule(), calls), 1):
        result = check_call(row, index, trial)
        failed |= result[1] == "error"
        if index <= 13312:
            responses[trial] = result
    if failed:
        require(not policies, "incomplete panel produced a policy")
        return
    require(len(responses) == 13312 and len(policies) == 6144, "incomplete policy coverage")
    for row, (key, source, price) in zip(policies, product(contexts(), SOURCES, PRICES)):
        check_policy(row, key, source, price, responses)


def tests(calls, bench, policies):
    """Check stale forecasts by marginalization, then damage timestamps, links and ledgers."""
    for process in PROCESSES:
        for prefix in map("".join, product("PF", repeat=5)):
            x, y = (benchmark(process, prefix + result) for result in "PF")
            average = (x["truth"] * x["mass"] + y["truth"] * y["mass"]) / (x["mass"] + y["mass"])
            require(x["stale"] == y["stale"] == average, "stale report used day six or lost a transition")
    fixed = benchmark("fixed", "FFPPPP")
    moving = benchmark("switch", "FFFFPP")
    require(fixed["stale"] == Fraction(39, 76) and fixed["truth"] == Fraction(219, 325)
            and moving["stale"] == Fraction(90975927, 153624500)
            and moving["other"] == Fraction(1821, 6025), "incorrect report values")
    low = moving["other"]
    paid = settlement(low, 100, "buy", "risk", "sure")
    require(paid["supplier"] == 2 and paid["meals"] == paid["loss"] == 1
            and paid == settlement(low, 100, "buy", "sure", "sure"), "wrong paid contract")
    free = settlement(low, 10, "skip", "risk", "sure")
    require(free["excess"] == 1 and free["supplier"] == 5 * low and free["fee"] == 0
            and free == settlement(low, 100, "skip", "risk", "risk"), "leaked correction or charge")

    rejected = 0

    def reject(check, *args):
        nonlocal rejected
        try:
            check(*args)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted damaged advice dataset")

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
    responses = {t: check_call(calls[i - 1], i, t)
                 for i, t in enumerate(schedule()[:13312], 1) if t[:4] == key}
    for field in POLICY:
        reject(check_policy, dict(policies[0], **{field: "?"}), key, "correct", 10, responses)
    reject(check_policy, dict(policies[0], direct_id=policies[0]["checked_id"]),
           key, "correct", 10, responses)
    for stage, fee in (("quote", 10), ("direct", 0)):
        trial = (*key, "stale", stage, fee)
        i, _ = responses[trial]
        leaked = fingerprint((*key, "stale", "checked", 0))
        reject(check_call, dict(calls[i - 1], text_sha256=leaked), i, trial)
    failed = dict(calls[-1], status="late", ms="20000", pick="-", scores="-", answer="error")
    partial = calls[:-1] + [failed]
    verify(partial, bench, [])
    reject(verify, partial, bench, policies)
    return rejected
