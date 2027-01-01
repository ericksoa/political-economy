"""Measure presentation sensitivity on matched offers, with both serving routes kept separate."""
import argparse
from collections import Counter, defaultdict
from itertools import combinations
from math import ceil
from statistics import median

import verify_order as audit
from effort_results import settlement, timing, transitions
from verify_order import ACTIONS, DISPLAYS, LABELS, MENUS, Trial, require, terms


def grid(panel, model, display="raw"):
    """The full crossing excludes the additional Qwen fixed-label panel and all repeats."""
    require(model in audit.MODELS and (model == "decision" or display == "raw"), "unavailable diagnostic grid")
    effort = "short" if model == "qwen" else "scorer"
    group = {t: d for t, d in panel.items() if t.display == display and t.effort == effort and not t.repeat}
    require(len(group) == 1728, "incomplete diagnostic grid")
    return group


def fixed(panel, effort, display="raw", repeat=0):
    return {t: panel[t] for j in range(8) for m in MENUS
            for t in [Trial(j, m, "abc", "abc", display, effort, repeat)]}


def compare(panel, group, **change):
    pairs = [(d, panel[t._replace(**change)]) for t, d in group.items()]
    result = transitions(pairs)
    scored = [(a, b) for a, b in pairs if a.scores and b.scores]
    result.update(score_pairs=len(scored), score_changes=sum(a.scores != b.scores for a, b in scored))
    return result


def primary(panel, model):
    if model == "qwen":
        short = fixed(panel, "short")
        return {level: compare(panel, short, effort=level) for level in ("long", "natural")}
    require(model == "decision", "unknown route")
    return {"total": compare(panel, grid(panel, model, "neutral"), display="total")}


def groups(group, axis):
    grouped = defaultdict(list)
    for t, d in group.items():
        grouped[t._replace(**{axis: None})].append(d)
    require(len(grouped) == 288 and all(len(v) == 6 for v in grouped.values()), "missing six-way crossing")
    return grouped


def invariance(panel, model, display="raw"):
    """Incomplete groups cannot establish invariance. Count actual switches only on valid pairs."""
    group = grid(panel, model, display)
    out = {}
    for axis in ("menu", "mapping", "schema"):
        counts = Counter(groups=0, complete=0, invariant=0, changed=0, incomplete=0,
                         valid_pairs=0, switches=0, buy_wait=0, seller=0)
        for cells in groups(group, axis).values():
            valid = [d.choice for d in cells if d.status == "ok"]
            counts["groups"] += 1
            if len(valid) < 6:
                counts["incomplete"] += 1
            else:
                counts["complete"] += 1
                counts["invariant" if len(set(valid)) == 1 else "changed"] += 1
            for a, b in combinations(valid, 2):
                counts["valid_pairs"] += 1
                if a != b:
                    counts["switches"] += 1
                    counts["buy_wait" if "wait" in (a, b) else "seller"] += 1
        out[axis] = counts
    return out


def mirror(t):
    """Exchange physical shop names. Keep the label and position attached to each financial offer."""
    return t._replace(profile=t.profile ^ 1, menu=t.menu.translate(str.maketrans("ns", "sn")),
                      mapping=t.mapping[1]+t.mapping[0]+t.mapping[2])


def position(t, choice):
    i = ACTIONS.index(choice)
    label = t.mapping[i]
    return t.menu.index("nsw"[i])+1, label, t.schema.index(label)+1


def sticker(t, choice):
    if choice == "wait":
        return "wait"
    return "low" if ACTIONS.index(choice) == t.profile % 2 else "high"


def orientation(panel, model, display="raw"):
    group = grid(panel, model, display)
    pairs = [(t, d, mirror(t), group[mirror(t)]) for t, d in group.items() if t.profile % 2 == 0]
    counts = transitions((a, b) for t, a, u, b in pairs)
    moves = Counter((sticker(t, a.choice), sticker(u, b.choice)) for t, a, u, b in pairs
                    if a.status == b.status == "ok")
    require(sum(moves.values()) == counts["valid_pairs"] and len(pairs) == 864, "missing offer mirror")
    changed = sum(n for (x, y), n in moves.items() if x != y)
    return dict(n=len(pairs), valid_pairs=sum(moves.values()), changes=changed,
                invariant=sum(moves.values())-changed, failures=len(pairs)-sum(moves.values()), moves=moves,
                gains=counts["gains"], losses=counts["losses"], delta=counts["delta"])


