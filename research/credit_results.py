"""Report receipts, incidence and risk transfer from the predeclared credit contrasts."""
import argparse
from collections import Counter
from math import ceil
from statistics import median

import verify_credit_market as audit
import verify_liquidity
from wholesale_results import SETTINGS, after_opening, term as wholesale_term


def rows(data, table, run, path, term):
    return [r for r in data[table] if (r["run"], r["path"], r["term"]) == (str(run), path, str(term))]


def period(data, run, path, term):
    row = wholesale_term(data, run, path, term)
    b, = rows(data, "bridges", run, path, term)
    bridge = {k: int(v) for k, v in b.items() if k not in ("run", "path", "decision")}
    days = rows(data, "days", run, path, term)
    north, south = row["contracts"]
    principal = bridge["principal"]
    paid = bridge["ontime"] + bridge["late"] + principal
    # The warehouse can use collected storage fees in future terms. They are not food revenue.
    row["cash_change"] -= paid
    deliveries = sum(int(d["n_in"]) for d in days[1:])
    ordered = sum(int(d["n_order"]) for d in days[:-1])
    audit.require(deliveries <= ordered and
                  deliveries + int(days[0]["n_in"]) == int(north["delivered"]) and
                  row["cash_change"] == row["local_revenue"] - row["payroll"] - row["materials"] - row["fee"],
                  "delivery or food production accounting discrepancy")

    # Reconstruct both tills and the shared bank from the individual postings again.
    opening = rows(data, "openings", run, path, term)[0]
    cash, bank = int(opening["postpay"]), bridge["bank"]
    warehouse = row["opening"] - row["payroll"] - row["materials"] - row["fee"]
    for i, day in enumerate(days, 1):
        cost = int(day["n_in"]) * int(north["rate"])
        cash += int(day["n_revenue"]) - cost
        warehouse += cost + int(day["s_in"]) * int(south["rate"])
        if i > 1:
            bank -= sum(int(day[f"h{h}"].split("/")[8]) for h in range(4))
        if i in (1, 2, 8):
            audit.require(bridge[f"day{i}_cash"] == cash, "wrong pre-collection balance")
        if i == 1:
            warehouse += principal + bridge["ontime"]
            bank -= principal
            cash -= bridge["ontime"]
        elif i == 2:
            warehouse += bridge["late"]
            cash -= bridge["late"]
        elif i == 8:
            # The banking pilot releases held savings at day-eight settlement.
            # In the earlier credit study that transfer appears at the next opening.
            cash += bridge.get("unlocked", 0) - bridge["repaid"]
            bank += bridge["repaid"]
        audit.require((cash, bank, warehouse) == tuple(int(day[k]) for k in ("n_cash", "bank", "wholesale")),
                      f"{run} {path} term {term} day {i} unreconciled account")

    bridge.update(decision=b["decision"], paid=paid, principal_loss=max(0, principal - bridge["repaid"]),
                  fee_received=max(0, bridge["repaid"] - principal))
    row.update(bridge=bridge, orders=ordered, north_in=deliveries, south_in=row["later_delivered"] - deliveries,
               day1_shelf=int(days[0]["n_stock"]), day1_warehouse=int(days[0]["warehouse"]),
               rate=int(north["rate"]), votes=tuple(r["pick"] for r in rows(data, "votes", run, path, term)))
    return row


def market(data, run, path):
    terms = [period(data, run, path, t) for t in range(1, 5)]
    out = after_opening(terms)
    for last, now in zip(terms, terms[1:]):
        previous, bill = last["bridge"], now["bridge"]
        audit.require(previous["closing"] == bill["carried"] and last["closing"] == now["opening"] and
                      previous["restricted"] == bill["released"] + previous.get("unlocked", 0) and
                      last["bank"] + now["repaid"] - now["borrowed"] - bill["principal"] + bill["repaid"] == now["bank"],
                      "carried bank balance, till, reserve or warehouse discrepancy")
    out.update(periods=terms[1:], paid_terms=tuple(sum(t["jobs"][h] != "none" for t in terms[1:]) for h in range(4)))
    return out


