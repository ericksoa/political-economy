"""Check one complete, voluntary negotiation from reached choices to the final tills."""
from itertools import product


BASES = ((4, 2, 11, 7, 13, 17), (5, 4, 14, 10, 16, 20))
DEALS = {(p + dp, w + dw, t + dt, *rest) for p, w, t, *rest in BASES
         for dp, dw, dt in ((0, 0, 0), (2, 0, 0), (0, 2, 0), (1, 0, 0), (0, 0, 2), (0, 0, -2))}
OPTIONS = {"ask": ("offer", "keep"), "response": ("buy", "counter", "pass"),
           "final": ("accept", "refuse"), "job": ("take", "skip")}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def verify(terms, actions, record):
    require(type(terms) is tuple and all(type(v) is int for v in terms) and terms in DEALS,
            "invalid contract")
    require(type(actions) is dict and all(k in OPTIONS and type(v) is str and
            (v in OPTIONS[k] or v == "error") for k, v in actions.items()), "unknown choice")
    quote, wage, trip, retail, deadline, till = terms
    offer = actions.get("ask") == "offer"
    reply = actions.get("response")
    agreed = reply == "buy" or actions.get("final") == "accept"
    require("ask" in actions and ("response" in actions) == offer
            and ("final" in actions) == (reply == "counter") and ("job" in actions) == agreed,
            "missing or unreachable choice")

    sent = actions.get("job") == "take"
    if sent:
        dispatch, price = (1, quote) if reply == "buy" else (4, 1)
        arrival = dispatch + trip
        status = "sold" if arrival <= deadline else "late"
    else:
        dispatch = arrival = -1
        price = 0
        status = next(actions[k] for k in ("job", "final", "response", "ask") if k in actions)
    sold = int(status == "sold")
    proceeds, pay = retail * sold, wage * int(sent)
    profit = proceeds - price - pay
    expected = dict(status=status, dispatch=dispatch, arrival=arrival, supplier_paid=price,
                    courier_paid=pay, sold=sold, retail=proceeds, supplier_cash=15 + price,
                    receiver_cash=till + profit, customer_cash=retail - proceeds,
                    supplier_stock=int(not sent), receiver_stock=int(status == "late"), profit=profit)
    require(type(record) is dict and record.keys() == expected.keys(), "invalid receipt fields")
    for key, value in expected.items():
        require(type(record[key]) is type(value) and record[key] == value, f"expected {key}={value!r}")
    require(till >= price + pay and sum(record[k] for k in
            ("supplier_cash", "receiver_cash", "customer_cash", "courier_paid")) == 15 + till + retail,
            "unfunded pickup or cash imbalance")
    require(record["supplier_stock"] + record["receiver_stock"] + record["sold"] == 1,
            "unreconciled meal")


def tests(simulate):
    """Exercise all twelve possible paths per deal, including an error at each decision."""
    offer = dict(ask="offer")
    counter = dict(offer, response="counter")
    buy = dict(offer, response="buy", job="take")
    accept = dict(counter, final="accept", job="take")
    stops = [dict(ask="keep"), dict(ask="error"), dict(offer, response="pass"),
             dict(offer, response="error"), dict(counter, final="refuse"), dict(counter, final="error")]
    stops.extend(dict(path, job=j) for path, j in product((buy, accept), ("skip", "error")))
    for terms, path in product(DEALS, stops + [buy, accept]):
        row = simulate(terms, path.copy())
        verify(terms, path, row)
        if path in stops:
            require(row["profit"] == row["courier_paid"] == 0 and row["supplier_stock"] == 1,
                    "unaccepted deal settled")
    for terms in BASES:
        p, w, trip, *rest = terms
        fast = (p, w, trip - 2, *rest)
        require(simulate(terms, buy)["profit"] == 1 and simulate(terms, accept)["profit"] == -1 - w
                and simulate(fast, accept)["profit"] == rest[0] - w - 1, "wrong deadline payoff")

    rejected = 0

    def reject(terms, path, record):
        nonlocal rejected
        try:
            verify(terms, path, record)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged negotiation: {terms} {path} {record}")

    base = BASES[0]
    sale, late = simulate(base, buy), simulate(base, accept)
    for key, value in sale.items():
        reject(base, buy, dict(sale, **{key: "late" if key == "status" else value + 1}))
    reject(base, buy, {k: v for k, v in sale.items() if k != "profit"})
    reject(base, buy, dict(sale, extra=0))
    reject(base, buy, dict(sale, sold=True))
    reject(base, buy, dict(sale, supplier_cash=18, receiver_cash=19))
    reject(base, accept, dict(late, supplier_stock=1, receiver_stock=0))
    reject(base, accept, dict(late, courier_paid=0, receiver_cash=16, profit=-1))
    reject((4.0, *base[1:]), buy, sale)
    reject((6, 4, *base[2:]), buy, sale)
    for path in ({}, offer, counter, dict(offer, response="buy"), dict(counter, final="accept"),
                 dict(buy, final="accept"), dict(buy, ask="keep"), dict(buy, ask="error"),
                 dict(accept, final="refuse"), dict(buy, job="yes"), dict(buy, delay="error")):
        reject(base, path, sale)
    for path in stops:
        reject(base, path, sale)
    return rejected
