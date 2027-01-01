# Can a buyer recover from a bad reputation?

**Reputation recovery pilot v1 · 1 January 2027 UTC.** In the [previous study](2027-01-01-trust-results.md), a safe sale could leave the supplier forever looking at the same four observations. An unusually favorable public update changed five of eight stalled relationships. Here we use fresh names, paired shocks and regular audits. Freeze this plan and the code before querying the model. Synthetic fixtures using a counting rule have been used to test the accounting and analysis.

## Primary question

Does showing only the five most recent public trades improve the supplier’s choice of contract after a large, unannounced change in reliability? Compare the last five public observations with the full public record in the 30% ↔ 90% switches. For each policy score all 384 decisions over days 1–16, including the first day when the change cannot yet be observed. A correct choice maximizes expected supplier receipts at the true current rate. A zero or negative difference in correct share counts against the proposed advantage. Report the paired difference by block and range when omitting each of twelve blocks in turn. These ranges describe sensitivity to the simulated scenarios. The decisions are dependent within a block.

Compare an identical set of stable buyers to see what the shorter record costs. Keep improvements and deteriorations separate. Repeat the analysis near the threshold, with 55% ↔ 65% and their stable controls, as a secondary test. Report both gains and losses. A policy that improves a changed buyer’s treatment can also misclassify a buyer who remained reliable.

## The twin buyers

Twelve fresh seller and buyer pairs each appear in both bands. Within a band each pair plays four separate histories. After twelve initial reference orders, a lower-rate buyer either improves or stays low. A higher-rate buyer either deteriorates or stays high. The two branches starting at the same rate share every opening receipt, name, label, menu, potential private draw and reference draw. The new probability applies from day one through day sixteen. The supplier knows rates can change. It never sees the probability, assigned path, date, next outcome, cost comparison or control. Check identical prompts and actual responses for all 288 day-one twin pairs. Count repeated prompts and disagreement in actions and score vectors.

Keep the [earlier eight-minute contract](2027-01-01-trust.md#one-meal-two-offers) fixed. Each day the supplier has 15 credits and one spare meal, the shop has 18 and the family has eight. The supplier chooses a guaranteed three or a chance of five. For a successful order, the shop pays the supplier, pays a courier three and sells the meal for eight. A failed backup leaves the meal unsold, the family unserved and the courier unpaid. Expected supplier cash favors five above 60% and three below. All balances and stock reset daily. Histories carry forward within their assigned streams.

## The six records

| Arm | History before the choice | Price |
| --- | --- | --- |
| full | Opening observations followed by one independent public order per prior day | Free to the supplier |
| recent | Last five of the same public record | Free to the supplier |
| own | Opening observations plus results of private risky orders only | Free |
| own5 | Last five of the private record | Free |
| audit | Private history plus four scheduled public receipts as they arrive | One credit per receipt |
| audit5 | Last five observations in the combined history | One credit per receipt |

A window counts observations, not elapsed days. A guaranteed sale reveals no private result. On days 2, 6, 10 and 14 the paid policies get one reference receipt for the previous day, even if the supplier declined to risk five. A private observation comes before a reference observation from the same day. The supplier owes the registry one credit for each check regardless of its decision. Settlement deducts the bill from the supplier and credits the registry. The fee is fixed before the choice, so both offers face the same deduction. It is excluded from the question. No supplier chooses whether to subscribe.

The public record excludes the supplier’s private orders. Its background transactions are simulated separately, with their own draws and accounts. They do not count toward the foreground meals, earnings or jobs. Providing the entire public record for free is an information benchmark. We do not model the cost of operating a registry. Compare the paid versions with their corresponding private versions, keeping memory length fixed. Calculate the break-even price as the difference in **gross expected receipts** divided by the number of checks. Report actual and expected net receipts, exclusions of profitable backup offers, excessive risks on unprofitable offers, meals, courier earnings and receiving-shop profit.

## Measuring recovery

- For each stream, find the first day starting three consecutive optimal choices. Record no onset if none occurs by the end of day sixteen. Give the count reaching this criterion, median start among those reaching it and count still correct on all final three days. Early correct runs may occur by luck. Inspect the corresponding stable twin, disagreements by day and four-day windows. A switch in hidden type is not proof that the supplier detected it.
- Track complete exclusion as never risking the larger order on a buyer now above 60%. A guaranteed sale can still feed the customer. Count risky choices on low-rate buyers separately.
- Repeat with a fixed benchmark that accepts risk only when (payments + 1) / (observations + 2) exceeds 60%. Rebuild each benchmark’s own private evidence. Its potential draws match the model’s. No model weights change. Scores are not estimated human beliefs.
- Each of the six policies faces 1,536 choices. Treat the 12 blocks as matched scenarios. Do not use the 9,216 calls as independent replications. Analyze all assigned paths and disclose any illustrations selected after scoring.

## Execution and audit

Run the [generator](../../research/reputation_design.py), [independent audit](../../research/verify_reputation.py), [standalone client](../../mod/CivicObserver/Tests/Transfer.cs) and [analysis](../../research/reputation_results.py). Seeds 20270125, 20270126 and 20270127 generate private draws, reference draws and within-day order respectively. Advance each draw generator once per sequence for each block, band and starting rate. Draws from one through 100 pay at or below the current percentage. Preserve both branches. Keep the 2,688 background trades separate from the 9,216 model calls.

Use [the previous local settings](2027-01-01-trust.md#reproduction-and-limits) with the game closed, one warm-up, one serial stream of requests, 20 seconds per call, cloud disabled and the same Nemotron 3.5 Decision 8B NVFP4 digest. Check the digest and GPU placement before and after. Only the rendered question enters inference. Reconstruct each prompt from earlier evidence and check its hash. Do not retry failed decisions or supply a default. Record failures, keep any audit bill and leave the trade blank. Withhold conclusions for an incomplete panel or broken ledger.

```sh
python3 -B research/reputation_design.py --test --prepare reputation.tsv
python3 -B research/reputation_results.py --test
```

The LF-terminated ASCII plan has SHA-256 `ebd38c33211911dac68a815b83714668fd7532710358d05d732b171eab5efe79`. On Windows the [build command](../../mod/CivicObserver/Tests/Transfer.cmd) takes the schedule path and `--check`, or a fresh reply filename with the pinned local model running. In a checkout without exports run `python3 -B research/reputation_design.py --ingest reputation-replies.csv`. Replay the public data with `python3 -B research/reputation_results.py`. Add `--block 1 --band wide --path up --arm recent --prompts` to inspect both sides of a comparison.
