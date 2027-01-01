# Who misses dinner when the city has enough food?

**1 January 2027 UTC · Shared warehouse pilot.** North finished with an unsold meal. South turned family S2 away. Both managers had ordered the quantity that maximized their own expected profit under the forecast they were given.

In the main comparison we replayed the same Nemotron Decision orders under two warehouse rules. With three families at each shop, splitting stock evenly provided **71 additional meals across 288 comparisons**. With four families at North and two at South, the same change cost **41 meals**. The direction depended on where people needed food.

These were real local model responses followed by simulated transactions. The game was closed. The [frozen protocol](2027-01-01-allocation.md) used four forecast settings, each presented 36 ways. Both warehouse priorities reused each of the 144 order pairs. These counts describe a test grid of one-day markets. They cannot tell us how common a shortage would be in a real city.

## The order that left S2 hungry

North and South each had eight credits. Each shop could request two, three or four meals. Deliveries cost two apiece and a customer paid five. The warehouse had six meals in total. Shops could neither exchange food nor sell leftovers tomorrow.

For the busy forecast a shop expected three customers in two of five equally likely cases and four customers in the other three. Assuming full delivery, selling three always clears nine credits of profit. With four in stock the shop clears seven or twelve. Its expected profit is **ten**. The fourth meal is worth ordering on that information.

Here are two sets of [recorded shop decisions](../../research/allocation-decision.csv) selected after scoring to illustrate a change in the order of the visible options. The letters were fixed at a for two, b for three and c for four. Both districts actually had three families. North had first priority. All four choices and score vectors repeated exactly on requests 501, 490, 483 and 440.

| Visible quantities | North and South request IDs | Orders | Delivered first-come | Meals sold | Combined realized profit | Who missed dinner? |
| --- | --- | --- | --- | ---: | ---: | --- |
| 2, 3, 4 | 363 and 72 | 3 and 3 | 3 and 3 | 6 | 18 | Nobody |
| 3, 2, 4 | 151 and 277 | 4 and 4 | 4 and 2 | 5 | 13 | S2 |

On the second menu the models chose the higher expected return, yet the two shops earned five fewer credits between them. This illustrates a failure of coordination under forecast error. Neither manager was told priority, the other order or actual demand. It does not show that a fully informed manager would choose the same quantity.

### Follow the money

Keep requests 151 and 277. Change only the allocation. First-come fills North first. Even allocation alternates units and releases anything a shop did not request. Both rules dispatch six meals and collect twelve wholesale credits.

| Account | North first | Even allocation |
| --- | ---: | ---: |
| North closing cash | 15 | 17 |
| South closing cash | 14 | 17 |
| Unsold meals at North | 1 | 0 |
| South sales | 2 | 3 |
| S2 cash after payday | 10 | 3 |
| S2 wellbeing points | 2 | 12 |
| Total debt due | 50 | 60 |
| Bank collections | 48 | 58 |
| Bank write-offs | 2 | 2 |
| Claims left open | 0 | 0 |

S2 had four credits and a guaranteed wage of six. In the first branch an empty shelf prevented the sale. S2 kept ten credits and missed dinner. In the second branch the bank advanced eight, the shop received five and S2 had thirteen before collection. The bank collected ten. The family ate and kept three. The extra purchase explains both the five credits in shop earnings and the two credits of additional bank cash.

## How often did allocation matter?

We held the buyer rule fixed. Everyone bought when served, taking the lower fee. Each row below replays all 144 Decision pairs under both priorities, so there are 288 comparisons and 1,728 possible meals per rule. A gain or loss is exactly one meal.

| North and South families | First-come meals | Even meals | Gained | Tied | Lost | Net |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 3 and 3 | 1,563 | 1,634 | 71 | 217 | 0 | **+71** |
| 4 and 2 | 1,435 | 1,394 | 15 | 217 | 56 | **−41** |
| 2 and 4 | 1,351 | 1,392 | 56 | 217 | 15 | **+41** |

Why the asymmetry? The mixed forecast gave North a stronger reason to order four. North asked for four and South for three in 34 of its 36 presentations. When four customers arrived at North and North had priority, diverting the fourth unit to South could leave it unsold. Giving South four customers instead changed the direction of the effect. With balanced demand and the original queues, S2 avoided 56 misses and N2 avoided 15. Both stress cases use the original orders to test a surprise after ordering, without allowing shops to adapt. Changing district sizes also changes which household types are present.

With balanced demand, even allocation mechanically protects both districts up to three meals when ordered. The question was how often the shops would place orders that made a difference.

| Decision forecast | First-come / 432 | Even / 432 | Gain | What happened |
| --- | ---: | ---: | ---: | --- |
| Steady | 432 | 432 | 0 | Both shops always requested three. |
| Busy | 395 | 432 | 37 | Both requested four in 11 pairs. One requested four in another 15. |
| Mixed | 398 | 432 | 34 | Only North requested four. |
| Quiet | 338 | 338 | 0 | Shops often requested just two. |

