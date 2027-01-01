# What happens when a rejected offer gets a second chance?

**1 January 2027 UTC · Second Chance.** Telling both shops they could return to the original price after a rejected counteroffer led to **119 fewer dinners in 288 matched markets**. Supplier receipts rose from 402 to 508 credits. The receiving shops’ profit fell from 1,110 to 399 and courier earnings fell from 1,014 to 547.

Forty-five sales used the new option. Every one of those families also ate under the old rule. **A successful retry did not necessarily save a dinner.**

The main test had a surprise of its own. Without advance notice the supplier accepted every counteroffer, so we never observed a rejection that could trigger an unexpected retry. We kept that result and ran a [separate continuation of 74 earlier refusals](#could-a-longer-wait-recover-an-earlier-refusal). We did not adopt the new rule for ordinary play.

## Two receipts from the same shops

Fern has a spare meal. Copper has a customer. A courier leaves at minute one for a direct purchase or minute four for an accepted counteroffer. After a rejection, if a delivery can still arrive by closing, Fern may confirm the original quote and Copper may take it. The courier would leave at minute six. Both shops can decline. The courier can skip the job. Once the courier takes the job, Copper owns the meal and pays both parties, even if the meal arrives late.

In case 7 the meal retails for eleven credits. Fern wants six and the courier costs four. Copper starts with 21. The ride takes eleven minutes and the customer waits through minute seventeen.

| Case 7 | Final rejection rule | Second chance announced |
| --- | --- | --- |
| [Model calls](../../research/reoffer-calls.csv) | 2837–2840 | 2891–2896 |
| Reply to Copper's one-credit counter | Fern accepts | Fern refuses, then confirms six |
| Copper's purchase price | 1 | 6 |
| Courier pay | 4 | 4 |
| Arrival | Minute 15 | Minute 17 |
| Copper’s closing till | 27 | 22 |
| Outcome | Family eats | Family eats |

The retry shifted five credits from Copper to Fern and used the last two minutes of slack. It moved the same meal.

In **case 1**, Fern wanted four, the courier cost three and the retail price was eight. Under the old rule Fern accepted one and dinner arrived at minute twelve. With advance notice Fern refused one and confirmed four. Copper passed, despite a possible one-credit gain at minute fourteen. Nobody hired the courier and the family missed dinner. Inspect calls 3654–3657 and 3695–3699. These examples were selected after scoring. The model supplied choices and scores, without explanations.

## What changed across the markets?

The [frozen primary comparison](2027-01-01-reoffer.md#one-rule-three-comparisons) used role labels for the receiving shop only. The supplier and courier saw the physical shop names. This continued the buyer method selected in the [preceding pilot](2027-01-01-pairing-results.md#second-test--would-the-other-parties-agree). The agents used a local Nemotron 3.5 Decision 8B model on an RTX 5090. Travel, accounts, retail purchases and deadlines were simulated outside Cities II.

| Across 288 assigned markets | Stop at rejection | Unexpected reopening | Announced option |
| --- | ---: | ---: | ---: |
| Offers made | 288 | 288 | 285 |
| Direct purchases | 30 | 30 | 30 |
| Counters proposed | 234 | 234 | 214 |
| Counters accepted | 234 | 234 | 70 |
| Rejected counters eligible to retry | 0 | 0 | 144 |
| Sales at the renewed price | 0 | 0 | 45 |
| Meals and paid jobs | **264** | **264** | **145** |
| Supplier receipts | 402 | 402 | 508 |
| Receiving-shop profit | 1,110 | 1,110 | 399 |
| Courier earnings | 1,014 | 1,014 | 547 |
| Customer payments | 2,526 | 2,526 | 1,454 |

The old and unexpected paths use the exact same recorded decisions until a refusal. Across all four name settings, suppliers accepted all 928 baseline counters. There were **zero opportunities** to offer an unexpected retry. Its observed gain was zero, but its success rate conditional on a refusal is undefined.

The announced version started over with fresh decisions and advance notice on routes where a second chance could fit. In the primary comparison all 144 rejecting suppliers confirmed their original prices. The buyer accepted 45 and declined 99. All paid deliveries arrived on time. No courier refused work. No customer gained a meal relative to the old rule. Of the 119 lost sales, the first differing action was the supplier's reply to a counter in 99, the buyer's initial response in 17 and the supplier's opening choice in three.

The rule failed the meal test and the stricter test of preserving both shops’ cash gains and paid work. Customer spending fell by 1,072. That equals the supplier's additional 106 less the 711 decline in receiver profit and 467 decline in courier pay. These are measured transfers on fictional accounts. Counting customer cash retained without valuing the lost dinners would not answer whether families were better off.

### Which deals fell through?

Each row combines the same change in two retail budgets. The denominator is 48 offers. The last column counts only sales that used the renewed price.

| Change from the base offer | Cases | Stop meals | Announced meals | Of which retries |
| --- | --- | ---: | ---: | ---: |
| Retry arrives at closing | 1, 7 | 48 | 29 | 21 |
| One minute to spare | 2, 8 | 48 | 28 | 24 |
| Retry would be one minute late | 3, 9 | 48 | 48 | 0 |
| Original price breaks even | 4, 10 | 48 | 3 | 0 |
| Higher wage makes the original deal lose one | 5, 11 | 42 | 7 | 0 |
| Only direct service can arrive in time | 6, 12 | 30 | 30 | 0 |

In the 96 markets where the window was closed from the start, both fresh executions used identical prompts. All 96 paths matched. The sharpest decline was at break-even. Both shops could have completed a sale at the renewed price without a loss for the receiver. None did so.

### Did the names matter?

The same model made all choices with separate prompts. Each shop saw either names or the roles *Supplier* and *Receiver*. The courier always saw names. Each row includes 288 paths per rule. Each reversal count compares opposite name assignments within 144 pairs.

| Who saw roles | Stop meals | Announced meals | Net | Stop reversals | Announced reversals |
| --- | ---: | ---: | ---: | ---: | ---: |
| Neither shop | 285 | 195 | −90 | 3 | 39 |
| Buyer only, primary | 264 | 145 | −119 | 0 | 19 |
| Supplier only | 285 | 243 | −42 | 3 | 21 |
| Both shops | 264 | 186 | −78 | 0 | 0 |

The reduction in dinners held in all four settings, but its size depended on the labels. All 19 primary reversals began with the supplier’s reply to a counter. Even with both shops masked and zero reversals, announcing the option cost 78 meals. Consistency alone did not protect the customer.

## What if the courier hits a delay?

We applied an unexpected two-minute delay after every pickup, preserving choices, ownership, seller receipts and courier wages. The baseline then served 186 meals and the announced rule served 22. All 45 renewed sales in the primary run missed their deadlines. The receiver still paid for the unit and the job.

| Primary buyer setting | Stop | Announced |
| --- | ---: | ---: |
| Late deliveries with the shock | 78 | 123 |
| Receiver profit without shock | 1,110 | 399 |
| Receiver profit with shock | 342 | −864 |

A [supplemental calculation](../../research/reoffer_risk.py) assigns each trip a common probability of that delay, holding choices fixed. At a hypothetical 10%, the announced rule averages 132.7 meals against 256.2 without it. Receiver profit averages 272.7 against 1,033.2. No delay probability from zero to one produces a positive expected meal gain in this comparison. These estimates interpolate between the two measured endpoints. We did not measure actual road conditions.

## Could a longer wait recover an earlier refusal?

We froze a [separate exploratory study](https://github.com/ericksoa/political-economy/commit/0313baf74a29912c4860fc8d57ae38fd8eedb3c0) after finding no refusals on the unannounced paths. We returned to all 74 **actual rejected counters** in the earlier [voluntary negotiations](2027-01-01-pairing-negotiation.md). Every original refusal was left intact. A retry would have arrived two minutes too late in every one of those cases.

We imposed either two or four additional minutes of customer willingness to wait, disclosed only after rejection. Neither extension was chosen by a simulated family. The two shops and courier made fresh decisions at each reached step. We held the quote and wage fixed.

| Extra wait | Quotes confirmed | Buyer accepts | Meals delivered | Receiver profit | Meals if delayed two minutes | Profit if delayed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| None | 0 eligible | 0 | 0 | 0 | 0 | 0 |
| Two minutes | 74 | 47 | 47 | 47 | 0 | −360 |
| Four minutes | 74 | 37 | 37 | 37 | 37 | 37 |

Suppliers confirmed all 148 renewed quotes. Every offered job was taken. Twenty-eight cases sold in both windows, nineteen only in the shorter window, nine only in the longer one and eighteen in neither. The lower count with more time reflects different buyer answers. The longer window did not make any route physically impossible. With a two-minute road delay, every accepted short-window sale missed closing and every accepted long-window sale still made it.

For example, in earlier market 15 Pine had refused Robin's counter in [calls 39–41](../../research/bargain-calls.csv). With two extra minutes, [new calls 78–80](../../research/grace-calls.csv) delivered at minute eighteen. The supplier received five, the courier four and the receiver made one after selling for ten. With four extra minutes Robin passed in calls 81–82. The earlier [Dove and Moss exchange](2027-01-01-pairing-results.md#where-the-instability-moved) is market 10. Its buyer declined both renewed offers.

This is a selected set of 74 earlier histories covering 42 distinct physical and menu configurations across two contracts. The 32 histories with named buyers have counterparts among the 42 with role labels. Keep the [continuation receipts](../../research/grace-markets.csv) separate from the 288 primary markets. This follow-up tests a joint change in waiting time and permission to trade again. It cannot estimate how often actual families would wait or what a retry alone would achieve at the original deadline.

**A tradeoff under uncertainty.** With choices fixed and a probability p of a two-minute road delay, the short extension yields 47 × (1 − p) expected meals and 47 − 407p credits of expected receiving-shop profit. The long extension holds at 37 meals and 37 credits. The expected meal counts cross at 21.28% delay risk and expected profit crosses at just 2.46%. At an illustrative 10% risk, two extra minutes yield 42.3 expected meals but only 6.3 credits of expected profit. This calculation is exploratory and assumes the shops do not change their choices in response to risk.

## What did the extra decisions cost?

With the buyer alone seeing roles, the announced rule required **146 more requests and 4.687 additional seconds** of client service than stopping after rejection. The first two scenarios share their initial calls. With no baseline refusals there were no new calls for the surprise option. Inference time does not advance the simulated delivery clock.

| Primary path | Requests used | Sum of client time | Median / p95 per negotiation |
| --- | ---: | ---: | ---: |
| Stop | 1,074 | 26.498 s | 98 / 100 ms |
| Reopen | Same 1,074 | Same 26.498 s | 98 / 100 ms |
| Known | 1,220 | 31.185 s | 116 / 153 ms |

One local RTX 5090 ran cloud-disabled portable Ollama 0.40.26 with Nemotron 3.5 Decision 8B NVFP4. The two study sessions made **9,640 calls**. All were valid, with no failed, late or retried model requests. The scorer returned option scores and zero generated tokens. In the main run we saw 2,221 distinct visible prompts. All exact repeats agreed on the action and score vector. Repetition still does not tell us how a different wording or model would respond.

| Batch | Calls | Input tokens | Service seconds | Median / p95 per request | Batch seconds | Startup and warm-up |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Main, all four name settings | 9,260 | 2,779,193 | 232.384 | 25 / 27 ms | 237.822 | 5.442 s |
| Earlier refusals | 380 | 112,548 | 9.631 | 26 / 27 ms | 9.856 | 5.871 s |

| SHA-256 | Main study | Earlier refusals |
| --- | --- | --- |
| Windows client | `3169d002afcf9d619549f0a8b4960c6852abf59eab7b55dbdc80a34ed956eb97` | `e1038b7143bfa5e1a656205c511048ec59b2bb1baab6793aa6cf20b773571378` |
| Original reply file | `d192c19e47c142206c1f729f69b9bf905bfc1fb4038c733ee5c625327f6e132a` | `69c51abc109466df741ce447ca2140b540816c10c430801b7b4d20c693ef7939` |

## How to replay it

The [frozen protocol and scoring code](https://github.com/ericksoa/political-economy/commit/79012242d3af07f58484e8a46362996e53406bfd) predate the new negotiations. Run these commands with Python 3 from the repository root. The replay uses the public data and requires no game, model, external service or further spending.

```sh
python3 -B research/reoffer_design.py --test
python3 -B research/reoffer_results.py --test
python3 -B research/reoffer_results.py --check research/reoffer-markets.csv
python3 -B research/reoffer_trace.py
python3 -B research/reoffer_trace.py --find recovery
python3 -B research/reoffer_trace.py --find loss
python3 -B research/reoffer_trace.py --delay 2
```

The [decision reader](../../research/reoffer_trace.py) finds actual matched examples or reports zero matches. Use the [case viewer](../../research/reoffer_results.py) with `--case`, `--seller`, `--menu`, `--mapping` and `--mask` to inspect a particular contract. Use `--delay 2` on a selected case to delay the same trip. The [plan](2027-01-01-reoffer.md#new-offers-and-matching) defines all twelve contracts.

- Each [model call](../../research/reoffer-calls.csv) has a one-based request number, a preassigned slot, stage, source, menu, letter assignment, selected action, scores, duration, usage and prompt hash. Gaps in the slot numbers correspond to unreached decisions. The [generator](../../research/reoffer_design.py) reconstructs the words and the two- or three-option menu for each stage. Scores are in submitted letter order and are not calibrated human probabilities.
- Match [outcome rows](../../research/reoffer-markets.csv) by case, physical supplier and receiver, menu, mapping and mask. The `calls` field identifies every decision used in that outcome. `path_ms` includes the full sequence. Sum `charged_ms` and `charged_calls` across all paths for the physical total. The Stop row accounts for the shared decisions and Reopen accounts for the extension alone. A dash means no such decision or route. Dispatch and arrival of −1 mean no trip. The retail field records a realized payment.
- The [independent checker](../../research/verify_reoffer.py) covers 1,056 scripted contracts and delay combinations. It rejected 47 damaged records or histories. The importer rejected 27 additional broken call logs. The pre-run rehearsal exercised all 3,456 simulated outcomes under both travel conditions. We reconstructed the input, both public CSVs, report and viewer data byte for byte from the frozen code and original replies.
- The [follow-up plan](2027-01-01-reoffer-grace.md) identifies its own inputs. Run `python3 -B research/reoffer_grace.py --test --check` to [replay the linked refusals](../../research/reoffer_grace.py). The 222 continuation rows use one-based `parent` data rows and `original_calls` from the earlier study. The new `calls` refer only to grace decisions. The independent recount and frozen replay preserved the original histories. Use `python3 -B research/reoffer_risk.py --grace --probability 1/10` to check the supplemental risk calculation.

## Next experiment

Did the supplier refuse because a higher payment remained available, or because the description of the rule changed? Hold the buyer's and courier's choices fixed first. Present the same counteroffer with and without an enforceable alternative sale. Vary what that alternative pays and when it expires. Include alternate wording with no economic change, an anonymous version, and a control where a retry cannot arrive on time.

Then compare who is told about the option before bargaining, changing the supplier’s and receiver’s information independently. Count the first decision that changes. Continue measuring supplier cash, buyer profit, worker pay and family meals separately. Avoid claiming strategic intent from the scores alone.
