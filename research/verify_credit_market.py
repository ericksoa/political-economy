"""Rebuild supplier collections, bridge financing and household credit from market decisions."""
import argparse
from dataclasses import replace

import verify_liquidity
from verify_refill import (CHOICES, CONTRACTS, DAYS, FILES as REFILL_FILES, FIRMS, FLOWS,
                           LOTS, OPEN, OPENINGS, TALKS, VOTES, WORKERS, Dock as RefillDock,
                           Employment, Lot, expect, payroll, read, reject_damaged, replay_openings,
                           require, simulate)


BRIDGES = ("run,term,path,carried,restricted,released,available,face,day1_cash,ontime,overdue,"
           "bank,decision,principal,day2_cash,late,loss,blocked,day8_cash,repaid,bank_loss,closing")
FILES = dict(REFILL_FILES, bridges=BRIDGES)
PATHS = ("plain", "stop", "grace", "offer", "line")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]


class Dock(RefillDock):
    counters = optional = PATHS

    def __init__(self, path):
        super().__init__(path)
        self.reserve = 0
        self.bridges = {}

    def before_staffing(self, term, ask, start):
        carried, south = start.cash
        released = self.reserve if term == 3 else 0
        self.reserve = max(0, carried - 38) if term == 2 else 0
        available = carried - self.reserve + released
        self.bridges[term] = dict(carried=carried, restricted=self.reserve, released=released,
                                  available=available, blocked=0)
        self.suspended = False
        self.invoice_paid = self.day1_collection = 0
        self.negotiate_prices(term, ask)
        return replace(start, cash=(available, south))

    def bridge_decision(self, gap, bank, ask):
        if not gap or self.path not in ("offer", "line"):
            return "none"
        if bank < gap:
            return "short"
        if self.path == "line":
            return "auto"
        return ask(1, "bridge", 0, ("take", "pass"))

    def settle_bridge(self, day, cash, bank, ask):
        """Return North-to-dock, bank-to-dock and North-to-bank cash flows."""
        record = self.bridges[self.term]
        collected = advance = repaid = 0
        if day == 1:
            face = 48 if self.term == 2 and self.path != "plain" else 0
            collected = min(max(0, cash - 8), face)
            gap = face - collected
            decision = self.bridge_decision(gap, bank, ask)
            if decision in ("auto", "take"):
                advance = gap
            record.update(face=face, day1_cash=cash, ontime=collected, overdue=gap,
                          bank=bank, decision=decision, principal=advance)
            self.day1_collection = collected
            self.suspended = gap > advance and self.path != "grace"
        elif day == 2:
            due = record["overdue"] - record["principal"]
            collected = min(max(0, cash - 8), due)
            record.update(day2_cash=cash, late=collected, loss=due - collected)
            self.suspended = collected < due and self.path != "grace"
        elif day == 8:
            principal = record["principal"]
            due = principal + 1 if principal else 0
            repaid = min(cash, due)
            record.update(day8_cash=cash, repaid=repaid, bank_loss=due - repaid, closing=cash - repaid)
        if self.suspended and day < 8:
            record["blocked"] += 1
        self.invoice_paid += collected + advance
        return collected, advance, repaid

    def finish(self, history, closing):
        flow = super().finish(history, closing)
        r = self.bridges[self.term]
        residual = r["overdue"] - r["principal"]
        blocked = 0 if self.path == "grace" or not residual else 7 if r["loss"] else 1
        north = self.contracts[self.term][0]
        funds = self.openings[self.term][0]["postpay"] + sum(d["n_revenue"] for d in history) + r.get("unlocked", 0)
        require(r["face"] == r["ontime"] + r["principal"] + r["late"] + r["loss"]
                and r["principal"] in (0, r["overdue"]) and r["principal"] <= r["bank"]
                and r["repaid"] + r["bank_loss"] == r["principal"] + int(r["principal"] > 0)
                and r["closing"] == closing.cash[0] and r["blocked"] == blocked
                and all(day["n_order"] == 0 for day in history[:blocked])
                and all(day["n_in"] == 0 for day in history[1:blocked + 1])
                and r["closing"] + north["paid"] + r["ontime"] + r["late"] + r["repaid"] == funds,
                "North's cash, supplier claim, suspension or bridge does not reconcile")
        # Only later household advances and the bridge alter the bank after
        # the decision snapshot. Fee and charge-off are not new cash.
        later_draws = sum(int(d[f"h{h}"].split("/")[8]) for d in history[1:] for h in range(4))
        require(closing.bank == r["bank"] - r["principal"] - later_draws + r["repaid"],
                "bank cash includes a phantom advance or recovery")
        return flow


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings, bridges):
    records = dict(choices=choices, days=days, votes=votes, workers=workers, firms=firms,
                   talks=talks, flows=flows)
    return replay_bridges(records, lots, contracts, openings, bridges, ROUNDS, Dock, BRIDGES)


