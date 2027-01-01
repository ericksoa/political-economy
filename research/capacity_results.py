"""Link two-store borrowing decisions to actual next-opening wages, collections and write-offs."""
import argparse
from collections import Counter

import framing_results as framing
import price_results as price
import sequence_results as sequence
import verify_capacity as audit
from verify_learning import require
from wholesale_results import SETTINGS


PATHS = audit.PATHS
load = audit.load
observations = audit.observations
totals = sequence.totals


def collection(offer, loan, closing, worker):
    """Immediate illustrations assume no further spending. Collection uses the carried wallet."""
    e = offer["turn"]
    after = e["wallet"] + e["principal"] - offer["paid"]
    due = e["due"]
    require(e["principal"] == loan["principal"] == 8 and loan["claim"] == due == 9 and
            0 <= closing <= after < due, "invalid draw or carried balance")
    item = dict(run=e["run"], path=e["path"], term=e["term"], day=e["day"], home=e["home"],
                seller=e["reply"], paid=offer["paid"], after=after, closing=closing, due=due,
                math_shown=e["path"] in ("capMath", "capBoth", "capCodes"),
                short_if_zero=due-after, left_if_16=after+16-due,
                opening=None, wages=None, no_wage_repaid=None, repaid=None, loss=None, default=None,
                unresolved=loan["open_claim"])
    if e["term"] == 4:
        require(worker is None and loan["open_claim"] == due, "invented collection after last term")
        return item
    require(worker is not None and int(worker["opening"]) == closing and not loan["open_claim"],
            "missing or inconsistent next opening")
    wages, repaid, loss = (int(worker[k]) for k in ("wage", "repay", "loss"))
    require(repaid == min(due, closing+wages) == loan["repaid"] and
            loss == due-repaid == loan["principal_loss"]+loan["fee_loss"], "collection mismatch")
    item.update(opening=closing, wages=wages, no_wage_repaid=min(closing, due), repaid=repaid,
                loss=loss, default=loss > 0)
    return item


def summarize(turns, loans):
    """A repeat is a later funded two-store offer to the same home in the same term."""
    seen = set()
    result = Counter(offers=len(turns), draws=len(loans), waits=len(turns)-len(loans),
                     repeats=0, repeat_draws=0, matured=0, defaults=0, zero_wage=0, paid_work=0,
                     zero_wage_defaults=0, paid_work_defaults=0, repaid=0, loss=0, no_wage_repaid=0,
                     unresolved=0, open_claim=0)
    for o in turns:
        e = o["turn"]
        key = e["run"], e["term"], e["home"]
        if key in seen:
            result["repeats"] += 1
            result["repeat_draws"] += int(e["principal"] > 0)
        seen.add(key)
    for item in loans:
        if item["unresolved"]:
            result["unresolved"] += 1
            result["open_claim"] += item["unresolved"]
            continue
        group = "paid_work" if item["wages"] else "zero_wage"
        result[group] += 1
        result[group+"_defaults"] += int(item["default"])
        result["matured"] += 1
        result["defaults"] += int(item["default"])
        for k in ("repaid", "loss", "no_wage_repaid"):
            result[k] += item[k]
    require(result["draws"] == sum(o["turn"]["principal"] > 0 for o in turns) and
            9*result["draws"] == result["repaid"]+result["loss"]+result["open_claim"],
            "unreconciled two-store loans")
    return result


def market(data, run, path, events=None):
    if events is None:
        events = observations(data)
    m = sequence.market(data, run, path, events, gates=audit.GATES)
    workers = {(int(w["term"]), int(w["home"])): w for w in data["workers"]
               if w["run"] == str(run) and w["path"] == path}
    claims = {(l["term"], l["day"], l["home"]): l for l in m["loans"]}
    dual = [o for o in m["opportunities"] if o["kind"] == "dual"]
    issued = []
    for offer in dual:
        e = offer["turn"]
        t, h = e["term"], e["home"]
        loan = claims.get((t, e["day"], h))
        require((loan is not None) == bool(e["principal"]), "draw and receipt disagree")
        if loan:
            closing = m["periods"][t-2]["cash"][h]
            issued.append(collection(offer, loan, closing, workers.get((t+1, h))))
    gates = [o for o in dual if o["calls"][0]["stage"] == "loanGate"]
    gate_loans = issued if path in audit.SPLIT else []
    require(len(gates) == (len(dual) if path in audit.SPLIT else 0) and
            len(gate_loans) == m["costs"]["extra"]["calls"], "gate exposure mismatch")
    m.update(first_gate=gates[0]["turn"] if gates else None, gate_turns=gates, gate_loans=gate_loans,
             gates=summarize(gates, gate_loans), dual_loans=issued, dual_credit=summarize(dual, issued))
    return m


def evaluate(data, events=None):
    return framing.evaluate(data, observations(data) if events is None else events, paths=PATHS, market_fn=market)


