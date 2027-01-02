"""Read-only continuity check for a day-31 to day-60 Crossing Paths checkpoint.

Start from independently audited first-month decisions. Keep that exact replay
state in memory to audit the extension. No scenario code, models or game access.
"""
import argparse
from collections import Counter
import csv
import json
from pathlib import Path

from verify_month import Audit, REFLECTION_DAYS, SLOTS, check, cost, digest, match, parse, seed


def join(base, calls, data, tape, days):
    """Reject splices, forks, counter resets and additional calls in the opening."""
    check(31 <= days <= 60 and len(data["days"]) == days and set(data) == set(base),
          "expected an extended checkpoint through day 31–60")
    check(base["opposite"] is False and data["opposite"] is False, "elected path required")
    for field in ("opening", "roster", "polls"):
        match(data[field], base[field], "original " + field)
    for field in ("days", "events", "receipts", "model_calls"):
        n = len(base[field])
        match(data[field][:n], base[field], "retained " + field)
    match(tape[:len(calls)], calls, "retained model records")
    keys = data["model_calls"]
    check(len(set(keys)) == len(keys) == len(tape), "duplicate or missing requests")


def changes(earlier, later):
    return {k: later[k]-earlier[k] for k in sorted(set(earlier) | set(later))}


def second_network(events, first_contacts, first_help, second_help):
    """Evidence for ongoing relationships, including aid forwarded across the boundary."""
    threads = Counter()
    accepted = set()
    for e in events:
        pair = tuple(sorted((e["actor"], e["other"])))
        if e["kind"] == "message":
            threads[pair] += 1
        if e["kind"] == "exchange" and e["accepted"]:
            accepted.add(pair)
    touched = {side for pair in threads for side in pair}
    # A transfer can be followed by a gift to a third person or a return gift.
    forwarded = [(a[1], b[1]) for a in first_help for b in second_help
                 if a[3] == b[2] and a[2] != b[3]]
    returned = [(a[1], b[1]) for a in first_help for b in second_help
                if a[3] == b[2] and a[2] == b[3]]
    return dict(active_residents=len(touched), retained_pairs=len(first_contacts & set(threads)),
                new_pairs=len(set(threads) - first_contacts), accepted_pairs=len(accepted),
                transfers=len(second_help), cross_month_return_gifts=returned,
                cross_month_forward_gifts=forwarded)


