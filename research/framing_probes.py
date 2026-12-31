"""Audit matched framing decisions on fresh household histories. No probe settles a trade."""
import argparse
from collections import Counter, namedtuple
from decimal import Decimal
from math import ceil
from statistics import mean, median

import debt_probes as debt
import verify_framing as market
from verify_learning import SHOPS, expect, read, require
from verify_quality import distribution


PROBES = ("run,term,day,home,wallet,bank,discount,n_stock,s_stock,n_price,s_price,earned,tax,missed,"
          "policy,mask,fee,variant,menu,pick,scores,ms,input,output")
STATE = PROBES.split(",")[:15]
Case = namedtuple("Case", STATE + ["source"])
Decision = debt.Decision
BITS = {1: "cash left", 2: "fee and terms", 4: "wait and eligibility", 8: "context"}
SURGICAL = {(0, 17): "state fee", (0, 20): "omit budget cue",
            (15, 18): "omit separate fee", (15, 19): "classic wait action"}
MASKS = range(21)
SLOTS = ((1, "base"), (0, "base"), (4, "base"), (1, "rotate"), (1, "repeat"))
CALLS = len(MASKS)*len(SLOTS)


def visible(c):
    """Only visible prices enter the key. Keep the original prices in the export check."""
    return (c.day, c.wallet, c.discount, c.n_stock, c.s_stock, c.n_price if c.n_stock else 0,
            c.s_price if c.s_stock else 0, c.earned, c.tax, c.missed, c.policy)


def exclusions():
    rows, cases = debt.load()
    debt.verify(rows, cases)
    policies = {(int(d["run"]), int(d["term"]), int(d["day"])): d["policy"]
                for d in read("debt-days.csv", debt.market.FILES["days"]) if d["path"] == "eight"}
    require(len(cases) == 30 and all(policies[c[:3]] == "none" for c in cases),
            "unexpected prior Debt bank or policy")
    prior = {visible(Case(*c[:-1], "none", c.source)) for c in cases}
    require(len(prior) == 21, "unexpected distinct prior Debt histories")
    return prior


def origins(data, prior, counts=None):
    """Select first, then exclude and deduplicate. Never backfill a skipped first offer."""
    events = market.observations(data)
    days = {(int(d["run"]), int(d["term"]), int(d["day"])): d["policy"]
            for d in data["days"] if d["path"] == "current"}
    live = {(int(r["run"]), int(r["term"]), int(r["day"]), int(r["actor"])): r
            for r in data["choices"] if r["path"] == "current" and r["stage"] == "loan"}
    first, seen = set(), set()
    if counts is None:
        counts = Counter()
    for e in events:
        key = e["run"], e["term"], e["home"]
        if (e["path"] != "current" or e["run"] > 5 or not market.active(e["term"], e["day"])
                or not e["offered"] or key in first):
            continue
        first.add(key)
        counts["first"] += 1
        policy = days[e["run"], e["term"], e["day"]]
        c = Case(*(e[k] for k in STATE[:-1]), policy, e["reply"])
        decode, labels = debt.menu(c)
        call = live.get(c[:4])
        expect(call, "source loan", policy=policy, menu="/".join(labels))
        require(call["pick"] in decode and decode[call["pick"]] == c.source, "incorrect source action")
        state = visible(c)
        if state in prior:
            counts["prior"] += 1
        elif state in seen:
            counts["duplicate"] += 1
        else:
            seen.add(state)
            counts["kept"] += 1
            yield c


def load(counts=None):
    data = {name: read(f"framing-{name}.csv", schema) for name, schema in market.FILES.items()}
    return read("framing-probes.csv", PROBES), list(origins(data, exclusions(), counts))


def schedule(j):
    step = 37 if j % 2 == 0 else -37
    for k in range(CALLS):
        mask, slot = divmod((17*j + step*k) % CALLS, len(SLOTS))
        fee, variant = SLOTS[slot]
        yield mask, fee, variant


