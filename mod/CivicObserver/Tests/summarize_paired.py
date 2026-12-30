"""Check the frozen five-path comparison and write a local Markdown report. No model calls."""

import argparse
import csv
import math
import statistics
from collections import Counter
from pathlib import Path


TASKS = {
    "compare": ("area", "local", {"pay": 1, "effort": -1}),
    "checkout": ("allow", "defer", {"liquidity": 1, "urgency": 1}),
    "vote": ("relief", "jobs", {"liquidity": -1}),
    "bargain": ("request", "settle", {"premium": 1}),
    "invest": ("invest", "retain", {"cost": -1}),
}
FROZEN = "seq profile probe axis reference rule logit probability draw one zero".split()
RESULT = "selection choice sampled p1 p0 confidence elapsed_ms load_ms input output failure first".split()
MODELS = ("mini", "decision")
DEADLINE = 20000


def axes(task):
    pairs = {"repeat": "base", "order": "base", "wording": "base", "label": "label_base"}
    if task == "compare":
        pairs["employer"] = "employer_base"
    for axis in TASKS[task][2]:
        pairs[axis] = "effort_base" if axis == "effort" else "base"
    return pairs


def tsv(path, extra):
    with path.open(encoding="utf-8-sig", newline="") as f:
        rows = csv.DictReader(f, delimiter="\t", quoting=csv.QUOTE_NONE)
        if rows.fieldnames != FROZEN + extra:
            raise ValueError("Unexpected header in " + path.name)
        for row in rows:
            if None in row or None in row.values():
                raise ValueError("Incomplete row in " + path.name)
            yield row


def key(row):
    return row["profile"], row["probe"], row["axis"]


def plan_at(folder):
    expected = {}
    for task, (one, zero, _) in TASKS.items():
        pairs = axes(task)
        pairs.update({ref: "" for ref in pairs.values()})
        for i in range(1, 13):
            for axis, ref in pairs.items():
                expected[str(i), task, axis] = (ref, one, zero)
    plan = {}
    for row in tsv(folder / "manifest.tsv", ["prompt"]):
        if (row["seq"] != str(len(plan) + 1) or not row["prompt"]
                or expected.pop(key(row), None) != (row["reference"], row["one"], row["zero"])
                or any(row[field] not in ("0", "1") for field in ("rule", "logit"))
                or not 0 <= float(row["probability"]) <= 1 or not 0 < float(row["draw"]) < 1):
            raise ValueError("Invalid manifest row " + row["seq"])
        plan[row["seq"]] = row
    if expected:
        raise ValueError("Missing frozen cases")
    return plan


def check_answer(row, model):
    if (int(row["elapsed_ms"]) < 0 or row["first"] != str(int(row["seq"] == "1"))
            or any(row[k] and int(row[k]) < 0 for k in ("load_ms", "input", "output"))):
        return False
    scores = ("p1", "p0", "sampled", "confidence")
    if row["failure"]:
        return not any(row[k] for k in ("choice", "selection", *scores))
    choice = row["choice"]
    if (choice not in ("0", "1") or row["selection"] != row["one" if choice == "1" else "zero"]
            or int(row["elapsed_ms"]) >= DEADLINE):
        return False
    if model == "mini":
        return not any(row[k] for k in scores)
    p1, p0 = float(row["p1"]), float(row["p0"])
    return (0 <= p1 <= 1 and 0 <= p0 <= 1 and abs(p0 + p1 - 1) <= .0002
            and (p1 if choice == "1" else p0) == max(p0, p1)
            and (not row["confidence"] or 0 <= float(row["confidence"]) <= 1)
            and row["sampled"] == str(int(float(row["draw"]) < p1)))


def results(folder, plan, model):
    path = folder / (model + ".tsv")
    data = {}
    if path.exists():
        for row in tsv(path, RESULT):
            frozen = plan.get(row["seq"])
            if (not frozen or any(row[k] != frozen[k] for k in FROZEN)
                    or key(row) in data or not check_answer(row, model)):
                raise ValueError("Invalid " + model + " row " + row["seq"])
            data[key(row)] = row
    return data


