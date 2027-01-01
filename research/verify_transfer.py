"""Check one possible second delivery against a verified first checkout."""
from copy import deepcopy

from verify_allocation import check, require, verify as verify_checkout


ACTIONS = {
    "ask": ("off", "two", "three", "keep", "error"),
    "response": ("-", "buy", "counter", "pass", "error"),
    "final": ("-", "accept", "refuse", "error"),
    "job": ("-", "take", "skip", "error"),
}
TERMS = {"wage": (1, 2, 4), "trip": (6, 8, 11), "delay": (0, 4), "reserve": range(15)}
EVENT = "status seller buyer family price pay dispatch arrival minutes delivered extra".split()


def verify(base, result):
    """Reconstruct the transaction from the initial market and submitted choices."""
    verify_checkout(base)
    require(base["demand"] == [3, 3] and base["choices"] == ["low"] * 4, "wrong checkout conditions")
    fields = set(ACTIONS) | set(TERMS) | set(EVENT) | {"shops", "households", "ledger"}
    require(type(result) is dict and result.keys() == fields, "wrong transfer fields")
    for name, options in ACTIONS.items():
        require(type(result[name]) is str and result[name] in options, f"unknown {name}")
    for name, options in TERMS.items():
        require(type(result[name]) is int and result[name] in options, f"invalid {name}")
    shops, homes, ledger = result["shops"], result["households"], result["ledger"]
    require(type(shops) is list and len(shops) == 2 and type(homes) is list and len(homes) == 6,
            "wrong shop or household count")

    # Only the fourth unit at a shop can be sold on. Unrequested stock
    # remains the warehouse's property, even if both districts run short.
    receipts = {s["name"]: s["delivered"] for s in base["shops"]}
    seller = next((name for name, n in receipts.items() if n == 4), "-")
    buyer = {"N": "S", "S": "N", "-": "-"}[seller]
    family = "-" if buyer == "-" else buyer + ("0" if base["reverse"] else "2")
    till = {name: 8 + 5 * min(n, 3) - 2 * n for name, n in receipts.items()}

    # A quote reaches the buyer, a counter reaches the seller, and only
    # an accepted, prepaid contract can reach the courier.
    ask, response, final, job = (result[k] for k in ("ask", "response", "final", "job"))
    wage, reserve = result["wage"], result["reserve"]
    quote = {"two": 2, "three": 3}.get(ask, 0)
    require(seller != "-" or ask == "off", "offer without a stranded meal")
    require((response != "-") == bool(quote), "response missing or unreachable")
    require((final != "-") == (response == "counter"), "seller reply missing or unreachable")
    contract = quote if response == "buy" else int(final == "accept")
    funded = contract > 0 and till[buyer] - reserve >= contract + wage
    require((job != "-") == funded, "courier decision missing or unreachable")
    sent = int(job == "take")
    price, pay = sent * contract, sent * wage
    dispatch = (4 if response == "counter" else 1) if sent else -1
    minutes = sent * (result["trip"] + result["delay"])
    arrival = dispatch + minutes
    extra = int(sent and arrival <= 10)
    if seller == "-":
        status = "none"
    elif sent:
        status = "sold" if extra else "late"
    else:
        stops = {"off", "error", "keep", "pass", "refuse", "skip"}
        status = next((v for v in (ask, response, final, job) if v in stops), "funds")
    check({k: result[k] for k in EVENT}, "transfer", status=status, seller=seller, buyer=buyer,
          family=family, price=price, pay=pay, dispatch=dispatch, arrival=arrival,
          minutes=minutes, delivered=sent, extra=extra)

    for i, name in enumerate("NS"):
        # Record the change of ownership before any proceeds from the extra meal.
        received = receipts[name]
        outgoing, incoming = int(seller == name) * sent, int(buyer == name) * sent
        prepaid = till[name] + outgoing * price - incoming * (price + pay)
        require(not incoming or prepaid >= reserve, "sale funded its own dispatch")
        sold = min(received, 3) + incoming * extra
        cash = prepaid + incoming * extra * 5
        check(shops[i], name, name=name, delivered=received, wholesale=2 * received, sold=sold,
              revenue=5 * sold, leftover=received + incoming - outgoing - sold, cash=cash, profit=cash - 8)

    for before, after in zip(base["households"], homes):
        expected = before
        if extra and before["id"] == family:
            require(before["action"] == "empty", "resold to a served household")
            available = before["wallet"] + 8 - 5 + before["wage"]
            paid = min(available, 10)
            expected = dict(before, action="low", advance=8, spent=5, meal=1, due=10, repaid=paid,
                            loss=10 - paid, cash=available - paid, points=12 if paid == 10 else 6)
        check(after, before["id"], **expected)

    meals = sum(h["meal"] for h in homes)
    losses = sum(h["loss"] for h in homes)
    due = 10 * meals
    check(ledger, "ledger", warehouse=2 * sum(receipts.values()), stock=6 - sum(receipts.values()),
          bank=64 + 2 * meals - losses, employer=64 - sum(h["wage"] for h in homes),
          meals=meals, due=due, repaid=due - losses, loss=losses, open=0, courier=pay)
    require(meals == base["ledger"]["meals"] + extra == sum(s["sold"] for s in shops)
            and meals + ledger["stock"] + sum(s["leftover"] for s in shops) == 6,
            "missing or duplicated meal")
    require(ledger["repaid"] == sum(h["repaid"] for h in homes), "unreconciled collections")
    cash = sum(ledger[k] for k in ("warehouse", "bank", "employer", "courier"))
    require(cash + sum(s["cash"] for s in shops) + sum(h["cash"] - h["wallet"] for h in homes)
            == 64 + 64 + 8 + 8, "cash imbalance")


