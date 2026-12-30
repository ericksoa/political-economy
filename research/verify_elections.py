"""Recount each election, then replay its market and the three fixed policies."""
import argparse
from itertools import product

from verify_learning import ANSWER, check_answer, expect, experience, read, require
from verify_policy import BALLOT, CHOICES as POLICY_CHOICES, DAYS as POLICY_DAYS, LEVY, OPENING, simulate


CHOICES = POLICY_CHOICES.replace(",arm,", ",term,path,")
DAYS = POLICY_DAYS.replace(",arm,", ",term,path,")
VOTES = "run,term,path,home,source,incumbent,pick,call"
ELECTED = ("receipt", "info")
ROUNDS = [(0, ("warm1",)), (0, ("warm2",))] + [(t, ELECTED + BALLOT) for t in range(1, 5)]


def winner(picks, term):
    # With four homes and three choices, the only possible tie for first is 2-2.
    return max(BALLOT, key=lambda p: (picks.count(p), p == picks[term - 1]))


def receipt(history, policy, home):
    """Last term's personal results, from reconstructed settlements only."""
    rows = [day[f"h{home}"].split("/") for day in history]
    paid, meals, aid = (sum(int(r[i]) for r in rows) for i in (3, 4, 6))
    tax = 0 if policy == "none" else LEVY[home]
    return meals, tax, aid, paid, int(rows[-1][5])


def replay(choices, days, votes):
    dispatch, outcomes, ballots = iter(choices), iter(days), iter(votes)
    calls = []
    for run, rotation in enumerate((0, 1, 2, 0, 0, 0), 1):
        start = len(calls)
        memory, previous = ((), ()), {}
        for term, paths in ROUNDS:
            cache = {}
            for path in paths:
                tag = f"run {run} term {term} {path}"

                def take(day, stage, actor, labels, context, *visible):
                    options = list(labels)
                    i = rotation % len(options)
                    menu = "/".join(options[i:] + options[:i])
                    where = f"{tag} day {day} {stage} {actor}"
                    row = next(dispatch, None)
                    expect(row, where, run=run, term=term, path=path, day=day,
                           stage=stage, actor=actor, menu=menu)
                    # The elector sees at most the incumbent and own receipts.
                    # Only the market sees the new policy. CSVs can check reuse
                    # and ordering but cannot attest the actual prompt text.
                    key = day, stage, actor, menu, context, visible
                    if key in cache:
                        expect(row, where, **cache[key])
                    else:
                        expect(row, where, call=len(calls) - start + 1)
                        check_answer(row, where, options)
                        cache[key] = {f: row[f] for f in ANSWER}
                        calls.append(row)
                    return row

                policy = path if term else "memory"
                if path in ELECTED:
                    incumbent, last = ("-", ()) if term == 1 else previous[path]
                    source = "prior" if term == 1 else "after" if path == "receipt" else "info"
                    polls = []
                    for h in range(4):
                        results = receipt(last, incumbent, h) if source == "after" else ()
                        row = take(0 if term == 1 else 8, source, h, BALLOT, incumbent,
                                   OPENING[h], LEVY[h], *results)
                        expect(next(ballots, None), f"{tag} home {h}", run=run, term=term,
                               path=path, home=h, source=source, incumbent=incumbent,
                               pick=row["pick"], call=row["call"])
                        polls.append(row)
                    policy = winner([r["pick"] for r in polls], term)
                    for row in polls:
                        expect(row, f"{tag} ballot {row['actor']}", policy=policy)

                def ask(day, stage, actor, labels, *visible):
                    row = take(day, stage, actor, labels, policy, *visible)
                    expect(row, f"{tag} day {day} {stage} {actor}", policy=policy)
                    return row["pick"]

                arm = "shock" if term == 2 else "base"
                history, _ = simulate(run, arm, policy, ask, memory, advisory=False)
                for day in history:
                    expect(next(outcomes, None), f"{tag} day {day['day']}",
                           run=run, term=term, path=path, policy=policy, **day)
                if not term:
                    memory = tuple(memory[i] + (experience(history, s),) for i, s in enumerate("ns"))
                elif path in ELECTED:
                    previous[path] = policy, history
    for name, rows in (("choice", dispatch), ("day", outcomes), ("vote", ballots)):
        require(next(rows, None) is None, f"extra {name}")
    return calls


