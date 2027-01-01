"""Prepare and audit the separate single-level Decision reference for the Effort budgets."""
import argparse
import base64
import hashlib
from collections import namedtuple
from pathlib import Path

import deliberation_design as design
from effort_results import settlement, timing, transitions
from run_effort import ledger, prompt
from verify_effort import settle
from verify_learning import expect, read, require
from verify_quality import distribution


HEADER = "index,menu,text_sha256,status,pick,scores,ms,input,output"
FILE = "effort-reference.csv"
Decision = namedtuple("Decision", "index status choice scores outcome success receipt ms input output")


def schedule():
    rows = design.schedule(fallback=True)
    design.check(rows, fallback=True)
    require(len(rows) == 120 and len({prompt(t) for t in rows}) == 96, "wrong reference schedule")
    return rows


def plan():
    """ASCII, no header. Hash the UTF-8 user text before any model-specific formatting."""
    for i, t in enumerate(schedule(), 1):
        payload = base64.b64encode(prompt(t).encode("utf-8")).decode("ascii")
        yield f"{i}\t{3 if t.reverse else 0}\t{payload}\n"


def prepare(path):
    data = "".join(plan()).encode("ascii")
    with path.open("xb") as f:
        f.write(data)
    print("120 reference requests prepared, SHA-256", hashlib.sha256(data).hexdigest())


def identity(i, t):
    menu = design.ACTIONS[::-1] if t.reverse else design.ACTIONS
    return dict(index=str(i), menu="/".join(menu), text_sha256=hashlib.sha256(prompt(t).encode("utf-8")).hexdigest())


def load():
    return read(FILE, HEADER)


def verify(rows):
    require(len(rows) == 120, "expected 120 reference records including 24 repeats")
    panel, fields = {}, set(HEADER.split(","))
    for i, (t, row) in enumerate(zip(schedule(), rows), 1):
        tag = f"reference row {i+1}"
        require(isinstance(row, dict) and row.keys() == fields and all(isinstance(x, str) for x in row.values()),
                f"{tag}: malformed record")
        expect(row, tag, **identity(i, t))
        status, ms = row["status"], int(row["ms"])
        expect(row, tag, ms=ms)
        require(status in ("ok", "invalid", "late", "error") and ms >= 0 and
                (status != "late" or ms >= 20000), f"{tag}: invalid status or time")
        if status == "ok":
            menu = tuple(row["menu"].split("/"))
            scores = distribution(row, menu, design.ACTIONS, tag)
            pick = row["pick"]
            book = settle(t.case, pick)
            require(book == ledger(t, pick), f"{tag}: settlement mismatch")
            outcome = "wait" if pick == "wait" else "default" if book["loss"] else "full"
        else:
            expect(row, tag, pick="-", scores="-")
            pick = scores = book = None
            outcome = status
        if row["input"] == row["output"] == "-" and status != "ok":
            inp = out = -1
        else:
            inp, out = int(row["input"]), int(row["output"])
            expect(row, tag, input=inp, output=out)
            require((inp, out) == (-1, -1) or 0 <= inp < 2**31 and 0 <= out < 2**31, f"{tag}: invalid usage")
        panel[t] = Decision(i, status, pick, scores, outcome, outcome == "full", book, ms, inp, out)
    return panel


def group(panel, display, repeat=False):
    return [panel[design.Trial(c, r, display, None, repeat)] for c, r in design.OPPORTUNITIES]


def compare(left, right):
    require(len(left) == len(right), "unequal comparison groups")
    pairs = list(zip(left, right))
    card = transitions(pairs)
    card["scores_changed"] = sum(a.scores != b.scores for a, b in pairs if a.scores and b.scores)
    return card


