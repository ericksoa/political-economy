"""An optional second delivery between shops, before wages and collection."""
from itertools import product

from allocation import simulate as opening
from verify_allocation import verify as verify_base
from verify_learning import require

STAGES = ("ask", "response", "final", "job")
ACTIONS = dict(ask=("two", "three", "keep"), response=("buy", "counter", "pass"),
               final=("accept", "refuse"), job=("take", "skip"))
TRIPS = (6, 8, 11)
WAGES = (1, 2, 4)
DEADLINE = 10


def opportunity(base):
    """Return the two firms and the single still-waiting family, if any."""
    verify_base(base)
    require(base["demand"] == [3, 3] and base["choices"] == ["low"]*4,
            "expected the balanced, lower-fee market")
    seller = next((s for s in base["shops"] if s["leftover"]), None)
    customer = next((h for h in base["households"] if h["action"] == "empty"), None)
    if seller is None or customer is None:
        return "-", "-", "-"
    return seller["name"], customer["id"][0], customer["id"]


def negotiate(eligible, available, wage, choose):
    """Only request a decision if its predecessors permit it. Never spend prospective sales."""
    actions = dict.fromkeys(STAGES, "-")

    def decide(stage):
        choice = choose(stage, actions["ask"])
        require(choice in ACTIONS[stage] or choice == "error" or (stage == "ask" and choice == "off"),
                f"invalid {stage} action")
        actions[stage] = choice
        return choice

    if not eligible:
        actions["ask"] = "off"
        return actions, "none", 0
    ask = decide("ask")
    if ask in ("off", "keep", "error"):
        return actions, ask, 0
    response = decide("response")
    if response in ("pass", "error"):
        return actions, response, 0
    price = 2 if ask == "two" else 3
    if response == "counter":
        final = decide("final")
        if final != "accept":
            return actions, final, 0
        price = 1
    if price + wage > available:
        return actions, "funds", 0
    job = decide("job")
    return actions, ("sent" if job == "take" else job), (price if job == "take" else 0)


def simulate(base, ask="off", response="-", final="-", job="-", wage=2, trip=6, delay=0, reserve=0):
    """Branch from a checked baseline. Post only the change to the affected family's payday."""
    require(all(type(v) is int for v in (wage, trip, delay, reserve)) and
            wage in WAGES and trip in TRIPS and delay in (0, 4) and 0 <= reserve <= 14, "invalid terms")
    seller, buyer, family = opportunity(base)
    shops = [s.copy() for s in base["shops"]]
    households = [h.copy() for h in base["households"]]
    ledger = dict(base["ledger"], courier=0)
    tills = {s["name"]: s for s in shops}
    available = tills[buyer]["cash"] - reserve if buyer != "-" else 0
    supplied = dict(ask=ask, response=response, final=final, job=job)
    actions, status, price = negotiate(seller != "-", available, wage, lambda stage, _: supplied[stage])
    require(supplied == actions, "action after terminal decision")
    sent = status == "sent"
    dispatch = arrival = -1
    minutes = pay = extra = 0
    if sent:
        source, shop = tills[seller], tills[buyer]
        dispatch = 4 if response == "counter" else 1
        minutes = trip + delay
        arrival = dispatch + minutes
        pay = wage
        source["leftover"] -= 1
        for key in ("cash", "profit"):
            source[key] += price
            shop[key] -= price + pay
        require(shop["cash"] >= reserve, "payment used reserved cash")
        ledger["courier"] = pay
        # Ownership changes at pickup. Even a late shipment belongs to the receiving shop.
        shop["leftover"] += 1
        status = "late"
        if arrival <= DEADLINE:
            status, extra = "sold", 1
            shop["leftover"] -= 1
            shop["sold"] += 1
            for key in ("cash", "profit", "revenue"):
                shop[key] += 5
            home = next(h for h in households if h["id"] == family)
            require(home["advance"] == home["due"] == home["meal"] == 0, "duplicate checkout")
            # Wages are already present in the empty household's closing cash.
            funds = home["cash"] + 8 - 5
            paid = min(funds, 10)
            home.update(action="low", advance=8, spent=5, meal=1, due=10, repaid=paid, loss=10-paid,
                        cash=funds-paid, points=12 if paid == 10 else 6)
            ledger["bank"] += paid - 8
            ledger["meals"] += 1
            ledger["due"] += 10
            ledger["repaid"] += paid
            ledger["loss"] += 10 - paid
    cash = sum(ledger[k] for k in ("bank", "employer", "warehouse", "courier"))
    require(cash + sum(s["cash"] for s in shops) + sum(h["cash"]-h["wallet"] for h in households)
            == 144 and ledger["stock"] + ledger["meals"] + sum(s["leftover"] for s in shops) == 6
            and ledger["due"] == ledger["repaid"] + ledger["loss"], "unbalanced delivery")
    return dict(**actions, wage=wage, trip=trip, delay=delay, reserve=reserve, status=status,
                seller=seller, buyer=buyer, family=family, price=price, pay=pay, dispatch=dispatch,
                arrival=arrival, minutes=minutes, delivered=int(sent), extra=extra, shops=shops,
                households=households, ledger=ledger)


def fixed(base, wage=2, trip=6, delay=0, reserve=0, counter=False):
    """Mechanical benchmark. Pay for any affordable shipment, even if certain to miss."""
    _, buyer, _ = opportunity(base)
    actions = {}
    if buyer != "-":
        cash = next(s["cash"] for s in base["shops"] if s["name"] == buyer)
        actions = dict(ask="two", response="counter" if counter else "buy",
                       final="accept" if counter else "-",
                       job="take" if cash-reserve >= wage+(1 if counter else 2) else "-")
    return simulate(base, **actions, wage=wage, trip=trip, delay=delay, reserve=reserve)


def tests():
    from verify_transfer import tests as damage, verify
    from copy import deepcopy
    runs = 0
    for orders, priority, rule, reverse in product(product((2, 3, 4), repeat=2), "NS",
                                                 ("first", "even"), (False, True)):
        base = opening(orders, priority=priority, rule=rule, reverse=reverse)
        saved = deepcopy(base)
        verify(base, simulate(base))
        for wage, trip, delay, reserve, counter in product(WAGES, TRIPS, (0, 4), (0, 10, 11, 14), (False, True)):
            r = fixed(base, wage, trip, delay, reserve, counter)
            verify(base, r)
            runs += 1
        require(base == saved, "baseline mutated")
    base = opening([4, 4])
    for inputs in product(*[ACTIONS[s]+("error",) for s in STAGES]):
        actions = dict(zip(STAGES, inputs))
        reached, _, _ = negotiate(True, 14, 2, lambda stage, _: actions[stage])
        verify(base, simulate(base, **reached))
    require(fixed(base, counter=True)["arrival"] == 10 and fixed(base, counter=True)["extra"] == 1
            and fixed(base, delay=4)["arrival"] == 11 and fixed(base, delay=4)["extra"] == 0,
            "inclusive deadline failed")
    print(runs, "fixed replays checked,", damage(simulate), "damaged records rejected")


if __name__ == "__main__":
    tests()
