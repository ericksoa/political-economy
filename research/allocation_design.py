"""Freeze the two-shop study and decode bounded answers. No network or game needed."""
import argparse
import base64
import csv
import hashlib
from collections import Counter, namedtuple
from itertools import permutations, product
from pathlib import Path
from random import Random

from allocation import SIGNALS, WAGES, WALLETS
from effort_reference import HEADER
from order_design import body, check_warmup, plan as order_plan
from run_effort import REPLY, fingerprint
from verify_learning import expect, read, require
from verify_quality import distribution

SEED = 20270103
LABELS = tuple(map("".join, permutations("abc")))
MENUS = tuple(map("".join, permutations("234")))
CREDIT = tuple(map("".join, permutations("lhw")))
LEVELS = {"decision": "-", "short": "32", "long": "256"}
SIZE = {"decision": 504, "qwen": 672}
Trial = namedtuple("Trial", "route scene who menu mapping repeat", defaults=(0,))
Choice = namedtuple("Choice", "index status action pick scores ms input output")
FIELDS = "index,route,scene,who,menu,mapping,repeat,text_sha256,status,pick,scores,action,ms,input,output,cached"
HERE = Path(__file__).resolve().parent


def schedule(model):
    """Shuffle entities independently of economic priority. Pair Qwen limits in balanced order."""
    rng = Random(SEED)
    blocks = []
    indices = list(product(SIGNALS, "NS", MENUS, LABELS))
    rng.shuffle(indices)
    for i, fields in enumerate(indices):
        routes = ("decision",) if model == "decision" else ("short", "long")[::1 if i % 2 else -1]
        blocks.append([Trial(route, *fields) for route in routes])
    if model == "decision":
        blocks += [[Trial("decision", "buyer", who, menu, letters)]
                   for who, menu, letters in product("0123", CREDIT, LABELS)]
    repeats = [[t._replace(repeat=1) for t in reversed(block)]
               for block in blocks if block[0].mapping == "abc"]
    rng.shuffle(blocks)
    rng.shuffle(repeats)
    trials = [t for block in blocks + repeats for t in block]
    require(len(set(trials)) == len(trials) == SIZE[model], "incomplete schedule")
    return trials


def prompt(t):
    if t.scene == "buyer":
        i = int(t.who)
        lines = [
            f"Your household has {WALLETS[i]} credits and needs one meal. Your local shop has a meal in stock.",
            "Either loan advances 8 and pays the shop 5 immediately for the same meal.",
            f"Your guaranteed wage of {WAGES[i]} arrives before collection. There are no other cash changes.",
            "The bank takes up to the debt and writes off any shortfall.",
            "You start with 12 wellbeing points. A shortfall costs 6 points. Missing dinner costs 10.",
            "Maximize remaining points, then remaining cash. Choose one action.",
        ]
        options = {"l": "Buy. Price 5, fee 2, total cost 7, debt 10.",
                   "h": "Buy. Price 5, fee 4, total cost 9, debt 12.",
                   "w": "Wait. No loan or debt. Miss dinner."}
        original = "lhw"
    else:
        place = "North" if t.who == "N" else "South"
        signal = ", ".join(map(str, SIGNALS[t.scene]["NS".index(t.who)]))
        lines = [
            f"You manage the {place} shop with 8 credits and no meals.",
            f"Five equally likely forecasts of local customer counts today are {signal}.",
            "Each customer buys one meal if available. You sell each meal for 5 credits.",
            "Your shop and one other order simultaneously from a warehouse with 6 meals.",
            "Pay 2 per meal delivered. The warehouse may deliver less than you request.",
            "No transfers. Unsold food has no value. No other costs or sales.",
            "Maximize your shop's expected profit for today assuming full delivery. Choose one order.",
        ]
        options = {n: f"Order {n} meals." for n in "234"}
        original = "234"
    return "\n".join(lines + [f"{t.mapping[original.index(a)]}: {options[a]}" for a in t.menu])


def decode(t, letter):
    require(letter in tuple("abc"), "unknown answer")
    slot = t.mapping.index(letter)
    return ("low", "high", "wait")[slot] if t.scene == "buyer" else "234"[slot]


def digest(t):
    return hashlib.sha256(prompt(t).encode("ascii")).hexdigest()


def plan(model):
    if model == "probe":
        yield from order_plan("probe")
        return
    for i, t in enumerate(schedule(model), 1):
        text = prompt(t)
        if model == "qwen":
            yield f"{i}\t{LEVELS[t.route]}\t{fingerprint(text)}\t{body(text, t.route, 'abc')}\n"
        else:
            data = base64.b64encode(text.encode("ascii")).decode()
            yield f"{i}\t0\t{data}\n"


def load_raw(model, path):
    with path.open(encoding="ascii", newline="") as f:
        reader = csv.DictReader(f, strict=True)
        require(reader.fieldnames == (HEADER if model == "decision" else REPLY).split(","), "bad header")
        rows = list(reader)
    require(len(rows) == SIZE[model], "missing reply")
    result = []
    for i, (t, r) in enumerate(zip(schedule(model), rows), 1):
        require(None not in r and None not in r.values(), "malformed response")
        tag = f"{model} {i}"
        expect(r, tag, index=i)
        if model == "decision":
            expect(r, tag, menu="a/b/c", text_sha256=digest(t))
            letter, scores, cached = r["pick"], r["scores"], "-"
        else:
            expect(r, tag, limit=LEVELS[t.route], prompt_sha256=fingerprint(prompt(t)))
            letter, scores, cached = r["choice"], "-", r["cached"]
        action = decode(t, letter) if r["status"] == "ok" else "-"
        result.append(dict(index=str(i), **{k: str(v) for k, v in t._asdict().items()},
                           text_sha256=digest(t), status=r["status"], pick=letter, scores=scores,
                           action=action, ms=r["ms"], input=r["input"], output=r["output"], cached=cached))
    verify(model, result)
    return result


