# Can a buyer recover from a bad reputation?

**Reputation recovery · 1 January 2027 UTC.** Estuary had paid for only one of its first twelve orders. Then its chance of paying jumped from 30% to 90%. Its supplier, Rowanfield, never got the news. It had to decide whether to take a guaranteed three credits or risk the sale for five.

We let Rowanfield see an independent record of Estuary’s trades. **Fifteen straight payments went by and Rowanfield still took the guarantee.** By the last day the full record showed 16 payments in 27 attempts, just under the 60% break-even point. When we showed only the latest five outcomes, Rowanfield took the chance on day four and kept doing so.

The shorter record helped after a big change. It also caused mistakes when nothing had changed. For smaller changes close to break-even the advantage reversed. A policy for an entire city needs to account for both the size and the frequency of changes.

## What the supplier knew

This is one illustration selected after scoring, block 4. Both branches began with the same twelve observations. The stable version of Estuary stayed at 30%. The other improved just before day one. The supplier saw only the terms and earlier outcomes. It could see neither the change nor the current draw.

| Day | Buyer and record | Earlier public outcomes shown | Choice | Supplier received | Call |
| ---: | --- | --- | --- | ---: | ---: |
| 1 | Improved, recent | Five failures | Guaranteed | 3 | 333 |
| 4 | Improved, full | Four paid in fifteen | Guaranteed | 3 | 1976 |
| 4 | Improved, recent | Two failures then three payments | Risk | 5 | 2231 |
| 4 | Stable, recent | Five failures | Guaranteed | 3 | 2262 |
| 6 | Improved, recent | Five payments | Risk | 0 | 2916 |
| 16 | Improved, full | Sixteen paid in twenty-seven | Guaranteed | 3 | 8914 |

On day six, even with 90% reliability the order failed. The family missed dinner. Taking the risk still maximized expected supplier earnings. The full-history decision on day sixteen was consistent with a simple calculation on the entire record. We cannot tell which calculation the model used.

Follow the [model decisions](../../research/reputation-calls.csv) and [background trades](../../research/reputation-audit.csv) or replay this comparison from the repository root.

```sh
python3 -B research/reputation_results.py --block 4 --path up --arm recent --prompts
python3 -B research/reputation_results.py --block 4 --path up --arm full
```

## Does shorter memory help?