def replay_bridges(records, lots, contracts, openings, bridges, rounds, factory, schema):
    calls, runs = replay_openings(records, lots, contracts, openings, rounds, factory)
    stream = iter(bridges)
    fields = set(schema.split(","))
    for run, docks in enumerate(runs, 1):
        for term in range(1, 5):
            for dock in docks:
                tag = f"run {run} term {term} {dock.path} bridge"
                row = next(stream, None)
                require(isinstance(row, dict) and row.keys() == fields and
                        all(isinstance(x, str) for x in row.values()), f"{tag}: missing or malformed")
                expect(row, tag, run=run, term=term, path=dock.path, **dock.bridges[term])
    require(next(stream, None) is None, "extra bridge")
    return calls


def load():
    records = {name: read(f"credit-market-{name}.csv", schema) for name, schema in FILES.items()}
    return records, replay(**records)


def alignment(data, liquidity, paths=PATHS, reference="room"):
    """Compare the pre-bill decisions and checkout with Room. Report any drift as evidence."""
    def snapshot(source, run, path):
        def rows(name):
            return (r for r in source[name] if (r["run"], r["term"], r["path"]) == (run, "2", path))
        actions = []
        for row in rows("choices"):
            if row["stage"] in ("bridge", "forecast"):
                break
            actions.append(tuple(row[k] for k in ("day", "policy", "stage", "actor", "menu", "pick")))
        day = next(rows("days"))
        ledger = {k: v for k, v in day.items() if k not in ("path", "n_forecast", "s_forecast",
                                                             "n_order", "s_order")}
        if "bridges" in source:
            b = next(rows("bridges"))
            ledger["n_cash"] = b["day1_cash"]
            ledger["bank"] = b["bank"]
            ledger["wholesale"] = str(int(day["wholesale"]) - int(b["ontime"]) - int(b["principal"]))
        return actions, ledger

    drift, unsigned = [], []
    for run in map(str, range(1, 7)):
        old = snapshot(liquidity, run, reference)
        for path in paths:
            if snapshot(data, run, path) != old:
                drift.append((run, path))
    for c in data["contracts"]:
        if c["term"] == "2" and c["shop"] == "north" and c["rate"] == "0":
            unsigned.append((c["run"], c["path"]))
    return dict(room_drift=drift, no_contract=unsigned)


