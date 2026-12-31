"""Recount elections and rebuild each path's food, cash and debt from choices alone."""
import argparse
from dataclasses import dataclass, replace
from itertools import product

from verify_elections import CHOICES, DAYS as ELECTION_DAYS, VOTES, receipt, winner
from verify_learning import (ANSWER, FIELDS, FORECASTS, ORDERS, PRICES, SHOPS,
                             check_answer, expect, experience, read, require)
from verify_policy import BALLOT, LEVY, OPENING


DAYS = ELECTION_DAYS.replace(",treasury,", ",treasury,bank,")
ELECTED = ("reset", "save", "credit")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, ELECTED + BALLOT) for t in range(1, 5)]
HOMES = range(4)
ZERO = (0,) * 4


@dataclass(frozen=True)
class Accounts:
    wallet: tuple = OPENING
    debt: tuple = ZERO
    cash: tuple = (12, 12)
    stock: tuple = (2, 2)
    treasury: int = 0
    bank: int = 32
    warehouse: int = 28
    wholesale: int = 0
    eaten: int = 0


def opening(term, path, last):
    """Give each path its own pre-tax opening. Repayment precedes any new lending."""
    if term <= 1 or path == "reset":
        return Accounts(bank=32 if term else 0)
    wallet = tuple(last.wallet[h] + OPENING[h] - last.debt[h] for h in HOMES)
    return replace(last, wallet=wallet, debt=ZERO, bank=last.bank + sum(last.debt),
                   warehouse=last.warehouse + 32)