def tests(simulate):
    """Hand checks at the deadline and cash boundary, then deliberate corruptions."""
    from allocation import simulate as checkout

    def run(base, status, *args, **terms):
        before = deepcopy(base)
        result = simulate(base, *args, **terms)
        require(base == before, "transfer modified the first checkout")
        verify(base, result)
        require(result["status"] == status, "wrong branch")
        return result

    base = checkout([4, 4])
    absent = checkout([2, 2])
    idle = run(absent, "none")
    require(idle["ledger"]["stock"] == 2, "warehouse stock moved")
    for stop, actions in (("off", ()), ("keep", ("keep",)), ("pass", ("two", "pass")),
                          ("refuse", ("three", "counter", "refuse")), ("skip", ("two", "buy", "-", "skip")),
                          ("error", ("error",)), ("error", ("two", "error")),
                          ("error", ("two", "counter", "error")), ("error", ("two", "buy", "-", "error"))):
        run(base, stop, *actions)

    offer = ("three", "buy", "-")
    sold = run(base, "sold", *offer, "take", wage=4, trip=8, reserve=7)
    require([s["cash"] for s in sold["shops"]] == [18, 12] and sold["ledger"]["courier"] == 4,
            "a voluntary loss was blocked or funded by the sale")
    blocked = run(base, "funds", *offer, wage=4, trip=8, reserve=8)
    counter = ("two", "counter", "accept", "take")
    exact = run(base, "sold", *counter)
    require(exact["arrival"] == 10 and exact["households"][-1]["cash"] == 3
            and [s["cash"] for s in exact["shops"]] == [16, 16], "missed the deadline boundary")
    late = run(base, "late", *counter, delay=4)
    require(late["households"] == base["households"] and [s["cash"] for s in late["shops"]] == [16, 11]
            and late["ledger"]["courier"] == 2, "late delivery charged household or refunded courier")
    reverse = checkout([4, 3], reverse=True)
    default = run(reverse, "sold", *counter)
    require(default["family"] == "S0" and default["ledger"]["loss"] == 2
            and default["ledger"]["repaid"] == 58, "missed the extra one-credit default")

    rejected = 0

    def reject(damaged, source=base):
        nonlocal rejected
        try:
            verify(source, damaged)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged transfer: {damaged}")

    for key in exact:
        reject({k: v for k, v in exact.items() if k != key})
    for key in (*ACTIONS, *TERMS, *EVENT):
        reject(dict(exact, **{key: "?" if type(exact[key]) is str else -2}))
    for change in (dict(ask="keep"), dict(response="buy"), dict(final="-"), dict(job="-"),
                   dict(extra=True), dict(reserve=False), dict(trip=8), dict(delay=4),
                   dict(arrival=9, minutes=5), dict(shops=exact["shops"][::-1]),
                   dict(households=base["households"]), dict(ledger=base["ledger"]),
                   dict(shops=base["shops"]), dict(family="N2"), dict(unexpected=0)):
        reject(dict(exact, **change))
    reject(dict(idle, ask="keep"), absent)
    reject(dict(sold, reserve=8))
    reject(dict(blocked, job="skip"))
    reject(dict(blocked, reserve=7))
    reject(dict(late, delivered=0))
    reject(dict(late, households=exact["households"]))
    reject(dict(default, family="S2"), reverse)
    reject(exact, dict(base, reverse=True))

    # The following counterfeits preserve total cash or stock.
    bad = deepcopy(exact)
    bad["ledger"]["courier"] -= 1
    bad["shops"][0]["cash"] += 1
    reject(bad)
    bad = deepcopy(late)
    bad["shops"][0]["leftover"], bad["shops"][1]["leftover"] = 1, 0
    reject(bad)
    bad = deepcopy(exact)
    bad["shops"][0].update(sold=4, revenue=20)
    reject(bad)
    bad = deepcopy(default)
    bad["ledger"].update(loss=1, repaid=59)
    reject(bad, reverse)
    return rejected