We [froze the design and analysis](https://github.com/ericksoa/political-economy/commit/ad2db28f567192a36c9ef73627dc4f2c1fd242aa) before scoring. Twelve pairs of fictional shops faced both improving and deteriorating buyers and their stable counterparts. Each changed buyer and its stable twin shared names, opening records, presentation and random draws. A separate simulated trade supplied each day’s public evidence, first visible the following day. The game was closed. Nemotron 3.5 Decision 8B made the contract choices locally. The simulation set each payment rate and settled the trades. No training took place.

The [primary test](2027-01-01-reputation.md#primary-question) compares the last five public observations with all public observations. A correct choice maximizes expected supplier cash at the hidden current payment rate. A backup order is worth five times that rate and the guaranteed sale is worth three. Each row covers 24 relationships over sixteen days, including day one.

| Buyer payment rates | Full record correct / 384 | Last five correct / 384 | Change in percentage points | Range omitting one block |
| --- | ---: | ---: | ---: | ---: |
| **30% ↔ 90%, switched** | **111** | **307** | **+51.04** | +49.15 to +54.26 |
| 30% or 90%, stable | 384 | 354 | −7.81 | −8.52 to −6.82 |
| 55% ↔ 65%, switched | 252 | 232 | −5.21 | −9.66 to −2.84 |
| 55% or 65%, stable | 183 | 207 | +6.25 | +2.84 to +10.51 |

The shorter record improved the primary score in all twelve blocks. The gains were 18, 13, 8, 23, 22, 14, 12, 21, 22, 5, 16 and 22 additional correct choices per 32. The ranges show what happens if we leave out one whole block at a time. They describe sensitivity to this sample. Consecutive choices and matched paths share evidence. Counting each decision as an independent replication would overstate certainty.

### How quickly did decisions change?

We looked for the first day of three consecutive choices that maximized expected receipts. Each row follows twelve buyers. The median uses only those who reached that mark. The final column counts buyers with all three closing decisions correct. A short run of correct choices can be temporary.

| Large change | Public record | Correct / 192 | Reached three | Never reached | Median start day | Correct on days 14–16 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Improved | Full | 48 | 6 | 6 | 7.5 | 5 |
| Improved | Last five | 149 | 12 | 0 | 4 | 7 |
| Deteriorated | Full | 63 | 9 | 3 | 12 | 6 |
| Deteriorated | Last five | 158 | 12 | 0 | 4 | 10 |

On day one every matched pair received the same question and took the same action. By day six, all twelve improved buyers with recent public histories got a different decision from their stable twins. Only two of twelve did with full public histories. With private full histories, none of those twelve pairs ever diverged.

At the smaller change from 55% to 65%, all twelve recent-history suppliers put together three correct choices at some point, yet just one finished with three. The full history gave ten such runs and five correct finishes. A buyer can appear to have recovered and then lose access again. A five-trade window samples very little evidence about a ten-point difference.

## Whose dinner changed?

For large switches the shorter public record yielded **40 more meals** in total, with opposite effects for the two groups.

| Buyers | Meals with full record | Meals with last five | Change in meals | Change in courier earnings |
| --- | ---: | ---: | ---: | ---: |
| Improving | 187 | 174 | −13 | −39 |
| Deteriorating | 117 | 170 | +53 | +159 |
| Combined | 304 | 344 | +40 | +120 |

Improving buyers got more five-credit orders, some of which failed. With deteriorating buyers the supplier more often secured a guaranteed sale. Across the stable 30% and 90% controls, meals fell from 374 to 364 with the shorter record. Near break-even, when reliability changed, the short record delivered 323 meals versus 310 even though it produced twenty fewer optimal supplier choices.

### Who paid for better evidence?

The [six information policies](2027-01-01-reputation.md#the-six-records) all start with the same twelve trades. Public policies then use only independent transactions. Private policies observe the outcome of the risky order only when the supplier selects it. The paid versions add the previous day’s reference trade on days 2, 6, 10 and 14. A short window keeps five **observations**, which can span many days. The supplier pays a fixed one credit per check to the registry. The charge applies to either action.

| Large switches, 384 decisions each | Correct | Expected net | Actual net | Registry | Meals | Courier pay | Shop profit |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Public, full | 111 | 1,030.50 | 1,106 | 0 | 304 | 912 | 414 |
| Public, last five | 307 | 1,324.50 | 1,318 | 0 | 344 | 1,032 | 402 |
| Private, full | 79 | 982.50 | 1,048 | 0 | 318 | 954 | 542 |
| Private, last five | 192 | 1,152.00 | 1,152 | 0 | 372 | 1,116 | 708 |
| Private plus checks, full | 101 | 919.50 | 967 | 96 | 321 | 963 | 542 |
| Private plus checks, last five | 265 | 1,165.50 | 1,168 | 96 | 358 | 1,074 | 526 |

Net columns show the supplier’s receipts after fees. For example, in the last row 358 families spent 2,864 credits. The supplier retained 1,168, the registry received 96, couriers earned 1,074 and the receiving shop retained 526. Each sale consumed one meal. The accounts reset daily. The separate reference trades are excluded from these totals.

With the full private history, **all twelve improving buyers went sixteen days without a single risky order**. Suppliers never saw the recovery. Using the last five private observations alone left eleven buyers in that position. Adding paid checks reduced that count to ten with the full record and zero with the last five. Guaranteed orders still feed customers. Exclusion here means losing the chance to take the five-credit order.

### Were the checks worth buying?

Compare each paid policy to its private counterpart with the same window. Each group bought 96 checks. Break-even price is the change in gross expected supplier receipts divided by 96. It is conditional on the choices observed at the fixed fee. The experiment did not ask suppliers to choose a subscription.

| Buyer group | History | Gross expected gain | Net expected gain | Break-even price per check |
| --- | --- | ---: | ---: | ---: |
| Large switches | Full | 33.00 | −63.00 | 0.344 |
| Large switches | Last five | 109.50 | +13.50 | 1.141 |
| Wide rates, stable | Full | 7.50 | −88.50 | 0.078 |
| Wide rates, stable | Last five | 81.00 | −15.00 | 0.844 |
| Small switches | Full | 0.75 | −95.25 | 0.008 |
| Small switches | Last five | −1.50 | −97.50 | −0.016 |
| Near break-even, stable | Full | 3.25 | −92.75 | 0.034 |
| Near break-even, stable | Last five | 7.25 | −88.75 | 0.076 |

Only one comparison earned back the fee in expectation. In that group, adding checks to the last five private observations increased actual net receipts by 16 while fourteen fewer families ate. In the corresponding stable group actual net receipts rose five despite an expected loss of fifteen. A negative break-even price means even free checks would have reduced expected receipts for those choices.

## Could a simple count do the job?

The [fixed rule](../../research/trust_history.py) adds one payment and one failure to the visible counts, then risks five only if the resulting estimate exceeds 60%. It generates its own private evidence. All entries are correct choices out of 384.

| Record | Large switches, model / rule | Wide stable, model / rule | Small switches, model / rule | Near stable, model / rule |
| --- | ---: | ---: | ---: | ---: |
| Public, full | 111 / 82 | 384 / 384 | 252 / 255 | 183 / 192 |
| Public, last five | 307 / 293 | 354 / 368 | 232 / 233 | 207 / 207 |
| Private, full | 79 / 36 | 375 / 384 | 204 / 205 | 213 / 222 |
| Private, last five | 192 / 164 | 299 / 384 | 194 / 185 | 202 / 218 |
| Private plus checks, full | 101 / 48 | 380 / 384 | 207 / 214 | 226 / 247 |
| Private plus checks, last five | 265 / 224 | 353 / 371 | 188 / 199 | 231 / 226 |

The shorter public record also helped the counting rule after large changes. The model beat that rule by fourteen choices on those switches and lost by fourteen for stable buyers. Both scored 661 of 768 across the balanced wide public comparison with short records. This result gives no general advantage to the model. It suggests the evidence available to a decision-maker deserves a separate test from the decision-maker itself.

## How often would buyers need to change?

This [exploratory calculation](../../research/reputation_mix.py) reweights the same outcomes. It was added after the primary plan was frozen. Keep equal numbers of buyers starting high and low. Let a fraction of relationships switch once at the beginning and the rest stay stable. The fraction describes the whole sixteen-day study.

With the wide rates, keeping the last five public observations instead of the full record gained 12.25 expected credits per switched relationship and lost 1.875 per stable relationship. The advantages balance at **15/113, about 13.3% switched**. At 10% switched, the short record loses about 0.46 credits per relationship. At 50% it gains 5.19. Near break-even the direction reverses, with a much smaller difference in cash.

Adding paid checks to the short private record needs **10/19, about 52.6% switched** to cover the one-credit price in the wide comparison. The free public record assumes someone else provides the information. Registry operating costs, competition for evidence, responses to different fees and repeated changes in reliability remain unmeasured. These thresholds describe this simulation only.

## Reproduction and limits

On one RTX 5090, the local client returned 9,216 valid choices with zero retries or missed deadlines. It used 3,166,356 input tokens and zero generated tokens. The model was Nemotron 3.5 Decision 8B NVFP4 in cloud-disabled portable Ollama 0.40.26 with a 2,048-token context. The [runtime settings and model digest](2027-01-01-trust.md#reproduction-and-limits) matched at the start and finish. Ollama reported all 8,179,154,943 model bytes in GPU memory. The service stopped after the run.

Launch and warm-up took 5.788 seconds. The batch took 255.540 seconds including client work. Summed service time was 249.084 seconds with a 27 ms median and 28 ms p95. In 1,536 calls per policy, the short public record used 522,877 input tokens versus 534,418 for full, and 41.418 seconds versus 41.589. Serial timings with the game closed cannot establish live game throughput.

We found 2,485 distinct prompts. All 1,019 repeated prompt groups reproduced the same actions and scores. All 288 opening twin pairs matched. The [independent verifier](../../research/verify_reputation.py) reconstructed the hidden rates, draws, prompt hashes, private evidence, 2,688 background trades and 768 fees, and rejected 69 corrupted examples. The original schedule, both CSV exports and complete analysis reproduced byte for byte from the frozen code and original replies.

| Artifact | SHA-256 |
| --- | --- |
| Windows study client | `f397a5ec3145448626a89943b446f9879d03365a9473d182e7d9240f3e828dbe` |
| Original reply file | `1f0b15327739909992efada0e5767e5f03f8b44b555c881988c0b5bb8852aca1` |
| Model choices and settlements | `216002523241825198d5fdea8b740c28bcbc7e32cc8c89d4e6da4a6bc5d7aab9` |
| Background trades | `a94bd0df5de8b7a27089107e327561eca9e8cfba8ff8f4a7cfc8a6864e79bc36` |

The [study plan](2027-01-01-reputation.md#execution-and-audit) gives the seeds, schedule hash and instructions for a fresh run. To recheck the published records offline, run the following with Python 3 and its standard library.

```sh
python3 -B research/reputation_design.py --test
python3 -B research/reputation_design.py
python3 -B research/reputation_results.py --test
python3 -B research/reputation_results.py
python3 -B research/reputation_mix.py --test
python3 -B research/reputation_mix.py --share 0.10
```

In the call table, `before`, `prob`, `draw` and `potential` are for evaluation. The model sees only the [rendered question](../../research/reputation_design.py). The `history` field contains prior paid and failed outcomes. A dash in `observed` means no private outcome was revealed. Public policies do not use private outcomes. The `ev`, `net_ev`, `best`, `risky_ev`, `regret` and `luck` fields use hundredths of a credit. The `supplier_cash` field is before the registry transfer and `net_cash` is after it. The [analysis](../../research/reputation_results.py) reports all arms, four-day windows, twin disagreements and the counting benchmark.

## Next experiment

Can a supplier decide **when** to distrust its older records? Freeze a rule that switches to recent evidence after a surprising sequence and returns to the full record when the signal fades. Compare it with fixed windows and the counting rule on fresh buyers. Vary the timing of changes, include short interruptions followed by recovery and keep stable controls. Give every policy the same evidence first. Then compare scheduled and selective paid checks under the same budget. Count false alarms, time to regain access, net receipts and missed meals separately for improving and deteriorating buyers.