class FollowUp(Audit):
    def extend(self, data, tape, days):
        first_contacts = set(self.threads)
        flows, events = self.b.flows.copy(), self.stats.copy()
        calls, gifts = self.calls, len(self.help)
        tested, flipped = self.masked.copy(), self.flips.copy()
        cut = self.events
        b = self.b
        boundary = dict(receipts=b.n, events=cut, calls=calls, opening_tape_sha256=digest(self.tape),
                        day_30_sha256=digest(self.data), thread_pairs=len(first_contacts),
                        prior_favors=sum(self.gifts.values()), prior_messages=events["message"],
                        prior_missed=b.missed, prior_ate=b.ate, city=b.city, till=b.till,
                        stock=b.stock, wallets=sum(b.money), pantries=sum(b.food),
                        arrears=sum(p["arrears"] for p in self.p.values()))
        # Keep the same private threads, inboxes, favors, profiles and running ledger.
        # Only point the evidence readers at the extended records.
        self.data, self.tape, b.rows = data, tape, data["receipts"]
        self.day = 31
        b.post("season", 360, 600, 1200)
        self.renewal = b.n
        for i in SLOTS:
            self.p[i]["repair"] = 36 + seed(["repair", 2, i]) % 17
        for day in range(31, days+1):
            self.day_end(day)
        moves = changes(flows, b.flows)
        s = changes(events, self.stats)
        check(b.outflow == 1200 and b.units == 1280 and
              b.till == boundary["till"] - 1560 + moves.get("sales", 0) + moves.get("bill", 0)
              + moves.get("bus", 0) - moves.get("wage", 0), "supplier carryover drift")
        check(s.get("renew") == 1 and s["evening"] == 20*(days-30), "missing timespan")
        messages = (10*days + 2*len(self.doors) + 2*self.stats["plate"] +
                    6*sum(k <= days for d in REFLECTION_DAYS for k in (d, d+30)))
        totals = self.finish(messages, 696)
        additions = dict(
            days=days-30, receipts=b.n-boundary["receipts"], calls=len(tape)-calls, usage=cost(tape[calls:]),
            meals=b.ate-boundary["prior_ate"], missed=b.missed-boundary["prior_missed"],
            public_credits=360, stock_received=600, external_cost=b.outflow, flows=moves,
            events=s, masked=dict(tested=changes(tested,self.masked), changes=changes(flipped,self.flips)),
            social=second_network(data["events"][cut:], first_contacts, self.help[:gifts], self.help[gifts:]))
        if days == 60:
            # Each existing changed_vote counter compares a review with day three.
            # A direct comparison of the two reviews can give a different answer.
            reviews = {d: {x["actor"]: x["choice"] for x in data["events"]
                           if x["kind"] == "decision" and x["topic"] == "review" and x["day"] == d}
                       for d in (30, 60)}
            additions["changed_since_day_30"] = sum(reviews[30][i] != reviews[60][i] for i in SLOTS)
            guests = [set(x["guests"]) for x in data["events"] if x["kind"] == "courtyard"]
            check(s["guests"] == len(guests[1]), "day-60 guest count")
            additions["returning_guests"] = len(guests[0] & guests[1])
        additions["doors"] = dict(
            opportunities=2*(days-30), invitations=len(self.doors),
            accepted=sum(x["accepted"] for x in self.doors), records=self.doors)
        return dict(retained=boundary, additional=additions, cumulative=totals)

    def visits(self, meetings):
        if self.day <= 30:
            return
        if self.day == 31:
            self.event("renew", law=self.law, topup=360, units=600, cost=1200, receipt=self.renewal)
        # Each second-month pair is drawn from opposite sites. Every candidate
        # approaches the other side in turn, including those known in month one.
        for offset in (0, 1):
            n = 2*(self.day-31) + offset
            cycle, left = divmod(n, len(self.left))
            pair = (self.left[left], self.right[(n+cycle) % len(self.right)])
            i, j = pair if self.day % 2 else pair[::-1]
            check(not meetings.keys() & set(pair), "duplicate appointment")
            goal = self.p[i]["goal"]
            ids = tuple(sorted(pair))
            count = len(self.threads.get(ids, ()))
            invitation = (f"You could invite {self.p[j]['name']} over tonight to help you {goal}. "
                          f"If both agree you give up the paid shift. You exchanged {count} texts. "
                          f"They helped you {self.gifts[j,i]} times.")
            sent = self.choose(i, "host", invitation, {
                "invite": "Invite this neighbor over to work together on your project.",
                "pass_up": "Keep the evening open for work or other plans."}, j)
            if sent == "pass_up":
                continue
            self.say(i, j, "knock", f"Invite your neighbor to your place this evening to help you {goal}. "
                     "Ask directly. You would both give up a shift.")
            proposal = (f"{self.p[i]['name']} invites you to their home to help them {goal}. "
                        f"You exchanged {count+1} texts. They helped you {self.gifts[i,j]} times.")
            agreed = self.choose(j, "visit", proposal, {
                "yes": "Accept and go to their home tonight instead of working.",
                "no": "Decline. Keep other plans or work."}, i) == "yes"
            if agreed:
                meetings[i], meetings[j] = j, i
                self.accepted.add(ids)
                self.stats["accepted_invite"] += 1
            self.doors.append(dict(day=self.day, host=i, guest=j, event=self.events+1,
                                   accepted=agreed, prior_messages=count))
            self.event("exchange", i, j, topic="invite", accepted=agreed, payer=i, target=j,
                       feasible=True, receipt=0)
            reply = "accepted" if agreed else "declined"
            self.say(j, i, "door_reply", f"You {reply} the invitation to their home to help them "
                     f"{goal}. Tell them your answer directly.")


def verify_continuation(base, base_tape, data, tape, roster, days=60):
    join(base, base_tape, data, tape, days)
    audit = FollowUp(base, base_tape, roster, 30)
    audit.report()
    check(audit.law == "bus" and audit.b.city == 0, "expected completed bus term")
    sites = list(dict.fromkeys(r["home"] for r in roster))
    check(len(sites) == 2 and all(sites), "expected two linked buildings")
    audit.left, audit.right = [[i for i, r in enumerate(roster, 1) if r["home"] == site] for site in sites]
    check(min(len(audit.left), len(audit.right)) >= 8, "insufficient residents per site")
    audit.doors = []
    return audit.extend(data, tape, days)


