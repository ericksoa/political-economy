"""Follow a recorded shop pair from model instructions to both checkout ledgers."""
import argparse

from allocation import CHEAP, SIGNALS
from allocation_design import CREDIT, LABELS, MENUS, Trial, prompt, recorded
from allocation_results import ROUTES, RULES, day
from verify_learning import require


def inspect(route, scene, menu, mapping, priority, north, reverse, buyer, letters, prompts):
    panel = recorded("decision" if route == "decision" else "qwen")
    orders = []
    for name in "NS":
        t = Trial(route, scene, name, menu, mapping)
        d = panel[t]
        if prompts:
            print(prompt(t))
        print(f"{name}  {route} request {d.index}  {d.status}  {d.pick} -> {d.action}  {d.ms} ms")
        require(d.status == "ok", "incomplete order pair")
        orders.append(int(d.action))
    choices = CHEAP
    if buyer:
        buyers = panel if route == "decision" else recorded("decision")
        intentions = []
        for kind in "0123":
            t = Trial("decision", "buyer", kind, buyer, letters)
            d = buyers[t]
            if prompts:
                print(prompt(t))
            print(f"Type {kind} if stocked  Decision request {d.index}  {d.pick} -> {d.action}")
            require(d.status == "ok", "incomplete household panel")
            intentions.append(d.action)
        choices = tuple(intentions)
    else:
        print("Buyers use the low-fee rule when stocked.")
    for rule in RULES:
        record = day(tuple(orders), priority, rule, (north, 6-north), reverse, choices)
        print(f"\n{rule.upper()}  {priority} first  North {north} families  South {6-north} families")
        for s in record["shops"]:
            print("{name}  received {delivered}  paid {wholesale}  sold {sold}  left {leftover}  "
                  "profit {profit}  closing cash {cash}".format(**s))
        print("Home   Choice   Wallet  Loan  Price  Wage  Owed  Paid  Loss  Cash  Meal  Points")
        for h in record["households"]:
            print("{id:6} {action:7} {wallet:7} {advance:5} {spent:6} {wage:5} {due:5} {repaid:5} "
                  "{loss:5} {cash:5} {meal:5} {points:7}".format(**h))
        print("  ".join(f"{k} {v}" for k, v in record["ledger"].items()))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--route", choices=ROUTES, default="decision")
    parser.add_argument("--scene", choices=SIGNALS, default="busy")
    parser.add_argument("--menu", choices=MENUS, default="324", help="order of visible quantities")
    parser.add_argument("--mapping", choices=LABELS, default="abc", help="letters for 2, 3, 4")
    parser.add_argument("--priority", choices=("N", "S"), default="N")
    parser.add_argument("--north", type=int, choices=(2, 3, 4), default=3, help="North's share of six families")
    parser.add_argument("--reverse", action="store_true", help="reverse both customer queues")
    parser.add_argument("--buyer", choices=CREDIT, help="Decision panel in low/high/wait menu order")
    parser.add_argument("--letters", choices=LABELS, default="abc", help="letters for low, high and wait")
    parser.add_argument("--prompts", action="store_true")
    inspect(**vars(parser.parse_args()))
