"""Independent till, inventory and cash-maximizing benchmark for the shop identity test."""
from itertools import product


def require(ok, message):
    if not ok:
        raise ValueError(message)


def verify(price, wage, trip, action, record):
    """Compare the actual receipt with the cash available under each alternative."""
    require(type(price) is int and 1 <= price <= 4 and type(wage) is int and 1 <= wage <= 4,
            "invalid price or wage")
    require(type(trip) is int and trip in (8, 9, 10), "invalid trip")
    require(type(action) is str and action in ("buy", "counter", "pass"), "unknown action")

    # Follow one physical meal. The buyer pays at pickup, even if the
    # customer has gone by the time the courier arrives.
    pickup, supplier, courier = {"buy": (1, price, wage), "counter": (4, 1, wage),
                                 "pass": (-1, 0, 0)}[action]
    arrival = -1 if pickup == -1 else pickup + trip
    eaten = int(0 <= arrival <= 10)
    cash = 14 - supplier - courier + 5 * eaten

    # Independently value the alternatives. Direct service has nine
    # minutes for travel. A counter has only six, below every trip here.
    gains = {"buy": (5 if trip <= 9 else 0) - price - wage, "pass": 0, "counter": -1 - wage}
    best = max(gains.values())
    winners = [a for a in gains if gains[a] == best]
    expected = dict(dispatch=pickup, arrival=arrival, supplier_paid=supplier, courier_paid=courier,
                    sold=eaten, retail=5 * eaten, supplier_cash=15 + supplier, receiver_cash=cash,
                    customer_cash=5 * (1 - eaten), supplier_stock=int(action == "pass"),
                    receiver_stock=int(action != "pass") - eaten, profit=gains[action],
                    direct=gains["buy"], counter=gains["counter"], best=best,
                    optimal=int(action in winners), tie=int(len(winners) > 1),
                    regret=best - gains[action], recommend="buy" if "buy" in winners else "pass")
    require(type(record) is dict and record.keys() == expected.keys(), "wrong receipt fields")
    for k, v in expected.items():
        require(type(record[k]) is type(v) and record[k] == v, f"{action}: expected {k}={v!r}")
    require(record["supplier_cash"] + record["receiver_cash"] + record["courier_paid"]
            + record["customer_cash"] == 15 + 14 + 5, "unbalanced cash")
    require(record["supplier_stock"] + record["receiver_stock"] + record["sold"] == 1,
            "unbalanced stock")
    require(record["receiver_cash"] - 14 == record["profit"], "payoff disagrees with receipt")


def tests(simulate):
    """Check the complete domain, matched one-fact contrasts and failure handling."""
    grid = {}
    for args in product(range(1, 5), range(1, 5), (8, 9, 10), ("buy", "counter", "pass")):
        row = simulate(*args)
        verify(*args, row)
        grid[args] = row

    # Raising either bill by two has the same effect on the buyer. The
    # supplier and courier receive different payments. A delay costs the sale.
    base = grid[2, 2, 8, "buy"]
    for terms, expected in (((2, 2, 8), (2, 2, 9, 1, 1)), ((4, 2, 8), (4, 2, 9, 1, -1)),
                            ((2, 4, 8), (2, 4, 9, 1, -1)), ((2, 2, 9), (2, 2, 10, 1, 1)),
                            ((2, 2, 10), (2, 2, 11, 0, -4))):
        buy = grid[(*terms, "buy")]
        require(tuple(buy[k] for k in ("supplier_paid", "courier_paid", "arrival", "sold", "profit"))
                == expected, "wrong price, wage or time contrast")
        require(grid[(*terms, "pass")]["profit"] == 0, "pass changed with the offer")
    tie = grid[2, 3, 9, "pass"]
    direct = grid[2, 3, 9, "buy"]
    require(tie["optimal"] == direct["optimal"] == tie["tie"] == 1 and tie["recommend"] == "buy"
            and (tie["sold"], direct["sold"]) == (0, 1), "cash tie forced a sale")
    late = grid[2, 2, 8, "counter"]
    require(late["arrival"] == 12 and late["receiver_stock"] == 1 and late["regret"] == 4,
            "late counter avoided payment or changed ownership")

    rejected = 0

    def reject(record, args=(2, 2, 8, "buy")):
        nonlocal rejected
        try:
            verify(*args, record)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged receipt or invalid inputs: {args}")

    for k, v in base.items():
        reject(dict(base, **{k: v + 1 if type(v) is int else "pass"}))
    reject({k: v for k, v in base.items() if k != "profit"})
    reject(dict(base, extra=0))
    reject(dict(base, sold=True))
    reject(dict(base, best=1.0))
    reject(dict(base, supplier_cash=16, courier_paid=3))
    reject(dict(late, supplier_stock=1, receiver_stock=0), (2, 2, 8, "counter"))
    reject(dict(tie, optimal=0), (2, 3, 9, "pass"))
    reject(dict(tie, recommend="pass"), (2, 3, 9, "pass"))
    for args in ((True, 2, 8, "buy"), (2, 2.0, 8, "buy"), (2, 2, 8.0, "buy"),
                 (0, 2, 8, "buy"), (2, 5, 8, "buy"), (2, 2, 7, "buy"), (2, 2, 8, "wait")):
        reject(base, args)
    return rejected
