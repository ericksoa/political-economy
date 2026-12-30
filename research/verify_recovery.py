"""Reconcile the four standalone recovery batches. Python 3, standard library."""
import argparse
import csv
from pathlib import Path


HERE = Path(__file__).resolve().parent
CALLS = "batch,call,market,home,retry,menu,choice,fast,saver,wait,ms,input,output,failure"
OUTCOMES = ("batch,market,home,first_call,retry_call,first,retry,seller,cash,pantry,eaten,"
            "missed,held,fast_till,saver_till,fast_stock,saver_stock,balanced")
OPTIONS = ("fast", "saver", "wait")
DEADLINE = 20000
DELAY = 28552997 - 28550918
ARRIVAL = {"fast": DELAY + 3641, "saver": DELAY + 12744}
MEALS = (10923, 21846, 32768)


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(path, header):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.DictReader(stream, strict=True)
        require(reader.fieldnames == header.split(","), f"{path}: wrong columns")
        rows = list(reader)
    require(all(None not in row and None not in row.values() for row in rows), f"{path}: ragged row")
    return rows


def expect(row, tag, **fields):
    require(row is not None, f"{tag}: missing row")
    for field, value in fields.items():
        require(row[field] == str(value), f"{tag}: expected {field}={value}, got {row[field]!r}")


def check_answer(row, menu, tag):
    ms = int(row["ms"])
    usage = int(row["input"]), int(row["output"])
    require(ms >= 0 and (usage == (-1, -1) or all(0 <= n < 2**31 for n in usage)),
            f"{tag}: invalid elapsed time or token counts")
    choice = row["choice"]
    if choice == "error":
        require(row["failure"].strip() and all(row[k] == "" for k in OPTIONS),
                f"{tag}: missing failure or scores on failed call")
        return
    require(ms < DEADLINE and not row["failure"] and choice in menu, f"{tag}: invalid choice")
    scores = {k: float(row[k]) for k in OPTIONS if row[k] != ""}
    require(set(scores) == set(menu) and all(0 <= p <= 1 for p in scores.values()) and
            abs(sum(scores[k] for k in menu) - 1) <= 0.0002 and scores[choice] == max(scores.values()),
            f"{tag}: invalid scores or choice below maximum")


def replay(calls, outcomes):
    dispatch, results = iter(calls), iter(outcomes)
    first_choices = {}
    for batch in range(1, 5):
        cache = {}
        first_choices[batch] = {}
        for market in range(8):
            held = 6 if market & 2 else 0
            cash = (12 - held, 9)
            prices = {"fast": 9 if market < 4 else 6, "saver": 3}
            tag = f"batch {batch} market {market}"

            def ask(home, sold=None):
                # Only visible prices affect prompt identity. Priority and the
                # other household's refund status are absent from the prompt.
                offers = tuple((s, p) for s, p in prices.items() if s != sold and p <= cash[home])
                if not offers:
                    return "", ""
                key = home, cash[home], sold is not None, offers
                if key not in cache:
                    menu = [s for s, _ in offers] + ["wait"]
                    if batch in (2, 3):
                        menu.reverse()
                    number = len(cache) + 1
                    call = next(dispatch, None)
                    where = f"{tag} call {number}"
                    expect(call, where, batch=batch, call=number, market=market, home=home,
                           retry=int(sold is not None), menu="/".join(menu))
                    check_answer(call, menu, where)
                    cache[key] = number, call["choice"]
                    if sold is None:
                        first_choices[batch][key] = call["choice"]
                return cache[key]

            first = [ask(0), ask(1)]
            retry = [("", ""), ("", "")]
            picks = [choice for _, choice in first]
            if picks[0] == picks[1] and picks[0] in prices:
                loser = 1 - market % 2
                retry[loser] = ask(loser, picks[0])
                picks[loser] = retry[loser][1]

            tills = {s: price if s in picks else 0 for s, price in prices.items()}
            stocks = {s: 0 if s in picks else 3 for s in prices}
            credits = held + sum(tills.values())
            rations = 3 + sum(stocks.values())  # Original pack returned to its store.
            for h, pick in enumerate(picks):
                seller = pick if pick in prices else "none"
                left = cash[h] - prices.get(seller, 0)
                # A meal on the handoff frame still sees the previous pantry.
                eaten = sum(ARRIVAL[seller] < due for due in MEALS) if seller in prices else 0
                pantry = (3 if seller in prices else 0) - eaten
                expect(next(results, None), f"{tag} home {h}", batch=batch, market=market, home=h,
                       first_call=first[h][0], retry_call=retry[h][0], first=first[h][1], retry=retry[h][1],
                       seller=seller, cash=left, pantry=pantry, eaten=eaten, missed=3 - eaten, held=held,
                       fast_till=tills["fast"], saver_till=tills["saver"],
                       fast_stock=stocks["fast"], saver_stock=stocks["saver"], balanced=1)
                credits += left
                rations += pantry + eaten
            require(credits == 21 and rations == 9, f"{tag}: conservation failed")
    require(next(dispatch, None) is None and next(results, None) is None, "extra call or outcome")
    return first_choices


