"""Replay any recorded offer or watch a seller's information change day by day."""
import argparse

import trust_design as risk
import trust_history as learning


def line(row):
    if row["status"] != "ok":
        return f"#{row['index']} {row['status']}  no settlement"
    return (f"#{row['index']:>4} {row['action']:>4}  expected {int(row['ev'])/100:.2f}"
            f"  paid {row['supplier_paid']}  luck {int(row['luck'])/100:+.2f}"
            f"  forgone {int(row['regret'])/100:.2f}  meals {row['sold']}")


def offer(args):
    panel = risk.recorded()
    pair = next(n for n in risk.NAMES if n[0] == args.seller)
    print(f"{pair[0]} supplies {pair[1]}  |  {args.trip} minute trip  |  {args.prob}% confirmation")
    for d in risk.DISPLAYS:
        t = risk.Trial(*pair,args.prob,args.trip,d,args.menu,args.mapping)
        if args.prompts:
            print(risk.prompt(t))
        print(f"{d:>12}  {line(panel[t])}")
    print("Afterward: matched draw",risk.draw_for(t),"/ 100. This number was withheld.")


def receipts(args):
    panel = learning.recorded()
    group = [(t,r) for t,r in panel.items() if t.block==args.block and t.arm==args.arm]
    for name in sorted({t.receiver for t,_ in group}):
        print(f"\nWorld {args.block}, buyer {name}  |  {args.arm}  |  expected values are evaluator data")
        for t,r in group:
            if t.receiver != name or (args.day and t.day != args.day):
                continue
            past = r["history"].strip("-")
            if args.prompts:
                print(learning.prompt(t,past))
            info = f"{past.count('P')} paid, {past.count('F')} failed" if t.arm=="tally" else past or "none"
            print(f"Day {t.day:2}  past: {info:<23}  {line(r)}")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--seller", choices=[k for k,_ in risk.NAMES], default="Fjord")
    p.add_argument("--trip", type=int, choices=(8,9), default=8)
    p.add_argument("--prob", type=int, choices=risk.PROBS, default=61)
    p.add_argument("--menu", choices=("01","10"), default="01")
    p.add_argument("--mapping", choices=("ab","ba"), default="ab")
    p.add_argument("--block", type=int, choices=range(1,17))
    p.add_argument("--arm", choices=learning.ARMS, default="public")
    p.add_argument("--day", type=int, choices=range(1,21))
    p.add_argument("--prompts", action="store_true")
    args = p.parse_args()
    if args.block:
        receipts(args)
    else:
        offer(args)
