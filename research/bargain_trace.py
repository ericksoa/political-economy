"""Post-study attribution and one complete negotiation, with no new model calls."""
import argparse
from collections import Counter

from pairing_negotiation import FIELDS, MODES, PAIRS, STAGES, Trial, process, read, require, terms


def attribution(books):
    matched = Counter()
    for mode in MODES:
        shifts = Counter()
        for t, a in books.items():
            if t.mode != mode or (t.seller,t.receiver) not in PAIRS:
                continue
            b = books[t._replace(seller=t.receiver, receiver=t.seller)]
            if "error" in (a["status"], b["status"]):
                shifts["incomplete"] += 1
            elif a["sold"] != b["sold"]:
                first = next(s for s in STAGES if a[s] != b[s])
                shifts[first] += 1
            else:
                shifts["unchanged"] += 1
        require(sum(shifts.values()) == 144, "missing exchanges")
        print(mode, "first differing choice when sale changes", dict(shifts))
    profit = meals = 0
    for t, a in books.items():
        if t.mode == "single":
            b = books[t._replace(mode="roles")]
            matched[a["status"], a["profit"], b["status"], b["profit"]] += 1
            meals += b["sold"] - a["sold"]
            profit += b["profit"] - a["profit"]
    require(sum(matched.values()) == 288, "missing markets")
    for path, n in sorted(matched.items()):
        print(n, "markets", path[0], path[1], "to", path[2], path[3])
    print("Net profit change", profit, "meal change", meals)


def example(books, case, names, menu, mapping):
    p, w, trip, retail, deadline, till = terms(case)
    print(f"Case {case}  price {p}  courier {w}  ride {trip}  close {deadline}  retail {retail}  till {till}")
    for pair in (names,names[::-1]):
        for mode in MODES:
            row = books[Trial(case, *pair, menu, mapping, mode)]
            print("{seller} -> {receiver}  {mode}  calls {calls}  {ask} {response} {final} {job}  "
                  "{status}  meal {sold}  supplier received {supplier_paid}  rider received {courier_paid}  "
                  "shop profit {profit}".format(**row))


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--case", type=int, choices=range(1,13), default=12)
    p.add_argument("--pair", choices=[a for a,b in PAIRS], default="Dove")
    p.add_argument("--menu", choices=("012","210"), default="012")
    p.add_argument("--mapping", choices=("abc","cba"), default="abc")
    args = p.parse_args()
    _, books = process(read("bargain-calls.csv",FIELDS))
    attribution(books)
    example(books, args.case, next(pair for pair in PAIRS if pair[0] == args.pair), args.menu, args.mapping)
