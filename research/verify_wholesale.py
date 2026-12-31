"""Replay wholesale bids, FIFO receipts, production costs and household settlements."""
import argparse
from dataclasses import replace

from verify_jobs import (CHOICES, DAYS, FILES as JOB_FILES, FIRMS, HOMES, OPEN, SHOPS, TALKS, VOTES,
                         WORKERS, Employment, expect, payroll, read, reject_damaged, require, simulate)
from verify_margins import Dock as Mill, FLOWS as MILL_FLOWS, LOTS, Lot, replay_production


FLOWS = MILL_FLOWS + ",free_revenue,local_revenue"
CONTRACTS = "run,term,path,shop,quote,bid,answer,rate,requested,delivered,paid"
LEDGERS = dict(JOB_FILES, flows=FLOWS)
FILES = dict(LEDGERS, lots=LOTS, contracts=CONTRACTS)
PATHS = ("fixed", "quote", "talk", "cost", "list", "deal")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
QUOTES = {"three": 3, "five": 5, "seven": 7}


class Dock(Mill):
    expensive = ("cost", "list", "deal")
    counters = ("talk", "deal")

    def __init__(self, path):
        super().__init__(path)
        self.contracts = {}

    def apply_answer(self, term, proposal):
        return proposal

    def negotiate_prices(self, term, ask):
        if term == 1 or self.path in ("fixed", "cost"):
            quote, bids = 3, ("fixed", "fixed")
        elif self.failed:
            quote, bids = 0, ("closed", "closed")
        else:
            quote = QUOTES[ask(0, "quote", 2, QUOTES)]
            labels = ("accept", "counter", "reject") if self.path in self.counters else ("accept", "reject")
            # Obtain both bids before responding to either counteroffer.
            bids = [ask(0, "bid", s, labels) for s in range(2)]
        contracts = []
        for s, bid in enumerate(bids):
            answer = "-"
            rate = quote if bid in ("accept", "fixed") else 0
            if bid == "counter":
                proposal = ask(0, "answer", s, ("match", "decline"))
                answer = self.apply_answer(term, proposal)
                if answer == "match":
                    rate = quote - 1
            contracts.append(dict(shop=SHOPS[s], quote=quote, bid=bid, answer=answer, rate=rate))
        self.contracts[term] = contracts
        self.rates = tuple(c["rate"] for c in contracts)

    def settle(self, term, ask, start, queue, employer, wage):
        # Opening requests use post-payroll retail cash. Staffing constrains
        # actual deliveries, never the number of units the manager requests.
        for s, c in enumerate(self.contracts[term]):
            till = start.cash[s] - sum(wage[h] for h in HOMES if employer[h] == SHOPS[s])
            need = max(0, 2 - start.stock[s])
            c["requested"] = min(need, till // c["rate"]) if term > 1 and c["rate"] else 0
        return super().settle(term, ask, start, queue, employer, wage)

    def receipts(self, history, sold, free):
        contracts = self.contracts[self.term]
        for prefix, c in zip("ns", contracts):
            c["requested"] += sum(day[prefix + "_order"] for day in history)
            c["delivered"] = sum(day[prefix + "_in"] for day in history)
            c["paid"] = c["rate"] * c["delivered"]
            require(c["delivered"] <= c["requested"] and (c["rate"] or not c["requested"]),
                    "uncontracted or excess shipment")
        # Rebuild each day's alternating delivery order from actual receipt
        # counts. The last free unit can be sold at either shop's price.
        prices = []
        for day in history:
            first = day["day"] % 2
            delivered = day["n_in"], day["s_in"]
            prices.extend(self.rates[s] for i in range(max(delivered))
                          for s in (first, 1 - first) if delivered[s] > i)
        require(len(prices) == sold and sum(prices) == sum(c["paid"] for c in contracts),
                "retailer payments differ from FIFO receipts")
        self.free_revenue = sum(prices[:free])
        return sum(prices), self.free_revenue

    def finish(self, history, closing):
        flow = super().finish(history, closing)
        return dict(flow, free_revenue=self.free_revenue,
                    local_revenue=flow["receipts"] - self.free_revenue)


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts):
    records = dict(choices=choices, days=days, votes=votes, workers=workers,
                   firms=firms, talks=talks, flows=flows)
    return replay_contracts(records, lots, contracts, ROUNDS, Dock)


