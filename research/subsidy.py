"""Clear one transaction at a time against a shared municipal budget."""
from functools import lru_cache
from itertools import product

from transfer import opportunity, opening as checkout, simulate
from transfer_design import markets
from verify_learning import require
from verify_transfer import verify as check_trade

POLICIES = ("private", "discount", "city")
CAP = 20


def contract(policy, balance, eligible):
    require(policy in POLICIES and type(balance) is int and 0 <= balance <= 71, "unknown terms or budget")
    if not eligible:
        return "none"
    return "private" if policy == "city" and not balance else policy


def settle(market, base, policy, opening, actions, delay=0):
    """Payment follows the verified new retail receipt, never a promise or pickup."""
    require(type(market) is int and market > 0, "invalid market")
    require(type(actions) is dict and actions.keys() <= {"ask", "response", "final", "job"},
            "decisions cannot override contract conditions")
    seller, buyer, family = opportunity(base)
    terms = contract(policy, opening, seller != "-")
    if terms == "none":
        require(not actions, "ineligible negotiation")
    else:
        price = "two" if terms == "discount" else "three"
        require(actions.get("ask") in (price, "keep", "error"), "wrong quote for contract")
    trade = simulate(base, trip=8, wage=2, delay=delay, **actions)
    check_trade(base, trade)
    paid = 0
    if terms == "city" and trade["extra"]:
        customer = next(h for h in trade["households"] if h["id"] == family)
        recipient = next(s for s in trade["shops"] if s["name"] == buyer)
        require(trade["status"] == "sold" and 0 <= trade["arrival"] <= 10 and
                customer["meal"] == 1 and customer["spent"] == 5 and opening > 0,
                "payment without a verified timely sale")
        paid = 1
        recipient["cash"] += paid
        recipient["profit"] += paid
    return dict(market=market, policy=policy, terms=terms, opening=opening, paid=paid,
                closing=opening-paid, trade=trade)


@lru_cache(None)
def baseline(market, reverse=False):
    src = markets()[market]
    return checkout([src["n_order"], src["s_order"]], priority=src["priority"], reverse=reverse)


def run(order, policy, budget, get_actions, delay=0, reverse=False):
    from verify_subsidy import verify_series
    require(len(set(order)) == len(order), "duplicate market")
    bases = {m: baseline(m, reverse) for m in order}
    balance = budget
    rows = []
    for m, base in bases.items():
        terms = contract(policy, balance, bool(markets()[m]["leftover"]))
        actions = get_actions(m, terms) if terms != "none" else {}
        row = settle(m, base, policy, balance, actions, delay)
        rows.append(row)
        balance = row["closing"]
    verify_series(bases, rows, policy, budget)
    return rows


def direct(market, terms):
    return dict(ask="two" if terms == "discount" else "three", response="buy", job="take")


def tests():
    from verify_subsidy import tests as damage
    order = list(markets())
    n = 0
    for policy, budget, delay in product(POLICIES, (0, 1, CAP, 71), (0, 4)):
        rows = run(order, policy, budget, direct, delay)
        paid = budget if policy == "city" and not delay else 0
        require(sum(x["paid"] for x in rows) == paid and
                sum(x["trade"]["extra"] for x in rows) == (0 if delay else 71) and
                sum(x["trade"]["ledger"]["stock"] for x in rows) == 94, "scripted controls")
        n += len(rows)
    base = baseline(97)
    try:
        settle(97, base, "city", CAP, dict(direct(97, "city"), reserve=1))
    except ValueError:
        pass
    else:
        raise AssertionError("contract terms leaked through decision interface")
    for policy, expected in zip(POLICIES, ([18, 14], [17, 15], [18, 15])):
        r = settle(97, base, policy, CAP, direct(97, policy))
        require([s["cash"] for s in r["trade"]["shops"]] == expected, "S2 example changed")
    print(n, "scripted markets reconciled,", damage(settle), "corrupted records rejected")


if __name__ == "__main__":
    tests()
