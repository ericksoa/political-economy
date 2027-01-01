"""Replay joint and sequential loan choices with no settlement between the gate and store."""
import argparse
from collections import defaultdict
from dataclasses import replace

import verify_debt as debt
import verify_framing as framing
from verify_debt import (BRIDGES, CHOICES, CONTRACTS, DAYS, FILES, FIRMS, FLOWS, LOTS, OPENINGS,
                         TALKS, VOTES, WORKERS, active, read, require)
from verify_learning import SHOPS


PATHS = ("oldJoint", "oldSplit", "nowJoint", "nowSplit", "shortJoint", "shortSplit")
PAIRS = tuple(zip(PATHS[::2], PATHS[1::2]))
SPLIT = PATHS[1::2]
GATES = {p: ("take", "wait") for p in SPLIT}
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
OPEN = replace(debt.OPEN, wallet=(6, 10, 18, 22))


class Dock(debt.Dock):
    opening = OPEN
    counters = optional = late_paths = PATHS
    gates = GATES

    def household_offer(self, run, day, home, position, ask, *state):
        def choose(when, stage, actor, labels):
            if self.path not in self.gates or not active(self.term, when) or len(labels) != 3:
                return ask(when, stage, actor, labels)
            stores = SHOPS[::-1] if run == 5 else SHOPS
            require(stage == "loan" and tuple(labels) == stores + ("wait",), "invalid funded options")
            options = self.gates[self.path]
            gate = ask(when, "loanGate", actor, options)
            require(gate in options, "invalid loan decision")
            if gate == options[1]:
                return "wait"
            # No mutation or other household can intervene. The existing loan
            # rules decode the selected raw label and settle one purchase.
            pick = ask(when, "loanStore", actor, stores)
            require(pick in stores, "missing or invalid store after acceptance")
            return pick

        return super().household_offer(run, day, home, position, choose, *state)


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings, bridges, *, events=None):
    return debt.replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings,
                       bridges, events=events, rounds=ROUNDS, dock_type=Dock)


def load():
    data = {name: read(f"sequence-{name}.csv", header) for name, header in FILES.items()}
    return data, replay(**data)


def observations(data):
    return debt.observations(data, rounds=ROUNDS, dock_type=Dock)


def two_stores(e):
    return e["offered"] and e["n_stock"] > 0 and e["s_stock"] > 0


def dual_histories(data, events):
    """All actions leading up to the first funded two-store offer, excluding its answer."""
    first, prefix = {}, defaultdict(list)
    for e in events:
        if two_stores(e):
            first.setdefault((e["run"], e["path"]), e)
    stopped = set()
    for r in data["choices"]:
        key = int(r["run"]), r["path"]
        if key not in first or key in stopped or int(r["term"]) < 2:
            continue
        e = first[key]
        if (r["stage"] in ("loan", "loanGate") and
                (int(r["term"]), int(r["day"]), int(r["actor"])) == (e["term"], e["day"], e["home"])):
            stopped.add(key)
        else:
            prefix[key].append(tuple(r[k] for k in ("term", "day", "policy", "stage", "actor", "menu", "pick")))
    require(stopped == first.keys(), "missing first two-store request")

    def before(e):
        return {k: v for k, v in e.items() if k not in ("path", "reply", "principal", "fee", "due", "protected")}

    return {key: (before(e), prefix[key]) for key, e in first.items()}


def alignment(data, events=None):
    """Check the first post-switch offer across all paths and first two-store offer within each pair."""
    if events is None:
        events = observations(data)
    flags = framing.alignment(data, events, paths=PATHS, offer_stages=("loan", "loanGate"))
    first = dual_histories(data, events)
    flags["no_dual"] = [(r, p) for r in range(1, 7) for p in PATHS if (r, p) not in first]
    flags["pre_dual"] = []
    for run in range(1, 7):
        for joint, split in PAIRS:
            left, right = (run, joint), (run, split)
            if left in first and right in first and first[left] != first[right]:
                flags["pre_dual"].append(right)
    return flags