def replay_contracts(records, lots, contracts, rounds, factory):
    calls, runs = replay_production(records, lots, LEDGERS, rounds, factory)
    stream = iter(contracts)
    fields = set(CONTRACTS.split(","))
    for run, docks in enumerate(runs, 1):
        for term in range(1, 5):
            for dock in docks:
                for contract in dock.contracts[term]:
                    tag = f"run {run} term {term} {dock.path} {contract['shop']} contract"
                    row = next(stream, None)
                    require(isinstance(row, dict) and row.keys() == fields and
                            all(isinstance(x, str) for x in row.values()), f"{tag}: missing or malformed")
                    expect(row, tag, run=run, term=term, path=dock.path, **contract)
    require(next(stream, None) is None, "extra contract")
    return calls


def test_rules():
    """Force asymmetric contracts, grant boundaries, rejection and shutdown."""
    def trial(path, bids=("accept", "accept"), answers=("match", "decline"), quote="five",
              free=1, stock=(0, 0), north=63, order="none", failed=False):
        dock = Dock(path)
        dock.stock = [Lot(1, -1, free, 0)] if free else []
        dock.failed = failed
        if failed:
            dock.units, dock.supplier = 40, 40
        opening = 52 if failed else (28 - free) * 3
        start = replace(OPEN, warehouse=free, wholesale=opening, stock=stock,
                        cash=(north, 288 - north - opening - dock.supplier),
                        eaten=dock.units - free - sum(stock))
        calls = []

        def ask(day, stage, actor, labels, *visible):
            calls.append((stage, actor))
            answer = {"quote": quote, "bid": bids, "answer": answers, "plan": "one",
                      "order": order}.get(stage, list(labels)[0])
            pick = answer[actor] if isinstance(answer, tuple) else answer
            require(pick in labels, f"unavailable {stage} choice")
            return pick

        term = 3 if failed else 2
        funded, jobs, _, _, _ = payroll(1, term, path, "none", ask, start, Employment(), dock=dock)
        history, closing = simulate(1, term, path, "none", ask, ((), ()), funded, jobs=jobs, dock=dock)
        return dock.finish(history, closing), dock.contracts[term], history, calls

    flow, contracts, days, calls = trial("talk", bids=("counter", "accept"))
    require(calls[:5] == [("quote", 2), ("bid", 0), ("bid", 1), ("answer", 0), ("staff", 0)]
            and [c["requested"] for c in contracts] == [2, 2]
            and [c["delivered"] for c in contracts] == [1, 1]
            and [c["paid"] for c in contracts] == [4, 5]
            and flow["free_revenue"] == 5 and flow["local_revenue"] == 4
            and flow["margin2"] == -14 and days[0]["wholesale"] == 58,
            "wrong bid timing, opening request, quantity or first-day FIFO price")

    # Day one delivers south then north. On day two the last donated
    # ration goes north, so the first local sale earns five from south.
    flow, _, _, _ = trial("talk", bids=("counter", "accept"), free=3, order="regular")
    require(flow["free_revenue"] == 13 and flow["local_revenue"] == flow["receipts"] - 13,
            "wrong alternating price at the grant boundary")

    flow, (n, s), days, calls = trial("deal", ("counter", "counter"), quote="three",
                                     free=0, stock=(0, 1))
    require(calls[3:5] == [("answer", 0), ("answer", 1)] and n["rate"] == n["paid"] == 2
            and s["answer"] == "decline" and s["rate"] == s["requested"] == s["paid"] == 0
            and ("order", 1) not in calls and calls.count(("forecast", 1)) == 7
            and days[0]["s_sold"] == 1 and flow["price"] == 32 and flow["margin2"] == -24,
            "declined counter fell back to quote or blocked an existing sale")

    flow, contracts, days, calls = trial("quote", ("reject", "reject"), stock=(1, 1))
    require(all(c["quote"] == 5 and c["answer"] == "-" and not c["rate"] for c in contracts)
            and not any(stage == "order" for stage, _ in calls)
            and days[0]["s_sold"] == days[0]["n_sold"] == 1 and flow["receipts"] == 0,
            "refusal prevented trading or created an order")
    _, (n, _), _, calls = trial("quote", quote="seven", north=6)
    require(n["requested"] == 0 and ("order", 0) not in calls, "unfunded seven-credit orders")

    for path in ("cost", "list"):
        flow, _, _, _ = trial(path, quote="three", order="regular", free=0)
        require(flow["failed"] and flow["closing"] == 52, "fully sold expensive batch did not close")
        flow, contracts, _, calls = trial(path, free=0, order="regular", failed=True)
        fixed = path == "cost"
        require(flow["failed"] and flow["closing"] == 52 and flow["hires"] == 0
                and all(c["bid"] == ("fixed" if fixed else "closed") for c in contracts)
                and (("order", 0) in calls) == fixed and ("quote", 2) not in calls,
                "wrong contracts or orders after closure")


