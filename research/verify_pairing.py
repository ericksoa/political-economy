"""Independent audit of physical choice scores and the resulting single meal transaction."""
import re
from fractions import Fraction
from itertools import product


ACTIONS = ("buy", "counter", "pass")
MARKETS = ((6, 12, 16), (9, 15, 19))


def require(ok, message):
    if not ok:
        raise ValueError(message)


def verify(price, wage, trip, retail, deadline, till, action, record):
    """Rebuild ownership and payments at pickup, then check every available alternative."""
    require(all(type(v) is int for v in (price, wage, trip, retail, deadline, till))
            and (retail, deadline, till) in MARKETS and 1 <= price <= 6 and 1 <= wage <= 6
            and 0 <= deadline - trip <= 4, "invalid market")
    require(type(action) is str and action in ACTIONS, "unknown physical action")
    dispatch, bill, pay = {"buy": (1, price, wage), "counter": (4, 1, wage), "pass": (-1, 0, 0)}[action]
    arrival = -1 if dispatch == -1 else dispatch + trip
    sold = int(0 <= arrival <= deadline)
    prepaid = till - bill - pay
    receipts = retail * sold
    # At four minutes of slack both trips fit. With one to three only a
    # direct purchase can sell. At zero slack a buyer can only avoid a loss by passing.
    slack = deadline - trip
    direct = (retail if slack else 0) - price - wage
    counter = (retail if slack == 4 else 0) - 1 - wage
    gains = (direct, counter, 0)
    best = max(gains)
    profit = gains[ACTIONS.index(action)]
    expected = dict(dispatch=dispatch, arrival=arrival, supplier_paid=bill, courier_paid=pay,
                    sold=sold, retail=receipts, supplier_cash=15 + bill, receiver_cash=prepaid + receipts,
                    customer_cash=retail - receipts, supplier_stock=int(action == "pass"),
                    receiver_stock=int(action != "pass") - sold, profit=profit, direct=direct,
                    counter=counter, best=best, optimal=int(profit == best), tie=int(gains.count(best) > 1),
                    regret=best - profit, recommend=ACTIONS[gains.index(best)])
    require(type(record) is dict and record.keys() == expected.keys(), "wrong receipt fields")
    for key, value in expected.items():
        require(type(record[key]) is type(value) and record[key] == value, f"expected {key}={value!r}")
    require(prepaid >= 0 and record["receiver_cash"] - till == record["profit"]
            and sum(record[k] for k in ("supplier_cash", "receiver_cash", "customer_cash", "courier_paid"))
            == 15 + till + retail, "cash imbalance")
    require(record["supplier_stock"] + record["receiver_stock"] + record["sold"] == 1,
            "missing or duplicated meal")


def verify_choice(mode, calls, action):
    """Check every charged call, including the second half of an unusable pair."""
    require(type(mode) is str and mode in ("single", "roles", "pair"), "unknown mode")
    require(type(calls) is list and len(calls) == (2 if mode == "pair" else 1), "incorrect call count")
    elapsed = 0
    vectors = []
    for call in calls:
        require(type(call) is tuple and len(call) == 3, "invalid call")
        pick, scores, ms = call
        require(type(ms) is int and ms >= 0 and type(pick) is str, "invalid duration or choice")
        elapsed += ms
        if pick == "error":
            require(scores is None, "failed choice retained scores")
            continue
        require(pick in ACTIONS and type(scores) is tuple and len(scores) == 3, "invalid score vector")
        require(all(type(s) is str and re.fullmatch(
            r"[+-]?(?:[0-9]+\.?[0-9]*|\.[0-9]+)(?:[Ee][+-]?[0-9]{1,3})?", s) for s in scores),
            "expected finite decimal scores")
        values = tuple(map(Fraction, scores))
        require(min(values) >= 0 and max(values) <= 1 and abs(sum(values) - 1) <= Fraction(1, 5000)
                and values[ACTIONS.index(pick)] == max(values), "invalid distribution or nonmaximal pick")
        vectors.append(values)

    if len(vectors) != len(calls) or elapsed >= 20000:
        expected = "error"
    elif mode == "pair":
        # Exact rational sums order the means without decimal or float rounding.
        totals = [sum(column) for column in zip(*vectors)]
        expected = ACTIONS[totals.index(max(totals))]
    else:
        expected = calls[0][0]
    require(type(action) is str and action == expected, f"expected {mode} action {expected}")