def simulate(run, term, path, policy, ask, memory, start, *, jobs=None, dock=None):
    """Reconstruct one eight-day market. No CSV balances enter this calculation."""
    carry = term > 1 and path != "reset"
    credit = jobs is not None or path in ("credit",) + BALLOT
    tax = LEVY if policy in ("target", "universal") else ZERO
    if jobs is not None:
        tax = jobs.tax
    rate = {"target": (4, 0, 0, 0), "universal": (1,) * 4}.get(policy, ZERO)
    wallet = [start.wallet[h] - tax[h] for h in HOMES]
    stock, cash, debt = list(start.stock), list(start.cash), list(start.debt)
    warehouse, wholesale = start.warehouse, start.wholesale
    treasury, bank = start.treasury + sum(tax), start.bank
    meals, aid, paid = [0] * 4, [0] * 4, [0] * 4
    names = SHOPS[::-1] if run == 5 else SHOPS
    yesterday, history = [(), ()], []
    rates = getattr(dock, "rates", (3, 3))

    def affordable(s):
        return cash[s] // rates[s] if rates[s] else 0

    # The opening replenishment only tops up carried shelves. No day-eight
    # order, forecast or experience from the last term enters management.
    order = [min(max(0, 2 - stock[s]), affordable(s)) if carry else 0 for s in range(2)]
    if hasattr(dock, "refill_orders"):
        order = dock.refill_orders(ask, tuple(order), tuple(cash))
    periods = term if carry else 1
    total = 376 if jobs is not None else (232 if term else 200) + 176 * (periods - 1)
    units = 32 * periods if dock is None else dock.units
    supplier = 0 if dock is None else dock.supplier
    reserve = getattr(dock, "reserve", 0)
    bank_change = 0
    advances = [0] * 4
    for day in range(1, 9):
        cap = 1 if term == 2 and day in (4, 5) else 4
        if day == 1 and not carry:
            cap = 0
        before = stock.copy()
        priority = (day % 2, 1 - day % 2)
        queue = [s for i in range(max(order)) for s in priority if order[s] > i
                 and (jobs is None or i < jobs.capacity[s])]
        delivered = queue[:min(cap, warehouse)]
        arrived = [delivered.count(s) for s in range(2)]
        warehouse -= len(delivered)
        for s in range(2):
            stock[s] += arrived[s]
            cash[s] -= rates[s] * arrived[s]
            wholesale += rates[s] * arrived[s]
        price = tuple(PRICES[ask(day, "price", s, PRICES, stock[s], cash[s],
                                 arrived[s] if day > 1 else 0, yesterday[s], memory[s])]
                      for s in range(2))

        def shop(h, stage):
            funds = wallet[h] + (8 if stage == "loan" else 0)
            offers = {names[s]: (price[s], stock[s]) for s in range(2)
                      if stock[s] and price[s] - discount[h] <= funds}
            if not offers:
                return "budget" if any(stock) else "empty"
            pick = ask(day, stage, h, list(offers) + ["wait"], wallet[h], day - 1 - meals[h],
                       tax[h], discount[h], tuple(offers.items()), debt[h])
            return "wait" if pick == "wait" else SHOPS[names.index(pick)]

        def sell(h, name):
            nonlocal treasury
            s = SHOPS.index(name)
            require(stock[s] > 0 and seller[h] == "none", "stale or duplicate sale")
            seller[h] = name
            stock[s] -= 1
            cash[s] += price[s]
            wallet[h] -= price[s] - discount[h]
            treasury -= discount[h]

        # First choices see the same shelf. Rationed buyers get the next
        # chance in checkout order, before any offer of credit.
        offset = day - 1 + (2 if run == 4 else 0)
        buyers = [(offset + i) % 4 for i in HOMES]
        discount = rate
        if jobs is not None:
            # Reserve before anyone shops. Only sell() debits public cash.
            remaining, discount = treasury, [0] * 4
            for h in buyers:
                if remaining >= rate[h]:
                    remaining -= rate[h]
                    discount[h] = rate[h]
        first = [shop(h, "shop") for h in HOMES]
        retry, seller = ["-"] * 4, ["none"] * 4
        loan, borrowed = ["-"] * 4, [0] * 4
        losers = []
        for h in buyers:
            if first[h] in SHOPS:
                if stock[SHOPS.index(first[h])]:
                    sell(h, first[h])
                else:
                    losers.append(h)
        for h in losers:
            retry[h] = shop(h, "retry")
            if retry[h] in SHOPS:
                sell(h, retry[h])
        for position, h in enumerate(buyers, 1):
            if hasattr(dock, "household_offer"):
                loan[h], principal, due = dock.household_offer(
                    run, day, h, position, ask, bank, price, tuple(stock), wallet[h],
                    day - 1 - meals[h], tax[h], discount[h], debt[h], bool(jobs.loss[h]),
                    first[h], retry[h], seller[h])
            else:
                if (not credit or debt[h] or bank < 8 or not any(stock) or
                        "budget" not in (first[h], retry[h]) or (jobs is not None and jobs.loss[h])):
                    continue
                loan[h] = shop(h, "loan")
                principal, due = 8, 9
            if loan[h] in SHOPS:
                require(not advances[h] and 0 < principal <= bank and due >= principal, "invalid household draw")
                bank -= principal
                wallet[h] += principal
                advances[h] = borrowed[h] = principal
                debt[h] = due
                sell(h, loan[h])

        if hasattr(dock, "settle_bridge"):
            # The bank pays the warehouse directly, after household loans.
            collected, advance, repaid = dock.settle_bridge(day, cash[0], bank, ask)
            # North may regain held savings at the close of this window.
            cash[0] += reserve - dock.reserve - collected - repaid
            reserve = dock.reserve
            wholesale += collected + advance
            bank += repaid - advance
            bank_change += repaid - advance
        elif hasattr(dock, "collect_invoice"):
            collected = dock.collect_invoice(day, cash[0])
            cash[0] -= collected
            wholesale += collected

        result = dict(day=day, cap=cap, warehouse=warehouse, wholesale=wholesale,
                      treasury=treasury, bank=bank)
        for h in HOMES:
            ate = int(seller[h] in SHOPS)
            subsidy = ate * discount[h]
            spent = price[SHOPS.index(seller[h])] - subsidy if ate else 0
            meals[h] += ate
            aid[h] += subsidy
            paid[h] += spent
            result[f"h{h}"] = (f"{first[h]}/{retry[h]}/{seller[h]}/{spent}/{ate}/{wallet[h]}/{subsidy}"
                               f"/{loan[h]}/{borrowed[h]}/{debt[h]}")
        order = [0, 0]
        for s, name in enumerate(SHOPS):
            wanted, sold = first.count(name), seller.count(name)
            forecast = 0
            if day < 8:
                trade = price, wanted, sold, stock[s], cash[s], arrived[s], memory[s]
                forecast = FORECASTS[ask(day, "forecast", s, FORECASTS, trade)]
                limit = min(4, 6 - stock[s], affordable(s))
                if limit and not (s == 0 and getattr(dock, "suspended", False)):
                    menu = list(ORDERS)[:2 if limit <= 2 else 3]
                    pick = ask(day, "order", s, menu, trade, forecast)
                    order[s] = min(ORDERS[pick], limit)
                yesterday[s] = price, wanted, sold, forecast, order[s]
            values = (price[s], forecast, order[s], arrived[s], before[s], stock[s], sold,
                      wanted, cash[s], price[s] * sold)
            result.update((name[0] + "_" + f, value) for f, value in zip(FIELDS, values))

        # Debt is a claim, not new money. Neither unused grants nor bank
        # reserves may silently fund another account.
        require(warehouse + sum(stock) + start.eaten + sum(meals) == units and
                treasury + bank + wholesale + supplier + reserve + sum(cash) + sum(wallet) == total and
                treasury + sum(aid) == start.treasury + sum(tax) and
                bank + sum(advances) == start.bank + bank_change and
                min([treasury, bank, warehouse] + stock + wallet + cash) >= 0 and
                all(wallet[h] + paid[h] + tax[h] == start.wallet[h] + advances[h] for h in HOMES),
                f"run {run} term {term} {path} day {day}: conservation failed")
        history.append(result)
    return history, Accounts(tuple(wallet), tuple(debt), tuple(cash), tuple(stock),
                             treasury, bank, warehouse, wholesale, start.eaten + sum(meals))


