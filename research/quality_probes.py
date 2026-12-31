"""Reconstruct matched negotiations from verified Normal markets. No probe posts a trade."""
import argparse
from collections import Counter, defaultdict, namedtuple
from decimal import Decimal
from statistics import mean

import verify_quality as market
from reliability_probes import RENAMED
from verify_learning import expect, read, require


PROBES = ("run,term,role,shop,cash,stock,sold,revenue,materials,quote,"
          "form,variant,order,menu,pick,scores,ms,input,output")
Case = namedtuple("Case", "run term role shop cash stock sold revenue materials quote")
Decision = namedtuple("Decision", "choice scores calls ms input output")
POLICIES = {"normal": ("prose", False), "facts": ("fields", False),
            "cycle": ("prose", True), "blend": ("fields", True)}
PRICES = (3, 5, 7)
VARIANTS = ("base", "rename", "plain")


def origins(records):
    """Rebuild states from previous closes and check eligibility against current offers."""
    days, contracts, flows = defaultdict(list), defaultdict(list), {}
    for field, groups in (("days", days), ("contracts", contracts), ("flows", flows)):
        for r in records[field]:
            if r["path"] == "normal":
                key = int(r["run"]), int(r["term"])
                if field == "flows":
                    flows[key] = r
                else:
                    groups[key].append(r)
    for run in range(1, 6):
        for term in (2, 3, 4):
            prev = run, term-1
            history, flow, offers = days[prev], flows[prev], contracts[run, term]
            require(len(history) == 8 and history[-1]["day"] == "8" and len(offers) == 2,
                    f"{run}/{term}: missing close or contract")
            if flow["failed"] == "1":
                require(all(c["bid"] == "closed" for c in offers), "failed seller made an offer")
                continue
            require(offers[0]["quote"] == offers[1]["quote"] and int(offers[0]["quote"]) in PRICES and
                    all(c["bid"] in market.MENUS["bid"] for c in offers), "missing common offer or bid")
            end = history[-1]
            for shop, prefix in enumerate(("n_", "s_")):
                buyer = (int(end[prefix+"cash"]), int(end[prefix+"stock"]),
                         sum(int(d[prefix+"sold"]) for d in history),
                         sum(int(d[prefix+"revenue"]) for d in history))
                for price in PRICES:
                    yield Case(run, term, "bid", shop, *buyer, 0, price)
            seller = (int(end["wholesale"]), int(end["warehouse"]),
                      sum(int(d["n_in"]) + int(d["s_in"]) for d in history), int(flow["receipts"]))
            for cost in (8, 32):
                yield Case(run, term, "quote", 2, *seller, cost, 0)
                for shop in (0, 1):
                    for price in PRICES:
                        yield Case(run, term, "answer", shop, *seller, cost, price)


def load():
    records, _ = market.load()  # Replays all settlements, actual offers and underlying calls.
    return read("quality-probes.csv", PROBES), list(origins(records))


def verify(rows, cases):
    """Check every treatment in exporter order and align all scores by economic action."""
    fields = set(PROBES.split(","))
    panel, stream = {}, iter(rows)
    for case in cases:
        actions = market.MENUS[case.role]
        for form in ("prose", "fields"):
            for variant in VARIANTS:
                labels = RENAMED[case.role] if variant == "rename" else actions
                decode = dict(zip(labels, actions))
                for order in range(6 if len(actions) == 3 else 2):
                    start = labels[::-1] if order >= 3 else labels
                    i = order % 3
                    menu = start[i:] + start[:i]
                    r = next(stream, None)
                    tag = f"probe row {len(panel)+2}"
                    require(isinstance(r, dict) and r.keys() == fields and all(isinstance(v, str) for v in r.values()),
                            f"{tag}: missing or malformed probe")
                    expect(r, tag, **case._asdict(), form=form, variant=variant, order=order, menu="/".join(menu))
                    raw = market.distribution(r, menu, labels, tag)
                    scores = {decode[k]: v for k, v in raw.items()}
                    panel[case, form, variant, order] = Decision(
                        decode[r["pick"]], scores, 1, int(r["ms"]), int(r["input"]), int(r["output"]))
    require(next(stream, None) is None and len(panel) == len(rows), "extra or duplicate probes")
    return panel