def first_comparison(markets, checks, before=PATHS[0], after=PATHS[1], *, dual=False):
    if not dual:
        return framing.first_comparison(markets, checks, before, after)
    selected = {s: {p: dict(first_offer=m["first_dual"]) for p, m in group.items()} for s, group in markets.items()}
    drift = [(r, after) for r, p, q in checks["pre_dual"] if {p, q} == {before, after}]
    flags = dict(checks, no_offer=checks["no_dual"], pre_offer=drift)
    return framing.first_comparison(selected, flags, before, after)


def gate_totals(markets, path, *, include_joint=False):
    key = "dual_credit" if include_joint else "gates"
    counts = Counter()
    for label in SETTINGS[:5]:
        counts.update(markets[label][path][key])
    return counts


def report(data, calls, verbose=False):
    events = observations(data)
    checks = audit.alignment(data, events)
    markets = evaluate(data, events)
    print("Alignment flags", checks)
    framing.timing(data, calls)
    print("Terms 2–4 for meals, work and market calls. Lending from day 2 of term 2.")
    print("Setting path | first two-store reply | single offers draws | dual offers draws waits extra calls | "
          "cheaper costlier waits at unequal prices | meals T2 T3 T4 total | paid terms wages debt")
    for label, paths in markets.items():
        for path, m in paths.items():
            first = m["first_dual"]
            single, dual = m["menus"]["single"], m["menus"]["dual"]
            print(label, path, "|", first["reply"] if first else "-", "|", single["offers"], single["draws"],
                  "|", *(dual[k] for k in ("offers", "draws", "waits", "extra")), "|",
                  *(m["prices"][k] for k in ("cheaper", "costlier", "decline")), "|",
                  *m["meals_by_term"], m["sold"], "|", sum(m["paid_terms"]), sum(m["wages"]), sum(m["debt"]))
            if verbose:
                price.detail(label, path, m)
                print("  Service", m["costs"])
                for item in m["dual_loans"]:
                    print("  Two-store loan", item)
    print("First two-store offers on matched histories, excluding Repeat A")
    for left, right in audit.PAIRS:
        print(left, "to", right, dict(first_comparison(markets, checks, left, right, dual=True)))
    print("Five distinct settings. Later offers can recur after waiting and depend on prior choices.")
    print("Short_if_zero and left_if_16 assume no further spending. Only Math, Both and Codes show them.")
    print("Zero wage and paid work use actual next wages. No-wage repayment holds the carried wallet fixed.")
    print("Service times sum sequential calls per opportunity. Market times are per call. None means unavailable.")
    for path in PATHS:
        outcomes, credit, access, prices, menus, costs = totals(markets, path)
        print(path, dict(outcomes), dict(credit), dict(access), "price comparisons", dict(prices))
        print("  Single", dict(menus["single"]), "dual", dict(menus["dual"]))
        counts = gate_totals(markets, path, include_joint=True)
        rate = f"{counts['draws']/counts['offers']:.1%}" if counts["offers"] else "undefined"
        print("  Gate acceptance" if path in audit.SPLIT else "  Joint two-store purchases", rate, dict(counts))
        for group, card in costs.items():
            print(" ", group, "units/calls", card["opportunities"], card["calls"], "input/output",
                  card["input"], card["output"], "total/p50/p95 ms", card["ms"], card["p50"], card["p95"])


def test_rules():
    sequence.test_rules()
    turn = dict(run=1, path="capCodes", term=2, day=3, home=1, wallet=5, principal=8, due=9, reply="north")
    offer = dict(turn=turn, paid=6)
    loan = dict(principal=8, claim=9, repaid=3, principal_loss=5, fee_loss=1, open_claim=0)
    worker = dict(opening="3", wage="0", repay="3", loss="6")
    lost = collection(offer, loan, 3, worker)
    paid = collection(offer, dict(loan, repaid=9, principal_loss=0, fee_loss=0), 3,
                      dict(worker, wage="16", repay="9", loss="0"))
    last = dict(offer, turn=dict(turn, term=4))
    pending = collection(last, dict(loan, open_claim=9, repaid=0, principal_loss=0, fee_loss=0), 3, None)
    require(lost["short_if_zero"] == 2 and lost["left_if_16"] == 14 and lost["loss"] == 6 and
            paid["no_wage_repaid"] == 3 and paid["repaid"] == 9 and not paid["default"] and
            pending["wages"] is None and pending["default"] is None, "wage and maturity confusion")
    wait = dict(turn=dict(turn, day=2, principal=0, due=0, reply="wait"))
    counts = summarize([wait, offer, last], [lost, pending])
    require(counts["repeats"] == counts["repeat_draws"] == counts["defaults"] == counts["unresolved"] == 1,
            "repeat or unresolved claim counted incorrectly")
    for bad in (None, dict(worker, wage="16"), dict(worker, opening="7"), dict(worker, loss="0")):
        try:
            collection(offer, loan, 3, bad)
        except ValueError:
            continue
        raise AssertionError("accepted altered collections")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--detail", action="store_true", help="show term ledgers and each financed two-store purchase")
    parser.add_argument("--test", action="store_true", help="check known collection and nonpayment examples")
    args = parser.parse_args()
    if args.test:
        test_rules()
    report(*load(), args.detail)