def replay(choices, days, votes):
    def rows(records, schema):
        fields = set(schema.split(","))
        for i, record in enumerate(records, 2):
            require(isinstance(record, dict) and record.keys() == fields and
                    all(isinstance(x, str) for x in record.values()), f"malformed row {i}")
            yield record

    dispatch, outcomes, ballots = rows(choices, CHOICES), rows(days, DAYS), rows(votes, VOTES)
    calls = []
    for run, rotation in enumerate((0, 1, 2, 0, 0, 0), 1):
        first_call = len(calls)
        memory, previous = ((), ()), {}
        for term, paths in ROUNDS:
            cache = {}
            for path in paths:
                tag = f"run {run} term {term} {path}"
                incumbent, last, closing = previous.get(path, ("-", (), None))
                start = opening(term, path, closing)

                def take(day, stage, actor, labels, context, *visible):
                    options = list(labels)
                    i = rotation % len(options)
                    menu = "/".join(options[i:] + options[:i])
                    where = f"{tag} day {day} {stage} {actor}"
                    row = next(dispatch, None)
                    expect(row, where, run=run, term=term, path=path, day=day,
                           stage=stage, actor=actor, menu=menu)
                    # Match the information seen by this actor. Path, bank,
                    # warehouse, and other homes' balances are never keys.
                    # This checks reuse, not the model's actual prompt text.
                    key = day, stage, actor, menu, context, visible
                    if key in cache:
                        expect(row, where, **cache[key])
                    else:
                        expect(row, where, call=len(calls) - first_call + 1)
                        check_answer(row, where, options)
                        cache[key] = {f: row[f] for f in ANSWER}
                        calls.append(row)
                    return row

                policy = path if term else "memory"
                if path in ELECTED:
                    source = "prior" if term == 1 else "after"
                    polls = []
                    for h in HOMES:
                        results = receipt(last, incumbent, h) if last else ()
                        if last and path != "reset":
                            results += (closing.debt[h], start.wallet[h], start.treasury)
                        row = take(0 if term == 1 else 8, source, h, BALLOT, incumbent,
                                   OPENING[h], LEVY[h], *results)
                        expect(next(ballots, None), f"{tag} home {h}", run=run, term=term,
                               path=path, home=h, source=source, incumbent=incumbent,
                               pick=row["pick"], call=row["call"])
                        polls.append(row)
                    policy = winner([r["pick"] for r in polls], term)
                    for row in polls:
                        expect(row, f"{tag} ballot {row['actor']}", policy=policy)

                def ask(day, stage, actor, labels, *visible):
                    row = take(day, stage, actor, labels, policy, *visible)
                    expect(row, f"{tag} day {day} {stage} {actor}", policy=policy)
                    return row["pick"]

                history, closing = simulate(run, term, path, policy, ask, memory, start)
                for day in history:
                    expect(next(outcomes, None), f"{tag} day {day['day']}",
                           run=run, term=term, path=path, policy=policy, **day)
                if not term:
                    memory = tuple(memory[i] + (experience(history, s),) for i, s in enumerate("ns"))
                else:
                    previous[path] = policy, history, closing
    for name, stream in (("choice", dispatch), ("day", outcomes), ("vote", ballots)):
        require(next(stream, None) is None, f"extra {name}")
    return calls


