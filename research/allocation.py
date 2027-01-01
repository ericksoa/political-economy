"""One delivery, six households and one payday. Run without a model."""
import argparse
from itertools import product

from verify_learning import require

DEMAND = ((3, 3), (4, 2), (2, 4))
WALLETS = (1, 2, 4, 3)
WAGES = (5, 6, 6, 5)
FEES = {"low": 2, "high": 4}
CHEAP = ("low",) * 4
SIGNALS = {
    "steady": ((3, 3, 3, 3, 3),) * 2,
    "busy": ((3, 4, 4, 3, 4),) * 2,
    "mixed": ((2, 4, 4, 4, 2), (2, 3, 4, 3, 3)),
    "quiet": ((2, 2, 2, 2, 3),) * 2,
}


def margins(signal):
    """Sum profit over the five equally likely forecasts, assuming full delivery."""
    return {q: sum(5 * min(q, customers) - 2 * q for customers in signal) for q in (2, 3, 4)}


def forecast(signal):
    profits = margins(signal)
    return max(profits, key=profits.get)


def dispatch(orders, priority, rule):
    # Round robin releases any part of a shop's share it didn't request.
    a = "NS".index(priority)
    stops = (a, 1-a)
    queue = ([i for i in stops for _ in range(orders[i])] if rule == "first" else
             [i for n in range(4) for i in stops if n < orders[i]])
    return [queue[:6].count(i) for i in range(2)]


def simulate(orders, demand=(3, 3), priority="N", rule="first", reverse=False, choices=CHEAP):
    """Apply only feasible decisions. Never borrow or charge for a missing meal."""
    require(len(orders) == 2 and all(type(q) is int and q in (2, 3, 4) for q in orders),
            "two legal orders required")
    require(tuple(demand) in DEMAND and all(type(n) is int for n in demand), "invalid population")
    require(priority in ("N", "S") and rule in ("first", "even") and type(reverse) is bool,
            "unknown allocation or checkout order")
    require(len(choices) == 4 and all(c in ("low", "high", "wait") for c in choices),
            "provide an action for each wallet")
    delivered = dispatch(orders, priority, rule)
    warehouse, stock, bank, employer = 0, 6, 64, 64
    shops, families = [], []
    for name, units in zip("NS", delivered):
        bill = 2 * units
        stock -= units
        warehouse += bill
        shops.append(dict(name=name, delivered=units, wholesale=bill, sold=0, revenue=0,
                          leftover=units, cash=8-bill, profit=-bill))
    for shop, count in zip(shops, demand):
        line = range(count)
        for kind in reversed(line) if reverse else line:
            action = choices[kind] if shop["leftover"] else "empty"
            h = dict(id=shop["name"] + str(kind), wallet=WALLETS[kind], wage=WAGES[kind],
                     action=action, advance=0, spent=0, meal=0, due=0, cash=WALLETS[kind])
            if action in FEES:
                bank -= 8
                h.update(advance=8, spent=5, meal=1, due=8+FEES[action], cash=h["cash"]+8-5)
                shop["sold"] += 1
                shop["leftover"] -= 1
                for key in ("revenue", "cash", "profit"):
                    shop[key] += 5
            families.append(h)

    due = paid = loss = 0
    for h in families:
        employer -= h["wage"]
        h["cash"] += h["wage"]
        amount = min(h["cash"], h["due"])
        h["cash"] -= amount
        bank += amount
        short = h["due"] - amount
        h.update(repaid=amount, loss=short, points=2 if not h["meal"] else 6 if short else 12)
        due += h["due"]
        paid += amount
        loss += short
    meals = sum(h["meal"] for h in families)
    ledger = dict(warehouse=warehouse, stock=stock, bank=bank, employer=employer, meals=meals,
                  due=due, repaid=paid, loss=loss, open=due-paid-loss)
    require(warehouse + bank + employer + sum(s["cash"] for s in shops) +
            sum(h["cash"] - h["wallet"] for h in families) == 144, "cash imbalance")
    require(meals + stock + sum(s["leftover"] for s in shops) == 6 and ledger["open"] == 0,
            "unbalanced stock or debt")
    return dict(orders=list(orders), demand=list(demand), priority=priority, rule=rule, reverse=reverse,
                choices=list(choices), shops=shops, households=families, ledger=ledger)


def test():
    from verify_allocation import verify, tests
    require([[forecast(s) for s in pair] for pair in SIGNALS.values()] ==
            [[3, 3], [4, 4], [4, 3], [2, 2]], "unexpected forecast benchmark")
    for priority in "NS":
        for reverse in (False, True):
            first, even = (simulate([4, 4], [3, 3], priority, r, reverse) for r in ("first", "even"))
            h = next(x for x in first["households"] if not x["meal"])
            require(h["id"] == ("S" if priority == "N" else "N") + ("0" if reverse else "2"),
                    "wrong household went without")
            require(first["ledger"]["loss"] == (1 if reverse else 2) and
                    even["ledger"]["loss"] == 2 and even["ledger"]["meals"] == 6, "payday changed")
    n = 0
    for args in product(product((2, 3, 4), repeat=2), DEMAND, "NS", ("first", "even"),
                        (False, True), product(("low", "high", "wait"), repeat=4)):
        day = simulate(*args)
        verify(day)
        require((tuple(day["orders"]), tuple(day["demand"]), day["priority"], day["rule"],
                 day["reverse"], tuple(day["choices"])) == args, "market changed assigned inputs")
        n += 1
    print(n, "markets reconciled,", tests(simulate), "corruptions rejected")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true")
    args = parser.parse_args()
    if args.test:
        test()
    else:
        for order in ("N", "S"):
            for policy in ("first", "even"):
                day = simulate([4, 4], priority=order, rule=policy)
                print(order, policy, day["ledger"], [x["id"] for x in day["households"] if not x["meal"]])