def decide(panel, case, policy, variant="base", reverse=False):
    """Single calls retain the service pick. A cycle breaks exact ties in canonical order."""
    form, cycle = POLICIES[policy]
    actions = market.MENUS[case.role]
    n = len(actions)
    if not cycle:
        return panel[case, form, variant, (3 if n == 3 else 1) if reverse else 0]
    offset = 3 if reverse and n == 3 else 0
    calls = [panel[case, form, variant, offset+i] for i in range(n)]
    totals = {k: sum((a.scores[k] for a in calls), Decimal(0)) for k in actions}
    return Decision(max(actions, key=totals.get), {k: v/n for k, v in totals.items()}, n,
                    sum(a.ms for a in calls), *[sum(v) if min(v) >= 0 else -1
                    for v in ([a.input for a in calls], [a.output for a in calls])])


def contrasts(base, axis):
    """Hold the ledger state, shop and the other price fixed in every pair."""
    low, high = {"quote": (3, 7), "materials": (8, 32)}[axis]
    return [(a, base[c._replace(**{axis: high})]) for c, a in base.items() if getattr(c, axis) == low]


def report(rows, cases, panel):
    print(f"{len(rows)} calls on {len(cases)} diagnostic cases from "
          f"{len(set((c.run, c.term) for c in cases))} eligible Normal openings")
    print("Base counts and mean scores in label order. Changes vs base / paired cases.")
    print("Cost is calls, summed service ms and input/output tokens per base choice. A dash means unavailable.")
    for role in ("bid", "quote", "answer"):
        actions = market.MENUS[role]
        subset = [c for c in cases if c.role == role]
        print(role, "/".join(actions), "  counts   mean scores   reverse   rename   plain   cost")
        for policy, (_, cycle) in POLICIES.items():
            base = {c: decide(panel, c, policy) for c in subset}
            counts = Counter(a.choice for a in base.values())
            frequencies = "/".join(str(counts[k]) for k in actions)
            scores = "/".join(f"{mean(a.scores[k] for a in base.values()):.3f}" for k in actions)
            changes = []
            for variant in VARIANTS:
                if cycle and len(actions) == 2 and variant == "base":
                    changes.append("-")  # Reversing the same two calls is not a fresh comparison.
                    continue
                n = sum(a.choice != decide(panel, c, policy, variant, variant == "base").choice
                        for c, a in base.items())
                changes.append(f"{n}/{len(base)}")
            cost = []
            for field in ("calls", "ms", "input", "output"):
                values = [getattr(a, field) for a in base.values()]
                cost.append("-" if min(values) < 0 else f"{mean(values):.2f}")
            print(f"  {policy:7} {frequencies:12} {scores:19}", *changes, "  ", *cost)
            for axis in ("quote", "materials"):
                pairs = contrasts(base, axis)
                if not pairs:
                    continue
                direction = Counter((a.choice, b.choice) for a, b in pairs if a.choice != b.choice)
                label = "ask 3->7" if axis == "quote" else "inputs 8->32"
                print(f"    {label} changed {sum(direction.values())}/{len(pairs)}",
                      ", ".join(f"{a}->{b} {n}" for (a, b), n in sorted(direction.items())))
    print("The seller sees counters of 2 and 6 at asks of 3 and 7. Comparisons reuse states and calls.")
    print("Scores are uncalibrated. Economic responses describe choices on these cases only.")


def test_denials(rows, cases):
    rejected = 0

    def reject(values):
        nonlocal rejected
        try:
            verify(values, cases)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted corruption {rejected+1}")

    def change(i, **fields):
        reject(rows[:i] + [dict(rows[i], **fields)] + rows[i+1:])

    reject(rows[:-1])
    reject(rows + rows[:1])
    reject(rows[1:2] + rows[:1] + rows[2:])
    for field in rows[0]:
        change(0, **{field: "-2"})
    for bad in (dict(extra="0"), dict(run="6"), dict(stock=None), dict(input="-1", output="0"),
                dict(ms="20000"), dict(input=str(2**31)), dict(pick="accept", scores="0/1/0")):
        change(0, **bad)
    for scores in ("1/0", "0/1/0/0", "nan/0/0", "1.1/-0.1/0", "0.9997/0/0"):
        change(0, **dict(pick="accept", scores=scores))
    for role in market.MENUS:
        i = next(i for i, r in enumerate(rows) if r["role"] == role and r["variant"] == "rename")
        change(i, pick=market.MENUS[role][0])
        change(i, menu="/".join(market.MENUS[role]))
        change(i, cash=str(int(rows[i]["cash"])+1))
    change(3, menu=rows[0]["menu"])
    change(4, menu=rows[5]["menu"])
    return rejected


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="also reject altered diagnostic exports")
    args = parser.parse_args()
    rows, cases = load()
    panel = verify(rows, cases)
    report(rows, cases, panel)
    if args.test:
        print(test_denials(rows, cases), "damaged probe sets rejected")
