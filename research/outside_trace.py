"""Inspect one supplier's menu and one matched set of voluntary negotiations offline."""
import argparse

import notice_design as notice
from outside_design import NAMES, Trial, prompt, recorded
from reoffer_design import Market, terms


def inspect_offer(args):
    pair = next(pair for pair in NAMES if pair[0] == args.seller)
    market = recorded()
    for word in ("plain","alternate","cash"):
        for end in (13,14,15):
            t = Trial(args.trip,args.backup,end,*pair,word,args.menu,args.mapping)
            r = market[t]
            if args.prompts:
                print(prompt(t))
            print("{index:>4}  {wording:10}  expires {expiry}  {action:6}  "
                  "refusal worth {alternative}  collected {supplier_paid}  "
                  "receiver gain {profit}  courier {courier_paid}  sold {sold}".format(**r))


def inspect_notice(args):
    pair = next(pair for p in notice.prior.PAIRS for pair in (p,p[::-1]) if pair[0] == args.seller)
    t = Market(args.case,*pair,args.menu,args.mapping,args.mask)
    group = notice.recorded()[1][t]
    print(t, "quote, wage, ride, retail, deadline, till", terms(t.case))
    for arm,calls in sorted(group.items(),key=lambda item:notice.ARMS.index(item[0])):
        print("Advance notice",arm)
        for stage, r in calls.items():
            if args.prompts:
                print(notice.prompt(t,arm,stage))
            print("  ",r["index"],stage,r["pick"],"->",r["action"],r["ms"],"ms")
        print(notice.settle(t,calls))


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    modes = p.add_subparsers(dest="mode",required=True)
    a = modes.add_parser("offer")
    a.add_argument("--trip",type=int,choices=(8,9),default=8)
    a.add_argument("--backup",type=int,choices=(1,3,5),default=5)
    a.add_argument("--seller",choices=[n for n,_ in NAMES],default="Fern")
    b = modes.add_parser("notice")
    b.add_argument("--case",type=int,choices=range(1,13),default=1)
    b.add_argument("--seller",choices=sum(notice.prior.PAIRS,()),default="Fern")
    b.add_argument("--mask",choices=notice.MASKS,default="buyer")
    for sub,menu,letters in ((a,("01","10"),("ab","ba")),(b,("012","210"),("abc","cba"))):
        sub.add_argument("--menu",choices=menu,default=menu[0])
        sub.add_argument("--mapping",choices=letters,default=letters[0])
        sub.add_argument("--prompts",action="store_true")
    args = p.parse_args()
    if args.mode == "offer":
        inspect_offer(args)
    else:
        inspect_notice(args)
