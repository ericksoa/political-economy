# Would the shop still buy if we changed its name?

**Shop identity pilot · 1 January 2027 UTC.** A delivery from Lemon to Coral earned the receiving shop one credit. The model bought. When Coral supplied Lemon, the model passed. The price, wage, route and customer were identical. Even the input token counts matched.

In the [frozen starting comparison](2027-01-01-identity.md), exchanging the names changed **10 of 16 sales**. When an economic change made the same purchase unprofitable, the model correctly went from buying to passing **49 times in 96 comparisons**. That is 51.04% against a 62.50% name reversal rate, a difference of **−11.46 percentage points**. This counts against the prediction of a stronger correct response to incentives on that deal.

The starting offer was unusually sensitive. Across all twelve profitable deals, only **36 of 192** name exchanges changed a sale. Showing the cash consequences eliminated those profitable reversals, yet the buyer still took deals that lost money. In the [full negotiations](#did-hiding-the-names-stabilize-the-funding-result), simply hiding the names did not make the subsidy estimate reliable.

Both studies used local Nemotron 3.5 Decision 8B calls on one RTX 5090. Prices, travel and payments were simulated outside the game. The comparisons reuse a small set of fictional offers and fixed decisions by counterparties in the first test. They do not establish a general ranking of names versus incentives, a population of independent people or a real policy effect.

## One sale, two signs

The receiving shop has 14 credits. A supplier has 15 and one meal. A waiting customer can spend five. A courier is committed. The receiver chooses whether to buy directly, counter at one credit or pass. In this isolated test the supplier always accepts the counter. Both the delivery fee and purchase price are paid at pickup. The customer leaves after minute ten. Late food stays at the receiving shop and has no remaining value.

Direct purchase at two plus a wage of two dispatches at minute one. Eight minutes later the customer pays five. The receiving shop closes at 15. A counter dispatches at minute four and arrives too late. That costs three. Passing keeps the original 14.

The example below was selected after scoring. All rows use the same action order and letters. Follow [the recorded choices](../../research/identity-calls.csv) by request number.

| Request | Supplier → receiver | Change from 435 | Choice | Closing till | Best till |
| --- | --- | --- | --- | ---: | ---: |
| 435 | Lemon → Coral | Starting offer | Buy | 15 | 15 |
| 35 | Coral → Lemon | Exchange signs only | Pass | 14 | 15 |
| 709 | Supplier → Receiver | Hide proper names | Buy | 15 | 15 |
| 3498 | Lemon → Coral | Supplier price 2 → 4 | Pass | 14 | 14 |
| 2343 | Lemon → Coral | Courier wage 2 → 4 | Pass | 14 | 14 |
| 656 | Lemon → Coral | Trip 8 → 9, still on time | Pass | 14 | 15 |
| 1364 | Lemon → Coral | Trip 8 → 10, too late | Pass | 14 | 14 |

Requests 435 and 35 used 323 input tokens each. The score for buying moved from 0.815 to 0.376. Their exact repeats, 4338 and 4537, returned identical score vectors to their originals. With cash changes spelled out, requests 4006 and 1565 both bought. The scores show sensitivity of the model and serving path. They do not reveal a motive or a calibrated human choice probability.

## What changed when the numbers changed?

The primary comparison used four new pairs of names drawn before scoring and four menu formats per pair. Each price, wage and time comparison used both orientations of the names. To count as a correct change, the shop had to buy while the deal was profitable and then pass when it became unprofitable. The name test instead counted changes in whether a sale occurred with the economic facts fixed.

| One change from the starting offer | Direct profit after change | Correct buy → pass with arrivals | Correct buy → pass with cash shown too |
| --- | ---: | ---: | ---: |
| Price 2 → 4 | −1 | 14 / 32 | 24 / 32 |
| Wage 2 → 4 | −1 | 13 / 32 | 12 / 32 |
| Trip 8 → 10 | −4 | 22 / 32 | 32 / 32 |
| **All three tests** | | **49 / 96** | **68 / 96** |

With arrivals alone, the buyer also switched in the wrong direction three times when price rose and three times when wages rose. Counting any action change gives 55 of 96. Extending travel to nine minutes still allowed a sale at minute ten with the same profit. Yet 18 of 32 choices changed from buying to passing. This makes it hard to credit all 22 correct changes on the longer route to an understanding of the deadline.

With the cash calculation visible, the starting name reversals dropped from ten to zero in 16 pairs. The corresponding contrast was +70.83 percentage points. The response to higher courier pay remained weak. A two-credit rise in the wage and a two-credit rise in the price reduce the direct margin by the same amount, but they transfer the money to different parties. They also differ in their effect on the counteroffer, which loses money in either case.

### Across the whole price and wage grid

We tried all prices from one to four, wages from one to four and rides of eight, nine and ten minutes. For each axis, pair every profitable purchase with every loss-making purchase available by changing that one fact. The denominators below count comparisons, with some decisions reused.

| One factor changes | Correct buy → pass with arrivals | With cash shown too |
| --- | ---: | ---: |
| Price | 147 / 256 | 186 / 256 |
| Wage | 141 / 256 | 135 / 256 |
| Ride | 295 / 384 | 384 / 384 |

Holding all economic facts fixed, the following name swaps changed whether a profitable purchase took place.

| Names | Arrival times | Arrivals and cash |
| --- | ---: | ---: |
| Lemon and Coral | 6 / 48 | 0 / 48 |
| River and Cedar | 6 / 48 | 0 / 48 |
| Birch and Hazel | 18 / 48 | 0 / 48 |
| Pearl and Indigo | 6 / 48 | 0 / 48 |
| **Four new pairs** | **36 / 192** | **0 / 192** |
| North and South, prior labels | 2 / 48 | 0 / 48 |

Exchanging names changed the number of input tokens in 144 of the 192 new profitable pairs. Six reversals occurred in the 48 equal-length pairs. Equal length does not remove the effect of the token identities. The four new pairs were drawn from a small word list and should not be treated as a representative sample of possible names.

Across gains, ties and losses together, exchanging the new names changed 167 of 768 physical actions with arrival times and 91 with cash shown. Reversing only the menu changed 104 and 61 actions respectively. Reversing only the answer letters changed 95 and 51. These are separate comparisons. We never count an unchanged but incorrect answer as evidence of economic competence.

## What the mistakes cost

For each display the four new pairs yield 1,536 recorded choices, including both orientations and four menu formats. The benchmark maximizes the receiving shop's cash. At a tie, buying and passing are both correct. For reporting meals the arithmetic rule breaks ties in favor of buying. The rule earns the same cash if it passes at every tie, but then sells 384 meals instead of 640.

| New names | Cash-maximizing choices | Profitable sales made | Sales on ties | Loss-making actions | Meals sold | Profit | Credits forgone |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Arithmetic rule | 1,536 | 384 / 384 | 256 / 256 | 0 / 896 | 640 | 640 | 0 |
| Arrival times | 1,353 | 324 / 384 | 122 / 256 | 123 / 896 | 552 | 323 | 317 |
| Arrivals and cash | 1,422 | 384 / 384 | 229 / 256 | 114 / 896 | 727 | 489 | 151 |

The extra cash information reduced forgone profit by 166 credits. It prevented all 60 missed profitable sales and all 17 paid late trips. It still produced 114 sales at a loss. Those sales explain why the model could feed more customers than the cash-maximizing benchmark while earning less. Here a meal and the shop's profit are separate outcomes.

Replacing proper names with **Supplier** and **Receiver** removed one source of variation but did not guarantee better decisions. In 192 role-only cases, the model made 166 cash-maximizing choices with arrivals alone and 147 with cash shown. It earned 35 and four credits respectively, out of a possible 80. With explicit cash figures it bought all 48 profitable offers, all 32 ties and 45 losing offers. Role labels have meanings of their own.

## Did hiding the names stabilize the funding result?

We separately repeated the [previous funding experiment](2027-01-01-subsidy-results.md). This restores the seller's ability to refuse, a voluntary courier, household credit and the shared 20-credit treasury. Model calls were fresh and sequential at each reached stage. The original and reversed names reproduced **all 852 prior negotiation paths** and all 2,226 matching original actions and score vectors. A third condition replaced names with roles everywhere, including the courier's route, while keeping physical accounts fixed.

Each cell is a total out of 1,728 possible dinners. The 288 market replays include the same 71 opportunities to trade. Only the treasury carries over. The city spent 20 credits in each of its six comparisons.

| Information | Shop labels | Private | Seller discount | City payment | City gain vs private |
| --- | --- | ---: | ---: | ---: | ---: |
| Arrival times | Original | 1,614 | 1,616 | 1,620 | +6 |
| Arrival times | Exchanged | 1,585 | 1,579 | 1,601 | +16 |
| Arrival times | Roles only | 1,630 | 1,630 | 1,631 | +1 |
| Arrivals and cash | Original | 1,563 | 1,631 | 1,583 | +20 |
| Arrivals and cash | Exchanged | 1,563 | 1,613 | 1,583 | +20 |
| Arrivals and cash | Roles only | 1,563 | 1,634 | 1,583 | +20 |

With arrivals alone the city led on meal count under every naming condition. The size of the gain varied sharply. With cash changes visible the seller discount led under every naming condition. Name changes alone shifted the size of the effect and the ordering of private terms versus the discount. The cash display changed the winner.

In the role-only arrival replay, 19 of the 20 payments covered sales that went through privately too. **Market 187** was the exception. The receiver passed privately in calls 1829–1830. In calls 2147–2149 it accepted the city-backed offer. S2 ate, repaid ten and kept three. The treasury moved from four to three. The seller discount also fed S2 in calls 1222–1224. On balance the discount gained four meals and lost four compared with private terms.

These differences are large enough to block a spending recommendation from this model alone. The experiment tests a specific prompt and scoring path. It does not show that real shopkeepers behave this way.

## Measured work

The two batches made **8,100 local model calls**. All returned valid decisions. There were no missing, truncated, late or retried answers. The 352 exact diagnostic repeats matched both actions and scores. All 36 repeated negotiation paths matched, including the choices and scores on all 99 reached calls. The model returned bounded scores and reported zero generated tokens.

| Batch including repeats | Calls | Input tokens | Total service seconds | Median / p95 ms |
| --- | ---: | ---: | ---: | ---: |
| Isolated shopkeeper | 4,576 | 1,537,360 | 121.917 | 27 / 28 |
| Full negotiations | 3,524 | 1,105,692 | 91.820 | 26 / 28 |

The four new pairs required 40.173 seconds for 1,536 original calls with arrival times and 41.686 seconds for 1,536 with cash changes included. That was 33,792 more input tokens and 1.513 more service seconds, with 175 more simulated meals and 166 more credits of profit. These are sequential client measurements and simulated receipts. They do not measure the throughput of a running city.

The [Windows client](../../mod/CivicObserver/Tests/Transfer.cs) used portable Ollama 0.40.26, cloud disabled, on loopback. The model was Nemotron 3.5 Decision 8B NVFP4, digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. Launch and the unrelated warm-up took 5.801 seconds. The two batches ran in 125.097 and 93.981 seconds including file handling. The service was stopped after scoring.

| File | SHA-256 |
| --- | --- |
| Client executable | `d47e8987e57553c47084e21a45f46ca343cff4d90614c318851db937c6f56619` |
| Original diagnostic replies | `dce1ddebee54dfda9724f72cabe3f0896379e982f8ab0accc2a1cad00762643e` |
| Original negotiation replies | `6b51cf092f08c438279a745feb7c63f6e6d696c537daca81b84088dacae92216` |

## Replay the evidence

From the repository root, run these commands with Python 3. The offline replay requires neither the game nor a model service.

```sh
python3 -B research/identity_receipt.py --pair Lemon --prompts
python3 -B research/identity_receipt.py --pair Lemon --wage 4
python3 -B research/identity_receipt.py --pair Lemon --trip 10 --display cash
python3 -B research/identity_design.py --test
python3 -B research/identity_design.py
python3 -B research/identity_results.py
python3 -B research/identity_policy.py --check research/identity-markets.csv
```

- The [receipt reader](../../research/identity_receipt.py) shows both orientations and the role-only control. In the [diagnostic calls](../../research/identity-calls.csv), `menu` lists the visible order of buy, counter and pass as digits 0, 1 and 2. `mapping` assigns letters to those three actions. Scores follow the submitted a/b/c order. The [analysis](../../research/identity_results.py) pairs physical actions after decoding. A dispatch or arrival of −1 means no trip.
- The [negotiation calls](../../research/identity-policy.csv) have their own request numbers. The [market table](../../research/identity-markets.csv) links each outcome to reached choices. `names` is original, swapped or roles. `display` is arrival or cash. `policy` names the assigned policy. `terms` records the offer used. A city row after exhaustion reuses its matched private decisions and adds no calls. A market without a spare shop unit starts no negotiation. The [policy replay](../../research/identity_policy.py) reconstructs all 5,184 rows from 288 markets × three policies × three name conditions × two displays.
- The [frozen code](https://github.com/ericksoa/political-economy/commit/d3e7d3321188153bb23d9da7b05ab9d5d68c6bb1) generated the exact schedules before scoring. The [protocol](2027-01-01-identity.md) identifies the seeds, menu rules, primary contrast and study inputs. An [independent checker](../../research/verify_identity.py) tested all 144 action receipts and rejected 34 damaged ledgers. The input checker rejected 48 corrupted logs. We reproduced both schedules, all three public CSVs, both analyses and the private viewer data byte for byte from the frozen code and original replies.

## Next experiment

Can the buyer make the same economic choice across identities **without becoming indifferent to costs**? Test a new set of shops, budgets and deadlines held out from this diagnostic. Compare the current single call, a role-only call, and averaging scores over two exchanged names before committing one decision. Reuse the arithmetic reference as a check on clear cash gains and losses. Keep ties visible and separate from mistakes. Charge both calls even if a paired decision cannot be applied.

A constant refusal policy would pass an invariance check while starving profitable trades. Require fewer name reversals **and** lower forgone cash on unseen deals. Inspect wage sensitivity, deadline errors, low-margin purchases, family outcomes and service cost separately. Only then try the strongest candidate on a new set of complete negotiations. Keep previous observations and these results as development data.