def rate(n, total):
    return f"{n}/{total} ({n/total:.1%})" if total else "—"


def wilson(n, total):
    if not total:
        return "—"
    z = 1.95996398454
    p = n / total
    den = 1 + z*z / total
    mid = (p + z*z / (2*total)) / den
    half = z * math.sqrt((p*(1-p) + z*z / (4*total)) / total) / den
    return f"{p:.1%} ({max(0, mid-half):.1%}–{min(1, mid+half):.1%})"


def timeout(row):
    return row["failure"] == "TimeoutException" or int(row["elapsed_ms"]) >= DEADLINE


def delivery(lines, model, plan, data, seconds):
    lines.extend([f"## {model.title()} delivery", "",
                  "| Path | Valid / planned | Missing | Failed | Timeouts | Warm p50 / p95 ms | Input / output | Unknown counts |",
                  "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |"])
    passed = True
    for task in (*TASKS, "all"):
        expected = sum(task in ("all", r["probe"]) for r in plan.values())
        rows = [r for r in data.values() if task in ("all", r["probe"])]
        valid = sum(bool(r["choice"]) for r in rows)
        warm = [r for r in rows if r["first"] == "0"]
        times = sorted(int(r["elapsed_ms"]) for r in warm)
        p95 = times[math.ceil(.95 * len(times)) - 1] if times else None
        timing = f"{statistics.median(times):g} / {p95}" if times else "—"
        tokens = [r for r in rows if r["input"] and r["output"]]
        counts = " / ".join(str(sum(int(r[k]) for r in tokens)) for k in ("input", "output")) if tokens else "—"
        lines.append(f"| {task} | {rate(valid, expected)} | {expected-len(rows)} | {len(rows)-valid} | "
                     f"{sum(map(timeout, rows))} | {timing} | {counts} | {len(rows)-len(tokens)} |")
        if (len(rows) != expected or valid < .95*expected or any(map(timeout, warm))
                or task != "all" and (p95 is None or p95 >= 1000)):
            passed = False

    first = next((r for r in data.values() if r["first"] == "1"), None)
    total = sum(int(r["elapsed_ms"]) for r in data.values()) / 1000
    lines.append("")
    if first:
        load = f", reported load {first['load_ms']} ms" if first["load_ms"] else ""
        lines.append(f"First call on {first['probe']} took {first['elapsed_ms']} ms{load}.")
    else:
        lines.append("First call missing.")
    if total:
        lines.append(f"{valid/total:.2f} valid choices per request second over {total:.3f} summed seconds.")
    if seconds is not None:
        lines.append(f"{valid/seconds:.2f} valid choices per wall second over {seconds:.3f} measured seconds.")
    for reason, n in Counter(r["failure"] for r in data.values() if r["failure"]).items():
        lines.append(f"- {reason} × {n}")
    if model == "decision":
        lines.extend(["", "Decision delivery screen " + ("passed." if passed else "failed or incomplete.") +
                      " Check residency, safety tests and five-path no-write replay separately before any trial."])
    lines.append("")


def changes(pairs, field):
    delta = [int(b[field]) - int(a[field]) for a, b in pairs]
    return delta.count(1), delta.count(-1)


def effect(n, net):
    return f"{net*100/n:+.1f}" if n else "—"


