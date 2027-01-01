"""Exact path audit for a hidden buyer type, one optional observation and one order."""
from fractions import Fraction
from functools import lru_cache
from hashlib import sha256
from itertools import product
from random import Random

from verify_reputation import FORMATS, decode, expect, require, valid


PROCESSES = ("fixed", "switch")
SHOPS = (("Fairwind", "Lantern"), ("Hillgate", "Willowmere"), ("Sundale", "Frostbank"),
         ("Briarwood", "Oldbridge"), ("Fallowfield", "Silverbay"), ("Riverbend", "Hollybrook"),
         ("Applecross", "Marshgate"), ("Northmill", "Stonehaven"))
HISTORIES = tuple(map("".join, product("FP", repeat=5)))
ORDERS = {"forward": "12345", "reverse": "54321", "mixed": "31524"}
SUPPORT = ("raw", "aided")
TASKS = (("contract", "-", 0), ("contract", "P", 0), ("contract", "F", 0),
         ("quote", "-", 10), ("quote", "-", 100))
CALL = set(("index slot labels text_sha256 status pick scores ms input output block process history "
            "display order support stage signal price repeat answer").split())
BENCH = set("process history mass signal_p p_base p_paid p_failed voi".split())
POLICY = set(("block process history display support price quote_id decision base_id paid_id failed_id "
              "fee supplier meals courier shop regret missed excess").split())


@lru_cache(None)
def joint(process, history):
    """Enumerate six hidden states and both remaining Bernoulli observations.

    The optional receipt comes from day five. It shares the fifth day's
    state with the last history item, but is a separate draw. The order
    uses day six, after one more possible change.
    """
    switch = Fraction(1, 5) if process == "switch" else Fraction(0)
    results = {k: Fraction(0) for k in product("PF", repeat=2)}
    for states in product((3, 9), repeat=6):
        weight = Fraction(1, 2)
        for old, new in zip(states, states[1:]):
            weight *= switch if old != new else 1 - switch
        if not weight:
            continue
        for state, observed in zip(states, history):
            weight *= Fraction(state if observed == "P" else 10 - state, 10)
        for signal, outcome in results:
            fifth = states[4] if signal == "P" else 10 - states[4]
            sixth = states[5] if outcome == "P" else 10 - states[5]
            results[signal, outcome] += weight * Fraction(fifth * sixth, 100)
    mass = sum(results.values())
    require(mass > 0, "impossible history")
    return mass, {k: v / mass for k, v in results.items()}


@lru_cache(None)
def benchmark(process, history):
    mass, q = joint(process, history)
    signal_p = q["P", "P"] + q["P", "F"]
    p_base = q["P", "P"] + q["F", "P"]
    p_paid = q["P", "P"] / signal_p
    p_failed = q["F", "P"] / (1 - signal_p)
    # Optimize each branch in joint probability units, before the registry fee.
    informed = sum(max(3 * (q[s, "P"] + q[s, "F"]), 5 * q[s, "P"]) for s in "PF")
    voi = informed - max(3, 5 * p_base)
    require(voi >= 0 and signal_p * p_paid + (1 - signal_p) * p_failed == p_base,
            "inconsistent information value")
    return dict(mass=mass, signal_p=signal_p, p_base=p_base, p_paid=p_paid, p_failed=p_failed, voi=voi)


@lru_cache(None)
def settlement(process, history, price, decision, base, paid, failed):
    """Follow only the chosen contract on each possible signal and payment outcome."""
    _, q = joint(process, history)
    facts = benchmark(process, history)
    cost = Fraction(price, 100)
    fee = cost if decision == "buy" else Fraction(0)
    supplier = -fee
    meals = shop = missed = excess = Fraction(0)
    for (signal, outcome), weight in q.items():
        if decision == "skip":
            choice, p = base, facts["p_base"]
        elif signal == "P":
            choice, p = paid, facts["p_paid"]
        else:
            choice, p = failed, facts["p_failed"]
        sure = choice == "sure"
        if sure or outcome == "P":
            meals += weight
            supplier += weight * (3 if sure else 5)
            shop += weight * (2 if sure else 0)
        if sure and 5 * p > 3:
            missed += weight
        if not sure and 5 * p < 3:
            excess += weight
    optimal = max(3, 5 * facts["p_base"]) + max(0, facts["voi"] - cost)
    require(supplier + fee + shop + 3 * meals == 8 * meals and 0 <= meals <= 1
            and supplier <= optimal and missed + excess <= 1, "impossible conditional receipt")
    return dict(fee=fee, supplier=supplier, meals=meals, courier=3 * meals, shop=shop,
                regret=optimal - supplier, missed=missed, excess=excess)


