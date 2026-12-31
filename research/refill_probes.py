"""Check isolated refill bids against the replayed Prose histories. No settlement."""
import argparse
from collections import Counter, defaultdict, namedtuple
from math import ceil
from statistics import median

import verify_refill as market
from verify_learning import expect, read, require
from verify_quality import distribution


PROBES = ("run,term,shop,cash,stock,sold,revenue,ask,accept_max,counter_max,"
          "policy,variant,menu,pick,choice,scores,ms,input,output")
Case = namedtuple("Case", PROBES.split(",")[:10])
Decision = namedtuple("Decision", "choice scores ms input output")
POLICIES = ("prose", "fields", "request", "costed", "choose", "budget")
VARIANTS = ("base", "rotate", "rename", "plain", "identity", "repeat")
CLAUSES = ("role", "goal", "history", "demand", "supplier", "timing", "refill",
           "payment", "later", "capacity")
ACTIONS = ("accept", "counter", "reject")
RENAMED = ("take", "revise", "pass")


def exposure(cash, stock, price):
    """Pre-payroll upper bound. Actual payments require an agreement and a delivery."""
    return min(max(0, 2-stock), cash // price) * price


def origins(records):
    days = defaultdict(list)
    for r in records["days"]:
        if r["path"] == "prose":
            days[int(r["run"]), int(r["term"])].append(r)
    failed = {(int(r["run"]), int(r["term"])): r["failed"] == "1"
              for r in records["flows"] if r["path"] == "prose"}
    for run in range(1, 6):
        for term in (2, 3, 4):
            prev = run, term-1
            if failed[prev]:
                continue
            history = days[prev]
            require(len(history) == 8 and history[-1]["day"] == "8", "missing previous close")
            for shop, prefix in enumerate(("n_", "s_")):
                cash = int(history[-1][prefix+"cash"])
                stock = int(history[-1][prefix+"stock"])
                sold = sum(int(d[prefix+"sold"]) for d in history)
                revenue = sum(int(d[prefix+"revenue"]) for d in history)
                for ask in (3, 5, 7):
                    yield Case(run, term, shop, cash, stock, sold, revenue, ask,
                               exposure(cash, stock, ask), exposure(cash, stock, ask-1))


def load():
    records, _ = market.load()  # Verify all market choices, contracts, refills and balances first.
    return read("refill-probes.csv", PROBES), list(origins(records))


def treatments():
    for policy in POLICIES:
        for variant in VARIANTS:
            yield policy, variant
    for name in CLAUSES:
        yield "fields", "swap_" + name
        yield "fields", "undo_" + name


def verify(rows, cases):
    """Require the full ordered design. Identity changes only the name shown to the model."""
    require(len(rows) == 56 * len(cases) and cases, "wrong number of refill probes")
    fields = set(PROBES.split(","))
    panel, stream = {}, iter(rows)
    for case in cases:
        for policy, variant in treatments():
            row = next(stream)
            tag = f"probe row {len(panel)+2}"
            require(isinstance(row, dict) and row.keys() == fields and all(isinstance(x, str) for x in row.values()),
                    f"{tag}: malformed probe")
            labels = RENAMED if variant == "rename" else ACTIONS
            menu = labels[1:] + labels[:1] if variant == "rotate" else labels
            expect(row, tag, **case._asdict(), policy=policy, variant=variant, menu="/".join(menu))
            scores = distribution(row, menu, labels, tag)
            decode = dict(zip(labels, ACTIONS))
            expect(row, tag, choice=decode[row["pick"]])
            panel[case, policy, variant] = Decision(row["choice"], {decode[k]: p for k, p in scores.items()},
                                                    int(row["ms"]), int(row["input"]), int(row["output"]))
    require(len(panel) == len(rows), "duplicate probe case")
    return panel


def pairs(cases):
    """Pair on the same shop history. Both maximum payments vary with the quote."""
    for i in range(0, len(cases), 3):
        low, middle, high = cases[i:i+3]
        require(low[:7] == middle[:7] == high[:7] and (low.ask, middle.ask, high.ask) == (3, 5, 7),
                "unmatched price alternatives")
        yield low, high


def scorecard(cases, panel, policy):
    base = {c: panel[c, policy, "base"].choice for c in cases}
    flips = Counter({v: sum(panel[c, policy, v].choice != base[c] for c in cases) for v in VARIANTS[1:]})
    moves = Counter((base[lo], base[hi]) for lo, hi in pairs(cases))
    return dict(counts=Counter(base.values()), flips=flips, moves=moves,
                responses=sum(n for (a, b), n in moves.items() if a != b))


def compare(cases, panel, before, after):
    """A gain adds a price response to a previously flat pair. A loss removes one."""
    old = {c: panel[(c, *before)].choice for c in cases}
    new = {c: panel[(c, *after)].choice for c in cases}
    changes = Counter((old[lo] != old[hi], new[lo] != new[hi]) for lo, hi in pairs(cases))
    return dict(flips=sum(old[c] != new[c] for c in cases), gains=changes[False, True],
                losses=changes[True, False], before=changes[True, False]+changes[True, True],
                after=changes[False, True]+changes[True, True],
                moves=Counter((new[lo], new[hi]) for lo, hi in pairs(cases)))


def clause_scorecard(cases, panel, name):
    return {op: compare(cases, panel, ("fields", start), ("fields", op+"_"+name))
            for op, start in (("swap", "base"), ("undo", "plain"))}


def directions(moves):
    return ", ".join(f"{a}->{b} {n}" for (a, b), n in sorted(moves.items()))


def report(rows, cases, panel):
    latencies = sorted(int(r["ms"]) for r in rows)
    usage = [r for r in rows if r["input"] != "-1"]
    print(f"{len(rows)} calls on {len(cases)} matched asks, {len(set(c[2:] for c in cases))} distinct states")
    print(f"Median {median(latencies):g} ms, p95 {latencies[ceil(.95*len(rows))-1]} ms. "
          f"Usage on {len(usage)} calls, {sum(int(r['input']) for r in usage)} input and "
          f"{sum(int(r['output']) for r in usage)} output tokens")
    print("Base actions", "/".join(ACTIONS), "and changes vs base", "/".join(VARIANTS[1:]))
    print("A price response is any changed action from ask 3 to 7 on the same history.")
    for policy in POLICIES:
        card = scorecard(cases, panel, policy)
        counts = "/".join(str(card["counts"][a]) for a in ACTIONS)
        flips = "/".join(str(card["flips"][v]) for v in VARIANTS[1:])
        print(f"{policy:8} {counts}  {flips} of {len(cases)}  responses {card['responses']}/{len(cases)//3}")
        print(" ", directions(card["moves"]))
    print("Fields clause tests. Swap vs base and undo vs plain. Gains and losses count matched pairs.")
    for name in CLAUSES:
        for op, c in clause_scorecard(cases, panel, name).items():
            print(f"{name:9} {op}  bids changed {c['flips']}  responses {c['before']}->{c['after']}  "
                  f"gained {c['gains']} lost {c['losses']}  {directions(c['moves'])}")
    print("Hypothetical asks reuse the same histories. A response by itself does not establish good judgment.")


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

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    for field in rows[0]:
        change(0, **{field: "-2"})
    for bad in (dict(extra="0"), dict(stock=None), dict(run="6"), dict(ms="20000"),
                dict(input="-1", output="0"), dict(output=str(2**31)), dict(ask="5")):
        change(0, **bad)
    for scores in ("nan/0/0", "1/0", "1/0/0/0", "1.01/-0.01/0", "0.9997/0/0", "0/1/0"):
        change(0, pick="accept", choice="accept", scores=scores)
    change(1, menu="/".join(ACTIONS))
    change(1, pick="accept", choice="accept", scores="1/0/0")
    change(2, pick="accept", choice="accept", scores="1/0/0")
    change(2, pick="take", choice="reject", scores="1/0/0")
    change(4, shop="1")
    change(36, policy="prose")
    change(37, variant="swap_role")
    change(55, variant="undo_payment")
    change(56, counter_max=str(int(rows[56]["counter_max"])+1))
    return rejected


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject altered diagnostic exports")
    args = parser.parse_args()
    rows, cases = load()
    panel = verify(rows, cases)
    report(rows, cases, panel)
    if args.test:
        print(test_denials(rows, cases), "damaged probe sets rejected")
