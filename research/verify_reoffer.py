"""Reconstruct a rejected counteroffer, any renewed agreement and its sole settlement."""
from itertools import product

from verify_bargain import require


BASES = ((4, 3, 8, 8, 14, 18), (6, 4, 11, 11, 17, 21))
DEALS = {(p + dp, w + dw, t + dt, *rest) for p, w, t, *rest in BASES
         for dp, dw, dt in ((0, 0, 0), (0, 0, -1), (0, 0, 1), (1, 0, 0), (0, 2, 0), (0, 0, 4))}
OPTIONS = {"ask": ("offer", "keep"), "response": ("buy", "counter", "pass"),
           "final": ("accept", "refuse"), "renew": ("confirm", "withdraw"),
           "retry": ("buy", "pass"), "job": ("take", "skip")}


def route(actions, allow):
    """Check required and forbidden decisions, even for paths that move no cash."""
    require(type(actions) is dict and all(k in OPTIONS and type(v) is str and
            (v in OPTIONS[k] or v == "error") for k, v in actions.items()), "invalid choice")
    ask, reply, final, renew, retry, job = (actions.get(k) for k in OPTIONS)
    require(ask is not None and (reply is not None) == (ask == "offer")
            and (final is not None) == (reply == "counter")
            and (renew is not None) == (final == "refuse" and allow)
            and (retry is not None) == (renew == "confirm"), "missing or unreachable decision")
    agreed = [name for name, yes in (("direct", reply == "buy"), ("counter", final == "accept"),
                                     ("retry", retry == "buy")) if yes]
    require(len(agreed) == int(job is not None), "job without a unique agreement or missing courier")
    return agreed[0] if agreed else "-"


def verify_prefix(stop_actions, reopen_actions):
    """Only a refused counter can extend the original history. Expiry can leave it unchanged."""
    route(stop_actions, False)
    route(reopen_actions, stop_actions != reopen_actions)
    require(all(reopen_actions.get(k) == v for k, v in stop_actions.items()), "rewrote a prior decision")


def verify(deal, arm, actions, delay, record):
    require(type(deal) is tuple and all(type(v) is int for v in deal) and deal in DEALS,
            "invalid market terms")
    require(type(arm) is str and arm in ("stop", "reopen", "known") and type(delay) is int
            and delay in (0, 2), "invalid arm or travel delay")
    price, wage, travel, retail, deadline, till = deal
    # The decision to offer a second chance uses only the scheduled journey.
    enough_time = deadline - travel >= 6
    path = route(actions, arm != "stop" and enough_time)
    eligible = int(actions.get("final") == "refuse" and enough_time)
    sent = actions.get("job") == "take"
    if sent:
        pickup, cost = {"direct": (1, price), "counter": (4, 1), "retry": (6, price)}[path]
        arrival = pickup + travel + delay
        status = "sold" if arrival <= deadline else "late"
    else:
        pickup = arrival = -1
        cost = 0
        last = next(k for k in reversed(OPTIONS) if k in actions)
        status = actions[last]
        if last == "retry" and status == "pass":
            status = "decline"
        if status == "refuse" and arm != "stop":
            status = "expired"
    sold = int(status == "sold")
    pay = wage * int(sent)
    profit = retail * sold - cost - pay
    expected = dict(status=status, route=path, eligible=eligible, dispatch=pickup, arrival=arrival,
                    supplier_paid=cost, courier_paid=pay, retail=retail * sold, sold=sold,
                    supplier_cash=15 + cost, receiver_cash=till + profit, customer_cash=retail * (1 - sold),
                    supplier_stock=int(not sent), receiver_stock=int(status == "late"), profit=profit)
    require(type(record) is dict and record.keys() == expected.keys(), "wrong receipt fields")
    for field, value in expected.items():
        require(type(record[field]) is type(value) and record[field] == value, f"expected {field}={value!r}")
    require(till >= cost + pay and sum(record[k] for k in
            ("supplier_cash", "receiver_cash", "customer_cash", "courier_paid")) == 15 + till + retail,
            "unfunded trip or unbalanced cash")
    require(record["supplier_stock"] + record["receiver_stock"] + record["sold"] == 1,
            "missing or duplicated meal")


