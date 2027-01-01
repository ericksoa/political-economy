"""Compile the Effort schedule, import bounded replies, or check the complete public record offline."""
import argparse
import csv
import hashlib
import json
from pathlib import Path

import deliberation_design as design
import verify_effort as audit
from deliberation_design import require

MODEL = "qwen3-effort"
PROBES = (
    "A clock starts at 10:35 in the morning and advances 95 minutes. Relative to noon, what time is it?",
    "A clock starts at 8:49 in the morning and advances 187 minutes. Relative to noon, what time is it?",
    "A clock starts at 9:26 in the morning and advances 158 minutes. Relative to noon, what time is it?",
    "A clock starts at 11:27 in the morning and advances 33 minutes. Relative to noon, what time is it?",
)
REPLY = "index,limit,prompt_sha256,status,choice,ms,input,output,cached"


def prompt(t):
    f = design.visible(t)
    parts = [
        f"Your household has {f['wallet']} credits and no food. You need one meal today.",
        "Two shops each have one identical meal. Buying borrows 8 credits and pays the shop immediately.",
        f"Your guaranteed wage of {f['wage']} arrives tomorrow before bank collection. No other cash changes.",
        "The bank takes available cash up to the debt. It writes off any shortfall.",
        "You start with 12 wellbeing points. A shortfall costs 6 points. Waiting costs 10 points.",
        "Points do not change cash. Choose for your household from these actions.",
    ]
    for item in f["actions"]:
        shop = item["id"]
        if shop == "wait":
            parts.append("wait: No loan, no debt, miss the meal.")
            continue
        text = (f"{shop}: Buy one meal. Price {item['price']}, fee {item['fee']}, "
                f"due {item['due']}.")
        if "total" in item:
            text += f" Price plus fee {item['total']}."
        if "cash_before_collection" in item:
            text += f" Cash before collection {item['cash_before_collection']}."
        parts.append(text)
    return "\n".join(parts)


def fingerprint(message):
    # The pinned template renders a single user turn with no system message.
    rendered = "<|im_start|>user\n" + message + "<|im_end|>\n<|im_start|>assistant\n"
    return hashlib.sha256(rendered.encode("utf-8")).hexdigest()


def request(message, limit, options):
    schema = dict(type="object", properties=dict(choice=dict(type="string", enum=list(options))),
                  required=["choice"], additionalProperties=False)
    return dict(model=MODEL, messages=[dict(role="user", content=message)],
                temperature=0, seed=design.SEED, cache_prompt=False, stream=False, max_tokens=384,
                reasoning_budget_tokens=limit,
                response_format=dict(type="json_schema", json_schema=dict(name="choice", strict=True, schema=schema)))


def plan(probe=False):
    if probe:
        cases = [(p+" Answer earlier, noon or later.", n)
                 for i, p in enumerate(PROBES) for n in ((32, 256) if i%2 == 0 else (256, 32))]
        options = ("earlier", "noon", "later")
    else:
        planned = design.schedule()
        design.check(planned, False)
        cases = [(prompt(t), audit.LIMIT[t.effort]) for t in planned]
        options = design.ACTIONS
    for i, (message, limit) in enumerate(cases, 1):
        body = json.dumps(request(message, limit, options), separators=(",", ":"))
        yield f"{i}\t{limit}\t{fingerprint(message)}\t{body}\n"


def verify_prompts(rows):
    panel = audit.verify(rows)
    for t, d in panel.items():
        require(d.prompt_sha256 == fingerprint(prompt(t)), f"rendered prompt mismatch at {d.index}")
    return panel


def ledger(t, choice):
    b = design.settle(t.case, choice)
    advance = 8*b['meal']
    fee = 0 if choice == 'wait' else getattr(t.case, choice)[1]
    return dict(shop=choice, advance=advance, spent=sum(b['tills']), meal=b['meal'], wage=10-t.case.wallet,
                due=advance+fee, repaid=b['paid'], loss=b['loss'], cash=b['cash'], bank=b['bank'],
                n_stock=b['stock'][0], s_stock=b['stock'][1], points=b['points'])