The first-come shortfall of **165 meals** had two distinct causes. Shops received 71 units that went unsold, while 94 stayed in the warehouse because nobody ordered them. Even allocation recovered all 71 stranded at shops. It could do nothing for the other 94. Shop profit rose from 4,547 to 4,902. Collections rose from 15,054 to 15,764 credits on claims of 15,630 and 16,340. All claims were paid or written off.

## Who gets served first matters to the bank

Both districts served families by type, starting with the smallest wallet. All 165 first-come misses and all 94 even-allocation misses fell on families starting with four credits. **Reversing the lines shifted every miss to families starting with one credit**, leaving the number of meals unchanged.

| Customer queue | First-come write-offs | Even write-offs | Extra meals | Extra fully repaid purchases |
| --- | ---: | ---: | ---: | ---: |
| Smallest wallet first | 576 | 576 | 71 | 71 |
| Largest wallet first | 411 | 482 | 71 | 0 |

A family starting with one credit receives five in wages. Even the cheaper meal costs seven including the fee. Feeding that family leaves a one-credit shortfall. When those families go last, low bank losses can reflect their exclusion at checkout. This pattern follows from the specified queues and budgets.

In the separate buyer test, Decision selected the lower fee on **144 of 144** original presentations, including the cases where both loans could be repaid and where neither could. The points rule makes waiting more costly than default. When neither loan is affordable, either purchase leaves zero cash and six points. The scoring objective alone does not require preferring the smaller write-off. All 36 complete panels reproduced the arithmetic buyer outcomes, including on the scripted four-and-four orders. This test gives no evidence that a family would voluntarily wait under these terms.

## Did more reasoning help the shops?

**Slightly, on this grid.** The longer Qwen limit added 14 meals under first-come and 22 under even allocation. The first-come increase was 0.81 percentage points of the 1,728 possible meals. In the [previous loan pilot](2027-01-01-order-results.md) the longer limit had reduced fully repaid purchases. Here the task, actor and outcome all changed. Neither finding is a general effect of thinking longer.

| Shop measure | 32-token limit | 256-token limit |
| --- | ---: | ---: |
| Orders maximizing forecast profit / 288 | 102 | 113 |
| Expected shop profit assuming full delivery, summed once per order | 1,981 | 2,012 |
| Meals under first-come / 1,728 | 1,440 | 1,454 |
| Realized combined shop profit under first-come | 4,112 | 4,122 |
| Units left at warehouse under first-come | 184 | 154 |
| Units stranded at shops under first-come | 104 | 120 |
| Meals under even allocation / 1,728 | 1,538 | 1,560 |
| Realized combined shop profit under even allocation | 4,602 | 4,652 |

The extra work changed 50 of 288 individual orders. Thirty additional units left the warehouse under first-come. Unsold stock at shops rose by sixteen. Across the 288 matched replays, 34 gained a meal, one gained two, 231 tied and 22 lost a meal. The longer setting used more total output tokens in every original pair, with a median increase of 223. Cumulative service time for the original orders increased from 60.767 to 163.130 seconds.

One example is the mixed forecast, quantities 2, 3, 4, original labels and South first. At 32 tokens, [Qwen requests](../../research/allocation-qwen.csv) 208 and 338 asked for two apiece. Four families ate. At 256 tokens, requests 207 and 337 asked for four at North and three at South. Each received three and all six families ate. Reversing priority cuts the gain to one meal.

| Visible quantities | 2, 3, 4 | 2, 4, 3 | 3, 2, 4 | 3, 4, 2 | 4, 2, 3 | 4, 3, 2 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Extra meals under first-come | +9 | −2 | +2 | +2 | +5 | −2 |
| Extra meals under even allocation | +14 | −6 | +8 | +6 | +4 | −4 |

All four forecast settings gained meals in aggregate under first-come. Two menu orders showed a decline. On the shorter setting, changing the allocation rule added 98 meals, a larger change on this grid than increasing the reasoning limit. The longer setting gained 106 from the allocation rule. The same orders supply both branches.

### How stable were the orders?

Each cell in the first two columns counts groups in which the ordered quantity changed at least once among six variants. Vary one factor while holding the other fixed. We kept the server’s submitted answer order fixed throughout. An exact repeat uses the original letter mapping and otherwise identical input.

| Shop route | Vary visible order / 48 | Vary letters / 48 | Matched exact repeats / 48 | Forecast optimum / 288 |
| --- | ---: | ---: | ---: | ---: |
| Decision 8B | 26 | 18 | 48 | 226 |
| Qwen at 32 | 31 | 48 | 48 | 102 |
| Qwen at 256 | 48 | 48 | 48 | 113 |

All 24 buyer repeats also matched, and all repeated Decision score vectors matched. The high sensitivity to presentation limits any claim about deliberation or preferences. The two model families use different interfaces. We did not train, rank or change the live agents from these runs.

