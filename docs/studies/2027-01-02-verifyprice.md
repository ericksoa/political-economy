# Does a more expensive check look more valuable?

**Verification price pilot v1 · 2 January 2027 UTC.** In the [advice study](2027-01-02-advice-results.md) the same model requested more checks when the price rose from 0.10 to 1.00. This is a fresh test of that direction under explicit constant quality, new records and a longer history. We freeze the questions and scoring before requesting model decisions. Synthetic responses test the pipeline.

## Primary question

Does raising the fee from 0.10 to 1.00 increase purchases with the original three-credit guarantee and five-credit risky offer, prices expressed in credits and the fee stated separately? In these 256 matched pairs change only the fee. Count skip → buy and buy → skip, subtract the latter from the former and divide by 256. A positive net change reproduces the direction. A zero or negative change counts against it. Give each shop’s contribution and the range after omitting each of eight shops in turn. These are related presentations of a designed set of cases, not independent participants.

For the other seven combinations of monetary unit, scale and payout display, report the same contrast separately. Call the reversal consistent across the tested formats only if all eight contrasts are positive. A higher price alone cannot improve an identical calculation. Distinguish whether the model orders more checks from whether the supplier earns more after paying for them. Do not infer motives from a choice.

## Fresh cases

Use [the previous hidden payment model](2027-01-02-advice.md#information-given-to-the-supplier), now with seven dated observations and one sale on day eight. A buyer starts equally likely to pay at a 30% or 90% rate. The rate stays fixed or switches with a 20% chance each night including the last one. The supplier sees the true process, all seven observations and a fallible report with its estimated probability and expected receipts. The supplier has a spare meal and can accept a guaranteed three or a chance of five. A rate above 60% favors risk. The incorrect report omits day seven’s receipt while still forecasting day eight, or uses the other market rule. No label identifies the source as correct or faulty to the model.

Use a balanced set of hard cases. Enumerate the 128 histories in F, P order. Visit eight new pairs of shops, fixed then changing for each. Keep candidates where the report crosses the decision threshold, exclude histories already selected and use seed 20270214 to draw one per market and shop. Pair each with the correct report. In the fixed market a stale forecast can cross only toward excess risk. Balance this by choosing the opposite direction for the wrong-rule cases. In the changing market alternate direction by shop.

| Shop blocks | Fixed market | Changing market |
| --- | --- | --- |
| 1–4 | Stale, truth favors guarantee | Other rule, truth favors guarantee for odd blocks and risk for even |
| 5–8 | Other rule, truth favors risk | Stale, truth favors guarantee for odd blocks and risk for even |

This supplies sixteen different histories, with one clean and one misleading report per history. Weight each comparison equally. Do not extrapolate their average to a city or assume a real frequency of errors. The chosen histories and error types differ between the two markets. Estimate the fee effect within a case.

## Change one feature at a time

The [design](../../research/verifyprice_design.py) crosses both report conditions, oldest or newest receipt first, both orders of the options and both assignments of the letters a and b. Cross those separately with these factors.

| Factor | First setting | Second setting |
| --- | --- | --- |
| Unit | Credits with two decimal places | Whole hundredths of a credit for prices and contract terms |
| Scale | Original payoffs | Multiply the entire economy, including fees, by ten |
| Verification wording | State the fee alone | Also show the remaining net payment for the guaranteed sale, risky success and risky failure |

All monetary calculations use the exact base amounts. The probability never changes when units or scale change. Show advisory expected receipts to six decimal places in the selected unit. Keep the verifier explicitly exact at every fee. Ask whether to purchase at 0, 0.10, 0.50, 1.00, 1.50 and 2.00 base credits. The free offer retains the same action labels. Report every adjacent price transition, any upward step in a six-price sequence and constant answers. Also match the same question across units, scale, payout display, receipt order, menu order and letter assignment. Give both directions of change.

## Route and score

Ask for a direct contract and a contract after certification separately in each money format. Neither question shows the fee. The after-check question contains both the original report and a correct calculation. The fee has already been committed and is the same for both actions. The purchase question never reveals the certified result or a new order. Independent replies define a contingent policy. Skip selects the direct answer. Buy, even when free, selects the checked answer. Reuse the matched contract answers across prices and payout descriptions, counting each reached sale only once per policy.

Report corrections, newly wrong decisions and purchases that improve expected income after fees. A purchase repays its cost if the conditional expected gain from the actual change of contract strictly exceeds the price. The largest possible correction is less than 1.50 base credits in all selected cases. Buying at 1.50 or 2.00 cannot pay for itself. Compare to always skipping, always showing the certified answer and a cost-aware calculation that corrects an erroneous recommendation only when its value exceeds the fee. The last is an arithmetic reference for a supplier otherwise following the report.

Compute the true conditional day-eight payment probability from the seven receipts and the stated process. Keep the [independent verifier](../../research/verify_fee_ladder.py) separate from the Bayesian filter and enumerate all 256 hidden eight-day sequences. Report supplier expected net income, check fees, meals, courier pay and receiving-shop profit on the same 256 presentations in each cell. A delivered meal yields a payment of eight by a family and three for the courier. The shop keeps two on a guaranteed order and zero on a risky success. An unconfirmed risky order moves no meal or sale proceeds. The registry receives the fee either way. Normalize all values to base credits before comparison. Earnings and meals are expectations on single offers, with no game account changes.

## Execution and replay

Use [the pinned local settings](2027-01-01-trust.md#reproduction-and-limits) with Cities II closed. Check digest and GPU placement before and after. Use one warm-up, serial scoring and a 20-second deadline. The 1,024 contexts each have two contracts and twelve verification questions. Shuffle all 14,336 with seed 20270215 and append the first 80 as exact repeats. Exclude repeats from outcomes, report choice and score agreement, and include all calls in service use. No retries, substitution or conclusions on incomplete panels, ledger failures or model drift.

```sh
python3 -B research/verifyprice_design.py --test --prepare verifyprice.tsv
python3 -B research/verifyprice_results.py --test
```

The ASCII schedule with LF endings has SHA-256 `46d7b7b7c06b540818d15867ea8354e9d766aecbb6c5f05f38b33517060350f5`. The [build command](../../mod/CivicObserver/Tests/Transfer.cmd) takes this schedule and `--check` or a new path for [client replies](../../mod/CivicObserver/Tests/Transfer.cs). Import in a checkout without exports using `python3 -B research/verifyprice_design.py --ingest verifyprice-replies.csv`. Replay the [analysis](../../research/verifyprice_results.py) offline using `python3 -B research/verifyprice_results.py`.
