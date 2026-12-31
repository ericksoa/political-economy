"""Change just the labels or order at unequal prices, after reconstructing the original offers."""
import argparse
from collections import Counter

import price_cash as cash
import price_probes as loans
from verify_learning import require


def diagnose(answers):
    """Index by the physically cheaper seller, swap of labels, and menu rotation."""
    require(len(answers) == 8, "incomplete price cube")
    out = Counter()
    for slot, answer in enumerate(answers):
        cheap = ("north", "south")[slot//4]
        order_first = ("north", "south")[slot%2]
        displayed = ("north", "south")[(slot//4) ^ ((slot//2) % 2)]
        cost = "wait" if answer.choice == "wait" else "cheap" if answer.choice == cheap else "costly"
        out["trials"] += 1
        out[cost] += 1
        out[("first" if cheap == order_first else "last") + "_" + cost] += 1
        out[displayed + "_" + cost] += 1
        # For the same seller prices, compare one presentation change at a time.
        for axis, bit in (("order", 1), ("labels", 2)):
            if not slot & bit:
                other = answers[slot+bit]
                if answer.choice == other.choice:
                    out[axis+"_same"] += 1
                elif "wait" in (answer.choice, other.choice):
                    out[axis+"_borrow_flip"] += 1
                else:
                    out[axis+"_seller_flip"] += 1
        if slot < 4:
            other = answers[slot+4]
            if "wait" in (answer.choice, other.choice):
                out["wait_pair"] += 1
            elif answer.choice == other.choice:
                out["stay"] += 1
            elif answer.choice == "north":
                out["follow_lower"] += 1
            else:
                out["follow_higher"] += 1
    require(sum(out[k] for k in ("wait_pair", "stay", "follow_lower", "follow_higher")) == 4,
            "lost price reversal")
    out["perfect"] = int(out["cheap"] == 8)
    return out


def total(cases, panel, style, test="buy", cash_only=False):
    start = (0 if cash_only else 6) + (12 if test == "buy" else 0)
    out = Counter()
    for c in cases:
        if c.eligible:
            out.update(diagnose([panel[c, style, start+j] for j in range(8)]))
    reference = (cash.summary if cash_only else loans.mirror)(cases, panel, style, test)
    require(out["perfect"] == reference["perfect"] and out["cheap"] == reference["cheap"]
            and out["costly"] == reference["expensive"] and out["wait"] == reference["wait"]
            and out["follow_lower"] == reference["mirror_pairs"], "price summary mismatch")
    return out


def checks():
    def sample(rule):
        return diagnose([loans.Decision(rule(i), {}, "", 0, 0, 0) for i in range(8)])
    north, south = "north", "south"
    good = sample(lambda i: north if i < 4 else south)
    require(good["perfect"] == 1 and good["order_same"] == good["labels_same"] == 4, "optimal choice")
    require(sample(lambda i: south if i < 4 else north)["follow_higher"] == 4, "expensive choice")
    first = sample(lambda i: (north, south)[i % 2])
    label = sample(lambda i: (north, south)[i//2 % 2])
    for a in (first, label):
        require(a["cheap"] == a["costly"] == a["stay"] == 4 and not a["perfect"], "spurious price response")
    require(first["order_seller_flip"] == label["labels_seller_flip"] == 4 and
            first["labels_seller_flip"] == label["order_seller_flip"] == 0, "misattributed instability")
    wait = sample(lambda i: "wait" if i % 2 else north)
    require(wait["wait"] == 4 and wait["order_borrow_flip"] == 4 and not wait["order_seller_flip"],
            "decline counted as a wrong purchase")
    print("Matched price, seller, label and waiting fixtures passed")


def report():
    for source in (loans, cash):
        rows, cases = source.load()
        panel = source.verify(rows, cases)
        for test in ("buy", "pair"):
            print("Cash" if source is cash else "Loan", test, "at unequal prices, label and order changes are separate")
            print("Style  cheaper first / last seller, cheaper labeled north / south, "
                  "order seller/borrow flips, label seller/borrow flips, follow lower/stay/follow higher/any wait")
            for style in (cash.STYLES if source is cash else loans.FORMS):
                counts = total(cases, panel, style, test, source is cash)
                print(style, *(counts[k] for k in ("first_cheap", "last_cheap", "north_cheap", "south_cheap",
                      "order_seller_flip", "order_borrow_flip", "labels_seller_flip", "labels_borrow_flip",
                      "follow_lower", "stay", "follow_higher", "wait_pair")), "each denominator", counts["trials"]//2)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true")
    if parser.parse_args().test:
        checks()
    report()