def comparisons(first, pairs):
    changed = compared = missing = 0
    for a, b in pairs:
        require(first[a].keys() == first[b].keys(), "unmatched initial prompts")
        for key, choice in first[a].items():
            other = first[b][key]
            if "error" in (choice, other):
                missing += 1
            else:
                compared += 1
                changed += choice != other
    return f"{changed}/{compared} changed, {missing} missing"


def test_denials(calls, outcomes):
    count = 0

    def reject(check, *args):
        nonlocal count
        try:
            check(*args)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"{check.__name__} accepted corruption {count + 1}")

    # Reject bad scores and late answers even if the final sale could balance.
    valid = dict(calls[0], choice="fast", fast="1", saver="0", wait="0", failure="", ms="1")
    check_answer(valid, OPTIONS, "test")
    for change in (dict(ms=str(DEADLINE)), dict(ms="-1"), dict(input="-2"), dict(failure="Timeout"),
                   dict(choice="error", failure="Timeout"), dict(choice="saver"), dict(fast="nan"),
                   dict(wait="0.1"), dict(saver=""), dict(fast="1.1", wait="-0.1")):
        reject(check_answer, dict(valid, **change), OPTIONS, "test")
    reject(check_answer, valid, ("saver", "wait"), "test")
    for change in (dict(menu="wait/saver/fast"), dict(home="1"), dict(retry="1"), dict(call="2")):
        reject(replay, [dict(calls[0], **change)] + calls[1:], outcomes)
    reject(replay, calls + calls[:1], outcomes)
    reject(replay, calls, outcomes[:-1])
    # A priority fork must share first answers. The priority winner cannot retry.
    reject(replay, calls, outcomes[:2] + [dict(outcomes[2], first_call="2")] + outcomes[3:])
    reject(replay, calls, [dict(outcomes[0], retry_call="1", retry="fast")] + outcomes[1:])
    for field in OUTCOMES.split(",")[5:]:
        bad = outcomes[0].copy()
        bad[field] = "1" if bad[field] == "0" else "0"
        reject(replay, calls, [bad] + outcomes[1:])
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject deliberately corrupted records")
    args = parser.parse_args()
    calls = read(HERE / "recovery-calls.csv", CALLS)
    outcomes = read(HERE / "recovery.csv", OUTCOMES)
    first = replay(calls, outcomes)
    failed = sum(c["choice"] == "error" for c in calls)
    late = sum(int(c["ms"]) >= DEADLINE for c in calls)
    uses = sum(1 + bool(r["retry_call"]) for r in outcomes)
    print(f"32 markets reconciled, {len(calls)} calls, {uses - len(calls)} reused, {failed} failed ({late} late)")
    print("Distinct first prompts, excluding failed pairs")
    print("Reversed order (1/2, 3/4)", comparisons(first, [(1, 2), (3, 4)]))
    print("Same order (1/4, 2/3)", comparisons(first, [(1, 4), (2, 3)]))
    if args.test:
        print(test_denials(calls, outcomes), "damaged records rejected")
    print("Checks exported choices and simulated balances only. No native purchases or human behavior inferred.")