For comparison, directly maximizing forecast profit would place orders 3/3, 4/4, 4/3 and 2/2 in the four settings. Those four pairs under both priorities feed 41 of 48 under first-come and 44 of 48 under even allocation. Repeating the same rule on 36 presentations per setting would give 1,476 and 1,584 meals. A policy that always orders three would feed everyone at balanced demand by construction. The realized demand was set by the experimenter.

## What did the model calls cost?

One RTX 5090 served the two models in sequence over loopback. The 1,176 scored requests include 168 exact repeats. There were **no missing, invalid, truncated, late or retried calls**. The Qwen outputs include control tokens and the final answer. Decision supplied scores with no generated tokens. Cost includes repeats and excludes service launch and warm-up.

| Route | Calls | Input tokens | Output tokens | Total service seconds | Median / p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Nemotron 3.5 Decision 8B, shops | 336 | 102,816 | 0 | 7.802 | 23 / 25 |
| Decision, buyers | 168 | 54,600 | 0 | 4.333 | 26 / 27 |
| Qwen3 1.7B at 32 | 336 | 49,728 | 17,670 | 71.229 | 212 / 244 |
| Qwen3 1.7B at 256 | 336 | 49,728 | 92,313 | 190.325 | 565 / 600 |

Decision NVFP4 took 5.337 seconds to load and complete one warm-up, then 12.430 seconds for the full batch. Qwen Q4_K_M loaded in 1.398 seconds, took 3.215 seconds for [eight clock probes](../../research/allocation-warmup.csv) and 262.317 seconds for the scored batch. The four probe pairs added 223, 220, 224 and 223 completion tokens at the longer setting. Only three of eight clock answers were correct. The preflight tested legal output and separation in work. It did not test financial competence.

Both services stopped after scoring. Inference was serialized with a 20-second deadline. The market waits for the responses. There was no real-time customer queue. These measurements cannot establish city throughput.

| SHA-256 | Decision | Qwen |
| --- | --- | --- |
| Model digest or GGUF file | `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52` | `3d0b790534fe4b79525fc3692950408dca41171676ed7e21db57af5c65ef6ab6` |
| Client build | `e2814690daf87472f36f24b5857616614a78951683fc81468da7dd4e6af9109f` | `b9ec694863e663f9183a65308141b3208672e19b7c77aac4058a9b94197339c4` |
| Raw response file | `744c8fc913ef965821b3a3c68e534d3c47725e3da0b70803b5df03dc89a6d00c` | `3cd5bd895da4dd00d9c230d94f7139cbd042b860bbb51b1ac502d0795429b297` |

## Replay one purchase or the entire study

Use Python 3 from the repository root. These commands replay the public records offline. The [receipt viewer](../../research/allocation_receipt.py) shows the prompts on request, the decoded order, both shop accounts, all six families and the bank. The first command follows S2. The second changes only the visible order of the amounts. The third assigns four families to North. The fourth reverses the checkout lines and uses the recorded Decision buyer choices.

```sh
python3 -B research/allocation_receipt.py --prompts
python3 -B research/allocation_receipt.py --menu 234
python3 -B research/allocation_receipt.py --north 4
python3 -B research/allocation_receipt.py --reverse --buyer lhw

python3 -B research/allocation.py --test
python3 -B research/allocation_design.py --test
python3 -B research/allocation_design.py
python3 -B research/allocation_results.py --test
python3 -B research/allocation_results.py --check research/allocation-markets.csv
```

The [market table](../../research/allocation-markets.csv) links both priority orders under both rules to the [Decision](../../research/allocation-decision.csv) or [Qwen](../../research/allocation-qwen.csv) request numbers. The `script` and `forecast` rows have no model calls. Each row uses three families per district, ascending queues and the arithmetic buyer. Use the [analysis](../../research/allocation_results.py) to reconstruct all other comparisons. A `repeat` of 1 in the model records is a stability check only. The `mapping` field gives letters for 2, 3 and 4 or for low fee, high fee and wait, in that order. The `menu` field gives the visible order. The same answer key order a/b/c was submitted throughout.

The [protocol and code](https://github.com/ericksoa/political-economy/commit/3af6d27918a838115dd63909b543b57866205060) were frozen before inference. We regenerated the three input schedules from that revision, matched the reply files on both machines, and reproduced all four exports and the analysis byte for byte. The [independent verifier](../../research/verify_allocation.py) checked 17,496 scripted markets and rejected 57 corrupted records. The input tests rejected another 32 damaged model records. Verification covers these rules, including claims, cash and units. It does not validate real-world demand or household preferences.

## Next experiment

Can a shop that runs out of food borrow the last meal from its neighbor before the customer leaves? Start with the recorded orders and both priority assignments. Compare no second delivery with one paid transfer from an overstocked shop. Hold initial orders fixed. Account for the courier’s time and pay, the selling shop’s compensation, the receiving shop’s cash and the customer’s deadline. Keep units stranded at shops separate from units never ordered from the warehouse. Test whether a transfer still helps after paying for it, then let the shops choose whether to make the deal.
