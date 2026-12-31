"""Replay seven descriptions of the same fixed loan, including the stock at each household's turn."""
import argparse
from dataclasses import replace

import verify_debt as debt
import verify_framing as framing
from verify_debt import (BRIDGES, CHOICES, CONTRACTS, DAYS, FILES, FIRMS, FLOWS, LOTS, OPENINGS,
                         TALKS, VOTES, WORKERS, active, read, require)


PATHS = ("priceClassic", "priceCurrent", "shortForm", "useLoan", "borrow", "useEight", "borrowEight")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
OPEN = replace(debt.OPEN, wallet=(7, 9, 15, 25))


class Dock(debt.Dock):
    opening = OPEN
    counters = optional = late_paths = PATHS


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings, bridges, *, events=None):
    return debt.replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings,
                       bridges, events=events, rounds=ROUNDS, dock_type=Dock)


def load():
    data = {name: read(f"price-{name}.csv", header) for name, header in FILES.items()}
    return data, replay(**data)


def observations(data):
    return debt.observations(data, rounds=ROUNDS, dock_type=Dock)


def alignment(data, events=None):
    return framing.alignment(data, observations(data) if events is None else events, paths=PATHS)


def test_rules():
    """Unequal shelves, full funding, collection and the physical store behind a swapped label."""
    require(sum(OPEN.wallet) == 56 and sum(OPEN.cash) + OPEN.wholesale + OPEN.bank + sum(OPEN.wallet) == 376,
            "wrong Price opening balance")
    for path in PATHS:
        events, menus = [], []
        dock = Dock(path, events)
        dock.term, dock.wages = 2, (0, 0, 0, 0)

        def ask(day, stage, actor, labels):
            if stage != "loan":
                return next(iter(labels))
            menus.append(tuple(labels))
            return "wait" if day == 3 else "north"

        def loan(day, bank):
            return dock.household_offer(5, day, 0, 1, ask, bank, (6, 8), (1, 2), 4,
                                        day-1, 0, 1, 0, False, "budget", "-", "none")

        require(loan(2, 7) == ("-", 0, 0) and not menus, "partial funding")
        require(loan(3, 8) == ("wait", 0, 0) and not dock.draws, "refusal created a claim")
        require(loan(4, 8) == ("south", 8, 9) and menus == [("south", "north", "wait")]*2,
                "wrong store, principal or fee")
        require(dock.household_repayment(3, 0, 7, 9) == 7 and dock.household_repayment(3, 0, 12, 9) == 9,
                "wrong household collection")
        require([e["offered"] for e in events] == [False, True, True] and
                [e["reply"] for e in events] == ["-", "wait", "south"], "incorrect loan observations")
        dock.before_staffing(2, ask, replace(OPEN, cash=(68, 190)))
        dock.bridges[2]["principal"] = 9
        _, _, recovered = dock.settle_bridge(8, 2, 0, ask)
        require(recovered == 10 and dock.bridges[2]["closing"] == 22, "collection preceded release")


def test_denials(data):
    test_rules()
    count = framing.reject_loan_damage(data, replay, PATHS)
    # Keep the wallet and face value intact but swap the seller on a funded purchase.
    # Cover the label exchange separately when such a purchase exists in that run.
    tested = set()
    for i, day in enumerate(data["days"]):
        swapped = day["run"] == "5"
        if swapped in tested or not active(int(day["term"]), int(day["day"])):
            continue
        for home in ("h0", "h1", "h2", "h3"):
            receipt = day[home].split("/")
            if receipt[8] != "8":
                continue
            receipt[2] = receipt[7] = "south" if receipt[2] == "north" else "north"
            days = data["days"].copy()
            days[i] = dict(day, **{home: "/".join(receipt)})
            try:
                replay(**{**data, "days": days})
            except ValueError:
                count += 1
                tested.add(swapped)
            else:
                raise AssertionError("accepted a loan settled at the wrong store")
            break
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check fixed terms and reject corrupted settlements")
    args = parser.parse_args()
    records, calls = load()
    events = observations(records)
    print(f"{len(records['days'])} days, {len(records['workers'])} household terms, "
          f"{len(events)} post-switch turns, {len(calls)} fresh calls, {len(records['choices'])-len(calls)} reused")
    print("Alignment flags", alignment(records, events))
    if args.test:
        print(test_denials(records), "damaged records rejected")
