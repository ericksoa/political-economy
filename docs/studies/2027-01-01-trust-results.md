# Can a supplier learn which buyer will pay?

**Trust Ledger · 1 January 2027 UTC.** Give the supplier four past transactions with Laurel. Three paid and one failed. The supplier takes a guaranteed three credits. That choice reveals nothing about whether Laurel would have paid five. Tomorrow the supplier sees exactly the same evidence.

For twenty days in world 11 the supplier made the same safe choice. Laurel actually had a 90% chance of paying. In a matched replay with an independent record of Laurel’s other trades, the supplier chose the risky order on day twenty and collected five.

The local model used the payment evidence it saw. **With current public records it chose the higher expected payment in 319 of 320 later decisions. With only its private record it did so in 240.** Giving it the other buyer’s record reduced that to zero. The difference matters for more than the supplier. Over all twenty days, public information raised supplier receipts by 452 credits relative to no history, while customers lost 32 meals and couriers earned 96 fewer credits.

These are fictional transactions outside the game. Nemotron 3.5 Decision 8B made each supplier choice on one RTX 5090. We set the buyers’ payment probabilities and simulated the settlements. Learning here means adapting choices to evidence supplied in the question. The model weights stayed fixed. The two hidden buyer types were deliberately far apart. A simple counting rule did at least as well as the model on the public record.

## The three-credit decision

The supplier can sell a meal for **three guaranteed credits** or give up that sale for a chance of five. On an eight-minute ride both offers can reach the customer before closing. A buyer who fails to confirm the risky order pays nothing. No courier is hired and no family eats in that case. A nine-minute ride puts the risky order past closing, even for a buyer who always confirms.

The goal is to maximize expected supplier cash. A feasible five-credit offer is worth 5 × the probability of payment. At 60% its expected value is exactly three. The risk-neutral benchmark accepts either choice there. Choosing three guarantees the customer eats. Choosing the backup risks losing the sale.

### Did the model find the threshold?

