"""Replay bridge eligibility and collection on either side of North's savings release."""
import argparse
from dataclasses import replace

import verify_credit_market as credit
from verify_credit_market import (CHOICES, CONTRACTS, DAYS, FIRMS, FLOWS, LOTS, OPEN, OPENINGS,
                                  TALKS, VOTES, WORKERS, Employment, Lot, payroll, read,
                                  reject_damaged, replay_bridges, require, simulate)


BRIDGES = credit.BRIDGES + ",unlocked"
FILES = dict(credit.FILES, bridges=BRIDGES)
PATHS = ("early", "floor", "late", "dual")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
FLOOR = ("floor", "dual")
LATE = ("late", "dual")


class Dock(credit.Dock):
    counters = optional = PATHS
    late_paths = LATE

    def bridge_decision(self, gap, bank, ask):
        if not gap:
            return "none"
        if bank < gap:
            return "short"
        # This protects one advance at origination only. Households may
        # spend the bank's remaining funds starting with the next window.
        if self.path in FLOOR and bank - gap < 8:
            return "reserve"
        return ask(1, "bridge", 0, ("take", "pass"))

    def settle_bridge(self, day, cash, bank, ask):
        if day != 8:
            return super().settle_bridge(day, cash, bank, ask)
        unlocked = self.reserve
        collectible = cash + unlocked if self.path in self.late_paths else cash
        transfers = super().settle_bridge(day, collectible, bank, ask)
        repaid = transfers[2]
        self.reserve = 0
        self.bridges[self.term].update(day8_cash=cash, unlocked=unlocked, closing=cash + unlocked - repaid)
        return transfers

    def finish(self, history, closing):
        row = self.bridges[self.term]
        claim = row["principal"] + int(row["principal"] > 0)
        accessible = row["day8_cash"] + (row["unlocked"] if self.path in self.late_paths else 0)
        require(row["released"] == 0 and row["unlocked"] == row["restricted"] and
                row["repaid"] == min(claim, accessible) and
                row["day8_cash"] + row["unlocked"] == row["closing"] + row["repaid"] and
                history[-1]["n_cash"] == row["closing"] and self.reserve == 0,
                "incorrect unlock timing, recovery or carry")
        return super().finish(history, closing)


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings, bridges):
    records = dict(choices=choices, days=days, votes=votes, workers=workers, firms=firms,
                   talks=talks, flows=flows)
    return replay_bridges(records, lots, contracts, openings, bridges, ROUNDS, Dock, BRIDGES)


def load():
    records = {name: read(f"banking-{name}.csv", header) for name, header in FILES.items()}
    return records, replay(**records)


def alignment(data, archive):
    """Measure departures from the archived Offer opening without filtering any run."""
    prior = credit.alignment(data, archive, paths=PATHS, reference="offer")
    opening = []
    for table, rows in data.items():
        def first(source, path):
            omit = ("path", "call", "ms", "unlocked")
            return [{k: v for k, v in row.items() if k not in omit}
                    for row in source if row["term"] == "1" and row["path"] == path]

        historical = first(archive[table], "offer")
        for path in PATHS:
            if first(rows, path) != historical:
                opening.append((table, path))
    return dict(opening_drift=opening, offer_drift=prior["room_drift"], no_contract=prior["no_contract"])