def report(panel, detail=False):
    print("Separate Decision scorer. The comparisons vary displayed information and menu order, never inference effort.")
    originals = [d for t, d in panel.items() if not t.repeat]
    print("Original requests", timing(originals))
    print("All requests including raw repeats", timing(list(panel.values())))

    def summarize(name, items):
        ties = sum(list(d.scores.values()).count(max(d.scores.values())) > 1 for d in items if d.scores)
        out = settlement(items)
        print(name, "full/default/wait/failure", *(out[k] for k in ("full", "default", "wait", "failures")),
              "ties", ties, "spent/due/repaid/loss/points", *(out[k] for k in ("spent", "due", "repaid", "loss", "points")),
              timing(items))

    def show(name, left, right):
        d = compare(left, right)
        print(name, f"{d['before']} -> {d['after']} full of {d['n']}, {d['delta']*100:+.1f} pp, "
              f"+{d['gains']} -{d['losses']}, switches {d['switches']}/{d['valid_pairs']} valid pairs, "
              f"changed scores {d['scores_changed']}, changed action/status {d['changed']}/{d['n']}")
        if detail:
            print("  Outcomes", dict(d["outcomes"]), "actions or failures", dict(d["actions"]))

    for display in design.DISPLAYS:
        items = group(panel, display)
        summarize(display, items)
        for i, menu in enumerate(("north/south/wait", "wait/south/north")):
            summarize("  "+menu, items[i::2])
        for fee in (5, 7):
            subset = [d for (c, _), d in zip(design.OPPORTUNITIES, items) if (4, fee) in (c.north, c.south)]
            summarize(f"  Fee {fee} at price 4", subset)
        show("  Menu reversal", items[::2], items[1::2])
    for a, b in (("raw", "both"), ("raw", "total"), ("raw", "cash"), ("cash", "both"), ("total", "both")):
        show(a+" -> "+b, group(panel, a), group(panel, b))
    repeats = group(panel, "raw", True)
    summarize("Raw repeats only", repeats)
    show("Original raw -> repeat", group(panel, "raw"), repeats)
    if detail:
        print("Profile, reversed, original choices in raw/total/cash/both, then raw repeat")
        for j, (c, rev) in enumerate(design.OPPORTUNITIES):
            cells = [group(panel, d)[j] for d in design.DISPLAYS]+[repeats[j]]
            print(design.CASES.index(c), int(rev), *(f"{d.choice or '-'} / {d.outcome}" for d in cells))
    print("Times in ms include failed attempts. Usage sums cover known counts only. Scores are uncalibrated.")


def synthetic():
    rows = []
    for i, t in enumerate(schedule(), 1):
        rule = sum if t.display in ("total", "both") else lambda terms: terms[0]
        pick = min(design.SHOPS, key=lambda s: rule(getattr(t.case, s)))
        row = identity(i, t)
        scores = "/".join(str(int(k == pick)) for k in row["menu"].split("/"))
        rows.append(dict(row, status="ok", pick=pick, scores=scores, ms="1", input="120", output="0"))
    return rows


def tests():
    paired = design.schedule()
    for i, (t, line) in enumerate(zip(schedule(), plan()), 1):
        encoded = base64.b64decode(line.rstrip("\n").split("\t")[2], validate=True)
        require(encoded.decode("utf-8") == prompt(t) == prompt(paired[2*i-2]) == prompt(paired[2*i-1]) and
                line.startswith(f"{i}\t{3 if t.reverse else 0}\t") and line.endswith("\n") and "\r" not in line,
                "reference plan drift")
    rows = synthetic()
    panel = verify(rows)
    raw = group(panel, "raw")
    require(compare(raw, group(panel, "both"))["delta"] == .5 and
            not compare(raw, group(panel, "raw", True))["scores_changed"] and
            not compare(raw[::2], raw[1::2])["changed"], "scripted contrast mismatch")
    failures = rows.copy()
    for j, status in enumerate(("error", "invalid", "late")):
        failures[j] = dict(rows[j], status=status, pick="-", scores="-", input="-1", output="-1",
                           ms="20000" if status == "late" else "1")
    menu = rows[3]["menu"].split("/")
    failures[3] = dict(rows[3], pick="wait", scores="/".join("0" if k == "south" else "0.5" for k in menu))
    a = list(verify(failures).values())
    require(all(not d.success and not d.receipt for d in a[:3]) and a[3].outcome == "wait" and
            a[3].receipt["due"] == 0, "execution failure mistaken for a choice")
    damaged = [rows[:-1], rows+rows[:1], rows[1:2]+rows[:1]+rows[2:]]
    for fields in ([{k: "bad"} for k in rows[0]] + [dict(extra="0"), dict(input=None), dict(ms="20000"),
            dict(input="-1"), dict(status="invalid"), dict(text_sha256="0"*64), dict(pick="wait", scores="0/1/0"),
            dict(scores="0/NaN/1"), dict(scores="0/0/0.99"), dict(scores="1.1/-0.1/0")]):
        damaged.append([dict(rows[0], **fields)]+rows[1:])
    damaged.append([dict(failures[0], status="late", ms="19999")]+rows[1:])
    damaged.append(rows[:-1]+[dict(rows[-1], text_sha256="f"*64)])
    for bad in damaged:
        try:
            verify(bad)
        except ValueError:
            continue
        raise AssertionError("accepted damaged reference records")
    print(len(damaged), "damaged sets rejected. Payload, ledger, failure and repeat checks passed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--prepare", type=Path, help="write a new headerless ASCII plan")
    mode.add_argument("--synthetic", action="store_true", help="use only the scripted arithmetic control")
    parser.add_argument("--test", action="store_true")
    parser.add_argument("--detail", action="store_true")
    args = parser.parse_args()
    if args.test:
        tests()
    if args.prepare:
        prepare(args.prepare)
    elif args.synthetic:
        print("Synthetic checks only, no model calls")
        report(verify(synthetic()), args.detail)
    elif not args.test or Path(__file__).with_name(FILE).exists():
        report(verify(load()), args.detail)