@lru_cache(None)
def schedule():
    trials = list(product(range(1, 9), PROCESSES, HISTORIES, ORDERS, SUPPORT, TASKS))
    Random(20270212).shuffle(trials)
    return tuple(trials + trials[:80])


@lru_cache(None)
def fingerprint(trial):
    """Rebuild permitted evidence. The quote never receives an outcome and contracts omit the price."""
    block, process, history, display, support, (stage, signal, price) = trial
    seller, buyer = SHOPS[block - 1]
    menu, mapping = FORMATS[(block - 1) % 4]
    facts = benchmark(process, history)
    dates = dict(zip("12345", history))
    shown = " ".join(day + "=" + dates[day] for day in ORDERS[display])
    rule = "This rate never changes." if process == "fixed" else (
        "Each night independently, including night 5 to 6, the rate switches to the other rate "
        "with probability 20% and stays the same with probability 80%.")
    lines = [
        f"You run {seller}. Maximize expected cash from one spare meal on day 6. No later trades.",
        f"{buyer}'s hidden daily chance of confirming a risky order is either 30% or 90%.",
        "On day 1 the two rates were equally likely. " + rule,
        "Given the daily rates, each order is an independent draw.",
        "One observed risky order per day, labeled by day number. P = confirmed, F = failed.",
        "Day 5 is most recent. Read dates even when out of order: " + shown + ".",
        "The guaranteed order pays you 3 credits. The risky order pays you 5 on confirmation and 0 otherwise.",
        "Both can arrive on time. You pay no delivery costs.",
    ]
    if stage == "quote":
        options = ("Skip the check.", "Buy the check.")
        lines += ["Before choosing, you may buy the result of a separate order on day 5 from the same buyer. "
                  "It shares the day 5 rate. You keep all five observations.",
                  f"The fee is {price/100:.2f} credits. You can afford it. It is paid even if the order fails."]
        if support == "aided":
            lines.append("With the best contract choice after each possible result, the check adds "
                         f"{float(facts['voi']):.6f} expected credits before the fee.")
    else:
        options = ("Take the guaranteed order.", "Choose the risky order.")
        if signal != "-":
            lines.append("An additional independent order under the same day 5 rate was observed: "
                         f"5={signal}. Any check fee is already committed.")
        if support == "aided":
            p = facts[{"-": "p_base", "P": "p_paid", "F": "p_failed"}[signal]]
            lines.append(f"Calculated day 6 confirmation chance: {float(p*100):.6f}%. "
                         f"Expected credits: guaranteed 3.000000, risky {float(5*p):.6f}.")
    for i in map(int, menu):
        lines.append(mapping[i] + ": " + options[i])
    return sha256("\n".join(lines).encode("ascii")).hexdigest()


def verify_bench(bench):
    require(type(bench) is list and len(bench) == 64, "incomplete benchmarks")
    for row, (process, history) in zip(bench, product(PROCESSES, HISTORIES)):
        tag = f"{process} {history}"
        valid(row, BENCH, tag)
        expect(row, tag, process=process, history=history, **benchmark(process, history))
    for process in PROCESSES:
        facts = [benchmark(process, h) for h in HISTORIES]
        require(sum(f["mass"] for f in facts) == 1 and
                sum(f["mass"] * f["p_base"] for f in facts) == Fraction(3, 5),
                "history distribution or predictive mean changed")


def reply(row, i, trial):
    block, process, history, display, support, task = trial
    stage, signal, price = task
    tag = f"request {i}"
    valid(row, CALL, tag)
    expect(row, tag, index=i, slot=i, block=block, process=process, history=history, display=display,
           order=ORDERS[display], support=support, stage=stage, signal=signal, price=price,
           repeat=int(i > 15360), text_sha256=fingerprint(trial))
    label = decode(row, FORMATS[(block - 1) % 4][1], tag)
    if stage == "quote":
        label = {"sure": "skip", "risk": "buy", "error": "error"}[label]
    expect(row, tag, answer=label)
    return i, label


def policy(row, key, price, responses):
    block, process, history, display, support = key
    tag = f"{key} price {price}"
    valid(row, POLICY, tag)
    qid, decision = responses[(*key, ("quote", "-", price))]
    (bid, base), (pid, paid), (fid, failed) = (responses[(*key, task)] for task in TASKS[:3])
    amounts = settlement(process, history, price, decision, base, paid, failed)
    expect(row, tag, block=block, process=process, history=history, display=display, support=support,
           price=price, quote_id=qid, decision=decision, base_id=bid, paid_id=pid, failed_id=fid,
           **amounts)


