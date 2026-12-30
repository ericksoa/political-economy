"""Reconcile the food pilot from frames and C# receipts. Python 3, standard library."""
import argparse
import csv
from copy import deepcopy
from pathlib import Path


HERE = Path(__file__).resolve().parent
HEADER = "frame,event,home,order,kind,units,credits,loss,shortfall".split(",")
# A checkout, A visit, B checkout, B failure. The other two cases
# change only the assumed outcome at the fourth frame.
FRAMES = (28529238, 28550517, 28550918, 28552997)
DUE = (10923, 21846, 32768)


def require(ok, message):
    if not ok:
        raise ValueError(message)


def expected(frames, outcome):
    """Independently schedule the events from four observations, including ties."""
    first, visit, second, mark = frames
    require(0 <= first <= visit < second <= mark and visit - first <= DUE[-1] and
            mark - second <= DUE[-1] and second + DUE[-1] < 2**32, "bad observation times")
    require(outcome in ("failure", "visit", "unknown"), "unknown scenario")
    actions = []
    for i, start in enumerate((first, second)):
        actions.extend([(start, 2, i, "Reserve"), (start, 3, i, "Dispatch")])
        for offset in DUE:
            actions.append((start + offset, i, i, "Eat"))
    actions.append((visit, 4, 0, "Deliver"))
    if outcome == "failure":
        actions.extend([(mark, 4, 1, "Fail"), (mark, 5, 1, "Refund")])
    elif outcome == "visit":
        actions.append((mark, 4, 1, "Deliver"))
    return sorted(actions)


def replay(frames, outcome, rows):
    # Each house places exactly one order in this experiment.
    actions = expected(frames, outcome)
    require(len(rows) == len(actions), "missing or extra event")
    homes = [dict(cash=12, pantry=0, eaten=0, short=0, status="Waiting") for _ in range(2)]
    state = dict(stock=8, reserved=0, transit=0, escrow=0, till=0, homes=homes)
    snapshots = [deepcopy(state)]
    for row, (frame, _, i, kind) in zip(rows, actions):
        h = homes[i]
        order = "AB"[i]
        event = order + "." + kind.lower()
        units, credits, short = 3, 0, 0
        if kind == "Reserve":
            credits = 6
            state["stock"] -= units
            state["reserved"] += units
            h["cash"] -= credits
            state["escrow"] += credits
            h["status"] = "Reserved"
        elif kind == "Dispatch":
            state["reserved"] -= units
            state["transit"] += units
            h["status"] = "In transit"
        elif kind == "Deliver":
            credits = 6
            state["transit"] -= units
            h["pantry"] += units
            state["escrow"] -= credits
            state["till"] += credits
            h["status"] = "Delivered"
        elif kind == "Fail":
            state["transit"] -= units
            state["stock"] += units
            h["status"] = "Refund due"
        elif kind == "Refund":
            units, credits = 0, 6
            state["escrow"] -= credits
            h["cash"] += credits
            h["status"] = "Refunded"
        else:
            order = ""
            event = f"meal.{i}.{h['eaten'] + h['short'] + 1}"
            units = min(1, h["pantry"])
            short = 1 - units
            h["pantry"] -= units
            h["eaten"] += units
            h["short"] += short

        record = [frame, event, i, order, kind, units, credits, 0, short]
        require(row == list(map(str, record)), f"wrong receipt for {event} at {frame}")
        cash = [state["escrow"], state["till"]] + [home["cash"] for home in homes]
        food = [state[k] for k in ("stock", "reserved", "transit")]
        food.extend(home[k] for home in homes for k in ("pantry", "eaten"))
        require(min(food + cash) >= 0 and sum(cash) == 24 and sum(food) == 8,
                f"unbalanced at {event}")
        snapshots.append(deepcopy(state))
    return snapshots


def read(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.reader(stream))
    require(rows and rows[0] == HEADER, "unexpected columns")
    return rows[1:]


def test_corruption(frames, scenario, rows):
    """A balanced-looking journal can still pay the wrong party or reorder receipts."""
    count = 0

    def reject(bad):
        nonlocal count
        try:
            replay(frames, scenario, bad)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"invalid {scenario} journal accepted")

    for i, row in enumerate(rows):
        reject(rows[:i] + rows[i+1:])
        reject(rows[:i] + [row] + rows[i:])
        if i:
            reject(rows[:i-1] + [row, rows[i-1]] + rows[i+1:])
        for j, value in enumerate(row):
            altered = deepcopy(rows)
            altered[i][j] = str(int(value) + 1) if value.isdigit() else value + "!"
            reject(altered)
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="alter each journal and check rejection")
    args = parser.parse_args()
    with (HERE / "food-native.csv").open(encoding="utf-8", newline="") as stream:
        pair = list(csv.DictReader(stream))
    require([(r["arm"], r["outcome"], r["restricted"]) for r in pair] ==
            [("visit", "visited", "0"), ("deny", "failed", "1")], "unexpected trip outcomes")
    require(all(r["complete"] == "1" and r["gaps"] == "0" and r["item"] == "ConvenienceFood"
                and r["merchant"] == pair[0]["merchant"] for r in pair), "incomplete match")
    require(tuple(int(r[k]) for r in pair for k in ("paid", "mark")) == FRAMES, "wrong trip frames")
    tests = 0
    for scenario in ("failure", "visit", "unknown"):
        records = read(HERE / f"food-{scenario}.csv")
        final = replay(FRAMES, scenario, records)[-1]
        if args.test:
            tests += test_corruption(FRAMES, scenario, records)
        a, b = final["homes"]
        print(scenario, len(records), "events balanced, meals", a["eaten"], b["eaten"],
              "missed", a["short"], b["short"], "cash", a["cash"], b["cash"],
              "shop", final["till"], "held", final["escrow"])
    if args.test:
        print(tests, "damaged journals rejected")
    print("Fictional units and credits. This checks the ledger, not native handoff or settlement.")
