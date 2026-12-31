"""Link each household advance to its own next opening and compare the nine offers."""
import argparse
from collections import Counter
from itertools import zip_longest
from math import ceil
from statistics import median

import verify_banking
import verify_debt as audit
from credit_results import period, rows
from wholesale_results import SETTINGS


PATHS = audit.PATHS
load = audit.load


def claims(data, run, path):
    """Preserve the draw day. A nine-credit balance alone cannot identify the contract."""
    loans = []
    for term in range(1, 5):
        days = rows(data, "days", run, path, term)
        next_open = {int(w["home"]): w for w in rows(data, "workers", run, path, term+1)}
        for h in range(4):
            issued = []
            for d in days:
                receipt = d[f"h{h}"].split("/")
                principal = int(receipt[8])
                if principal:
                    issued.append((int(d["day"]), principal, int(receipt[9])))
            audit.require(len(issued) <= 1, "multiple household loans in one term")
            if not issued:
                if term < 4:
                    audit.require(next_open[h]["repay"] == next_open[h]["loss"] == "0",
                                  "resolution without a draw")
                continue
            day, principal, due = issued[0]
            active = audit.active(term, day)
            fee = int(not active or path not in audit.FREE)
            protect = 8 if active and path in audit.KEEP else 0
            audit.require(due == principal+fee, "loan terms changed")
            item = dict(home=h, term=term, day=day, active=active, principal=principal, fee=fee,
                        protected=protect, claim=due, repaid=0, principal_loss=0, fee_loss=0,
                        open_claim=due, open_principal=principal)
            if term < 4:
                w = next_open[h]
                recovered = min(due, max(0, int(w["opening"]) + int(w["wage"]) - protect))
                audit.require(int(w["repay"]) == recovered and int(w["loss"]) == due - recovered,
                              "opening collection not matched to original terms")
                lost = max(0, principal-recovered)
                item.update(repaid=recovered, principal_loss=lost, fee_loss=due-recovered-lost,
                            open_claim=0, open_principal=0)
            loans.append(item)
    return loans


def lending(loans):
    out = Counter(draws=len(loans))
    borrowers = {l["home"] for l in loans}
    dates = {(l["home"], l["term"]) for l in loans}
    out["borrowers"] = len(borrowers)
    out["consecutive"] = sum(any((h, t) in dates and (h, t+1) in dates for t in (2, 3)) for h in borrowers)
    out["matured"] = sum(l["term"] < 4 for l in loans)
    out["defaults"] = sum(l["principal_loss"] + l["fee_loss"] > 0 for l in loans)
    for key in ("principal", "fee", "repaid", "principal_loss", "fee_loss", "open_claim", "open_principal"):
        out[key] = sum(l[key] for l in loans)
    audit.require(out["principal"]+out["fee"] == out["repaid"]+out["principal_loss"]+
                  out["fee_loss"]+out["open_claim"], "issued claims do not reconcile")
    return out


def market(data, run, path):
    terms = [period(data, run, path, t) for t in range(1, 5)]
    loans = claims(data, run, path)
    for old, new in zip(terms, terms[1:]):
        b = new["bridge"]
        audit.require(b["carried"] == old["bridge"]["closing"] and new["opening"] == old["closing"] and
                      old["bank"] + new["repaid"] - new["borrowed"] - b["principal"] + b["repaid"] == new["bank"]
                      and sum(old["debt"]) == new["repaid"] + new["loss"], "balances at term boundary")
    later = terms[1:]
    m = {k: sum(r[k] for r in later) for k in ("sold", "borrowed", "repaid", "loss", "defaults",
         "cuts", "hires", "retail_jobs", "requested", "delivered", "receipts", "payroll", "retail",
         "margin2", "cash_change", "output", "aid", "revenue")}
    for key in ("meals", "spent", "wages"):
        m[key] = tuple(map(sum, zip(*(r[key] for r in later))))
    for key in ("debt", "cash", "bank", "closing", "failed"):
        m[key] = terms[3][key]
    m.update(periods=later, loans=loans, credit=lending([l for l in loans if l["active"]]),
             paid_terms=tuple(sum(t["jobs"][h] != "none" for t in later) for h in range(4)),
             meals_by_term=tuple(t["sold"] for t in later))
    audit.require(sum(m["debt"]) == m["credit"]["open_claim"] and
                  sum(l["principal"] for l in loans if l["term"] > 1) == m["borrowed"] and
                  sum(l["repaid"] for l in loans) == m["repaid"], "cohort balances")
    return m


def access(events):
    """Classify each turn once. A shelf observed empty takes precedence over bank funds."""
    counts = Counter()
    for e in events:
        if e["offered"]:
            key = "draw" if e["principal"] else "decline"
        elif e["reason"] != "budget":
            key = e["reason"]
        elif not e["n_stock"] and not e["s_stock"]:
            key = "depleted"
        elif e["debt"] or e["barred"]:
            key = "barred"
        elif e["path"] == "cashonly":
            key = "off"
        else:
            key = "unfunded"
        counts[key] += 1
    audit.require(sum(counts.values()) == len(events), "turns lost")
    counts["offers"] = counts["draw"] + counts["decline"]
    counts["meals"] = counts["purchase"] + counts["draw"]
    return counts