def verify(rows, cases):
    require(len(rows) == CALLS*len(cases), "wrong framing probe count")
    fields, stream, panel = set(PROBES.split(",")), iter(rows), {}
    for j, c in enumerate(cases):
        decode, labels = debt.menu(c)
        state = {k: getattr(c, k) for k in STATE}
        for mask, fee, variant in schedule(j):
            row = next(stream)
            tag = f"probe row {len(panel)+2}"
            require(isinstance(row, dict) and row.keys() == fields and all(isinstance(v, str) for v in row.values()),
                    f"{tag}: malformed record")
            menu = labels[1:] + labels[:1] if variant == "rotate" else labels
            expect(row, tag, **state, mask=mask, fee=fee, variant=variant, menu="/".join(menu))
            raw = distribution(row, menu, tuple(decode), tag)
            scores = {decode[label]: v for label, v in raw.items()}
            panel[c, mask, fee, variant] = Decision(decode[row["pick"]], scores, row["pick"],
                                                    int(row["ms"]), int(row["input"]), int(row["output"]))
    require(len(panel) == len(rows), "duplicate probe or incomplete schedule")
    return panel


def moves(cases, panel, before, after):
    return debt.moves(cases, panel, before, after)


def summary(transitions):
    n = sum(transitions.values())
    gains = sum(transitions["wait", s] for s in SHOPS)
    losses = sum(transitions[s, "wait"] for s in SHOPS)
    switches = transitions["north", "south"] + transitions["south", "north"]
    return dict(n=n, gains=gains, losses=losses, switches=switches, delta=(gains-losses)/n if n else None)


def mass(answer):
    return Decimal(1) - answer.scores["wait"]


def contrast(cases, panel, pairs):
    """Average matched fee-one contrasts. Drop whole settings, retaining the original selected cases."""
    transitions = Counter()
    differences = []
    for c in cases:
        for left, right in pairs:
            a, b = (panel[c, mask, 1, "base"] for mask in (left, right))
            transitions[a.choice, b.choice] += 1
            differences.append((c.run, int(b.choice != "wait") - int(a.choice != "wait"), mass(b)-mass(a)))
    card = summary(transitions)
    card["soft"] = mean(d[2] for d in differences)
    card["omit"] = {}
    for run in sorted({c.run for c in cases}):
        subset = [d for d in differences if d[0] != run]
        if subset:
            card["omit"][run] = mean(d[1] for d in subset), mean(d[2] for d in subset)
    return card