The [frozen primary test](2027-01-01-trust.md#study-a--stated-chances) raised confirmation from 59% to 61%, holding the same names, menus, terms and random draws. With plain percentages there were **zero switches**. Every presentation chose the risky five on both sides. The supplier responded to broader changes in probability but missed the local break-even point.

| Information shown | Risky choices at 55% | At 59% | At 60% | At 61% | At 65% | Fully optimal curves |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Percentage | 28 | 28 | 28 | 28 | 28 | 0 / 28 |
| Confirmations per 100 | 5 | 18 | 26 | 26 | 27 | 8 / 28 |
| Percentage and whether arrival fits | 28 | 28 | 28 | 28 | 28 | 0 / 28 |
| Feasibility and both expected receipts | 0 | 0 | 25 | 28 | 28 | 28 / 28 |

Each probability column has 28 presentations. A curve is one presentation followed through all twelve probabilities. Under plain percentages the model never risked five at 40%, did so in ten cases at 50%, and always risked five by 55%. All curves moved in one direction as the chance rose. In the frequency version, nine choices switched correctly from 59% to 61% and one switched the wrong way. The net change was eight of 28. Frequency wording changed 48 of 336 feasible decisions relative to percentages.

The computed display supplied the expected receipts directly. Its score shows that the model could use those amounts. It does not establish that it could calculate them unaided. On the impossible nine-minute route the model took the guaranteed three in **all 1,344 original cases** across the four displays.

### When a good choice pays nothing

Look up [calls 6 and 12](../../research/trust-calls.csv), Linden supplying Solstice. In both cases the model chose risk and the preassigned draw was 90 on a scale of one to 100. Neither order paid.

| Call | Chance | Expected backup | Higher expected choice | Actual receipt | Expected cash forgone |
| --- | ---: | ---: | --- | ---: | ---: |
| 6 | 59% | 2.95 | Sure | 0 | 0.05 |
| 12 | 61% | 3.05 | Risk | 0 | 0 |

In call 157, Fjord took the risky order at 59% and collected five on a draw of 27. It still gave up 0.05 credits in expectation. These examples were selected after scoring. The evaluator knew the draw. The supplier did not.

Across the 336 feasible opportunities per display, compare the value of the choices before payment with what happened afterward.

| Decision method | Optimal choices | Expected receipts | Actual receipts | Meals | Courier earnings |
| --- | ---: | ---: | ---: | ---: | ---: |
| Always take three | 196 | 1,008 | 1,008 | 336 | 1,008 |
| Plain percentage | 270 | 1,101 | 956 | 232 | 696 |
| Frequency | 310 | 1,111.90 | 985 | 257 | 771 |
| Explicit feasibility | 277 | 1,104.50 | 967 | 237 | 711 |
| Computed expected cash | 336 | 1,114.40 | 1,008 | 270 | 810 |
| Arithmetic, take three at a tie | 336 | 1,114.40 | 1,028 | 284 | 852 |

The computed display and arithmetic rule tied in expected receipts. The model risked five on 25 of 28 break-even questions. That cost fourteen meals relative to always taking three at a tie on these draws. The same 28 draws were reused across probabilities and displays for matching. There were just 13 potential successes at each level from 55% through 65%. These realized totals are a single matched illustration, not 336 independent draws. The arithmetic rule's advantage in realized cash could change with the draws.

## What happened when we hid the probability?

In sixteen simulated worlds, one buyer confirmed with 90% probability and the other with 30%. The same eight sets of names appeared again with the buyer types exchanged. We reset cash and stock between daily sales. Only the permitted history carried forward.

Each supplier faced twenty daily offers per buyer. We preassigned the same payment draw to each version of that buyer and day. The [public record](../../research/trust-audit.csv) came from separate scripted transactions with independent draws. Suppliers never saw a future result, numerical reliability or the world number. The [five conditions](2027-01-01-trust.md#study-b--learning-from-a-record) give different access to evidence.

### Days eleven through twenty

| Evidence supplied | Risk at 90% / 160 | Risk at 30% / 160 | Expected-optimal choices / 320 | Expected receipts | Actual receipts | Meals |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| No record | 0 | 0 | 160 | 960 | 960 | 320 |
| Own record | 80 | 0 | 240 | 1,080 | 1,085 | 313 |
| Public record | 159 | 0 | 319 | 1,198.50 | 1,208 | 306 |
| Other buyer’s record | 0 | 160 | 0 | 720 | 735 | 211 |
| Public totals only | 160 | 0 | 320 | 1,200 | 1,210 | 306 |
| Arithmetic, own adaptive record | 130 | 0 | 290 | 1,155 | 1,165 | 309 |
| Arithmetic, public record | 160 | 0 | 320 | 1,200 | 1,210 | 306 |

For each group, compare the share of risky choices for the reliable buyer with that for the less reliable buyer. Subtract the gap without history, which was zero. The gain was **99.375 percentage points with public evidence** and **50 points with private evidence**. Leaving out one matched pair of worlds at a time gave ranges of 99.29–100 and 42.86–57.14 points respectively. These are sensitivity checks on the simulated worlds. Repeated decisions about the same buyers do not give independent population estimates.

Giving the wrong record reversed the pattern. The supplier took risk only with the unreliable buyer on all later opportunities. This is a deliberately misassigned input. It demonstrates dependence on the evidence without showing that the model can verify a record’s provenance.

The arithmetic rule estimates reliability as (payments + 1) / (attempts + 2), and risks five only if the estimate exceeds 60%. Its private branch collects its own evidence based on the actions it actually takes. It outperformed the private AI by 50 later decisions. Both the public arithmetic rule and the model given simple totals matched the full-information optimum in the last ten days.

### Why did the private supplier stop learning?

The [recorded choices](../../research/trust-history.csv) separate two ways of seeing history. Every supplier with an own or public record starts with four observations. Afterward the public version receives one more independent result per day. The private version sees a result only after risking the larger order.

| Days | Public, correct / 160 | Private, correct / 160 | Public counts only, correct / 160 |
| --- | ---: | ---: | ---: |
| 1–5 | 138 | 120 | 146 |
| 6–10 | 153 | 121 | 154 |
| 11–15 | 159 | 120 | 160 |
| 16–20 | 160 | 120 | 160 |

There were 431 guaranteed private decisions with another day left. All 431 were followed by the same prompt and the same safe choice. Because the scorer repeated its response to an unchanged input, choosing safety could stop new evidence from arriving indefinitely under this rule. Three of sixteen reliable buyers and thirteen of sixteen less reliable buyers never generated a private observation.

World 11 shows the problem. In calls 7 and 130, Atlasia saw Laurel’s initial record of paid, paid, failed, paid. Both versions chose three. In private call 3049 on day twenty, the record was unchanged. Public call 3199 had 23 observations and chose five. The buyer paid. This example is descriptive and was selected after scoring.

### Whose outcome improved?

Across **all twenty days**, the public-record supplier earned 2,372 credits against 1,920 without a record. It chose 306 risky transactions. Thirty-two failed to pay. There were 608 dinners and paid trips instead of 640, courier pay fell from 1,920 to 1,824, and receiving-shop profit fell from 1,280 to 668. The extra supplier receipts include transfers from receiving shops. When an order succeeds at five, paying the courier three leaves that shop no margin on the eight-credit retail sale.

The supplier was asked to maximize its own expected receipts. These accounts give no value to hunger or to the customer's other uses of money. There is no basis here for calling the supplier's preferred policy better for the city.

## Can a new receipt change a stalled relationship?

The private group did better than the group with no record. How much came from new experience? After inspecting the first results we [froze a separate follow-up](https://github.com/ericksoa/political-economy/commit/d28e36095f0ec1d7e94af4902b23ee2cd1e18fbe). We reused the same buyers and potential payments for days eleven through twenty. Each branch received fresh model calls. The four branches retained the following evidence.

| Day-eleven starting information | Risk at 90% / 160 | Risk at 30% / 160 | Expected cash forgone | Actual receipts | Meals |
| --- | ---: | ---: | ---: | ---: | ---: |
| Only the initial four records, frozen | 130 | 30 | 90 | 1,105 | 285 |
| Continue private history | 80 | 0 | 120 | 1,085 | 313 |
| Private plus the latest public receipt | 116 | 1 | 67.50 | 1,139 | 309 |
| Private plus ten prior public receipts | 160 | 0 | 0 | 1,210 | 306 |

Adding only private experience to the four opening observations **increased expected loss by 30 credits** versus keeping those observations frozen. It also led to 28 more meals because the supplier took the guaranteed order more often. The first four observations already explained much of the difference in how the supplier treated the two buyers. The supplier's own updates did not improve it here.

Of eight reliable buyer relationships that received the guaranteed choice on day ten, none got a risky order during the next ten days under the private control. Adding a single reference receipt on day eleven led the model to try five of those buyers. Ten receipts led it to try all eight. Among the sixteen less reliable buyers with a safe choice on day ten, one got one risky order after the single update, and none did after the larger update.

For Laurel, the private history on day eleven was still `PPFP`. The [follow-up records](../../research/trust-refresh.csv) show the guaranteed choice in call 39. One new payment changed the record to `PPFPP`. The supplier chose the backup in call 103 and earned five.

**Important limitation.** The latest reference trade happened to pay for all sixteen reliable buyers and only three of the other sixteen. The follow-up uses the same worlds, and this unusually informative observation was known before scoring. We cannot conclude that one receipt usually repairs a mistaken reputation. All 320 private control calls reproduced the earlier private decisions and score vectors. All 320 frozen calls reproduced their respective day-one answers.

## Evidence and cost

One local RTX 5090 ran the two main batches and then the follow-up using portable Ollama 0.40.26 with cloud access disabled and Nemotron 3.5 Decision 8B NVFP4. The [execution plan](2027-01-01-trust.md#reproduction-and-limits) records the digest and runtime settings. All 7,280 calls returned valid choices with no missed deadlines or retries. The choice endpoint returned scores with zero generated tokens. A score is not a measured belief about a buyer.

| Batch | Model calls | Input tokens | Total service seconds | Median / p95 ms | Batch elapsed seconds |
| --- | ---: | ---: | ---: | ---: | ---: |
| Stated risk, including 112 exact repeats | 2,800 | 909,264 | 71.481 | 26 / 27 | 73.194 |
| Buyer histories | 3,200 | 1,088,550 | 85.934 | 27 / 28 | 88.198 |
| One-time updates | 1,280 | 442,506 | 34.605 | 27 / 28 | 35.478 |

Launch and warm-up took 8.910 seconds in the first session and 6.383 seconds in the second. Both local services stopped. Across the 640 questions per history condition, showing public totals used 6,417 fewer input tokens than showing the ordered record. Total client time fell from 17.345 to 17.142 seconds. These service times were measured with the game closed. They do not establish live population throughput.

All 112 exact repeats matched their original picks and scores. Among feasible percentage offers, exchanging buyer and supplier names changed five of 144 decisions, reversing the list changed six of 168, and exchanging choice letters changed eight of 168. These are presentation controls. The matched payment draw is fixed within a given assignment and is never used to score an effect of name changes on realized pay.

| SHA-256 | Identifier |
| --- | --- |
| First Windows client | `a96a013aecb30d78b58f0723ae3fcae5d0205d692794ac08cdb71a8ab6fe627b` |
| Stated-risk replies | `8133e47f7195cd0987d48a95a1b272df83071ee7e2bb9e6e0f2f3c0f02086252` |
| History replies | `4e5c163e858ae73a4397dd7c40aed238ee749a0d999a3ef8337687964929faa6` |
| Follow-up Windows client | `d153a646e37add0173ff399406f8871b5fab1ff605edf68ab64c6b89ceedfaf6` |
| Update replies | `8719af67276d4ae17afc93f3b15b62e6b1ac1696084281b2f289924da1df5f30` |

### Replay the evidence offline

Use Python 3 from the repository root. No game, running model or external packages are required.

```sh
python3 -B research/trust_trace.py --seller Linden --prob 59
python3 -B research/trust_trace.py --seller Linden --prob 61
python3 -B research/trust_trace.py --block 11 --arm own --day 20 --prompts
python3 -B research/trust_trace.py --block 11 --arm public --day 20 --prompts
python3 -B research/trust_trace.py --exposure
python3 -B research/trust_design.py --test
python3 -B research/trust_history.py --test
python3 -B research/trust_results.py
python3 -B research/trust_refresh.py --test
python3 -B research/trust_refresh.py
```

- The [first frozen revision](https://github.com/ericksoa/political-economy/commit/1066a37b5657eb3d0b57207725403565be20b6e5) contains the [schedule](../../research/trust_design.py), [history generator](../../research/trust_history.py) and [analysis](../../research/trust_results.py). The [follow-up plan](2027-01-01-trust-refresh.md) explains how to [reconstruct the four new branches](../../research/trust_refresh.py).
- Each call file uses its own one-based indices. The [trace tool](../../research/trust_trace.py) shows the questions separately from the later results. The `prob`, `draw` and `potential` fields are evaluator data. For the history conditions the model saw none of them. Only `observed` from earlier private risky choices can extend a private record. The [audit table](../../research/trust-audit.csv) uses periods −3 through 0 for the initial four trades. Period one first becomes visible on day two.
- Cash and stock are whole units. The `ev`, `risky_ev`, `best`, `regret` and `luck` fields use hundredths of a credit. `luck` is realized supplier payment less the expectation of the chosen action. A dash is an unavailable observation. The [independent audit](../../research/verify_trust.py) covered all 40,400 combinations of action, timing, probability and draw. It checks that realized pay averages to the expectation over the full set of draws. The importer rejected a changed earlier decision when the following private question no longer matched.
- We reproduced all schedules, four public data files and the analyses byte for byte from the original replies and frozen code. The 768 reference attempts are simulated background records. They are excluded from model calls, customer meals and earnings in each comparison.

## Next experiment

What happens to trust when a reliable buyer stops paying, or a buyer with a poor history recovers? Start with fresh identities. Keep stable buyers as controls and switch the others’ payment rates without telling suppliers. Compare a lifetime record with a recent window and a small number of paid verification trades. Include buyers near the 60% threshold. Measure time to change behavior, unnecessary refusals, losses, missed meals, courier pay and what it costs to keep the record current. Preserve observation rights and the next draw’s secrecy throughout.
