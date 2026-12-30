"""Summarize one frozen Civic Observer audit without sending any model requests."""

import argparse
import csv
import math
import statistics
from collections import Counter
from pathlib import Path


OPTIONS = {"compare": ("local", "area"), "checkout": ("defer", "allow"), "vote": ("jobs", "relief")}
PRESENTATION = {"repeat": "base", "order": "base", "wording": "base", "label": "label_base"}
ECONOMICS = {"compare": {"pay": 1, "effort": -1}, "checkout": {"liquidity": 1, "urgency": 1},
             "vote": {"liquidity": -1}}
FROZEN = "seq profile probe axis reference rule logit probability".split()
DEADLINE = 20000


def contrasts(probe):
    controls = dict(PRESENTATION)
    if probe == "compare":
        controls["employer"] = "employer_base"
    for axis in ECONOMICS[probe]:
        controls[axis] = "effort_base" if axis == "effort" else "base"
    return controls


def read_tsv(path, extra):
    with path.open(encoding="utf-8-sig", newline="") as handle:
        rows = csv.DictReader(handle, delimiter="\t", quoting=csv.QUOTE_NONE)
        if sorted(rows.fieldnames or []) != sorted(FROZEN + extra):
            raise ValueError("Unexpected columns in " + path.name)
        for row in rows:
            if None in row or None in row.values():
                raise ValueError("Malformed row in " + path.name)
            yield row


def read_study(folder):
    expected = {}
    for probe in OPTIONS:
        axes = contrasts(probe)
        axes.update({ref: "" for ref in axes.values()})
        for profile in range(1, 13):
            for axis, ref in axes.items():
                expected[str(profile), probe, axis] = ref

    plan = {}
    for row in read_tsv(folder / "manifest.tsv", ["prompt"]):
        key = row["profile"], row["probe"], row["axis"]
        if (row["seq"] != str(len(plan) + 1) or expected.pop(key, None) != row["reference"]
                or not row["prompt"] or not 0 <= float(row["probability"]) <= 1
                or any(row[k] not in ("0", "1") for k in ("rule", "logit"))):
            raise ValueError("Invalid frozen row " + row["seq"])
        plan[row["seq"]] = row
    if expected:
        raise ValueError("Incomplete manifest")

    rows = {}
    extra = "selection choice elapsed_ms load_ms input output failure".split()
    for row in read_tsv(folder / "results.tsv", extra):
        if any(row[k] != plan[row["seq"]][k] for k in FROZEN):
            raise ValueError("Results differ from manifest at row " + row["seq"])
        key = row["profile"], row["probe"], row["axis"]
        if key in rows or int(row["elapsed_ms"]) < 0:
            raise ValueError("Invalid attempt " + row["seq"])
        if row["failure"]:
            if row["choice"] or row["selection"]:
                raise ValueError("Failed attempt has a choice")
        elif (row["choice"] not in ("0", "1") or int(row["elapsed_ms"]) >= DEADLINE
              or OPTIONS[row["probe"]][int(row["choice"])] != row["selection"]
              or any(int(row[k]) < 0 for k in ("input", "output", "load_ms"))):
            raise ValueError("Invalid accepted answer at row " + row["seq"])
        rows[key] = row
    return plan, rows


def wilson(flips, n):
    if not n:
        return "—"
    z = 1.95996398454
    p = flips / n
    denominator = 1 + z * z / n
    center = (p + z * z / (2 * n)) / denominator
    radius = z * math.sqrt((p * (1 - p) + z * z / (4 * n)) / n) / denominator
    return f"{p:.1%} ({max(0, center-radius):.1%}–{min(1, center+radius):.1%})"


def fraction(count, n):
    return f"{count}/{n} ({count/n:.1%})" if n else "—"