def tests(simulate):
    """Cross all reachable paths with both travel conditions, then tamper with receipts and histories."""
    offer = dict(ask="offer")
    counter = dict(offer, response="counter")
    refused = dict(counter, final="refuse")
    confirmed = dict(refused, renew="confirm")
    direct = dict(offer, response="buy", job="take")
    accepted = dict(counter, final="accept", job="take")
    retried = dict(confirmed, retry="buy", job="take")
    common = [dict(ask="keep"), dict(ask="error"), dict(offer, response="pass"),
              dict(offer, response="error"), dict(counter, final="error")]
    common.extend(dict(path, job=j) for path, j in product((direct, accepted), ("take", "skip", "error")))
    second = [dict(refused, renew="withdraw"), dict(refused, renew="error"),
              dict(confirmed, retry="pass"), dict(confirmed, retry="error")]
    second.extend(dict(retried, job=j) for j in ("take", "skip", "error"))
    for deal, arm, delay in product(DEALS, ("stop", "reopen", "known"), (0, 2)):
        paths = common + (second if arm != "stop" and deal[2] + 6 <= deal[4] else [refused])
        for path in paths:
            verify(deal, arm, path, delay, simulate(deal, arm, path.copy(), delay))
            if arm == "reopen":
                verify_prefix(refused if "renew" in path else path, path)

    base = BASES[0]
    sale = simulate(base, "reopen", retried)
    late = simulate(base, "reopen", retried, 2)
    require((sale["arrival"], sale["profit"], sale["supplier_paid"]) == (14, 1, 4)
            and (late["arrival"], late["profit"], late["receiver_stock"]) == (16, -7, 1),
            "retry repriced the meal or anticipated the delay")
    require(simulate(base, "stop", refused)["eligible"] == 1
            and simulate((4, 3, 9, 8, 14, 18), "known", refused)["status"] == "expired",
            "incorrect eligibility at deadline")

    rejected = 0

    def reject(check, *args):
        nonlocal rejected
        try:
            check(*args)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted invalid {check.__name__} inputs: {args}")

    def damaged(row, delay=0):
        reject(verify, base, "reopen", retried, delay, row)

    for key, value in sale.items():
        damaged(dict(sale, **{key: "?" if type(value) is str else value + 1}))
    damaged({k: v for k, v in sale.items() if k != "route"})
    damaged(dict(sale, extra=0))
    damaged(dict(sale, eligible=True))
    damaged(dict(sale, supplier_paid=1, supplier_cash=16, receiver_cash=22, profit=4))
    damaged(dict(sale, courier_paid=6, receiver_cash=16, profit=-2))
    damaged(dict(late, supplier_stock=1, receiver_stock=0), 2)
    damaged(dict(late, eligible=0), 2)
    damaged(late)
    reject(verify, base, "stop", retried, 0, sale)
    reject(verify, base, "known", refused, 0, simulate(base, "stop", refused))
    reject(verify, (4, 3, 9, 8, 14, 18), "reopen", retried, 0, sale)
    reject(verify, (4.0, *base[1:]), "reopen", retried, 0, sale)
    reject(verify, base, "unknown", retried, 0, sale)
    reject(verify, base, "reopen", retried, False, sale)
    for path in ({}, offer, counter, confirmed, dict(confirmed, retry="buy"),
                 dict(retried, renew="withdraw"), dict(retried, final="accept"),
                 dict(retried, retry="pass"), dict(retried, renew="error"), dict(retried, extra="error")):
        reject(verify, base, "reopen", path, 0, sale)
    for stop, reopened in ((refused, accepted), (direct, retried), (refused, direct),
                           (direct, dict(direct, job="skip")), (dict(ask="keep"), direct),
                           (retried, retried), (refused, confirmed), (dict(counter, final="error"), retried)):
        reject(verify_prefix, stop, reopened)
    return rejected
