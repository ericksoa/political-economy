"""Replay retail and dock jobs, supplier purchases, production and distributions."""
import argparse
from dataclasses import replace

from verify_jobs import (CHOICES, DAYS, FILES as JOB_FILES, FIRMS, HOMES, OPEN, TALKS, VOTES,
                         WORKERS, Employment, payroll, read, reject_damaged, replay_series, require,
                         simulate)


FLOWS = ("run,term,path,opening,receipts,outside,slots,hires,inputs,output,payroll,"
         "supplier,dividends,d0,d1,d2,d3,closing")
FILES = dict(JOB_FILES, flows=FLOWS)
PATHS = ("retain", "limited", "work", "owner", "shared")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]


class Dock:
    """One path's upstream account. Only reconstructed sales can fund a later payout."""
    def __init__(self, path):
        self.path = path
        self.supplier = self.receipts = 0
        self.units = 4  # Two finished rations at each retailer before the first shipment.

    def settle(self, term, ask, start, queue, employer, wage):
        opening = start.wholesale
        outside = 28 if term == 1 else 32 if self.path == "retain" else 16
        slots = hires = 0
        if term > 1 and self.path in ("work", "owner", "shared"):
            slots = max(0, min(2, (opening - 8) // 24))
            for h in queue:
                if hires == slots:
                    break
                if employer[h] == "none" and ask(0, "dock", h, ("accept", "leave")) == "accept":
                    employer[h], wage[h] = "dock", 16
                    hires += 1
        inputs = output = 8 * hires
        pay = 16 * hires
        self.supplier += inputs
        # The cap uses last term's gross sales. Pay for this term's work
        # first, then round down so four equal shares are always possible.
        shares = [0] * 4
        if term > 1 and self.path in ("owner", "shared"):
            budget = max(0, min(self.receipts, opening - 8) - pay - inputs)
            quarter = budget // 8
            shares = [quarter] * 4 if self.path == "shared" else [0, 0, 0, 4 * quarter]
        cash = opening - pay - inputs - sum(shares)
        require(cash >= min(8, opening) and sum(wage[h] for h in HOMES if employer[h] == "dock") == pay,
                "warehouse payroll or cash reserve mismatch")
        self.flow = dict(opening=opening, outside=outside, slots=slots, hires=hires,
                         inputs=inputs, output=output, payroll=pay, supplier=self.supplier,
                         dividends=sum(shares), **{f"d{h}": shares[h] for h in HOMES})
        self.units += outside + output
        # OPEN already includes the initial 28. There is no free replacement
        # for a shift declined by all remaining job seekers.
        stock = start.warehouse + output + (outside if term > 1 else 0)
        require(stock + sum(start.stock) + start.eaten == self.units, "opening food mismatch")
        wallet = tuple(start.wallet[h] + shares[h] for h in HOMES)
        return replace(start, wallet=wallet, warehouse=stock, wholesale=cash)

    def finish(self, history, closing):
        self.receipts = 3 * sum(d["n_in"] + d["s_in"] for d in history)
        f = self.flow
        require(closing.wholesale == f["opening"] + self.receipts - f["inputs"]
                - f["payroll"] - f["dividends"], "warehouse cash flow mismatch")
        return dict(f, receipts=self.receipts, closing=closing.wholesale)


def replay(choices, days, votes, workers, firms, talks, flows):
    records = dict(choices=choices, days=days, votes=votes, workers=workers,
                   firms=firms, talks=talks, flows=flows)
    return replay_series(records, FILES, ROUNDS, Dock)


def test_rules():
    """Verify timing, funding limits and quantity effects even when all workers accept."""
    def prior(path, receipts=84):
        dock = Dock(path)
        dock.units, dock.receipts = 32, receipts
        return dock

    def idle(day, stage, actor, labels, *visible):
        if stage == "order":
            return labels[-1]
        return list(labels)[0]

    # All 28 opening rations sold upstream. Both retail managers post zero.
    # Home 4 must service a claim out of its dividend before any taxation.
    start = replace(OPEN, cash=(80, 144), wholesale=84, warehouse=0, eaten=28,
                    wallet=(8, 12, 16, 0), debt=(0, 0, 0, 9))
    for path, expected in (("retain", 32), ("limited", 16), ("work", 32), ("owner", 32), ("shared", 32)):
        dock = prior(path)
        funded, jobs, homes, _, talks = payroll(1, 2, path, "target", idle, start, Employment(), dock=dock)
        require(not talks and funded.warehouse == expected and homes[3]["opening"] == 0,
                "bad supply or worker opening")
        if path in ("retain", "limited"):
            require(funded.wholesale == 84 and dock.supplier == 0 and dock.flow["slots"] == 0,
                    "inactive warehouse spent cash")
        else:
            require(jobs.employer == ("none", "dock", "dock", "none") and dock.supplier == 16
                    and dock.flow["payroll"] == 32 and funded.wholesale == (36 if path == "work" else 24),
                    "incorrect dock payroll, costs or dividends")
        if path == "owner":
            require(homes[3]["repay"] == 9 and jobs.tax[3] == 3 and jobs.loss[3] == 0
                    and dock.flow["d3"] == 12, "owner dividend settled after debt or tax")
        if path == "shared":
            require(homes[3]["repay"] == 3 and jobs.loss[3] == 6 and jobs.tax[3] == 0
                    and all(dock.flow[f"d{h}"] == 3 for h in HOMES), "wrong shared dividend")
        days, closing = simulate(1, 2, path, "target", idle, ((), ()), funded, jobs=jobs, dock=dock)
        flow = dock.finish(days, closing)
        require(flow["receipts"] == 3 * (expected - closing.warehouse), "wrong wholesale receipts")

    # The queue offset skips two already hired homes, then one candidate
    # refuses. One actual shift is the only source of additional production.
    attempts = []

    def partial(day, stage, actor, labels, *visible):
        if stage == "staff":
            return "one"
        if stage == "dock":
            attempts.append(actor)
            return "leave" if len(attempts) == 1 else "accept"
        return idle(day, stage, actor, labels, *visible)

    dock = prior("shared", 39)
    funded, jobs, _, firms, talks = payroll(4, 2, "shared", "none", partial, start, Employment(), dock=dock)
    require(attempts == [1, 2] and jobs.employer == ("north", "none", "dock", "south")
            and len(talks) == 2 and sum(f["payroll"] for f in firms) == 48
            and funded.warehouse == 24 and dock.supplier == 8 and dock.flow["dividends"] == 4,
            "double hire, wrong queue, missing receipt cap or fabricated output")
    days, closing = simulate(4, 2, "shared", "none", idle, ((), ()), funded, jobs=jobs, dock=dock)
    dock.finish(days, closing)
    _, later, _, _, _ = payroll(4, 3, "shared", "none", idle, closing, jobs, dock=dock)
    require(later.employer == ("dock", "dock", "none", "none") and dock.supplier == 24,
            "prior dock worker jumped the queue or supplier cash was lost")

    for cash, slots in ((0, 0), (31, 0), (32, 1), (55, 1), (56, 2)):
        dock = prior("work")
        books = replace(start, wholesale=cash, cash=(164 - cash, 144))
        funded, _, _, _, _ = payroll(1, 2, "work", "none", idle, books, Employment(), dock=dock)
        require(dock.flow["slots"] == slots and funded.wholesale == cash - 24 * slots,
                "wrong hiring threshold")


def test_denials(choices, days, votes, workers, firms, talks, flows):
    test_rules()
    data = dict(choices=choices, days=days, votes=votes, workers=workers,
                firms=firms, talks=talks, flows=flows)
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

    for i, flow in enumerate(flows):
        if flow["run"] == "1" and flow["term"] == "2":
            for key in ("outside", "slots", "hires", "inputs", "output", "payroll", "receipts", "dividends"):
                reject("flows", i, **{key: str(int(flow[key]) + 1)})
            # Preserve totals while moving value to the wrong recipient.
            reject("flows", i, closing=str(int(flow["closing"]) - 1), supplier=str(int(flow["supplier"]) + 1))
    for i, flow in enumerate(flows):
        if int(flow["d3"]) > 0:
            reject("flows", i, d0=str(int(flow["d0"]) + 1), d3=str(int(flow["d3"]) - 1))
            break
    for i, worker in enumerate(workers):
        if worker["employer"] == "dock":
            reject("workers", i, employer="north")
            reject("workers", i, wage="24")
            break
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check edge cases and reject damaged records")
    args = parser.parse_args()
    records = {name: read(f"warehouse-{name}.csv", header) for name, header in FILES.items()}
    calls = replay(**records)
    print(f"{len(records['days'])} days, {len(records['votes'])} ballots, {len(records['flows'])} flows, "
          f"{len(calls)} calls, {len(records['choices']) - len(calls)} reused")
    if args.test:
        print(test_denials(**records), "damaged records rejected")