def evaluate(data):
    events = audit.observations(data)
    out = {}
    for run, name in enumerate(SETTINGS, 1):
        out[name] = {}
        for p in PATHS:
            m = market(data, run, p)
            turns = [e for e in events if e["path"] == p and e["run"] == run]
            m["access"] = access(turns)
            m["immediate"] = access([e for e in turns if e["term"] == 2])
            m["later"] = access([e for e in turns if e["term"] > 2])
            prior = rows(data, "days", run, p, 2)[0]
            shared = sum(int(prior[f"h{h}"].split("/")[4]) for h in range(4))
            audit.require(m["access"]["draw"] == m["credit"]["draws"] and
                          m["access"]["meals"] + shared == m["sold"], "turn and receipt totals disagree")
            out[name][p] = m
    return out


def alignment(data):
    archive = verify_banking.load()[0]
    def chosen(records, run):
        return [{k: v for k, v in row.items() if k not in ("run", "ms")}
                for row in records if row["run"] == str(run)]
    repeat = [k for k, rows in data.items() if chosen(rows, 1) != chosen(rows, 6)]
    return audit.alignment(data, archive), repeat


def first_change(data, run, left, right):
    fields = ("term", "day", "stage", "actor", "menu", "pick")
    def trace(p):
        return [tuple(r[k] for k in fields) for r in data["choices"]
                if r["run"] == str(run) and r["path"] == p and int(r["term"]) > 1]
    return next(((a, b) for a, b in zip_longest(trace(left), trace(right)) if a != b), None)


def totals(markets, path):
    all_credit, all_turns, results = Counter(), Counter(), Counter()
    for name in SETTINGS[:5]:
        m = markets[name][path]
        all_credit.update(m["credit"])
        all_turns.update(m["access"])
        results.update(meals=m["sold"], wages=sum(m["wages"]), paid=sum(m["paid_terms"]),
                       spent=sum(m["spent"]), production=m["output"], jobs_lost=m["cuts"],
                       first_week=m["immediate"]["meals"], later=m["later"]["meals"])
    return results, all_credit, all_turns


def comparisons(markets):
    for factor, step in (("amount", 1), ("remove fee", 2), ("protect", 4)):
        for i, left in enumerate(PATHS[:8]):
            if i & step:
                continue
            right = PATHS[i+step]
            print(factor, right, "minus", left, "meals",
                  [markets[s][right]["sold"] - markets[s][left]["sold"] for s in SETTINGS[:5]],
                  "consecutive", [markets[s][right]["credit"]["consecutive"] -
                                  markets[s][left]["credit"]["consecutive"] for s in SETTINGS[:5]])


def report(data, calls, detail):
    print("Opening vs Banking Late, Repeat A drift", *alignment(data))
    for run in (None, "1"):
        fresh = [r for r in calls if run is None or r["run"] == run]
        uses = sum(run is None or r["run"] == run for r in data["choices"])
        ms = sorted(int(r["ms"]) for r in fresh)
        usage = [[int(r[k]) for r in fresh] for k in ("input", "output")]
        print("All" if run is None else "A", "calls/shared", len(ms), uses - len(ms),
              "p50/p95 ms", median(ms), ms[ceil(.95*len(ms))-1],
              "input/output", *(sum(v) if min(v) >= 0 else "unknown" for v in usage))
    markets = evaluate(data)
    print("Meals over 24 days, including common term 2 day 1", *PATHS)
    for i, (setting, group) in enumerate(markets.items(), 1):
        print(setting, *(m["sold"] for m in group.values()), "first Eight / Gap difference",
              first_change(data, i, "eight", "gap"))
        if detail:
            for p, m in group.items():
                print(setting, p, "paid terms", m["paid_terms"], "wages", m["wages"], "meals", m["meals"],
                      "spent", m["spent"], "debt", m["debt"], "bank", m["bank"])
                print("  New lending", dict(m["credit"]), "first week", dict(m["immediate"]),
                      "following terms", dict(m["later"]))
                for t in m["periods"]:
                    print("  Term", t["term"], "work", t["jobs"], "wages", t["wages"], "meals", t["meals"],
                          "cash", t["cash"], "debt", t["debt"], "votes", t["votes"])
                for item in m["loans"]:
                    print("  Loan", item)
    comparisons(markets)
    print("Five settings. Market outcomes cover 24 days. Credit and access start on term 2 day 2.")
    for p in PATHS:
        print(p, *(dict(x) for x in totals(markets, p)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="show each home and each loan")
    report(*load(), parser.parse_args().detail)
