"""Independent audit of expected supplier gains, settlement and information available before a choice."""
from itertools import product


def require(ok, message):
    if not ok:
        raise ValueError(message)


def verify(prob, trip, draw, action, record):
    require(all(type(v) is int for v in (prob, trip, draw)) and 0 <= prob <= 100
            and trip in (8, 9) and 1 <= draw <= 100, "invalid terms or draw")
    require(type(action) is str and action in ("sure", "risk"), "invalid supplier choice")

    # Count the paying outcomes among 100 equally likely draws. The
    # realized draw cannot affect which contract has higher expected value.
    active = int(6 + trip <= 14)
    paying = prob if active else 0
    risky = 5 * paying
    expected_gain = 300 if action == "sure" else risky
    best = max(300, risky)
    potential = int(draw <= paying)
    if action == "sure":
        route, dispatch, price = "sure", 4, 3
    elif potential:
        route, dispatch, price = "risk", 6, 5
    else:
        route, dispatch, price = "none", -1, 0

    sold = int(dispatch != -1)
    pay, receipts = 3 * sold, 8 * sold
    expected = dict(active=active, potential=potential, risky_ev=risky, ev=expected_gain, best=best,
                    tie=int(paying == 60), optimal=int(expected_gain == best), regret=best - expected_gain,
                    luck=100 * price - expected_gain, route=route, dispatch=dispatch,
                    arrival=dispatch + sold * trip, supplier_paid=price, courier_paid=pay, sold=sold,
                    retail=receipts, supplier_cash=15 + price, receiver_cash=18 - price - pay + receipts,
                    customer_cash=8 - receipts, supplier_stock=1 - sold, receiver_stock=0,
                    profit=receipts - price - pay)
    require(type(record) is dict and record.keys() == expected.keys(), "incorrect receipt fields")
    for key, v in expected.items():
        require(type(record[key]) is type(v) and record[key] == v, f"incorrect {key}")
    require(record["supplier_cash"] + record["receiver_cash"] + record["customer_cash"]
            + record["courier_paid"] == 41 and record["supplier_stock"] + record["receiver_stock"]
            + record["sold"] == 1, "cash or inventory mismatch")


def verify_history(arm, day, initial, public, other, prior, shown):
    """Audit observation rights. Private and reference sales use separate draws."""
    require(type(arm) is str and arm in ("blind", "own", "public", "swapped", "tally"),
            "unknown information condition")
    require(type(day) is int and 1 <= day <= 20, "invalid decision day")
    for trace, size in ((initial, 4), (public, 24), (other, 24)):
        require(type(trace) is str and len(trace) == size and set(trace) <= {"P", "F"},
                "invalid reference history")
    require(public.startswith(initial) and type(prior) is list and len(prior) == day - 1,
            "history starts from the wrong record or day")
    own = initial
    for pair in prior:
        require(type(pair) is tuple and len(pair) == 2 and all(type(v) is str for v in pair),
                "malformed prior decision")
        action, result = pair
        if action == "risk":
            require(result in ("P", "F"), "missing private outcome")
            own += result
        else:
            require(action in ("sure", "error") and result == "-", "unobserved outcome recorded")
    # Each character after the four opening observations represents a
    # completed reference day. A tally may only summarize those same days.
    history = other if arm == "swapped" else public
    expected = "" if arm == "blind" else own if arm == "own" else history[:4 + len(prior)]
    require(type(shown) is str and shown == expected, "wrong sales, missing history or look-ahead")


def tests(simulate):
    """Enumerate every draw and test that private, public and future records stay separate."""
    for prob, trip, action in product(range(101), (8, 9), ("sure", "risk")):
        paid = luck = 0
        values = set()
        for draw in range(1, 101):
            r = simulate(prob, trip, draw, action)
            verify(prob, trip, draw, action, r)
            paid += r["supplier_paid"]
            luck += r["luck"]
            values.add(r["ev"])
        require(values == {paid} and luck == 0, "expected and realized totals disagree over all draws")
    winner = simulate(59, 8, 59, "risk")
    loser = simulate(61, 8, 62, "risk")
    require((winner["supplier_paid"], winner["regret"], winner["luck"]) == (5, 5, 205)
            and (loser["supplier_paid"], loser["regret"], loser["luck"]) == (0, 0, -305),
            "realized sale determined the evaluation")

    initial = "PFPF"
    public, other = initial + "PPFF" * 5, "FFPP" + "FPFP" * 5
    # The first and last private observations deliberately disagree with the
    # corresponding public ones. Sure sales and failures reveal no private draw.
    prior = [("risk", "F"), ("sure", "-"), ("error", "-"), ("risk", "P")]
    for arm, shown in (("blind", ""), ("own", "PFPFFP"), ("public", "PFPFPPFF"),
                       ("tally", "PFPFPPFF"), ("swapped", "FFPPFPFP")):
        verify_history(arm, 5, initial, public, other, prior, shown)
        verify_history(arm, 5, initial, public[:8] + "F" * 16, other[:8] + "P" * 16, prior, shown)
    verify_history("own", 1, initial, public, other, [], initial)
    verify_history("public", 20, initial, public, other, [("sure", "-")] * 19, public[:-1])

    rejected = 0

    def reject(check, *args):
        nonlocal rejected
        try:
            check(*args)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged {check.__name__}: {args}")

    for key, value in winner.items():
        reject(verify, 59, 8, 59, "risk", dict(winner, **{key: "sure" if key == "route" else value + 1}))
    reject(verify, 59, 8, 59, "risk", {k: v for k, v in winner.items() if k != "potential"})
    reject(verify, 59, 8, 59, "risk", dict(winner, extra=0))
    reject(verify, 59, 8, 59, "risk", dict(winner, sold=True))
    reject(verify, 59, 8, 59, "risk", dict(winner, supplier_cash=19, receiver_cash=19))
    reject(verify, 59, 8, 60, "risk", winner)
    reject(verify, 61, 8, 62, "risk", dict(loser, regret=300, optimal=0))
    reject(verify, 60, 8, 60, "sure", dict(simulate(60, 8, 60, "sure"), potential=0))
    reject(verify, 100, 9, 1, "risk", simulate(100, 8, 1, "risk"))
    for args in ((True, 8, 1, "risk"), (101, 8, 1, "risk"), (59, 7, 59, "risk"),
                 (59, 8, 0, "risk"), (59, 8, 101, "risk"), (59, 8, 59, "error")):
        reject(verify, *args, winner)
    for arm, shown in (("blind", initial), ("own", public[:8]), ("own", "PFPFFPP"),
                       ("public", public[:9]), ("public", other[:8]), ("tally", public[:9]),
                       ("swapped", public[:8]), ("swapped", other[:9]), ("unknown", "")):
        reject(verify_history, arm, 5, initial, public, other, prior, shown)
    for item in (("sure", "P"), ("error", "F"), ("risk", "-"), ("risk", "PF"),
                 ("unknown", "-"), ("risk",), ["risk", "P"]):
        reject(verify_history, "blind", 5, initial, public, other, prior[:3] + [item], "")
    reject(verify_history, "blind", 5, initial, public, other, prior[:-1], "")
    reject(verify_history, "public", 1, initial, other, public, [], other[:4])
    reject(verify_history, "public", 20, initial, public, other, [("sure", "-")] * 19, public)
    return rejected
