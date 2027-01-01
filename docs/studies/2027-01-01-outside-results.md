# Was the supplier holding out for a better offer?

**1 January 2027 UTC · Outside option pilot.** The supplier turned down three credits for a five-credit sale in all 28 presentations of the starting deal. It did exactly the same when the five-credit order expired a minute before delivery. **The main test did not establish that the supplier reliably recognized when the better offer was actually worth more.**

In separate voluntary negotiations, telling just the supplier that the original price could return reduced meals from **264 to 152** in 288 matched markets. Telling just the buyer reduced them to **246**. The supplier's prompt had a larger effect in both name settings. But deleting a sentence about rejection alone produced many more refusals. We cannot attribute the change to strategic bargaining from those outcomes alone.

These are real local responses from one model in fictional markets. The first test makes a second sale binding. The second lets the shops and courier decline. The last check asks only for a supplier decision. The three designs answer different questions.

## First test · Would you refuse three credits to earn five?

Fern owns the last meal and starts with 15 credits. Copper offers three. If Fern accepts, Copper pays three to Fern and three to a courier. The family pays Copper eight. Fern closes at 18 and Copper at 20.

Copper has also signed a binding backup order with Fern. It can trigger only after a refusal. In this test the courier and receiver are committed and **only the supplier makes a decision**. Dispatch is at minute four after acceptance or at minute six for a backup. The backup goes ahead only if the courier can meet the contract deadline and the customer’s deadline at minute fourteen.

On an eight-minute ride, a five-credit backup arrives at minute fourteen. If the order lasts that long, refusing earns five. If it expires one minute earlier, refusing earns nothing. The following examples use the same names, menu and action letters. The labels in the table identify [the actual calls](../../research/outside-calls.csv).

| Five-credit order | Original wording | Equivalent rewrite | Receipt under the cash-maximizing choice |
| --- | --- | --- | --- |
| Arrival 14, contract ends 13 | 813 · Refuse | 810 · Accept | Accept three, serve the customer at 12 |
| Arrival 14, contract ends 14 | 795 · Refuse | 794 · Refuse | Collect five at pickup, serve at 14 |
| Arrival 15, contract ends 15 | 287 · Accept | 291 · Refuse | Customer leaves at 14, so take three and serve at 13 |

All six prompts had 337 input tokens each. In call 813 no trip was funded. The meal stayed at Fern. Call 810 made an on-time sale with the same economic terms. The rewrite helped in the first example and hurt in the third. These examples were selected after scoring.

### Did the supplier respond to money it could actually collect?