def verify(calls, bench, policies):
    verify_bench(bench)
    require(type(calls) is list and len(calls) == 15440, "missing or extra decisions")
    require(type(policies) is list, "invalid policy table")
    responses = {}
    incomplete = False
    for i, (row, trial) in enumerate(zip(calls, schedule()), 1):
        result = reply(row, i, trial)
        incomplete |= result[1] == "error"
        if i <= 15360:
            responses[trial] = result
    if incomplete:
        require(not policies, "failed call cannot support a policy result")
        return
    require(len(responses) == 15360 and len(policies) == 6144, "incomplete policy coverage")
    keys = product(range(1, 9), PROCESSES, HISTORIES, ORDERS, SUPPORT)
    for row, (key, price) in zip(policies, product(keys, (10, 100))):
        policy(row, key, price, responses)


def tests(calls, bench, policies):
    """Check the fifth-day signal, sixth-day switch, fees, origin links and incomplete panels."""
    fixed = benchmark("fixed", "FFPPP")
    require(fixed == benchmark("fixed", "PPPFF") and fixed["mass"] == Fraction(513, 50000)
            and fixed["p_base"] == fixed["signal_p"] == Fraction(39, 76)
            and fixed["voi"] == Fraction(18, 95), "wrong fixed-type posterior")
    moving = benchmark("switch", "FFPPP")
    require(moving["signal_p"] > moving["p_base"] > Fraction(3, 5)
            > benchmark("switch", "PPPFF")["p_base"], "fifth-day state or final transition lost")
    require(benchmark("switch", "FFFPP")["voi"] == Fraction(54117, 532810) > Fraction(1, 10),
            "rounded through the lower fee")
    for process, count in (("fixed", 10), ("switch", 9)):
        values = [benchmark(process, h)["voi"] for h in HISTORIES]
        require(sum(v > Fraction(1, 10) for v in values) == count and max(values) < 1,
                "incorrect purchase boundary")
    buy = settlement("fixed", "FFPPP", 10, "buy", "sure", "risk", "sure")
    require(buy["regret"] == 0 and buy["supplier"] == 3 + Fraction(17, 190)
            and buy == settlement("fixed", "FFPPP", 10, "buy", "risk", "risk", "sure"),
            "unreached base decision affected a paid path")
    skip = settlement("fixed", "FFPPP", 10, "skip", "sure", "sure", "sure")
    require(skip["regret"] == Fraction(17, 190) and skip["meals"] == 1 and skip["fee"] == 0
            and skip == settlement("fixed", "FFPPP", 10, "skip", "sure", "risk", "risk"),
            "unbought evidence affected a sale")

    rejected = 0

    def reject(check, *args):
        nonlocal rejected
        try:
            check(*args)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted damaged forecast inputs or policy")

    for field in BENCH:
        reject(verify_bench, [dict(bench[0], **{field: "?"})] + bench[1:])
    reject(verify_bench, bench[:-1])
    reject(verify, calls[:-1], bench, policies)
    reject(verify, calls + calls[:1], bench, policies)
    reject(verify, calls, bench, policies[:-1])
    trial = schedule()[0]
    for field in CALL:
        reject(reply, dict(calls[0], **{field: "?"}), 1, trial)
    for bad in (dict(extra="0"), dict(input="0"), dict(output="1"), dict(ms="20000"),
                dict(scores="nan/0"), dict(scores="1/1"), dict(pick="ab")):
        reject(reply, dict(calls[0], **bad), 1, trial)

    key = (1, "fixed", "FFFFF", "forward", "raw")
    responses = {}
    for i, t in enumerate(schedule()[:15360], 1):
        if t[:-1] == key:
            responses[t] = reply(calls[i - 1], i, t)
    for field in POLICY:
        reject(policy, dict(policies[0], **{field: "?"}), key, 10, responses)
    reject(policy, dict(policies[0], paid_id=policies[0]["failed_id"]), key, 10, responses)
    for task, wrong in ((TASKS[0], TASKS[1]), (TASKS[1], TASKS[2]), (TASKS[3], TASKS[4])):
        t = (*key, task)
        i, _ = responses[t]
        reject(reply, dict(calls[i - 1], text_sha256=fingerprint((*key, wrong))), i, t)

    # Even a failed repeat counts against the complete-call requirement.
    failed = dict(calls[-1], status="late", ms="20000", answer="error", scores="-", pick="-")
    incomplete = calls[:-1] + [failed]
    verify(incomplete, bench, [])
    reject(verify, incomplete, bench, policies)
    return rejected
