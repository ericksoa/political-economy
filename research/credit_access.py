"""Check each household loan opportunity against bank cash at that turn."""
import argparse
from collections import Counter

from verify_credit_market import PATHS, load, require


SHOPS = ("north", "south")
ADVANCE = 8


def loan_window(row, bank, owed, barred, principal):
    """Start after ordinary sales and retries, then follow actual loan decisions only."""
    run, term, day = (int(row[k]) for k in ("run", "term", "day"))
    tag = f"run {run} {row['path']} term {term} day {day}"
    homes = [row[f"h{i}"].split("/") for i in range(4)]
    # Remove all cash purchases, including retry sales, before considering
    # anyone for credit. Financed purchases reduce stock only at their turn.
    stock = [int(row[s + "_open"]) + int(row[s + "_in"]) for s in "ns"]
    for h in homes:
        if h[2] in SHOPS and h[8] == "0":
            stock[SHOPS.index(h[2])] -= 1
    require(min(stock) >= 0, f"{tag}: negative stock before lending")
    turns = []
    offset = day - 1 + (2 if run == 4 else 0)
    for i in range(4):
        home = (offset + i) % 4
        h = homes[home]
        reply, draw = h[7], int(h[8])
        bought = h[2] in SHOPS and draw == 0
        # All verified retail quotes are at most eight. A priced-out home
        # can buy any remaining unit with the advance, regardless of aid.
        eligible = ("budget" in h[:2] and not bought and not owed[home]
                    and not barred[home] and any(stock))
        offered = eligible and bank >= ADVANCE
        require(offered == (reply != "-") and draw == (ADVANCE if reply in SHOPS else 0),
                f"{tag} home {home}: offer or draw disagrees with the queue")
        if eligible:
            turns.append(dict(run=run, term=term, path=row["path"], day=day, home=home,
                              position=i + 1, north=stock[0], south=stock[1], bank=bank,
                              principal=principal, offered=offered, reply=reply, borrowed=draw,
                              restored=bank < ADVANCE <= bank + principal))
        if draw:
            shop = SHOPS.index(reply)
            require(reply == h[2] and stock[shop] > 0, f"{tag}: unbacked financed purchase")
            stock[shop] -= 1
            bank -= draw
        require(int(h[9]) == (9 if draw else owed[home]), f"{tag}: household liability changed")
    require(stock == [int(row[s + "_stock"]) for s in "ns"], f"{tag}: closing shelf mismatch")
    return turns, bank, tuple(int(h[9]) for h in homes)


def opportunities(data):
    """Use verified records. Include turns meeting every eligibility rule except bank funds."""
    def key(row):
        return row["run"], row["term"], row["path"]

    bridges = {key(r): r for r in data["bridges"]}
    workers = {(key(r), int(r["home"])): r for r in data["workers"]}
    banks, turns = {}, []
    for row in data["days"]:
        if row["term"] == "0":
            continue
        day = int(row["day"])
        branch = row["run"], row["path"]
        b = bridges[key(row)]
        if day == 1:
            homes = [workers[key(row), h] for h in range(4)]
            bank = 32 if row["term"] == "1" else banks[branch]
            bank += sum(int(w["repay"]) for w in homes)
            owed = (0,) * 4
            barred = tuple(int(w["loss"]) > 0 for w in homes)
        # The bridge is drawn after day-one household loans and settled
        # after day-eight household loans. Never add back a fee or write-off.
        principal = int(b["principal"]) if day > 1 else 0
        window, bank, owed = loan_window(row, bank, owed, barred, principal)
        if day == 1:
            require(bank == int(b["bank"]), "wrong bank cash at bridge decision")
            bank -= int(b["principal"])
        if day == 8:
            bank += int(b["repaid"])
            banks[branch] = bank
        require(bank == int(row["bank"]) and bank >= 0, f"{key(row)} day {day}: bank mismatch")
        # Check all copies of the common first term, count its decisions once.
        if row["term"] != "1" or row["path"] == PATHS[0]:
            turns.extend(window)
    return turns


def report(turns, detail=False):
    print("Terms 2-4. Eligible turns meet all rules except possibly bank funds.")
    print("Setting Path   Eligible Offered Draws Short Restored   Homes restored")
    for run, label in enumerate(("A", "B", "C", "Queue", "Labels", "Repeat A"), 1):
        for path in PATHS:
            rows = [r for r in turns if r["run"] == run and r["path"] == path and r["term"] > 1]
            short = [r for r in rows if not r["offered"]]
            restored = [r for r in short if r["restored"]]
            homes = sorted({r["home"] + 1 for r in restored})
            print(f"{label:8} {path:5} {len(rows):9} {len(rows)-len(short):7}"
                  f" {sum(bool(r['borrowed']) for r in rows):5} {len(short):5} {len(restored):8}   {homes}")
            if detail:
                for r in short:
                    print("  term", r["term"], "day", r["day"], "home", r["home"] + 1,
                          "position", r["position"], "stock N/S", r["north"], r["south"],
                          "bank", r["bank"], "principal", r["principal"], "restored", r["restored"])
    print("Turns with an outstanding bridge across A, B, C, Queue and Labels")
    for path in ("offer", "line"):
        rows = [r for r in turns if r["run"] <= 5 and r["path"] == path and r["principal"] > 0]
        outcomes = Counter("offered" if r["offered"] else "restored" if r["restored"] else "still short"
                           for r in rows)
        print(path, len(rows), "eligible turns", dict(outcomes),
              "accepted", sum(bool(r["borrowed"]) for r in rows))
    for path in PATHS:
        draws = sum(bool(r["borrowed"]) for r in turns if r["run"] <= 5 and r["path"] == path
                    and r["term"] == 2 and r["day"] > 1)
        print(path, "household draws, term 2 days 2-8", draws)
    print("Each add-back holds earlier choices fixed. Restored turns can overlap and do not imply draws or meals.")