def test_denials(choices, days, votes, workers, firms, talks, flows, lots, contracts):
    test_rules()
    data = dict(choices=choices, days=days, votes=votes, workers=workers, firms=firms,
                talks=talks, flows=flows, lots=lots, contracts=contracts)
    count = reject_damaged(data, replay, PATHS)

    def reject(name, i, **changes):
        nonlocal count
        rows = data[name].copy()
        rows[i] = dict(rows[i], **changes)
        try:
            replay(**{**data, name: rows})
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted altered {name} row {i}: {changes}")

    for stage in ("quote", "bid", "answer", "plan"):
        for i, row in enumerate(choices):
            if row["stage"] == stage:
                reject("choices", i, actor="3")
                reject("choices", i, pick=next(x for x in row["menu"].split("/") if x != row["pick"]))
                break
    for i, row in enumerate(contracts):
        if row["run"] == "1" and row["term"] == "2" and row["shop"] == "north":
            for key in ("quote", "rate", "requested", "delivered", "paid"):
                reject("contracts", i, **{key: str(int(row[key]) + 1)})
            reject("contracts", i, answer="match" if row["answer"] != "match" else "decline")
    for i, row in enumerate(flows):
        if row["run"] == "1" and row["term"] == "2":
            # A wrong attribution can preserve cash and appear consistent
            # with a forged operating result. Recompute it from FIFO sales.
            reject("flows", i, free_revenue=str(int(row["free_revenue"]) + 1),
                   local_revenue=str(int(row["local_revenue"]) - 1), margin2=str(int(row["margin2"]) - 2))
            reject("flows", i, failed=str(1 - int(row["failed"])))
    for i, row in enumerate(lots):
        if row["born"] != "1":
            reject("lots", i, home=str((int(row["home"]) + 1) % 4))
            reject("lots", i, unit_cost2=str(int(row["unit_cost2"]) + 1))
            break
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check edge cases and reject damaged records")
    parser.add_argument("--pilot", action="store_true", help="read the pre-amendment series")
    args = parser.parse_args()
    prefix = "wholesale-pilot/" if args.pilot else ""
    records = {name: read(f"{prefix}wholesale-{name}.csv", header) for name, header in FILES.items()}
    calls = replay(**records)
    print(f"{len(records['days'])} days, {len(records['votes'])} ballots, {len(records['flows'])} flows, "
          f"{len(records['lots'])} lots, {len(records['contracts'])} contracts, "
          f"{len(calls)} calls, {len(records['choices']) - len(calls)} reused")
    if args.test:
        print(test_denials(**records), "damaged records rejected")