def attempts(lines, plan, data):
    lines.extend(["## Delivery and cost", "",
                  "| Probe | Attempted / planned | Failed | Deadline | First ms | Median ms | p95 ms | Input | Output | No counts |",
                  "| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |"])
    errors = Counter()
    for probe in (*OPTIONS, "all"):
        rows = [r for r in data.values() if probe in (r["probe"], "all")]
        total = sum(probe in (r["probe"], "all") for r in plan.values())
        if probe != "all":
            errors.update((probe, r["failure"]) for r in rows if r["failure"])
        timings = sorted(int(r["elapsed_ms"]) for r in rows)
        first = min(rows, key=lambda r: int(r["seq"])) if rows else None
        deadline = sum(int(r["elapsed_ms"]) >= DEADLINE or r["failure"] == "TimeoutException" for r in rows)
        counts = [r for r in rows if r["input"] and r["output"]]
        tokens = [sum(int(r[k]) for r in counts) if counts else "—" for k in ("input", "output")]
        stats = [probe, f"{len(rows)} / {total}", fraction(sum(bool(r["failure"]) for r in rows), len(rows)),
                 fraction(deadline, len(rows)), first["elapsed_ms"] if first else "—",
                 statistics.median(timings) if rows else "—",
                 timings[math.ceil(.95 * len(rows)) - 1] if rows else "—", *tokens, len(rows) - len(counts)]
        lines.append("| " + " | ".join(map(str, stats)) + " |")
    lines.extend(["", "Elapsed time includes failed attempts. The deadline column counts explicit timeouts or "
                  "elapsed time of at least 20 seconds. These failures also appear in the failed column. "
                  "Token totals exclude attempts with missing counters. An explicit refusal rate cannot be "
                  "identified from the bounded choices and exception types.", ""])
    for (probe, failure), count in sorted(errors.items()):
        lines.append(f"- {probe} · {failure} × {count}")
    if errors:
        lines.append("")


def changes(pairs, key):
    diffs = [int(b[key]) - int(a[key]) for a, b in pairs]
    increases = diffs.count(1)
    decreases = diffs.count(-1)
    return increases, decreases, increases + decreases, increases - decreases


def section(lines, probe, data):
    rows = [r for r in data.values() if r["probe"] == probe and r["axis"] == "base" and r["choice"]]
    n = len(rows)
    yes = sum(r["choice"] == "1" for r in rows)
    rule, logit = (sum(r["choice"] == r[k] for r in rows) for k in ("rule", "logit"))
    lines.extend([f"## {probe.capitalize()}", "",
                  f"On opening controls {fraction(yes, n)} chose {OPTIONS[probe][1]}. Agreement with the rule "
                  f"was {fraction(rule, n)} and agreement with the seeded draw was {fraction(logit, n)}.", "",
                  "| Change | Pairs | 0→1 | 1→0 | Flips | Flip rate (95% Wilson) | Net pp | Rule flips / net pp | Logit flips / net pp |",
                  "| --- | --- | --- | --- | --- | --- | --- | --- | --- |"])
    results = {}
    for axis, ref in contrasts(probe).items():
        pairs = []
        for profile in map(str, range(1, 13)):
            a, b = (data.get((profile, probe, item)) for item in (ref, axis))
            if a and b and a["choice"] and b["choice"]:
                pairs.append((a, b))
        n = len(pairs)
        up, down, flips, net = changes(pairs, "choice")
        results[axis] = n, flips, net
        delta = f"{net*100/n:+.1f}" if n else "—"
        benchmarks = []
        for key in ("rule", "logit"):
            _, _, switches, difference = changes(pairs, key)
            benchmarks.append(f"{switches} / {difference*100/n:+.1f}" if n else "—")
        lines.append(f"| {axis} | {n}/12 | {up} | {down} | {flips} | {wilson(flips, n)} | "
                     f"{delta} | {benchmarks[0]} | {benchmarks[1]} |")
    lines.append("")
    controls = [r for axis, r in results.items() if axis not in ECONOMICS[probe]]
    limit = max(r[1] for r in controls)
    for axis, sign in ECONOMICS[probe].items():
        n, _, net = results[axis]
        if n < 12 or any(r[0] < 12 for r in controls):
            verdict = "inconclusive because paired observations are missing"
        else:
            success = "warrants a fresh test" if sign * net > limit else "did not clear the screen"
            verdict = f"{success} ({sign*net:+d} net switches in the predicted direction versus {limit} maximum control flips)"
        lines.append(f"- {axis} · {verdict}")
    lines.append("")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    folder = parser.parse_args().folder
    plan, rows = read_study(folder)
    lines = ["# Held-out choices on fictional profiles", "",
             f"Recorded {len(rows)} of {len(plan)} scheduled attempts. Missing attempts total {len(plan)-len(rows)}. "
             "A value of 1 means area in comparisons, allow at checkout and relief on ballots. "
             "Net change in percentage points (pp) "
             "uses the matched variant minus its reference. Benchmarks use the same complete pairs. "
             "The logit column uses a seeded draw. Intervals describe a small designed sample. "
             "The screen compares point estimates and cannot establish human preferences.", ""]
    attempts(lines, plan, rows)
    for probe in OPTIONS:
        section(lines, probe, rows)
    (folder / "summary.md").write_text("\n".join(lines), encoding="utf-8")


if __name__ == "__main__":
    main()
