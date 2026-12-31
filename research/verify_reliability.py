"""Replay proposed and applied seller replies and audit the eight matched markets."""
import argparse
from collections import Counter, defaultdict
from dataclasses import replace

from verify_wholesale import (CHOICES, CONTRACTS, DAYS, FILES, FIRMS, FLOWS, LOTS, OPEN, SHOPS,
                              TALKS, VOTES, WORKERS, Dock as WholesaleDock, Employment, payroll,
                              read, reject_damaged, replay_contracts, require, simulate)


PATHS = ("pilot", "buyer", "seller", "both", "oldno", "oldyes", "newno", "newyes")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
HOLDS = {"oldno": "decline", "oldyes": "match", "newno": "decline", "newyes": "match"}
GROUPS = (("pilot", "oldno", "oldyes"), ("both", "newno", "newyes"))


class Dock(WholesaleDock):
    counters = PATHS
    expensive = ()

    def apply_answer(self, term, proposal):
        # The underlying replay has already consumed and checked the real
        # seller decision. The intervention changes only what gets settled.
        return HOLDS.get(self.path, proposal) if term == 2 else proposal


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts):
    records = dict(choices=choices, days=days, votes=votes, workers=workers,
                   firms=firms, talks=talks, flows=flows)
    return replay_contracts(records, lots, contracts, ROUNDS, Dock)


def comparisons(choices, contracts):
    """Measure divergence after a valid replay. Different legal model answers are evidence."""
    before, replies = defaultdict(list), defaultdict(dict)
    for row in choices:
        if row["term"] != "2":
            continue
        key = row["run"], row["path"]
        if row["stage"] in ("after", "quote", "bid"):
            before[key].append(tuple(row[k] for k in ("policy", "stage", "actor", "menu", "pick")))
        if row["stage"] == "answer":
            replies[key][SHOPS[int(row["actor"])]] = row["pick"]
    alignment, by_path = {}, defaultdict(Counter)
    for run in map(str, range(1, 7)):
        for anchor, no, yes in GROUPS:
            for left, right in ((anchor, no), (anchor, yes), (no, yes)):
                a, b = (run, left), (run, right)
                if before[a] != before[b]:
                    status = "different ballots, quote or bids"
                elif replies[a] != replies[b]:
                    status = "different raw replies"
                elif not replies[a]:
                    status = "same, no counter"
                else:
                    status = "same, with counter"
                alignment[run, left, right] = status
    for row in contracts:
        if row["term"] != "2":
            continue
        key = row["run"], row["path"]
        counts = by_path[key]
        counts[row["bid"]] += 1
        if row["bid"] == "counter":
            proposed = replies[key][row["shop"]]
            counts["proposal " + proposed] += 1
            counts["applied " + row["answer"]] += 1
            counts["changed"] += proposed != row["answer"]
    return alignment, by_path


def report(choices, contracts):
    alignment, by_path = comparisons(choices, contracts)
    print("Term 2 agreement before settlement, ignoring timing, usage and call numbers")
    for anchor, no, yes in GROUPS:
        for a, b in ((anchor, no), (anchor, yes), (no, yes)):
            print(a, "vs", b, dict(Counter(alignment[str(run), a, b] for run in range(1, 7))))
    print("Term 2 counters and replies. A changed reply differs from that seller's own proposal.")
    for path in PATHS:
        rows = [by_path[str(run), path] for run in range(1, 7)]
        totals = sum(rows, Counter())
        print(path, "accept", totals["accept"], "reject", totals["reject"], "counter", totals["counter"],
              "proposed matches", totals["proposal match"], "applied matches", totals["applied match"],
              "changed replies", totals["changed"])
        if path in HOLDS:
            print("  runs without counters", sum(not r["counter"] for r in rows),
                  "with counters but no changed replies", sum(r["counter"] > 0 and not r["changed"] for r in rows),
                  "with changed replies", sum(r["changed"] > 0 for r in rows))


