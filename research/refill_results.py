"""Opening exposure, actual settlement and paired decision screens."""
import argparse
from collections import Counter, defaultdict
from fractions import Fraction
from math import ceil
from statistics import median

import refill_probes as probes
import verify_refill as audit
from wholesale_results import SETTINGS, term, after_opening, prices


def load():
    data, calls = audit.load()
    cases = list(probes.origins(data))
    rows = probes.read("refill-probes.csv", probes.PROBES)
    return data, calls, cases, probes.verify(rows, cases)


def rule(c):
    """A fixed-margin reference, never a live answer."""
    unit = Fraction(c.revenue, c.sold) if c.sold else 6
    return "accept" if unit >= c.ask + 2 else "counter" if unit >= c.ask + 1 else "reject"


def matched(cases, panel, policy):
    """Repeat-weighted, distinct-history and price-specific responses."""
    pairs = list(probes.pairs(cases))
    counts = defaultdict(list)
    moves = Counter()
    for lo, hi in pairs:
        def choose(c):
            return rule(c) if policy == "rule" else panel[c, policy, "base"].choice
        left, right = choose(lo), choose(hi)
        counts[lo[2:7]].append(int(left != right))
        moves[left, right] += 1
    unique = sum(Fraction(sum(x), len(x)) for x in counts.values()) / len(counts)
    return dict(n=len(pairs), distinct=len(counts), rate=unique, responses=sum(map(sum, counts.values())), moves=moves)


def market(data, run, policy):
    terms = [term(data, run, policy, t) for t in (1, 2, 3, 4)]
    result = after_opening(terms)
    openings = [r for r in data["openings"] if r["run"] == str(run) and r["path"] == policy and r["term"] != "1"]
    result["eligible"] = sum(int(o["limit"]) > 0 for o in openings)
    result["units_if_auto"] = sum(int(o["limit"]) for o in openings)
    result["choices"] = Counter(o["choice"] for o in openings)
    for name, field in (("opening_requested", "requested"), ("opening_refill", "received"), ("opening_paid", "paid")):
        audit.require(result[name] == sum(int(o[field]) for o in openings), f"opening {field} differs")
    return result


def rescore(data, calls, panel):
    # Canonical and once-rotated prompts exist in the bank. Run C rotates
    # twice. Repeat A is deliberately excluded from the diagnostic bank.
    lookup = {(c.run, c.term, c.shop, c.ask): c for c, _, _ in panel}
    offers = {(int(r["run"]), int(r["term"])): int(r["quote"]) for r in data["contracts"]
              if r["path"] == "prose" and r["shop"] == "north"}
    changed, checked = 0, 0
    for r in calls:
        n, t = int(r["run"]), int(r["term"])
        if r["stage"] != "bid" or n in (3, 6) or r["path"] != "prose":
            continue
        case = lookup[n, t, int(r["actor"]), offers[n, t]]
        probe = panel[case, "prose", "rotate" if n == 2 else "base"]
        changed += probe.choice != r["pick"]
        checked += 1
    return checked, changed


def repeat(data):
    for key, rows in data.items():
        def pick(run):
            return [tuple(v for k, v in row.items() if k not in ("run", "ms")) for row in rows if row["run"] == run]
        print("Repeat A matches", key, pick("1") == pick("6"))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="include household and opening totals")
    args = parser.parse_args()
    data, calls, cases, panel = load()
    repeat(data)
    print("Comparable Prose bids checked and changed", rescore(data, calls, panel))
    ms = sorted(int(r["ms"]) for r in calls)
    print("Fresh, reused, median and p95 ms", len(ms), len(data["choices"])-len(ms), median(ms), ms[ceil(.95*len(ms))-1])
    for k in ("input", "output"):
        tokens = [int(r[k]) for r in calls]
        print(k, sum(tokens) if min(tokens) >= 0 else "unknown", "max", max(tokens))
    print("Elections", Counter(r["policy"] for r in data["days"] if r["day"] == "8" and
                               (int(r["term"]) > 1 or r["term"] == "1" and r["path"] == "prose")))
    for policy in (*audit.PATHS, "rule"):
        print(policy, matched(cases, panel, policy))
    for n, setting in enumerate(SETTINGS[:5], 1):
        subset = [c for c in cases if c.run == n]
        if subset:
            print(setting, "price responses", {p: matched(subset, panel, p)["responses"] for p in audit.PATHS})
    zero_pairs = [lo for lo, hi in probes.pairs(cases)
                  if max(lo.accept_max, lo.counter_max, hi.accept_max, hi.counter_max) == 0]
    print("Zero exposure at both price endpoints", len(zero_pairs), "histories")
    for p in ("request", "costed", "choose", "budget"):
        print(p, "responses in zero pairs", sum(panel[c, p, "base"].choice !=
              panel[c._replace(ask=7), p, "base"].choice for c in zero_pairs))
    for zero in (False, True):
        subset = [c for c in cases if (c.accept_max == c.counter_max == 0) == zero]
        print("Zero exposure", zero, len(subset), "offers")
        for p in ("request", "costed", "choose", "budget"):
            print(p, Counter(panel[c, p, "base"].choice for c in subset))
    cards = {p: probes.scorecard(cases, panel, p) for p in audit.PATHS}
    for a, b in (("prose", "request"), ("fields", "request"), ("request", "costed"),
                 ("request", "choose"), ("costed", "budget"), ("choose", "budget")):
        print(a, "to", b, probes.compare(cases, panel, (a, "base"), (b, "base")))
    print("Market meals after opening")
    results = []
    for n, setting in enumerate(SETTINGS, 1):
        totals = {p: market(data, n, p) for p in audit.PATHS}
        results.append(totals)
        print(setting, {p: r["sold"] for p, r in totals.items()})
        if args.detail:
            for p, summary in totals.items():
                print(p, summary, "prices", prices(summary))
    for p in audit.PATHS:
        openings = [r for r in data["openings"] if r["path"] == p and r["term"] != "1"]
        print(p, "ineligible", Counter("no contract" if not int(r["rate"]) else
              "no gap" if int(r["stock"]) >= 2 else "insufficient cash"
              for r in openings if r["choice"] == "none"))
        print(p, "after wages limit / requests / receipts / paid",
              [sum(int(r[k]) for r in openings) for k in ("limit", "requested", "received", "paid")],
              "eligible taking fewer units", sum(int(r["requested"]) < int(r["limit"]) for r in openings),
              "orders rationed", sum(int(r["received"]) < int(r["requested"]) for r in openings))
        print(p, "live bids", Counter(r["pick"] for r in calls if r["path"] == p and r["stage"] == "bid"),
              "live refills", Counter(r["pick"] for r in calls if r["path"] == p and r["stage"] == "opening"))
    for a, b in (("request", "costed"), ("request", "choose"), ("costed", "budget"), ("choose", "budget")):
        losses = [(SETTINGS[i], h+1, x-y) for i, r in enumerate(results[:5])
                  for h, (x, y) in enumerate(zip(r[a]["meals"], r[b]["meals"])) if y < x]
        worse = [k for k in cards[a]["flips"] if cards[b]["flips"][k] > cards[a]["flips"][k]]
        lost = sorted(set(cards[a]["counts"]) - set(cards[b]["counts"]))
        print(a, "to", b, "home losses", losses, "less stable", worse, "lost actions", lost)


if __name__ == "__main__":
    main()
