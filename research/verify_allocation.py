"""Independently audit one day of warehouse, retail and household settlement."""
from copy import deepcopy


def require(ok, message):
    if not ok:
        raise ValueError(message)


def check(row, tag, **expected):
    require(type(row) is dict and row.keys() == expected.keys(), f"{tag}: wrong fields")
    for key, value in expected.items():
        # Python considers True, 1.0 and 1 equal. Only the integer is a valid quantity.
        require(type(row[key]) is type(value) and row[key] == value,
                f"{tag}: expected {key}={value!r}, got {row[key]!r}")


def verify(record):
    """Verify a conditional market outcome. The four supplied choices are inputs."""
    fields = {"orders", "demand", "priority", "rule", "reverse", "choices", "shops", "households", "ledger"}
    require(type(record) is dict and record.keys() == fields, "wrong market fields")
    for key, size, kind in (("orders", 2, int), ("demand", 2, int), ("choices", 4, str),
                            ("shops", 2, dict), ("households", 6, dict)):
        values = record[key]
        require(type(values) is list and len(values) == size and all(type(x) is kind for x in values),
                f"wrong {key} size or type")
    orders, demand, choices = record["orders"], record["demand"], record["choices"]
    priority, rule, reverse = record["priority"], record["rule"], record["reverse"]
    require(all(n in (2, 3, 4) for n in orders) and demand in ([3, 3], [2, 4], [4, 2]),
            "invalid order or district sizes")
    require(type(priority) is str and priority in ("N", "S") and type(rule) is str
            and rule in ("first", "even") and type(reverse) is bool, "invalid priority, allocation or queue")
    require(all(c in ("low", "high", "wait") for c in choices), "unknown buyer action")

    homes, shops, ledger = record["households"], record["shops"], record["ledger"]
    for j, name in enumerate(("N", "S")):
        # Bound this shop's receipt by what the other shop can reserve.
        # Equal priority protects up to three units, releasing any it won't take.
        other = orders[1 - j]
        reserved = min(3, other) if rule == "even" else 0 if priority == name else other
        delivered = min(orders[j], 6 - reserved)
        queue = list(range(demand[j]))
        if reverse:
            queue.reverse()
        offset = 0 if j == 0 else demand[0]
        for i, h in enumerate(queue):
            # The first 'delivered' willing buyers get a meal. Once the last
            # one buys, even a would-be waiter sees an empty shelf.
            ahead = sum(choices[k] != "wait" for k in queue[:i])
            action = "empty" if ahead >= delivered else choices[h]
            wallet, wage = ((1, 5), (2, 6), (4, 6), (3, 5))[h]
            meal = int(action in ("low", "high"))
            fee = {"low": 2, "high": 4}.get(action, 0)
            due = 8 * meal + fee
            # Cancel principal against the advance to derive the net balance.
            net = wallet + wage - 5 * meal - fee
            loss = max(0, -net)
            check(homes[offset + i], name + str(h), id=name + str(h), wallet=wallet, wage=wage,
                  action=action, advance=8 * meal, spent=5 * meal, meal=meal, due=due,
                  repaid=due - loss, loss=loss, cash=max(0, net), points=2 if not meal else 6 if loss else 12)
        sold = min(delivered, sum(choices[h] != "wait" for h in queue))
        profit = 5 * sold - 2 * delivered
        check(shops[j], name, name=name, delivered=delivered, wholesale=2 * delivered, sold=sold,
              revenue=5 * sold, leftover=delivered - sold, cash=8 + profit, profit=profit)

    def total(field):
        return sum(h[field] for h in homes)

    check(ledger, "closing ledger", warehouse=sum(s["wholesale"] for s in shops),
          stock=6 - sum(s["delivered"] for s in shops), bank=64 + total("repaid") - total("advance"),
          employer=64 - total("wage"), meals=total("meal"), due=total("due"),
          repaid=total("repaid"), loss=total("loss"), open=0)
    require(ledger["stock"] + sum(s["leftover"] for s in shops) + ledger["meals"] == 6,
            "food did not reconcile")
    require(ledger["due"] == ledger["repaid"] + ledger["loss"] + ledger["open"],
            "claims did not reconcile")
    closing = ledger["bank"] + ledger["employer"] + ledger["warehouse"] + sum(s["cash"] for s in shops)
    require(closing + total("cash") == 64 + 64 + 2 * 8 + total("wallet"), "cash did not reconcile")


def tests(simulate):
    """Check hand-worked boundaries, then reject damaged and misassigned receipts."""
    day = simulate([2, 4], [2, 4], "S", "even", False, ["high", "low", "high", "wait"])
    verify(day)
    check(day["ledger"], "worked example", warehouse=12, stock=0, bank=74, employer=31, meals=5,
          due=56, repaid=50, loss=6, open=0)
    require([h["cash"] for h in day["households"]] == [0, 1, 0, 1, 1, 8], "wrong household balances")
    idle = simulate([2, 2], [4, 2], "N", "first", True, ["wait"] * 4)
    verify(idle)
    require(idle["ledger"]["stock"] == 2 and idle["ledger"]["meals"] == 0
            and all(s["profit"] == -4 for s in idle["shops"]), "undelivered stock or unsold goods paid out")
    split = simulate([4, 4], [3, 3], "N", "first", False, ["low", "low", "wait", "high"])
    verify(split)
    require([h["action"] for h in split["households"]][2::3] == ["wait", "empty"],
            "the two households without a meal faced different options")

    rejected = 0

    def reject(damaged):
        nonlocal rejected
        try:
            verify(damaged)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged market: {damaged}")

    for key in day:
        reject({k: v for k, v in day.items() if k != key})
    for changes in (dict(extra=0), dict(priority="both"), dict(rule="unknown"), dict(reverse=0),
                    dict(orders=[2.0, 4]), dict(orders=[2, 5]), dict(demand=[1, 5]),
                    dict(choices=["wait"] * 3), dict(choices=["empty"] * 4), dict(reverse=True),
                    dict(households=day["households"][:-1]), dict(shops=day["shops"][::-1])):
        reject(dict(day, **changes))
    for field, index in (("ledger", None), ("shops", 0), ("households", 0)):
        row = day[field] if index is None else day[field][index]
        for key, value in row.items():
            bad = deepcopy(day)
            target = bad[field] if index is None else bad[field][index]
            target[key] = value + 1 if type(value) is int else "?"
            reject(bad)
    # These errors pass aggregate conservation alone.
    bad = deepcopy(day)
    bad["shops"][0]["cash"] += 1
    bad["shops"][1]["cash"] -= 1
    reject(bad)
    bad = deepcopy(day)
    bad["households"][0]["meal"] = True
    reject(bad)
    bad = deepcopy(day)
    bad["ledger"].update(repaid=51, loss=5)
    reject(bad)
    reject(dict(day, choices=["high", "low", "low", "wait"]))
    reject(dict(split, priority="S"))
    reject(dict(split, rule="even"))
    bad = deepcopy(split)
    bad["households"][-1]["action"] = "wait"
    reject(bad)
    return rejected
