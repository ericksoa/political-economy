"""Compare one recorded deal with the signs exchanged, hidden or left as printed."""
import argparse
from identity_design import DISPLAYS, PAIRS, ROLES, Trial, prompt, recorded


def receipt(panel, t, verbose):
    row = panel[t]
    print(f"\n{t.seller} to {t.receiver}   request {row['index']}   {row['ms']} ms")
    if verbose:
        print(prompt(t))
    if row["status"] != "ok":
        print(row["status"], "no settlement")
        return
    print("{pick} -> {action}   arrival {arrival}   meals sold {sold}   receiver profit {profit}".format(**row))
    print("Cash at close   supplier {supplier_cash}   receiver {receiver_cash}   "
          "courier {courier_paid}   customer {customer_cash}".format(**row))
    print("Profit by action   buy {direct}   counter {counter}   pass 0".format(**row))
    best = "buy or pass" if row["tie"] == "1" else row["recommend"]
    print("Cash-maximizing choice", best, "  credits forgone", row["regret"])


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--pair", choices=[a for a,b in PAIRS], default=PAIRS[1][0])
    p.add_argument("--price", type=int, choices=range(1,5), default=2)
    p.add_argument("--wage", type=int, choices=range(1,5), default=2)
    p.add_argument("--trip", type=int, choices=(8,9,10), default=8)
    p.add_argument("--menu", choices=("012","210"), default="012")
    p.add_argument("--mapping", choices=("abc","cba"), default="abc")
    p.add_argument("--display", choices=DISPLAYS, default="arrival")
    p.add_argument("--prompts", action="store_true")
    args = p.parse_args()
    records = recorded()
    pair = next(pair for pair in PAIRS if pair[0] == args.pair)
    for names in (pair, pair[::-1], ROLES):
        receipt(records, Trial(args.price,args.wage,args.trip,*names,args.menu,args.mapping,args.display),
                args.prompts)
