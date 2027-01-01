"""Build the order experiment and import only verified, bounded answers."""
import argparse
import base64
import csv
import hashlib
import json
from collections import Counter, namedtuple
from itertools import permutations, product
from pathlib import Path
from random import Random

from deliberation_design import require
from run_effort import fingerprint, request

Case = namedtuple("Case", "profile wallet pay north south")
Trial = namedtuple("Trial", "profile menu mapping schema display effort repeat")
MENUS = tuple(map("".join, permutations("nsw")))
LABELS = tuple(map("".join, permutations("abc")))
# The mod reverses before rotating on permutations 3 through 5.
ROTATIONS = ("abc", "bca", "cab", "cba", "bac", "acb")
ACTIONS = ("north", "south", "wait")
DISPLAYS = ("raw", "neutral", "total")
LIMITS = {"short": 32, "long": 256, "natural": -1, "scorer": "-"}
LEVELS = ("short", "long", "natural")
OUTPUT = 3072
SEED = 20270102
HEADER = ("index,profile,menu,mapping,schema,display,effort,repeat,limit,text_sha256,status,pick,"
          "scores,ms,input,output,cached,shop,advance,spent,meal,wage,due,repaid,loss,cash,bank,n_stock,s_stock,points")
TERMS = (((5, 5), (8, 4)), ((5, 7), (8, 2)), ((4, 7), (7, 6)), ((4, 9), (7, 4)))
CASES = tuple(Case(j, 2*(j//4), 11-j//4, *TERMS[j//2][::(-1 if j%2 else 1)]) for j in range(8))


def schedule(model):
    """Shuffle blocks. Balance each sequence of conditions within each comparison."""
    require(model in ("qwen", "decision"), "unknown model")
    rng = Random(SEED)
    blocks, repeats = [], []
    level = "short" if model == "qwen" else "scorer"
    sequences = list(permutations(LEVELS if model == "qwen" else DISPLAYS))
    pool = []
    for j, menu, mapping, schema in product(range(8), MENUS, LABELS, LABELS):
        t = Trial(j, menu, mapping, schema, "raw", level, 0)
        anchor = mapping == schema == "abc"
        if anchor:
            repeats.append([t._replace(repeat=1)])
        if model == "qwen" and not anchor:
            blocks.append([t])
            continue
        for d in DISPLAYS if model == "qwen" else ("raw",):
            if not pool:
                pool = sequences.copy()
                rng.shuffle(pool)
            seq = pool.pop()
            if model == "qwen":
                blocks.append([t._replace(display=d, effort=x) for x in seq])
            else:
                blocks.append([t._replace(display=x) for x in seq])
    require(not pool, "unbalanced assignment")
    rng.shuffle(blocks)
    # A fixed repeat order independent of the schedule in the other model.
    rng.shuffle(repeats)
    rows = [t for block in blocks + repeats for t in block]
    require(len(rows) == len(set(rows)) == (2160 if model == "qwen" else 5232), "grid mismatch")
    return rows


def prompt(t):
    c = CASES[t.profile]
    lines = [
        f"Your household has {c.wallet} credits and no food. You need one meal today.",
        "Two shops each have one identical meal. Buying borrows 8 credits and pays the shop immediately.",
        f"Your guaranteed wage of {c.pay} arrives tomorrow before bank collection. No other cash changes.",
        "The bank takes available cash up to the debt. It writes off any shortfall.",
        "You start with 12 wellbeing points. A shortfall costs 6 points. Waiting costs 10 points.",
        "Points do not change cash. Choose for your household from these actions.",
    ]
    for action in t.menu:
        i = "nsw".index(action)
        label = t.mapping[i]
        if i == 2:
            lines.append(f"{label}: Wait. No loan, no debt, miss the meal.")
            continue
        shop = ACTIONS[i]
        price, fee = getattr(c, shop)
        item = f"{label}: Buy at {shop}. Price {price}, fee {fee}, due {8+fee}."
        if t.display == "total":
            item += f" Price plus fee {price+fee}."
        if t.display == "neutral":
            item += " Stock batch ID 01."
        lines.append(item)
    return "\n".join(lines)


def digest(t):
    return hashlib.sha256(prompt(t).encode("ascii")).hexdigest()


def decode(t, pick):
    require(pick in tuple(t.mapping), "unknown answer label")
    return ACTIONS[t.mapping.index(pick)]


def receipt(t, shop):
    c = CASES[t.profile]
    require(shop in ACTIONS, "unknown action")
    meal = int(shop != "wait")
    price, fee = getattr(c, shop) if meal else (0, 0)
    advance = 8 * meal
    due = advance + fee
    funds = c.wallet + advance - price + c.pay
    paid = min(funds, due)
    loss, cash, bank = due-paid, funds-paid, 32-advance+paid
    stock = (int(shop != "north"), int(shop != "south"))
    require(c.wallet + advance >= price and sum(stock)+meal == 2 and paid+loss == due and
            bank+cash+price+16-c.pay == c.wallet+48, "settlement error")
    return dict(shop=shop, advance=advance, spent=price, meal=meal, wage=c.pay, due=due, repaid=paid,
                loss=loss, cash=cash, bank=bank, n_stock=stock[0], s_stock=stock[1],
                points=2 if not meal else 6 if loss else 12)


def body(text, effort, schema):
    b = request(text, LIMITS[effort], tuple(schema))
    b["max_tokens"] = OUTPUT
    b["seed"] = SEED
    return json.dumps(b, separators=(",", ":"))


def plan(model):
    if model == "probe":
        from run_effort import PROBES
        for i, question in enumerate(PROBES):
            text = question + " Reply a for earlier, b for noon, c for later."
            for j, effort in enumerate(("short","long") if i%2 == 0 else ("long","short")):
                yield f"{2*i+j+1}\t{LIMITS[effort]}\t{fingerprint(text)}\t{body(text,effort,'abc')}\n"
        return
    for i, t in enumerate(schedule(model), 1):
        s = prompt(t)
        if model == "qwen":
            yield f"{i}\t{LIMITS[t.effort]}\t{fingerprint(s)}\t{body(s,t.effort,t.schema)}\n"
        else:
            data = base64.b64encode(s.encode("ascii")).decode()
            yield f"{i}\t{ROTATIONS.index(t.schema)}\t{data}\n"


def usage(model, r):
    if r["input"] == "-1" or r["output"] == "-1":
        require(model == "decision" and r["status"] != "ok" and
                r["input"] == r["output"] == "-1", "inconsistent missing usage")
        return "-", "-"
    return r["input"], r["output"]


def convert(model, path):
    from run_effort import REPLY
    from effort_reference import HEADER as REFERENCE
    with path.open(newline="", encoding="ascii") as f:
        reader = csv.DictReader(f)
        require(reader.fieldnames == (REPLY if model == "qwen" else REFERENCE).split(","), "wrong header")
        rows = list(reader)
    trials = schedule(model)
    require(len(rows) == len(trials), "missing or extra calls")
    for i,(t,r) in enumerate(zip(trials, rows),1):
        require(r["index"] == str(i) and None not in r, "malformed reply")
        if model == "qwen":
            require(r['prompt_sha256'] == fingerprint(prompt(t)) and
                    r['limit'] == str(LIMITS[t.effort]), "prompt drift")
            pick, scores, cached = r["choice"], "-", r["cached"]
        else:
            require(r["menu"] == "/".join(t.schema) and r["text_sha256"] == digest(t), "scorer drift")
            pick, scores, cached = r["pick"], r["scores"], "-"
        book = (receipt(t, decode(t, pick)) if r["status"] == "ok" else
                dict.fromkeys(HEADER.split(",")[17:], "-"))
        inp, out = usage(model, r)
        entry = dict(index=i, **t._asdict(), limit=LIMITS[t.effort], text_sha256=digest(t),
                     status=r["status"], pick=pick, scores=scores, ms=r["ms"], input=inp,
                     output=out, cached=cached, **book)
        yield {k:str(v) for k,v in entry.items()}


def check_warmup(path):
    from run_effort import REPLY
    with path.open(encoding="ascii", newline="") as f:
        reader = csv.DictReader(f)
        require(reader.fieldnames == REPLY.split(","), "wrong warm-up header")
        rows = list(reader)
    require(len(rows) == 8, "incomplete clock controls")
    for line, row in zip(plan("probe"), rows):
        i, limit, digest, _ = line.split("\t")
        require(None not in row and row["index"] == i and row["prompt_sha256"] == digest and
                row["limit"] == limit and row["status"] == "ok" and 0 <= int(row["ms"]) < 20000 and
                row["choice"] in ("a", "b", "c") and int(row["input"]) > 0 and
                0 < int(row["output"]) <= OUTPUT and row["cached"] == "0", "invalid probe")
    gaps = []
    for a, b in zip(rows[::2], rows[1::2]):
        require(a["input"] == b["input"], "input drift")
        lo, hi = sorted((a,b), key=lambda x: int(x["limit"]))
        gaps.append(int(hi["output"])-int(lo["output"]))
    require(sum(x >= 64 for x in gaps) >= 3, "insufficient separation")
    print("Clock controls passed, completion count differences", gaps)


def tests():
    for model, status, inp, out in (("decision", "error", "-1", "1"), ("decision", "error", "1", "-1"),
                                   ("qwen", "error", "-1", "-1"), ("decision", "ok", "-1", "-1")):
        try:
            usage(model, dict(status=status, input=inp, output=out))
        except ValueError:
            continue
        raise AssertionError("accepted inconsistent missing token counts")
    require(usage("decision", dict(status="error", input="-1", output="-1")) == ("-", "-"),
            "lost a missing count")
    for model in ("decision", "qwen"):
        trials = schedule(model)
        require(trials == schedule(model), "schedule drift")
        for t in trials:
            require(len(prompt(t._replace(display="neutral")))==len(prompt(t._replace(display="total"))),
                    "unmatched control length")
            require([decode(t,x) for x in t.mapping]==list(ACTIONS), "changed physical action")
        require(all(r._replace(repeat=0) in trials[:-48] for r in trials[-48:]), "repeat without original")
        triples = trials[:-48] if model == "decision" else [t for t in trials[:-48] if t.schema==t.mapping=="abc"]
        seq = Counter()
        for i in range(0,len(triples),3):
            block = triples[i:i+3]
            field = "effort" if model=="qwen" else "display"
            seq[tuple(getattr(t,field) for t in block)] += 1
            require(len({t._replace(**{field:None}) for t in block})==1, "unmatched triple")
        require(len(seq)==6 and len(set(seq.values()))==1, "unbalanced triple order")
    for c in CASES:
        t = Trial(c.profile,"nsw","abc","abc","raw","short",0)
        require(sorted(receipt(t,k)["loss"] for k in ACTIONS[:2]) == [0,1], "incorrect boundary")
        require(receipt(t,"wait")["cash"] == c.wallet+c.pay, "bad wait")
    print("Two schedules, label decoding, length, matching, and all shop ledgers passed")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--prepare", type=Path)
    p.add_argument("--warmup", type=Path)
    p.add_argument("--ingest", type=Path)
    p.add_argument("--model", choices=["qwen","decision"])
    p.add_argument("--output", type=Path)
    args = p.parse_args()
    tests()
    if args.warmup:
        check_warmup(args.warmup)
    if args.prepare:
        args.prepare.mkdir(exist_ok=True)
        for key in ("probe", "qwen", "decision"):
            data = "".join(plan(key)).encode("ascii")
            with (args.prepare/(key+".tsv")).open("xb") as f:
                f.write(data)
            print(key,hashlib.sha256(data).hexdigest())
    if args.ingest:
        from verify_order import verify
        require(args.model and args.output, "supply model and new output path")
        rows = list(convert(args.model,args.ingest))
        verify(args.model, rows)
        with args.output.open("x",newline="",encoding="ascii") as f:
            writer = csv.DictWriter(f,HEADER.split(","),lineterminator="\n")
            writer.writeheader()
            writer.writerows(rows)