def test_rules():
    """Exercise both branches even if the recorded markets never reach a two-store choice."""
    require(sum(OPEN.wallet) == 56 and sum(OPEN.cash)+OPEN.wholesale+OPEN.bank+sum(OPEN.wallet) == 376,
            "opening balance")

    def trial(path, run=1, day=2, stock=(2, 1), bank=8, gate="take", pick="north"):
        calls, events = [], []
        dock = Dock(path, events)
        dock.term, dock.wages = 2, (0, 0, 0, 0)

        def ask(when, stage, actor, menu):
            require((when, actor) == (day, 1) and not dock.draws and not events, "premature settlement")
            calls.append((stage, tuple(menu)))
            return gate if stage == "loanGate" else pick

        try:
            result = dock.household_offer(run, day, 1, 3, ask, bank, (6, 8), stock, 4, day-1, 0, 1, 0,
                                          False, "budget", "-", "none")
        except ValueError:
            require(not dock.draws and not events, "failed decision created a loan")
            raise
        require(len(events) == int(day > 1) and bool(dock.draws) == bool(result[1]), "incorrect loan count")
        if result[1]:
            require(dock.household_repayment(3, 1, 7, 9) == 7, "unexpected household protection")
        return result, calls

    for joint, split in PAIRS:
        for path in (joint, split):
            require(trial(path, day=1) == (("north", 8, 9), [("loan", SHOPS+("wait",))]), "early split")
            require(trial(path, stock=(1, 0)) == (("north", 8, 9), [("loan", ("north", "wait"))]),
                    "split a single store")
            require(trial(path, bank=7) == (("-", 0, 0), []), "unfunded choice")
        gate = ("loanGate", ("take", "wait"))
        require(trial(split, gate="wait") == (("wait", 0, 0), [gate]), "seller or payment after refusal")
        for run, stores, physical in ((1, SHOPS, "north"), (5, SHOPS[::-1], "south")):
            require(trial(joint, run) == ((physical, 8, 9), [("loan", stores+("wait",))]), "wrong joint sale")
            require(trial(split, run) == ((physical, 8, 9), [gate, ("loanStore", stores)]), "wrong split sale")
        for bad in (dict(gate=None), dict(gate="north"), dict(pick="wait"), dict(pick=None)):
            try:
                trial(split, **bad)
            except ValueError:
                continue
            raise AssertionError("accepted incomplete or invalid split loan")


def test_denials(data):
    test_rules()
    return reject_sequence_damage(data, replay, PATHS, GATES)


def reject_sequence_damage(data, replay, paths, gates):
    count = framing.reject_loan_damage(data, replay, paths)
    rows = data["choices"]

    def reject(changes):
        nonlocal count
        events = []
        try:
            replay(**{**data, **changes}, events=events)
        except ValueError:
            require(not events, "partial observations escaped a failed replay")
            count += 1
            return
        raise AssertionError(f"accepted damaged sequence {count+1}")

    def alter(i, **fields):
        reject(dict(choices=rows[:i]+[dict(rows[i], **fields)]+rows[i+1:]))

    seen = set()
    for i, gate in enumerate(rows):
        key = gate["pick"], gate["run"] == "5"
        if gate["stage"] != "loanGate" or key in seen:
            continue
        seen.add(key)
        reject(dict(choices=rows[:i]+rows[i+1:]))
        take, wait = gates[gate["path"]]
        alter(i, pick=wait if gate["pick"] == take else take)
        alter(i, stage="loan")
        if gate["pick"] == take:
            store = rows[i+1]
            require(store["stage"] == "loanStore", "expected store after take")
            reject(dict(choices=rows[:i+1]+rows[i+2:]))
            reject(dict(choices=rows[:i+2]+rows[i+1:]))
            alter(i+1, call=gate["call"])
            alter(i+1, actor=str((int(gate["actor"])+1) % 4))
            alter(i+1, ms="20000")
            alter(i+1, menu="/".join(reversed(store["menu"].split("/"))))
            alter(i+1, pick="north" if store["pick"] == "south" else "south")
        else:
            orphan = dict(gate, stage="loanStore", menu="north/south", pick="north", call=str(int(gate["call"])+1))
            reject(dict(choices=rows[:i+1]+[orphan]+rows[i+1:]))
            days = data["days"].copy()
            index = next(k for k, d in enumerate(days) if all(d[f] == gate[f] for f in ("run", "term", "path", "day")))
            field = "h"+gate["actor"]
            receipt = days[index][field].split("/")
            receipt[8:] = ["8", "9"]
            days[index] = dict(days[index], **{field: "/".join(receipt)})
            reject(dict(days=days))
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check decision branches and reject damaged records")
    args = parser.parse_args()
    records, calls = load()
    events = observations(records)
    print(f"{len(records['days'])} days, {len(records['workers'])} household terms, "
          f"{len(events)} post-switch turns, {len(calls)} fresh calls, {len(records['choices'])-len(calls)} reused")
    print("Alignment flags", alignment(records, events))
    if args.test:
        print(test_denials(records), "damaged records rejected")
