"""Recount the elections and report the four-term paths. Python standard library."""
from collections import defaultdict
from math import ceil
from statistics import median

import verify_elections as check


def summarize(rows):
    def total(field):
        return sum(int(row[s + "_" + field]) for row in rows for s in "ns")

    homes = []
    for h in range(4):
        receipts = [r["h" + str(h)].split("/") for r in rows]
        spent, meals, aid = (sum(int(r[k]) for r in receipts) for k in (3, 4, 6))
        homes.append((meals, spent, aid, int(receipts[-1][5])))
    tax = 0 if rows[0]["policy"] == "none" else 32
    paid = sum(h[1] for h in homes)
    aid = sum(h[2] for h in homes)
    check.require(total("revenue") == paid + aid and tax == aid + int(rows[-1]["treasury"]),
                  "funding mismatch")
    return (total("sold"), tax, aid, tax - aid, paid, total("revenue"), *[h[0] for h in homes])


def analyze():
    choices = check.read("election-choices.csv", check.CHOICES)
    days = check.read("election-days.csv", check.DAYS)
    votes = check.read("election-votes.csv", check.VOTES)
    calls = check.replay(choices, days, votes)
    ms = sorted(int(c["ms"]) for c in calls)
    print("Calls", len(calls), "reused", len(choices) - len(calls),
          "median and p95 ms", median(ms), ms[ceil(.95*len(ms))-1])
    for field in ("input", "output"):
        counts = [int(c[field]) for c in calls]
        print(field, sum(counts) if min(counts) >= 0 else "unknown", "max", max(counts))
    markets, elections = defaultdict(list), defaultdict(list)
    for rows, table in ((days, markets), (votes, elections)):
        for r in rows:
            if int(r["term"]):
                table[int(r["run"]), int(r["term"]), r["path"]].append(r)
    # Matching controls must be identical at every daily field, including
    # each household's own receipt, rather than only in aggregate sales.
    for (run, term, path), polls in elections.items():
        policy = check.winner([r["pick"] for r in polls], term)
        active = markets[run, term, path]
        fixed = markets[run, term, policy]
        check.require(len(active) == len(fixed) == 8 and
                      all(a == dict(b, path=path) for a, b in zip(active, fixed)), "wrong policy path")
    print(len(elections), "elected markets matched their fixed controls")
    print("run term path votes in home order (N/T/U), chair if tied, winner, meals tax aid unspent private gross H1 H2 H3 H4")
    for run in range(1, 7):
        names = ("receipt", "info", "none", "target", "universal")
        for path in names:
            totals = []
            for term in range(1, 5):
                rows = markets[run, term, path]
                values = summarize(rows)
                totals.append(values)
                picks = [r["pick"] for r in elections[run, term, path]]
                tied = sum(picks.count(p) == 2 for p in check.BALLOT) == 2
                ballot = "".join(p[0].upper() for p in picks) or "-"
                print(run, term, path, ballot, term if tied else "-", rows[0]["policy"], *values)
            print(run, "total", path, *map(sum, zip(*totals)))
        for term in range(2, 5):
            pairs = zip(elections[run, term, "receipt"], elections[run, term, "info"])
            differences = sum(a["pick"] != b["pick"] for a, b in pairs)
            changed = markets[run, term, "receipt"][0]["policy"] != markets[run, term, "info"][0]["policy"]
            print(run, "compare", term, "different ballots", differences, "different policy", changed)


if __name__ == "__main__":
    analyze()
