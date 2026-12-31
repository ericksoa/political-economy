"""Reconstruct each refill from the pre-bid books, post-payroll affordability and actual arrivals."""
import argparse
from dataclasses import replace

from verify_wholesale import (CHOICES, CONTRACTS, DAYS, FILES as WHOLESALE_FILES, FIRMS, FLOWS,
                              LOTS, OPEN as ORIGINAL, SHOPS, TALKS, VOTES, WORKERS,
                              Dock as WholesaleDock, Employment, Lot, expect, payroll, read,
                              reject_damaged, replay_contracts, require, simulate)


OPENINGS = ("run,term,path,shop,cash,stock,ask,accept_max,counter_max,rate,postpay,limit,"
            "choice,requested,received,paid")
FILES = dict(WHOLESALE_FILES, openings=OPENINGS)
PATHS = ("prose", "fields", "request", "costed", "choose", "budget")
OPTIONAL = ("choose", "budget")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
OPEN = replace(ORIGINAL, cash=(137, 121), wholesale=30)


class Dock(WholesaleDock):
    opening = OPEN
    counters = PATHS
    expensive = ()
    optional = OPTIONAL

    def __init__(self, path):
        super().__init__(path)
        self.openings = {}

    def settle(self, term, ask, start, queue, employer, wage):
        self.before = start
        return super().settle(term, ask, start, queue, employer, wage)

    def refill_orders(self, ask, limits, postpay):
        # Limits use cash after payroll. Neither the dock's inventory nor a
        # shop's handling limit is visible in the menu. Collect both requests
        # before allocating a single unit or making any payment.
        records = []
        for s, contract in enumerate(self.contracts[self.term]):
            cash, stock = self.before.cash[s], self.before.stock[s]
            quote, limit = contract["quote"], limits[s]

            def exposure(price):
                if self.term == 1 or price <= 0:
                    return 0
                return min(max(0, 2 - stock), cash // price) * price

            require(limit == contract["requested"], "post-payroll opening limit disagrees with contract")
            choice, requested = ("auto" if limit else "none"), limit
            if limit and self.path in self.optional:
                labels = ("skip", "one", "two")[:limit + 1]
                choice = ask(1, "opening", s, labels)
                requested = labels.index(choice)
            contract["requested"] = requested
            records.append(dict(shop=SHOPS[s], cash=cash, stock=stock, ask=quote,
                                accept_max=exposure(quote), counter_max=exposure(quote - 1),
                                rate=contract["rate"], postpay=postpay[s], limit=limit,
                                choice=choice, requested=requested))
        self.openings[self.term] = records
        return [r["requested"] for r in records]

    def finish(self, history, closing):
        first = history[0]
        for prefix, row in zip("ns", self.openings[self.term]):
            received = first[prefix + "_in"]
            paid = received * row["rate"]
            collected = getattr(self, "day1_collection", 0) if prefix == "n" else 0
            require(0 <= received <= row["requested"] <= row["limit"] and
                    first[prefix + "_open"] == row["stock"] and
                    first[prefix + "_cash"] == row["postpay"] - paid + first[prefix + "_revenue"] - collected,
                    "opening shipment or retail cash mismatch")
            row.update(received=received, paid=paid)
        return super().finish(history, closing)


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings):
    records = dict(choices=choices, days=days, votes=votes, workers=workers,
                   firms=firms, talks=talks, flows=flows)
    calls, _ = replay_openings(records, lots, contracts, openings, ROUNDS, Dock)
    return calls


def replay_openings(records, lots, contracts, openings, rounds, factory):
    runs = []

    def create(path):
        if not runs or runs[-1][0].path == path:
            runs.append([])
        dock = factory(path)
        runs[-1].append(dock)
        return dock

    calls = replay_contracts(records, lots, contracts, rounds, create)
    stream = iter(openings)
    fields = set(OPENINGS.split(","))
    for run, docks in enumerate(runs, 1):
        for term in range(1, 5):
            for dock in docks:
                for record in dock.openings[term]:
                    tag = f"run {run} term {term} {dock.path} {record['shop']} opening"
                    row = next(stream, None)
                    require(isinstance(row, dict) and row.keys() == fields and
                            all(isinstance(x, str) for x in row.values()), f"{tag}: missing or malformed")
                    expect(row, tag, run=run, term=term, path=dock.path, **record)
    require(next(stream, None) is None, "extra opening")
    return calls, runs


def load():
    records = {name: read(f"refill-{name}.csv", schema) for name, schema in FILES.items()}
    return records, replay(**records)


