"""Rebuild the crossed wording and response comparisons from verified market records."""
import argparse
from collections import Counter
from fractions import Fraction
from itertools import zip_longest
from math import ceil
from pathlib import Path
from statistics import median

import reliability_probes as probes
import verify_reliability as audit
import wholesale_results as previous


def load():
    records = {k: audit.read(f"reliability-{k}.csv", header) for k, header in audit.FILES.items()}
    return records, audit.replay(**records)


def select(rows, field, label, omit):
    return [tuple(v for k, v in row.items() if k not in omit) for row in rows if row[field] == label]


def anchors(data):
    for path in ("pilot", "both"):
        archive, _ = previous.load(pilot=path == "pilot")
        ignore = {"path", "ms", "call"}
        differences = [k for k, rows in data.items()
                       if select(rows, "path", path, ignore) != select(archive[k], "path", "talk", ignore)]
        print(path, "vs archived Talk", "differences in " + str(differences) if differences else "all nine ledgers match")
    ignore = {"run", "ms"}
    differences = [k for k, rows in data.items()
                   if select(rows, "run", "1", ignore) != select(rows, "run", "6", ignore)]
    print("Repeat A", "differences in " + str(differences) if differences else "all nine ledgers match")


def first_change(data, run, left, right):
    # Show the first divergent raw choice. In a hold, the applied response
    # may already differ even when both documented proposals agree.
    def trace(path):
        return [(row["term"], row["day"], row["stage"], row["actor"], row["pick"])
                for row in data["choices"] if row["run"] == str(run) and row["path"] == path]
    for a, b in zip_longest(trace(left), trace(right)):
        if a != b:
            return a, b
    return None


def summarize(data, run):
    return {p: previous.after_opening([previous.term(data, run, p, t) for t in range(1, 5)])
            for p in audit.PATHS}


def contrasts(totals):
    p, b, s, both, old_no, old_yes, new_no, new_yes = (totals[k]["sold"] for k in audit.PATHS)
    return dict(primary=s-b, buyer_old=b-p, buyer_new=both-s, seller_old=s-p, seller_new=both-b,
                interaction=both-b-s+p, old_hold=old_yes-old_no, new_hold=new_yes-new_no,
                same_decline=new_no-old_no, same_match=new_yes-old_yes)


def replay_check(data):
    """Did an imposed rule that left proposals unchanged preserve the entire market?"""
    alignment, by_path = audit.comparisons(data["choices"], data["contracts"])
    checked, drift = 0, []
    for run in map(str, range(1, 7)):
        for anchor, no, yes in audit.GROUPS:
            for path in (no, yes):
                if not alignment[run, anchor, path].startswith("same") or by_path[run, path]["changed"]:
                    continue
                checked += 1
                for name, rows in data.items():
                    pair = [r for r in rows if r["run"] == run]
                    omit = {"path", "ms", "call"}
                    if select(pair, "path", anchor, omit) != select(pair, "path", path, omit):
                        drift.append((run, anchor, path, name))
    print("Matched nonbinding runs", checked, "differences", drift)


def screen(exclude_high_history=False):
    with Path(__file__).with_name("reliability-probes.csv").open(encoding="utf-8-sig", newline="") as f:
        panel = probes.verify(probes.read(f))
    if exclude_high_history:
        print("Supplement only: omit seller profiles with prior unit revenue above seven")
        for (_, role), states in panel.items():
            if role != "bid":
                for key in list(states):
                    if key[0] % 3 == 2:
                        del states[key]
    for role, axis in (("bid", "quote"), ("answer", "quote"), ("quote", "materials"), ("answer", "materials")):
        if exclude_high_history and role == "bid":
            continue
        base = panel["base", role]
        econ = probes.changes(probes.economic_pairs(base, axis))
        economic = Fraction(*econ)
        tests = {}
        for variant in ("rotate", "rename", "plain", "repeat", "again"):
            pairs = [(base[key], a) for key, a in panel[variant, role].items()]
            tests[variant] = Fraction(*probes.changes(pairs))
        print(role, axis, econ, "vs", {k: str(v) for k, v in tests.items()}, "strictly exceeds each control", economic > max(tests.values()),
              "ties or smaller than", [key for key, value in tests.items() if economic <= value])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="include receipts, contrasts and first changes")
    args = parser.parse_args()
    data, calls = load()
    anchors(data)
    replay_check(data)
    ms = sorted(int(c["ms"]) for c in calls)
    print("Market calls, reuses, median and p95 ms", len(ms), len(data["choices"])-len(ms),
          median(ms), ms[ceil(.95*len(ms))-1])
    for k in ("input", "output"):
        usage = [int(r[k]) for r in calls]
        print(k, sum(usage) if min(usage) >= 0 else "unknown", "max", max(usage))
    print("Raw replies", Counter(r["pick"] for r in calls if r["stage"] == "answer"))
    print("Term winners", Counter(r["policy"] for r in data["days"] if r["day"] == "8" and
                                  (int(r["term"]) > 1 or r["term"] == "1" and r["path"] == "pilot")))
    print("Meals after the shared first term. Primary = Seller minus Buyer.")
    print("Setting     Pilot Buyer Seller Both  Old-  Old+  New-  New+ Primary Interaction")
    for run, label in enumerate(previous.SETTINGS, 1):
        totals = summarize(data, run)
        c = contrasts(totals)
        line = "".join(f"{totals[p]['sold']:6d}" for p in audit.PATHS)
        print(f"{label:11}{line}{c['primary']:+8d}{c['interaction']:+12d}")
        if args.detail:
            print(label, c)
            for path, total in totals.items():
                print(path, total, "wholesale / posted retail / paid retail", *previous.prices(total))
                if path in ("buyer", "seller", "both"):
                    print("First different decision vs pilot", first_change(data, run, "pilot", path))
                r = previous.term(data, run, path, 2)
                print("T2", r["contracts"], "shifts", r["hires"], "meals", r["sold"],
                      "agreed", r["agreed"], "units", r["delivered"], "paid", r["receipts"],
                      "empty shop-days", r["empty"], "prices", *previous.prices(r))
    screen()
    screen(exclude_high_history=True)


if __name__ == "__main__":
    main()
