"""Reconstruct the standalone two-shop pilot from declared choices. Python 3, standard library."""
import argparse
import csv
from pathlib import Path


HERE = Path(__file__).resolve().parent
CHOICES = "batch,arm,day,stage,actor,menu,pick,call,ms,input,output"
PROBES = "batch,rival,wanted,pick,four,six,eight,ms,input,output"
FIELDS = "price forecast order in open stock sold wanted cash revenue".split()
DAYS = ",".join(["batch", "arm", "day", "cap", "warehouse", "wholesale"] +
                [s + "_" + f for s in "ns" for f in FIELDS] + ["h0", "h1", "h2", "h3"])
SHOPS = ("north", "south")
PRICES = {"four": 4, "six": 6, "eight": 8}
FORECASTS = {"one": 1, "two": 2, "three": 3}
ORDERS = {"none": 0, "regular": 2, "large": 4}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(name, header):
    with (HERE / name).open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.DictReader(stream, strict=True)
        require(reader.fieldnames == header.split(","), f"{name}: wrong columns")
        rows = list(reader)
    require(all(None not in row and None not in row.values() for row in rows), f"{name}: ragged row")
    return rows


def expect(row, tag, **fields):
    require(row is not None, f"{tag}: missing row")
    for field, value in fields.items():
        require(row[field] == str(value), f"{tag}: expected {field}={value}, got {row[field]!r}")


def check_call(row, tag, options):
    usage = int(row["input"]), int(row["output"])
    require(row["pick"] in options and 0 <= int(row["ms"]) < 20000 and
            (usage == (-1, -1) or all(0 <= n < 2**31 for n in usage)),
            f"{tag}: invalid pick, time or token counts")


def check_probes(probes):
    # Synthetic quotes never enter the market cache or settle a sale.
    rows = iter(probes)
    for batch in range(1, 5):
        for rival, wanted in ((4, 2), (8, 2), (6, 2), (6, 4)):
            tag = f"price probe batch {batch} rival {rival} wanted {wanted}"
            row = next(rows, None)
            expect(row, tag, batch=batch, rival=rival, wanted=wanted)
            check_call(row, tag, PRICES)
            scores = {label: float(row[label]) for label in PRICES}
            require(all(0 <= p <= 1 for p in scores.values()) and abs(sum(scores.values()) - 1) <= 0.0002
                    and scores[row["pick"]] == max(scores.values()), f"{tag}: invalid scores or pick")
    require(next(rows, None) is None, "extra price probe")


