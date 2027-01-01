"""Rebuild the Capacity markets and check both verbal and anonymous borrowing choices."""
import argparse
from dataclasses import replace
from itertools import combinations

import verify_debt as debt
import verify_framing as framing
import verify_sequence as sequence
from verify_learning import SHOPS, read, require
from verify_sequence import (BRIDGES, CHOICES, CONTRACTS, DAYS, FILES, FIRMS, FLOWS, LOTS, OPENINGS,
                             TALKS, VOTES, WORKERS, active, two_stores)


PATHS = ("capJoint", "capBase", "capWords", "capMath", "capBoth", "capCodes")
SPLIT = PATHS[1:]
GATES = {p: ("a", "b") if p == "capCodes" else ("take", "wait") for p in SPLIT}
PAIRS = (("capJoint", "capBase"), ("capBase", "capWords"), ("capBase", "capMath"),
         ("capWords", "capBoth"), ("capMath", "capBoth"), ("capBoth", "capCodes"))
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
OPEN = replace(debt.OPEN, wallet=(4, 12, 19, 21))


class Dock(sequence.Dock):
    opening = OPEN
    counters = optional = late_paths = PATHS
    gates = GATES


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings, bridges, *, events=None):
    return debt.replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings,
                       bridges, events=events, rounds=ROUNDS, dock_type=Dock)


def load():
    data = {name: read(f"capacity-{name}.csv", schema) for name, schema in FILES.items()}
    return data, replay(**data)


def observations(data):
    return debt.observations(data, rounds=ROUNDS, dock_type=Dock)


def alignment(data, events=None):
    """Compare first two-store decisions directly, even when a third path has no such offer."""
    if events is None:
        events = observations(data)
    flags = framing.alignment(data, events, paths=PATHS, offer_stages=("loan", "loanGate"))
    first = sequence.dual_histories(data, events)
    flags["no_dual"] = [(r, p) for r in range(1, 7) for p in PATHS if (r, p) not in first]
    flags["pre_dual"] = [(r, p, q) for r in range(1, 7) for p, q in combinations(PATHS, 2)
                         if (r, p) in first and (r, q) in first and first[r, p] != first[r, q]]
    return flags


def test_rules():
    require(sum(OPEN.wallet) == 56 and sum(OPEN.cash)+OPEN.wholesale+OPEN.bank+sum(OPEN.wallet) == 376,
            "wrong opening balance")

    def trial(path, reply, day=2, stock=(1, 2), bank=8, seller="north"):
        events, calls = [], []
        dock = Dock(path, events)
        dock.term, dock.wages = 2, (0, 0, 0, 0)

        def ask(when, stage, actor, labels):
            require((when, actor) == (day, 0) and not dock.draws and not events, "premature posting")
            calls.append((stage, tuple(labels)))
            return reply if stage == "loanGate" else seller

        try:
            result = dock.household_offer(5, day, 0, 1, ask, bank, (6, 8), stock, 4,
                                          day-1, 0, 0, 0, False, "budget", "-", "none")
        except ValueError:
            require(not events and not dock.draws, "invalid decision created a loan")
            raise
        require(len(events) == int(day > 1) and bool(dock.draws) == bool(result[1]), "wrong draw count")
        if result[1]:
            require(dock.household_repayment(3, 0, 4, 9) == 4 and dock.household_repayment(3, 0, 20, 9) == 9,
                    "changed loan economics")
        return result, calls

    sale = ("south", 8, 9)
    both = SHOPS[::-1]+("wait",)
    require(trial("capJoint", None) == (sale, [("loan", both)]), "split the joint control")
    for p in SPLIT:
        yes, no = ("a", "b") if p == "capCodes" else ("take", "wait")
        gate = ("loanGate", (yes, no))
        require(trial(p, yes) == (sale, [gate, ("loanStore", SHOPS[::-1])]), "wrong label or settlement")
        require(trial(p, no) == (("wait", 0, 0), [gate]), "purchase after refusal")
        require(trial(p, yes, day=1) == (sale, [("loan", both)]), "gate before switch")
        require(trial(p, no, stock=(0, 1)) == (sale, [("loan", ("north", "wait"))]), "single-store gate")
        require(trial(p, yes, bank=7) == (("-", 0, 0), []), "unfunded loan")
        for reply, seller in ((None, "north"), ("take" if p == "capCodes" else "a", "north"), (yes, "wait")):
            try:
                trial(p, reply, seller=seller)
            except ValueError:
                continue
            raise AssertionError("accepted an invalid gate or seller")


def test_denials(data):
    test_rules()
    count = sequence.reject_sequence_damage(data, replay, PATHS, GATES)
    rows = data["choices"]
    for i, r in enumerate(rows):
        if r["path"] != "capCodes" or r["stage"] != "loanGate":
            continue
        for change in (dict(pick="take" if r["pick"] == "a" else "wait"),
                       dict(menu="/".join(reversed(r["menu"].split("/"))))):
            try:
                replay(**{**data, "choices": rows[:i]+[dict(r, **change)]+rows[i+1:]})
            except ValueError:
                count += 1
            else:
                raise AssertionError("accepted corrupted anonymous decision")
        break
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check labels, gate branches and damaged evidence")
    args = parser.parse_args()
    records, calls = load()
    events = observations(records)
    print(f"{len(records['days'])} days, {len(records['workers'])} household terms, "
          f"{len(events)} post-switch turns, {len(calls)} fresh calls, {len(records['choices'])-len(calls)} reused")
    print("Alignment flags", alignment(records, events))
    if args.test:
        print(test_denials(records), "damaged records rejected")
