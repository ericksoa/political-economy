"""Rebuild warehouse production, FIFO sales, operating results and failures from choices."""
import argparse
from dataclasses import asdict, dataclass, replace

from verify_jobs import (CHOICES, DAYS, FILES as JOB_FILES, FIRMS, HOMES, OPEN, TALKS, VOTES,
                         WORKERS, Employment, expect, payroll, read, reject_damaged, replay_series,
                         require, simulate)


FLOWS = ("run,term,path,opening,receipts,outside,price,capacity,slots,hires,inputs,output,payroll,"
         "fee,machine,capex,supplier,free_sold,local_sold,cogs2,stock2,margin2,failed,closing")
LOTS = "run,term,path,born,home,units,unit_cost2,sold,left"
LEDGERS = dict(JOB_FILES, flows=FLOWS)
FILES = dict(LEDGERS, lots=LOTS)
PATHS = ("auto", "plan", "dear", "press", "force", "shock")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]


@dataclass(frozen=True)
class Lot:
    born: int
    home: int
    units: int
    unit_cost2: int


class Dock:
    """One path. Cash is in credits, inventory costs and results in half credits."""
    expensive = ("dear", "shock")

    def __init__(self, path):
        self.path = path
        self.supplier = 0
        self.units = 32  # Four initial shop units are outside the warehouse lots.
        self.machine = self.failed = False
        self.stock = [Lot(1, -1, 28, 0)]
        self.ledgers = {}

    def settle(self, term, ask, start, queue, employer, wage):
        self.term = term
        require(sum(lot.units for lot in self.stock) == start.warehouse, "wrong carried quantity")
        self.opening_cost2 = sum(lot.units * lot.unit_cost2 for lot in self.stock)
        opening = start.wholesale
        price = 0 if term == 1 else 32 if self.path in self.expensive else 8
        capex = capacity = slots = hires = output = 0
        if term > 1 and not self.failed:
            if not self.machine and opening >= 48:
                buy = self.path == "force" and term == 2
                if self.path == "press":
                    buy = ask(0, "upgrade", 2, ("invest", "retain")) == "invest"
                if buy:
                    self.machine, capex = True, 16
            capacity = min(2, max(0, (opening - capex - 8) // (16 + price)))
            slots = capacity
            if capacity and self.path not in ("auto", "shock"):
                labels = ("zero", "one", "two")[:capacity + 1]
                slots = labels.index(ask(0, "plan", 2, labels))
            for h in queue:
                if hires == slots:
                    break
                if employer[h] != "none" or ask(0, "dock", h, ("accept", "leave")) == "leave":
                    continue
                employer[h], wage[h] = "dock", 16
                hires += 1
                batch = 16 if self.machine else 8
                output += batch
                unit_cost2, remainder = divmod(2 * (16 + price), batch)
                require(remainder == 0, "production cost cannot be expressed in half credits")
                self.stock.append(Lot(term, h, batch, unit_cost2))

        pay, fee = 16 * hires, 8 if hires else 0
        purchases = capex + fee + hires * price
        cash = opening - pay - purchases
        self.supplier += purchases
        self.units += output
        require(cash >= 0 and sum(wage[h] for h in HOMES if employer[h] == "dock") == pay
                and start.warehouse + output + sum(start.stock) + start.eaten == self.units,
                "unfunded production, duplicate wages or unexplained supply")
        self.flow = dict(opening=opening, outside=28 if term == 1 else 0, price=price,
                         capacity=capacity, slots=slots, hires=hires, inputs=8 * hires, output=output,
                         payroll=pay, fee=fee, machine=int(self.machine), capex=capex, supplier=self.supplier)
        return replace(start, warehouse=start.warehouse + output, wholesale=cash)

    def receipts(self, history, sold, free):
        return 3 * sold, 3 * free

    def finish(self, history, closing):
        # Reconstruct actual warehouse sales from retail deliveries. Unfilled
        # orders, retail sales and a shift's nominal output are not receipts.
        sold = sum(d["n_in"] + d["s_in"] for d in history)
        unfilled = sold
        free = cogs2 = stock2 = 0
        ledger, carried = [], []
        for lot in self.stock:
            moved = min(lot.units, unfilled)
            left = lot.units - moved
            unfilled -= moved
            if lot.born == 1:
                free += moved
            cogs2 += moved * lot.unit_cost2
            stock2 += left * lot.unit_cost2
            ledger.append(dict(asdict(lot), sold=moved, left=left))
            if left:
                carried.append(replace(lot, units=left))
        self.ledgers[self.term] = ledger
        self.stock = carried
        f = self.flow
        cost = f["payroll"] + f["hires"] * f["price"]
        receipts, donated = self.receipts(history, sold, free)
        nontrade = getattr(self, "invoice_paid", 0)
        require(not unfilled and sum(lot.units for lot in carried) == closing.warehouse
                and stock2 + cogs2 == self.opening_cost2 + 2 * cost
                and closing.wholesale == f["opening"] + receipts + nontrade - cost - f["capex"] - f["fee"],
                "FIFO quantities, inventory cost or warehouse cash failed to reconcile")
        if self.term > 1 and not carried and closing.wholesale < 8 + 16 + f["price"]:
            self.failed = True
        local = sold - free
        return dict(f, receipts=receipts, free_sold=free, local_sold=local, cogs2=cogs2, stock2=stock2,
                    margin2=2 * (receipts - donated - f["fee"]) - cogs2, failed=int(self.failed),
                    closing=closing.wholesale)


def replay(choices, days, votes, workers, firms, talks, flows, lots):
    records = dict(choices=choices, days=days, votes=votes, workers=workers,
                   firms=firms, talks=talks, flows=flows)
    calls, _ = replay_production(records, lots, LEDGERS, ROUNDS, Dock)
    return calls


def replay_production(records, lots, schemas, rounds, factory):
    runs = []

    def create(path):
        if not runs or runs[-1][0].path == path:
            runs.append([])
        dock = factory(path)
        runs[-1].append(dock)
        return dock

    calls = replay_series(records, schemas, rounds, create)
    # No reported lot feeds a later decision or an inventory balance.
    stream = iter(lots)
    fields = set(LOTS.split(","))
    for run, docks in enumerate(runs, 1):
        for term in range(1, 5):
            for dock in docks:
                for i, lot in enumerate(dock.ledgers[term]):
                    tag = f"run {run} term {term} {dock.path} lot {i}"
                    row = next(stream, None)
                    require(isinstance(row, dict) and row.keys() == fields and
                            all(isinstance(x, str) for x in row.values()), f"{tag}: missing or malformed")
                    expect(row, tag, run=run, term=term, path=dock.path, **lot)
    require(next(stream, None) is None, "extra lot")
    return calls, runs


def test_rules():
    """Hand-worked dock boundaries, independent of the model's actual choices."""
    def script(path, sold, **choices):
        dock = Dock(path)
        book = OPEN

        def trade(term, deliveries, **actions):
            nonlocal book
            picks = dict(choices, **actions)
            asked = []

            def ask(day, stage, actor, labels):
                require(day == 0 and (stage == "dock" or actor == 2), "wrong actor or day")
                asked.append((stage, actor))
                pick = picks.get(stage, labels[-1] if stage == "plan" else labels[0])
                require(pick in labels, "unfunded test choice")
                return pick

            order = [(term - 1 + h) % 4 for h in HOMES]
            book = dock.settle(term, ask, book, order, ["none"] * 4, [0] * 4)
            # In these dock-only examples each delivered unit is eaten.
            book = replace(book, wholesale=book.wholesale + 3 * deliveries,
                           warehouse=book.warehouse - deliveries, eaten=book.eaten + deliveries)
            flow = dock.finish([dict(n_in=deliveries, s_in=0)], book)
            return flow, asked

        flow, asked = trade(1, sold)
        require(not asked and flow["free_sold"] == sold and flow["closing"] == 3 * sold
                and flow["margin2"] == flow["price"] == flow["failed"] == 0, "wrong opening grant")
        return dock, trade

    # Two unsold grant units leave first. Selling one unit of the second
    # machine lot leaves 15 units worth 22.5. Neither capex nor the free
    # grant appears in operating results.
    dock, trade = script("force", 26)
    flow, asked = trade(2, 19)
    require(asked == [("plan", 2), ("dock", 1), ("dock", 2)]
            and flow["free_sold"] == 2 and flow["local_sold"] == 17 and flow["fee"] == 8
            and flow["cogs2"] == 51 and flow["stock2"] == 45 and flow["margin2"] == 35
            and flow["closing"] == 63 and flow["supplier"] == 40
            and dock.stock == [Lot(2, 2, 15, 3)], "grant, press cost or FIFO order changed")
    flow, asked = trade(3, 15, plan="zero")
    require(asked == [("plan", 2)] and flow["machine"] == 1 and flow["capex"] == flow["fee"] == 0
            and flow["margin2"] == 45 and len(dock.ledgers[3]) == 1, "repaid machine or stale lot")

    # A later upgrade cannot revalue an older manual lot.
    dock, trade = script("press", 28)
    trade(2, 2, upgrade="retain", plan="one")
    flow, asked = trade(3, 7)
    require(asked == [("upgrade", 2), ("plan", 2), ("dock", 2)] and flow["capacity"] == 1
            and flow["cogs2"] == 39 and flow["stock2"] == 45 and flow["margin2"] == -13
            and flow["closing"] == 31 and not flow["failed"], "revalued carry or premature failure")
    flow, asked = trade(4, 0)
    require(not asked and flow["machine"] == 1 and flow["stock2"] == 45 and not flow["failed"],
            "illiquid firm lost its inventory")

    # The higher input bill leaves only 52 after all eight rations sell.
    # Timing matters: until that last sale there is still stock to sell.
    for path in ("dear", "shock"):
        dock, trade = script(path, 28)
        flow, asked = trade(2, 7)
        require(asked == ([("plan", 2)] if path == "dear" else []) + [("dock", 1)]
                and flow["closing"] == 49 and flow["stock2"] == 12 and not flow["failed"],
                "wrong high-cost capacity, choice or failure")
        flow, asked = trade(3, 1)
        require(not asked and flow["failed"] and flow["closing"] == 52
                and flow["margin2"] == -6, "final unit did not trigger failure")
        flow, asked = trade(4, 0)
        require(not asked and flow["failed"] and flow["price"] == 32 and flow["supplier"] == 40
                and not dock.ledgers[4], "failed producer restarted or repeated a spent lot")

    _, trade = script("press", 16)
    flow, asked = trade(2, 0, dock="leave")
    require(asked[:2] == [("upgrade", 2), ("plan", 2)] and len(asked) == 6
            and flow["capex"] == 16 and flow["closing"] == 32 and flow["supplier"] == 16
            and flow["fee"] == flow["hires"] == flow["output"] == 0, "refusal triggered a shift cost")
    _, trade = script("force", 15)
    flow, _ = trade(2, 13, plan="zero")
    later, _ = trade(3, 0, plan="zero")
    require(flow["machine"] == later["machine"] == 0, "unfunded or delayed forced investment")

    # Across payroll and the retail market, only unemployed homes can
    # process inputs. No extra free deliveries replace missing production.
    def accept(day, stage, actor, labels, *visible):
        if stage == "order":
            return labels[-1]
        return "one" if stage == "staff" else list(labels)[0]

    dock, _ = script("auto", 28)
    start = replace(OPEN, cash=(60, 144), wholesale=84, warehouse=0, eaten=28)
    funded, jobs, _, _, _ = payroll(1, 2, "auto", "none", accept, start, Employment(), dock=dock)
    require(jobs.employer == ("dock", "south", "north", "dock") and dock.supplier == 24
            and funded.wholesale == 28 and funded.warehouse == 16, "duplicate job or missing charges")
    days, closing = simulate(1, 2, "auto", "none", accept, ((), ()), funded, jobs=jobs, dock=dock)
    flow = dock.finish(days, closing)
    require(flow["local_sold"] == 16 and flow["closing"] == 76 and flow["margin2"] == -16,
            "manual production did not lose the operating fee")


def test_denials(choices, days, votes, workers, firms, talks, flows, lots):
    test_rules()
    data = dict(choices=choices, days=days, votes=votes, workers=workers, firms=firms,
                talks=talks, flows=flows, lots=lots)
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

    for i, row in enumerate(flows):
        if row["run"] == "1" and row["term"] == "2":
            for key in ("price", "capacity", "fee", "machine", "capex", "failed", "inputs", "output"):
                reject("flows", i, **{key: str(int(row[key]) + 1)})
            # Keep cash and book cost totals intact while assigning each to
            # the wrong account or reporting period.
            reject("flows", i, closing=str(int(row["closing"]) - 1), supplier=str(int(row["supplier"]) + 1))
            reject("flows", i, cogs2=str(int(row["cogs2"]) + 1), stock2=str(int(row["stock2"]) - 1),
                   margin2=str(int(row["margin2"]) - 1))
    for stage in ("upgrade", "plan"):
        for i, row in enumerate(choices):
            if row["stage"] == stage:
                reject("choices", i, actor="0")
                reject("choices", i, pick=next(x for x in row["menu"].split("/") if x != row["pick"]))
                break
    for i, row in enumerate(lots):
        if row["born"] != "1":
            reject("lots", i, home=str((int(row["home"]) + 1) % 4))
            reject("lots", i, unit_cost2=str(int(row["unit_cost2"]) + 1))
            reject("lots", i, sold=str(int(row["sold"]) + 1), left=str(int(row["left"]) - 1))
            break
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check edge cases and reject damaged records")
    args = parser.parse_args()
    records = {name: read(f"margins-{name}.csv", header) for name, header in FILES.items()}
    calls = replay(**records)
    print(f"{len(records['days'])} days, {len(records['votes'])} ballots, {len(records['flows'])} flows, "
          f"{len(records['lots'])} lots, {len(calls)} calls, {len(records['choices']) - len(calls)} reused")
    if args.test:
        print(test_denials(**records), "damaged records rejected")
