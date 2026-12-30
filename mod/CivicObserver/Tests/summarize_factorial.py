"""Independent receipt checks for the four-condition accounting pilot."""
import csv
import statistics as stats
import sys
from pathlib import Path

def require(condition, description):
    if not condition:
        raise ValueError(description)

def analyze(folder):
    def table(name, expected):
        with (folder / (name + ".csv")).open(encoding="utf-8-sig") as f:
            rows = list(csv.DictReader(f))
        require(len(rows) == expected, name)
        return rows
    runs, terms = table("runs", 120), table("terms", 480)
    people, blocks = table("households", 1920), table("blocks", 24)
    cells = ("investors_no_machines", "investors_permitted",
             "worker_share_no_machines", "worker_share_permitted")
    replay = cells[0] + "_repeat"
    for row in runs:
        require(row["failed"] == "0" and row["cash_error"] == "0", "Run failed")
    def group(row):
        return int(row["block"]), row["condition"]
    values = {}
    worker_receipts = {c: [] for c in cells}
    for run in runs:
        k = group(run)
        pay = [row for row in people if group(row) == k]
        periods = [row for row in terms if group(row) == k]
        require(len(pay) == 16 and len(periods) == 4 and k not in values, "Duplicate or missing")
        for row in periods:
            require(row["cash_error"] == "0" and int(row["reports"]) ==
                    int(row["sales"]) // 60 + int(row["unsold_reports"]), "Report reconciliation")
        receipts = []
        for h in range(4):
            history = [r for r in pay if int(r["home"]) == h]
            require([int(r["term"]) for r in history] == [1, 2, 3, 4], "Incomplete roster")
            for i, r in enumerate(history):
                require(int(r["closing"]) - int(r["opening"]) ==
                        int(r["wage"]) + int(r["dividend"]), "Household flow")
                if i:
                    require(r["opening"] == history[i - 1]["closing"], "Discontinuous account")
            if h < 2:
                receipts.append(int(history[-1]["closing"]) - int(history[0]["opening"]))
        y = sum(receipts) / 2
        require(y == float(run["y"]), "Cohort endpoint")
        values[k] = y
        if k[1] != replay:
            worker_receipts[k[1]].extend(receipts)
        if k[0] == 1:
            print(k[1], "worker totals", receipts, "H0 by term",
                  [(int(r["wage"]), int(r["dividend"])) for r in pay if r["home"] == "0"])
    diffs = []
    for b in range(1, 25):
        block, = [r for r in blocks if int(r["block"]) == b]
        require(block["drift"] == "0" and block["failed_runs"] == "0", "Invalid block")
        for data in (people, terms):
            def records(cell):
                return [{k: v for k, v in row.items() if k not in ("condition", "position")}
                        for row in data if group(row) == (b, cell)]
            require(records(cells[0]) == records(replay), "Untreated drift")
        a, b1, c, d = [values[b, cell] for cell in cells]
        change = (d - c) - (b1 - a)
        require(change == float(block["interaction"]), "Interaction mismatch")
        diffs.append(change)
    require((250 - 270) - (200 - 220) == 0, "Fixed dividend check")
    for cell in cells:
        rows = [r for r in runs if r["condition"] == cell]
        means = {f: round(stats.mean(float(r[f]) for r in rows), 4) for f in
                 "wages paid_contracts distinct_workers machine_reports reports sales unsold_reports profit margin dividends worker_dividends retained y".split()}
        print(cell, means, "adoptions", sum(int(r["adopted_term"]) > 0 for r in rows),
              "worker range", min(worker_receipts[cell]), max(worker_receipts[cell]))
    for name in ("investor_effect", "worker_effect", "interaction"):
        v = [float(b[name]) for b in blocks]
        mean, sd = stats.mean(v), stats.stdev(v)
        se = sd / len(v)**0.5
        print(name, "mean, SD, SE, lo, hi, min, max, positive, zero, negative", mean, sd,
              se, mean - 2.069*se, mean + 2.069*se, min(v), max(v), sum(x>0 for x in v),
              v.count(0), sum(x<0 for x in v))

if __name__ == "__main__":
    analyze(Path(sys.argv[1]))