def test_rules():
    """Exercise a binding cash limit, a refusal, a short shipment and an empty dock."""
    def trial(path, free=0, stock=(0, 0), cash=(36, 37), staff="one", plan="one",
              bids=("counter", "accept"), answer="match", opening=("two", "one"), term=2):
        dock = Dock(path)
        start = OPEN
        if term > 1:
            dock.stock = [Lot(1, -1, free, 0)] if free else []
            wholesale = OPEN.wholesale + 3 * (28 - free)
            # Redistribute only the cash needed to test exact affordability.
            wallet = (8, 12, 16, 376 - wholesale - sum(cash) - 32 - 36)
            start = replace(OPEN, cash=cash, stock=stock, wallet=wallet, wholesale=wholesale,
                            warehouse=free, eaten=32 - free - sum(stock))
        calls = []

        def ask(day, stage, actor, labels, *visible):
            calls.append((day, stage, actor, tuple(labels)))
            pick = {"quote": "seven", "bid": bids, "answer": answer, "staff": staff, "plan": plan,
                    "opening": opening}.get(stage, list(labels)[0])
            if isinstance(pick, tuple):
                pick = pick[actor]
            require(pick in labels, f"unavailable {stage} choice")
            return pick

        funded, jobs, _, _, _ = payroll(1, term, path, "none", ask, start, Employment(), dock=dock)
        days, closing = simulate(1, term, path, "none", ask, ((), ()), funded, jobs=jobs, dock=dock)
        flow = dock.finish(days, closing)
        first = [q for q in calls if q[0] == 1]
        prompts = [q for q in calls if q[1] == "opening"]
        require(first[:len(prompts)] == prompts and first[len(prompts)][1] == "price",
                "refill choice after a day-one quote")
        return dock.openings[term], prompts, flow

    for path in PATHS:
        (n, s), prompts, flow = trial(path, term=1)
        require((n["cash"], s["cash"], flow["opening"]) == (137, 121, 30)
                and not prompts and all(r["choice"] == "none" and not r["accept_max"]
                                        and not r["counter_max"] and not r["paid"] for r in (n, s)),
                "opening books or common first term changed")
        (n, s), prompts, flow = trial(path)
        expected = [(1, "opening", 0, ("skip", "one", "two")), (1, "opening", 1, ("skip", "one"))]
        require(prompts == (expected if path in OPTIONAL else []) and
                [n["choice"], s["choice"]] == (["two", "one"] if path in OPTIONAL else ["auto", "auto"]),
                "incorrect opening menus, actors or order")
        require((s["cash"], s["accept_max"], s["counter_max"], s["postpay"], s["limit"]) ==
                (37, 14, 12, 13, 1) and n["paid"] == 12 and s["paid"] == 7 and flow["receipts"] == 19,
                "pre-payroll exposure confused with actual rate or payment")

    for path in OPTIONAL:
        (n, s), _, _ = trial(path, opening=("skip", "one"))
        require(n["limit"] == 2 and n["requested"] == n["received"] == n["paid"] == 0
                and s["paid"] == 7, "skipped request moved money")
        (n, s), prompts, _ = trial(path, free=1, staff="zero", plan="zero", opening=("two", "two"))
        require(len(prompts) == 2 and n["requested"] == s["requested"] == 2
                and n["received"] == n["paid"] == 0 and s["received"] == 1 and s["paid"] == 7,
                "requests saw rationing or wrong recipient got the last unit")
        (n, s), prompts, _ = trial(path, plan="zero")
        require(len(prompts) == 2 and n["requested"] + s["requested"] == 3 and not n["paid"] + s["paid"],
                "empty warehouse suppressed a question or collected a payment")
        (n, s), prompts, _ = trial(path, bids=("counter", "reject"), answer="decline")
        require(not prompts and all(r["choice"] == "none" and r["rate"] == 0 and r["accept_max"] == 14
                                    for r in (n, s)), "refused offer received a refill")
        (n, s), prompts, _ = trial(path, cash=(30, 37), stock=(0, 2), bids=("accept", "accept"))
        require(not prompts and n["postpay"] == 6 and n["limit"] == s["limit"] == 0,
                "unaffordable or already stocked shop received a question")


def test_denials(records):
    test_rules()
    count = reject_damaged(records, replay, PATHS)

    def reject(name, rows):
        nonlocal count
        try:
            replay(**{**records, name: rows})
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    def alter(name, i, **fields):
        rows = records[name].copy()
        rows[i] = dict(rows[i], **fields)
        reject(name, rows)

    choices = records["choices"]
    for i, row in enumerate(choices):
        if row["stage"] == "opening":
            reject("choices", choices[:i] + choices[i + 1:])
            reject("choices", choices[:i] + choices[i:i + 1] + choices[i:])
            alter("choices", i, day="0")
            alter("choices", i, actor=str(1 - int(row["actor"])))
            alter("choices", i, pick=next(x for x in row["menu"].split("/") if x != row["pick"]))
            break
    openings = records["openings"]
    for path in ("prose", "choose", "budget"):
        i = next(i for i, r in enumerate(openings) if r["path"] == path and r["term"] == "2")
        for key in ("cash", "accept_max", "counter_max", "postpay", "limit", "requested", "received", "paid"):
            alter("openings", i, **{key: str(int(openings[i][key]) + 1)})
        alter("openings", i, choice="auto" if path in OPTIONAL else "skip")
    for i, row in enumerate(records["days"]):
        if row["path"] in OPTIONAL and row["term"] == "2" and row["day"] == "1":
            alter("days", i, n_cash=str(int(row["n_cash"]) - 1), wholesale=str(int(row["wholesale"]) + 1))
            break
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check refill boundaries and damaged records")
    args = parser.parse_args()
    records, calls = load()
    live = sum(r["stage"] == "opening" for r in calls)
    print(f"{len(records['days'])} days, {len(records['openings'])} shop openings, {live} refill choices, "
          f"{len(calls)} fresh calls, {len(records['choices']) - len(calls)} reused")
    if args.test:
        print(test_denials(records), "damaged records rejected")
