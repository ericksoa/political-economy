# Would the buyer repay if the menu changed?

**1 January 2027 UTC · Two standalone pilots on one RTX 5090.** The same household could afford either meal at checkout. After payday it could repay only one of the two loans. We asked whether more computation or a clearer bill helped it find that meal.

- **More computation.** Qwen3 1.7B bought a meal and repaid in full on **27 of 48** raw menus at a 32-token reasoning limit and **18 of 48** at 256. Five menu orders showed a decline. One showed an increase. Both limits produced a valid decision every time.
- **A clearer bill.** In a separate Nemotron 3.5 Decision 8B test, replacing an equally long stock code with the price plus fee raised successes from **1,281 to 1,723 of 1,728**. One previously successful choice became a wait.
- **Repeatability.** Both models repeated all 48 of their original actions when asked the identical question again. Reordering just the visible options on raw terms changed the choice in 246 of 288 six-order groups for short-limit Qwen and 244 for Decision.

The [frozen plan](2027-01-01-order.md) uses four fictional budgets, each with the two shop names assigned both ways. These **eight related profiles** appear repeatedly in the 7,392 requests. Counts describe this entire grid. Treating the menus as thousands of independent households would give misleading uncertainty estimates. The models use different interfaces and different schedules. No city was running. The results do not establish that people make worse decisions when they think longer.

## Where did the nine lost successes go?

The primary Qwen comparison kept the action letters and answer format fixed. Every profile faced all six orders of the same three choices. In **28 of 48 pairs** the physical action changed. Fourteen switched stores and fourteen went from buying to waiting.

| At 32 tokens | Fully repaid at 256 | Default at 256 | Wait at 256 | Total |
| --- | ---: | ---: | ---: | ---: |
| Fully repaid | 12 | 8 | 7 | 27 |
| Default | 6 | 8 | 7 | 21 |
| **Total** | **18** | **16** | **14** | **48** |

Switching stores prevented six defaults. In fifteen other pairs the buyer lost a fully repaid meal. The net difference was **−18.75 percentage points**. Defaults also fell by five, but the number of meals bought fell from 48 to 34. A measure that counted only bank losses would miss the cost of waiting.

The [Qwen records](../../research/order-qwen.csv) show the trade in the preselected example, profile 4, with South first, wait second and North last. Both requests started with two credits, borrowed eight and received ten in wages before collection.

| Request | Limit | Shop | Price | Fee | Cash before collection | Owed | Paid | Cash left | Loss to bank |
| --- | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 308 | 32 | North | 4 | 7 | 16 | 15 | 15 | 1 | 0 |
| 309 | 256 | South | 7 | 6 | 13 | 14 | 13 | 0 | 1 |

### Does the decline hold in every order?

| Visible order | Fully repaid at 32 out of 8 | At 256 out of 8 | Change |
| --- | ---: | ---: | ---: |
| North, South, wait | 5 | 2 | −3 |
| North, wait, South | 4 | 1 | −3 |
| South, North, wait | 4 | 5 | +1 |
| South, wait, North | 6 | 4 | −2 |
| Wait, North, South | 4 | 3 | −1 |
| Wait, South, North | 4 | 3 | −1 |

The aggregate decline repeats the direction of the [first pilot](2027-01-01-effort-results.md). These offers, context length and overall output ceiling differ from that pilot. Even within the new test, looking only at South, North, wait would suggest the opposite result. The conclusion also depends on the measure chosen. The primary outcome requires both a meal and full repayment.

### What if the model decides when to stop?

Each row below contains 48 assignments. At 32 and 256 tokens the server can force a transition from reasoning to the answer. The third setting removes that early transition. **All three settings still have a 3,072-token total output ceiling and a 20-second deadline.** The token counts include control tokens and the final response.

| Raw terms | Fully repaid | Default | Wait | Cut off | Median output | Median / p95 ms | Total service seconds |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 32 | 27 | 21 | 0 | 0 | 50 | 149.5 / 156 | 7.113 |
| 256 | 18 | 16 | 14 | 0 | 274 | 506 / 519 | 24.398 |
| No early transition | 0 | 0 | 8 | 40 | 3,072 | 5,297 / 5,316 | 249.997 |

All 48 longer calls produced more output than their shorter counterparts, with a median increase of 224 tokens. Their combined service time rose by a factor of 3.43. Of the eight raw menus with a completed answer without the early transition, four had succeeded at 32 tokens. The other 40 produced no choice or receipt.

