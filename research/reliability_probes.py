"""Check isolated buyer and seller decisions. These probes cannot settle a trade."""
import argparse
import csv
from collections import Counter, defaultdict, namedtuple
from math import ceil
from pathlib import Path
from statistics import mean, median

from verify_learning import check_answer, expect, require


PROBES = ("variant,case_id,role,shop,cash,stock,sold,revenue,materials,quote,"
          "menu,pick,choice,scores,ms,input,output")
VARIANTS = ("base", "rotate", "rename", "plain", "original", "repeat", "again", "identity")
MENU = {"bid": ("accept", "counter", "reject"), "quote": ("three", "five", "seven"),
        "answer": ("match", "decline")}
RENAMED = {"bid": ("take", "revise", "pass"), "quote": ("low", "middle", "high"),
           "answer": ("agree", "refuse")}
Answer = namedtuple("Answer", "choice scores")


def read(stream):
    reader = csv.reader(stream, strict=True)
    fields = PROBES.split(",")
    require(next(reader, None) == fields, "wrong reliability probe columns")
    rows = []
    for i, values in enumerate(reader, 2):
        require(len(values) == len(fields), f"row {i}: wrong field count")
        rows.append(dict(zip(fields, values)))
    return rows


def cases():
    for variant in VARIANTS:
        for i in range(12):
            shop = 1 - i % 2 if variant == "identity" else i % 2
            for price in (3, 5, 7):
                yield variant, i, "bid", shop, 0, price
            for cost in (8, 32):
                if variant != "identity":
                    yield variant, i, "quote", 2, cost, 0
                for price in (3, 5, 7):
                    yield variant, i, "answer", shop, cost, price


def verify(rows):
    """Return decoded choices and scores keyed by treatment and matched economic state."""
    require(len(rows) == 1032, f"expected 1032 probes, got {len(rows)}")
    fields = set(PROBES.split(","))
    panel = defaultdict(dict)
    for n, (row, case) in enumerate(zip(rows, cases()), 2):
        variant, i, role, shop, cost, price = case
        tag = f"row {n} ({variant} {i} {role})"
        require(isinstance(row, dict) and row.keys() == fields and all(isinstance(v, str) for v in row.values()),
                f"{tag}: malformed probe")
        sold = 7 + (5*i) % 11
        labels = RENAMED[role] if variant == "rename" else MENU[role]
        decode = dict(zip(labels, MENU[role]))
        if variant == "rotate":
            labels = labels[1:] + labels[:1]
        expect(row, tag, variant=variant, case_id=i, role=role, shop=shop, cash=38+7*i,
               stock=(3*i+1) % 5, sold=sold, revenue=sold*(4+2*(i % 3)), materials=cost,
               quote=price, menu="/".join(labels))
        check_answer(row, tag, labels)
        expect(row, tag, choice=decode[row["pick"]])
        values = row["scores"].split("/")
        require(len(values) == len(labels) and all(v.isascii() and v == v.strip() and "_" not in v for v in values),
                f"{tag}: malformed scores")
        scores = {decode[label]: float(v) for label, v in zip(labels, values)}
        # DecisionClient sums in canonical action order and permits a tie for the maximum.
        total = 0.0
        for name in MENU[role]:
            require(0 <= scores[name] <= 1, f"{tag}: score out of range")
            total += scores[name]
        require(abs(total-1) <= 0.0002 and scores[row["choice"]] == max(scores.values()),
                f"{tag}: invalid distribution or nonmaximal choice")
        panel[variant, role][i, cost, price] = Answer(row["choice"], scores)
    return panel


def changes(pairs):
    return sum(a.choice != b.choice for a, b in pairs), len(pairs)


def economic_pairs(base, axis):
    """Vary only the named factor. Keep case and the other price fixed."""
    if axis == "quote":
        return [(a, base[i, cost, 7]) for (i, cost, price), a in base.items() if price == 3]
    return [(a, base[i, 32, price]) for (i, cost, price), a in base.items() if cost == 8]


