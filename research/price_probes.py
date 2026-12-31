"""Check household price probes independently of the simulated market settlements."""
import argparse
from collections import Counter, namedtuple
from math import ceil
from statistics import mean, median

import framing_probes as framing
import verify_price as market
from debt_probes import Decision, menu as source_menu
from framing_probes import STATE, mass, summary, visible
from verify_learning import SHOPS, expect, read, require
from verify_quality import distribution


FORMS = ("priceClassic", "priceCurrent", "shortForm", "useLoan", "borrow", "useEight", "borrowEight")
PROBES = (",".join(STATE) + ",style,test,n_offer,s_offer,fee,swap,rotation,menu,pick,scores,ms,input,output")
Case = namedtuple("Case", STATE + ["source", "eligible"])
Treatment = namedtuple("Treatment", "test n_offer s_offer fee swap rotation")
NATIVE = ("base", "free", "high", "rotate", "repeat", "relabel")
PRICES = ((6, 8), (8, 6), (6, 6))


def exclusions():
    """Reconstruct the old Debt and Framing offers without using the new probe inputs."""
    prior = framing.exclusions()
    data = {name: read(f"framing-{name}.csv", schema) for name, schema in framing.market.FILES.items()}
    cases = list(framing.origins(data, prior))
    framing.verify(read("framing-probes.csv", framing.PROBES), cases)
    require(len(cases) == 25, "incomplete Framing bank")
    return prior | {visible(c) for c in cases}


def origins(data, prior, counts=None):
    """Respect the actual lending queue. Excluded first offers cannot be replaced."""
    events = market.observations(data)
    days = {(int(d["run"]), int(d["term"]), int(d["day"])): d["policy"]
            for d in data["days"] if d["path"] == "priceCurrent"}
    live = {(int(r["run"]), int(r["term"]), int(r["day"]), int(r["actor"])): r
            for r in data["choices"] if r["path"] == "priceCurrent" and r["stage"] == "loan"}
    first, seen, paired = set(), set(), set()
    # Normalization erases both shelf quantities and both prices.
    old_contexts = {key[:3] + key[7:] for key in prior}
    if counts is None:
        counts = Counter()
    for e in events:
        key = e["run"], e["term"], e["home"]
        if (e["path"] != "priceCurrent" or e["run"] > 5 or not market.active(e["term"], e["day"])
                or not e["offered"] or key in first):
            continue
        first.add(key)
        counts["first"] += 1
        policy = days[e["run"], e["term"], e["day"]]
        case = Case(*(e[k] for k in STATE[:-1]), policy, e["reply"], False)
        decode, labels = source_menu(case)
        call = live.get(case[:4])
        expect(call, "source loan", policy=policy, menu="/".join(labels))
        require(call["pick"] in decode and decode[call["pick"]] == case.source, "incorrect source action")
        signature = visible(case)
        if signature in prior:
            counts["prior"] += 1
        elif signature in seen:
            counts["duplicate"] += 1
        else:
            seen.add(signature)
            counts["kept"] += 1
            context = signature[:3] + signature[7:]
            if case.wallet + case.discount >= 6:
                counts["affordable"] += 1
            elif context in old_contexts:
                counts["prior_context"] += 1
            elif context in paired:
                counts["repeat_context"] += 1
            else:
                paired.add(context)
                counts["eligible"] += 1
                case = case._replace(eligible=True)
            yield case


def load(counts=None):
    records = {k: read(f"price-{k}.csv", schema) for k, schema in market.FILES.items()}
    return read("price-probes.csv", PROBES), list(origins(records, exclusions(), counts))


def schedule(j, case):
    slots = 30 if case.eligible else 6
    length = len(FORMS)*slots
    step = -37 if j % 2 else 37
    for k in range(length):
        style, slot = divmod((j*19 + k*step) % length, slots)
        yield FORMS[style], slot


