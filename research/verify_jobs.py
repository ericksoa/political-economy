"""Reconstruct hiring, wages, investment, ballots and food accounts from choices."""
import argparse
from dataclasses import dataclass, replace

from verify_elections import winner
from verify_learning import ANSWER, SHOPS, check_answer, expect, experience, read, require
from verify_policy import BALLOT, LEVY
from verify_wealth import Accounts, CHOICES, DAYS, HOMES, VOTES, ZERO, simulate


WORKERS = "run,term,path,home,opening,employer,wage,cut,repay,loss,tax"
FIRMS = "run,term,path,shop,slots,staff,machine,capex,capacity,payroll"
TALKS = "run,term,path,home,shop,offer,reply,response,final,wage"
PATHS = ("jobs", "invest", "forced", "full")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
OPEN = Accounts(wallet=(8, 12, 16, 20), cash=(144, 144))
OFFERS = {"low": 24, "standard": 32, "high": 40}
FILES = {"choices": CHOICES, "days": DAYS, "votes": VOTES,
         "workers": WORKERS, "firms": FIRMS, "talks": TALKS}


@dataclass(frozen=True)
class Employment:
    employer: tuple = ("none",) * 4
    machine: tuple = (0, 0)
    capacity: tuple = (1, 1)
    loss: tuple = ZERO
    tax: tuple = ZERO


