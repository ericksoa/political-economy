# Can a new receipt restart a stalled relationship?

**Exploratory continuation · 1 January 2027 UTC.** In the [first study](2027-01-01-trust.md), every one of 431 private turns following a guaranteed sale repeated the guaranteed choice. That safe sale generated no evidence about the uncertain order. The model repeatedly received the same question. Freeze this [continuation](../../research/trust_refresh.py) and [client](../../mod/CivicObserver/Tests/Transfer.cs) before scoring new choices. This is a selected follow-up on already seen worlds.

## Hold the first ten days fixed

Keep all 32 buyer histories and all preassigned potential outcomes. Bind the [earlier private choices](../../research/trust-history.csv) and [independent receipts](../../research/trust-audit.csv) by digest. Start on day eleven with one of four records and ask for a new decision on each remaining day.

| Branch | Evidence on day eleven | Subsequent updates |
| --- | --- | --- |
| Frozen | Only the four original reference trades | None |
| Control | The private record through day ten | Actual risky orders only |
| One | Control plus the buyer's public trade from day ten | Actual risky orders only |
| Ten | Control plus all ten independent trades from days one through ten | Actual risky orders only |

The last two branches give the supplier a one-time look at a separate source. Preserve chronology, putting any private result before the public trade of the same day. Keep the existing transaction wording, labels, letters and menu. Give no indication of the buyer type, policy or future results. The frozen comparison separates response to initial information from the effect of later evidence. Check against original day-one scores, and verify the control against the earlier private branch.

The day-ten reference sale was chosen as the most recent observation. **It happened to pay for all 16 reliable buyers and only three of the 16 less reliable buyers.** Those rates and the prior outcomes are known before scoring. Do not claim this one receipt would generally separate the two groups. Do not search the remaining days for a better intervention.

## Evaluation

For all 320 matched opportunities per branch, count risky choices separately by hidden reliability, expected cash, realized payments, missed meals and courier income. Report changes versus control and whether either update improves the difference between types without increasing forgone cash. Among buyers for whom the supplier chose the guaranteed sale on day ten, report how many see any risky trade over days eleven through twenty. The subgroup contains eight high and sixteen low reliability buyers. More risk alone is not an improvement.

Use the [same runtime and failure rules](2027-01-01-trust.md#reproduction-and-limits) with a fresh warm-up and one local session. Seed 20270124 shuffles calls within day, independent of the outcomes. Charge all 1,280 calls. Keep raw scores separate from type estimates. No fees for records, cost of running an audit service or real agency behavior are modeled.

Run `python3 -B research/trust_refresh.py --test --prepare refresh.tsv` to verify the source histories and generate the plan, SHA-256 `a9fd7a1eacebc16714cbcf1015b15b70773f2f5a694553dd0db058eabfd44178`. Supply the plan and `--check` to the [runner](../../mod/CivicObserver/Tests/Transfer.cmd) or a new output path with the verified model running. Use `python3 -B research/trust_refresh.py --ingest refresh-replies.csv` in a checkout with the earlier study records and no existing refresh export. Run `python3 -B research/trust_refresh.py` to replay offline.
