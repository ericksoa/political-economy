"""Check matched household loan decisions against the first eligible Eight offer per term."""
import argparse
from collections import Counter, namedtuple
from math import ceil
from statistics import median

import verify_debt as market
from verify_learning import SHOPS, expect, read, require
from verify_quality import distribution


PROBES = ("run,term,day,home,wallet,bank,discount,n_stock,s_stock,n_price,s_price,earned,tax,missed,"
          "contract,variant,menu,pick,scores,ms,input,output")
STATE = PROBES.split(",")[:14]
Case = namedtuple("Case", STATE + ["source"])
Decision = namedtuple("Decision", "choice scores pick ms input output")
CONTRACTS = ("eight", "gap", "zero8", "zeroGap", "keep8", "keepGap", "both8", "bothGap")
VARIANTS = ("base", "phrase", "rotate", "repeat")
TREATMENTS = tuple((c, v) for c in CONTRACTS for v in (VARIANTS if c in ("eight", "gap") else ("base",)))


def shortfalls(c):
    return {shop: price - c.discount - c.wallet for shop, stock, price in
            zip(SHOPS, (c.n_stock, c.s_stock), (c.n_price, c.s_price)) if stock > 0}


def menu(c):
    """Map raw labels to physical stores before applying the original menu rotation."""
    gaps = shortfalls(c)
    require(c.bank >= 8 and gaps and all(0 < n <= 8 for n in gaps.values()), "invalid Eight offer")
    raw = SHOPS[::-1] if c.run == 5 else SHOPS
    decode = {label: shop for label, shop in zip(raw, SHOPS) if shop in gaps}
    decode["wait"] = "wait"
    labels = tuple(decode)
    offset = {2: 1, 3: 2}.get(c.run, 0) % len(labels)
    return decode, labels[offset:] + labels[:offset]


def origins(data):
    """Replay before selecting, preserving the lending queue even for earlier refusals."""
    events = market.observations(data)
    calls = {(int(r["run"]), int(r["term"]), int(r["day"]), int(r["actor"])): r
             for r in data["choices"] if r["path"] == "eight" and r["stage"] == "loan"}
    seen = set()
    for e in events:
        key = e["run"], e["term"], e["home"]
        if (e["path"] != "eight" or e["run"] > 5 or not market.active(e["term"], e["day"])
                or not e["offered"] or key in seen):
            continue
        seen.add(key)
        c = Case(*(e[k] for k in STATE), source=e["reply"])
        decode, labels = menu(c)
        live = calls.get((c.run, c.term, c.day, c.home))
        expect(live, "source loan", menu="/".join(labels))
        require(live["pick"] in decode and decode[live["pick"]] == c.source, "wrong source action")
        yield c


def load():
    data = {name: read(f"debt-{name}.csv", header) for name, header in market.FILES.items()}
    return read("debt-probes.csv", PROBES), list(origins(data))


def verify(rows, cases):
    """A valid new choice can disagree with the source. Report the drift after validation."""
    require(len(rows) == len(cases)*len(TREATMENTS), "wrong number of debt probe rows")
    fields, panel, stream = set(PROBES.split(",")), {}, iter(rows)
    for c in cases:
        decode, live = menu(c)
        state = {key: getattr(c, key) for key in STATE}
        for contract, variant in TREATMENTS:
            row = next(stream)
            tag = f"debt probe row {len(panel)+2}"
            require(isinstance(row, dict) and row.keys() == fields and all(isinstance(v, str) for v in row.values()),
                    f"{tag}: malformed probe")
            labels = live[1:] + live[:1] if variant == "rotate" else live
            expect(row, tag, **state, contract=contract, variant=variant, menu="/".join(labels))
            raw = distribution(row, labels, tuple(decode), tag)
            scores = {decode[k]: v for k, v in raw.items()}
            panel[c, contract, variant] = Decision(decode[row["pick"]], scores, row["pick"],
                                                   int(row["ms"]), int(row["input"]), int(row["output"]))
    require(len(panel) == len(rows), "duplicate loan snapshots")
    return panel


def moves(cases, panel, before, after):
    def choice(c, treatment):
        return c.source if treatment is None else panel[(c, *treatment)].choice
    return Counter((choice(c, before), choice(c, after)) for c in cases)