def compare(data):
    """Report drift rather than assuming identical independent calls."""
    old = verify_liquidity.load()[0]
    alignment = audit.alignment(data, old)
    def remove(row, ignore):
        return tuple(v for k, v in row.items() if k not in ignore)
    repeat, control = [], []
    for name, records in data.items():
        def extract(table, key, value, omit):
            return [remove(r, omit) for r in table if r[key] == value]
        if extract(records, "run", "1", {"run", "ms"}) != extract(records, "run", "6", {"run", "ms"}):
            repeat.append(name)
        if name in old:
            ignore = {"path", "ms", "call"}
            if extract(records, "path", "plain", ignore) != extract(old[name], "path", "room", ignore):
                control.append(name)
    # Distinguish accepting the offer from automatic use of the line. Only
    # compare realized paths after verifying the terms of the two loans.
    def outcomes(table, path):
        return [remove(r, {"path", "call", "ms", "decision"}) for r in table
                if r["path"] == path and r.get("stage") != "bridge"]
    differences = [name for name, table in data.items() if outcomes(table, "offer") != outcomes(table, "line")]
    return dict(**alignment, repeat_drift=repeat, plain_vs_room_drift=control,
                offer_vs_line_drift=differences)


def report(data, calls, detail):
    print("Before assessment, repeat and no-bill controls", compare(data))
    for run in (None, "1"):
        selected = [c for c in calls if run is None or c["run"] == run]
        ms = sorted(int(r["ms"]) for r in selected)
        uses = sum(run is None or r["run"] == run for r in data["choices"])
        tokens = [[int(r[field]) for r in selected] for field in ("input", "output")]
        print(run or "All", "calls/shared", len(ms), uses - len(ms), "p50/p95 ms", median(ms),
              ms[ceil(.95*len(ms))-1], "tokens in/out", *(sum(v) if min(v) >= 0 else "unknown" for v in tokens))
    print("Run Path | North rate, shelf, dock, orders, received, South in | gap, choice, principal, recovered,",
          "bank loss, dock loss, blocked | meals T2 T3 T4 total | wages, food spent, homes borrowed, bank close")
    totals = {p: Counter() for p in audit.PATHS}
    contrasts = []
    for run, label in enumerate(SETTINGS, 1):
        markets = {p: market(data, run, p) for p in audit.PATHS}
        opening = {p: m["periods"][0] for p, m in markets.items()}
        for p, m in markets.items():
            t = opening[p]
            b = t["bridge"]
            print(label, p, "|", t["rate"], t["day1_shelf"], t["day1_warehouse"], t["orders"], t["north_in"],
                  t["south_in"], "|", *(b[k] for k in ("overdue", "decision", "principal", "repaid", "bank_loss",
                  "loss", "blocked")), "|", *m["meals_by_term"], m["sold"], "|", sum(m["wages"]), sum(m["spent"]),
                  m["borrowed"], m["bank"])
            if run != 6:
                totals[p].update({k: b[k] for k in ("principal", "repaid", "principal_loss", "bank_loss", "loss")})
                totals[p].update(output=m["output"], food_margin=m["margin2"]/2,
                                 meals=m["sold"], failed=m["failed"])
            if detail:
                print("  Billing", b)
                print("  Terms 2-4", "paid terms", m["paid_terms"], "wages", m["wages"], "meals", m["meals"],
                      "spent", m["spent"], "debt", m["debt"], "borrow / repay / loss", m["borrowed"], m["repaid"], m["loss"])
                for v in m["periods"]:
                    print("  Term", v["term"], v["votes"], v["policy"], "hires", v["jobs"], "pay", v["wages"],
                          "meals", v["meals"], "spent", v["spent"], "debts", v["debt"], "borrow / repay / loss",
                          v["borrowed"], v["repaid"], v["loss"], "output / margin", v["output"], v["margin2"]/2)
        eligible = not any(opening[p]["rate"] == 0 or not opening[p]["bridge"]["overdue"] for p in ("grace", "stop"))
        differences = {p: (t["north_in"]-opening["stop"]["north_in"], t["later_delivered"]-opening["stop"]["later_delivered"],
                           t["sold"]-opening["stop"]["sold"], markets[p]["sold"]-markets["stop"]["sold"])
                       for p, t in opening.items() if p != "stop"}
        print(label, "agreement and arrears", eligible, "vs Stop (North in, all in, meals T2, meals T2-4)", differences)
        if run != 6:
            contrasts.append(differences["grace"][0])
    print("Across five settings. Loss is unpaid storage. Bank loss includes unpaid fees.")
    for p in audit.PATHS:
        print(p, dict(totals[p]))
    print("Grace minus Stop deliveries across five settings, check starting alignment above", Counter(contrasts))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="include individual terms and households")
    report(*audit.load(), parser.parse_args().detail)
