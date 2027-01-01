# Would a family waiting two more minutes change a failed negotiation?

**Exploratory continuation · 1 January 2027 UTC.** In the [preceding experiment](2027-01-01-reoffer.md), suppliers accepted all 928 counteroffers before any second chance was announced. There were no actual refusals on which to test an unexpected retry. Keep that finding. This follow-up uses a different, deliberately selected set of earlier refusals. Freeze the [continuation logic](../../research/reoffer_grace.py) and [runner](../../mod/CivicObserver/Tests/Transfer.cs) before asking any new questions.

## Reuse the refusal, not a prediction

Replay the complete [earlier call file](../../research/bargain-calls.csv) through the [original negotiation code](../../research/pairing_negotiation.py). Require a byte-verified source and exact agreement with all 576 [market records](../../research/bargain-markets.csv). Select every actual refusal after a counteroffer. There are 74 refusals, 32 with named shops and 42 with only the buyer seeing roles. The 32 named cases also occur under role labels. These groups have different selection rates. Do not treat them as independent families or compare them as randomized treatments.

All 74 histories have an offer, a one-credit counter and a supplier refusal. No money or food moved. They all come from cases 6 and 12. Dispatch at minute six would reach the family **two minutes after** the old deadline. Preserve the original assignments, price, pay, journey and stage history. Record the original row number and request IDs separately from fresh calls.

## Matched conditions after refusal

1. No extension. Close the window without new calls. No sale. An extension without the right to reopen would also end without a trade.
2. The family is assumed to wait exactly two more minutes. The seller can confirm its original quote or withdraw, then the buyer can buy or pass. The courier can take or skip a confirmed job. Arrival will be exactly at the new deadline.
3. The family is assumed to wait four more minutes. Run the same three possible stages afresh with the later deadline. There is a two-minute buffer.

The extra wait is an intervention. No family model chose it. In both open windows, charge the original price and wage at pickup only if all three parties consent. Restore all earlier names, masks and menu assignments. A late unit belongs to the receiving shop. Only an on-time sale charges the family. Failure at any stage terminates that path without a job or a sale. Never retry a scored failure.

Count accepted and delivered dinners at each extension out of 74, matched transitions, cash changes for all parties, withdrawals, refusals and failed calls. Zero sales counts against recovery in that condition. Separately apply a two-minute surprise delay after pickup. Confirm that both earlier payments stand and the family pays only on time. Keep these results separate from the primary 288 markets. They test whether *both* additional waiting time and a new offer can help after a known refusal. They cannot identify a pure retry effect under the original closing times.

## Verification

Shuffle the 74 recorded refusals with seed 20270114 and alternate which extension goes first. Three potential stages × 74 cases × two windows = 444 slots. No inference cost is charged again for the earlier calls. Use the same pinned local model and failure handling as the [first study](2027-01-01-reoffer.md#reproduce) with a separate warm-up. Run `python3 -B research/reoffer_grace.py --test --prepare grace.tsv` to verify the historical records and generate the schedule. Its SHA-256 is `a5e24a9c0ac8d9189732485891571b69a05d29a5c93e054eb8ecdc1f3e24841c`. Use [Transfer.cmd](../../mod/CivicObserver/Tests/Transfer.cmd) with that input and an unused output path, then import in a fresh checkout with `python3 -B research/reoffer_grace.py --ingest grace-replies.csv --check`.