def test_rules():
    """Exercise ties and credit even when no model ballot ties or loan is taken."""
    for picks in product(BALLOT, repeat=4):
        leaders = [p for p in BALLOT if picks.count(p) >= 2]
        for term, chair in enumerate(picks, 1):
            expected = leaders[0] if len(leaders) == 1 else chair
            require(winner(picks, term) == expected, f"wrong winner for {picks} in term {term}")

    def buy(day, stage, actor, labels, *visible):
        return {"price": "eight", "forecast": "two", "order": "regular"}.get(stage, list(labels)[0])

    memory = ((), ())
    days, last = simulate(1, 1, "credit", "none", buy, memory, Accounts())
    # At eight credits the four homes exhaust their incomes on days 4–7.
    # One extra meal each, never two. Interest arrives only at next opening.
    require([r["bank"] for r in days] == [32] * 4 + [24, 16, 8, 0] and
            days[4]["h0"] == "budget/-/south/8/1/0/0/south/8/9" and
            days[5]["h0"] == "budget/-/none/0/0/0/0/-/0/9" and
            last.debt == (9,) * 4 and last.eaten == 26, "incorrect loan timing")
    start = opening(2, "credit", last)
    require(start == Accounts((23, 31, 39, 47), ZERO, (90, 58), (1, 5), 0, 36, 32, 84, 26),
            "incorrect carry or repayment")
    days, _ = simulate(1, 2, "credit", "target", buy, memory, start)
    require(days[0]["n_in"] == 1 and days[0]["s_in"] == 0 and days[0]["wholesale"] == 87 and
            days[0]["treasury"] == 28 and days[0]["h1"].split("/")[5] == "19",
            "carried stock, tax or repaid wallet changed")
    require(opening(2, "reset", last) == Accounts(), "leak into reset")
    _, saved = simulate(1, 1, "save", "none", buy, memory, Accounts())
    require(saved.eaten == 22 and saved.debt == ZERO and saved.bank == 32, "leak into savings")

    # Hold total funds constant, but leave the bank one credit short.
    # A public balance may not cover a private advance.
    _, limited = simulate(1, 1, "credit", "none", buy, memory, Accounts(bank=7, treasury=25))
    require(limited == replace(saved, bank=7, treasury=25), "used treasury to fund private loan")

    def retry(day, stage, actor, labels, *visible):
        if stage == "price" and actor == 0:
            return "four"
        if stage == "retry" and actor == 3:
            return "wait"
        return buy(day, stage, actor, labels, *visible)

    # A lost cheap offer can leave a buyer priced out. A voluntary wait
    # cannot. Redistribute opening money for this boundary case only.
    days, _ = simulate(1, 1, "credit", "none", retry, memory, Accounts(wallet=(32, 40, 6, 98)))
    require(days[0]["h2"] == "north/budget/south/8/1/6/0/south/8/9" and
            days[0]["h3"] == "north/wait/none/0/0/98/0/-/0/0", "wrong retry eligibility")

    def decline(day, stage, actor, labels, *visible):
        return "wait" if stage == "loan" else buy(day, stage, actor, labels, *visible)

    days, closing = simulate(1, 1, "credit", "none", decline, memory, Accounts())
    require(closing == saved and days[4]["h0"] == "budget/-/none/0/0/0/0/wait/0/0",
            "declining credit changed accounts")