def test_rules():
    """Hold sales fixed and change only the reserve or the bank's collection time."""
    def trial(path, bank=18, north=137, borrow=False, sales=((1, 0),), shelf=2, reply="take"):
        wallet = (0, 0, 16, 20) if borrow else OPEN.wallet
        south = 121 + 137 - north + 32 - bank + sum(OPEN.wallet) - sum(wallet)
        books = replace(OPEN, cash=(north, south), wallet=wallet, bank=bank,
                        stock=(shelf, 2), warehouse=30 - shelf)
        dock = Dock(path)
        dock.stock = [Lot(1, -1, books.warehouse, 0)]
        events = []

        def ask(day, stage, actor, labels, *visible):
            events.append((day, stage, actor))
            pick = {"bridge": reply, "price": "eight", "quote": "seven"}.get(stage, list(labels)[0])
            if stage in ("shop", "retry", "loan"):
                pick = "north" if (day, actor) in sales and "north" in labels else "wait"
            require(pick in labels, f"unexpected {stage} menu")
            return pick

        def play(term, start, prior):
            funded, jobs, _, _, _ = payroll(1, term, path, "none", ask, start, prior, dock=dock)
            days, closing = simulate(1, term, path, "none", ask, ((), ()), funded, jobs=jobs, dock=dock)
            flow = dock.finish(days, closing)
            require(flow["receipts"] == flow["margin2"] == 0, "storage or loan counted as trade")
            return days, closing, jobs

        days, closing, jobs = play(2, books, Employment())
        questions = events[:]
        events.clear()
        play(3, closing, jobs)
        successor = dock.bridges[3]
        require(successor["available"] == successor["carried"] == closing.cash[0] and
                not any(successor[k] for k in ("released", "restricted", "unlocked", "principal", "repaid")) and
                (1, "bridge", 0) not in events, "term-three second release or recovery")
        return dock.bridges[2], days, questions

    for path in PATHS:
        # A sale at eight leaves 46 in North's till. The warehouse can take
        # 38, leaving a gap of 10 and a possible bank claim of 11.
        for bank in (9, 10, 17, 18):
            row, days, events = trial(path, bank)
            expected = "short" if bank < 10 else "reserve" if bank < 18 and path in FLOOR else "take"
            require(row["decision"] == expected and row["bank"] == bank and
                    events.count((1, "bridge", 0)) == int(expected == "take"), "wrong eligibility boundary")
            require(row["unlocked"] == row["restricted"] == 99 and days[6]["n_cash"] == 8
                    and row["day8_cash"] == 8 and row["overdue"] == 10, "wrong pre-release balance")
            if expected == "take":
                recovered = 11 if path in LATE else 8
                require(row["repaid"] == recovered and row["bank_loss"] == 11 - recovered and
                        days[0]["bank"] == bank - 10 and days[-1]["bank"] == bank - 10 + recovered and
                        row["closing"] == 107 - recovered and row["loss"] == 0, "wrong bank recovery")
            else:
                require(row["principal"] == row["repaid"] == 0 and row["loss"] == 10 and
                        row["blocked"] == 7 and row["closing"] == 107, "partial advance or lost savings")

        row, _, _ = trial(path, reply="pass")
        require(row["decision"] == "pass" and row["loss"] == 10 and not row["bank_loss"],
                "voluntary refusal became a bank loss")
        row, _, events = trial(path, sales=((1, 0), (1, 1), (1, 2)), shelf=3)
        require(row["decision"] == "none" and not row["overdue"] and (1, "bridge", 0) not in events,
                "offered credit with no shortfall")
        row, days, events = trial(path, bank=26, borrow=True, sales=((1, 0), (2, 1)))
        require(events.index((1, "loan", 0)) < events.index((1, "bridge", 0))
                and row["bank"] == 18 and days[0]["bank"] == 8 and days[1]["bank"] == 0
                and row["repaid"] == 11, "household priority or use of protected funds failed")
        row, _, _ = trial(path, north=40)
        require(row["unlocked"] == 2 and row["repaid"] == (10 if path in LATE else 8),
                "small release financed an unearned fee")
        row, _, _ = trial(path, sales=((1, 0), (8, 1)))
        require(row["day8_cash"] == 16 and row["repaid"] == 11, "collection preceded the final sale")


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

    def alter(name, i, **changes):
        rows = records[name].copy()
        rows[i] = dict(rows[i], **changes)
        reject(name, rows)

    for i, row in enumerate(records["choices"]):
        if row["stage"] == "bridge":
            reject("choices", records["choices"][:i] + records["choices"][i+1:])
            alter("choices", i, day="2")
            alter("choices", i, pick="pass" if row["pick"] == "take" else "take")
            break
    for path in PATHS:
        table = records["bridges"]
        i = next(i for i, row in enumerate(table) if row["path"] == path and row["term"] == "2")
        b = table[i]
        alter("bridges", i, decision="short" if b["decision"] == "reserve" else "reserve")
        for key in ("bank", "principal", "day8_cash", "repaid", "bank_loss", "unlocked", "closing"):
            alter("bridges", i, **{key: str(int(b[key]) + 1)})
        alter("bridges", i + len(PATHS), released=b["unlocked"] if b["unlocked"] != "0" else "1")
        j = next(j for j, row in enumerate(records["days"])
                 if row["path"] == path and row["term"] == "2" and row["day"] == "8")
        day = records["days"][j]
        alter("days", j, n_cash=str(int(day["n_cash"]) - 1), bank=str(int(day["bank"]) + 1))
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check eligibility, recourse and damaged ledgers")
    args = parser.parse_args()
    records, calls = load()
    archive, _ = credit.load()
    print(f"{len(records['days'])} days, {len(records['bridges'])} bridge records, "
          f"{len(calls)} fresh calls, {len(records['choices'])-len(calls)} reused")
    print("Offer opening and pre-bridge comparisons", alignment(records, archive))
    if args.test:
        print(test_denials(records), "damaged records rejected")
