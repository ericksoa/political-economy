"""Replay the funding comparison with original, reversed and role-only shop labels."""
import argparse
import csv
import hashlib
import json
from collections import Counter
from itertools import product
from pathlib import Path

import subsidy_design as design
from subsidy_results import actions, report, series, table
from transfer_results import timing
from verify_learning import require

IDENTIFIERS = design.NAMES + ("roles",)


def matched(groups, comparison):
    require(comparison.keys() <= groups.keys(), "missing comparison")
    pairs = []
    same = 0
    for key, previous in comparison.items():
        fresh = groups[key]
        same += actions(previous) == actions(fresh)
        pairs.extend((a,b) for a,b in zip(previous,fresh) if a["text_sha256"] == b["text_sha256"]
                     and a["status"] == b["status"] == "ok")
    return dict(paths=len(comparison), same_actions=same, valid_matching_prompts=len(pairs),
                same_pick_and_scores=sum(a["pick"] == b["pick"] and a["scores"] == b["scores"]
                                         for a,b in pairs))


def analyze(groups):
    rows, summary = [], []
    for display in design.DISPLAYS:
        reference = None
        for names in IDENTIFIERS:
            branches = series(groups, names, display)
            if reference is None:
                reference = branches
            rows.extend(table(groups, names, display, branches))
            for policy, runs in branches.items():
                r = report(runs, branches["private"])
                differences = Counter((x["trade"]["extra"],y["trade"]["extra"])
                                      for x,y in zip(reference[policy],runs) if x["terms"] != "none")
                require(sum(differences.values()) == 71, "lost a delivery opportunity")
                print(display, names, policy, "meals", r["meals"], "paid", r["treasury"],
                      "new/lost", r["gains"], r["losses"], "paid for private sales", r["also_paid"],
                      "original vs this display", dict(differences))
                summary.append(dict(display=display, names=names, policy=policy, meals=r["meals"],
                                    paid=r["treasury"]))
    return rows, summary


def test():
    old, new = design.schedule(), design.schedule(True)
    require(len(old) == 3504 and len(new) == 5256 and set(old) <= set(new), "schedule drift")
    require(hashlib.sha256("".join(design.plan()).encode("ascii")).hexdigest() ==
            "fcf34824e980831cd7ded641e8862f42793b9ddaae978627579937d2761f1cf7", "prior plan drift")
    for slot in new:
        if slot.names == "roles":
            require(slot._replace(names="original") in new and "North" not in design.prompt(slot)
                    and "South" not in design.prompt(slot), "identity leaked")
    rows = design.process(design.synthetic(roles=True), raw=True, roles=True)
    require(design.process(rows, roles=True) == rows, "broken import")
    groups = design.index(rows, roles=True)
    require(len(groups) == 1278 and len(design.index(rows, 1, roles=True)) == 36, "wrong cohort")
    table_rows, summary = analyze(groups)
    require(len(table_rows) == 5184 and len(summary) == 18 and
            all(summary[i]["meals"] == summary[i//9*9+i%3]["meals"] for i in range(18)),
            "name-independent control changed")
    print("Prior schedule, role isolation, 1,314 blocks and 5,184 control markets verified")


def run(args):
    if args.test:
        test()
    if args.prepare:
        data = "".join(design.plan(True)).encode("ascii")
        with args.prepare.open("xb") as f:
            f.write(data)
        print(hashlib.sha256(data).hexdigest())
    if args.test or args.prepare:
        return
    if args.ingest:
        with args.ingest.open(encoding="ascii", newline="") as f:
            reader = csv.DictReader(f, strict=True)
            require(reader.fieldnames == design.RAW.split(","), "invalid schema")
            raw = design.process(reader, raw=True, roles=True)
        with (design.HERE / "identity-policy.csv").open("x", encoding="ascii", newline="") as f:
            w = csv.DictWriter(f, design.FIELDS.split(","), lineterminator="\n")
            w.writeheader()
            w.writerows(raw)
    records = design.process(design.read("identity-policy.csv", design.FIELDS), roles=True)
    groups = design.index(records, roles=True)
    repeats = design.index(records, 1, roles=True)
    print("All requests", timing(records), dict(Counter(r["status"] for r in records)))
    for kind in IDENTIFIERS:
        print(kind, timing([r for r in records if r["names"] == kind and r["repeat"] == "0"]))
    print("Repeats", timing([r for r in records if r["repeat"] == "1"]), matched(groups, repeats))
    print("Compared to prior named study", matched(groups, design.index(design.recorded())))
    rows, summary = analyze(groups)
    if args.export:
        with args.export.open("x", encoding="ascii", newline="") as f:
            w = csv.DictWriter(f, list(rows[0]), lineterminator="\n")
            w.writeheader()
            w.writerows(rows)
    if args.check:
        with args.check.open(encoding="ascii", newline="") as f:
            reader = csv.DictReader(f, strict=True)
            require(reader.fieldnames == list(rows[0]) and list(reader) ==
                    [{k:str(v) for k,v in row.items()} for row in rows], "policy records mismatch")
    if args.viewer:
        with args.viewer.open("x") as f:
            json.dump(dict(rows=summary), f)
    print(len(rows), "policy markets reconstructed")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--prepare", type=Path)
    p.add_argument("--ingest", type=Path)
    p.add_argument("--test", action="store_true")
    p.add_argument("--viewer", type=Path)
    mode = p.add_mutually_exclusive_group()
    mode.add_argument("--export", type=Path)
    mode.add_argument("--check", type=Path)
    run(p.parse_args())
