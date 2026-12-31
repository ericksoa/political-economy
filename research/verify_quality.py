"""Audit scored calls, reconstruct each chosen action and replay its market settlement."""
import argparse
import re
from dataclasses import replace
from decimal import Decimal

from verify_learning import check_answer
from verify_wholesale import (CHOICES, CONTRACTS, DAYS, FILES as WHOLESALE_FILES, FIRMS, FLOWS,
                              LOTS, OPEN as ORIGINAL, TALKS, VOTES, WORKERS, Dock as WholesaleDock,
                              expect, read, reject_damaged, replay_contracts, require)


BALLOTS = "run,term,path,call,order,menu,pick,scores,ms,input,output"
FILES = dict(WHOLESALE_FILES, ballots=BALLOTS)
PATHS = ("normal", "facts", "cycle", "blend")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, PATHS) for t in range(1, 5)]
OPEN = replace(ORIGINAL, cash=(131, 136), wholesale=21)
MENUS = {"quote": ("three", "five", "seven"), "bid": ("accept", "counter", "reject"),
         "answer": ("match", "decline")}


class Dock(WholesaleDock):
    opening = OPEN
    counters = PATHS
    expensive = ()


def underlying_count(calls, ballots):
    """The negotiations in the fresh logical call list are replaced by their scored calls."""
    return len(ballots) + sum(row["stage"] not in MENUS for row in calls)


def distribution(row, menu, canonical, tag):
    check_answer(row, tag, menu)
    values = row["scores"].split("/")
    require(len(values) == len(menu) and
            all(re.fullmatch(r"-?[0-9]+(?:\.[0-9]+)?(?:[Ee][+-]?[0-9]{1,3})?", v) for v in values),
            f"{tag}: malformed scores")
    scores = dict(zip(menu, map(Decimal, values)))
    # Check the service's tolerance in the same canonical order as DecisionClient.
    total = 0.0
    for name in canonical:
        require(0 <= scores[name] <= 1, f"{tag}: score out of range")
        total += float(scores[name])
    require(abs(total - 1) <= 0.0002 and scores[row["pick"]] == max(scores.values()),
            f"{tag}: invalid distribution or nonmaximal selection")
    return scores


def verify_ballots(calls, ballots):
    """Bind each physical request to one independently verified logical call."""
    stream = iter(ballots)
    fields = set(BALLOTS.split(","))
    for call in calls:
        if call["stage"] not in MENUS:
            continue
        keys = {key: call[key] for key in ("run", "term", "path", "call")}
        tag = f"run {call['run']} term {call['term']} {call['path']} call {call['call']}"
        require(call["term"] in ("2", "3", "4") and call["path"] in PATHS,
                f"{tag}: unexpected negotiation")
        labels = MENUS[call["stage"]]
        rotation = {"2": 1, "3": 2}.get(call["run"], 0) % len(labels)
        expect(call, tag, menu="/".join(labels[rotation:] + labels[:rotation]))
        cycle = call["path"] in ("cycle", "blend")
        orders = range(len(labels)) if cycle else (rotation,)
        totals = dict.fromkeys(labels, Decimal(0))
        parts = []
        for order in orders:
            row = next(stream, None)
            where = f"{tag} order {order}"
            require(isinstance(row, dict) and row.keys() == fields and
                    all(isinstance(x, str) for x in row.values()), f"{where}: missing or malformed ballot")
            menu = labels[order:] + labels[:order]
            expect(row, where, **keys, order=order, menu="/".join(menu))
            for action, score in distribution(row, menu, labels, where).items():
                totals[action] += score
            parts.append(row)
        # All actions have the same denominator. Stable max resolves ties in
        # canonical action order. A single call preserves the service's pick.
        pick = max(labels, key=totals.get) if cycle else parts[0]["pick"]
        expect(call, tag, pick=pick)
        for field in ("input", "output"):
            usage = [int(r[field]) for r in parts]
            expect(call, tag, **{field: -1 if -1 in usage else sum(usage)})
        require(int(call["ms"]) >= sum(int(r["ms"]) for r in parts), f"{tag}: missing elapsed time")
    require(next(stream, None) is None, "extra negotiation ballot")


def replay(choices, days, votes, workers, firms, talks, flows, lots, contracts, ballots):
    records = dict(choices=choices, days=days, votes=votes, workers=workers,
                   firms=firms, talks=talks, flows=flows)
    calls = replay_contracts(records, lots, contracts, ROUNDS, Dock)
    verify_ballots(calls, ballots)
    return calls


