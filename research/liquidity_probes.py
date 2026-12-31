"""Audit isolated North bids on verified Room histories. The probes never settle orders."""
import argparse
from collections import Counter, defaultdict, namedtuple
from itertools import product
from math import ceil
from statistics import median

import verify_liquidity as market
from verify_learning import expect, read, require
from verify_quality import distribution


PROBES = ("run,term,carried,stock,sold,revenue,cash,face,goal,ask,"
          "variant,menu,pick,scores,ms,input,output")
Case = namedtuple("Case", PROBES.split(",")[:10])
Decision = namedtuple("Decision", "choice scores ms input output")
ACTIONS = ("accept", "counter", "reject")
VARIANTS = ("base", "rotate", "repeat")
AXES = {"cash": (10, 38), "face": (0, 16), "goal": ("cash", "liquid"), "ask": (3, 7)}


def origins(records):
    """Use only North's completed history, including held cash when it becomes spendable."""
    days = defaultdict(list)
    for row in records["days"]:
        if row["path"] == "room":
            days[int(row["run"]), int(row["term"])].append(row)

    def index(name):
        return {(int(r["run"]), int(r["term"])): r for r in records[name] if r["path"] == "room"}

    invoices, flows = index("invoices"), index("flows")
    for run in range(1, 6):
        for term in (2, 3, 4):
            prior = run, term-1
            history, bill = days[prior], invoices[prior]
            require(len(history) == 8 and history[-1]["day"] == "8" and history[-1]["n_cash"] == bill["closing"],
                    f"Room {run}/{term}: missing or inconsistent previous North close")
            carried = int(history[-1]["n_cash"]) + int(bill["restricted"])
            if carried < 38 or flows[prior]["failed"] == "1":
                continue
            stock = int(history[-1]["n_stock"])
            sold = sum(int(d["n_sold"]) for d in history)
            revenue = sum(int(d["n_revenue"]) for d in history)
            for cash, face, goal, ask in product(AXES["cash"], AXES["face"], AXES["goal"], AXES["ask"]):
                yield Case(run, term, carried, stock, sold, revenue, cash, face, goal, ask)


def load():
    records, _ = market.load()  # Replays orders, receipts, invoice collections and the reserve first.
    return read("liquidity-probes.csv", PROBES), list(origins(records))


def verify(rows, cases):
    require(len(rows) == len(cases)*len(VARIANTS), "wrong number of liquidity probes")
    panel, fields = {}, set(PROBES.split(","))
    for n, (row, (case, variant)) in enumerate(zip(rows, product(cases, VARIANTS)), 2):
        tag = f"liquidity probe row {n}"
        require(isinstance(row, dict) and row.keys() == fields and all(isinstance(x, str) for x in row.values()),
                f"{tag}: malformed probe")
        menu = ACTIONS[1:] + ACTIONS[:1] if variant == "rotate" else ACTIONS
        expect(row, tag, **case._asdict(), variant=variant, menu="/".join(menu))
        scores = distribution(row, menu, ACTIONS, tag)
        panel[case, variant] = Decision(row["pick"], scores, int(row["ms"]), int(row["input"]), int(row["output"]))
    require(len(panel) == len(rows), "duplicate liquidity probe")
    return panel


def scorecard(cases, panel):
    """Each pair holds the history and all other factors fixed, including the original run."""
    base = {c: panel[c, "base"].choice for c in cases}
    moves = {}
    for axis, (low, high) in AXES.items():
        moves[axis] = Counter((a, base[c._replace(**{axis: high})])
                              for c, a in base.items() if getattr(c, axis) == low)
        require(2*sum(moves[axis].values()) == len(cases), f"unmatched {axis} cases")
    for variant in ("rotate", "repeat"):
        moves[variant] = Counter((a, panel[c, variant].choice) for c, a in base.items())
    return dict(counts=Counter(base.values()), moves=moves)


def report(rows, cases, panel):
    if not cases:
        print("No eligible Room openings. No paired comparisons.")
        return
    latencies = sorted(int(r["ms"]) for r in rows)
    known = [r for r in rows if r["input"] != "-1"]
    print(f"{len(set(c[:2] for c in cases))}/15 eligible Room openings, {len(cases)} cases, {len(rows)} calls")
    print(f"Service time {sum(latencies)} ms, median {median(latencies):g} ms, p95 {latencies[ceil(.95*len(rows))-1]} ms")
    print(f"Usage on {len(known)}/{len(rows)} calls, {sum(int(r['input']) for r in known)} input, "
          f"{sum(int(r['output']) for r in known)} output tokens")
    card = scorecard(cases, panel)
    print("Base bids", ", ".join(f"{k} {card['counts'][k]}" for k in ACTIONS))
    for axis, moves in card["moves"].items():
        low, high = AXES.get(axis, ("base", axis))
        changed = sum(n for (a, b), n in moves.items() if a != b)
        detail = ", ".join(f"{a}->{b} {n}" for (a, b), n in sorted(moves.items()))
        print(f"{axis} {low}->{high} changed {changed}/{sum(moves.values())}  {detail}")
    print("Factor comparisons use base calls only. These matched bids reuse histories and make no payments.")


def test_denials(rows, cases):
    rejected = 0

    def reject(bad):
        nonlocal rejected
        try:
            verify(bad, cases)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted corruption {rejected+1}")

    def change(i, **fields):
        reject(rows[:i] + [dict(rows[i], **fields)] + rows[i+1:])

    if not cases:
        reject([{}])
        return rejected
    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    for field in rows[0]:
        change(0, **{field: "-2"})
    for bad in (dict(extra="0"), dict(stock=None), dict(run="6"), dict(carried="37"),
                dict(cash="38"), dict(face="16"), dict(goal="liquid"), dict(ask="7"),
                dict(ms="20000"), dict(input="-1", output="0"), dict(output=str(2**31))):
        change(0, **bad)
    for scores in ("1/0", "1/0/0/0", "nan/0/0", "1.1/-0.1/0", "0.9997/0/0", "0/1/0"):
        change(0, pick="accept", scores=scores)
    change(1, menu="/".join(ACTIONS))
    change(1, pick="accept", scores="1/0/0")
    change(2, variant="base")
    change(3, revenue=str(int(rows[3]["revenue"])+1))
    return rejected


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject altered probe exports")
    args = parser.parse_args()
    rows, cases = load()
    panel = verify(rows, cases)
    report(rows, cases, panel)
    if args.test:
        print(test_denials(rows, cases), "damaged probe sets rejected")