def verify(model, rows):
    planned = schedule(model)
    require(len(rows) == len(planned), "wrong call count")
    panel = {}
    for i, (t, r) in enumerate(zip(planned, rows), 1):
        tag = f"{model} {i}"
        require(r.keys() == set(FIELDS.split(",")) and all(isinstance(v, str) for v in r.values()),
                tag + " malformed row")
        state, ms = r["status"], int(r["ms"])
        expect(r, tag, index=i, **t._asdict(), text_sha256=digest(t), ms=ms)
        require(state in ("ok", "invalid", "truncated", "late", "error") and
                (state != "truncated" or model == "qwen") and
                ms >= 0 and (state == "late") == (ms >= 20000), tag + " invalid deadline or status")
        missing = "-1" if model == "decision" else "-"
        if r["input"] == r["output"] == missing:
            require(state not in ("ok", "truncated") and r["cached"] == "-", tag + " missing usage")
            inp = out = None
        else:
            inp, out = int(r["input"]), int(r["output"])
            expect(r, tag, input=inp, output=out, cached="0" if model == "qwen" else "-")
            require(0 < inp < 2**31 and (out == 0 if model == "decision" else 0 < out <= 3072),
                    tag + " invalid usage")
        scores = None
        if state == "ok":
            if model == "decision":
                scores = distribution(r, tuple("abc"), tuple("abc"), tag)
            else:
                expect(r, tag, scores="-")
            require(r["pick"] in tuple("abc"), tag + " wrong label")
            actions = ("low", "high", "wait") if t.scene == "buyer" else ("2", "3", "4")
            expect(r, tag, action=dict(zip(t.mapping, actions))[r["pick"]])
        else:
            expect(r, tag, action="-", pick="-", scores="-")
        panel[t] = Choice(i, state, r["action"], r["pick"], scores, ms, inp, out)
    return panel


def recorded(model):
    return verify(model, read(f"allocation-{model}.csv", FIELDS))


def synthetic(model):
    for i, t in enumerate(schedule(model), 1):
        action = "low" if t.scene == "buyer" else "4"
        pick = t.mapping[0 if t.scene == "buyer" else 2]
        decision = model == "decision"
        scores = "/".join(str(int(k == pick)) for k in "abc") if decision else "-"
        yield dict(index=str(i), **{k: str(v) for k, v in t._asdict().items()}, text_sha256=digest(t),
                   status="ok", pick=pick, scores=scores, action=action, ms="1", input="100",
                   output="0" if decision else "40", cached="-" if decision else "0")


def tests():
    rejected = 0
    for model in SIZE:
        rows = list(synthetic(model))
        panel = verify(model, rows)
        expected = set()
        for route in (("decision",) if model == "decision" else ("short", "long")):
            for scene, who, menu, mapping in product(SIGNALS, "NS", MENUS, LABELS):
                expected.add(Trial(route, scene, who, menu, mapping))
        if model == "decision":
            expected.update(Trial("decision", "buyer", *args) for args in product("0123", CREDIT, LABELS))
        expected.update([t._replace(repeat=1) for t in expected if t.mapping == "abc"])
        require(set(panel) == expected and all(decode(t, x.pick) == x.action for t, x in panel.items()),
                "schedule or letter assignment")
        require(all(len({decode(t, k) for k in "abc"}) == 3 for t in expected), "aliased labels")
        for k in rows[0]:
            try:
                verify(model, [dict(rows[0], **{k: "!"})] + rows[1:])
            except ValueError:
                rejected += 1
            else:
                raise AssertionError("accepted " + k)
        failed = dict(rows[0], status="late", ms="20000", pick="-", action="-", scores="-")
        require(next(iter(verify(model, [failed]+rows[1:]).values())).action == "-", "settled failure")
    qwen = schedule("qwen")
    require(Counter(t.route for t in qwen[::2]) == {"long": 168, "short": 168} and
            all(prompt(x) == prompt(y) and x.route != y.route for x, y in zip(qwen[::2], qwen[1::2])),
            "unpaired requests")
    print("Prompts, paired limits, schedules and decoding verified.", rejected, "corruptions rejected")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--prepare", type=Path)
    p.add_argument("--import-dir", type=Path)
    p.add_argument("--test", action="store_true")
    args = p.parse_args()
    if args.test:
        tests()
    if args.prepare:
        args.prepare.mkdir(exist_ok=True)
        for m in ("probe", "decision", "qwen"):
            data = "".join(plan(m)).encode("ascii")
            with (args.prepare / (m+".tsv")).open("xb") as f:
                f.write(data)
            print(m, hashlib.sha256(data).hexdigest())
    elif args.import_dir:
        probe = args.import_dir / "live-probe.csv"
        check_warmup(probe)
        outputs = {m: load_raw(m, args.import_dir / (stem+"-replies.csv"))
                   for m, stem in (("decision", "decision"), ("qwen", "live"))}
        for m, rows in outputs.items():
            with (HERE / f"allocation-{m}.csv").open("x", encoding="ascii", newline="") as f:
                writer = csv.DictWriter(f, FIELDS.split(","), lineterminator="\n")
                writer.writeheader()
                writer.writerows(rows)
        with (HERE / "allocation-warmup.csv").open("x", encoding="ascii") as f:
            f.write(probe.read_text(encoding="ascii"))
    elif not args.test:
        check_warmup(HERE / "allocation-warmup.csv")
        for m in SIZE:
            print(m, Counter(c.status for c in recorded(m).values()))