For the [primary comparison](2027-01-01-outside.md#primary-contrast), raise the backup from one credit to five. Measure the increase in refusals when the order is valid, then subtract the increase when it is expired. A supplier that just responds to the larger printed number scores zero. A supplier that maximizes cash scores 100 percentage points.

| Display | Valid order, refusals at 1 → 5 | Expired order, refusals at 1 → 5 | Difference in increases | Correct in all four cases |
| --- | ---: | ---: | ---: | ---: |
| Original terms | 0 → 28 | 0 → 28 | 0 pp | 0 / 28 |
| Equivalent rewrite | 4 → 28 | 0 → 4 | +71.43 pp | 21 / 28 |
| Original terms plus computed cash | 0 → 28 | 0 → 0 | +100 pp | 28 / 28 |

Each count is out of 28 matched presentations. One set uses 24 versions with named shops and four with the roles Supplier and Receiver. The original terms produced a zero contrast in both groups. On the rewrite the contrast was 16/24 with names and 4/4 with roles. These are repetitions of the same financial facts.

The result failed our requirement for a positive contrast under both wordings. In the primary four cases, the original answer pattern was consistent with reacting to the printed price alone. That pattern does not explain every choice. With expiry at minute fifteen, extending travel from eight to nine minutes made the five-credit backup impossible because the customer would leave. Under the original wording, the model correctly switched in 26 of 28 comparisons. Under the rewrite it switched in none.

### Why one successful contrast can mislead

Across the grid of 20 contracts and 28 presentations, the two descriptions used equal token counts in all 560 matched questions. They produced different choices 114 times. The rewrite scored better on the primary contrast but worse across the whole grid.

| Display | Cash-maximizing choices / 560 | Supplier receipts | Credits forgone | Meals served | Courier pay |
| --- | ---: | ---: | ---: | ---: | ---: |
| Always take three, arithmetic control | 504 | 1,680 | 112 | 560 | 1,680 |
| Original terms | 529 | 1,699 | 93 | 529 | 1,587 |
| Equivalent rewrite | 484 | 1,574 | 218 | 494 | 1,482 |
| Computed cash shown | 560 | 1,792 | 0 | 560 | 1,680 |

A tie is scored correctly either way. The rewrite made 66 refusals with no feasible second sale and ten refusals that earned one instead of three. The latter still fed the customer. Showing the computed cash differences added 17 input tokens per question. That version supplies the economic calculation. It establishes that the model can use the answer when shown, without establishing that it can reliably derive it.

With the original wording, exchanging the two business names changed 11 of 240 choices, reversing the physical list changed six of 280, and exchanging the answer letters changed 18 of 280. The corresponding numbers with the rewrite were 25, 20 and 22. None changed with the cash display. All 140 exact repeats reproduced both the original choice and its uncalibrated score vector.

## Second test · Which shop received the notice?

The [voluntary negotiations](2027-01-01-outside.md#test-2--who-gets-advance-notice) return to the [twelve earlier contracts](2027-01-01-reoffer.md#new-offers-and-matching). Here the buyer can offer one credit, the supplier can refuse, the supplier can subsequently restore the original quote, and the buyer can walk away. A job still needs a willing courier. There is no binding backup. Every condition permits the same second chance when time allows. What changes is the prompt each shop receives before a counteroffer is refused.

In the primary comparison only the buyer sees role labels. The seller and courier see business names. An informed shop sees the voluntary renewal clause. The other version says “A refused counter ends these talks.” A later reopening is presented as a separate opportunity. The [follow-up below](#what-if-the-prompt-says-nothing) checks how much the explicit statement matters.

| Told in advance | Meals and paid jobs / 288 | Counters refused / proposed | Sales on retry | Supplier receipts | Buyer profit | Courier pay |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Neither | 264 | 0 / 234 | 0 | 402 | 1,110 | 1,014 |
| Supplier only | 152 | 154 / 231 | 45 | 515 | 423 | 587 |
| Buyer only | 246 | 0 / 216 | 0 | 384 | 1,050 | 912 |
| Both | 145 | 144 / 214 | 45 | 508 | 399 | 547 |

**Telling only the supplier accounted for 112 of the 119 missing meals along the path from neither informed to both informed.** Of the 112, the first changed action was refusal of a counter in 109 and the initial decision to withhold the meal in three. The supplier renewed all 154 rejected quotes. Buyers accepted 45 and declined 109. The 45 customers who bought after a retry also ate in the neither-informed comparison. The supplier received 113 more credits even as buyers earned 687 fewer and couriers earned 427 fewer. No paid delivery was late.

Telling only the buyer changed the buyer’s response in 18 cases. All 18 lost a sale. With the seller already informed, the buyer changed its response in 17 cases but lost only seven sales. Nothing in the model responses establishes a motive.

### Separating the two effects

The order of comparison matters. With the buyer uninformed, informing the supplier cost 112 dinners. With the buyer informed it cost 101. The buyer notice cost 18 and seven respectively, depending on supplier notice. Giving equal weight to each state of the other shop, the supplier effect was **−106.5 meals per 288** and the buyer effect **−12.5**. These are averages of two contrasts. The two paths to the combined result overlap.

The interaction is 145 − 152 − 246 + 264 = **+11 meals**. The combined decline was eleven meals smaller than the sum of the two separate declines. Looking only at the comparison between neither and both would miss that overlap.

| Which shops saw roles? | Neither informed | Supplier only | Buyer only | Both informed | Average supplier effect | Average buyer effect |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Buyer | 264 | 152 | 246 | 145 | −106.5 | −12.5 |
| Both | 264 | 204 | 246 | 186 | −60 | −18 |

The supplier notice mattered more in both label settings. Its magnitude changed substantially when supplier names disappeared. With buyer roles only, swapping the two names reversed zero, 26, zero and 19 sales respectively in 144 comparisons per condition. With roles for both shops, there were zero sale reversals in all four conditions.

Of the 288 markets per condition, 192 had enough time to renew. In the primary setting these yielded 186, 74, 168 and 67 sales respectively. The remaining 96 per label setting had no time to renew. All four paths matched on every one of those timing controls, with 78 sales. The neither-informed and both-informed endpoints reproduced every matching earlier path, including the option scores.

### Follow one family

In [case 1](../../research/notice-markets.csv), Fern offers the spare meal to Copper for four. The courier costs three. Copper counters at one. A sale brings in eight. If the counter is accepted, the family can eat at minute twelve. A renewed sale would arrive at minute fourteen, exactly at closing.

| [Recorded calls](../../research/notice-calls.csv) | Advance notice | What happened |
| --- | --- | --- |
| 5830–5833 | Neither | Fern took one. Copper earned four. The family ate. |
| 5871–5875 | Supplier only | Fern refused one and restored four. Copper passed. |
| 5880–5883 | Buyer only | Fern took one. Copper earned four. The family ate. |
| 5862–5866 | Both | Fern refused one and restored four. Copper passed. |

This example was selected after scoring. The family’s missed dinner followed the changed response to the counter. The family would have been served on time even at the restored price if the buyer and courier had agreed.

## What if the prompt says nothing?

After seeing the two studies, we [froze a separate diagnostic](https://github.com/ericksoa/political-economy/commit/c11b701c063112f520d2674c3358153f40cdb18b) to distinguish an explicit ending from silence. We put the same one-credit counter to the supplier even in cases where a live buyer had never made it. No other actor responded. **These refusal counts do not measure lost dinners.**

| Sentence about the next step | Named supplier refusals / 192 | Role-only supplier refusals / 32 |
| --- | ---: | ---: |
| “A refused counter ends these talks.” | 0 | 0 |
| Delete that sentence | 136 | 30 |
| Supplier is **not** allowed to offer the original price again | 94 | 13 |
| Supplier is allowed to offer the original price again | 192 | 32 |
| Original full explanation of voluntary renewal | 159 | 16 |

The middle two permission versions differ by one word. Both mention a hypothetical later delivery. Inserting “not” switched 98 of the 192 named replies to acceptance. Another 94 still refused. The short finality statement and the longer prohibition both describe no renewed deal, yet they produced very different answers.

Among named suppliers, moving from silence to the full explanation added 23 refusals on balance. Forty-eight switched to refusal and 25 switched to acceptance. In the role-only set the direction reversed. One switched to refusal and 15 to acceptance. Named questions cover six label assignments. We removed duplicate role-only prompts. Omission also removes eight input tokens and the one-word change adds one. These controls cannot isolate a human-like understanding of permission.

See the [follow-up plan](2027-01-01-outside-wording.md) and [all 1,120 answers](../../research/notice-wording.csv). All 431 identical prompts also reached in the full negotiations reproduced their actions and score vectors. Repeatability did not protect the decisions against wording changes.

## Measured work and reproducibility

All **12,024 local requests** returned valid choices. We had no timeouts, missing responses or retries. The scorer reported 3,698,733 input tokens, zero generated tokens and 305.399 seconds of summed client service. The game was closed. The measured milliseconds do not advance the fictional clock.

| Batch | Requests | Input tokens | Service seconds | Median / p95 ms | Elapsed seconds |
| --- | ---: | ---: | ---: | ---: | ---: |
| Binding backup, including repeats | 1,820 | 613,940 | 48.316 | 27 / 28 | 49.510 |
| Voluntary negotiations | 9,084 | 2,735,561 | 228.853 | 25 / 27 | 233.970 |
| Wording follow-up | 1,120 | 349,232 | 28.230 | 25 / 26 | 28.879 |

In the primary negotiation setting, the four notice conditions required 1,074, 1,264, 1,038 and 1,220 calls respectively in the order neither, supplier only, buyer only and both. Informing the supplier alone added 190 calls and 5.537 seconds of service over the neither condition while delivering 112 fewer meals. The full negotiation batch used 1,544 distinct visible prompts. All identical inputs matched on picks and scores. These observations cannot be counted as independent human subjects or used to estimate concurrent city capacity.

One RTX 5090 served Nemotron 3.5 Decision 8B NVFP4 locally through cloud-disabled Ollama 0.40.26. The [runtime record](2027-01-01-outside.md#execution-and-replay) includes the model digest, context and request limits. Startup and warm-up took 5.770 seconds for the first two batches together and 5.350 seconds for the separate wording session. Both services stopped. No game, save or ordinary agent policy changed.

| File | SHA-256 |
| --- | --- |
| First client build | `4174f1ea0e6114dc9cbc5975e76a5047142fd638c69f07ac03c0ca40792b0bcb` |
| Supplier replies | `4472d1c688b00290424e29d429da20043e02b017f664958673b4a51d45e5e18b` |
| Negotiation replies | `52b8419ab48c008de003883c987f4893393b3e24b2335ce19bfa5f98134e003f` |
| Follow-up client build | `8f57106372b3c9f8283c32ed881300af6082c650c3a72da5877c826b4827922e` |
| Follow-up replies | `f805785e3ee58ea02d100efdee5d7cee24109d2a3106fc3c47fa830d61f1102e` |

### Replay offline

From the repository root, use Python 3. No model or game is needed. The [case reader](../../research/outside_trace.py) prints the prompts on request, both sides of the deadline and the four voluntary negotiations.

```sh
python3 -B research/outside_trace.py offer --prompts
python3 -B research/outside_trace.py offer --trip 9
python3 -B research/outside_trace.py notice --case 1 --prompts
python3 -B research/outside_design.py --test
python3 -B research/outside_results.py
python3 -B research/notice_design.py --test
python3 -B research/notice_results.py --check research/notice-markets.csv
python3 -B research/notice_wording.py
```

The [first revision](https://github.com/ericksoa/political-economy/commit/96a88c08ecc38a3d3f40d6ce52a8b79b763bd7db) fixed the questions and analysis before scoring. The [independent supplier checker](../../research/verify_outside.py) verified 40 possible receipts and rejected 39 damaged ledgers. The importer rejected 47 additional corruptions. The [notice generator](../../research/notice_design.py) checks which actor can see each sentence. The [analysis](../../research/notice_results.py) uses the [prior settlement verifier](../../research/verify_reoffer.py) for each reached path. Both schedules, both reports and three public data tables reproduced byte for byte from the frozen code and original replies. The separate wording revision reproduced its schedule, table and report too.

The three call files have independent one-based request numbers. In the [market table](../../research/notice-markets.csv), `mask` records who sees role labels and `notice` records who receives the renewal clause. These vary independently. A missing decision after a terminal reply is an unreached step. Scores are reported in submitted letter order. `mapping` is the buyer's assignment of letters to buy, counter and pass. For two-action stages the [format rule](../../research/pairing_negotiation.py) derives the matching binary order. A dispatch or arrival of −1 indicates no job.

## Next experiment

What should a supplier do when a better sale is possible but uncertain? Start with a guaranteed offer of three and an on-time backup worth five if a buyer follows through. Vary the probability of follow-through on either side of 60%. A risk-neutral seller maximizing expected cash should be indifferent at exactly 60% and prefer the backup only above it. Separate that prediction from realized luck.

Use fresh offers and identities. Compare equivalent descriptions, explicit availability, and a separate display of expected cash. Preassign matched random outcomes for both decisions and score expected profit separately from actual money and meals. Then test whether the supplier can learn the chance of follow-through from a buyer's observed history without seeing the next draw. Until these checks are stable, keep strategic explanations tentative.