def corruptions(base, base_tape, data, tape, roster, days):
    """Each mutation is restored independently. Check old and new records on both sides of the join."""
    rejected = 0

    def reject(obj, key, val):
        nonlocal rejected
        prior = obj[key]
        obj[key] = val
        try:
            verify_continuation(base, base_tape, data, tape, roster, days)
        except ValueError:
            rejected += 1
        else:
            raise AssertionError("accepted damaged record: " + str(key))
        finally:
            obj[key] = prior

    reject(data, "opposite", True)
    reject(data, "roster", "0"*64)
    reject(data["polls"], "1", "?")
    reject(data["days"][29]["wallets"], 0, -1)
    reject(data["events"][len(base["events"])-1], "kind", "?")
    reject(data["receipts"][len(base["receipts"])-1]["state"], 3, -1)
    reject(tape[0], "ms", 55000)
    reject(data["people"]["1"], "inbox", None)
    reject(data["people"]["1"], "missed", -1)
    reject(data["people"]["1"], "arrears", -1)
    reject(data["days"][30], "remaining", -1)
    reject(data["people"]["1"], "repair", -1)
    reject(tape[len(base_tape)], "id", tape[0]["id"])
    first = data["receipts"][len(base["receipts"])]
    reject(first, "post", first["post"]+" 0")
    for index in (0, 1, 2, 3, 4, 5, 25):
        reject(first["state"], index, -1)
    fresh = tape[len(base_tape):]
    for row in (fresh[0], next(r for r in fresh if "messages" in r["request"])):
        request = row["request"]
        obj, field = (request, "state") if "state" in request else (request["messages"][1], "content")
        prior = obj[field]
        obj[field] += " unrelated private message"
        try:
            reject(row, "hash", digest(request))
        finally:
            obj[field] = prior
    events = data["events"][len(base["events"]):]
    visit = next((e for e in events if e.get("topic") == "visit"), None)
    if visit:
        reject(visit, "choice", "?")
        reject(events[events.index(visit)+1], "accepted", None)
    for kind, field in (("renew", "cost"), ("evening", "ate"), ("decision", "choice"), ("message", "text")):
        reject(next(e for e in events if e["kind"] == kind), field, None)
    return rejected


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", required=True, type=Path)
    parser.add_argument("--base-tape", required=True, type=Path)
    parser.add_argument("--month", required=True, type=Path)
    parser.add_argument("--tape", required=True, type=Path)
    parser.add_argument("--roster", required=True, type=Path)
    parser.add_argument("--days", type=int, default=60, help="last fully closed day, 31–60")
    parser.add_argument("--allow-prefix", action="store_true",
                        help="ignore calls after the last closed day in a partial checkpoint")
    parser.add_argument("--test", action="store_true", help="exercise corruption detection in memory")
    args = parser.parse_args()
    if args.allow_prefix and args.days >= 60:
        parser.error("--allow-prefix is only for a partial checkpoint")
    with args.roster.open(encoding="utf-8-sig", newline="") as f:
        roster = list(csv.DictReader(f, delimiter="\t", strict=True))
    base, data = (parse(path.read_text(encoding="utf8")) for path in (args.base, args.month))
    original = args.base_tape.read_bytes()
    with args.tape.open("rb") as stream:
        check(original.endswith(b"\n") and stream.read(len(original)) == original, "raw tape prefix mismatch")
        if args.allow_prefix:
            n = len(data["model_calls"])-len(base["model_calls"])
            tail = [parse(stream.readline().decode("utf8")) for _ in range(n)]
        else:
            tail = [parse(row.decode("utf8")) for row in stream]
    source = [parse(row.decode("utf8")) for row in original.splitlines()]
    tape = source+tail
    result = verify_continuation(base, source, data, tape, roster, args.days)
    result.update(raw_tape_prefix=True, prefix_allowed=args.allow_prefix)
    if args.test:
        # Avoid shared references during mutation tests.
        independent = [parse(row.decode("utf8")) for row in original.splitlines()]
        result["rejected_corruptions"] = corruptions(base, independent, data, tape, roster, args.days)
    print(json.dumps(result, sort_keys=True, indent=2))


if __name__ == "__main__":
    main()
