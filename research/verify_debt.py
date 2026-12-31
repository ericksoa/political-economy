"""Replay household credit offers at the actual turn and collect each loan on its original terms."""
import argparse
from dataclasses import replace

import verify_banking as banking
from verify_banking import (BRIDGES, CHOICES, CONTRACTS, DAYS, FILES, FIRMS, FLOWS, LOTS, OPEN,
                            OPENINGS, TALKS, VOTES, WORKERS, read, reject_damaged, replay_bridges, require)
from verify_learning import SHOPS
from verify_jobs import Employment, payroll


PATHS = ("eight", "gap", "zero8", "zeroGap", "keep8", "keepGap", "both8", "bothGap", "cashonly")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
GAP = ("gap", "zeroGap", "keepGap", "bothGap")
FREE = ("zero8", "zeroGap", "both8", "bothGap")
KEEP = ("keep8", "keepGap", "both8", "bothGap")


def active(term, day):
    return term > 2 or (term == 2 and day >= 2)


class Dock(banking.Dock):
    counters = optional = late_paths = PATHS

    def __init__(self, path, events=None):
        super().__init__(path)
        self.events = events
        self.draws = {}

    def settle(self, term, ask, start, queue, employer, wage):
        funded = super().settle(term, ask, start, queue, employer, wage)
        self.wages = tuple(wage)
        return funded

    def household_repayment(self, term, home, earned, due):
        # A home can owe nine under either protected or unprotected terms.
        # The exact draw, including its day, determines the collection rule.
        draw = self.draws.get((term - 1, home))
        if draw is None:
            require(not due, "inherited household debt without a loan")
            return 0
        day, principal, fee = draw
        require(principal + fee == due, "wrong inherited household claim")
        protected = 8 if active(term - 1, day) and self.path in KEEP else 0
        return min(due, max(0, earned - protected))

    def household_offer(self, run, day, home, position, ask, bank, price, stock, wallet, missed,
                        tax, discount, debt, barred, first, retry, seller):
        changed = active(self.term, day)
        reason = "purchase" if seller in SHOPS else retry if retry != "-" else first
        require(reason in ("purchase", "budget", "empty", "wait"), "unresolved retail choice")
        available = reason == "budget" and not debt and not barred and not (changed and self.path == "cashonly")
        names = SHOPS[::-1] if run == 5 else SHOPS
        offers = {}
        if available:
            for s in range(2):
                if not stock[s]:
                    continue
                gap = price[s] - discount - wallet
                require(0 < gap <= 8, "loan offered for an affordable or unfinanceable unit")
                amount = gap if changed and self.path in GAP else 8
                if amount <= bank:
                    offers[names[s]] = s, amount
        reply = "-"
        principal = fee = protected = 0
        if offers:
            pick = ask(day, "loan", home, list(offers) + ["wait"])
            reply = "wait"
            if pick != "wait":
                s, principal = offers[pick]
                reply = SHOPS[s]
                fee = 0 if changed and self.path in FREE else 1
                protected = 8 if changed and self.path in KEEP else 0
                require((self.term, home) not in self.draws, "duplicate household loan")
                self.draws[self.term, home] = day, principal, fee
        if changed and self.events is not None:
            self.events.append(dict(run=run, term=self.term, path=self.path, day=day, home=home,
                                    position=position, wallet=wallet, bank=bank, discount=discount,
                                    n_stock=stock[0], s_stock=stock[1], n_price=price[0], s_price=price[1],
                                    debt=debt, barred=barred, reason=reason, first=first, retry=retry,
                                    offered=bool(offers), reply=reply, principal=principal, fee=fee,
                                    due=principal + fee, protected=protected, tax=tax,
                                    earned=self.wages[home], missed=missed))
        return reply, principal, principal + fee


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings, bridges, *,
           events=None, rounds=ROUNDS, dock_type=Dock):
    records = dict(choices=choices, days=days, votes=votes, workers=workers, firms=firms,
                   talks=talks, flows=flows)
    # Publish observations only after the complete replay and all row checks pass.
    observed = [] if events is not None else None
    calls = replay_bridges(records, lots, contracts, openings, bridges, rounds,
                           lambda path: dock_type(path, observed), BRIDGES)
    if events is not None:
        require(len(observed) == 6 * len(rounds[2][1]) * 23 * 4, "missing post-treatment turns")
        events.extend(observed)
    return calls


def load():
    records = {name: read(f"debt-{name}.csv", header) for name, header in FILES.items()}
    return records, replay(**records)


def observations(data, *, rounds=ROUNDS, dock_type=Dock):
    """All post-treatment home-days, in lending order, before each possible draw."""
    events = []
    replay(**data, events=events, rounds=rounds, dock_type=dock_type)
    return events


def alignment(data, archive):
    """Compare the shared opening and all day-one actions with Banking Late."""
    def select(rows, path, term, day_one=False):
        omit = ("path", "call", "ms")
        out = []
        for row in rows:
            if row["path"] != path or row["term"] != term:
                continue
            if day_one and row["day"] not in ("0", "1") and row.get("stage") != "after":
                continue
            out.append({k: v for k, v in row.items() if k not in omit})
        return out

    drift = []
    for name, rows in data.items():
        for term in ("1", "2"):
            if term == "2" and name not in ("choices", "days", "votes", "workers", "firms", "talks", "openings"):
                continue  # Full-term totals may change after day one.
            day_one = term == "2" and name in ("choices", "days")
            previous = select(archive[name], "late", term, day_one)
            for path in PATHS:
                if previous != select(rows, path, term, day_one):
                    drift.append((name, term, path))
    return drift


