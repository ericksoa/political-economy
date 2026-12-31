"""Separate a lack of food from a lack of loan funds on each verified banking path."""
import argparse
from collections import Counter

import credit_access
from verify_banking import FLOOR, PATHS, load, require


SETTINGS = ("A", "B", "C", "Queue", "Labels", "Repeat A")
PERIODS = {2: "T2 days 2-8", 3: "T3 days 1-8", 4: "T4 days 1-8"}


def classify(home, credit, stock, barred):
    """One observed outcome per home-day. No purchase intent inferred from an empty shelf."""
    first, retry, seller, _, ate, _, _, reply, draw, debt = home
    if credit is not None:
        require(stock == credit["north"] + credit["south"] > 0 and credit["reply"] == reply
                and credit["borrowed"] == int(draw), "loan window or inventory mismatch")
        if not credit["offered"]:
            return "short"
        return "draw" if int(draw) else "declined"
    require(reply == "-" and draw == "0", "missing household credit turn")
    if ate == "1":
        require(seller in credit_access.SHOPS, "meal without a seller")
        return "cash"
    if "wait" in (first, retry):
        return "wait"
    if "empty" in (first, retry):
        return "empty"
    require("budget" in (first, retry), "unclassified checkout")
    # If a home also had debt, count the empty shelf first. Restricted
    # borrowers with food still available belong in a separate category.
    if not stock:
        return "depleted"
    require(barred or int(debt), "unexplained missing loan offer")
    return "barred"


def observations(data):
    """Use the original loan replay for exact balances, debts and eligibility."""
    def key(r):
        return int(r["run"]), r["path"], int(r["term"])

    credit = {(key(r), r["day"], r["home"]): r for r in credit_access.opportunities(data)}
    barred = {(key(r), int(r["home"])) for r in data["workers"] if int(r["loss"])}
    events = []
    for row in data["days"]:
        run, path, term = key(row)
        day = int(row["day"])
        if term not in PERIODS or (term == 2 and day == 1):
            continue
        receipts = [row[f"h{i}"].split("/") for i in range(4)]
        # At the start of lending the shelf still contains the units that
        # will be sold on credit. All earlier cash sales have already settled.
        stock = int(row["n_stock"]) + int(row["s_stock"]) + sum(int(h[8]) > 0 for h in receipts)
        for position in range(4):
            home = (day - 1 + (2 if run == 4 else 0) + position) % 4
            turn = credit.get((key(row), day, home))
            result = classify(receipts[home], turn, stock, (key(row), home) in barred)
            require((result in ("cash", "draw")) == bool(int(receipts[home][4])), "meal total changed")
            events.append(dict(run=run, path=path, term=term, day=day, home=home, result=result,
                               turn=turn, restored=bool(turn and turn["restored"])))
            stock -= result == "draw"
    return events


def summary(events):
    """Counts are turns, with additional overlap counts by setting, day and home."""
    counts = Counter(e["result"] for e in events)
    counts["offered"] = counts["draw"] + counts["declined"]
    counts["eligible"] = counts["offered"] + counts["short"]
    counts["meals"] = counts["cash"] + counts["draw"]
    counts["missed"] = len(events) - counts["meals"]
    restored = [e for e in events if e["restored"]]
    counts["restored"] = len(restored)
    counts["days"] = len({(e["run"], e["path"], e["term"], e["day"]) for e in restored})
    counts["homes"] = len({(e["run"], e["path"], e["home"]) for e in restored})
    require(counts["missed"] == sum(counts[k] for k in ("empty", "depleted", "barred", "wait", "declined", "short"))
            and counts["restored"] <= counts["short"], "overlapping missed-meal categories")
    return counts


def report(data, events, detail=False):
    fields = ("eligible", "offered", "draw", "short", "restored", "days", "homes",
              "empty", "depleted", "barred", "wait", "declined", "meals", "missed")
    print("Five distinct settings. Credit turns meet every eligibility rule except possibly bank cash.")
    print("Short means insufficient bank funds. Restored adds back only the outstanding bridge at that turn.")
    print("Days and homes count distinct restored setting-days and setting-home pairs within a path.")
    print("Empty means no stock at checkout or retry. Depleted means none left at the credit turn.")
    print("Barred means debt or prior default with stock available. Empty shelves take precedence.")
    print("Wait is voluntary at checkout. Declined means an actual household loan offer was refused.")
    print("Period       Path  ", *fields)
    for term, label in PERIODS.items():
        for path in PATHS:
            selected = [e for e in events if e["term"] == term and e["path"] == path]
            pooled = summary([e for e in selected if e["run"] <= 5])
            print(f"{label:12} {path:6}", *(pooled[k] for k in fields))
            if detail:
                for run, setting in enumerate(SETTINGS, 1):
                    group = [e for e in selected if e["run"] == run]
                    counts = summary(group)
                    print(f"  {setting:10} {path:6}", *(counts[k] for k in fields))
                    for e in group:
                        if e["result"] != "short":
                            continue
                        r = e["turn"]
                        print("    day", r["day"], "home", r["home"] + 1, "position", r["position"],
                              "stock N/S", r["north"], r["south"], "bank", r["bank"],
                              "principal", r["principal"], "restored", r["restored"])
    print("Reserve decisions at origination and the corresponding unrestricted paths")
    bridges = {(int(b["run"]), b["path"]): b for b in data["bridges"] if b["term"] == "2"}
    for run, setting in enumerate(SETTINGS[:5], 1):
        for path, other in zip(FLOOR, ("early", "late")):
            b, peer = bridges[run, path], bridges[run, other]
            if b["decision"] != "reserve":
                continue
            def draws(p):
                return sum(e["result"] == "draw" for e in events if e["run"] == run
                           and e["term"] == 2 and e["path"] == p)
            print(setting, path, "bank", b["bank"], "gap", b["overdue"], "reserve blocked the offer vs",
                  other, peer["decision"], "household draws days 2-8", draws(path), "vs", draws(other))
    print("Restored turns can overlap. They do not establish lost loans, lost meals or a new market outcome.")


def test_rules():
    credit_access.test_rules()
    # One remaining ration with two otherwise eligible shoppers, one
    # voluntary wait and one household whose previous debt bars borrowing.
    missed = "budget/-/none/0/0/0/0/-/0/0"
    turn = dict(north=1, south=0, reply="-", offered=False, borrowed=0)
    require(classify(missed.split("/"), turn, 1, False) == "short"
            and classify(missed.split("/"), None, 0, False) == "depleted"
            and classify(missed.split("/"), None, 1, True) == "barred"
            and classify(("empty" + missed[6:]).split("/"), None, 0, False) == "empty"
            and classify(("wait" + missed[6:]).split("/"), None, 1, False) == "wait",
            "wrong shortage, shelf or eligibility category")
    declined = "budget/-/none/0/0/0/0/wait/0/0".split("/")
    require(classify(declined, dict(turn, offered=True, reply="wait"), 1, False) == "declined",
            "refusal classified as an unavailable loan")
    events = [dict(run=1, path="early", term=2, day=3, home=i, result=kind, restored=kind == "short")
              for i, kind in enumerate(("short", "short", "wait", "barred"))]
    counts = summary(events)
    require(counts["missed"] == 4 and counts["restored"] == 2 and counts["homes"] == 2
            and counts["days"] == 1, "restored opportunities silently combined")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also check scripted access and overlap cases")
    parser.add_argument("--detail", action="store_true", help="show each setting and otherwise eligible shortage")
    args = parser.parse_args()
    if args.test:
        test_rules()
        print("Scripted household access checks passed")
    data, _ = load()
    report(data, observations(data), args.detail)
