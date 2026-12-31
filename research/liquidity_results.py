"""Compare food purchases under matched cash caps and reconcile the storage invoice."""
import argparse
from collections import Counter
from math import ceil
from statistics import median

import liquidity_probes as probes
import verify_liquidity as audit
import verify_refill
from wholesale_results import SETTINGS, after_opening, prices, term as wholesale_term


PATHS = audit.PATHS
load = audit.load


def numeric(row, text):
    return {k: v if k in text else int(v) for k, v in row.items() if k not in ("run", "term", "path")}


def term(data, run, path, t):
    """Retain wholesale metrics while separating invoice recovery from food cash flow."""
    def rows(name):
        return [r for r in data[name] if (r["run"], r["path"], r["term"]) == (str(run), path, str(t))]

    result = wholesale_term(data, run, path, t)
    invoice, = rows("invoices")
    inv = numeric(invoice, ("decision",))
    north, south = [numeric(r, ("shop", "choice")) for r in rows("openings")]
    days, firms, homes = rows("days"), rows("firms"), rows("workers")
    paid = inv["early"] + inv["ontime"] + inv["late"]
    # The prior study's cash_change excludes donated stock revenue. Also
    # remove the collection before applying its local production identity.
    result["cash_change"] -= paid
    audit.require(paid + inv["loss"] == inv["face"] and inv["overdue"] == inv["late"] + inv["loss"]
                  and inv["carried"] + inv["released"] == inv["available"] + inv["restricted"]
                  and north["cash"] == inv["available"]
                  and north["postpay"] == north["cash"] - inv["early"] - int(firms[0]["payroll"])
                  and result["cash_change"] == result["local_revenue"] - result["payroll"]
                  - result["materials"] - result["fee"], "invoice or production cash mismatch")

    # Check both parties every day, before aggregating into term receipts.
    till = north["postpay"]
    dock = result["opening"] + inv["early"] - result["payroll"] - result["materials"] - result["fee"]
    for day in days:
        i = int(day["day"])
        cost = int(day["n_in"]) * north["rate"]
        till += int(day["n_revenue"]) - cost
        dock += cost + int(day["s_in"]) * south["rate"]
        if i in (1, 2):
            audit.require(till == inv[f"day{i}_cash"], "wrong pre-collection till")
            transfer = inv["ontime" if i == 1 else "late"]
            till -= transfer
            dock += transfer
        audit.require(till == int(day["n_cash"]) and dock == int(day["wholesale"]),
                      f"run {run} {path} term {t} day {i}: counterparty mismatch")
    audit.require(till == inv["closing"] and dock == result["closing"], "wrong closing balances")
    # Count shelves after the day's shipment but before checkout. The
    # inherited empty field instead counts shop-days with zero closing stock.
    stocked = [(int(d["n_open"]) + int(d["n_in"]) > 0, int(d["s_open"]) + int(d["s_in"]) > 0)
               for d in days]
    result.update(invoice=inv, invoice_paid=paid, invoice_loss=inv["loss"], exposure=north,
                  openings=(north, south), north_bid=result["contracts"][0]["bid"],
                  votes=tuple(v["pick"] for v in rows("votes")),
                  north_staff=int(firms[0]["staff"]), north_payroll=int(firms[0]["payroll"]),
                  north_requested=int(result["contracts"][0]["requested"]),
                  north_delivered=int(result["contracts"][0]["delivered"]),
                  north_paid=int(result["contracts"][0]["paid"]),
                  north_available=sum(n for n, _ in stocked), south_available=sum(s for _, s in stocked),
                  no_stock_days=sum(not (n or s) for n, s in stocked),
                  paid_terms=tuple(int(w["employer"] != "none") for w in homes),
                  home_losses=tuple(int(w["loss"]) for w in homes))
    return result


def market(data, run, path):
    """Terms 2–4. Invoice and exposure describe North's term-two treatment."""
    terms = [term(data, run, path, t) for t in range(1, 5)]
    result = after_opening(terms)
    later = terms[1:]
    inv = later[0]["invoice"]
    for old, new in zip(terms, later):
        audit.require(new["invoice"]["carried"] == old["invoice"]["closing"]
                      and new["opening"] == old["closing"], "broken carry between terms")
    for key in ("invoice_paid", "invoice_loss", "north_staff", "north_payroll", "north_requested",
                "north_delivered", "north_paid", "north_available", "south_available", "no_stock_days"):
        result[key] = sum(r[key] for r in later)
    for key in ("paid_terms", "home_losses"):
        result[key] = tuple(map(sum, zip(*(r[key] for r in later))))
    for key in ("carried", "restricted", "available", "face", "decision", "early", "ontime",
                "overdue", "late", "blocked"):
        result[key] = inv[key]
    result.update(invoice=inv, exposure=later[0]["exposure"], north_bid=later[0]["north_bid"],
                  released=later[1]["invoice"]["released"], terms=later,
                  invoice_default=int(inv["loss"] > 0), cured=int(inv["overdue"] > 0 and not inv["loss"]),
                  dock_cash_change=result["closing"] - terms[0]["closing"])
    audit.require(result["restricted"] == result["released"] and
                  result["dock_cash_change"] == result["cash_change"] + result["free_revenue"]
                  + result["invoice_paid"], "reserve release or warehouse cash bridge failed")
    return result