def test_denials(choices, days, votes):
    # Cover every possible ballot and chair, even if a run never ties.
    for picks in product(BALLOT, repeat=4):
        leaders = [p for p in BALLOT if picks.count(p) >= 2]
        for term, chair in enumerate(picks, 1):
            expected = leaders[0] if len(leaders) == 1 else chair
            require(winner(picks, term) == expected, f"wrong winner for {picks} in term {term}")

    count = 0

    def reject(c=choices, d=days, v=votes):
        nonlocal count
        try:
            replay(c, d, v)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    def change(rows, i, **fields):
        return rows[:i] + [dict(rows[i], **fields)] + rows[i + 1:]

    def find(rows, **fields):
        return next(i for i, row in enumerate(rows) if fields.items() <= row.items())

    def other(value, options=BALLOT):
        return next(x for x in options if x != value)

    for key, rows in (("c", choices), ("d", days), ("v", votes)):
        reject(**{key: rows[:-1]})
        reject(**{key: rows + rows[:1]})
        for field in rows[0]:
            reject(**{key: change(rows, 0, **{field: "-2"})})

    # The winner is derived even if every row claims the same false policy.
    first = find(choices, path="receipt")
    false = other(choices[first]["policy"])

    def forge(rows):
        return [dict(r, policy=false) if (r["run"], r["term"], r["path"]) ==
                ("1", "1", "receipt") else r for r in rows]

    reject(forge(choices), forge(days))
    reject(change(choices, first, policy=false))
    reject(change(choices, first + 4, policy=false))
    # Move the first market decision ahead of the final vote.
    early = choices.copy()
    early[first + 3], early[first + 4] = early[first + 4], early[first + 3]
    reject(early)
    reject(choices[:first + 3] + choices[first + 4:])
    for fields in (dict(pick="reserve"), dict(pick=""), dict(ms="20000"),
                   dict(input="-1", output="1"), dict(call="1")):
        reject(change(choices, first, **fields))
    for source in ("after", "info"):
        i = find(votes, source=source)
        reject(v=change(votes, i, incumbent=other(votes[i]["incumbent"])))
        reject(v=change(votes, i, pick=other(votes[i]["pick"])))
        reject(v=change(votes, i, source="prior"))
        reject(change(choices, find(choices, stage=source), day="0"))

    # The opening ballots and all markets with the same enacted policy
    # must share complete answers, including usage and latency.
    for stage in ("prior", "price", "shop", "forecast", "order"):
        i = find(choices, path="info", term="1", stage=stage)
        for field in ANSWER:
            options = choices[i]["menu"].split("/") if field == "pick" else ("1", "2")
            reject(change(choices, i, **{field: other(choices[i][field], options)}))
    for path, term in (("warm2", "0"), ("receipt", "1"), ("receipt", "2"), ("info", "3")):
        i = find(choices, path=path, term=term, stage="price")
        reject(change(choices, i, call="1"))
    reject(change(choices, find(choices, run="6"), call="2"))
    reject(change(choices, find(choices, run="5", stage="shop"), menu="north/south/wait"))
    i = find(days, run="5", path="receipt")
    parts = days[i]["h0"].split("/")
    parts[2] = other(parts[2], ("north", "south"))
    reject(d=change(days, i, h0="/".join(parts)))
    reject(d=change(days, find(days, term="2", day="4"), cap="4"))
    reject(d=change(days, find(days, term="3", day="5"), cap="1"))
    for path in ELECTED + BALLOT:
        i = find(days, path=path, term="2")
        reject(d=change(days, i, n_open="3"))
        reject(d=change(days, i, treasury=str(int(days[i]["treasury"]) + 1)))
        parts = days[i]["h3"].split("/")
        parts[5] = str(int(parts[5]) + 1)
        reject(d=change(days, i, h3="/".join(parts)))
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject deliberately corrupted records")
    args = parser.parse_args()
    choices = read("election-choices.csv", CHOICES)
    days = read("election-days.csv", DAYS)
    votes = read("election-votes.csv", VOTES)
    calls = replay(choices, days, votes)
    print(f"{len(days)} days, {len(votes)} ballots, {len(calls)} calls, {len(choices)-len(calls)} reused")
    if args.test:
        print(test_denials(choices, days, votes), "damaged records rejected")
