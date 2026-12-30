"""Replay all five policies from the learning choices and check every daily account."""
import argparse
import csv
from pathlib import Path


HERE = Path(__file__).resolve().parent
CHOICES = "run,cycle,policy,day,stage,actor,menu,pick,call,ms,input,output"
FIELDS = "price forecast order in open stock sold wanted cash revenue".split()
DAYS = ",".join(["run", "cycle", "policy", "day", "cap", "warehouse", "wholesale"] +
                [s + "_" + f for s in "ns" for f in FIELDS] + ["h0", "h1", "h2", "h3"])
POLICIES = ("reset", "memory", "par2", "par3", "joint")
SHOPS = ("north", "south")
PRICES = {"four": 4, "six": 6, "eight": 8}
FORECASTS = {"one": 1, "two": 2, "three": 3}
ORDERS = {"none": 0, "regular": 2, "large": 4}
TARGETS = {"par2": 2, "par3": 3, "joint": 2}
ANSWER = ("call", "pick", "ms", "input", "output")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(name, header):
    with (HERE / name).open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.DictReader(stream, strict=True)
        require(reader.fieldnames == header.split(","), f"{name}: wrong columns")
        rows = list(reader)
    require(all(None not in row and None not in row.values() for row in rows), f"{name}: ragged row")
    return rows


def expect(row, tag, **fields):
    require(row is not None, f"{tag}: missing row")
    for field, value in fields.items():
        require(row[field] == str(value), f"{tag}: expected {field}={value}, got {row[field]!r}")


def check_answer(row, tag, labels):
    ms, inp, out = (int(row[f]) for f in ("ms", "input", "output"))
    expect(row, tag, ms=ms, input=inp, output=out)
    require(row["pick"] in labels and 0 <= ms < 20000 and
            ((inp, out) == (-1, -1) or 0 <= inp < 2**31 and 0 <= out < 2**31),
            f"{tag}: invalid answer, deadline or usage")


def experience(history, shop):
    """One manager's completed cycle, reconstructed without the other shop's books."""
    rows = [{f: day[shop + "_" + f] for f in FIELDS} for day in history]
    sold = sum(r["sold"] for r in rows)
    margin = sum(r["revenue"] for r in rows) - 3 * sold
    wanted, orders, receipts = (sum(r[f] for r in rows) for f in ("wanted", "order", "in"))
    empty = sum(r["open"] + r["in"] == 0 for r in rows)
    skipped = sum(r["stock"] == r["order"] == 0 for r in rows[:-1])
    quotes = tuple((sum(r["sold"] for r in rows if r["price"] == p), sum(r["price"] == p for r in rows))
                   for p in PRICES.values())
    return sold, margin, wanted, orders, receipts, empty, skipped, quotes


