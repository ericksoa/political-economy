"""Compare decision policies on verified histories and separately on settled markets."""
import argparse
from collections import Counter, defaultdict
from fractions import Fraction
from math import ceil
from statistics import median

import quality_probes as probes
import verify_quality as audit
from wholesale_results import SETTINGS, after_opening, prices, term


AXES = (("bid", "quote"), ("quote", "materials"), ("answer", "quote"), ("answer", "materials"))


def reference(c):
    """One fixed, presentation-independent reference. It never settles a contract."""
    if c.role == "bid":
        receipt = Fraction(c.revenue, c.sold) if c.sold else 6
        return "accept" if receipt >= c.quote + 2 else "counter" if receipt >= c.quote + 1 else "reject"
    if c.role == "quote":
        return "five" if c.materials == 8 else "seven"
    return "match" if 8 * (c.quote - 1) >= 16 + 8 + c.materials else "decline"


def scorecard(cases, panel, policy):
    def choose(c, variant="base", reverse=False):
        if policy == "rule":
            return reference(c)
        return probes.decide(panel, c, policy, variant, reverse).choice

    base = {c: choose(c) for c in cases}
    mismatches, eligible, counts = Counter(), Counter(), Counter()
    by_state = defaultdict(list)
    effects = {}
    for c in cases:
        counts[c.role, base[c]] += 1
        tests = {"rename": choose(c, "rename"), "plain": choose(c, "plain")}
        # Binary reversal is the same two calls under averaging. The primary
        # comparison excludes it for every policy, including single-pass ones.
        if len(audit.MENUS[c.role]) == 3:
            tests["reverse"] = choose(c, reverse=True)
        for test, choice in tests.items():
            changed = base[c] != choice
            mismatches[c.role, test] += changed
            eligible[c.role, test] += 1
            by_state[c[2:]].append(int(changed))
    for role, axis in AXES:
        low, high = (3, 7) if axis == "quote" else (8, 32)
        pairs = [(base[c], base[c._replace(**{axis: high})]) for c in cases
                 if c.role == role and getattr(c, axis) == low]
        effects[role, axis] = Counter(pairs)
    openings = len({c[:2] for c in cases})
    audit.require(openings > 0 and sum(eligible.values()) == 48 * openings, "wrong comparison count")
    # Identical states from multiple trajectories get one weight regardless of the number of eligible tests.
    unique = sum(Fraction(sum(v), len(v)) for v in by_state.values()) / len(by_state)
    return dict(flips=mismatches, eligible=eligible, total=sum(mismatches.values()), unique=unique,
                n_unique=len(by_state), counts=counts, effects=effects)


def changes(counter):
    return sum(n for (before, after), n in counter.items() if before != after)


def role_count(counter, role):
    return sum(n for (kind, _), n in counter.items() if kind == role)


def market(data, run):
    return {path: after_opening([term(data, run, path, t) for t in range(1, 5)])
            for path in audit.PATHS}


def repeat_check(data):
    for k, rows in data.items():
        def records(run):
            return [tuple(v for f, v in row.items() if f not in ("run", "ms")) for row in rows
                    if row["run"] == run]
        print(k, "repeat matches", records("1") == records("6"))


def check_bank(data, calls, panel):
    """Compare the Normal ballot to the same prompt and menu scored after settlement."""
    keys = {(c.run, c.term, c.role, c.shop, c.materials, c.quote): c
            for c, form, variant, order in panel if (form, variant, order) == ("prose", "base", 0)}
    records = {(r["run"], r["call"]): r for r in data["ballots"] if r["path"] == "normal"}
    offers = {(r["run"], r["term"]): int(r["quote"]) for r in data["contracts"]
              if r["path"] == "normal"}
    different, shifted = [], []
    checked = 0
    for call in calls:
        role = call["stage"]
        if role not in audit.MENUS or call["path"] != "normal" or call["run"] == "6":
            continue
        run, t = call["run"], call["term"]
        key = (int(run), int(t), role, int(call["actor"]), 0 if role == "bid" else 8,
               0 if role == "quote" else offers[run, t])
        record = records[run, call["call"]]
        rival = panel[keys[key], "prose", "base", int(record["order"])]
        scores = audit.distribution(record, record["menu"].split("/"), audit.MENUS[role], str(key))
        checked += 1
        if record["pick"] != rival.choice:
            different.append(key)
        if scores != rival.scores:
            shifted.append(key)
    print("Rescored actual decisions", checked, "changed actions", len(different), "score shifts", len(shifted))
    for policy in probes.POLICIES:
        choices = [probes.decide(panel, c, policy) for c in keys.values()]
        costs = {field: sum(getattr(a, field) for a in choices) / len(choices)
                 for field in ("calls", "ms", "input") if all(getattr(a, field) >= 0 for a in choices)}
        print(policy, "mean for the common grid", costs)
        for v in probes.VARIANTS:
            print(policy, v, "buyer actions", dict(Counter(probes.decide(panel, c, policy, v).choice
                                                           for c in keys.values() if c.role == "bid")))
    print("Maximum summed diagnostic cycle ms",
          max(probes.decide(panel, c, policy, v, rev).ms for c in keys.values()
              for policy in ("cycle", "blend") for v in probes.VARIANTS for rev in (False, True)))


