"""Verify cash-only controls. Prices, stocks and menus are scripted; answers are scored live."""
import argparse
from collections import namedtuple
from math import ceil
from statistics import median

from price_probes import Decision, mirror
from verify_learning import expect, read, require
from verify_quality import distribution


HEADER = "profile,day,wallet,missed,style,test,n_offer,s_offer,swap,rotation,menu,pick,scores,ms,input,output"
Case = namedtuple("Case", "profile day wallet missed eligible")
STYLES = ("price", "balance")


def profiles():
    return [Case(j, [2, 5, 8][j//4 % 3], [8, 9, 13, 21][j % 4], j//12, True) for j in range(24)]


def load():
    return read("price-cash.csv", HEADER), profiles()


def schedule(j):
    for i in range(48):
        z = (19*j + (37 if j%2 == 0 else -37)*i) % 48
        yield STYLES[z//24], z%24


def verify(rows, cases):
    require(cases == profiles() and len(rows) == 48*len(cases), "missing cash control")
    fields, stream, panel = set(HEADER.split(",")), iter(rows), {}
    for c in cases:
        for style, slot in schedule(c.profile):
            r = next(stream)
            tag = f"cash row {len(panel)+2}"
            require(isinstance(r, dict) and r.keys() == fields and all(isinstance(v, str) for v in r.values()),
                    f"{tag}: malformed control")
            prices = [(6, 8), (8, 6), (6, 6)][slot%12//4]
            swap, rotation = slot//2 % 2, slot % 2
            raw = ("south", "north") if swap else ("north", "south")
            decode = dict(zip(raw, ("north", "south")))
            if slot < 12:
                decode["wait"] = "wait"
            labels = tuple(decode)
            menu = labels[rotation:] + labels[:rotation]
            expect(r, tag, profile=c.profile, day=c.day, wallet=c.wallet, missed=c.missed, style=style,
                   test="pair" if slot < 12 else "buy", n_offer=prices[0], s_offer=prices[1],
                   swap=swap, rotation=rotation, menu="/".join(menu))
            scores = distribution(r, menu, labels, tag)
            panel[c, style, slot] = Decision(decode[r["pick"]], {decode[k]: v for k,v in scores.items()},
                                            r["pick"], int(r["ms"]), int(r["input"]), int(r["output"]))
    require(len(panel) == len(rows), "incomplete or duplicate cash result")
    return panel


def summary(cases, panel, style, test):
    # Price probes index their paired menus after six observations of real shelves.
    return mirror(cases, {(c,s,k+6): v for (c,s,k), v in panel.items()}, style, test)


def test_controls(rows, cases):
    def reject(bad):
        try:
            verify(bad, cases)
        except ValueError:
            return
        raise AssertionError("damaged cash record accepted")

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    for name in rows[0]:
        reject([dict(rows[0], **{name:"-2"})] + rows[1:])
    # A known price-following rule must survive every physical permutation.
    artificial = {}
    for c in cases:
        for style, k in schedule(c.profile):
            shop = "south" if 4 <= k%12 < 8 else "north"
            label = ("north" if shop == "south" else "south") if k//2%2 else shop
            artificial[c,style,k] = Decision(shop, {}, label, 0, 0, 0)
    for test in ("buy", "pair"):
        card = summary(cases, artificial, "price", test)
        require(card["perfect"] == 24 and card["cheap"] == 192 and card["tie_north"] == 96 and
                card["tie_label_north"] == card["tie_label_south"] == 48, "permutation mismatch")
    print(len(rows[0])+3, "damaged cash sets rejected and both price-following controls passed")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true")
    args = parser.parse_args()
    rows, cases = load()
    panel = verify(rows, cases)
    ms = sorted(x.ms for x in panel.values())
    print(len(ms), "calls, median/p95 ms", median(ms), ms[ceil(.95*len(ms))-1])
    for field in ("input", "output"):
        counts = [getattr(x, field) for x in panel.values()]
        print(field, sum(counts) if min(counts) >= 0 else "unknown")
    for style in STYLES:
        for test in ("buy", "pair"):
            print(style, test, dict(summary(cases, panel, style, test)))
    if args.test:
        test_controls(rows, cases)


if __name__ == "__main__":
    main()
