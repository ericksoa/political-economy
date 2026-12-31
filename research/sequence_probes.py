"""Check a joint menu against borrowing first and choosing a store only after acceptance."""
import argparse
from collections import Counter, namedtuple
from math import ceil
from statistics import median

from verify_learning import SHOPS, expect, read, require
from verify_quality import distribution


HEADER = ("profile,day,wallet,missed,earned,style,mode,slot,n_price,s_price,fee,swap,order,"
          "gate_order,stage,menu,pick,scores,ms,input,output")
STYLES = ("old", "now", "short")
MODES = ("joint", "split")
Case = namedtuple("Case", "profile day wallet missed earned")
Scenario = namedtuple("Scenario", "n_price s_price fee swap order gate_order")
Answer = namedtuple("Answer", "stage menu pick choice scores ms input output")
Decision = namedtuple("Decision", "choice category price premium calls ms input output first second")


def profiles():
    return [Case(j, (3, 6, 7)[j//4 % 3], (0, 1, 3, 5)[j % 4], 2*(j//12), 16) for j in range(24)]


def load():
    return read("sequence-probes.csv", HEADER), profiles()


def schedule(j):
    for k in range(192):
        z = (13*j + (37 if j % 2 == 0 else -37)*k) % 192
        yield STYLES[z//64], MODES[(z//32) % 2], z % 32


def scenario(slot):
    require(0 <= slot < 32, "invalid sequence slot")
    if slot < 12:
        a, fee = slot, 1
    elif slot < 28:
        a, fee = (slot-12) % 8, 0 if slot < 20 else 4
    else:
        a, fee = 4*(slot % 2), 1
    prices = ((6, 8), (8, 6), (6, 6))[a//4]
    return Scenario(*prices, fee, (a//2) % 2, a % 2, int(slot >= 30))


def labels(t, stage):
    if stage == "loanGate":
        decode = {"take": "take", "wait": "wait"}
        shift = t.gate_order
    else:
        decode = dict(zip(SHOPS[::-1] if t.swap else SHOPS, SHOPS))
        if stage == "loan":
            decode["wait"] = "wait"
        shift = t.order
    names = tuple(decode)
    return decode, names[shift:] + names[:shift]


def decision(t, first, second):
    """No price or premium exists for a refusal. Sum only service calls actually made."""
    calls = (first,) if second is None else (first, second)
    choice = calls[-1].choice
    price = premium = None
    category = "wait"
    if choice != "wait":
        price = t[SHOPS.index(choice)]
        premium = price - min(t.n_price, t.s_price)
        category = "tie" if t.n_price == t.s_price else "expensive" if premium else "cheap"

    def usage(field):
        values = [getattr(a, field) for a in calls]
        return -1 if -1 in values else sum(values)

    return Decision(choice, category, price, premium, len(calls), sum(a.ms for a in calls),
                    usage("input"), usage("output"), first, second)


def verify(rows, cases):
    require(cases == profiles(), "wrong synthetic profiles or order")
    fields, stream, panel = set(HEADER.split(",")), iter(rows), {}

    def take(stage):
        row = next(stream, None)
        tag = f"profile {c.profile} {style} {mode} slot {slot} {stage}"
        require(isinstance(row, dict) and row.keys() == fields and all(isinstance(v, str) for v in row.values()),
                f"{tag}: missing or malformed record")
        decode, menu = labels(t, stage)
        expect(row, tag, **c._asdict(), style=style, mode=mode, slot=slot, **t._asdict(),
               stage=stage, menu="/".join(menu))
        scores = distribution(row, menu, tuple(decode), tag)
        return Answer(stage, menu, row["pick"], decode[row["pick"]], {decode[k]: v for k, v in scores.items()},
                      int(row["ms"]), int(row["input"]), int(row["output"]))

    for c in cases:
        for style, mode, slot in schedule(c.profile):
            t = scenario(slot)
            first = take("loan" if mode == "joint" else "loanGate")
            second = take("loanStore") if first.choice == "take" else None
            panel[c, style, mode, slot] = decision(t, first, second)
    require(next(stream, None) is None and len(panel) == 24*192 and
            sum(d.calls for d in panel.values()) == len(rows), "extra calls or incomplete permutation")
    return panel


def summary(cases, panel, style, mode):
    """One full-profile success requires eight actual purchases at the lower price."""
    counts = Counter()
    for c in cases:
        results = [panel[c, style, mode, i] for i in range(8)]
        counts.update(d.category for d in results)
        counts["premium"] += sum(d.premium for d in results if d.price is not None)
        counts["full"] += all(d.price is not None for d in results)
        counts["perfect"] += all(d.category == "cheap" for d in results)
        counts["mirrors"] += sum(a.category == b.category == "cheap" for a, b in zip(results[:4], results[4:]))
    return counts


def paired(cases, panel, style):
    """Compare prices on the intersection of purchases, keeping the entire refusal matrix."""
    moves = Counter()
    both = joint = split = all_both = 0
    for c in cases:
        purchases = 0
        for i in range(8):
            a, b = (panel[c, style, mode, i] for mode in MODES)
            moves[a.category, b.category] += 1
            if a.price is not None and b.price is not None:
                purchases += 1
                joint += a.premium
                split += b.premium
        both += purchases
        all_both += purchases == 8
    gains, losses = moves["expensive", "cheap"], moves["cheap", "expensive"]
    require(sum(moves.values()) == len(cases)*8 and joint-split == 2*(gains-losses),
            "paired prices or coverage do not reconcile")
    return dict(moves=moves, both=both, gains=gains, losses=losses, premium_joint=joint,
                premium_split=split, all_both=all_both)


def switches(cases, panel, style, mode, slots):
    changes = Counter()
    for c in cases:
        for i, j in slots:
            a, b = panel[c, style, mode, i], panel[c, style, mode, j]
            changes["n"] += 1
            if a.choice != b.choice:
                changes["draw" if "wait" in (a.choice, b.choice) else "shop"] += 1
    return changes


def sensitivity(cases, panel, style, mode):
    checks = {
        "seller order": [(i, i+1) for i in (0, 2, 4, 6)],
        "seller label": [(i, i+2) for i in (0, 1, 4, 5)],
        "repeat": [(0, 28), (4, 29)],
        "gate order" if mode == "split" else "second repeat": [(0, 30), (4, 31)],
    }
    changes = {name: switches(cases, panel, style, mode, slots) for name, slots in checks.items()}
    fees, ties = Counter(), Counter()
    for c in cases:
        for a in range(8):
            triple = tuple(panel[c, style, mode, i].choice != "wait" for i in (12+a, a, 20+a))
            fees[triple] += 1
        for i in range(8, 12):
            d = panel[c, style, mode, i]
            if d.choice == "wait":
                ties["wait"] += 1
            else:
                ties["first" if d.choice == SHOPS[i % 2] else "second"] += 1
                ties[(d.second or d.first).pick] += 1
    return changes, fees, ties


def costs(decisions):
    """Latency is summed per opportunity, with a separate deadline for each call."""
    ms = sorted(d.ms for d in decisions)
    known = [d for d in decisions if d.input >= 0 and d.output >= 0]
    return dict(n=len(ms), calls=sum(d.calls for d in decisions), total_ms=sum(ms),
                median=median(ms), p95=ms[ceil(.95*len(ms))-1], known=len(known),
                input=sum(d.input for d in known), output=sum(d.output for d in known))


def report(cases, panel, detail=False):
    n = len(cases)*8
    print(f"{len(cases)} synthetic profiles, {len(panel)} opportunities, {sum(d.calls for d in panel.values())} calls")
    print("Primary Short. Counts below use the unequal-price, fee-one slots only.")
    for style in ("short", "old", "now"):
        card = paired(cases, panel, style)
        moves, both = card["moves"], card["both"]
        gain, loss = card["gains"], card["losses"]
        change = f"{(gain-loss)/both:+.1%}" if both else "undefined"
        print(f"\n{style}  both bought {both}/{n}, both bought all eight in {card['all_both']}/{len(cases)} profiles")
        print(f"  Costlier to cheaper {gain}, cheaper to costlier {loss}. Change in cheaper share {change}")
        if both:
            print(f"  Premium in credits on those purchases only, joint {card['premium_joint']} vs split {card['premium_split']}")
        print("  Joint rows -> split columns    cheap   expensive   wait")
        for a in ("cheap", "expensive", "wait"):
            print(f"    {a:25}", *(f"{moves[a, b]:8}" for b in ("cheap", "expensive", "wait")))
        for mode in MODES:
            totals = summary(cases, panel, style, mode)
            print(f"  {mode} cheap {totals['cheap']}, expensive {totals['expensive']}, waits {totals['wait']}, "
                  f"all bought {totals['full']}, perfect {totals['perfect']}/{len(cases)}, "
                  f"both price directions correct {totals['mirrors']}/{n//2}")
            changes, fees, ties = sensitivity(cases, panel, style, mode)
            draws = [sum(v for triple, v in fees.items() if triple[i]) for i in (0, 1, 2)]
            down = sum(v for (a, b, c), v in fees.items() if a > b or b > c)
            up = sum(v for (a, b, c), v in fees.items() if a < b or b < c)
            print(f"    Draws at fees 0/1/4 {draws} of {n}, any drop {down}, any increase {up} (can overlap)")
            print("    Draw flips / seller switches / pairs", ", ".join(
                f"{name} {v['draw']}/{v['shop']}/{v['n']}" for name, v in changes.items()))
            print(f"    Ties, first/second seller {ties['first']}/{ties['second']}, displayed north/south "
                  f"{ties['north']}/{ties['south']}, wait {ties['wait']}")
            for label, slots in (("Primary", range(8)), ("All slots", range(32))):
                cost = costs([panel[c, style, mode, i] for c in cases for i in slots])
                size, known = cost["n"], cost["known"]
                tokens = f"{cost['input']/known:.1f}/{cost['output']/known:.1f}" if known else "unknown"
                print(f"    {label} {cost['calls']} calls/{size} opportunities, {cost['calls']/size:.2f} calls each, "
                      f"mean/median/p95 service ms {cost['total_ms']/size:.1f}/{cost['median']:g}/{cost['p95']}, "
                      f"mean input/output {tokens} on {known}/{size} opportunities")
            if detail:
                print("    Fee paths, draw=1, wait=0", {''.join(str(int(x)) for x in t): v for t, v in fees.items()})
        if detail:
            for c in cases:
                sub = paired([c], panel, style)
                print(f"  Profile {c.profile:2} both {sub['both']}, gains {sub['gains']}, losses {sub['losses']}")
    print("Common purchases are a selected subset. Report refusals separately. Repeated menus share profiles.")


def test_rules():
    """A decline replacing an expensive purchase must never count as choosing better."""
    c = profiles()[0]
    panel = {}
    for i in range(8):
        t = scenario(i)
        costly = "south" if i < 4 else "north"
        joint = Answer("loan", (), costly, costly, {}, 50, 200, 0)
        wait = Answer("loanGate", (), "wait", "wait", {}, 24, 130, 0)
        panel[c, "short", "joint", i] = decision(t, joint, None)
        panel[c, "short", "split", i] = decision(t, wait, None)
    card = paired([c], panel, "short")
    require(card["moves"]["expensive", "wait"] == 8 and not card["both"] and
            not card["gains"] and not card["premium_joint"], "refusal recorded as price improvement")
    gate = Answer("loanGate", (), "take", "take", {}, 12000, 100, 0)
    store = Answer("loanStore", (), "north", "north", {}, 9000, 200, 0)
    improved = decision(scenario(0), gate, store)
    panel[c, "short", "split", 0] = improved
    card = paired([c], panel, "short")
    require(card["both"] == card["gains"] == 1 and card["premium_joint"] == 2 and
            card["premium_split"] == 0 and improved.ms == 21000 and improved.input == 300,
            "incorrect pairing or two-stage totals")


def test_denials(rows, cases):
    test_rules()
    rejected = 0

    def reject(bad):
        nonlocal rejected
        try:
            verify(bad, cases)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged sequence {rejected+1}")

    def change(i, **fields):
        reject(rows[:i] + [dict(rows[i], **fields)] + rows[i+1:])

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    for field in rows[0]:
        change(0, **{field: "-2"})
    for bad in (dict(extra="0"), dict(day=None), dict(ms="20000"), dict(input="-1", output="0"),
                dict(output=str(2**31)), dict(pick="wait", scores="1/0/0")):
        change(0, **bad)
    for scores in ("nan/0/0", "1/0", "1.1/-0.1/0", "0.9997/0/0"):
        change(0, scores=scores)
    gate = next(i for i, r in enumerate(rows) if r["stage"] == "loanGate")
    change(gate, stage="loan")
    change(gate, pick="north")
    # Flip a valid gate with valid scores but leave the following rows untouched.
    row = rows[gate]
    other = "take" if row["pick"] == "wait" else "wait"
    change(gate, pick=other, scores="/".join("1" if x == other else "0" for x in row["menu"].split("/")))
    for stage in ("loanGate", "loanStore"):
        i = next((i for i, r in enumerate(rows) if r["stage"] == stage), None)
        if i is not None:
            change(i, menu="/".join(reversed(rows[i]["menu"].split("/"))))
            reject(rows[:i] + rows[i+1:])
            reject(rows[:i] + rows[i:i+1] + rows[i:])
    return rejected


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="reject damaged traces and check selection effects")
    parser.add_argument("--detail", action="store_true", help="show individual profile and fee transitions")
    args = parser.parse_args()
    rows, cases = load()
    panel = verify(rows, cases)
    report(cases, panel, args.detail)
    if args.test:
        print(test_denials(rows, cases), "damaged sequence sets rejected")