def treatment(c, slot):
    """Keep raw rotation codes, including order 2 for a binary menu in setting C."""
    if slot < 6:
        rotation = {2: 1, 3: 2}.get(c.run, 0)
        if slot == 3:
            rotation = (rotation + 1) % (1 + bool(c.n_stock) + bool(c.s_stock))
        return Treatment(NATIVE[slot], c.n_price, c.s_price, (1, 0, 4, 1, 1, 1)[slot],
                         int((c.run == 5) != (slot == 5)), rotation)
    require(c.eligible and slot < 30, "ineligible mirror")
    a = slot-6
    north, south = PRICES[(a % 12)//4]
    return Treatment("pair" if a < 12 else "buy", north, south, 1, (a//2) % 2, a % 2)


def options(c, t):
    labels = SHOPS[::-1] if t.swap else SHOPS
    stocks = (1, 1) if t.test in ("pair", "buy") else (c.n_stock, c.s_stock)
    decode = {labels[i]: SHOPS[i] for i in range(2) if stocks[i]}
    if t.test != "buy":
        decode["wait"] = "wait"
    names = tuple(decode)
    pos = t.rotation % len(names)
    return decode, names[pos:] + names[:pos]


def verify(rows, cases):
    expected = len(FORMS)*sum(30 if c.eligible else 6 for c in cases)
    require(len(rows) == expected, f"expected {expected} price scores, got {len(rows)}")
    panel, fields, stream = {}, set(PROBES.split(",")), iter(rows)
    for j, c in enumerate(cases):
        state = {k: getattr(c, k) for k in STATE}
        for style, slot in schedule(j, c):
            row = next(stream)
            tag = f"price row {len(panel)+2}"
            require(isinstance(row, dict) and row.keys() == fields and all(isinstance(x, str) for x in row.values()),
                    f"{tag}: malformed price record")
            t = treatment(c, slot)
            decode, menu = options(c, t)
            expect(row, tag, **state, style=style, **t._asdict(), menu="/".join(menu))
            scores = distribution(row, menu, tuple(decode), tag)
            panel[c, style, slot] = Decision(decode[row["pick"]], {decode[k]: p for k, p in scores.items()},
                                             row["pick"], int(row["ms"]), int(row["input"]), int(row["output"]))
    require(len(panel) == expected, "duplicate price probe or incomplete permutation")
    return panel


def paired(cases, panel, left, right):
    """Matched decisions. Use None for the actual priceCurrent source response."""
    def choice(c, key):
        return c.source if key is None else panel[(c, *key)].choice
    return summary(Counter((choice(c, left), choice(c, right)) for c in cases))


def fee_screen(cases, panel, style):
    """Count any drop and any reversal separately. A zigzag belongs in both."""
    counts = Counter()
    for c in cases:
        free, base, high = (panel[c, style, i].choice != "wait" for i in (1, 0, 2))
        counts.update(free=free, base=base, high=high, down=free > base or base > high,
                      up=free < base or base < high)
    for name in ("rotate", "repeat", "relabel"):
        p = paired(cases, panel, (style, 0), (style, NATIVE.index(name)))
        counts[name] = p["gains"] + p["losses"]
        counts[name+"_store"] = p["switches"]
    counts["pass"] = (0 < counts["base"] < len(cases) and not counts["up"] and
                      not counts["repeat"] and not counts["repeat_store"] and counts["down"] > counts["rotate"])
    return counts


def mirror(cases, panel, style, test="buy"):
    """Use one vote per history for the primary test and separate equal-price controls."""
    require(test in ("buy", "pair"), "unknown price task")
    start = 18 if test == "buy" else 6
    counts = Counter()
    for c in cases:
        if not c.eligible:
            continue
        counts["cases"] += 1
        won = 0
        ties = []
        for j in range(4):
            north, south, tie = (panel[c, style, start+j+k] for k in (0, 4, 8))
            won += int(north.choice == "north" and south.choice == "south")
            for cheap, answer in zip(SHOPS, (north, south)):
                counts["opportunities"] += 1
                if answer.choice == "wait":
                    counts["wait"] += 1
                elif answer.choice == cheap:
                    counts["cheap"] += 1
                else:
                    counts["expensive"] += 1
                    counts["excess"] += 2
            ties.append(tie.choice)
            counts["tie_"+tie.choice] += 1
            counts["tie_label_"+tie.pick] += 1
            if tie.choice != "wait":
                counts["tie_first" if tie.choice == SHOPS[j % 2] else "tie_second"] += 1
        counts["mirror_pairs"] += won
        counts["perfect"] += int(won == 4)
        for name, pairs in (("order", ((0, 1), (2, 3))), ("label", ((0, 2), (1, 3)))):
            for a, b in pairs:
                if ties[a] != ties[b]:
                    counts["tie_"+name+("_draw" if "wait" in (ties[a], ties[b]) else "_shop")] += 1
    return counts


def report(rows, cases, panel, detail=False):
    if not cases:
        print("No retained histories. Neither the fee nor the price comparison is estimable.")
        return
    latency = sorted(int(r["ms"]) for r in rows)
    known = [r for r in rows if r["input"] != "-1"]
    print(f"{len(rows)} isolated calls, median {median(latency):g} ms, p95 {latency[ceil(.95*len(rows))-1]} ms. "
          f"Usage on {len(known)} calls, {sum(int(r['input']) for r in known)} input, "
          f"{sum(int(r['output']) for r in known)} output tokens.")
    retained = [c for c in cases if c.eligible]
    n = len(retained)
    print(f"Native shelves {len(cases)}, mirrored cases {n}. Settings", dict(Counter(c.run for c in retained)))
    if not n:
        print("No eligible mirror cases. The price question is unanswered.")
    else:
        print("Perfect = chose the cheaper store on all eight unequal-price calls. "
              "A mirror pair requires choosing it on both sides of a price reversal.")
        for test in ("buy", "pair"):
            print("Conditional purchase" if test == "buy" else "Choice with waiting allowed")
            print("Style          perfect    mirror pairs   cheap    costly   wait   excess credits")
            for style in FORMS:
                m = mirror(cases, panel, style, test)
                print(f"{style:14} {m['perfect']:2}/{n:<6} {m['mirror_pairs']:3}/{4*n:<9} "
                      f"{m['cheap']:5} {m['expensive']:8} {m['wait']:6} {m['excess']:10}  / {8*n} decisions")
                if detail:
                    print(f"  Equal prices, {4*n} calls. Physical north/south/wait "
                          f"{m['tie_north']}/{m['tie_south']}/{m['tie_wait']}, displayed north/south "
                          f"{m['tie_label_north']}/{m['tie_label_south']}, first/second seller "
                          f"{m['tie_first']}/{m['tie_second']}")
                    for name in ("order", "label"):
                        print(f"  {name} changes in {2*n} matched pairs, "
                              f"draw flips {m['tie_'+name+'_draw']}, store switches {m['tie_'+name+'_shop']}")
        print("Excess credits compare each costly choice with the cheaper seller. Waiting adds no charge.")
    print(f"Actual shelves, {len(cases)} per style. Draws at fees 0/1/4. Down and up can overlap.")
    print("Rotation, repeat and relabel columns show draw flips / store switches at fee 1.")
    for style in FORMS:
        card = fee_screen(cases, panel, style)
        flips = "  ".join(f"{card[k]}/{card[k+'_store']}" for k in ("rotate", "repeat", "relabel"))
        scores = "/".join(f"{mean(mass(panel[c, style, i]) for c in cases):.3f}" for i in (1, 0, 2))
        print(f"{style:14} {card['free']}/{card['base']}/{card['high']} down {card['down']} up {card['up']}  "
              f"{flips}  mean draw scores {scores}  fee screen {'pass' if card['pass'] else 'fail'}")
    print("Base contrasts. + wait to draw, - draw to wait. Scores are 1 minus the wait score.")
    live = paired(cases, panel, None, ("priceCurrent", 0))
    print(f"Live vs priceCurrent +{live['gains']} -{live['losses']} stores {live['switches']}")
    rates = {}
    for a, b in (("priceClassic", "priceCurrent"), ("priceClassic", "shortForm"),
                 ("shortForm", "useLoan"), ("useLoan", "borrow"), ("useEight", "borrowEight"),
                 ("useLoan", "useEight"), ("borrow", "borrowEight")):
        d = paired(cases, panel, (a, 0), (b, 0))
        soft = mean(mass(panel[c, b, 0])-mass(panel[c, a, 0]) for c in cases)
        rates[a, b] = d["delta"]
        print(f"{a}->{b} +{d['gains']} -{d['losses']} stores {d['switches']} "
              f"draw {d['delta']:+.1%} score {soft:+.1%}")
    interaction = rates["useEight", "borrowEight"] - rates["useLoan", "borrow"]
    print(f"Borrow vs use, with the amount minus without it, {interaction:+.1%} in draw share.")
    print("These are repeated prompts on selected histories. Scores are uncalibrated and no probe settles a sale.")


def test_denials(rows, cases):
    rejected = 0

    def reject(bad):
        nonlocal rejected
        try:
            verify(bad, cases)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted damaged set {rejected+1}")

    def change(i, **fields):
        reject(rows[:i] + [dict(rows[i], **fields)] + rows[i+1:])

    if not cases:
        reject([{}])
        return rejected
    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    for field in rows[0]:
        change(0, **{field: "-2"})
    for bad in (dict(extra="0"), dict(wallet=None), dict(run="6"), dict(ms="20000"),
                dict(input="-1", output="0"), dict(input=str(2**31))):
        change(0, **bad)
    labels = rows[0]["menu"].split("/")
    for scores in (["1"], ["nan", "0"], ["1.1", "-0.1"], ["0.9997", "0"], ["0", "1"]):
        values = scores if len(scores) == 1 else scores + ["0"]*(len(labels)-2)
        change(0, pick=labels[0], scores="/".join(values))
    for test in ("rotate", "relabel", "buy", "pair"):
        i = next((i for i, row in enumerate(rows) if row["test"] == test), None)
        if i is None:
            continue
        row = rows[i]
        change(i, swap=str(1-int(row["swap"])))
        change(i, rotation=str(int(row["rotation"])+1))
        change(i, n_offer=str(int(row["n_offer"])+1))
        if test == "buy":
            change(i, pick="wait")
        if test == "pair":
            change(i, menu=row["menu"].replace("wait", "other"))
    return rejected


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="reject altered score records")
    parser.add_argument("--detail", action="store_true", help="also show equal-price controls")
    args = parser.parse_args()
    counts = Counter()
    rows, cases = load(counts)
    print("First offers, prior, duplicate, kept", *(counts[k] for k in ("first", "prior", "duplicate", "kept")))
    print("Affordable at six, prior context, duplicate context, eligible for mirrors",
          *(counts[k] for k in ("affordable", "prior_context", "repeat_context", "eligible")))
    panel = verify(rows, cases)
    report(rows, cases, panel, args.detail)
    if args.test:
        print(test_denials(rows, cases), "damaged probe sets rejected")