def simulate(arm, ask):
    warehouse, consumed = 28, 0
    stock, till, order = [2, 2], [12, 12], [0, 0]
    wallet, missed = [32, 40, 48, 56], [0] * 4
    history = [(), ()]
    for day in range(1, 9):
        cap = 0 if day == 1 else 1 if arm == "shock" and day in (4, 5) else 4
        opening, arrived = stock.copy(), [0, 0]
        # Allocate a fresh delivery queue each day. Unfilled requests expire.
        priority = ((day - 2) % 2, (day - 1) % 2)
        queue = [s for i in range(max(order)) for s in priority if order[s] > i]
        for s in queue[:min(cap, warehouse)]:
            warehouse -= 1
            till[s] -= 3
            stock[s] += 1
            arrived[s] += 1

        # Prompt identity includes only what the actor sees. Neither the cap
        # nor an unaffordable or empty shelf appears in a household's offers.
        price = tuple(PRICES[ask(day, "price", s, PRICES, stock[s], till[s], arrived[s], history[s])]
                      for s in range(2))

        def shop(h, stage):
            offers = {name: (price[s], stock[s]) for s, name in enumerate(SHOPS)
                      if stock[s] and wallet[h] >= price[s]}
            if not offers:
                return "budget" if any(stock) else "empty"
            return ask(day, stage, h, list(offers) + ["wait"], wallet[h], missed[h], tuple(offers.values()))

        # First requests all see the same shelves. Clear all winners before any retry.
        first = [shop(h, "shop") for h in range(4)]
        retry, seller, spent = ["-"] * 4, ["none"] * 4, [0] * 4
        pending = [(day - 1 + i) % 4 for i in range(4)]
        for requests in (first, retry):
            losers = []
            for h in pending:
                if requests is retry:
                    retry[h] = shop(h, "retry")
                if requests[h] not in SHOPS:
                    continue
                s = SHOPS.index(requests[h])
                if not stock[s]:
                    losers.append(h)
                    continue
                stock[s] -= 1
                consumed += 1
                seller[h], spent[h] = SHOPS[s], price[s]
                wallet[h] -= price[s]
                till[s] += price[s]
            pending = losers

        wholesale = (28 - warehouse) * 3
        result = dict(day=day, cap=cap, warehouse=warehouse, wholesale=wholesale)
        for h in range(4):
            ate = int(spent[h] > 0)
            missed[h] += 1 - ate
            result[f"h{h}"] = f"{first[h]}/{retry[h]}/{seller[h]}/{spent[h]}/{ate}/{wallet[h]}"
        order = [0, 0]
        for s, name in enumerate(SHOPS):
            wanted, sold = first.count(name), seller.count(name)
            forecast = 0
            if day < 8:
                trading = price, wanted, sold, stock[s], till[s], arrived[s]
                forecast = FORECASTS[ask(day, "forecast", s, FORECASTS, trading)]
                limit = min(4, 6 - stock[s], till[s] // 3)
                if limit:
                    options = list(ORDERS)[:2 if limit <= 2 else 3]
                    pick = ask(day, "order", s, options, trading, forecast)
                    order[s] = min(ORDERS[pick], limit)
                history[s] = price, wanted, sold, forecast, order[s]
            values = (price[s], forecast, order[s], arrived[s], opening[s], stock[s], sold,
                      wanted, till[s], price[s] * sold)
            result.update((name[0] + "_" + k, v) for k, v in zip(FIELDS, values))
        require(warehouse + sum(stock) + consumed == 32 and wholesale + sum(till) + sum(wallet) == 200,
                f"{arm} day {day}: conservation failed")
        yield result


def replay(choices, days):
    dispatch, outcomes = iter(choices), iter(days)
    calls = []
    for batch, rotation in enumerate((0, 1, 2, 0), 1):
        cache, baseline = {}, {}
        for arm in ("base", "shock"):
            tag = f"batch {batch} {arm}"

            def ask(day, stage, actor, labels, *visible):
                options = list(labels)
                i = rotation % len(options)
                menu = "/".join(options[i:] + options[:i])
                where = f"{tag} day {day} {stage} {actor}"
                row = next(dispatch, None)
                expect(row, where, batch=batch, arm=arm, day=day, stage=stage, actor=actor, menu=menu)
                key = day, stage, actor, menu, visible
                if key not in cache:
                    expect(row, where, call=len(cache) + 1)
                    check_call(row, where, options)
                    cache[key] = {field: row[field] for field in ("call", "pick", "ms", "input", "output")}
                    calls.append(row)
                else:
                    expect(row, where, **cache[key])
                return row["pick"]

            for result in simulate(arm, ask):
                day = result["day"]
                expect(next(outcomes, None), f"{tag} day {day}", batch=batch, arm=arm, **result)
                if day <= 3:
                    require(baseline.setdefault(day, result) == result, f"{tag} day {day}: branches diverged")
    require(next(dispatch, None) is None and next(outcomes, None) is None, "extra choice or day")
    return calls


def test_denials(choices, days, probes):
    count = 0

    def reject(c=choices, d=days, p=None):
        nonlocal count
        try:
            if p is None:
                replay(c, d)
            else:
                check_probes(p)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted corruption {count + 1}")

    reject(choices[:-1])
    reject(choices + choices[:1])
    reject(d=days[:-1])
    reject(d=days + days[:1])
    for field in CHOICES.split(","):
        reject([dict(choices[0], **{field: "-2"})] + choices[1:])
    reject([dict(choices[0], ms="20000")] + choices[1:])
    # A common prompt must retain its original answer, call ID, cost and timing.
    j = next(i for i, row in enumerate(choices) if row["arm"] == "shock")
    for field in ("call", "pick", "ms", "input", "output"):
        value = "six" if field == "pick" else "1"
        other = "four" if field == "pick" else "2"
        bad = dict(choices[j], **{field: other if choices[j][field] == value else value})
        reject(choices[:j] + [bad] + choices[j + 1:])
    for field in DAYS.split(","):
        reject(d=days[:11] + [dict(days[11], **{field: "0" if days[11][field] != "0" else "1"})] + days[12:])
    reject(p=probes[:-1])
    reject(p=probes + probes[:1])
    for change in (dict(batch="2"), dict(rival="8"), dict(wanted="4"), dict(pick="wait"),
                   dict(ms="20000"), dict(input="-2"), dict(four="nan"), dict(six=""),
                   dict(four="1.1", six="-0.1", eight="0"), dict(four="0", six="0", eight="0"),
                   dict(four="1", six="0", eight="0", pick="six")):
        reject(p=[dict(probes[0], **change)] + probes[1:])
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject deliberately corrupted records")
    args = parser.parse_args()
    choices = read("firm-choices.csv", CHOICES)
    days = read("firm-days.csv", DAYS)
    probes = read("firm-probes.csv", PROBES)
    calls = replay(choices, days)
    check_probes(probes)
    print(f"{len(days)} days reconciled, {len(calls)} calls, {len(choices)-len(calls)} reused")
    print(f"{len(probes)} separate synthetic price probes checked")
    if args.test:
        print(test_denials(choices, days, probes), "damaged records rejected")