def test_rules():
    """Check exact affordability, physical store identity and nonretroactive protection."""
    def trial(path, day=2, term=2, run=1, bank=8, price=(6, 8), stock=(1, 2), cash=3,
              debt=0, barred=False, reply=None, reason="budget", retry="-"):
        events, menus = [], []
        dock = Dock(path, events)
        dock.term, dock.wages = term, (0, 0, 16, 0)

        def ask(d, stage, actor, labels):
            require((d, stage, actor) == (day, "loan", 2), "wrong borrower or loan day")
            menus.append(tuple(labels))
            return reply or labels[0]

        result = dock.household_offer(run, day, 2, 1, ask, bank, price, stock, cash, 0, 0, 1,
                                     debt, barred, reason, retry, "none")
        require(len(events) == int(active(term, day)), "wrong start of observation window")
        return dock, result, menus, events

    for path in PATHS:
        _, result, _, _ = trial(path, day=1)
        require(result == ("north", 8, 9), "day-one loan changed")
        dock, result, menus, events = trial(path)
        if path == "cashonly":
            require(not menus and result == ("-", 0, 0), "cash-only borrowing")
            continue
        principal = 2 if path in GAP else 8
        claim = principal + int(path not in FREE)
        require(result == ("north", principal, claim) and menus == [("north", "south", "wait")]
                and events[0]["protected"] == (8 if path in KEEP else 0), "wrong amount, fee or reserve")
        require(dock.household_repayment(3, 2, 9, claim) == (1 if path in KEEP else claim),
                "collection ignored the contract")
        _, result, menus, _ = trial(path, reply="wait")
        require(menus and result == ("wait", 0, 0), "wait created debt")

    for price, label, physical in (((6, 8), "south", "north"), ((8, 6), "north", "south")):
        _, result, menus, _ = trial("gap", run=5, bank=2, price=price)
        require(menus == [(label, "wait")] and result == (physical, 2, 3), "swapped single-store offer")
    _, result, menus, _ = trial("zeroGap", run=5, reply="north")
    require(menus == [("south", "north", "wait")] and result == ("south", 4, 4),
            "used the other store's shortfall")
    _, result, _, _ = trial("gap", stock=(0, 1), reason="north", retry="budget")
    require(result == ("south", 4, 5), "rationed customer lost access to credit")
    for kwargs in (dict(bank=1), dict(stock=(0, 0)), dict(barred=True), dict(debt=1),
                   dict(reason="wait"), dict(reason="empty")):
        _, result, menus, _ = trial("gap", **kwargs)
        require(not menus and result == ("-", 0, 0), "ineligible or unfunded advance")

    # A warehouse wage of 16 funds repayment. The protected eight can still
    # be taxed. Both nine-credit claims have identical face values.
    def hire(day, stage, actor, labels):
        if stage == "dock" and actor != 2:
            return "leave"
        return "one" if stage == "plan" else list(labels)[0]

    books = replace(OPEN, wallet=(8, 12, 0, 36), cash=(83, 121), wholesale=84, debt=(0, 0, 9, 0))
    for t, day, expected in ((2, 1, (9, 0, 7)), (2, 2, (8, 1, 8)), (3, 1, (8, 1, 8))):
        dock, _, _, _ = trial("keep8", term=t, day=day)
        _, jobs, workers, _, _ = payroll(1, t+1, "keep8", "universal", hire, books, Employment(), dock=dock)
        h = workers[2]
        require(h["wage"] == 16 and (h["repay"], h["loss"], h["tax"]) == expected
                and jobs.loss[2] == expected[1], "incorrect protection date, wage priority, tax or write-off")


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

    choices = records["choices"]
    for i, row in enumerate(choices):
        if row["stage"] == "loan" and active(int(row["term"]), int(row["day"])):
            reject("choices", choices[:i] + choices[i+1:])
            reject("choices", choices[:i] + choices[i:i+1] + choices[i:])
            alter("choices", i, menu="wait")
            alter("choices", i, pick=next(x for x in row["menu"].split("/") if x != row["pick"]))
            break
    tested = set()
    for i, row in enumerate(records["days"]):
        path = row["path"]
        if path in tested or not active(int(row["term"]), int(row["day"])):
            continue
        for home in ("h0", "h1", "h2", "h3"):
            parts = row[home].split("/")
            if parts[8] == "0" and path != "cashonly":
                continue
            tested.add(path)
            for field in (8, 9):
                wrong = parts.copy()
                wrong[field] = str(int(wrong[field]) + 1)
                alter("days", i, **{home: "/".join(wrong)})
            # Preserve nominal cash while falsifying the household/bank split.
            parts[5] = str(int(parts[5]) + 1)
            alter("days", i, bank=str(int(row["bank"]) - 1), **{home: "/".join(parts)})
            break
    for path in KEEP:
        i = next(i for i, w in enumerate(records["workers"]) if w["path"] == path and w["term"] == "3")
        row = records["workers"][i]
        alter("workers", i, repay=str(int(row["repay"]) + 1), loss=str(int(row["loss"]) - 1))
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also check boundaries and reject damaged records")
    args = parser.parse_args()
    records, calls = load()
    previous, _ = banking.load()
    print(f"{len(records['days'])} days, {len(records['workers'])} household terms, "
          f"{len(calls)} calls, {len(records['choices']) - len(calls)} reused")
    print("Differences from Banking Late through day one of term two", alignment(records, previous))
    if args.test:
        print(test_denials(records), "damaged records rejected")
