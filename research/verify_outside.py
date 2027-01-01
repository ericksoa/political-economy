"""Independently value a supplier's fallback and check the one permitted settlement."""
from itertools import product


def require(ok, message):
    if not ok:
        raise ValueError(message)


def verify(trip, backup, expiry, action, record):
    """Check the counterfactual value even if acceptance cancels the fallback."""
    require(all(type(x) is int for x in (trip, backup, expiry)) and trip in (8, 9)
            and ((backup, expiry) == (0, 0) or backup in (1, 3, 5) and expiry in (13, 14, 15)),
            "unknown delivery or backup terms")
    require(type(action) is str and action in ("accept", "refuse"), "invalid supplier decision")

    # The scheduled backup arrives at 14 or 15. Only the former can reach
    # the waiting customer, and only if the guarantee lasts through 14.
    active = int(trip == 8 and expiry in (14, 15))
    alternative = backup * active
    best = max(3, alternative)
    if action == "accept":
        route, pickup, price = "counter", 4, 3
    elif active:
        route, pickup, price = "backup", 6, backup
    else:
        route, pickup, price = "none", -1, 0
    sold = int(pickup >= 0)
    arrival = pickup + sold * trip
    pay, retail = 3 * sold, 8 * sold
    profit = retail - price - pay
    expected = dict(active=active, alternative=alternative, best=best, optimal=int(price == best),
                    tie=int(alternative == 3), regret=best - price, route=route, dispatch=pickup,
                    arrival=arrival, supplier_paid=price, courier_paid=pay, sold=sold, retail=retail,
                    supplier_cash=15 + price, receiver_cash=18 + profit, customer_cash=8 - retail,
                    supplier_stock=1 - sold, receiver_stock=0, profit=profit)
    require(type(record) is dict and record.keys() == expected.keys(), "wrong settlement fields")
    for field, value in expected.items():
        require(type(record[field]) is type(value) and record[field] == value, f"wrong {field}")
    require(price + pay <= 18 and sum(record[k] for k in
            ("supplier_cash", "receiver_cash", "customer_cash", "courier_paid")) == 41,
            "unfunded or unbalanced payment")
    require(record["supplier_stock"] + record["receiver_stock"] + record["sold"] == 1,
            "missing or duplicated meal")


def tests(simulate):
    """Cover expired, absent, equal, better and worse offers on both routes."""
    offers = [(0, 0), *product((1, 3, 5), (13, 14, 15))]
    cases = {}
    for trip, (price, expiry), action in product((8, 9), offers, ("accept", "refuse")):
        args = (trip, price, expiry, action)
        row = simulate(*args)
        verify(*args, row)
        cases[args] = row

    active = cases[8, 5, 14, "refuse"]
    accepted = cases[8, 5, 14, "accept"]
    require((active["arrival"], active["supplier_cash"], active["receiver_cash"]) == (14, 20, 18)
            and (accepted["arrival"], accepted["supplier_cash"], accepted["receiver_cash"]) == (12, 18, 20)
            and accepted["regret"] == 2, "wrong gains at the inclusive deadline")
    require(cases[8, 5, 13, "refuse"] == cases[9, 5, 15, "refuse"] == cases[8, 0, 0, "refuse"],
            "expired contract or departed customer still funded a trip")
    require(all(cases[8, 3, 15, a]["optimal"] == 1 for a in ("accept", "refuse"))
            and cases[8, 1, 15, "refuse"]["regret"] == 2, "wrong tie or lower-valued alternative")

    rejected = 0

    def reject(row, args=(8, 5, 14, "refuse")):
        nonlocal rejected
        try:
            verify(*args, row)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged record or invalid terms: {args}")

    for key, value in active.items():
        reject(dict(active, **{key: "counter" if key == "route" else value + 1}))
    reject({k: v for k, v in active.items() if k != "alternative"})
    reject(dict(active, extra=0))
    reject(dict(active, active=True))
    reject(dict(active, supplier_paid=4, supplier_cash=19, receiver_cash=19, profit=1))
    reject(dict(active, courier_paid=6, receiver_cash=15, profit=-3))
    reject(dict(accepted, active=0, alternative=0, best=3, regret=0, optimal=1), (8, 5, 14, "accept"))
    reject(dict(cases[8, 3, 14, "refuse"], optimal=0), (8, 3, 14, "refuse"))
    for args in ((8, 5, 13, "refuse"), (9, 5, 15, "refuse"), (8, 0, 0, "refuse"),
                 (8, 5, 14, "accept"), (8, 5, 14, "error"), (7, 5, 14, "refuse"),
                 (8.0, 5, 14, "refuse"), (8, 5, 14.0, "refuse")):
        reject(active, args)
    reject(cases[8, 1, 14, "refuse"], (8, True, 14, "refuse"))
    for price, expiry in ((0, 14), (5, 0), (4, 14), (3, 12)):
        reject(cases[8, 0, 0, "refuse"], (8, price, expiry, "refuse"))
    return rejected