def contrast(totals, suffix=""):
    """Subtract the billed outcome at each cap, then compare the two differences."""
    thin, due, room, bill = [totals[name + suffix] for name in PATHS[:4]]
    low, high = thin["sold"] - due["sold"], room["sold"] - bill["sold"]

    def differences(key):
        return tuple((a - b) - (c - d) for a, b, c, d in
                     zip(thin[key], due[key], room[key], bill[key]))

    by_term = differences("meals_by_term")
    by_home = differences("meals")
    audit.require(sum(by_term) == sum(by_home) == low - high, "meal interaction mismatch")
    return dict(thin_due=low, room_bill=high, interaction=low - high,
                by_term=by_term, after_release=sum(by_term[1:]), by_home=by_home)


def alignment(data, archive):
    """Report drift without discarding paths or relabeling their decisions."""
    def select(rows, ignore, **match):
        return [{k: v for k, v in r.items() if k not in ignore}
                for r in rows if match.items() <= r.items()]

    repeat, opening, prefix, paired = [], [], [], []
    for name, rows in data.items():
        if select(rows, ("run", "ms"), run="1") != select(rows, ("run", "ms"), run="6"):
            repeat.append(name)
        if name in archive:
            omit = ("path", "call", "ms")
            base = select(archive[name], omit, term="1", path="prose")
            for p in PATHS:
                if select(rows, omit, term="1", path=p) != base:
                    opening.append((name, p))
    for run, setting in enumerate(SETTINGS, 1):
        def choices(path):
            return [(r["stage"], r["actor"], r["menu"], r["pick"]) for r in data["choices"]
                    if r["run"] == str(run) and r["term"] == "2" and r["path"] == path]
        paths = {p: choices(p) for p in PATHS}
        # The first four ballots and the warehouse quote precede North's bid.
        for p, trace in paths.items():
            if trace[:5] != paths["thin"][:5]:
                prefix.append((setting, p))
        for p in PATHS[:4]:
            a, b = paths[p], paths[p + "2"]
            if a[5] == b[5]:
                for name, rows in data.items():
                    omit = ("path", "ms", "call", "input", "output")
                    if select(rows, omit, run=str(run), path=p) != select(rows, omit, run=str(run), path=p+"2"):
                        paired.append((setting, p, name))
    return dict(repeat=repeat, refill_opening=opening, prior_to_bid=prefix, drift_after_same_bid=paired)


def bid_diagnostics(data):
    """Compare isolated offers with the same actor, cash, invoice, ask, goal and menu in trading."""
    cases = list(probes.origins(data))
    rows = probes.read("liquidity-probes.csv", probes.PROBES)
    panel = probes.verify(rows, cases)
    print("Distinct histories including carried funds", len({c[2:6] for c in cases}),
          "visible stock, prior sales and revenue", len({c[3:6] for c in cases}))
    for terms in ((2,), (3, 4)):
        subset = [c for c in cases if c.term in terms]
        card = probes.scorecard(subset, panel)
        print("Changed / paired bids in terms", terms, {
            axis: (sum(n for (a, b), n in moves.items() if a != b), sum(moves.values()))
            for axis, moves in card["moves"].items()})
    # Term one is shared within a run. Later paths have their own histories.
    keys = ("run", "carried", "stock", "sold", "revenue", "cash", "face", "goal", "ask", "menu")
    offers = {tuple(r[name] for name in keys): r for r in rows
              if r["term"] == "2" and r["variant"] != "repeat"}
    prior = {}
    for r in data["days"]:
        if r["term"] == "1":
            prior.setdefault((r["run"], r["path"]), []).append(r)
    bills = {(r["run"], r["path"]): r for r in data["invoices"] if r["term"] == "2"}
    asks = {(r["run"], r["path"]): r["quote"] for r in data["contracts"]
            if r["term"] == "2" and r["shop"] == "north"}
    matched, missing, changed = [], [], []
    for r in data["choices"]:
        if (r["term"], r["stage"], r["actor"]) != ("2", "bid", "0") or r["run"] == "6":
            continue
        k = r["run"], r["path"]
        goal = "liquid" if r["path"].endswith("2") else "cash"
        days = prior[k]
        sold = sum(int(d["n_sold"]) for d in days)
        revenue = sum(int(d["n_revenue"]) for d in days)
        key = (r["run"], days[-1]["n_cash"], days[-1]["n_stock"], str(sold), str(revenue),
               bills[k]["available"], bills[k]["face"], goal, asks[k], r["menu"])
        if key not in offers:
            missing.append(k)
        elif offers[key]["pick"] != r["pick"]:
            changed.append(k)
        else:
            matched.append(key[2:])  # The bidder sees neither run number nor unrestricted starting wealth.
    print("Term 2 North bids vs isolated offers, excluding Repeat A", len(matched), "matched,",
          len(set(matched)), "distinct matched inputs,",
          len(changed), "changed", changed, "no comparable offer", missing)


