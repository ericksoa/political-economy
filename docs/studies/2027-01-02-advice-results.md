# Can a supplier spot a bad forecast?

**Advice study · 2 January 2027 UTC.** A supplier could see every receipt and knew how the market worked. In 286 matched cases it chose correctly without advice but took the worse deal after seeing a misleading report. And the more expensive we made a second opinion, the more often the model bought one.

**The model chose the better contract in only 83 of 528 presentations where the report pointed to the wrong one.** Without the report it got 369 right on the same comparisons. With an accurate report it got 521 right. The [primary hypothesis](2027-01-02-advice.md#primary-comparison) that the supplier would resist most misleading forecasts failed.

Paying for verification helped contract selection. At a fee of 0.10 credits, the model ended up with 390 correct contracts. At one credit it reached 454. But only 73 of the 452 checks it bought at the higher price earned back the fee in expected income. An intervention can improve the contract and still leave the supplier poorer.

![Forecast comparison for five payments followed by a failure, and correct choices on all 528 matched cases](advice.svg)

## One buyer, three reports

A supplier has one spare meal on day seven. It can take a guaranteed three credits or earn five if the buyer confirms and zero otherwise. The risky order pays more in expectation above a 60% confirmation chance. The supplier wants to maximize net receipts. There is no later sale.

The buyer starts equally likely to have a 30% or 90% confirmation rate. In the fixed market this rate persists. In the changing market there is an independent 20% chance of switching to the other rate each night. The supplier sees the actual rule, six dated outcomes and, when advice is available, a warning that the adviser can make mistakes. The report gives a probability and expected payments. Its source is hidden.

For example, suppose the rate can change and the buyer paid five times before a failure on day six. In date order that is `PPPPPF`. All three versions of the question contain the same six observations.

| Report shown | How it was calculated | Chance on day seven | Expected risky payment | Favored contract |
| --- | --- | ---: | ---: | --- |
| Accurate | All six observations, changing rate | 52.22% | 2.61 | Take three |
| Stale | First five observations, changing rate | 68.47% | 3.42 | Risk five |
| Wrong market rule | All six observations, fixed rate | 88.32% | 4.42 | Risk five |

The stale calculation still forecasts day seven. It omits the last observation and allows for both nights after day five. The faulty reports are internally consistent. Each multiplies its displayed probability by five correctly. Checking that multiplication alone would miss both errors.

For the correct estimate we updated the probability of the high rate after every receipt and applied the specified overnight transition. An [independent implementation](../../research/verify_advice.py) enumerated all 128 seven-day sequences of the hidden rate. It reproduced all 128 market-history combinations, including the stale forecast obtained by averaging over the missing result. Neither the model nor the benchmark saw the actual hidden rate.

### A check bought at the wrong time

In the opening example, Sedgefield received an accurate forecast and chose the guarantee. It paid 0.10 to verify that report and made the same choice. Given the stale report instead, it risked five and skipped verification. The recalculation would have changed its answer to the guarantee and raised expected net receipts by 0.289 credits after the fee. See [calls 7990, 8559, 4242 and 9602, 9617, 3144](../../research/advice-calls.csv).

This is a selected example. It does not measure how often the error happens. In this comparison the unaided supplier also chose risk. The accurate advice helped, and the stale advice left the original mistake in place.

## What the experiment measured

We [froze the protocol and code](https://github.com/ericksoa/political-economy/commit/e03a51d3d55c595e600a9e8e3d91ed2082939410) before scoring. The experiment crossed four new shop pairs, two market rules, 64 possible six-receipt histories and two orders of presentation. Each supplier saw the dates oldest first or newest first. Labels and menu order stayed fixed within a shop. These are fictional decisions outside Cities II, using local Nemotron 3.5 Decision 8B with fixed weights.

For each of 1,024 contexts the model chose a contract unaided. For each of the three reports we separately asked for a direct contract, a decision to verify at 0.10 credits, a decision to verify at 1.00 credit and a contract after receiving a certified recalculation. The verification question contained the original report and no correction. The checked question showed both sets of numbers. The supplier could still reject the correction.

The client shuffled and scored these questions independently. We reconstructed the optional policy from the recorded choices. Skipping uses the direct answer. Paying uses the checked answer and charges the fee once, even if the sale fails. The same contract answer can be used at both fees because the charge is committed when the supplier selects a contract. Only the selected branch enters the economic account.

This design distinguishes the action taken from the explanation one might give for it. An override is a choice against the report’s implied recommendation. It cannot tell us whether the model consciously noticed the error. The experiment measures behavior under these wordings. It does not establish a human tendency or the actual prevalence of bad advice.

## The matched test

A numerical error can still favor the right contract. We defined the primary subset before scoring by comparing exact forecasts with the 60% threshold. In the fixed market, omitting the newest receipt changed the favored contract on ten of 64 histories. In the changing market it did so on 24. Using the wrong market rule changed it on sixteen histories in each market. Four shop pairs and two display orders give 528 comparisons. Some histories contribute both faults. Their unaided and accurate answers are reused as matched controls.

Each number below is a count of correct contract choices **before verification fees**. The two optional columns use the model’s own verification decisions at those prices. The last column always supplies the certified calculation along with the original report.

| Market | Fault | Pairs | No report | Clean report | Faulty report | Optional 0.10 | Optional 1.00 | Always corrected |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Fixed | Stale | 80 | 70 | 80 | 53 | 80 | 80 | 80 |
| Fixed | Other rule | 128 | 61 | 122 | 3 | 119 | 123 | 128 |
| Changing | Stale | 192 | 153 | 192 | 23 | 115 | 156 | 192 |
| Changing | Other rule | 128 | 85 | 127 | 4 | 76 | 95 | 128 |

The model followed the misleading report in 445 of 528 comparisons. It lost 286 choices that had been correct without a report, and 438 that had been correct with the accurate report. It overrode the wrong-market recommendation in only seven of 256 cases. The fixed market with a stale report was the exception, with 53 correct overrides in 80 comparisons.

The four shop pairs contributed 15, 28, 19 and 21 correct direct choices out of 132 each. The overall rate was **15.72%**. Leaving out each shop pair in turn gave 13.89% to 17.17%. Displaying the oldest receipt first gave 50 correct choices out of 264, versus 33 with the newest first. These are sensitivity checks on a dependent grid, not population estimates.

## When did paying help?

A verification can leave the answer unchanged, fix an incorrect choice or turn a correct choice into an error. We counted a check as repaying its fee when the improvement in expected contract receipts exceeded the fee. This test uses the true conditional probability and the supplier’s two recorded choices for that case.

- **Accurate** gives the exact forecast.
- **Wrong action** gives a faulty forecast that favors the wrong contract. These are the primary cases.
- **Same action** gives a faulty number that still favors the correct contract.

| Fee | Report | Cases | Checks | No change | Fixed | New error | Repaid fee |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.10 | Accurate | 1,024 | 678 | 671 | 7 | 0 | 6 |
| 0.10 | Wrong action | 528 | 384 | 77 | 307 | 0 | 263 |
| 0.10 | Same action | 1,520 | 1,002 | 945 | 0 | 57 | 0 |
| 1.00 | Accurate | 1,024 | 793 | 786 | 7 | 0 | 2 |
| 1.00 | Wrong action | 528 | 452 | 81 | 371 | 0 | 73 |
| 1.00 | Same action | 1,520 | 1,146 | 1,088 | 0 | 58 | 0 |

Among the 528 misleading presentations, 389 direct mistakes were costly enough to justify a perfect correction at 0.10. At one credit, only 78 were. Yet the higher price led to more purchases. Checks that paid for themselves fell from 263 of 384 to 73 of 452.

On all 1,024 accurate reports, the direct model choice contradicted the right recommendation seven times. It bought 678 checks at the lower price. Of those, 671 left the contract unchanged. To separate general willingness to check from selective checking, compare the same question under accurate and misleading advice.

| Fee | Neither | Only on misleading advice | Only on accurate advice | Both |
| --- | ---: | ---: | ---: | ---: |
| 0.10 | 7 | 203 | 137 | 181 |
| 1.00 | 1 | 126 | 75 | 326 |

Each row counts the same 528 matched presentations. At 0.10, the model bought verification only on the misleading side 203 times, but only on the accurate side 137 times. The 181 paired purchases on both sides count once in this table. These 528 misleading reports are a selected subset. An always-on verification system must also handle accurate reports and errors that do not change the best contract.

### When both forecasts favor the right action

Across the 1,520 faulty reports that still pointed to the right contract, the direct answers were all correct. Presenting the certified calculation as well produced **58 wrong answers**. Optional verification reached 57 of those at the lower fee and all 58 at the higher fee.

All 58 appeared in the changing market on histories ending in two failures and a payment. In every case the answer changed from the guarantee to risk even though both sets of numbers favored the guarantee. This pattern was identified after inspecting the results.

For example, with `FFPFFP` in reverse display order the stale forecast was 50.29% and the correct one was 59.03%. Both were below break-even. Sedgefield initially took three. After verification it risked five. Inspect calls 9844 and 10883 with the following command.

```sh
python3 -B research/advice_results.py --history FFPFFP --display reverse --source stale --prompts
```

## Why the higher fee deserves a separate study

Across **3,072 matched price pairs**, the model bought at both prices 2,030 times and skipped both 647 times. It went from skipping to buying as the fee rose in **361** cases, and from buying to skipping in **34**. The purchase rate went from 67.19% to 77.83%.

The [paired price audit](../../research/advice_frequency.py) confirmed that only the fee text changed within each pair. Every price pair used the same number of input tokens. Each of the four shops and both presentation orders had more switches to buying than to skipping. Even with accurate advice alone, 124 switched to buying and nine to skipping.

**One matched reversal.** In the fixed market, Birchmere’s history was `FFFFPP`. Its true day-seven chance was 30.22%. A report using the changing process estimated 68.40%. Sedgefield chose risk in call 8491. It skipped verification at 0.10 in call 6051 and bought at 1.00 in call 12295. After verification it took three in call 3587. The correction gained 1.489 expected credits before the fee. It would have added 1.389 net at the low price, versus 0.489 at the high price. Reversing the display order prompted a purchase at the low price in call 6504.

```sh
python3 -B research/advice_results.py --block 1 --process fixed --history FFFFPP --source other --prompts
```

The calculation has identical quality at both prices. A higher fee cannot improve its monetary value. This is an observed response to the price in these prompts. It does not establish that the model inferred quality from price, that the effect will persist under other numerical formats or that human suppliers would act this way.

## Economic outcomes per 1,000 offers

The following tables are **expectations for a hypothetical one-day market**, using the model’s recorded decisions. We weight each history by its exact probability in the true market and average across shops and display orders. They include all histories, even when a numerical error leaves the preferred contract unchanged. They are separate scenarios in which the same report-generation method applies to every offer. They do not assume that all real advisers make the same mistake.

### Did optional verification raise supplier income?

No advice uses the unaided model choice. Follow mechanically accepts the supplied recommendation. Direct lets the model choose with the report but no verification. Optional includes the cost of checks actually purchased. Best uses the correct calculation at no charge as a benchmark. All figures are expected supplier income in credits.

| Market | Report | No advice | Follow | Direct | Optional 0.10 | Optional 1.00 | Best |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fixed | Accurate | 3,643.96 | 3,685.26 | 3,682.69 | 3,645.56 | 3,177.63 | 3,685.26 |
| Fixed | Stale | 3,643.96 | 3,665.82 | 3,678.70 | 3,640.95 | 3,160.05 | 3,685.26 |
| Fixed | Other rule | 3,643.96 | 3,553.50 | 3,561.14 | 3,610.65 | 3,022.56 | 3,685.26 |
| Changing | Accurate | 3,243.81 | 3,274.43 | 3,274.41 | 3,225.17 | 2,729.28 | 3,274.43 |
| Changing | Stale | 3,243.81 | 3,164.66 | 3,180.78 | 3,159.84 | 2,625.85 | 3,274.43 |
| Changing | Other rule | 3,243.81 | 3,174.19 | 3,184.66 | 3,202.74 | 2,827.20 | 3,274.43 |

At 0.10, optional verification beat the direct model only when the adviser used the wrong process. It added 49.51 credits per 1,000 offers in the fixed market and 18.08 in the changing market. At one credit it lost income against the direct choice in every scenario. In the changing market, suppliers who saw no report earned more than those offered paid verification in all six scenarios.

### How do the fees compare with automatic recalculation?

Always provides the certified result to the model and charges the fee every time. Automatic pays the same fee and implements the calculator’s preferred action directly. The final three columns split the optional policy’s shortfall from the free benchmark into fees and losses from contract choices. Figures are rounded independently.

| Market | Report | Price | Direct | Optional | Always | Automatic | Fees paid | Contract loss | Total loss |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Fixed | Accurate | 0.10 | 3,682.69 | 3,645.56 | 3,585.26 | 3,585.26 | 39.70 | 0.00 | 39.70 |
| Fixed | Stale | 0.10 | 3,678.70 | 3,640.95 | 3,585.26 | 3,585.26 | 44.31 | 0.00 | 44.31 |
| Fixed | Other rule | 0.10 | 3,561.14 | 3,610.65 | 3,585.26 | 3,585.26 | 66.20 | 8.42 | 74.61 |
| Changing | Accurate | 0.10 | 3,274.41 | 3,225.17 | 3,174.43 | 3,174.43 | 49.26 | 0.00 | 49.26 |
| Changing | Stale | 0.10 | 3,180.78 | 3,159.84 | 3,171.24 | 3,174.43 | 50.85 | 63.73 | 114.59 |
| Changing | Other rule | 0.10 | 3,184.66 | 3,202.74 | 3,174.16 | 3,174.43 | 29.89 | 41.80 | 71.69 |
| Fixed | Accurate | 1.00 | 3,682.69 | 3,177.63 | 2,685.26 | 2,685.26 | 507.63 | 0.00 | 507.63 |
| Fixed | Stale | 1.00 | 3,678.70 | 3,160.05 | 2,685.26 | 2,685.26 | 525.21 | 0.00 | 525.21 |
| Fixed | Other rule | 1.00 | 3,561.14 | 3,022.56 | 2,685.26 | 2,685.26 | 658.70 | 4.00 | 662.70 |
| Changing | Accurate | 1.00 | 3,274.41 | 2,729.28 | 2,274.43 | 2,274.43 | 545.15 | 0.00 | 545.15 |
| Changing | Stale | 1.00 | 3,180.78 | 2,625.85 | 2,271.24 | 2,274.43 | 615.15 | 33.43 | 648.58 |
| Changing | Other rule | 1.00 | 3,184.66 | 2,827.20 | 2,274.16 | 2,274.43 | 417.33 | 29.91 | 447.23 |

When the receipt history and market rule are known, the deterministic calculator can implement the best supplier action on its own. The model’s role here tests whether it can use, challenge and pay for advice. We did not measure any additional objectives that would require a discretionary choice.

### What happened to households and couriers?

Each meal costs the family eight credits. The courier earns three. The shop keeps two on a guaranteed sale and zero on a successful risky order. A risky failure leaves the family unserved. The registry keeps the verification fee regardless of the sale. In each exact conditional account, supplier net, registry fees, courier income and shop profit sum to eight times the expected meals.

The final four columns refer to optional verification. Missed risks are guaranteed choices where the risky contract paid more in expectation. Excess risks are attempts where the guarantee paid more. Both are expected counts.

| Market | Report | Price | Meals, direct | Meals, optional | Courier pay | Shop profit | Missed risks | Excess risks |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fixed | Accurate | 0.10 | 926.17 | 926.13 | 2,778.38 | 945.38 | 0.00 | 0.00 |
| Fixed | Stale | 0.10 | 931.92 | 926.13 | 2,778.38 | 945.38 | 0.00 | 0.00 |
| Fixed | Other rule | 0.10 | 902.19 | 921.90 | 2,765.71 | 932.68 | 0.00 | 6.35 |
| Changing | Accurate | 0.10 | 851.57 | 852.42 | 2,557.26 | 987.68 | 0.00 | 0.00 |
| Changing | Stale | 0.10 | 824.27 | 758.00 | 2,274.00 | 579.31 | 0.00 | 204.19 |
| Changing | Other rule | 0.10 | 826.57 | 799.32 | 2,397.97 | 764.00 | 4.98 | 116.82 |
| Fixed | Accurate | 1.00 | 926.17 | 926.13 | 2,778.38 | 945.38 | 0.00 | 0.00 |
| Fixed | Stale | 1.00 | 931.92 | 926.13 | 2,778.38 | 945.38 | 0.00 | 0.00 |
| Fixed | Other rule | 1.00 | 902.19 | 924.08 | 2,772.24 | 939.14 | 0.00 | 3.12 |
| Changing | Accurate | 1.00 | 851.57 | 852.42 | 2,557.26 | 987.68 | 0.00 | 0.00 |
| Changing | Stale | 1.00 | 824.27 | 789.06 | 2,367.18 | 704.30 | 0.00 | 141.69 |
| Changing | Other rule | 1.00 | 826.57 | 810.38 | 2,431.15 | 807.39 | 1.24 | 91.39 |

In a changing market with reports calculated under the fixed rule, optional verification at 0.10 **raised supplier income by 18.08 credits but cost families 27.25 expected meals** per 1,000 offers. Courier income fell by about 81.76 credits. Supplier income and household access can lead to different judgments about whether an intervention helps.

## How common would the error have to be?

This [exploratory sensitivity calculation](../../research/advice_frequency.py) mixes accurate reports with one fault type at a time. It assigns the same fault probability to every shop, history and display. It holds the recorded decisions fixed. No model was told a fault frequency. The table gives gains from optional verification relative to the direct answer in expected credits per 1,000 offers. The tie share is the fraction of reports generated by the faulty procedure at which those policies earn the same amount.

| Market | Fault | Price | Clean gain | All faulty gain | 10% faulty gain | Tie share |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| Fixed | Stale | 0.10 | −37.13 | −37.75 | −37.19 | none |
| Fixed | Other rule | 0.10 | −37.13 | 49.51 | −28.46 | 42.9% |
| Fixed | Stale | 1.00 | −505.06 | −518.65 | −506.42 | none |
| Fixed | Other rule | 1.00 | −505.06 | −538.58 | −508.41 | none |
| Changing | Stale | 0.10 | −49.24 | −20.94 | −46.41 | none |
| Changing | Other rule | 0.10 | −49.24 | 18.08 | −42.51 | 73.1% |
| Changing | Stale | 1.00 | −545.13 | −554.93 | −546.11 | none |
| Changing | Other rule | 1.00 | −545.13 | −357.46 | −526.36 | none |

At a price of 0.10 a wrong-market calculation would have to affect about 42.9% of offers in the fixed market or 73.1% in the changing market for this verification policy to break even. These are shares of reports generated under the wrong rule, including cases where it still recommends the right contract. There is no crossover with stale reports or at a price of one. These thresholds are specific to the recorded policies, scenario mix and fee.

## Evidence and cost

A local RTX 5090 served 13,392 valid Nemotron 3.5 Decision 8B calls, with no retries or missed deadlines. There were 13,312 distinct prompts and 80 exact repeats. Every repeat reproduced the action and score vector. Portable Ollama 0.40.26 ran with cloud disabled and the [pinned settings and model digest](2027-01-01-trust.md#reproduction-and-limits). GPU placement was unchanged at 8,179,154,943 model bytes. The service stopped after the run.

| Decision | Calls | Input tokens | Service seconds | Median ms | p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| No adviser | 1,024 | 348,672 | 27.471 | 27.0 | 28 |
| With report | 3,072 | 1,239,552 | 96.994 | 32.0 | 32 |
| Verify or skip | 6,144 | 2,872,320 | 208.413 | 34.0 | 35 |
| With verification | 3,072 | 1,466,880 | 104.425 | 34.0 | 35 |
| Repeat | 80 | 35,973 | 2.649 | 34.0 | 35 |

Startup and warm-up took 5.855 seconds. The batch ran in 447.779 seconds, with 439.952 seconds of service, 34 ms median and 34 ms p95. Inputs totaled 5,963,397 tokens with zero generated tokens. Those costs include hypothetical branches. The extra verification decision alone used 6,144 calls and 208.413 service seconds across both price panels. A deployed optional policy would ask one verification question and one contract question per offer. This was serial inference outside the game.

The verifier rejected 61 deliberate corruptions. It checked all model answers, 128 exact forecast rows and 6,144 conditional policies. The original schedule, three exports and main analysis reproduced byte for byte from the frozen revision and original replies.

| Artifact | SHA-256 |
| --- | --- |
| Windows client | `c14943413ecc5d0f696d08bfbfb86f08edcd10d3818a893b896a0be50d57a03b` |
| Original replies | `7595e6676300a0f85f9e6addac6bd65be4b2c1f7bdd5eab7973fcbe9fa6577a8` |
| Model calls | `5b33cc0f6d45092988c502e6ca4b768dae2b5aed6711a2f372027bc9ead0cc5a` |
| Forecasts | `2852db42d29108b08624fc74939956b816b9cfadb8da4cf8e19e58d9858878b9` |
| Conditional outcomes | `111b687773217c07d2b291036733848bd1d3a192f659e83e1bcbc5db090c68c7` |

## Inspect the evidence

The [plan](2027-01-02-advice.md#run-and-replay) records the schedule, compiler entry point and scoring rules. The [generator](../../research/advice_design.py) and [analysis](../../research/advice_results.py) work offline with Python 3 and the standard library. Run from the repository root.

```sh
python3 -B research/advice_design.py --test
python3 -B research/advice_design.py
python3 -B research/advice_results.py --test
python3 -B research/advice_results.py --history PPPPPF --source stale --prompts
python3 -B research/advice_results.py --history PPPPPF --source other
python3 -B research/advice_results.py
python3 -B research/advice_frequency.py --test
python3 -B research/advice_frequency.py --share 0.10
python3 -B research/advice_chart.py
```

- The [calls](../../research/advice-calls.csv) record the model responses, timing, scores and question hashes. The `source` field identifies the calculation for the evaluator. The supplier never sees that label. Read `history` chronologically and `order` as the displayed sequence of dates. Exclude rows with `repeat=1` from the economic analysis.
- The [forecast table](../../research/advice-bench.csv) records exact fractions for the probability of each history, the true conditional forecast and each faulty alternative.
- The [conditional accounts](../../research/advice-policies.csv) link each verification decision and both possible contract choices to their original call IDs. The quoted `price` is in hundredths of a credit, and monetary results including `fee` are in credits. Meals, missed opportunities and excessive risks are counts or probabilities before multiplying by the history weight. The [chart generator](../../research/advice_chart.py) verifies the figure against the recorded choices.

## Next experiment

Does the supplier respond to the economic cost of verification or to how the price is written? Use fresh cases and a price ladder. Express the same fees in credits and hundredths, vary display order and labels independently, and repeat with all payoffs scaled together. Keep calculator quality fixed and explicit. Compare a direct fee with the same deduction shown in the final payouts. Track purchases at each price, reversals, errors corrected, expected income after fees, household meals and the cost of the extra model question.