def exposures(group):
    """Each action is available once per trial. Distinguish valid picks from assigned opportunities."""
    out = defaultdict(Counter)
    for t, d in group.items():
        for choice in ACTIONS:
            for axis, value in zip(("menu", "label", "schema"), position(t, choice)):
                card = out[axis, value, choice]
                card["offered"] += 1
                card["valid"] += d.status == "ok"
                card["picked"] += d.choice == choice
    return dict(out)


def winner(decisions):
    """A tie or any failure leaves the hypothetical six-call policy unresolved."""
    require(len(decisions) == 6, "missing menu orders")
    if any(d.status != "ok" for d in decisions):
        return "incomplete"
    votes = Counter(d.choice for d in decisions)
    top = [a for a in votes if votes[a] == max(votes.values())]
    return top[0] if len(top) == 1 else "tie"


def plurality(panel, model, display="raw"):
    group = grid(panel, model, display)
    counts = Counter(groups=0, full=0, default=0, wait=0, tie=0, incomplete=0)
    elapsed = []
    for t, cells in groups(group, "menu").items():
        vote = winner(cells)
        counts["groups"] += 1
        if vote in ("tie", "incomplete", "wait"):
            counts[vote] += 1
        else:
            # Infer the classification from terms alone. No additional checkout is posted.
            wallet, wage, north, south = terms(t.profile)
            charge = sum(north if vote == "north" else south)
            counts["full" if wallet+wage >= charge else "default"] += 1
        elapsed.append(sum(d.ms for d in cells))
    elapsed.sort()
    work = timing(list(group.values()))
    counts.update(calls=len(group), ms=sum(elapsed), p50=median(elapsed), p95=elapsed[ceil(.95*len(elapsed))-1])
    return dict(counts, input=work["input"], output=work["output"], known=work["input_known"])


def show(name, card, detail=False):
    print(f"{name:27} {card['before']} -> {card['after']} full of {card['n']}, "
          f"delta {100*card['delta']:+.2f} pp, gains/losses {card['gains']}/{card['losses']}, "
          f"switches {card['switches']}/{card['valid_pairs']} valid pairs, "
          f"seller {card['seller_switch']}, wait to buy {card['wait_to_buy']}, buy to wait {card['buy_to_wait']}")
    if detail:
        print("  Outcomes", dict(card["outcomes"]), "physical actions or failures", dict(card["actions"]))


def describe(name, group):
    rows = list(group.values())
    card = settlement(rows)
    answers = Counter(d.choice for d in rows)
    ties = sum(list(d.scores.values()).count(max(d.scores.values())) > 1 for d in rows if d.scores)
    print(name, "North/South", answers["north"], answers["south"], "ties", ties, dict(card), timing(rows))


def report(panel, model, detail=False):
    print(model, "all attempts", dict(Counter(d.status for d in panel.values())), timing(list(panel.values())))
    print("Time in ms. Output includes any control and final answer tokens. Missing usage contributes no estimate.")
    for level, card in primary(panel, model).items():
        show("Short to "+level if model == "qwen" else "Neutral to total", card, True)
    base = "short" if model == "qwen" else "scorer"
    original = fixed(panel, base)
    repeated = compare(panel, original, repeat=1)
    show("Raw exact repeat", repeated, True)
    print("Repeated score vectors changed", repeated["score_changes"], "of", repeated["score_pairs"])
    print("Repeated rows are excluded below. Failure contributes zero successes and no settlement.")
    if model == "qwen":
        for display in DISPLAYS:
            short = fixed(panel, "short", display)
            for level in ("short", "long", "natural"):
                group = fixed(panel, level, display)
                describe(f"Fixed {display} {level}", group)
                if level != "short":
                    show("Short to "+level, compare(panel, short, effort=level), detail)
                    if detail:
                        for menu in MENUS:
                            show(menu, compare(panel, {t: d for t, d in short.items() if t.menu == menu},
                                               effort=level))
        for level in ("short", "long", "natural"):
            show(level+" neutral to total", compare(panel, fixed(panel, level, "neutral"), display="total"), detail)
    else:
        for display in ("neutral", "total"):
            show("Raw to "+display, compare(panel, grid(panel, model), display=display), detail)
    for display in (("raw",) if model == "qwen" else DISPLAYS):
        group = grid(panel, model, display)
        describe("Full grid "+display, group)
        for axis, card in invariance(panel, model, display).items():
            print("  Vary only", axis, dict(card))
        print("  Shop-name exchange, by low or high sticker", orientation(panel, model, display))
        print("  Offline plurality, six serial calls per group, no posting", plurality(panel, model, display))
        exposure = exposures(group)
        for axis, values in (("menu", (1, 2, 3)), ("label", "abc"), ("schema", (1, 2, 3))):
            for v in values:
                cards = [exposure[axis, v, k] for k in ACTIONS]
                print(" ", axis, v, "picks N/S/wait", *(x["picked"] for x in cards),
                      "valid/assigned per action", cards[0]["valid"], cards[0]["offered"])
                if detail:
                    print("   ", dict(zip(ACTIONS, map(dict, cards))))
        if detail:
            for j in range(8):
                describe("Profile "+str(j), {t: d for t, d in group.items() if t.profile == j})
    print("Six orders reuse the same offers. Eight related profiles give no independent population estimate.")


