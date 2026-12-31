"""Rebuild North's restricted cash, storage bill, trading limits and all downstream settlements."""
import argparse
from dataclasses import replace

from verify_refill import (CHOICES, CONTRACTS, DAYS, FILES as REFILL_FILES, FIRMS, FLOWS,
                           LOTS, OPEN, OPENINGS, SHOPS, TALKS, VOTES, WORKERS,
                           Dock as RefillDock, Employment, expect, payroll, read, reject_damaged,
                           replay_openings, require, simulate)


INVOICES = ("run,term,path,carried,restricted,released,available,face,decision,early,day1_cash,"
            "ontime,overdue,day2_cash,late,loss,blocked,closing")
FILES = dict(REFILL_FILES, invoices=INVOICES)
PATHS = ("thin", "due", "room", "bill", "thin2", "due2", "room2", "bill2")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]


class Dock(RefillDock):
    counters = optional = PATHS

    def __init__(self, path):
        super().__init__(path)
        self.reserve = 0
        self.invoices = {}

    def before_staffing(self, term, ask, start):
        # The reserve stays inside total cash but cannot cover a single
        # purchase, hire or collection. No cash is created at release.
        carried, south = start.cash
        branch = self.path.rstrip("2")
        cap = 10 if branch in ("thin", "due") else 38
        restricted = max(0, carried - cap) if term == 2 else 0
        released = self.reserve if term == 3 else 0
        self.reserve += restricted - released
        available = carried - restricted + released
        face = 16 if term == 2 and branch in ("due", "bill") else 0
        self.bid_state = replace(start, cash=(available, south))
        self.negotiate_prices(term, ask)
        decision = "none"
        if face:
            decision = ask(0, "invoice", 0, ("pay", "wait")) if available >= face else "short"
        early = face if decision == "pay" else 0
        self.invoices[term] = dict(carried=carried, restricted=restricted, released=released,
                                   available=available, face=face, decision=decision, early=early, blocked=0)
        self.suspended = False
        self.day1_collection = 0
        self.invoice_paid = early
        return replace(start, cash=(available - early, south), wholesale=start.wholesale + early)

    def settle(self, term, ask, start, queue, employer, wage):
        # Hiring, production and affordability see early payment. Report
        # pre-payment balances when computing the two pre-bid ceilings.
        funded = super().settle(term, ask, start, queue, employer, wage)
        self.before = self.bid_state
        self.flow["opening"] = self.before.wholesale
        return funded

    def collect_invoice(self, day, cash):
        row = self.invoices[self.term]
        amount = 0
        if day == 1:
            due = row["face"] - row["early"]
            amount = min(cash, due)
            self.day1_collection = amount
            row.update(day1_cash=cash, ontime=amount, overdue=due - amount)
            self.suspended = amount < due
        elif day == 2:
            amount = min(cash, row["overdue"])
            row.update(day2_cash=cash, late=amount, loss=row["overdue"] - amount)
            self.suspended = row["loss"] > 0
        # A day-one arrear blocks day-two arrivals. Settlement on day
        # two can reopen orders for day three. There is no day-nine order.
        if self.suspended and day < 8:
            row["blocked"] += 1
        self.invoice_paid += amount
        return amount

    def finish(self, history, closing):
        flow = super().finish(history, closing)
        inv = self.invoices[self.term]
        inv["closing"] = closing.cash[0]
        north = self.contracts[self.term][0]
        funds = self.openings[self.term][0]["postpay"] + sum(day["n_revenue"] for day in history)
        blocked = 7 if inv["loss"] else 1 if inv["overdue"] else 0
        require(self.invoice_paid + inv["loss"] == inv["face"] and self.reserve == inv["restricted"]
                and inv["blocked"] == blocked and all(day["n_order"] == 0 for day in history[:blocked])
                and all(day["n_in"] == 0 for day in history[1:1 + blocked])
                and inv["closing"] + north["paid"] + inv["ontime"] + inv["late"] == funds,
                "storage invoice, restricted orders or North till mismatch")
        return flow


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings, invoices):
    records = dict(choices=choices, days=days, votes=votes, workers=workers,
                   firms=firms, talks=talks, flows=flows)
    calls, runs = replay_openings(records, lots, contracts, openings, ROUNDS, Dock)
    stream = iter(invoices)
    fields = set(INVOICES.split(","))
    for run, docks in enumerate(runs, 1):
        for term in range(1, 5):
            for dock in docks:
                tag = f"run {run} term {term} {dock.path} invoice"
                row = next(stream, None)
                require(isinstance(row, dict) and row.keys() == fields and
                        all(isinstance(x, str) for x in row.values()), f"{tag}: missing or malformed")
                expect(row, tag, run=run, term=term, path=dock.path, **dock.invoices[term])
    require(next(stream, None) is None, "extra invoice")
    return calls