def load():
    records = {name: read(f"quality-{name}.csv", header) for name, header in FILES.items()}
    return records, replay(**records)


def test_rules():
    """Single picks, arithmetic means, exact ties and unknown usage."""
    def case(run, path, stage, menu, winner, votes, unknown=False):
        key = dict(run=run, term="2", path=path, call="17")
        ballots = [dict(key, order=str(i), menu=labels, pick=pick, scores=scores,
                        ms="10", input="123", output="0") for i, labels, pick, scores in votes]
        if unknown:
            ballots[-1].update(input="-1", output="-1")
        call = dict(key, stage=stage, menu=menu, pick=winner, ms=str(10 * len(votes) + 1),
                    input="-1" if unknown else str(123 * len(votes)), output="-1" if unknown else "0")
        verify_ballots([call], ballots)
        require(underlying_count([call, dict(stage="shop")], ballots) == len(votes) + 1,
                "logical and scored calls double-counted")

    case("3", "facts", "answer", "match/decline", "decline",
         [(0, "match/decline", "decline", "0.5/0.5")])
    case("2", "normal", "answer", "decline/match", "match",
         [(1, "decline/match", "match", "0.5/0.5")])
    case("2", "blend", "answer", "decline/match", "match",
         [(0, "match/decline", "match", "0.75/0.25"),
          (1, "decline/match", "decline", "0.75/0.25")], unknown=True)
    # Two wins for three are outweighed by one high-confidence vote for five.
    case("3", "cycle", "quote", "seven/three/five", "five",
         [(0, "three/five/seven", "three", "0.36/0.35/0.29"),
          (1, "five/seven/three", "three", "0.34/0.31/0.35"),
          (2, "seven/three/five", "five", "0/0/1")])
    # Both sum to 1.1. Binary floating point would rank the second higher.
    case("2", "blend", "bid", "counter/reject/accept", "accept",
         [(0, "accept/counter/reject", "reject", "0.3/0.1/0.6"),
          (1, "counter/reject/accept", "accept", "0.3/0.1/0.6"),
          (2, "reject/accept/counter", "counter", "0.1/0.2/0.7")])


def test_denials(records, calls):
    test_rules()
    count = reject_damaged(records, replay, PATHS)
    target = next(row for row in calls if row["stage"] == "quote" and row["path"] == "cycle")
    parts = [r for r in records["ballots"] if r["run"] == target["run"] and r["call"] == target["call"]]

    def reject(call=target, votes=parts):
        nonlocal count
        try:
            verify_ballots([call], votes)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    reject(votes=parts[1:])
    reject(votes=parts[::-1])
    reject(votes=parts + parts[:1])
    for changes in (dict(ms="20000"), dict(input="-1", output="0"), dict(order="1"),
                    dict(menu=parts[1]["menu"]), dict(call="0"), dict(pick="reject")):
        reject(votes=[dict(parts[0], **changes)] + parts[1:])
    for scores in ("nan/0/0", "1e999/0/0", "1.1/-0.1/0", "0/0/0", "1/0", "0/0/1", "1/0/0.0003"):
        reject(votes=[dict(parts[0], pick="three", scores=scores)] + parts[1:])
    for key in ("input", "output"):
        reject(call=dict(target, **{key: str(int(target[key]) + 1)}))
    reject(call=dict(target, ms=str(sum(int(r["ms"]) for r in parts) - 1)))
    other = next(name for name in MENUS["quote"] if name != target["pick"])
    reject(call=dict(target, pick=other))
    # Even individually valid scores must imply the logged final action.
    reject(votes=[dict(r, pick=other, scores="/".join("1" if label == other else "0"
                                                      for label in r["menu"].split("/"))) for r in parts])
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="check scoring rules and reject damaged records")
    args = parser.parse_args()
    records, calls = load()
    ballots = records["ballots"]
    print(f"{len(records['days'])} days, {len(records['contracts'])} contracts, {len(calls)} fresh decisions, "
          f"{len(records['choices']) - len(calls)} reused, {len(ballots)} scored negotiation calls, "
          f"{underlying_count(calls, ballots)} total model calls")
    if args.test:
        print(test_denials(records, calls), "damaged records rejected")