def costs(data, calls, path):
    decisions = [x for x in calls if x["stage"] in audit.MENUS and x["path"] == path]
    ms = sorted(int(r["ms"]) for r in decisions)
    physical = [b for b in data["ballots"] if b["path"] == path]
    tokens = [int(x["input"]) for x in physical]
    n = len(decisions)
    return dict(choices=n, calls=len(physical), per_choice=len(physical)/n,
                inputs=sum(tokens)/n if min(tokens) >= 0 else None,
                median=median(ms), p95=ms[ceil(.95*n)-1], mean_ms=sum(ms)/n)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="include directional changes and each household")
    args = parser.parse_args()
    data, calls = audit.load()
    rows = probes.read("quality-probes.csv", probes.PROBES)
    cases = list(probes.origins(data))
    panel = probes.verify(rows, cases)
    repeat_check(data)
    check_bank(data, calls, panel)
    print("Markets: fresh decisions, underlying calls, reuses", len(calls),
          audit.underlying_count(calls, data["ballots"]), len(data["choices"])-len(calls))
    for name, records in (("markets", calls), ("diagnostic", rows)):
        for key in ("input", "output"):
            usage = [int(r[key]) for r in records]
            print(name, key, sum(usage) if min(usage) >= 0 else "unknown")
    print("Base cases, distinct economic cases, scored rows", len(cases), len({c[2:] for c in cases}), len(rows))
    cards = {k: scorecard(cases, panel, k) for k in (*audit.PATHS, "rule")}
    baseline = cards["normal"]
    print("Changes under presentation tests. Economic axes", AXES)
    for name, card in cards.items():
        print(name, "changes", card["total"], "/", sum(card["eligible"].values()),
              "distinct weighted", f"{float(card['unique']):.2%}",
              "economic changes", [changes(v) for v in card["effects"].values()])
        if args.detail:
            for role, options in audit.MENUS.items():
                print(role, role_count(card["flips"], role), "/", role_count(card["eligible"], role),
                      {k: card["counts"][role, k] for k in options})
            print(dict(card["flips"]), card["effects"])
    markets = [market(data, run) for run in range(1, 7)]
    for label, result in zip(SETTINGS, markets):
        print(label, "meals", {k: t["sold"] for k, t in result.items()})
        if args.detail:
            for k, t in result.items():
                print(label, k, t, "prices", prices(t))
    for k in audit.PATHS:
        print(k, "negotiations", costs(data, calls, k))
        card = cards[k]
        if k == "normal":
            continue
        worse = [r for r in audit.MENUS if role_count(card["flips"], r) > role_count(baseline["flips"], r)]
        weaker = [axis for axis in AXES if changes(card["effects"][axis]) < changes(baseline["effects"][axis])]
        lost = [action for action in baseline["counts"] if not card["counts"][action]]
        losses = [(SETTINGS[i], h+1, a-b) for i, m in enumerate(markets[:5])
                  for h, (a, b) in enumerate(zip(m["normal"]["meals"], m[k]["meals"])) if b < a]
        print(k, "more unstable roles", worse, "weaker response counts", weaker,
              "lost actions", lost, "home losses (setting, home, meals lost)", losses)
    print("Repeat A is excluded from the home loss count. Service costs include it.")


if __name__ == "__main__":
    main()