def test_denials(choices, days, votes):
    test_rules()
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

    def find(rows, **fields):
        return next(i for i, row in enumerate(rows) if fields.items() <= row.items())

    def other(value, options=BALLOT):
        return next(x for x in options if x != value)

    for key, rows in (("c", choices), ("d", days), ("v", votes)):
        reject(**{key: rows[:-1]})
        reject(**{key: rows + rows[:1]})
        reject(**{key: change(rows, 0, extra="0")})
        reject(**{key: change(rows, 0, run=None)})
        for field in rows[0]:
            reject(**{key: change(rows, 0, **{field: "-2"})})

    first = find(choices, path="reset")
    false = other(choices[first]["policy"])

    def forge(rows):
        return [dict(r, policy=false) if (r["run"], r["term"], r["path"]) ==
                ("1", "1", "reset") else r for r in rows]

    reject(forge(choices), forge(days))
    early = choices.copy()
    early[first + 3], early[first + 4] = early[first + 4], early[first + 3]
    reject(early)
    for fields in (dict(pick="reserve"), dict(ms="20000"), dict(input="-1", output="1"), dict(call="1")):
        reject(change(choices, first, **fields))
    for path in ELECTED:
        i = find(votes, path=path, source="after")
        reject(v=change(votes, i, incumbent=other(votes[i]["incumbent"])))
        reject(v=change(votes, i, pick=other(votes[i]["pick"])))
        reject(change(choices, find(choices, stage="after", path=path), day="0"))

    # Identical first-term inputs must share complete answers. No replies
    # can cross term, warm-up or run boundaries.
    for stage in ("prior", "price", "shop", "forecast", "order"):
        i = find(choices, path="save", term="1", stage=stage)
        for field in ANSWER:
            options = choices[i]["menu"].split("/") if field == "pick" else ("1", "2")
            reject(change(choices, i, **{field: other(choices[i][field], options)}))
    for path, term in (("warm2", "0"), ("reset", "1"), ("reset", "2")):
        reject(change(choices, find(choices, path=path, term=term, stage="price"), call="1"))
    reject(change(choices, find(choices, run="6"), call="2"))
    reject(change(choices, find(choices, run="5", stage="shop"), menu="north/south/wait"))
    reject(d=change(days, find(days, term="2", day="4"), cap="4"))
    reject(d=change(days, find(days, term="3", day="5"), cap="1"))
    for path in ELECTED + BALLOT:
        i = find(days, path=path, term="2")
        for key in ("n_open", "s_in", "n_cash", "wholesale", "warehouse", "bank", "treasury"):
            reject(d=change(days, i, **{key: str(int(days[i][key]) + 1)}))
        # A transfer that preserves aggregate cash can still falsify repayment.
        reject(d=change(days, i, treasury=str(int(days[i]["treasury"]) + 1),
                        bank=str(int(days[i]["bank"]) - 1)))
        for j in (5, 7, 8, 9):
            parts = days[i]["h0"].split("/")
            parts[j] = other(parts[j], ("-", "wait")) if j == 7 else str(int(parts[j]) + 1)
            reject(d=change(days, i, h0="/".join(parts)))

    # Do not require a particular model to use credit.
    for i, row in enumerate(choices):
        if row["stage"] == "loan":
            reject(choices[:i] + choices[i + 1:])
            reject(choices[:i] + choices[i:i + 1] + choices[i:])
            reject(change(choices, i, pick=other(row["pick"], row["menu"].split("/"))))
            break
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also check rules and reject damaged evidence")
    args = parser.parse_args()
    choices = read("wealth-choices.csv", CHOICES)
    days = read("wealth-days.csv", DAYS)
    votes = read("wealth-votes.csv", VOTES)
    calls = replay(choices, days, votes)
    print(f"{len(days)} days, {len(votes)} ballots, {len(calls)} calls, {len(choices)-len(calls)} reused")
    if args.test:
        print(test_denials(choices, days, votes), "damaged records rejected")
