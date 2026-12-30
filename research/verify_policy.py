"""Reconstruct the food aid study from choices and verify daily ledgers and ballots."""
import argparse

from verify_learning import (ANSWER, FIELDS, FORECASTS, ORDERS, PRICES, SHOPS,
                             check_answer, expect, experience, read, require)


CHOICES = "run,arm,policy,day,stage,actor,menu,pick,call,ms,input,output"
DAYS = ",".join(["run", "arm", "policy", "day", "cap", "warehouse", "wholesale", "treasury"] +
                [s + "_" + f for s in "ns" for f in FIELDS] + ["h0", "h1", "h2", "h3"])
VOTES = "run,arm,policy,home,prior,info,after"
POLICIES = ("none", "reserve", "target", "universal")
BALLOT = ("none", "target", "universal")
OPENING = (32, 40, 48, 56)
LEVY = (0, 4, 12, 16)


def simulate(run, arm, policy, ask, memory, *, advisory=True):
    """Rebuild one fresh market. No reported balances enter the next decision."""
    homes = range(4)
    prior = [] if policy == "memory" or not advisory else [ask(0, "prior", h, BALLOT, OPENING[h]) for h in homes]
    tax = LEVY if policy in ("reserve", "target", "universal") else (0,) * 4
    discount = {"target": (4, 0, 0, 0), "universal": (1,) * 4}.get(policy, (0,) * 4)
    wallet = [OPENING[h] - tax[h] for h in homes]
    meals, aid, paid = [0] * 4, [0] * 4, [0] * 4
    stock, cash, order = [2, 2], [12, 12], [0, 0]
    names = SHOPS[::-1] if run == 5 else SHOPS
    warehouse, treasury = 28, sum(tax)
    yesterday, history = [(), ()], []
    for day in range(1, 9):
        cap = 0 if day == 1 else 1 if arm == "shock" and day in (4, 5) else 4
        opening = stock.copy()
        priority = (day % 2, 1 - day % 2)
        queue = [s for i in range(max(order)) for s in priority if order[s] > i]
        delivered = queue[:min(cap, warehouse)]
        arrived = [delivered.count(s) for s in range(2)]
        warehouse -= len(delivered)
        wholesale = (28 - warehouse) * 3
        for s in range(2):
            stock[s] += arrived[s]
            cash[s] -= 3 * arrived[s]
        price = tuple(PRICES[ask(day, "price", s, PRICES, stock[s], cash[s], arrived[s],
                                 yesterday[s], memory[s])] for s in range(2))

        def shop(h, stage):
            offers = {names[s]: (price[s], stock[s]) for s in range(2)
                      if stock[s] and price[s] - discount[h] <= wallet[h]}
            if not offers:
                return "budget" if any(stock) else "empty"
            pick = ask(day, stage, h, list(offers) + ["wait"], wallet[h], day - 1 - meals[h],
                       tax[h], discount[h], tuple(offers.items()))
            return "wait" if pick == "wait" else SHOPS[names.index(pick)]

        # First choices share a snapshot. Only buyers rationed at clearing
        # can retry, each against the inventory left by previous buyers.
        first = [shop(h, "shop") for h in homes]
        retry, seller = ["-"] * 4, ["none"] * 4
        start = day - 1 + (2 if run == 4 else 0)
        pending = [(start + i) % 4 for i in homes]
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
                seller[h] = SHOPS[s]
                stock[s] -= 1
                cash[s] += price[s]
                wallet[h] -= price[s] - discount[h]
                treasury -= discount[h]
            pending = losers
        require(not pending, "unfilled retry despite current offer")

        result = dict(day=day, cap=cap, warehouse=warehouse, wholesale=wholesale, treasury=treasury)
        for h in homes:
            # A fully covered ration still counts as a meal.
            ate = int(seller[h] in SHOPS)
            subsidy = ate * discount[h]
            spent = price[SHOPS.index(seller[h])] - subsidy if ate else 0
            meals[h] += ate
            aid[h] += subsidy
            paid[h] += spent
            result[f"h{h}"] = f"{first[h]}/{retry[h]}/{seller[h]}/{spent}/{ate}/{wallet[h]}/{subsidy}"
        order = [0, 0]
        for s, name in enumerate(SHOPS):
            wanted, sold = first.count(name), seller.count(name)
            forecast = 0
            if day < 8:
                trade = price, wanted, sold, stock[s], cash[s], arrived[s], memory[s]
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
        require(warehouse + sum(stock) + sum(meals) == 32 and
                treasury + wholesale + sum(cash) + sum(wallet) == 200 and
                treasury + sum(aid) == sum(tax) and min([treasury] + stock + wallet + cash) >= 0 and
                all(wallet[h] + paid[h] + tax[h] == OPENING[h] for h in homes),
                f"run {run} {arm} {policy} day {day}: conservation failed")
        history.append(result)

    votes = []
    for h, before in enumerate(prior):
        info = ask(8, "info", h, BALLOT)
        after = ask(8, "after", h, BALLOT, meals[h], tax[h], aid[h], paid[h], wallet[h])
        votes.append(dict(home=h, prior=before, info=info, after=after))
    return history, votes


