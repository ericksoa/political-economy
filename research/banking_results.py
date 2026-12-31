"""Compare loan losses, a fixed-trading calculation and outcomes for the four original homes."""
import argparse
from collections import Counter
from itertools import zip_longest
from math import ceil
from statistics import median

import banking_access as access
import verify_banking as audit
import verify_credit_market as credit
from credit_results import market, rows
from wholesale_results import SETTINGS


def comparison(data, archived):
    """Check a repeat and compare Early with archived Offer at the same economic boundary."""
    checks = audit.alignment(data, archived)

    def select(table, ignore, **criteria):
        return [{k: v for k, v in r.items() if k not in ignore} for r in table
                if criteria.items() <= r.items()]

    repeat, control = [], []
    for name, records in data.items():
        if select(records, {"run", "ms"}, run="1") != select(records, {"run", "ms"}, run="6"):
            repeat.append(name)
        # Only North's reported till and the display of released savings cross
        # the snapshot boundary. Check the old carry against its own release.
        ignore = {"path", "ms", "call", "unlocked"}
        baseline = select(archived[name], ignore, path="offer")
        releases = {r["run"]: int(r["released"]) for r in archived["bridges"]
                    if r["path"] == "offer" and r["term"] == "3"}
        for r in baseline:
            amount = releases[r["run"]]
            if name == "days" and r["term"] == "2" and r["day"] == "8":
                r["n_cash"] = str(int(r["n_cash"]) + amount)
            if name == "bridges":
                if r["term"] == "2":
                    r["closing"] = str(int(r["closing"]) + amount)
                if r["term"] == "3":
                    r.update(carried=str(int(r["carried"]) + amount), released="0")
        if select(records, ignore, path="early") != baseline:
            control.append(name)
    return dict(**checks, repeat_drift=repeat, early_vs_offer_drift=control)


def first_change(data, run, before, after):
    def trace(path):
        return [(r["day"], r["stage"], r["actor"], r["menu"], r["pick"])
                for r in rows(data, "choices", run, path, 2)]
    return next(((a, b) for a, b in zip_longest(trace(before), trace(after)) if a != b), None)


def mechanical(bill):
    """Replay collection only. Do not inject proceeds into later decisions."""
    principal = bill["principal"]
    claim = principal + int(principal > 0)
    collectible = bill["day8_cash"] + bill["unlocked"]
    recovered = min(collectible, claim)
    return recovered, max(0, principal - recovered)


def contrast(values):
    early, floor, late, both = [values[p] for p in audit.PATHS]
    return (late - early, floor - early, both - late, (both - late) - (floor - early))


def evaluate(data):
    events = access.observations(data)
    result = {}
    for run, label in enumerate(SETTINGS, 1):
        markets = {}
        for path in audit.PATHS:
            m = market(data, run, path)
            t = m["periods"][0]
            b = t["bridge"]
            selected = [e for e in events if e["run"] == run and e["path"] == path]
            now = access.summary([e for e in selected if e["term"] == 2])
            later = access.summary([e for e in selected if e["term"] > 2])
            audit.require(now["meals"] + later["meals"] + sum(
                int(rows(data, "days", run, path, 2)[0][f"h{h}"].split("/")[4]) for h in range(4)) == m["sold"],
                "home-day and period meals differ")
            m.update(bill=b, now=now, later=later)
            markets[path] = m
        result[label] = markets
    return result


def report(data, calls, detail):
    print("Alignment", comparison(data, credit.load()[0]))
    for run in (None, "3"):
        fresh = [r for r in calls if run is None or r["run"] == run]
        count = sum(run is None or r["run"] == run for r in data["choices"])
        ms = sorted(int(r["ms"]) for r in fresh)
        usage = [[int(r[k]) for r in fresh] for k in ("input", "output")]
        print("All" if run is None else "C", "calls/shared", len(ms), count-len(ms),
              "p50/p95 ms", median(ms), ms[ceil(.95*len(ms))-1],
              "input/output", *(sum(v) if min(v) >= 0 else "unknown" for v in usage))
    result = evaluate(data)
    totals = {p: Counter() for p in audit.PATHS}
    print("Setting Path | bank gap choice principal paid principal_loss fee_received dock_loss |",
          "T2 days 2-8 (offers loans short meals) | meals T2 T3 T4 total | paid terms wages")
    for label, markets in result.items():
        for path, m in markets.items():
            b = m["bill"]
            print(label, path, "|", *(b[k] for k in ("bank", "overdue", "decision", "principal", "repaid",
                  "principal_loss", "fee_received", "loss")), "|",
                  *(m["now"][k] for k in ("offered", "draw", "short", "meals")), "|", *m["meals_by_term"],
                  m["sold"], "|", sum(m["paid_terms"]), sum(m["wages"]))
            if label != "Repeat A":
                totals[path].update({k: b[k] for k in ("principal", "repaid", "principal_loss", "fee_received",
                                                        "bank_loss", "loss")})
                totals[path].update(loans=int(b["principal"] > 0), meals=m["sold"], pay=sum(m["wages"]),
                                    jobs=sum(m["paid_terms"]), spending=sum(m["spent"]), debt=sum(m["debt"]),
                                    output=m["output"], margin=m["margin2"]/2, defaults=m["defaults"])
            if detail:
                print("  Bill", b, "T2 days 2-8", dict(m["now"]), "T3-4", dict(m["later"]))
                print("  Homes jobs", m["paid_terms"], "wages", m["wages"], "meals", m["meals"],
                      "spent", m["spent"], "debt", m["debt"], "borrow / repay / loss",
                      m["borrowed"], m["repaid"], m["loss"])
                for t in m["periods"]:
                    print("  Term", t["term"], "jobs", t["jobs"], "votes", t["votes"], t["policy"],
                          "North orders / deliveries after checkout", t["orders"], t["north_in"],
                          "output", t["output"], "margin", t["margin2"]/2, "bank", t["bank"])
        for before, after in (("early", "late"), ("floor", "dual")):
            anchor, actual = markets[before]["bill"], markets[after]["bill"]
            change = first_change(data, SETTINGS.index(label) + 1, before, after)
            print(label, before, "to", after, "fixed recovery/loss", mechanical(anchor),
                  "actual", (actual["repaid"], actual["principal_loss"]), "first T2 change", change)
        print(label, "Late−Early / Floor−Early / Both−Late / interaction, principal loss",
              contrast({p: m["bill"]["principal_loss"] for p, m in markets.items()}), "meals",
              contrast({p: m["sold"] for p, m in markets.items()}))
    print("Five distinct settings, supplier loss in loss, bank loss includes unpaid fees")
    for p, counts in totals.items():
        print(p, dict(counts))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="print per-setting and household receipts")
    report(*audit.load(), parser.parse_args().detail)
