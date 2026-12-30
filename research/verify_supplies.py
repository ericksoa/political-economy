"""Check the published aggregate supply traces with Python 3. No game or model needed."""
from pathlib import Path
import csv
import sys


def require(condition, message):
    if not condition:
        raise ValueError(message)


def check_row(record):
    trial, arm = record["trial"], record["arm"]
    tag = f"{trial}/{arm}"
    require(arm in ("visit", "deny") and trial, "Unknown arm or missing study")
    nums = {k: int(v) if v else None for k, v in record.items()
            if k not in ("trial", "arm", "merchant", "item", "outcome")}
    opening, credited, closing = (nums[k] for k in ("opening", "credited", "closing"))
    require(credited > opening >= 0, f"{tag} invalid checkout")
    require(nums["debit"] > 0 and nums["stock_out"] > 0 and nums["request"] > 0,
            f"{tag} invalid original purchase")
    require(all(nums[k] in (0, 1) for k in ("large_drop", "at_opening", "complete", "restricted")),
            f"{tag} invalid evidence flag")
    require(all(nums[k] is not None and nums[k] >= 0 for k in ("gaps", "rises", "behavior", "other")),
            f"{tag} missing or negative accounting count")
    if nums["gaps"] or not nums["complete"]:
        return "incomplete"
    require(nums["at180"] == closing, f"{tag} closing checkpoint differs")
    require(credited + nums["rises"] - nums["behavior"] - nums["other"] == closing,
            f"{tag} resource accounting residual")
    require(0 <= nums["fits"] <= nums["drops"] <= nums["behavior"], f"{tag} invalid count")
    if nums["mark"] is None:
        return "no mark"
    require(0 <= nums["mark"] - nums["paid"] <= 32768, f"{tag} mark outside window")
    require(0 <= nums["post_fits"] <= nums["post_count"] <= nums["drops"] and
            nums["post_fits"] <= nums["fits"] and
            nums["post_count"] <= nums["post_falls"] <= nums["behavior"], f"{tag} invalid subset")
    if not nums["rises"] and not nums["other"]:
        checkpoints = [credited] + [nums["at" + t] for t in ("30", "60", "120", "180")]
        require(all(x is not None for x in checkpoints) and checkpoints == sorted(checkpoints, reverse=True),
                f"{tag} missing or increasing checkpoint")
        require(nums["at_mark"] - nums["post_falls"] == closing,
                f"{tag} post-event residual")
    seen = 0
    previous_level = nums["at_mark"]
    last = nums["mark"]
    for i in range(1, 4):
        when, before, after, daily = (nums[f"{key}{i}"] for key in ("frame", "before", "after", "daily"))
        if when is None:
            require(i > nums["post_count"] and before is after is daily is None, f"{tag} missing drop")
            continue
        require(last <= when <= nums["paid"] + 32768 and before > after, f"{tag} invalid example")
        require(i <= nums["post_count"], f"{tag} extra example")
        if not nums["rises"] and not nums["other"]:
            require(previous_level == before and after >= closing, f"{tag} broken drop sequence")
        previous_level = after
        last = when
        seen += int(256 * (before - after) == daily)
    require(seen <= nums["post_fits"] <= seen + max(0, nums["post_count"] - 3),
            f"{tag} rate examples inconsistent")
    expected = "visited" if arm == "visit" else "failed"
    if record["outcome"] != expected or nums["restricted"] != int(arm == "deny"):
        return "no clean outcome"
    if nums["rises"] or nums["large_drop"] or nums["at_opening"] or closing <= opening:
        return "mixed or reversed"
    if nums["post_fits"] < 3 or nums["post_falls"] <= opening:
        return "insufficient subsequent use"
    return "pool draw supported"


def main(path):
    trials = {}
    with path.open(newline="", encoding="utf-8") as stream:
        for record in csv.DictReader(stream):
            trial, arm, item = (record[k] for k in ("trial", "arm", "item"))
            require(arm not in trials.setdefault(trial, {}), "Repeated row")
            result = check_row(record)
            trials[trial][arm] = (item, result, int(record["paid"]), int(record["mark"] or 0), record["merchant"])
            print(trial, arm, item, result)
    require(trials, "No readings")
    for name, arms in trials.items():
        require(set(arms) == {"visit", "deny"}, f"{name} missing arm")
        require(arms["visit"][0] == arms["deny"][0], f"{name} different products")
        require(arms["visit"][4] and arms["visit"][4] == arms["deny"][4], f"{name} different merchants")
        require(0 < arms["visit"][3] < arms["deny"][2], f"{name} reference not observed first")
        print(name, "paired evidence" if all(v[1] == "pool draw supported" for v in arms.values())
              else "inconclusive pair")
    print("This checks aggregate accounting and reported examples. It cannot identify an item or check hidden events.")


if __name__ == "__main__":
    main(Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).with_name("supplies.csv"))
