"""Descriptive comparisons from the independently reconstructed food budget pilot."""
from collections import Counter, defaultdict
from math import ceil
from statistics import median

import verify_policy as check


def summarize(days, votes):
    def total(field):
        return sum(int(row[s + "_" + field]) for row in days for s in "ns")

    policy = days[0]["policy"]
    tax = (0,) * 4 if policy == "none" else check.LEVY
    homes = []
    for h in range(4):
        receipts = [d["h" + str(h)].split("/") for d in days]
        spent, meals, aid = (sum(int(r[k]) for r in receipts) for k in (3, 4, 6))
        homes.append(dict(meals=meals, spent=spent, tax=tax[h], aid=aid, net=aid-tax[h],
                          cash=int(receipts[-1][5])))
    gross, sold = total("revenue"), total("sold")
    private = sum(h["spent"] for h in homes)
    treasury = int(days[-1]["treasury"])
    support = sum(h["aid"] for h in homes)
    check.require(sum(tax) == support + treasury and gross == private + support, "funding residual")
    def tally(phase):
        return "/".join(str(sum(v[phase] == name for v in votes)) for name in check.BALLOT)

    return dict(homes=homes, meals=sold, gross=gross, private=private, taxes=sum(tax),
                cost=support, left=treasury, margin=gross-3*sold,
                posted=total("price") / 16, price=gross / sold if sold else None,
                paid=private / sold if sold else None, unfilled=total("order")-total("in"),
                before=tally("prior"), label=tally("info"), after=tally("after"))


def load():
    choices = check.read("policy-choices.csv", check.CHOICES)
    days = check.read("policy-days.csv", check.DAYS)
    votes = check.read("policy-votes.csv", check.VOTES)
    calls = check.replay(choices, days, votes)
    records, ballots = defaultdict(list), defaultdict(list)
    for rows, dest in ((days, records), (votes, ballots)):
        for row in rows:
            if row["arm"] in ("base", "shock"):
                dest[int(row["run"]), row["arm"], row["policy"]].append(row)
    summary = {key: summarize(rows, ballots[key]) for key, rows in records.items()}
    return summary, calls, len(choices), votes


if __name__ == "__main__":
    summary, calls, uses, votes = load()
    ms = sorted(int(c["ms"]) for c in calls)
    print("Calls", len(ms), "reuses", uses - len(ms), "median and p95 ms", median(ms), ms[ceil(.95*len(ms))-1])
    for field in ("input", "output"):
        counts = [int(c[field]) for c in calls]
        print(field, sum(counts) if min(counts) >= 0 else "unknown", "max", max(counts))
    print("run arm policy meals gross private taxes cost left margin posted price paid unfilled",
          "ballots (none/target/universal) before label after, then by home meals/spent/tax/aid/net/cash")
    for key, result in summary.items():
        print(*key, *(f"{x:.2f}" if isinstance(x, float) else x for k, x in result.items() if k != "homes"),
              *("/".join(map(str, h.values())) for h in result["homes"]))
    for run in range(1, 7):
        for arm in ("base", "shock"):
            a, b = (summary[run, arm, p] for p in ("target", "universal"))
            personal = a["homes"][0]["meals"] - b["homes"][0]["meals"]
            total = a["meals"] - b["meals"]
            print(run, arm, "Target minus universal, home 1 and total", personal, total,
                  "met both criteria", personal > 0 and total >= 0)
    # Each row is a recorded comparison, not an independent voter.
    for phase in ("prior", "info"):
        moves = Counter((v[phase], v["after"]) for v in votes if v[phase] != v["after"])
        print(phase, "to after", sum(moves.values()), "changed of", len(votes), dict(moves))
    # A shared answer across normal and disrupted paths is one model output.
    # Drop Repeat A and deduplicate matched question pairs by their call IDs.
    uses_by_record = defaultdict(dict)
    for r in check.read("policy-choices.csv", check.CHOICES):
        if r["run"] != "6" and r["stage"] in ("info", "after"):
            key = r["run"], r["arm"], r["policy"], r["actor"]
            uses_by_record[key][r["stage"]] = r
    unique = {(k[0], v["info"]["call"], v["after"]["call"]):
              (v["info"]["pick"], v["after"]["pick"]) for k, v in uses_by_record.items()}
    print("Distinct name and receipt call pairs, excluding Repeat A",
          sum(x != y for x, y in unique.values()), "changed of", len(unique), dict(Counter(unique.values())))
