"""Reconcile the last-mile contract, its funding source and the public balance across markets."""
from copy import deepcopy

from verify_allocation import require
from verify_transfer import verify as verify_trade


POLICIES = ("private", "discount", "city")


def balance(value):
    return type(value) is int and 0 <= value <= 71


def verify(base, row):
    """Remove only a reported reimbursement before auditing the underlying private transaction."""
    fields = {"market", "policy", "terms", "opening", "paid", "closing", "trade"}
    require(type(row) is dict and row.keys() == fields, "wrong subsidy fields")
    policy, opening, paid = row["policy"], row["opening"], row["paid"]
    require(type(row["market"]) is int and row["market"] > 0, "invalid market")
    require(type(policy) is str and policy in POLICIES and type(row["terms"]) is str, "invalid policy")
    require(balance(opening) and balance(row["closing"]) and type(paid) is int and paid in (0, 1),
            "invalid treasury amount")
    trade = row["trade"]
    require(type(trade) is dict, "invalid transaction")
    private = trade
    if paid:
        # A credit belongs to the receiving till. It changes neither retail
        # turnover nor the cash available to fund the courier at pickup.
        shops, buyer = trade.get("shops"), trade.get("buyer")
        require(type(shops) is list and len(shops) == 2 and buyer in ("N", "S"), "missing recipient")
        i = ("N", "S").index(buyer)
        shop = shops[i]
        require(type(shop) is dict and all(type(shop.get(k)) is int for k in ("cash", "profit")),
                "invalid reimbursed balance")
        private = dict(trade, shops=shops.copy())
        private["shops"][i] = dict(shop, cash=shop["cash"] - 1, profit=shop["profit"] - 1)
    verify_trade(base, private)
    require((trade["trip"], trade["wage"], trade["reserve"]) == (8, 2, 0), "wrong contract conditions")

    # Reconstruct eligibility from the first checkout, before consulting
    # any claim that the later sale qualified for a public payment.
    waiting = [h["id"] for h in base["households"] if h["action"] == "empty"]
    eligible = bool(waiting) and any(s["leftover"] for s in base["shops"])
    terms = "private" if policy == "city" and opening == 0 else policy
    require(row["terms"] == (terms if eligible else "none"), "incorrect offer or budget fallback")
    if eligible:
        quote = "two" if terms == "discount" else "three"
        require(trade["ask"] in (quote, "keep", "error"), "wrong seller terms")
    else:
        require(trade["ask"] == "off", "negotiation without a stranded meal")
    served = [h["id"] for h in trade["households"] if h["id"] in waiting and h["meal"]]
    if served:
        require(served == [trade["family"]] and trade["response"] == "buy"
                and trade["arrival"] == 9 and trade["status"] == "sold", "unverified sale")
    require(paid == int(bool(served) and terms == "city"), "missing or unearned reimbursement")
    require(row["closing"] + paid == opening, "public funds out of balance")


def verify_series(bases, rows, policy, budget):
    """Use the original assignment order. Only the treasury carries over between markets."""
    require(isinstance(bases, dict) and bases and type(rows) is list and len(rows) == len(bases),
            "missing or extra market")
    require(type(policy) is str and policy in POLICIES and balance(budget), "invalid series")
    spent = sales = 0
    settings = set()
    for (market, base), row in zip(bases.items(), rows):
        verify(base, row)
        require(type(market) is int and row["market"] == market and row["policy"] == policy,
                "unexpected, duplicate or reordered market")
        settings.add((base["reverse"], row["trade"]["delay"]))
        require(len(settings) == 1, "queue or travel conditions changed during the series")
        require(row["opening"] == budget - spent, "prior balance lost or spent twice")
        sales += row["trade"]["ledger"]["meals"] - base["ledger"]["meals"]
        spent += row["paid"]
        require(spent == (min(sales, budget) if policy == "city" else 0),
                "payments do not match the first eligible sales")