def simulate(run, cycle, policy, ask, prior):
    # Every policy starts with the same physical endowment. Only managers
    # in the memory policy can see anything from an earlier cycle.
    warehouse, wholesale, eaten = 28, 0, 0
    stock, cash, order = [2, 2], [12, 12], [0, 0]
    wallet, missed = [32, 40, 48, 56], [0] * 4
    yesterday = [(), ()]
    names = SHOPS[::-1] if run == 5 else SHOPS
    for day in range(1, 9):
        cap = 0 if day == 1 else 1 if cycle == 4 and day in (4, 5) else 4
        opening = stock.copy()
        # Alternate units across outstanding requests. Pay only for arrivals.
        priority = (day % 2, 1 - day % 2)
        queue = [s for i in range(max(order)) for s in priority if order[s] > i]
        delivered = queue[:min(cap, warehouse)]
        arrived = [delivered.count(s) for s in range(2)]
        warehouse -= len(delivered)
        wholesale += 3 * len(delivered)
        for s in range(2):
            stock[s] += arrived[s]
            cash[s] -= 3 * arrived[s]

        if policy == "joint":
            quote = ask(day, "joint", 0, PRICES, tuple(stock), tuple(cash), tuple(arrived), tuple(yesterday))
            price = (PRICES[quote],) * 2
        else:
            price = tuple(PRICES[ask(day, "price", s, PRICES, stock[s], cash[s], arrived[s],
                                     yesterday[s], prior[s])] for s in range(2))

        def shop(h, stage):
            # Menus and picks use presented names. All accounts and receipts
            # use physical shops, even on the label-swap run.
            offers = {names[s]: (price[s], stock[s]) for s in range(2)
                      if stock[s] and price[s] <= wallet[h]}
            if not offers:
                return "budget" if any(stock) else "empty"
            choice = ask(day, stage, h, list(offers) + ["wait"], wallet[h], missed[h], tuple(offers.items()))
            return "wait" if choice == "wait" else SHOPS[names.index(choice)]

        # Poll before clearing, then retry only rationed buyers, one at a time.
        first = [shop(h, "shop") for h in range(4)]
        retry, seller, spent = ["-"] * 4, ["none"] * 4, [0] * 4
        start = day - 1 + (2 if run == 4 else 0)
        pending = [(start + i) % 4 for i in range(4)]
        for requests in (first, retry):
            losers = []
            for h in pending:
                if requests is retry:
                    retry[h] = shop(h, "retry")
                if requests[h] not in SHOPS:
                    continue
                s = SHOPS.index(requests[h])
                if not stock[s]:
                    losers.append(h)
                    continue
                stock[s] -= 1
                eaten += 1
                seller[h], spent[h] = SHOPS[s], price[s]
                wallet[h] -= price[s]
                cash[s] += price[s]
            pending = losers

        result = dict(day=day, cap=cap, warehouse=warehouse, wholesale=wholesale)
        for h in range(4):
            ate = int(spent[h] > 0)
            missed[h] += 1 - ate
            result[f"h{h}"] = f"{first[h]}/{retry[h]}/{seller[h]}/{spent[h]}/{ate}/{wallet[h]}"
        order = [0, 0]
        for s, name in enumerate(SHOPS):
            wanted, sold = first.count(name), seller.count(name)
            forecast = 0
            if day < 8:
                if policy in TARGETS:
                    order[s] = min(max(0, TARGETS[policy] - stock[s]), cash[s] // 3)
                else:
                    trade = price, wanted, sold, stock[s], cash[s], arrived[s], prior[s]
                    forecast = FORECASTS[ask(day, "forecast", s, FORECASTS, trade)]
                    limit = min(4, 6 - stock[s], cash[s] // 3)
                    if limit:
                        menu = list(ORDERS)[:2 if limit <= 2 else 3]
                        pick = ask(day, "order", s, menu, trade, forecast)
                        order[s] = min(ORDERS[pick], limit)
                yesterday[s] = price, wanted, sold, forecast, order[s]
            values = (price[s], forecast, order[s], arrived[s], opening[s], stock[s], sold,
                      wanted, cash[s], price[s] * sold)
            result.update((name[0] + "_" + f, value) for f, value in zip(FIELDS, values))
        require(warehouse + sum(stock) + eaten == 32 and eaten + sum(missed) == 4 * day and
                wholesale + sum(cash) + sum(wallet) == 200 and min(stock + wallet + cash) >= 0,
                f"run {run} cycle {cycle} {policy} day {day}: conservation failed")
        yield result


def replay(choices, days):
    dispatch, outcomes = iter(choices), iter(days)
    calls = []
    for run, rotation in enumerate((0, 1, 2, 0, 0, 0), 1):
        number, memory = 0, ((), ())
        for cycle in range(1, 5):
            cache = {}
            for policy in POLICIES:
                tag = f"run {run} cycle {cycle} {policy}"

                def ask(day, stage, actor, labels, *visible):
                    options = list(labels)
                    i = rotation % len(options)
                    menu = "/".join(options[i:] + options[:i])
                    where = f"{tag} day {day} {stage} {actor}"
                    row = next(dispatch, None)
                    expect(row, where, run=run, cycle=cycle, policy=policy, day=day,
                           stage=stage, actor=actor, menu=menu)
                    # Hidden state such as delivery caps or rival inventory
                    # cannot justify a second call on an identical offer.
                    key = day, stage, actor, menu, visible
                    if key not in cache:
                        expect(row, where, call=number + len(cache) + 1)
                        check_answer(row, where, options)
                        cache[key] = {f: row[f] for f in ANSWER}
                        calls.append(row)
                    else:
                        expect(row, where, **cache[key])
                    return row["pick"]

                prior = memory if policy == "memory" else ((), ())
                history = []
                for result in simulate(run, cycle, policy, ask, prior):
                    expect(next(outcomes, None), f"{tag} day {result['day']}",
                           run=run, cycle=cycle, policy=policy, **result)
                    history.append(result)
                if policy == "reset":
                    baseline = history
                if policy == "memory":
                    require(cycle != 1 or history == baseline, f"{tag}: unequal first cycle")
                    # Reconstruct from choices, never from the reported accounts.
                    # Call IDs can check separation, not the actual prompt text.
                    memory = tuple(prior[i] + (experience(history, s),) for i, s in enumerate("ns"))
            number += len(cache)
    require(next(dispatch, None) is None and next(outcomes, None) is None, "extra choice or day")
    return calls


def test_denials(choices, days):
    count = 0

    def reject(c=choices, d=days):
        nonlocal count
        try:
            replay(c, d)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    def change(rows, i, **fields):
        return rows[:i] + [dict(rows[i], **fields)] + rows[i + 1:]

    reject(choices[:-1])
    reject(choices + choices[:1])
    reject(d=days[:-1])
    reject(d=days + days[:1])
    for field in CHOICES.split(","):
        reject(change(choices, 0, **{field: "-2"}))
    reject(change(choices, 0, ms="20000"))
    for field in DAYS.split(","):
        reject(d=change(days, 0, **{field: "0" if days[0][field] != "0" else "1"}))

    # Cycle one is fully paired. Later managers must use fresh evidence,
    # even on opening day when the balances are identical across policies.
    j = next(i for i, r in enumerate(choices) if r["policy"] == "memory")
    for field in ANSWER:
        alternatives = PRICES if field == "pick" else ("1", "2")
        value = next(x for x in alternatives if x != choices[j][field])
        reject(change(choices, j, **{field: value}))
    start = next(i for i, r in enumerate(choices) if r["cycle"] == "2")
    reject(change(choices, start, call="1"))
    for stage in ("price", "forecast", "order"):
        i = next(i for i, r in enumerate(choices) if r["cycle"] == "2" and
                 r["policy"] == "memory" and r["stage"] == stage)
        other = next(r for r in choices[start:] if r["policy"] == "reset" and r["stage"] == stage)
        reject(change(choices, i, **{f: other[f] for f in ANSWER}))
    for policy in TARGETS:
        i = next(i for i, r in enumerate(days) if r["policy"] == policy)
        reject(d=change(days, i, n_order=str(int(days[i]["n_order"]) + 1)))
    i = next(i for i, r in enumerate(choices) if r["stage"] == "joint")
    reject(change(choices, i, **{f: choices[0][f] for f in ANSWER}))
    i = next(i for i, r in enumerate(days) if r["cycle"] == "4" and r["day"] == "4")
    reject(d=change(days, i, cap="4"))
    i = next(i for i, r in enumerate(choices) if r["run"] == "5" and r["stage"] == "shop")
    reject(change(choices, i, menu="north/south/wait"))
    i = next(i for i, r in enumerate(choices) if r["run"] == "6")
    reject(change(choices, i, call="2"))
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject deliberately corrupted records")
    args = parser.parse_args()
    choices = read("learning-choices.csv", CHOICES)
    days = read("learning-days.csv", DAYS)
    calls = replay(choices, days)
    print(f"{len(days)} days reconciled, {len(calls)} calls, {len(choices)-len(calls)} reused")
    if args.test:
        print(test_denials(choices, days), "damaged records rejected")