def report(rows, cases, panel, detail=False):
    if not cases:
        print("No eligible cases after exclusions. No contrasts estimated.")
        return
    latency = sorted(int(r["ms"]) for r in rows)
    known = [r for r in rows if r["input"] != "-1"]
    print(f"{len(rows)} isolated calls on {len(cases)} retained histories, median {median(latency):g} ms, "
          f"p95 {latency[ceil(.95*len(rows))-1]} ms. Usage on {len(known)} calls, "
          f"{sum(int(r['input']) for r in known)} input and {sum(int(r['output']) for r in known)} output tokens.")

    def show(name, pairs):
        card = contrast(cases, panel, pairs)
        bounds = ""
        if card["omit"]:
            vals = list(zip(*card["omit"].values()))
            bounds = " omit one setting " + " / ".join(f"[{min(v):+.1%},{max(v):+.1%}]" for v in vals)
        print(f"{name:23} n={card['n']} +{card['gains']} -{card['losses']} stores={card['switches']} "
              f"draw {card['delta']:+.1%} score {card['soft']:+.1%}{bounds}")

    print("Fee 1. + wait to draw, - draw to wait, stores = switched sellers. Score = 1 minus wait score.")
    print("Masks 0 classic, 15 current, 16 structured. Draw and score differences are paired changes in shares.")
    live = summary(moves(cases, panel, None, (15, 1, "base")))
    print(f"Live to current replay n={live['n']} +{live['gains']} -{live['losses']} stores={live['switches']}")
    for left, right in ((0, 15), (0, 16), (15, 16)):
        show(f"mask {left}->{right}", [(left, right)])
    for (left, right), change in SURGICAL.items():
        show(f"{left}->{right} {change}", [(left, right)])
    for bit, label in BITS.items():
        pairs = [(m, m+bit) for m in range(16) if not m & bit]
        show(label, pairs)
        for left, right in pairs if detail else (pairs[0], pairs[-1]):
            show(f"  {left}->{right}", [(left, right)])

    print(f"Each row covers {len(cases)} cases. Fees 0/1/4. Down = fewer draws, up = any higher-fee reversal.")
    print("Mask  draws      mean draw scores          down flat up   rotation flips/stores/MAE  repeat flips/stores/MAE")
    print("MAE is the mean absolute change in draw score versus the original fee-one call.")
    for mask in MASKS:
        by_fee = [[panel[c, mask, f, "base"] for f in (0, 1, 4)] for c in cases]
        draws = [[a.choice != "wait" for a in triple] for triple in by_fee]
        counts = list(map(sum, zip(*draws)))
        scores = [mean(mass(a) for a in col) for col in zip(*by_fee)]
        up = sum(a < b or b < d for a, b, d in draws)
        flat = sum(a == b == d for a, b, d in draws)
        flags = "all draw" if counts[1] == len(cases) else "all wait" if counts[1] == 0 else ""
        stability = []
        for variant in ("rotate", "repeat"):
            check = summary(moves(cases, panel, (mask, 1, "base"), (mask, 1, variant)))
            mae = mean(abs(mass(panel[c, mask, 1, variant])-mass(panel[c, mask, 1, "base"])) for c in cases)
            stability.append(f"{check['gains']+check['losses']}/{check['switches']}/{mae:.4f}")
        print(f"{mask:4}  {'/'.join(map(str, counts)):10} " + "/".join(f"{v:.4f}" for v in scores) +
              f"   {len(cases)-flat-up:4} {flat:4} {up:2}   {stability[0]:20} {stability[1]:14} {flags}")
        if detail:
            for before, after in (((0, "base"), (1, "base")), ((1, "base"), (4, "base")),
                                  ((1, "base"), (1, "rotate")), ((1, "base"), (1, "repeat"))):
                pairs = moves(cases, panel, (mask, *before), (mask, *after))
                print(f"  {before}->{after}", ", ".join(f"{a}->{b} {n}" for (a, b), n in sorted(pairs.items())))
    print("The same households and histories recur. Omission ranges show sensitivity to setting selection.")
    print("Scores are uncalibrated. Unchanged choices can reflect constant borrowing or waiting.")


def test_denials(rows, cases):
    count = 0

    def reject(bad):
        nonlocal count
        try:
            verify(bad, cases)
        except ValueError:
            count += 1
        else:
            raise AssertionError(f"accepted damaged export {count+1}")

    def change(i, **fields):
        reject(rows[:i] + [dict(rows[i], **fields)] + rows[i+1:])

    if not cases:
        reject([{}])
        return count
    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    for key in rows[0]:
        change(0, **{key: "-2"})
    for fields in (dict(extra="0"), dict(policy=None), dict(run="6"), dict(ms="20000"),
                   dict(input="-1", output="0"), dict(output=str(2**31))):
        change(0, **fields)
    labels = rows[0]["menu"].split("/")
    for scores in (["1"], ["nan", "0"], ["1.01", "-0.01"], ["0.9997", "0"], ["0", "1"]):
        values = scores if len(scores) == 1 else scores + ["0"]*(len(labels)-2)
        change(0, pick=labels[0], scores="/".join(values))
    change(0, mask="15")
    change(0, fee="0")
    change(0, variant="repeat")
    change(next(i for i, r in enumerate(rows) if r["variant"] == "rotate"), menu=rows[0]["menu"])
    if len(cases) > 1:
        reject(rows[CALLS:2*CALLS] + rows[:CALLS] + rows[2*CALLS:])
    return count


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="reject altered diagnostic records")
    parser.add_argument("--detail", action="store_true", help="all conditional contrasts and physical transitions")
    args = parser.parse_args()
    counts = Counter()
    rows, cases = load(counts)
    print("First offers, previously seen, duplicate and kept",
          *(counts[k] for k in ("first", "prior", "duplicate", "kept")))
    panel = verify(rows, cases)
    report(rows, cases, panel, args.detail)
    if args.test:
        print(test_denials(rows, cases), "damaged probe sets rejected")