def contrasts():
    """The contract order alternates amount, then fee, then protected repayment."""
    yield "source", None, ("eight", "base")
    for c in ("eight", "gap"):
        for variant in VARIANTS[1:]:
            yield variant, (c, "base"), (c, variant)
    for axis, step in (("gap", 1), ("no fee", 2), ("protect", 4)):
        for i, c in enumerate(CONTRACTS):
            if not i & step:
                yield axis, (c, "base"), (CONTRACTS[i+step], "base")


def report(rows, cases, panel, detail=False):
    if not cases:
        print("No eligible Eight offers. No paired comparisons.")
        return
    latency = sorted(int(r["ms"]) for r in rows)
    known = [r for r in rows if r["input"] != "-1"]
    print(f"{len(cases)} first offers, {len(rows)} isolated decisions. Service time {sum(latency)} ms, "
          f"median {median(latency):g} ms, p95 {latency[ceil(.95*len(rows))-1]} ms")
    print(f"Usage on {len(known)}/{len(rows)} calls, {sum(int(r['input']) for r in known)} input and "
          f"{sum(int(r['output']) for r in known)} output tokens")
    print("Base actions at physical stores, including decoded labels for run 5")
    for contract in CONTRACTS:
        bids = [panel[c, contract, "base"] for c in cases]
        counts = Counter(a.choice for a in bids)
        print(f"{contract:9} north {counts['north']}  south {counts['south']}  wait {counts['wait']}")
    print("Changes across the same loan offers. Store switches are draws on both sides.")
    print("Factor    From       To          Changed       Wait->draw  Draw->wait  Store switch")
    for axis, left, right in contrasts():
        transitions = moves(cases, panel, left, right)
        draw = sum(transitions["wait", s] for s in SHOPS)
        wait = sum(transitions[s, "wait"] for s in SHOPS)
        switch = transitions["north", "south"] + transitions["south", "north"]
        before = left[0] if left else "live"
        after = right[0] if right[1] == "base" else right[1]
        changed = f"{draw+wait+switch}/{len(cases)}"
        print(f"{axis:9} {before:10} {after:11} {changed:12} {draw:6} {wait:11} {switch:12}")
        if detail:
            print(" ", ", ".join(f"{a}->{b} {n}" for (a, b), n in sorted(transitions.items())))
    changed = sum(any(v < 8 for v in shortfalls(c).values()) for c in cases)
    print(f"Gap reduces at least one available principal in {changed}/{len(cases)} snapshots.")
    print("These offers reuse Eight histories. Changed answers cannot settle purchases or predict human choices.")
    if detail:
        print("Run term day home, source action, then decoded decisions in column order")
        print(" ".join(f"{c}/{v}" for c, v in TREATMENTS))
        for c in cases:
            print(*c[:4], c.source, *(panel[(c, *key)].choice for key in TREATMENTS))


def test_denials(rows, cases):
    rejected = 0

    def reject(bad):
        nonlocal rejected
        try:
            verify(bad, cases)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError(f"accepted corruption {rejected+1}")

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
    for bad in (dict(extra="0"), dict(earned=None), dict(run="6"), dict(term="1"), dict(bank="7"),
                dict(ms="20000"), dict(input="-1", output="0"), dict(output=str(2**31))):
        change(0, **bad)
    change(1, variant="base")
    change(2, menu=rows[0]["menu"])
    change(3, contract="gap")
    change(4, contract="cashonly")
    labels = rows[0]["menu"].split("/")
    for scores in (["1"], ["nan", "0"], ["1.1", "-0.1"], ["0.9997", "0"], ["0", "1"]):
        values = scores if len(scores) == 1 else scores + ["0"]*(len(labels)-2)
        change(0, pick=labels[0], scores="/".join(values))
    return rejected


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true", help="reject damaged diagnostic exports")
    parser.add_argument("--detail", action="store_true", help="show all transitions and matched actions")
    args = parser.parse_args()
    rows, cases = load()
    panel = verify(rows, cases)
    report(rows, cases, panel, args.detail)
    if args.test:
        print(test_denials(rows, cases), "damaged probe sets rejected")