def test_rules():
    """Queue boundary cases independent of whether a market actually runs short."""
    missed = "budget/-/none/0/0/0/0/-/0/0"
    draw = "budget/-/north/8/1/0/0/north/8/9"
    wait = "budget/-/none/0/0/0/0/wait/0/0"
    skipped = "wait/-/none/0/0/8/0/-/0/0"
    zero = (0,) * 4
    base = dict(run="1", term="2", path="line", day="2", n_open="2", n_in="0",
                n_stock="1", s_open="1", s_in="0", s_stock="0",
                h0="south/-/south/4/1/0/0/-/0/0", h1=draw,
                h2="south/budget/none/0/0/5/0/-/0/0", h3=missed)
    # Day two begins at home index 1. Its draw leaves seven for the
    # rationed buyer, and the last home is barred by a previous default.
    turns, bank, _ = loan_window(base, 15, zero, (0, 0, 0, 1), 1)
    require(bank == 7 and [(r["home"], r["bank"], r["restored"]) for r in turns] ==
            [(1, 15, False), (2, 7, True)], "wrong retry, queue, or threshold")
    turns, _, _ = loan_window(base, 14, zero, (0, 0, 0, 1), 1)
    require(not any(r["restored"] for r in turns), "added back the unpaid fee")
    # Offset two makes home index 3 first. A depleted shelf blocks the
    # others, even when a hypothetical add-back would fund another loan.
    queue = dict(base, run="4", n_open="1", n_stock="0", h1=missed, h3=draw)
    turns, _, _ = loan_window(queue, 8, zero, zero, 10)
    require([r["home"] for r in turns] == [3], "wrong priority or phantom inventory")
    refused = dict(base, h1=wait, h2=skipped, h3=missed[:-1]+"9", n_stock="2")
    turns, bank, _ = loan_window(refused, 8, (0, 0, 0, 9), zero, 3)
    require(len(turns) == 1 and turns[0]["reply"] == "wait" and bank == 8,
            "voluntary wait, loan refusal or previous liability mistaken for rationing")
    # Two buyers face the same shortage. Neither hypothetical loan is
    # settled, so the check never allocates the same unit twice.
    short = dict(base, h1=missed, h2=missed, h3=skipped, n_stock="2")
    turns, _, _ = loan_window(short, 7, zero, zero, 1)
    require(len(turns) == 2 and all(r["restored"] for r in turns), "overlapping turns discarded")

    # A draw of 25 takes the bank from 32 to 7 only AFTER the first loan
    # window. Day eight precedes either full collection or a total write-off.
    for repaid in (26, 0):
        data = dict(workers=[], bridges=[], days=[])
        for term in (1, 2, 3):
            key = dict(run="1", term=str(term), path="line")
            balance = 32 if term == 1 else 7 if term == 2 else 7 + repaid
            data["bridges"].append(dict(key, principal="25" if term == 2 else "0",
                                        bank=str(32 if term < 3 else balance),
                                        repaid=str(repaid if term == 2 else 0)))
            for h in range(4):
                data["workers"].append(dict(key, home=str(h), repay="0", loss="0"))
            for day in range(1, 9):
                funded = term == 1 or (term == 2 and day == 1) or (term == 3 and balance >= 8)
                end = balance + (repaid if term == 2 and day == 8 else 0)
                data["days"].append(dict(key, day=str(day), bank=str(end), n_open="1", n_in="0",
                                         n_stock="1", s_open="0", s_in="0", s_stock="0",
                                         h0=skipped, h1=wait if funded else missed, h2=skipped, h3=skipped))
        turns = opportunities(data)
        require([(r["term"], r["day"]) for r in turns if r["restored"]] ==
                [(2, d) for d in range(2, 9)], "incorrect bridge draw or recovery timing")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also check scripted queue and funding boundaries")
    parser.add_argument("--detail", action="store_true", help="show every otherwise eligible shortfall")
    args = parser.parse_args()
    if args.test:
        test_rules()
        print("Scripted household credit checks passed")
    records, _ = load()
    report(opportunities(records), args.detail)