def detail(path, m):
    print(path, "North term 2 bid", m["north_bid"], "opening", m["exposure"], "bill", m["invoice"])
    print("  Release", m["released"], "invoice paid", m["invoice_paid"], "invoice loss", m["invoice_loss"],
          "cured", m["cured"], "default", m["invoice_default"], "blocked days", m["blocked"])
    print("  Homes 1-4 paid terms", m["paid_terms"], "wages", m["wages"], "meals", m["meals"],
          "spent", m["spent"], "cash", m["cash"], "debt", m["debt"], "bank losses", m["home_losses"])
    print("  Household credit advanced", m["borrowed"], "repaid", m["repaid"],
          "defaults", m["defaults"], "written off", m["loss"], "due", sum(m["debt"]))
    print("  Food receipts", m["receipts"], "dock cash change", m["dock_cash_change"],
          "production cash change", m["cash_change"], "margin", m["margin2"]/2, "first failure", m["first_failure"])
    for row in m["terms"]:
        print("  Term", row["term"], row["policy"], "votes", row["votes"], "jobs", row["jobs"], "wages", row["wages"],
              "meals", row["meals"], "spent", row["spent"], "debt", row["debt"],
              "North ordered/delivered/paid", row["north_requested"], row["north_delivered"], row["north_paid"],
              "all ordered/delivered/paid", row["requested"], row["delivered"], row["receipts"],
              "days stocked North/South, neither", row["north_available"], row["south_available"],
              row["no_stock_days"], "shop-days empty at close", row["empty"],
              "wholesale/posted/retail prices", *prices(row))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="print invoices, shop and home receipts by setting")
    args = parser.parse_args()
    data, calls = load()
    archive, _ = verify_refill.load()
    print("Alignment differences", alignment(data, archive))
    bid_diagnostics(data)
    ms = sorted(int(r["ms"]) for r in calls)
    print("Fresh calls, reuses, median and p95 ms", len(calls), len(data["choices"]) - len(calls),
          median(ms), ms[ceil(.95 * len(ms)) - 1])
    for key in ("input", "output"):
        tokens = [int(r[key]) for r in calls]
        print(key, sum(tokens) if min(tokens) >= 0 else "unknown")
    print("Meals in terms 2-4. Interaction = (Thin - Due) - (Room - Bill). Goal 2 changes bid wording.")
    print("Setting    Goal   Thin Due Room Bill   Thin-Due Room-Bill Interaction   T2 T3 T4   After release")
    runs = []
    for run, name in enumerate(SETTINGS, 1):
        totals = {path: market(data, run, path) for path in PATHS}
        runs.append(totals)
        for suffix in ("", "2"):
            m = contrast(totals, suffix)
            meals = "".join(f"{totals[p + suffix]['sold']:4d}" for p in PATHS[:4])
            terms = "".join(f"{v:+4d}" for v in m["by_term"])
            print(f"{name:10}{suffix or '1':>5}   {meals} {m['thin_due']:+11d} {m['room_bill']:+9d}"
                  f" {m['interaction']:+11d} {terms} {m['after_release']:+12d}")
        if args.detail:
            for p in PATHS:
                detail(p, totals[p])
    print("Invoice events across the five distinct settings. Blocked days measure eligibility only.")
    for p in PATHS:
        markets = [run[p] for run in runs[:5]]
        print(p, dict(Counter(m["decision"] for m in markets)),
              "missed deadlines", sum(m["overdue"] > 0 for m in markets),
              {k: sum(m[k] for m in markets) for k in ("face", "early", "ontime", "overdue", "late",
                                                      "invoice_loss", "cured", "invoice_default", "blocked")})


if __name__ == "__main__":
    main()