def test_rules():
    """Hand-work priority, a declined loan, grace, cure and final write-off."""
    def trial(path, offer="take", bank=32, sales=((1, 0),), shelf=2,
              household=False, order="none", reject=False):
        dock = Dock(path)
        wallet = (0, 12, 16, 20) if household else OPEN.wallet
        south = 121 + 32 - bank + sum(OPEN.wallet) - sum(wallet)
        start = replace(OPEN, cash=(137, south), wallet=wallet, bank=bank,
                        stock=(shelf, 2), warehouse=30 - shelf)
        dock.stock = [Lot(1, -1, start.warehouse, 0)]
        events = []

        def ask(day, stage, actor, labels, *visible):
            events.append((day, stage, actor))
            pick = {"quote": "seven", "bridge": offer, "price": "eight",
                    "order": order, "opening": "skip"}.get(stage, list(labels)[0])
            if stage == "bid" and reject and actor == 0:
                pick = "reject"
            if stage in ("shop", "retry", "loan"):
                pick = "north" if (day, actor) in sales and "north" in labels else "wait"
            require(pick in labels, f"unexpected {stage} menu")
            return pick

        def play(term, books, prior):
            funded, jobs, _, _, _ = payroll(1, term, path, "none", ask, books, prior, dock=dock)
            days, closing = simulate(1, term, path, "none", ask, ((), ()), funded, jobs=jobs, dock=dock)
            return days, closing, jobs, dock.finish(days, closing)

        days, closing, jobs, flow = play(2, start, Employment())
        before_release = events[:]
        events.clear()
        play(3, closing, jobs)
        next_term = dock.bridges[3]
        require(next_term["released"] == 99 and next_term["available"] == closing.cash[0] + 99
                and next_term["face"] == next_term["repaid"] == next_term["blocked"] == 0
                and next_term["decision"] == "none" and (1, "bridge", 0) not in events,
                "bridge, loss or suspension reached the released funds")
        return dock.bridges[2], days, flow, before_release

    plain, _, _, events = trial("plain")
    require(plain["face"] == plain["overdue"] == plain["principal"] == 0
            and plain["day1_cash"] == 46 and (1, "bridge", 0) not in events, "bill on plain control")
    for path in ("offer", "line"):
        r, days, flow, events = trial(path, bank=10)
        require((1, "bridge", 0) in events if path == "offer" else (1, "bridge", 0) not in events,
                "wrong bridge question")
        require(r["decision"] == ("take" if path == "offer" else "auto") and r["ontime"] == 38
                and r["bank"] == r["overdue"] == r["principal"] == 10
                and days[0]["bank"] == 0 and days[0]["n_cash"] == 8 and days[0]["wholesale"] == 78
                and r["repaid"] == 8 and r["bank_loss"] == 3 and r["closing"] == 0
                and days[-1]["bank"] == 8 and r["loss"] == r["blocked"] == 0
                and flow["receipts"] == flow["margin2"] == 0, "wrong bank funding or warehouse income")
        r, _, _, events = trial(path, bank=17, household=True)
        require((1, "loan", 0) in events and (1, "bridge", 0) not in events and r["bank"] == 9
                and r["overdue"] == r["loss"] == 10 and r["decision"] == "short"
                and r["principal"] == r["repaid"] == r["bank_loss"] == 0 and r["blocked"] == 7,
                "partial bridge or household credit lost priority")
        r, _, _, events = trial(path, sales=((1, 0), (1, 1), (1, 2)), shelf=3)
        require(r["ontime"] == 48 and r["overdue"] == 0 and r["decision"] == "none"
                and (1, "bridge", 0) not in events, "unnecessary loan")

    r, days, _, events = trial("offer", sales=((1, 0), (8, 1)), household=True)
    require(events.index((1, "loan", 0)) < events.index((1, "bridge", 0)) < events.index((1, "forecast", 0))
            and r["bank"] == 24 and r["day8_cash"] == 16 and r["repaid"] == 11
            and r["bank_loss"] == 0 and days[-1]["n_cash"] == 5 and days[-1]["bank"] == 25,
            "wrong loan timing, fee or day-eight sale")
    passed, _, _, _ = trial("offer", offer="pass", order="regular")
    stop, days, _, events = trial("stop", order="regular")
    require(passed["decision"] == "pass" and stop["decision"] == "none"
            and passed["loss"] == stop["loss"] == 10 and passed["blocked"] == stop["blocked"] == 7
            and (1, "forecast", 0) in events and (1, "order", 0) not in events
            and days[1]["s_in"] == 1, "decline or suspension affected the wrong account")
    grace, days, _, _ = trial("grace", order="regular")
    require(grace["loss"] == 10 and not grace["blocked"] and days[1]["n_in"] == 1,
            "grace erased the debt or blocked replenishment")
    cured, days, _, _ = trial("stop", shelf=3, sales=((1, 0), (2, 1), (2, 2)), order="regular")
    require(cured["late"] == 10 and not cured["loss"] and cured["blocked"] == 1
            and days[1]["n_in"] == 0 and days[2]["n_in"] == 1, "supplier cure failed")
    unsigned, _, _, _ = trial("stop", reject=True)
    require(unsigned["face"] == 48 and unsigned["ontime"] == 38, "bill disappeared without a contract")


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

    for i, row in enumerate(records["choices"]):
        if row["stage"] == "bridge":
            choices = records["choices"]
            reject("choices", choices[:i] + choices[i+1:])
            reject("choices", choices[:i] + choices[i:i+1] + choices[i:])
            alter("choices", i, actor="1")
            alter("choices", i, day="2")
            alter("choices", i, pick="pass" if row["pick"] == "take" else "take")
            break
    for path in PATHS:
        i = next(i for i, r in enumerate(records["bridges"]) if r["term"] == "2" and r["path"] == path)
        r = records["bridges"][i]
        alter("bridges", i, decision="auto" if r["decision"] != "auto" else "take")
        if path == "line":
            for key in ("face", "day1_cash", "ontime", "overdue", "bank", "principal", "day2_cash",
                        "late", "loss", "blocked", "day8_cash", "repaid", "bank_loss", "closing"):
                alter("bridges", i, **{key: str(int(r[key]) + 1)})
        # Moving one credit between different parties still balances in total.
        for day, recipient in (("1", "wholesale"), ("8", "n_cash")):
            i = next(i for i, d in enumerate(records["days"]) if d["term"] == "2"
                     and d["path"] == path and d["day"] == day)
            d = records["days"][i]
            alter("days", i, bank=str(int(d["bank"]) - 1), **{recipient: str(int(d[recipient]) + 1)})
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check financing boundaries and damaged ledgers")
    args = parser.parse_args()
    records, calls = load()
    room, _ = verify_liquidity.load()
    print(f"{len(records['days'])} days, {len(records['bridges'])} bridge records, "
          f"{len(calls)} fresh calls, {len(records['choices'])-len(calls)} reused")
    print("Term 2 prior alignment and unsigned North contracts", alignment(records, room))
    if args.test:
        print(test_denials(records), "damaged records rejected")