def report(rows, panel):
    ms = sorted(int(r["ms"]) for r in rows)
    known = [r for r in rows if r["input"] != "-1"]
    print(f"{len(rows)} isolated decisions, median {median(ms):g} ms, p95 {ms[ceil(.95*len(ms))-1]} ms")
    print(f"Usage on {len(known)} calls, {sum(int(r['input']) for r in known)} input, "
          f"{sum(int(r['output']) for r in known)} output tokens")
    print("Changes vs base / pairs and mean absolute score shifts by decoded action")
    for role, names in MENU.items():
        base = panel["base", role]
        counts = Counter(a.choice for a in base.values())
        print(role, "/".join(names), "base counts", "/".join(str(counts[k]) for k in names))
        for variant in VARIANTS[1:]:
            if (variant, role) not in panel:
                continue  # No shop identity in a warehouse quote.
            pairs = [(base[k], a) for k, a in panel[variant, role].items()]
            changed, size = changes(pairs)
            shifts = [mean(abs(a.scores[name]-b.scores[name]) for a, b in pairs) for name in names]
            print(f"  {variant:9} {changed:2}/{size}  " + "/".join(f"{x:.4f}" for x in shifts))
    print("Base economic contrasts, low to high. Counter amounts rise from 2 to 6 when asks rise from 3 to 7.")
    for role, axis in (("bid", "quote"), ("answer", "quote"), ("quote", "materials"), ("answer", "materials")):
        pairs = economic_pairs(panel["base", role], axis)
        changed, size = changes(pairs)
        switches = Counter((a.choice, b.choice) for a, b in pairs if a.choice != b.choice)
        direction = ", ".join(f"{x}->{y} {n}" for (x, y), n in sorted(switches.items()))
        label = "ask 3->7" if axis == "quote" else "materials 8->32"
        print(f"  {role} {label} changed {changed}/{size}", direction)
        for name in MENU[role]:
            counts = [sum(pair[j].choice == name for pair in pairs) for j in (0, 1)]
            scores = [mean(pair[j].scores[name] for pair in pairs) for j in (0, 1)]
            print(f"    {name:8} {counts[0]}->{counts[1]}  mean score {scores[0]:.4f}->{scores[1]:.4f}")
    print("Repeat and again reuse the base wording. Cases recur across comparisons. Scores are uncalibrated.")


def test_denials(rows):
    rejected = 0

    def reject(bad):
        nonlocal rejected
        try:
            verify(bad)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted corruption {rejected+1}")

    def change(i, **fields):
        reject(rows[:i] + [dict(rows[i], **fields)] + rows[i+1:])

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    for key in rows[0]:
        change(0, **{key: "-2"})
    for bad in (dict(extra="0"), dict(shop=None), dict(ms="20000"), dict(input="-1", output="0"),
                dict(input="0", output="-1"), dict(input=str(2**31)), dict(output=str(2**31))):
        change(0, **bad)
    for scores in ("1/0", "1/0/0/0", "nan/0/0", "inf/0/0", "1.01/-0.01/0", "0.9997/0/0",
                   "0.5/0.5/0.0003", "0.1/0.8/0.1"):
        change(0, pick="accept", choice="accept", scores=scores)
    for role in MENU:
        i = next(i for i, row in enumerate(rows) if row["role"] == role and row["variant"] == "rename")
        change(i, pick=RENAMED[role][0], choice=MENU[role][1])
        change(i, pick=MENU[role][0], choice=MENU[role][0])
    change(132, menu="accept/counter/reject")
    change(132, pick="accept", choice="accept", scores="1/0/0")
    change(924, shop="0")
    return rejected


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject damaged probe sets")
    args = parser.parse_args()
    with Path(__file__).with_name("reliability-probes.csv").open(encoding="utf-8-sig", newline="") as stream:
        rows = read(stream)
    panel = verify(rows)
    report(rows, panel)
    if args.test:
        print(test_denials(rows), "damaged probe sets rejected")