def payroll(run, term, path, policy, ask, start, prior, *, dock=None):
    """Settle employment and debt. The daily market will collect the capped taxes."""
    if hasattr(dock, "before_staffing"):
        start = dock.before_staffing(term, ask, start)
    elif hasattr(dock, "negotiate_prices"):
        dock.negotiate_prices(term, ask)
    tills = list(start.cash)
    slots, capex, staff = [0, 0], [0, 0], [0, 0]
    machine = list(prior.machine)
    employer, wage, cut = ["none"] * 4, [0] * 4, [0] * 4
    talks = []
    for s in range(2):
        if term >= 2 and not machine[s] and tills[s] >= 30:
            buy = path == "forced" and term == 2
            if path == "invest":
                buy = ask(0, "machine", s, ("invest", "retain")) == "invest"
            if buy:
                machine[s], capex[s] = 1, 24
                tills[s] -= capex[s]
        limit = max(0, min(2, (tills[s] - 6) // 24))
        if limit and term > 1 and path != "full":
            sizes = ("zero", "one", "two")[:limit + 1]
            slots[s] = sizes.index(ask(0, "staff", s, sizes))
        else:
            slots[s] = limit

    def negotiate(s, h):
        # Protect six working credits and a minimum wage for each other vacancy.
        ceiling = tills[s] - 6 - 24 * (slots[s] - staff[s] - 1)
        options = [label for label in OFFERS if OFFERS[label] <= ceiling]
        require(options and employer[h] == "none", "unfunded or duplicate job")
        actor = 4 * s + h
        offer = OFFERS[ask(0, "offer", actor, options)] if len(options) > 1 else 24
        reply = ask(0, "reply", actor, ("accept", "counter", "leave"))
        response = final = "-"
        pay = offer if reply == "accept" else 0
        if reply == "counter":
            response = (ask(0, "response", actor, ("match", "stand"))
                        if offer + 8 <= ceiling else "stand")
            if response == "match":
                pay = offer + 8
            else:
                final = ask(0, "final", actor, ("accept", "leave"))
                if final == "accept":
                    pay = offer
        talks.append(dict(home=h, shop=SHOPS[s], offer=offer, reply=reply,
                          response=response, final=final, wage=pay))
        if pay:
            employer[h], wage[h] = SHOPS[s], pay
            staff[s] += 1
            tills[s] -= pay

    order = (0, 1) if term % 2 else (1, 0)
    homes = [(term - 1 + (2 if run == 4 else 0) + h) % 4 for h in HOMES]
    # Both firms finish renewals before either can poach a former worker.
    for s in order:
        old = [h for h in homes if prior.employer[h] == SHOPS[s]]
        for h in old[:slots[s]]:
            negotiate(s, h)
        for h in old[slots[s]:]:
            cut[h] = 1
    for s in order:
        for h in homes:
            if staff[s] == slots[s]:
                break
            if employer[h] == "none" and prior.employer[h] != SHOPS[s]:
                negotiate(s, h)

    opening = start.wallet
    supplier = 0
    if dock is not None:
        start = dock.settle(term, ask, start, homes, employer, wage)
        supplier = dock.supplier
    earned = [start.wallet[h] + wage[h] for h in HOMES]
    if hasattr(dock, "household_repayment"):
        repay = [dock.household_repayment(term, h, earned[h], start.debt[h]) for h in HOMES]
    else:
        repay = [min(earned[h], start.debt[h]) for h in HOMES]
    loss = tuple(start.debt[h] - repay[h] for h in HOMES)
    wallet = tuple(earned[h] - repay[h] for h in HOMES)
    tax = tuple(min(wallet[h], LEVY[h]) for h in HOMES) if policy != "none" else ZERO
    capacity = tuple(min(4, 1 + staff[s] * (1 + machine[s])) for s in range(2))
    jobs = Employment(tuple(employer), tuple(machine), capacity, loss, tax)
    funded = replace(start, wallet=wallet, debt=ZERO, cash=tuple(tills),
                     bank=start.bank + sum(repay), wholesale=start.wholesale + sum(capex))
    workers = [dict(home=h, opening=opening[h], employer=employer[h], wage=wage[h],
                    cut=cut[h], repay=repay[h], loss=loss[h], tax=tax[h]) for h in HOMES]
    firms = []
    for s, name in enumerate(SHOPS):
        paid = sum(wage[h] for h in HOMES if employer[h] == name)
        require(staff[s] == employer.count(name) <= slots[s] and
                paid + capex[s] + tills[s] == start.cash[s] and tills[s] >= min(6, start.cash[s]),
                f"{name}: payroll does not reconcile")
        firms.append(dict(shop=name, slots=slots[s], staff=staff[s], machine=machine[s],
                          capex=capex[s], capacity=capacity[s], payroll=paid))
    reserve = getattr(dock, "reserve", 0)
    require(sum(wallet) + sum(tills) + funded.wholesale + supplier + funded.treasury + funded.bank + reserve == 376 and
            sum(repay) + sum(loss) == sum(start.debt), "opening cash or claims do not reconcile")
    return funded, jobs, workers, firms, talks


def replay(choices, days, votes, workers, firms, talks):
    records = dict(choices=choices, days=days, votes=votes, workers=workers, firms=firms, talks=talks)
    return replay_series(records, FILES, ROUNDS)


def replay_series(records, schemas, rounds, dock_factory=None):
    def rows(name, records):
        fields = set(schemas[name].split(","))
        for i, record in enumerate(records, 2):
            require(isinstance(record, dict) and record.keys() == fields and
                    all(isinstance(x, str) for x in record.values()), f"{name}: malformed row {i}")
            yield record

    streams = {name: rows(name, records[name]) for name in schemas}
    calls = []
    for run, rotation in enumerate((0, 1, 2, 0, 0, 0), 1):
        first = len(calls)
        memory, previous, common, docks = ((), ()), {}, {}, {}
        for term, paths in rounds:
            for path in paths:
                tag = f"run {run} term {term} {path}"
                index = dict(run=run, term=term, path=path)
                reuse = term == 1 and path != paths[0]
                if term == 1 and dock_factory is not None:
                    docks[path] = dock_factory(path)
                dock = docks.get(path)
                step = 0

                def take(day, stage, actor, labels):
                    nonlocal step
                    options = list(labels)
                    i = rotation % len(options)
                    menu = "/".join(options[i:] + options[:i])
                    where = f"{tag} day {day} {stage} {actor}"
                    row = next(streams["choices"], None)
                    expect(row, where, **index, day=day, stage=stage, actor=actor, menu=menu)
                    # Only the common first term is shared. Check the entire
                    # sequence, not just agreement of the eventual balances.
                    key = step, day, stage, actor, menu
                    if reuse:
                        require(key in common, f"{where}: departed from common term")
                        expect(row, where, **common[key])
                    else:
                        expect(row, where, call=len(calls) - first + 1)
                        check_answer(row, where, options)
                        calls.append(row)
                        if term == 1:
                            common[key] = {f: row[f] for f in ANSWER}
                    step += 1
                    return row

                def ask(day, stage, actor, labels, *visible):
                    row = take(day, stage, actor, labels)
                    expect(row, f"{tag} day {day} {stage} {actor}", policy=policy)
                    return row["pick"]

                policy, start, jobs = "memory", Accounts(bank=0), None
                if term:
                    opening = getattr(dock, "opening", OPEN)
                    incumbent, closing, prior = previous.get(path, ("-", opening, Employment()))
                    start = closing
                    if term > 1 and dock is None:
                        start = replace(closing, warehouse=closing.warehouse + 32)
                    source = "after" if term > 1 else "prior"
                    polls = []
                    for h in HOMES:
                        row = take(8 if term > 1 else 0, source, h, BALLOT)
                        expect(next(streams["votes"], None), f"{tag} vote {h}", **index, home=h,
                               incumbent=incumbent, source=source, pick=row["pick"], call=row["call"])
                        polls.append(row)
                    policy = winner([r["pick"] for r in polls], term)
                    for row in polls:
                        expect(row, f"{tag} ballot {row['actor']}", policy=policy)
                    start, jobs, homes, shops, deals = payroll(run, term, path, policy, ask, start, prior,
                                                              dock=dock)
                    for name, ledger in (("workers", homes), ("firms", shops), ("talks", deals)):
                        for i, record in enumerate(ledger):
                            expect(next(streams[name], None), f"{tag} {name} {i}", **index, **record)

                history, closing = simulate(run, term, path, policy, ask, memory, start, jobs=jobs, dock=dock)
                require(not reuse or step == len(common), f"{tag}: incomplete shared term")
                for day in history:
                    expect(next(streams["days"], None), f"{tag} day {day['day']}",
                           **index, policy=policy, **day)
                if term:
                    if dock is not None:
                        expect(next(streams["flows"], None), f"{tag} flows", **index,
                               **dock.finish(history, closing))
                    previous[path] = policy, closing, jobs
                else:
                    memory = tuple(memory[i] + (experience(history, s),) for i, s in enumerate("ns"))
    for name, stream in streams.items():
        require(next(stream, None) is None, f"extra {name}")
    return calls


def test_rules():
    """Boundary cases independent of which offers, votes or loans the model chooses."""
    def decide(day, stage, actor, labels, *visible):
        if stage == "order":
            return labels[-1]
        return {"staff": "one", "offer": "high", "reply": "counter", "response": "match",
                "final": "accept", "price": "eight"}.get(stage, list(labels)[0])

    funded, old, _, firms, deals = payroll(1, 1, "jobs", "none", decide, OPEN, Employment())
    require(old.employer == ("north", "north", "south", "south") and funded.cash == (48, 48) and
            funded.wallet == (56, 60, 64, 68) and all(s["payroll"] == 96 for s in firms) and
            all(t["wage"] == 48 and t["final"] == "-" for t in deals), "unsettled counteroffer")

    def tight(day, stage, actor, labels):
        require(stage in ("reply", "final"), "asked for an unfunded bid")
        return "counter" if stage == "reply" else "leave" if actor == 0 else "accept"

    scarce = replace(OPEN, cash=(54, 6), wholesale=228)
    funded, _, _, _, deals = payroll(1, 1, "jobs", "none", tight, scarce, Employment())
    require(funded.cash == (6, 6) and funded.wallet == (8, 36, 40, 20) and
            [t["wage"] for t in deals] == [0, 24, 24] and all(t["response"] == "stand" for t in deals),
            "failed to protect the final vacancy or released a wage after refusal")

    def renew(day, stage, actor, labels):
        if stage == "reply":
            return "leave" if actor == 6 else "accept"
        return "one" if stage == "staff" else labels[0]

    funded, jobs, homes, _, deals = payroll(1, 2, "forced", "none", renew, OPEN, old)
    require([(t["shop"], t["home"]) for t in deals] == [("south", 2), ("north", 1), ("south", 0)]
            and [h["cut"] for h in homes] == [1, 0, 0, 1]
            and jobs.employer == ("south", "north", "none", "none")
            and jobs.capacity == (3, 3) and funded.cash == (96, 96) and funded.wholesale == 48,
            "renewal priority, cuts or rehiring changed")
    for path in ("forced", "invest"):
        again, carried, _, firms, _ = payroll(1, 3, path, "none", renew, funded, jobs)
        require(carried.machine == (1, 1) and again.wholesale == 48 and not any(s["capex"] for s in firms),
                "lost or repurchased machine")
    _, manual, _, _, _ = payroll(1, 3, "forced", "none", renew, OPEN, old)
    require(manual.machine == (0, 0), "forced purchase outside term two")

    def idle(day, stage, actor, labels, *visible):
        return "zero" if stage == "staff" else decide(day, stage, actor, labels, *visible)

    # No wages. Two partial recoveries and two in full. Only the latter
    # two households may borrow. Their day-one tickets were not funded.
    due = replace(OPEN, wallet=(5, 6, 9, 11), debt=(9,) * 4, bank=0, wholesale=57, warehouse=60)
    start, jobs, homes, _, _ = payroll(1, 2, "jobs", "universal", idle, due, old)
    require([h["repay"] for h in homes] == [5, 6, 9, 9] and jobs.loss == (4, 3, 0, 0)
            and start.bank == 29 and start.wallet == (0, 0, 0, 2) and jobs.tax == (0, 0, 0, 2),
            "incorrect recoveries, write-off or tax")
    days, closing = simulate(1, 2, "jobs", "universal", idle, ((), ()), start, jobs=jobs)
    require(closing.debt == (0, 0, 9, 9) and days[0]["bank"] == 13 and days[0]["treasury"] == 2
            and days[0]["n_order"] == days[0]["s_order"] == 4
            and days[1]["n_in"] == days[1]["s_in"] == 1, "bad credit block, aid or handling limit")
    empty = replace(start, stock=(0, 0), eaten=4)
    days, _ = simulate(1, 2, "jobs", "universal", idle, ((), ()), empty, jobs=jobs)
    require(days[0]["n_in"] == days[0]["s_in"] == 1, "opening refill bypassed handling limit")
    start, jobs, _, _, _ = payroll(1, 2, "full", "universal", decide, due, old)
    require(start.bank == 36 and jobs.loss == ZERO and jobs.tax == LEVY, "debt settled before wages")

    # Only one universal discount remains. The first home waits, and only
    # gets another affordable offer when priority returns four days later.
    def wait(day, stage, actor, labels, *visible):
        if stage == "shop" and day == 1:
            return "wait"
        return decide(day, stage, actor, labels, *visible)

    poor = replace(OPEN, wallet=(7, 0, 0, 0), treasury=1, bank=0, wholesale=80)
    days, _ = simulate(1, 1, "jobs", "universal", wait, ((), ()), poor, jobs=Employment())
    require([day["treasury"] for day in days] == [1] * 4 + [0] * 4 and
            days[4]["h0"] == "north/-/north/7/1/0/1/-/0/0", "unused discount debited or misallocated")
    days, _ = simulate(4, 1, "jobs", "universal", wait, ((), ()), poor, jobs=Employment())
    require(days[2]["treasury"] == 0, "ticket rotation ignored queue control")
    days, _ = simulate(1, 1, "jobs", "target", decide, ((), ()), poor, jobs=Employment())
    require(all(day["treasury"] == 1 for day in days), "partial targeted grant")


def test_denials(choices, days, votes, workers, firms, talks):
    test_rules()
    data = dict(choices=choices, days=days, votes=votes, workers=workers, firms=firms, talks=talks)
    return reject_damaged(data, replay, PATHS)


def reject_damaged(data, replay, paths):
    choices, days, votes = data["choices"], data["days"], data["votes"]
    workers, firms = data["workers"], data["firms"]
    count = 0

    def reject(**changes):
        nonlocal count
        try:
            replay(**{**data, **changes})
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    def change(rows, i, **fields):
        return rows[:i] + [dict(rows[i], **fields)] + rows[i + 1:]

    def find(rows, **fields):
        return next(i for i, row in enumerate(rows) if fields.items() <= row.items())

    for name, rows in data.items():
        reject(**{name: rows[:-1]})
        reject(**{name: rows + rows[:1]})
        reject(**{name: [rows[1], rows[0]] + rows[2:]})
        reject(**{name: change(rows, 0, extra="0")})
        reject(**{name: change(rows, 0, run=None)})
        for field in rows[0]:
            reject(**{name: change(rows, 0, **{field: "-2"})})

    i = find(choices, term="1", path=paths[1], stage="reply")
    for field in ANSWER:
        options = choices[i]["menu"].split("/") if field == "pick" else ("1", "2")
        reject(choices=change(choices, i, **{field: next(v for v in options if v != choices[i][field])}))
    for fields in (dict(ms="20000"), dict(input="-1", output="0"), dict(pick="invalid")):
        reject(choices=change(choices, 0, **fields))
    reject(choices=change(choices, find(choices, path="warm2"), call="1"))
    reject(choices=change(choices, find(choices, run="6"), call="2"))
    for path in paths:
        i = find(choices, path=path, term="2", stage="after")
        reject(choices=change(choices, i, call=choices[find(choices, path=path, term="1")]["call"]))
        reject(votes=change(votes, find(votes, path=path, term="2"), incumbent="-"))
        i = find(days, path=path, term="2", day="4")
        reject(days=change(days, i, cap="4"))
        reject(days=change(days, i, treasury=str(int(days[i]["treasury"]) + 1),
                            bank=str(int(days[i]["bank"]) - 1)))
        i = find(workers, path=path, term="2")
        for field in ("opening", "wage", "tax", "repay", "loss"):
            reject(workers=change(workers, i, **{field: str(int(workers[i][field]) + 1)}))
        i = find(firms, path=path, term="2")
        reject(firms=change(firms, i, machine=str(1 - int(firms[i]["machine"]))))
        reject(firms=change(firms, i, capex="0" if firms[i]["capex"] == "24" else "24"))
    # Flipping a branch with a legal alternative must invalidate the later
    # requests or settlements, even when the reported answer is well formed.
    for stage in ("machine", "staff", "offer", "reply", "response", "final", "loan", "dock"):
        i = next((i for i, r in enumerate(choices) if r["stage"] == stage and r["term"] != "1"), None)
        if i is not None:
            pick = next(v for v in choices[i]["menu"].split("/") if v != choices[i]["pick"])
            reject(choices=change(choices, i, pick=pick))
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check edge cases and reject damaged records")
    args = parser.parse_args()
    records = {name: read(f"jobs-{name}.csv", header) for name, header in FILES.items()}
    calls = replay(**records)
    print(f"{len(records['days'])} days, {len(records['votes'])} ballots, {len(records['talks'])} talks, "
          f"{len(calls)} calls, {len(records['choices']) - len(calls)} reused")
    if args.test:
        print(test_denials(**records), "damaged records rejected")