def replay(choices, days, votes):
    dispatch, outcomes, ballots = iter(choices), iter(days), iter(votes)
    calls = []
    for run, rotation in enumerate((0, 1, 2, 0, 0, 0), 1):
        memory = ((), ())
        start = len(calls)
        for arm in ("warm1", "warm2", "base", "shock"):
            if arm != "shock":
                cache = {}
            for policy in (("memory",) if arm.startswith("warm") else POLICIES):
                tag = f"run {run} {arm} {policy}"

                def ask(day, stage, actor, labels, *visible):
                    options = list(labels)
                    i = rotation % len(options)
                    menu = "/".join(options[i:] + options[:i])
                    where = f"{tag} day {day} {stage} {actor}"
                    row = next(dispatch, None)
                    expect(row, where, run=run, arm=arm, policy=policy, day=day,
                           stage=stage, actor=actor, menu=menu)
                    # Only the opening ballot is blind to policy. The cap
                    # itself cannot cause a new call. CSVs cannot prove prompt text.
                    key = day, stage, actor, menu, visible, None if stage == "prior" else policy
                    if key not in cache:
                        expect(row, where, call=len(calls) - start + 1)
                        check_answer(row, where, options)
                        cache[key] = {f: row[f] for f in ANSWER}
                        calls.append(row)
                    else:
                        expect(row, where, **cache[key])
                    return row["pick"]

                history, records = simulate(run, arm, policy, ask, memory)
                for result in history:
                    expect(next(outcomes, None), f"{tag} day {result['day']}",
                           run=run, arm=arm, policy=policy, **result)
                for record in records:
                    expect(next(ballots, None), f"{tag} home {record['home']}",
                           run=run, arm=arm, policy=policy, **record)
                if policy == "memory":
                    memory = tuple(memory[i] + (experience(history, s),) for i, s in enumerate("ns"))
    for name, rows in (("choice", dispatch), ("day", outcomes), ("vote", ballots)):
        require(next(rows, None) is None, f"extra {name}")
    return calls


def test_denials(choices, days, votes):
    count = 0

    def reject(c=choices, d=days, v=votes):
        nonlocal count
        try:
            replay(c, d, v)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    def change(rows, i, **fields):
        return rows[:i] + [dict(rows[i], **fields)] + rows[i + 1:]

    for key, rows in (("c", choices), ("d", days), ("v", votes)):
        reject(**{key: rows[:-1]})
        reject(**{key: rows + rows[:1]})
        for field in rows[0]:
            reject(**{key: change(rows, 0, **{field: "-2"})})
    reject(change(choices, 0, ms="20000"))

    def find(rows, **fields):
        return next(i for i, row in enumerate(rows) if fields.items() <= row.items())

    # Reused calls must match the complete answer, even across policies
    # on the prior ballot. Each later ballot must retain its own evidence.
    for arm, stage in (("base", "prior"), ("shock", "price"), ("shock", "info")):
        i = find(choices, arm=arm, policy="reserve", stage=stage)
        for field in ANSWER:
            options = choices[i]["menu"].split("/") if field == "pick" else ("1", "2")
            reject(change(choices, i, **{field: next(x for x in options if x != choices[i][field])}))
    for arm, stage in (("warm2", "price"), ("base", "price"), ("base", "after")):
        reject(change(choices, find(choices, arm=arm, stage=stage), call="1"))
    reject(change(choices, find(choices, run="5", stage="shop"), menu="north/south/wait"))
    reject(change(choices, find(choices, run="6"), call="2"))
    reject(d=change(days, find(days, arm="shock", day="4"), cap="4"))
    for policy in POLICIES:
        i = find(days, arm="base", policy=policy)
        reject(d=change(days, i, treasury=str(int(days[i]["treasury"]) + 1)))
        for index in range(7):
            parts = days[i]["h0"].split("/")
            parts[index] = "0" if parts[index] != "0" else "1"
            reject(d=change(days, i, h0="/".join(parts)))
    for stage in ("prior", "info", "after"):
        pick = next(x for x in BALLOT if x != votes[0][stage])
        reject(v=change(votes, 0, **{stage: pick}))
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject deliberately corrupted records")
    args = parser.parse_args()
    choices = read("policy-choices.csv", CHOICES)
    days = read("policy-days.csv", DAYS)
    votes = read("policy-votes.csv", VOTES)
    calls = replay(choices, days, votes)
    print(f"{len(days)} days, {len(votes)} ballot records, {len(calls)} calls, {len(choices)-len(calls)} reused")
    if args.test:
        print(test_denials(choices, days, votes), "damaged records rejected")