def load():
    records = {name: read(f"liquidity-{name}.csv", schema) for name, schema in FILES.items()}
    return records, replay(**records)


def test_rules():
    """Separate an advance, an on-time sale, cure, default and release."""
    def trial(path, pay="wait", sales=(), north=137, shelf=2):
        dock = Dock(path)
        start = replace(OPEN, cash=(north, 258 - north), stock=(shelf, 2), eaten=2 - shelf)
        events = []

        def ask(day, stage, actor, labels, *visible):
            events.append((day, stage, actor))
            value = {"quote": "seven", "bid": "counter" if actor else "accept", "answer": "match",
                     "invoice": pay, "staff": "zero" if actor else "one", "plan": "one",
                     "opening": "two", "order": "regular"}.get(stage, list(labels)[0])
            if stage == "bid" and actor == 0 and sales == (1, 2):
                value = "counter"  # Six cash after cure funds one new unit.
            if stage == "opening" and "two" not in labels:
                value = "one"
            if stage == "price":
                value = "six" if sales == (1,) else "eight" if day >= 3 or sales == (1, 2) and day == 2 else "four"
            if stage in ("shop", "retry", "loan"):
                value = "north" if day in sales and day == actor + 1 and "north" in labels else "wait"
            require(value in labels, f"unexpected {stage} menu")
            return value

        def play(term, books, prior):
            funded, jobs, _, _, _ = payroll(1, term, path, "none", ask, books, prior, dock=dock)
            days, closing = simulate(1, term, path, "none", ask, ((), ()), funded, jobs=jobs, dock=dock)
            flow = dock.finish(days, closing)
            return days, closing, jobs, flow

        days, closing, jobs, flow = play(2, start, Employment())
        term2 = events[:]
        events.clear()
        play(3, closing, jobs)
        released = dock.invoices[3]
        require(released["available"] == closing.cash[0] + dock.invoices[2]["restricted"]
                and not dock.reserve and not released["face"] and released["blocked"] == 0
                and released["decision"] == "none" and (not released["released"] or (1, "order", 0) in events),
                "reserve lost, past debt collected twice or suspension extended")
        return dock.invoices[2], dock.openings[2][0], days, flow, term2

    for path in ("thin", "thin2", "room", "room2"):
        inv, _, _, _, events = trial(path)
        require(inv["available"] == (10 if path.startswith("thin") else 38)
                and inv["decision"] == "none" and inv["face"] == inv["blocked"] == 0
                and (0, "invoice", 0) not in events, "invented invoice or wrong restriction")

    inv, opening, _, flow, events = trial("bill", pay="pay", shelf=0)
    require(events[:5] == [(0, "quote", 2), (0, "bid", 0), (0, "bid", 1), (0, "answer", 1), (0, "invoice", 0)]
            and (0, "staff", 0) not in events and inv["early"] == 16 and inv["ontime"] == 0
            and opening["cash"] == 38 and opening["postpay"] == 22 and opening["accept_max"] == 14
            and flow["opening"] == 30 and flow["capacity"] == 1
            and flow["closing"] == 30 + 16 + flow["receipts"] - 32,
            "early payment changed pre-bid exposure or missed production financing")
    inv, opening, _, flow, events = trial("bill2")
    require(inv["decision"] == "wait" and (0, "staff", 0) in events and opening["postpay"] == 14
            and inv["ontime"] == 14 and inv["loss"] == 2 and flow["capacity"] == 0,
            "late collections financed earlier hiring or production")
    inv, _, _, _, _ = trial("bill", pay="pay", north=16)
    require(inv["early"] == 16 and not inv["restricted"], "exactly funded invoice was blocked")
    inv, _, _, _, _ = trial("bill", north=15)
    require(inv["decision"] == "short" and inv["loss"] == 1, "underfunded invoice gained a choice")

    inv, _, _, _, events = trial("due", sales=(1,))
    require(inv["decision"] == "short" and (0, "invoice", 0) not in events
            and inv["day1_cash"] == inv["ontime"] == 16 and inv["blocked"] == 0,
            "sale proceeds excluded from on-time recovery")
    inv, _, days, _, events = trial("due2", sales=(1, 2))
    require(inv["ontime"] == 14 and inv["overdue"] == inv["late"] == 2
            and not inv["loss"] and inv["blocked"] == 1 and days[1]["n_in"] == 0
            and days[1]["n_cash"] == 6 and days[1]["n_sold"] == 1
            and (1, "forecast", 0) in events and (1, "order", 0) not in events and (1, "order", 1) in events
            and (2, "order", 0) in events and days[2]["n_in"] == 1,
            "wrong cure, sale during suspension or South restriction")
    inv, _, days, _, events = trial("due", sales=(2, 3))
    require(inv["restricted"] == 127 and inv["ontime"] == 10 and inv["overdue"] == 6
            and inv["late"] == 4 and inv["loss"] == 2 and inv["blocked"] == 7
            and inv["closing"] == 8 and days[2]["n_sold"] == 1
            and all((d, "forecast", 0) in events and (d, "order", 0) not in events for d in range(1, 8)),
            "reserve used, default undone, or existing inventory frozen")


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

    for stage in ("invoice", "opening"):
        choices = records["choices"]
        for i, row in enumerate(choices):
            if row["stage"] == stage:
                reject("choices", choices[:i] + choices[i+1:])
                reject("choices", choices[:i] + choices[i:i+1] + choices[i:])
                alter("choices", i, actor=str(1 - int(row["actor"])))
                alter("choices", i, pick=next(x for x in row["menu"].split("/") if x != row["pick"]))
                break
    for name in ("invoices", "days", "flows", "openings"):
        rows = records[name]
        i = next(i for i, row in enumerate(rows) if row["path"] == "due" and row["term"] == "2")
        r = rows[i]
        if name == "invoices":
            for field in ("available", "face", "early", "day1_cash", "ontime", "overdue",
                          "day2_cash", "late", "loss", "blocked", "closing"):
                alter(name, i, **{field: str(int(r[field]) + 1)})
            alter(name, i, decision="wait")
            alter(name, i, restricted=str(int(r["restricted"]) - 1), available=str(int(r["available"]) + 1))
            j = next(j for j, x in enumerate(rows) if x["term"] == "3" and x["path"] == "due")
            alter(name, j, released=str(int(rows[j]["released"]) + 1))
        elif name == "days":
            alter(name, i, n_cash=str(int(r["n_cash"]) + 1), wholesale=str(int(r["wholesale"]) - 1))
        elif name == "flows":
            alter(name, i, receipts=str(int(r["receipts"]) + 1), local_revenue=str(int(r["local_revenue"]) + 1))
        else:
            alter(name, i, paid=str(int(r["paid"]) + 1))
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check collection timing and reject damaged data")
    args = parser.parse_args()
    records, calls = load()
    print(f"{len(records['days'])} days, {len(records['invoices'])} invoice records, "
          f"{len(records['openings'])} openings, {len(calls)} calls, {len(records['choices'])-len(calls)} reused")
    if args.test:
        print(test_denials(records), "damaged records rejected")