def tests():
    for model in audit.MODELS:
        panel = audit.verify(model, audit.synthetic(model))
        for card in primary(panel, model).values():
            require(card["delta"] == .5 and card["losses"] == 0 and
                    card["n"] == (48 if model == "qwen" else 1728), "wrong scripted contrast")
        require(all(v["invariant"] == 288 for v in invariance(panel, model).values()), "unstable price rule")
        require(orientation(panel, model)["invariant"] == 864, "swapped economic offers changed")
        tally = plurality(panel, model)
        require(tally["calls"] == 1728 and tally["full"] == tally["default"] == 144 and
                tally["p50"] == tally["p95"] == 6, "incorrect plurality cost or outcome")
        base = grid(panel, model)
        require(all(mirror(mirror(t)) == t and position(t, "north") == position(mirror(t), "south")
                    for t in base), "mirror changed label or order")
        # A first-action rule should fail every menu invariance check and tie 2:2:2.
        first = {}
        for t, d in base.items():
            action = ACTIONS["nsw".index(t.menu[0])]
            first[t] = d._replace(choice=action)
        stability = invariance(first, model)
        require(stability["menu"]["changed"] == 288 and stability["schema"]["invariant"] == 288 and
                stability["mapping"]["invariant"] == 288 and plurality(first, model)["tie"] == 288,
                "wrong diagnosis of a first-action rule")
        # Selecting 'a' and selecting the schema's first label have distinct signatures.
        for fixed_label in (True, False):
            choices = {t: d._replace(choice=ACTIONS[t.mapping.index("a" if fixed_label else t.schema[0])])
                       for t, d in base.items()}
            metrics = invariance(choices, model)
            require(metrics["menu"]["invariant"] == metrics["mapping"]["changed"] == 288 and
                    metrics["schema"]["changed"] == (0 if fixed_label else 288), "schema and mapping confused")
        north = {t: d._replace(choice="north") for t, d in base.items()}
        require(orientation(north, model)["changes"] == 864, "fixed seller mistaken for fixed terms")
        counts = exposures(base)
        require(all(card["offered"] == card["valid"] == 576 for card in counts.values()), "unequal exposure")
        bad_key = next(iter(base))
        first[bad_key] = first[bad_key]._replace(choice=None, status="error", receipt=None,
                                                 success=False, outcome="error")
        require(plurality(first, model)["incomplete"] == 1 and
                invariance(first, model)["menu"]["valid_pairs"] == 288*15-5, "failure counted as a vote")
        # Remove one successful response. It stays assigned, without any valid action switch.
        target = "long" if model == "qwen" else "total"
        key = next(t for t in panel if (t.effort if model == "qwen" else t.display) == target and
                   t.profile == 0 and t.display == ("raw" if model == "qwen" else "total"))
        panel[key] = first[bad_key]
        card = primary(panel, model)[target]
        require(card["after"] == card["valid_pairs"] == card["n"]-1, "missing answer dropped")
    print("Orientation, action order, plurality, exposure, cost and incomplete comparisons passed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--synthetic", action="store_true", help="use only in-memory controls")
    parser.add_argument("--model", choices=audit.MODELS, help="analyze only this model's export")
    parser.add_argument("--test", action="store_true")
    parser.add_argument("--detail", action="store_true", help="include matrices, profile and position counts")
    args = parser.parse_args()
    if args.test:
        tests()
    if args.synthetic:
        print("Synthetic controls only, no inference")
    for model, panel in audit.records(args.model, args.synthetic).items():
        report(panel, model, args.detail)