def behavior(lines, task, data):
    one, zero, economics = TASKS[task]
    lines.extend([f"## {task.capitalize()} · {one} / {zero}", "",
                  "| Opening choice | Chose 1 | Rule agreement | Logit agreement |",
                  "| --- | ---: | ---: | ---: |"])
    policies = (("Mini", data["mini"], "choice"), ("Decision", data["decision"], "choice"),
                ("Sample", data["decision"], "sampled"))
    for label, rows, field in policies:
        base = [r for r in rows.values() if r["probe"] == task and r["axis"] == "base" and r[field]]
        n = len(base)
        yes = sum(r[field] == "1" for r in base)
        rule, logit = (sum(r[k] == r[field] for r in base) for k in ("rule", "logit"))
        lines.append(f"| {label} | {rate(yes,n)} | {rate(rule,n)} | {rate(logit,n)} |")
    lines.extend(["", "| Change | Policy | Pairs | 0→1 | 1→0 | Flips (95% Wilson) | Net pp | Rule flips / net pp | Logit flips / net pp | Mean Δp1 pp |",
                  "| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |"])
    stats = {label: {} for label, _, _ in policies}
    for axis, ref in axes(task).items():
        for label, rows, field in policies:
            pairs = []
            for i in range(1, 13):
                a, b = (rows.get((str(i), task, k)) for k in (ref, axis))
                if a and b and a[field] and b[field]:
                    pairs.append((a, b))
            n = len(pairs)
            up, down = changes(pairs, field)
            stats[label][axis] = (n, up + down, up - down)
            baselines = []
            for k in ("rule", "logit"):
                inc, dec = changes(pairs, k)
                baselines.append(f"{inc+dec} / {effect(n,inc-dec)}" if n else "—")
            shift = effect(n, sum(float(b["p1"])-float(a["p1"]) for a, b in pairs)) if label == "Decision" else "—"
            lines.append(f"| {axis} | {label} | {n}/12 | {up} | {down} | {wilson(up+down,n)} | "
                         f"{effect(n,up-down)} | {baselines[0]} | {baselines[1]} | {shift} |")
    lines.append("")
    screens = {}
    for label, scores in stats.items():
        controls = [score for axis, score in scores.items() if axis not in economics]
        largest = max(flips for _, flips, _ in controls)
        for axis, sign in economics.items():
            n, _, net = scores[axis]
            complete = n == 12 and all(size == 12 for size, _, _ in controls)
            verdict = "inconclusive" if not complete else "passed" if sign*net > largest else "failed"
            screens[label, axis] = verdict
            lines.append(f"- {label} · {axis} {verdict} ({sign*net:+d} net predicted switches vs {largest} maximum control flips)")
    lines.append("")
    if task == "compare":
        mini, decision = (stats[label]["order"][1] for label in ("Mini", "Decision"))
        verdict = "inconclusive"
        if all(screens[label, "pay"] != "inconclusive" for label in ("Mini", "Decision")):
            verdict = "passed" if decision < mini and screens["Decision", "pay"] == "passed" else "failed"
        return f"**Primary screen {verdict}.** Decision had {decision} order reversals and Mini had {mini}. " + \
            f"Decision’s pay screen {screens['Decision', 'pay']}."


def summarize(folder, mini_seconds=None, decision_seconds=None):
    plan = plan_at(folder)
    data = {model: results(folder, plan, model) for model in MODELS}
    lines = []
    for model, seconds in zip(MODELS, (mini_seconds, decision_seconds)):
        delivery(lines, model, plan, data[model], seconds)
    primary = behavior(lines, "compare", data)
    for task in TASKS:
        if task != "compare":
            behavior(lines, task, data)
    return "\n".join(["# Matched offline choices", "", primary, "",
                      "Warm means all calls after the first, including failures. Verify cold start and residency "
                      "from the separate environment record. Timeouts also count as failures. Token totals omit "
                      "rows with missing counters. Refusal and live application rates cannot be identified.", "",
                      "The first token in each heading is 1. Changes use variant minus reference on complete "
                      "pairs in percentage points (pp). Sample is a seeded diagnostic from Decision’s scores. "
                      "Wilson intervals are descriptive for small designed sets. The screens do not validate "
                      "human preferences.", "", *lines])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--mini-seconds", type=float)
    parser.add_argument("--decision-seconds", type=float)
    args = parser.parse_args()
    for seconds in (args.mini_seconds, args.decision_seconds):
        if seconds is not None and not (math.isfinite(seconds) and seconds > 0):
            parser.error("Elapsed time must be positive and finite")
    report = summarize(args.folder, args.mini_seconds, args.decision_seconds)
    (args.folder / "summary.md").write_text(report, encoding="utf-8")


if __name__ == "__main__":
    main()