def tests(settle):
    """Exercise the last two credits, including rejected deals and paid but late deliveries."""
    from allocation import simulate as checkout

    buy = dict(ask="three", response="buy", job="take")
    counter = dict(ask="three", response="counter", final="accept", job="take")
    actions = [{}, dict(ask="keep"), dict(ask="three", response="pass"),
               dict(ask="three", response="counter", final="refuse"), counter,
               dict(buy, job="skip"), dict(buy, job="error"), buy, buy, buy]
    # Use a non-monotonic assignment so sorting by ID changes the treatment.
    ids = (9, 4, 2, 7, 5, 1, 6, 10, 3, 8)
    bases = {k: checkout([2, 2] if k == 9 else [4, 4], priority="N" if k % 2 == 0 else "S") for k in ids}
    before = deepcopy(bases)
    rows = [settle(k, bases[k], "city", credit, choice)
            for k, credit, choice in zip(ids, [2] * 8 + [1, 0], actions)]
    verify_series(bases, rows, "city", 2)
    require(bases == before and [r["paid"] for r in rows] == [0] * 7 + [1, 1, 0],
            "refusal, error or late trip consumed a credit")
    require(rows[4]["trade"]["pay"] == 2 and rows[4]["trade"]["arrival"] == 12
            and rows[-1]["terms"] == "private", "unpaid courier or missing fallback")
    base, funded = bases[10], rows[-3]
    private = settle(10, base, "private", 0, buy)
    discount = settle(10, base, "discount", 0, dict(buy, ask="two"))
    delayed = settle(10, base, "city", 2, buy, delay=4)
    for row, tills in ((private, [18, 14]), (discount, [17, 15]), (funded, [18, 15]), (delayed, [18, 9])):
        verify(base, row)
        require([s["cash"] for s in row["trade"]["shops"]] == tills, "wrong incidence of cost")
    require(delayed["closing"] == 2 and delayed["trade"]["arrival"] == 13, "subsidized late delivery")
    reverse = checkout([4, 4], reverse=True)
    reversed_row = settle(10, reverse, "city", 2, buy)
    verify(reverse, reversed_row)
    require(reversed_row["paid"] == 1 and reversed_row["trade"]["ledger"]["loss"] == 2,
            "reimbursement depended on household repayment")

    rejected = 0

    def reject(bad, source=base):
        nonlocal rejected
        try:
            verify(source, bad)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted invalid public settlement")

    for key in funded:
        reject({k: v for k, v in funded.items() if k != key})
    for change in (dict(extra=1), dict(opening=72), dict(market=True), dict(paid=True),
                   dict(closing=1.0), dict(terms="private"), dict(policy="discount", terms="discount"),
                   dict(policy="private", terms="private"), dict(paid=0, closing=2),
                   dict(opening=0, closing=-1), dict(trade=private["trade"])):
        reject(dict(funded, **change))
    reject(dict(discount, policy="private", terms="private"))
    reject(dict(private, policy="city", terms="city", opening=1, closing=1))
    reject(dict(rows[-1], terms="city"), bases[8])
    reject(dict(funded, trade=dict(funded["trade"], reserve=1)))
    for old in (rows[0], rows[3], rows[4], delayed):
        bad = deepcopy(old)
        bad.update(paid=1, closing=1)
        for key in ("cash", "profit"):
            bad["trade"]["shops"][int(bad["trade"]["buyer"] == "S")][key] += 1
        reject(bad, bases[old["market"]])
    # A transfer to the wrong shop leaves citywide cash balanced.
    bad = deepcopy(funded)
    for key in ("cash", "profit"):
        bad["trade"]["shops"][0][key] += 1
        bad["trade"]["shops"][1][key] -= 1
    reject(bad)
    # These rows can pass single-market audit. Together they duplicate a
    # case, restore spent funds, change order or change the assigned branch.
    overspend = rows[:-1] + [settle(8, bases[8], "city", 1, buy)]
    different_delay = settle(4, bases[4], "city", 2, actions[1], delay=4)
    for series, records in ((bases, rows[:-1]), (bases, rows + rows[:1]), (bases, rows[::-1]),
                            (bases, rows[:1] + rows[:1] + rows[2:]), (bases, overspend),
                            (bases, rows[:1] + [different_delay] + rows[2:]),
                            ({**bases, 10: reverse}, rows[:7] + [reversed_row] + rows[8:])):
        try:
            verify_series(series, records, "city", 2)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted invalid subsidy series")
    return rejected