def tests(simulate, choose):
    """Exercise the full ledger domain and exact score, deadline and failure boundaries."""
    for market, price, wage, slack, action in product(MARKETS, range(1, 7), range(1, 7), range(5), ACTIONS):
        args = (price, wage, market[1] - slack, *market, action)
        verify(*args, simulate(*args))
    early = (4, 2, 8, 6, 12, 16, "counter")
    late = (4, 2, 9, 6, 12, 16, "counter")
    sale, missed = simulate(*early), simulate(*late)
    require((sale["arrival"], sale["profit"], sale["recommend"]) == (12, 3, "counter")
            and (missed["arrival"], missed["profit"], missed["regret"]) == (13, -3, 3),
            "counter changed on the wrong side of the deadline")
    for price, recommendation in ((1, "buy"), (2, "counter")):
        tie = simulate(price, 5, 8, 6, 12, 16, "pass")
        require(tie["optimal"] == tie["tie"] == 1 and tie["recommend"] == recommendation,
                "wrong reference at a zero-profit tie")

    buy = ("buy", ("0.5", "0.4", "0.1"), 9999)
    skip = ("pass", ("0.1", "0.4", "0.5"), 10000)
    tie = ("pass", ("0.5", "0", "0.5"), 1)
    other = ("counter", ("0", "0.75", "0.25"), 1)
    failure = ("error", None, 1)
    slow = (*buy[:2], 10000)
    close = ("pass", ("0.49999999999999999", "0", "0.50000000000000001"), 1)
    # Neither individual selected the counter in the first pair. Both
    # orientations must still pick it, and take 19,999 ms in total.
    for mode, calls, expected in (
            ("pair", [buy, skip], "counter"), ("pair", [skip, buy], "counter"),
            ("pair", [slow, skip], "error"), ("single", [(*buy[:2], 20000)], "error"),
            ("pair", [failure, skip], "error"), ("pair", [buy, failure], "error"),
            ("pair", [tie, tie], "buy"), ("pair", [other, tie], "counter"),
            ("pair", [tie, close], "pass"), ("single", [tie], "pass"),
            ("roles", [tie], "pass"), ("roles", [failure], "error")):
        actual = choose(mode, calls)
        verify_choice(mode, calls, actual)
        require(actual == expected, "wrong resolution of tied, failed or late choice")

    rejected = 0

    def reject(check, *args):
        nonlocal rejected
        try:
            check(*args)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged {check.__name__} inputs: {args}")

    for k, v in sale.items():
        reject(verify, *early, dict(sale, **{k: v + 1 if type(v) is int else "pass"}))
    reject(verify, *early, {k: v for k, v in sale.items() if k != "arrival"})
    reject(verify, *early, dict(sale, extra=0))
    reject(verify, *early, dict(sale, sold=True))
    reject(verify, *early, dict(sale, supplier_cash=17, receiver_cash=18))
    reject(verify, *late, dict(missed, supplier_stock=1, receiver_stock=0))
    reject(verify, True, *early[1:], simulate(1, *early[1:]))
    reject(verify, 4, 2, 8, 6, 12, 19, "counter", sale)
    reject(verify, *early[:-1], "wait", sale)
    for mode, calls, action in (
            ("pair", [buy, skip], "buy"), ("pair", [buy, skip], "pass"),
            ("pair", [buy, skip], "error"), ("pair", [slow, skip], "counter"),
            ("pair", [failure], "error"), ("pair", [failure, buy], "buy"),
            ("pair", [tie, tie], "pass"), ("pair", [other, tie], "pass"),
            ("pair", [tie, close], "buy"), ("single", [tie], "buy"),
            ("roles", [buy, buy], "buy"), ("unknown", [skip], "pass")):
        reject(verify_choice, mode, calls, action)
    for bad in (("buy", None, 1), ("error", buy[1], 1), ("counter", buy[1], 1),
                ("invalid", buy[1], 1), (*buy[:2], -1), (*buy[:2], True),
                ("buy", ("1", "0"), 1), ("buy", (1, "0", "0"), 1),
                ("buy", ("NaN", "0", "0"), 1), ("buy", ("Infinity", "0", "0"), 1),
                ("buy", ("1.1", "-0.1", "0"), 1), ("buy", ("0.99979", "0", "0"), 1)):
        # A failure in the first call does not excuse a malformed second record.
        reject(verify_choice, "pair", [failure, bad], "error")
    return rejected