def test_rules():
    """Exercise both interventions even when no live bid reaches the seller."""
    def trial(path, term, bids=("counter", "reject"), reply="decline", failed=False):
        dock = Dock(path)
        dock.stock = []
        dock.failed = failed
        dock.supplier = 84 if failed else 0
        start = replace(OPEN, cash=(60, 144), stock=(0, 1), warehouse=0, eaten=31,
                        wholesale=84 - dock.supplier)
        calls = []

        def ask(day, stage, actor, labels, *visible):
            calls.append((stage, actor))
            if stage == "bid":
                return bids[actor]
            return {"quote": "seven", "answer": reply, "plan": "one"}.get(stage, list(labels)[0])

        funded, jobs, _, _, _ = payroll(1, term, path, "none", ask, start, Employment(), dock=dock)
        days, closing = simulate(1, term, path, "none", ask, ((), ()), funded, jobs=jobs, dock=dock)
        flow = dock.finish(days, closing)
        return dock.contracts[term], calls, days, flow

    for path in PATHS:
        for raw in ("decline", "match"):
            (n, s), calls, days, flow = trial(path, 2, reply=raw)
            applied = HOLDS.get(path, raw)
            paid = 6 if applied == "match" else 0
            require(calls[3:5] == [("answer", 0), ("staff", 0)] and n["answer"] == applied
                    and n["rate"] == n["paid"] == flow["receipts"] == paid
                    and n["requested"] == (2 if paid else 0) and flow["price"] == 8
                    and s["bid"] == "reject" and s["answer"] == "-" and not s["paid"]
                    and days[0]["s_sold"] == 1 and ("order", 1) not in calls,
                    "wrong model call, applied rate, opening payment or retained shelf sale")
        if path not in HOLDS:
            continue
        contracts, calls, _, _ = trial(path, 2, ("counter", "counter"))
        require(calls[3:5] == [("answer", 0), ("answer", 1)]
                and all(c["answer"] == HOLDS[path] for c in contracts), "missed second seller decision")
        contracts, calls, _, _ = trial(path, 2, ("accept", "reject"))
        require(not any(stage == "answer" for stage, _ in calls)
                and [c["rate"] for c in contracts] == [7, 0], "invented a counteroffer")
        raw = "match" if HOLDS[path] == "decline" else "decline"
        for term in (3, 4):
            (n, _), _, _, _ = trial(path, term, reply=raw)
            require(n["answer"] == raw, "intervention continued after term two")
        contracts, calls, _, _ = trial(path, 3, failed=True)
        require(all(c["bid"] == "closed" and c["requested"] == 0 for c in contracts)
                and not any(stage in ("quote", "bid", "answer", "plan", "dock", "order")
                            for stage, _ in calls), "failed seller resumed trading")


def test_denials(choices, days, votes, workers, firms, talks, flows, lots, contracts):
    test_rules()
    data = dict(choices=choices, days=days, votes=votes, workers=workers, firms=firms,
                talks=talks, flows=flows, lots=lots, contracts=contracts)
    count = reject_damaged(data, replay, PATHS)

    def reject(**changes):
        nonlocal count
        try:
            replay(**{**data, **changes})
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    def change(rows, i, **fields):
        return rows[:i] + [dict(rows[i], **fields)] + rows[i + 1:]

    seen = set()
    for i, row in enumerate(choices):
        if row["stage"] != "answer":
            continue
        held = row["term"] == "2" and row["path"] in HOLDS
        if held in seen:
            continue
        seen.add(held)
        reject(choices=choices[:i] + choices[i + 1:])
        reject(choices=change(choices, i, pick="accept"))
        altered = change(choices, i, pick="decline" if row["pick"] == "match" else "match")
        if held:
            # The alternate valid raw answer changes the diagnostic, not the
            # binding contract. A CSV alone cannot attest the original model response.
            replay(**{**data, "choices": altered})
        else:
            reject(choices=altered)
    for path in HOLDS:
        i = next(i for i, row in enumerate(contracts) if row["path"] == path and row["term"] == "2")
        j = i + int(contracts[i]["bid"] != "counter" and contracts[i + 1]["bid"] == "counter")
        row = contracts[j]
        answer = "decline" if row["answer"] == "match" else "match"
        rate = int(row["quote"]) - 1 if answer == "match" else 0
        reject(contracts=change(contracts, j, answer=answer, rate=str(rate), paid=str(rate * int(row["delivered"]))))
        reject(contracts=change(contracts, j, paid=str(int(row["paid"]) + 1)))
        i = next(i for i, row in enumerate(days) if row["path"] == path and row["term"] == "2")
        reject(days=change(days, i, wholesale=str(int(days[i]["wholesale"]) + 1),
                           n_cash=str(int(days[i]["n_cash"]) - 1)))
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check intervention rules and reject damaged records")
    args = parser.parse_args()
    records = {name: read(f"reliability-{name}.csv", header) for name, header in FILES.items()}
    calls = replay(**records)
    print(f"{len(records['days'])} days, {len(records['votes'])} ballots, {len(records['contracts'])} contracts, "
          f"{len(calls)} calls, {len(records['choices']) - len(calls)} reused")
    report(records["choices"], records["contracts"])
    if args.test:
        print(test_denials(**records), "damaged records rejected")
