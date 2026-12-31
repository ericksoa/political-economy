"""Replay six household loan descriptions with identical economics and fresh opening wallets."""
import argparse
from collections import defaultdict
from dataclasses import replace

import verify_debt as debt
from verify_debt import (BRIDGES, CHOICES, CONTRACTS, DAYS, FILES, FIRMS, FLOWS, LOTS, OPENINGS,
                         TALKS, VOTES, WORKERS, active, read, reject_damaged, require)


PATHS = ("classic", "current", "omitCash", "bundle", "brief", "loanFields")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
OPEN = replace(debt.OPEN, wallet=(5, 11, 17, 23))


class Dock(debt.Dock):
    opening = OPEN
    counters = optional = late_paths = PATHS


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings, bridges, *, events=None):
    return debt.replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, openings,
                       bridges, events=events, rounds=ROUNDS, dock_type=Dock)


def load():
    data = {name: read(f"framing-{name}.csv", header) for name, header in FILES.items()}
    return data, replay(**data)


def observations(data):
    """Each home at its actual turn after ordinary shopping, starting term 2 day 2."""
    return debt.observations(data, rounds=ROUNDS, dock_type=Dock)


def alignment(data, events=None, *, paths=PATHS, offer_stages=("loan",)):
    """Report differences even when both paths have legal choices and balanced books."""
    if events is None:
        events = observations(data)
    repeat, common = [], []
    for name in FILES:
        rows = data[name]

        def selected(**match):
            ignore = set(match) | {"ms"}
            return [{k: v for k, v in r.items() if k not in ignore} for r in rows
                    if match.items() <= r.items()]

        if selected(run="1") != selected(run="6"):
            repeat.append(name)
        prior = selected(term="1", path=paths[0])
        for p in paths[1:]:
            if prior != selected(term="1", path=p):
                common.append((name, p))

    # Ignore fresh call numbers and latency. Stop at the first funded loan
    # menu, before including its pick or any consequences of that choice.
    prefix, menus, states = defaultdict(list), {}, {}
    for r in data["choices"]:
        term, day = int(r["term"]), int(r["day"])
        key = int(r["run"]), r["path"]
        if term < 2 or key in menus:
            continue
        action = tuple(r[k] for k in ("term", "policy", "day", "stage", "actor", "menu"))
        if r["stage"] in offer_stages and active(term, day):
            # In a split decision the displayed question differs by design.
            # Replay checks its actual menu. Match the actor, time, policy and physical state here.
            menus[key] = action if len(offer_stages) == 1 else (term, day, r["actor"], r["policy"])
        else:
            prefix[key].append(action + (r["pick"],))
    for e in events:
        key = e["run"], e["path"]
        if key not in states and e["offered"]:
            states[key] = {k: v for k, v in e.items()
                           if k not in ("path", "reply", "principal", "fee", "due", "protected")}
    require(menus.keys() == states.keys(), "first eligible offer and recorded request disagree")
    missing, drift = [], []
    for run in range(1, 7):
        base = run, paths[0]
        for p in paths:
            key = run, p
            if key not in menus:
                missing.append(key)
            if (prefix[key] != prefix[base] or menus.get(key) != menus.get(base)
                    or states.get(key) != states.get(base)):
                drift.append(key)
    unsigned = [(int(r["run"]), r["path"], r["shop"]) for r in data["contracts"]
                if r["term"] == "2" and r["rate"] == "0"]
    return dict(repeat=repeat, common_opening=common, unsigned=unsigned, pre_offer=drift, no_offer=missing)


def test_rules():
    """Even a one-credit shortage needs a full eight. No description protects the wallet."""
    require(sum(OPEN.cash) + OPEN.wholesale + sum(OPEN.wallet) + OPEN.bank == 376 and
            sum(OPEN.wallet) == 56, "wrong opening cash")
    for path in PATHS:
        events, menus = [], []
        dock = Dock(path, events)
        dock.term, dock.wages = 2, (0, 0, 0, 0)

        def ask(day, stage, actor, labels):
            menus.append(tuple(labels))
            return "wait" if day == 3 else next(iter(labels))

        def loan(day, bank):
            return dock.household_offer(5, day, 0, 1, ask, bank, (8, 8), (1, 0), 7,
                                        day - 1, 0, 0, 0, False, "budget", "-", "none")

        require(loan(2, 7) == ("-", 0, 0) and not menus, "partial funding")
        require(loan(3, 8) == ("wait", 0, 0) and not dock.draws, "refusal changed finances")
        require(loan(4, 8) == ("north", 8, 9) and menus == [("south", "wait")] * 2
                and dock.household_repayment(3, 0, 7, 9) == 7, "wrong label, amount, fee or protection")
        require([e["offered"] for e in events] == [False, True, True], "wrong eligibility timeline")
        dock.before_staffing(2, ask, replace(OPEN, cash=(68, 190)))
        dock.bridges[2]["principal"] = 9
        _, _, recovered = dock.settle_bridge(8, 2, 0, ask)
        require(recovered == 10 and dock.bridges[2]["closing"] == 22, "collection preceded release")


def test_denials(data):
    test_rules()
    return reject_loan_damage(data, replay, PATHS)


def reject_loan_damage(data, replay, paths):
    count = reject_damaged(data, replay, paths)

    def reject(name, rows):
        nonlocal count
        try:
            replay(**{**data, name: rows})
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    def alter(name, i, **changes):
        rows = data[name].copy()
        rows[i] = dict(rows[i], **changes)
        reject(name, rows)

    # A redistributed wallet still leaves the aggregate unchanged.
    homes = data["workers"].copy()
    for i, amount in enumerate(debt.OPEN.wallet):
        homes[i] = dict(homes[i], opening=str(amount))
    reject("workers", homes)
    seen = set()
    for i, row in enumerate(data["choices"]):
        if row["path"] in seen or row["stage"] != "loan" or not active(int(row["term"]), int(row["day"])):
            continue
        seen.add(row["path"])
        reject("choices", data["choices"][:i] + data["choices"][i+1:])
        alter("choices", i, menu="wait")
        alter("choices", i, pick=next(x for x in row["menu"].split("/") if x != row["pick"]))
    seen.clear()
    for i, row in enumerate(data["days"]):
        if row["path"] in seen or not active(int(row["term"]), int(row["day"])):
            continue
        for key in ("h0", "h1", "h2", "h3"):
            receipt = row[key].split("/")
            if receipt[8] != "8":
                continue
            seen.add(row["path"])
            receipt[9] = "8"
            alter("days", i, **{key: "/".join(receipt)})
            receipt[8] = "7"
            alter("days", i, **{key: "/".join(receipt)})
            break
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="test fixed terms and reject damaged evidence")
    args = parser.parse_args()
    records, calls = load()
    checks = alignment(records)
    print(f"{len(records['days'])} days, {len(records['workers'])} household terms, "
          f"{len(calls)} fresh calls, {len(records['choices'])-len(calls)} reused")
    print("Alignment flags", checks)
    if args.test:
        print(test_denials(records), "damaged records rejected")
