# Would the shop counter if it saw the arrival time?

**Exploratory follow-up v1 · 1 January 2027 UTC.** The first [transfer pilot](2027-01-01-transfer.md) is complete. On its isolated eight-minute route at pay two, all 72 receiving-shop questions with a three-credit quote produced a counter. The three-credit quote was the seller's choice on every matching presentation. The data suggested this question. Freeze this new [schedule and analysis](../../research/transfer_clock.py) before new calls. Preserve all original evidence. This is a new disclosure test on already inspected financial states.

## Change only the receiver's information

Repeat both directions and all six visible orders crossed with six mappings to letters. Wage two, eight minutes in transit, sale at five, deadline ten inclusive. Hold quotes fixed at three for the primary comparison. Separately test two as a positive-margin control, including quotes the seller would not actually choose. One question per shop state and presentation in each of three versions.

1. The original text gives departure minutes one and four.
2. Replace those two sentences with the corresponding arrival minutes nine and twelve. Leave trip duration and deadline visible.
3. Use the arrival version and add the receiving shop's cash change for direct purchase, counter and pass, conditional on dispatch for paid transfers. A direct purchase at three breaks even. At two it gains one. If a one-credit counter is accepted and dispatched it loses three. Passing preserves cash.

**Primary outcome** is the change in the number of counteroffers out of 72 at quote three, arrivals minus departures. A zero or positive difference counts against the hypothesis that making arrival times explicit reduces late bargaining. Report buys, passes, errors and all paired changes separately. A pass avoids a loss but feeds nobody. At a three-credit quote, a direct purchase and a pass tie on cash. Report the two-credit comparison and added cash arithmetic separately. A counteroffer is an intention, with a loss only if accepted and dispatched. No transaction or new negotiation will be inferred from this check.

Use fresh local Decision calls with the [same settings](2027-01-01-transfer.md#what-can-the-result-depend-on), shuffle blocks with seed 20270105 and use each of the six sequences of conditions six times per direction and price. Keep fixed a/b/c answer order. Include failures in assigned counts and costs, never retry. Compare fresh departure calls with the earlier isolated inputs, actions and scores. Disclose any mismatch. This tests the changed wording and numbers together. It cannot identify an internal cognitive process.

## Replay

`python3 -B research/transfer_clock.py --test --prepare clock.tsv` produces 432 rows with SHA-256 `65fa7994b1f96ffaf6736d89d02f4df769b4196ec63347e254ab85ca418f3991`. The [Windows client](../../mod/CivicObserver/Tests/Transfer.cs) selects the separate question loop only for that digest. Use the original launch instructions with clock.tsv and clock-replies.csv. Import once with `python3 -B research/transfer_clock.py --ingest clock-replies.csv` in a checkout with the original calls and no clock export. Run `python3 -B research/transfer_clock.py` to recount offline.