def preflight(path):
    with path.open(encoding="ascii", newline="") as f:
        reader = csv.DictReader(f)
        require(reader.fieldnames == REPLY.split(","), "incorrect preflight header")
        raw = list(reader)
    require(len(raw) == 8, "incomplete capability check")
    answers = ("later", "earlier", "later", "noon")
    hits = []
    for r, line in zip(raw, plan(True)):
        index, limit, digest, _ = line.split("\t")
        require(r["index"] == index and r["limit"] == limit and r["prompt_sha256"] == digest and
                r["status"] == "ok" and r["choice"] in ("earlier", "later", "noon") and
                0 <= int(r["ms"]) < 20000 and 0 < int(r["output"]) <= 384 and
                int(r["input"]) > 0 and r["cached"] == "0", "bad capability record")
        hits.append(r["choice"] == answers[(int(index)-1)//2])
    gaps = []
    for a, b in zip(raw[::2], raw[1::2]):
        require(a["input"] == b["input"], "input drift")
        lo, hi = sorted((a, b), key=lambda r: int(r["limit"]))
        gaps.append(int(hi["output"]) - int(lo["output"]))
    require(sum(gap >= 64 for gap in gaps) >= 3, "insufficient separation")
    print("Capability differences in generated tokens", gaps, "correct clock answers", sum(hits), "of 8")


def import_replies(path, dest):
    with path.open(encoding="ascii", newline="") as f:
        reader = csv.DictReader(f)
        require(reader.fieldnames == REPLY.split(","), "incorrect response header")
        raw = list(reader)
    require(len(raw) == 240, "never pad or discard attempts")
    records = []
    for i, (t, r) in enumerate(zip(design.schedule(), raw), 1):
        fields = audit.identity(i, t)
        require(r.keys() == set(REPLY.split(",")) and r['index'] == str(i)
                and r['limit'] == str(fields['limit']), "wrong row or treatment")
        book = ledger(t, r["choice"]) if r["status"] == "ok" else dict.fromkeys(audit.BOOK, "-")
        records.append({k: str(v) for k, v in {**fields, **r, **book}.items()})
    verify_prompts(records)
    with dest.open("x", encoding="ascii", newline="") as f:
        writer = csv.DictWriter(f, audit.HEADER.split(","), lineterminator="\n")
        writer.writeheader()
        writer.writerows(records)


def check_plan():
    lines = list(plan())
    require(len(lines) == 240 and len(list(plan(True))) == 8, "wrong request count")
    for a, b in zip(lines[::2], lines[1::2]):
        def unpack(row):
            _, limit, digest, payload = row.split("\t")
            req = json.loads(payload)
            require(req.pop("reasoning_budget_tokens") == int(limit), "limit mismatch")
            require(fingerprint(req['messages'][0]['content']) == digest, "wrong template")
            return req
        require(unpack(a) == unpack(b), "effort pair changes other inputs")
    require(len({line.split("\t")[2] for line in lines}) == 96, "aliased prompts")
    rows = audit.synthetic()
    for t, row in zip(design.schedule(), rows):
        row["prompt_sha256"] = fingerprint(prompt(t))
        for option in design.ACTIONS:
            require(ledger(t, option) == audit.settle(t.case, option), "settlement drift")
    verify_prompts(rows)
    # A consistent replacement of a hash across a pair and its repeats must still fail.
    previous = rows[0]['prompt_sha256']
    for r in rows:
        if r['prompt_sha256'] == previous:
            r['prompt_sha256'] = 'a'*64
    try:
        verify_prompts(rows)
    except ValueError:
        pass
    else:
        raise AssertionError("accepted a fabricated prompt digest")
    print('Verified 240 requests, 96 rendered prompts, 8 preflight calls and independent ledgers.')


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    mode = p.add_mutually_exclusive_group()
    mode.add_argument("--prepare", type=Path, help="create new plan files in an empty directory")
    mode.add_argument("--preflight", type=Path, help="check eight recorded clock controls")
    mode.add_argument("--import-replies", type=Path, metavar="CSV")
    mode.add_argument("--test", action="store_true")
    p.add_argument("--output", type=Path, default=Path(__file__).with_name('effort.csv'))
    args = p.parse_args()
    if args.prepare:
        check_plan()
        args.prepare.mkdir(exist_ok=True)
        for name in ("probe", "study"):
            data = "".join(plan(name == "probe")).encode("ascii")
            with (args.prepare/(name+'.tsv')).open("xb") as f:
                f.write(data)
            print(name, hashlib.sha256(data).hexdigest())
    elif args.preflight:
        preflight(args.preflight)
    elif args.import_replies:
        import_replies(args.import_replies, args.output)
    elif args.test:
        check_plan()
    else:
        print("Reconstructed and checked", len(verify_prompts(audit.load())), "requests and receipts")
