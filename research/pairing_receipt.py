"""Read each paid opinion, then follow the single resulting transfer for each method."""
import argparse
from decimal import Decimal

from pairing_design import (ACTIONS, Call, DISPLAYS, METHODS, PAIRS, Trial, names,
                            outcome, physical, prompt, recorded, simulate, terms)


def show(panel, case, pair, menu, mapping, display, prompts):
    price, wage, trip, retail, deadline, till = terms(case)
    print(f"Case {case} | quote {price} | wage {wage} | ride {trip} | retail {retail} | deadline {deadline}")
    reference = simulate(*terms(case), "pass")
    print("Receiver starts at", till, "  Cash change if buying", reference["direct"],
          "countering", reference["counter"], "or passing 0")
    winners = [a for a in ACTIONS if simulate(*terms(case),a)["optimal"]]
    print("Cash-maximizing actions", ", ".join(winners))
    for src, dst in (pair, pair[::-1]):
        print(f"\nSupplier {src}, receiving shop {dst}. Scores in order buy, counter, pass.")
        for mode in METHODS:
            t = Trial(case, src, dst, menu, mapping, display, mode)
            rows = panel[t]
            r = outcome(t, rows)
            print(mode)
            vectors = []
            for row in rows:
                call = Call(t,int(row["part"]))
                if prompts:
                    print(prompt(call))
                action, vector, ms = physical(row)
                print("  Request", row["index"], *names(call), ms, "ms", action,
                      "/".join(vector) if vector else row["status"])
                if vector:
                    vectors.append(tuple(map(Decimal,vector)))
            if mode == "pair" and len(vectors) == 2:
                print("  Mean (rounded)", "/".join(f"{sum(v)/2:.6f}" for v in zip(*vectors)))
            if r["action"] == "error":
                print("  No decision, no receipt. Charged", r["ms"], "ms")
                continue
            print("  Commit {action} once, {ms} ms. Meals {sold}, till {receiver_cash}, "
                  "profit {profit}, forgone {regret}.".format(**r))


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--case", type=int, choices=range(1,25), default=1, metavar="1..24")
    p.add_argument("--pair", choices=[a for a,b in PAIRS], default=PAIRS[0][0])
    p.add_argument("--menu", choices=("012","210"), default="012")
    p.add_argument("--mapping", choices=("abc","cba"), default="abc")
    p.add_argument("--display", choices=DISPLAYS, default="arrival")
    p.add_argument("--prompts", action="store_true")
    args = p.parse_args()
    show(recorded(), args.case, next(pair for pair in PAIRS if pair[0] == args.pair),
         args.menu,args.mapping,args.display,args.prompts)