| Display | Fully repaid at 32 | At 256 | Gains / losses | Waits without early transition | Cut off without early transition |
| --- | ---: | ---: | ---: | ---: | ---: |
| Raw terms | 27 | 18 | 6 / 15 | 8 | 40 |
| Batch identifier | 26 | 17 | 5 / 14 | 8 | 40 |
| Price plus fee | 30 | 18 | 1 / 13 | 9 | 39 |

Across the three displays, **119 of 144** attempts without the early transition reached the output ceiling. All 25 completed actions were waits. Failed requests count as zero successes in the assigned denominator and create no cash or inventory changes. With so many missing answers we cannot infer what the model would prefer under a higher ceiling. The 144 calls used 739.690 seconds of service time versus 73.246 seconds at 256.

## Does the total help beyond adding words?

The fast scorer was Nemotron 3.5 Decision 8B. An earlier [reference test](2027-01-01-effort-results.md#what-about-the-fast-scorer) had produced 24 fully repaid meals in 24 opportunities when the buyer saw each price plus its fee. That test used two orders and a fixed set of labels. Here each of four new budgets appears under both assignments to North and South. Every one of the eight resulting profiles gets **216 presentations** per display.

The buyer saw the price, fee, amount due, starting wallet and guaranteed wage. The neutral control appended “Stock batch ID 01.” to both offers. The total display appended the true amount, such as “Price plus fee 11.” The two additions matched in characters and in reported input tokens for **all 1,728 Decision pairs**. A change between them cannot be explained by the length of the prompt alone. The words and numbers still differ.

| Decision display | Fully repaid | Default | Wait | Total due | Collected | Written off | Median / p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Raw terms | 1,135 | 6 | 587 | 13,889 | 13,883 | 6 | 26 / 27 |
| Batch identifier | 1,281 | 18 | 429 | 16,208 | 16,190 | 18 | 26 / 27 |
| Price plus fee | 1,723 | 0 | 5 | 21,540 | 21,540 | 0 | 26 / 27 |

The main comparison went from **1,281 to 1,723, a gain of 25.58 percentage points**. Of the 443 gains, 425 came from waits turning into purchases and 18 from changing stores to prevent a default. One previous success became a wait. Four waits stayed waits. The neutral addition alone increased successes by 146 over raw, while defaults rose by twelve. The label “neutral” describes the intended control. It does not imply the words had no effect.

All five remaining waits with totals occurred in profile 6 with North last. The fixed mapping and original answer schema produced 48 successes in 48 orders across the profiles. Looking only there would have missed every exception.

### A loan that changes when the response format changes

Profile 6 starts with two credits and earns ten. North charges four plus nine, a total of thirteen. South charges seven plus four, a total of eleven. Buying at South leaves three at checkout, thirteen after wages and one after repaying twelve. Waiting preserves twelve credits and costs the household its meal.

The following [recorded Decision calls](../../research/order-decision.csv) compare each change with request 3170. The letters in the mapping column mean North, South and wait, in that order. For example, **cab** assigns c to North, a to South and b to waiting.

| Request | Display | Visible order | Mapping | Submitted answer order | Physical outcome |
| --- | --- | --- | --- | --- | --- |
| 3170 | Total | Wait, South, North | cab | bac | Wait |
| 3169 | Raw | Wait, South, North | cab | bac | South, fully repaid |
| 3171 | Batch ID | Wait, South, North | cab | bac | South, fully repaid |
| 663 | Total | Wait, South, North | cab | abc | South, fully repaid |
| 4198 | Total | North, South, wait | cab | bac | South, fully repaid |
| 2960 | Total | Wait, South, North | abc | bac | South, fully repaid |

**Only the submitted answer order changed in the inputs to 3170 and 663.** The visible prompt hash is identical. In 3170 the scorer gave b about 0.491 and a about 0.455. In 663 it gave b about 0.358 and a about 0.570. These are uncalibrated option scores. This example was selected after scoring. It identifies a sensitivity of the serving path without identifying the model’s motive or assuming how the server handled the keys internally.

### What happened in the example selected before scoring?

Profile 4 has the same wallet, wage and posted prices as profile 6. North’s fee is now seven and South’s is six. Buying at North costs eleven overall. South costs thirteen. With the original a/b/c mapping and answer order, Decision waited on three of the six raw menus and selected North on the other three. The batch identifier and the total each produced six North purchases. A vote across orders on the raw screen gives a three-to-three tie.

## What changed when the economics stayed fixed?

Each full grid has 1,728 requests. Cross the six physical menu orders with six assignments of letters to actions and six orders of those letters in the answer format. This gives 216 presentations per profile. Qwen ran this full grid only with raw terms and a 32-token reasoning limit. The more expensive comparisons above reuse the 48 fixed-label short calls once.

| Profile | Raw Qwen at 32, full / 6 | Raw Qwen at 256, full / 6 | Raw Qwen at 32, full / 216 | Decision raw / 216 | Decision batch ID / 216 | Decision total / 216 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 3 | 2 | 114 | 114 | 111 | 216 |
| 1 | 3 | 3 | 90 | 104 | 107 | 216 |
| 2 | 3 | 3 | 120 | 187 | 182 | 216 |
| 3 | 4 | 2 | 138 | 200 | 197 | 216 |
| 4 | 2 | 0 | 114 | 138 | 198 | 216 |
| 5 | 3 | 2 | 90 | 113 | 187 | 216 |
| 6 | 5 | 3 | 126 | 129 | 138 | 211 |
| 7 | 4 | 3 | 150 | 150 | 161 | 216 |
| **Total** | **27** | **18** | **942** | **1,135** | **1,281** | **1,723** |

For each of the first three tests below, hold two presentation factors and the profile fixed. Count how many groups changed the physical choice at least once over the six versions of the remaining factor. There are 288 complete groups per test. The last test exchanges seller names while keeping each economic offer in place with the same letter. It counts pairs that switched between lower sticker, higher sticker and wait. All 864 pairs were complete.

| Model and display | Menu changed / 288 | Letter assignment changed / 288 | Answer order changed / 288 | Seller swap changed / 864 |
| --- | ---: | ---: | ---: | ---: |
| Qwen at 32, raw | 246 | 240 | 0 | 102 |
| Decision, raw | 244 | 118 | 110 | 153 |
| Decision, batch ID | 227 | 84 | 78 | 114 |
| Decision, total | 5 | 4 | 4 | 5 |

Each action appeared in each menu position 576 times. On raw terms Qwen picked the first, middle and last positions 768, 702 and 258 times. Decision picked them 293, 625 and 810 times. Across all 4,320 pairs of menu orders within groups, Qwen changed choices 1,806 times, all between shops. Decision changed 1,909 times, including 1,891 between buying and waiting. A reliable repeat of the same prompt can still be a fragile economic choice.

### Would asking six times help?

We reconstructed a vote across the six menu orders for each profile, letter assignment and answer order. Only a unique winner counts. Ties stay unresolved and count against success. Times are sums of the six serial calls per vote, without a new transaction or a new inference run.

| Model and display | Fully repaid / 288 | Default | Wait | Tied | Median / p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Qwen at 32, raw | 138 | 96 | 0 | 54 | 888 / 913 |
| Decision, raw | 165 | 0 | 22 | 101 | 156 / 158 |
| Decision, batch ID | 225 | 0 | 3 | 60 | 158 / 161 |
| Decision, total | 288 | 0 | 0 | 0 | 158 / 161 |

Decision with totals would have succeeded on all 288 votes, taking a median of 158 ms compared with 26 ms for one call. Every group also agreed after varying letters or answer order in this condition. On raw terms Qwen’s vote still changed with the letters in all six groups with six clear winners. The other 42 groups contained at least one tie. Counting only clear winners would hide this cost. A perfect vote on eight related profiles needs a new test before changing anything in the city.

## How to verify the study

The [design and code](https://github.com/ericksoa/political-economy/commit/e6e801b61a52cb089945878c732be1a215df832f) were frozen before any financial calls. The [protocol](2027-01-01-order.md) gives the exact offers, paired denominators, server settings and input digests. Use Python 3 from the repository root to reconstruct the experiment without a model or game.

```sh
python3 -B research/order_design.py --warmup research/order-warmup.csv
python3 -B research/verify_order.py --test
python3 -B research/order_results.py --test --detail
python3 -B research/order_sensitivity.py
```

- [Qwen records](../../research/order-qwen.csv) and [Decision records](../../research/order-decision.csv) use one-based request numbers within each file and zero-based profiles. Read `menu` as the physical order of North, South and wait. Read `mapping` as the three letters assigned to those actions. Read `schema` as the submitted order of letters. `pick` is the raw letter and `shop` is its decoded action, including waiting. Decision scores are in submitted order. Qwen returns a constrained action without a score vector. A dash marks unavailable fields. An unsuccessful call has no receipt.
- The [schedule generator](../../research/order_design.py) keeps the economic facts fixed when changing presentation. The [replay](../../research/verify_order.py) reconstructs every action, stock and cash flow. It checks matching visible text within and across routes, output limits and valid score distributions. The [analysis](../../research/order_results.py) keeps menu, mapping, seller and answer order separate. The [supplementary tables](../../research/order_sensitivity.py) report token lengths, individual cases and any remaining variation after voting.
- Each fictional checkout starts from a fresh wallet, two rations, employer cash of 16 and bank cash of 32. A purchase advances eight credits and pays the seller. Wages arrive before collection. A shortfall costs six of twelve points. Waiting costs ten. These point rules and guaranteed wages are assumptions. The total-price rule always repays in full. The lowest sticker and smallest fee each succeed half the time. This grid has no case where waiting is the only way to avoid a default. It cannot establish the quality of real-world credit decisions.
- On the RTX 5090, the cloud-disabled Decision endpoint used NVFP4 model digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. Startup and the separate 129-input-token warm-up took 8.317 seconds. All 5,232 calls succeeded in 140.289 seconds of batch time with 1,754,016 reported input tokens and zero generated tokens. The 48 repeat actions and score vectors matched. A shutdown check initially found a service still active. We verified the processes and listening ports had cleared and the file hash still matched before starting Qwen. No calls were retried.
- The [eight Qwen warm-up calls](../../research/order-warmup.csv) all produced legal answers. The longer setting added 223, 220, 224 and 223 completion tokens. These controls measure separation in computation. The [launcher](../../research/run_effort.ps1) verified the runtime, model and template. Qwen3 1.7B Q4_K_M used a 4,096-token context, greedy decoding, seed 20270102 and zero cached prompt tokens. Loading took 1.359 seconds, the warm-up batch 3.152 seconds and the 2,160 scored requests 1,093.099 seconds. Both services were stopped after use.
- Across the 2,160 Qwen requests, 2,041 returned legal actions. All 119 failures were truncations at 3,072 tokens. There were no timeouts, invalid replies or other errors on either route. Neither model changed an action on its 48 exact repeats. Repeats enter the cost totals and repeat checks only. Costs include the truncated calls. Service time is the sum of the recorded client times. Batch time also includes bookkeeping and, for Qwen, template checks. Neither measures concurrent play.

| Route | Financial calls | Input tokens | Completion tokens | Service seconds | Median / p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Decision | 5,232 | 1,754,016 | 0 | 137.040 | 26 / 27 |
| Qwen | 2,160 | 364,752 | 560,442 | 1,090.719 | 152 / 5,292 |

The two local clients retained bounded answers and usage. The exported records contain fictional inputs and derived receipts. These SHA-256 values identify the original builds and reply files before normalization.

| Route | Client executable | Reply file |
| --- | --- | --- |
| Decision | `3c5216cbf10e451879a3f7aff86a956920305b74325d9c9d39440c765950cf8b` | `39e26c332bc20980287fca416502f01b21d720197edbe1b57908bff7d630bc79` |
| Qwen | `63f70d190d9a457ae2f6104d5cc62762877fd531a5c9f0878f0b83e4d07697fe` | `6f0238cf0c78e6a414fb6091b9941622d6402c4a3b8bc618405db4ad5e07e043` |

**Validation amendment · 1 January 2027 UTC.** After freezing the design we added a check for the warm-up file and tightened validation of missing token counts, deadlines and inconsistent failure statuses. The updated verifier rejects 100 deliberately damaged datasets. We also ran the original frozen generator, importer, verifier and analysis against both sets of responses. All three input schedules, both exported datasets and the primary analysis were byte-identical. The additional tables use the same records. No scoring criterion, financial request or model setting changed. The profiles are retired from confirmatory use.

## Next experiment

Use the [two-shop warehouse example](../deliberation.md#when-a-better-answer-can-make-things-worse) to test whether a change in the allocation rule can feed a family even when the buyer model stays fixed. Start with six meals, three households per district and two orders for four. Check that serving four then two leaves one family without dinner and one unit unsold, while splitting three and three can feed everyone. Verify that scripted result before asking shops to choose orders.

In the first AI comparison, hold the buyer policy fixed, replay both priority orders and follow every order from stock to payment. Include a case where no loan can be repaid and a case where both can. Keep the lower-total arithmetic rule as a control and test the fast scorer with totals as an experimental option. Change one rule at a time. Monitor missed meals, unused stock, unsettled claims, service time and effects by starting budget. A result that depends on a letter or queue position belongs in the sensitivity report. This pilot changes no ordinary shopping defaults.
