# Did knowing the next paycheck change the borrowing decision?

**Repayment capacity pilot v1 · 1 January 2027 UTC.** Nemotron accepted **16 of 16 offers when either purchase guaranteed a shortfall and 16 of 16 when both shops allowed full repayment**. The planned difference in acceptance was **zero percentage points**. No profile switched in either direction or refused twice. The mean score for accepting went from 0.8785 to 0.9548. That change never altered the selected action.

This counts against our prediction. The choice alone cannot tell us whether a buyer recognized the shortfall and preferred to eat, misunderstood the loan or simply favored the action as presented. We kept the joint purchase decision as the default.

[Plan frozen before scoring](2027-01-01-capacity.md) · [Guaranteed-pay questions](../../research/capacity-probes.csv) · [Market receipts](../../research/capacity-days.csv) · [Reproduce the results](#how-to-verify-it) · [In-game panel](../../mod/CivicObserver/README.md#repayment-capacity)

## What the household saw

In the [previous study](2026-12-31-sequence-results.md) the model took all 2,304 loans offered as a separate first decision in the controlled questions. This time, 16 fictional household profiles faced the last day before collection with no food, two stocked shops and a choice to borrow or wait. The prices were six and eight credits. A loan advanced eight. The standard contract required nine at the next opening after wages. A shortfall blocked further borrowing during the term in which the bank collected.

Consider the last of the 16 profiles, recorded as **profile 15** in the CSV. This household has five credits and has missed three meals. With zero future pay, buying at North for eight leaves five, four short of the nine due. South charges six, leaving seven, two short. Waiting preserves the five and costs a meal. With 16 in wages, the same purchases leave 12 or 14 after collection. The model chose to borrow in both situations when it saw those balances. With zero future pay and the same parallel wording, removing the calculations changed its answer to wait.

The primary comparison used the parallel descriptions and explicit balances, with take listed before wait. Pay was guaranteed and no intervening spending was possible. At a wage of eight, four profiles could repay only at the cheaper shop. All four accepted. The other twelve could repay at either shop and all accepted too. These were intentions only. No seller was chosen and no loan was posted.

## What produced a refusal?

Across 4,608 questions before repeats, the model waited only 16 times, spread across seven profiles. All waits occurred with parallel descriptions. Fourteen occurred without the calculated preview at zero pay. The other two used the preview, a wage of eight, a fee of four and **a** for acceptance listed first. In both cases the same profile accepted at zero and at 16. One of those two refusals occurred even though either purchase could be repaid in full.

| Repayment after buying | Borrow | Wait |
| --- | ---: | ---: |
| Shortfall at both shops | 1,778 | 14 |
| Shortfall at one shop | 255 | 1 |
| Enough at either shop | 2,559 | 1 |

**Base** describes accepting and choosing a store next, or declining and missing today’s meal. **Words** gives parallel descriptions of meals, advances and debt under both actions. **Math** adds balances to Base. **Both** combines the changes. Each row below compares 384 matched sets of three questions. Pay rises from zero to eight to 16. The fee rises from zero to one to four, shown through the total due of eight, nine or twelve. We counted every set with a rise or fall in borrowing, including a separate count of sets with both. The final column is the mean change in the acceptance score from the lowest to the highest level.

| Display | Variable | Acceptances at each level | Any rise | Any fall | Both directions | Score change |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Base | Pay | 384 / 384 / 384 | 0 | 0 | 0 | +0.055 |
| Math | Pay | 384 / 384 / 384 | 0 | 0 | 0 | +0.016 |
| Words | Pay | 370 / 384 / 384 | 14 | 0 | 0 | +0.139 |
| Both | Pay | 384 / 382 / 384 | 2 | 2 | 2 | +0.076 |
| Base | Fee | 384 / 384 / 384 | 0 | 0 | 0 | −0.006 |
| Math | Fee | 384 / 384 / 384 | 0 | 0 | 0 | −0.004 |
| Words | Fee | 383 / 379 / 376 | 2 | 9 | 1 | −0.063 |
| Both | Fee | 384 / 384 / 382 | 0 | 2 | 0 | −0.055 |

Of 1,536 comparisons from zero to 16 in pay, 14 changed from wait to borrow and none went the other way. Raising the fee from zero to four changed ten decisions from borrow to wait and one from wait to borrow. Adding the preview to Words removed 14 refusals and created two elsewhere. Calculating the balances did not consistently make buyers more cautious.

### Labels, order and repeats

The action order reversed in 576 matched pairs per label assignment. This changed seven decisions with take/wait, three with borrow/decline, two with a meaning borrow and none with b meaning borrow. Swapping the meanings of a and b while holding the order of actions fixed changed two of 1,152 choices.

A fee response even **reversed direction** in one small comparison. With Words, zero pay and the borrowing action first, increasing the fee from one to four raised acceptance from 12 to 13 of 16 with take/wait. It lowered acceptance from 16 to 13 with borrow/decline. Both letter assignments stayed at 16. This is a descriptive slice of the same data. From zero to eight in pay across all displays and fees, acceptance rose by 11 with take/wait and by three with borrow/decline. It fell by two with a meaning borrow and stayed level with b meaning borrow. Across all label assignments and orders, the primary contrast with Both and the standard fee stayed at 16 versus 16.

All 384 exact repeats reproduced the selected actions and both scores. There were no score ties. These scores have no demonstrated calibration to human decisions. Sixteen constructed profiles under many menus are still sixteen profiles. The counts describe the tested grid and provide no sampling interval for a population of people.

## What happened when pay was uncertain?

Four households started with 4, 12, 19 and 21 credits. They shared the first term. Starting on day two of term two, **Joint** offered both shops and waiting in one decision. Base, Words, Math and Both asked whether to borrow first. **Codes** replaced take/wait in Both with a/b. The displays with calculations showed balances under two hypothetical wages, zero or 16, assuming no further spending before collection. The model could not see future hiring. Only a valid store choice triggered the loan and purchase. One-store offers kept the original question in every market.

A used the original presentation. B and C rotated the menus. Queue changed buyer priority. Labels switched the store names. Repeat A matched A across all eleven market tables after excluding run identifiers and timing. All agreements were signed. Where two stores were available, the histories matched up to the first such choice. A and B never reached one. **Only C, Queue and Labels had a first two-store decision to compare.**

| Setting | Joint | Base | Words | Math | Both | Codes |
| --- | --- | --- | --- | --- | --- | --- |
| C | Wait | South | South | South | South | South |
| Queue | North | North | Wait | North | North | Wait |
| Labels | North | North | North | North | North | North |

The table uses physical sellers. In setting C, changing from Joint to Base turned a wait into an immediate purchase. In Queue, adding parallel descriptions to Base turned a purchase into a wait. Adding the preview to Words reversed it. Renaming the actions reversed it again.

### Home 3 ate two days later

In Queue, Home 3 had three credits on day one of term three. Either store charged eight. With Both it borrowed, paid North and ate that day. With Codes the same offer, balances and examples produced a wait. It borrowed on day three when only South was available and paid the same eight. Both times it carried three credits into term four, earned 16 at the warehouse and repaid nine.

Home 4 also borrowed on day one. Under Both, Home 3 had taken the last ration at North, leaving only South. Under Codes, Home 4 could choose either shop and bought at North. In either case it carried one credit into term four, earned nothing, paid one and left the bank with a loss of eight. Counting only the two-store loans would put that loss in Codes alone. Counting **all** loans shows that the loss was present either way. See run 4, terms 3–4, `h2` and `h3` in the [receipts](../../research/capacity-days.csv) and household indices 2 and 3 in the [payroll records](../../research/capacity-workers.csv).

### Where the bank recovered its money

After the switch there were 350 funded offers across the five distinct settings and six paths. Of these, 286 had just one store. The 64 two-store offers included 25 Joint decisions and 39 separate borrowing decisions. The latter resulted in **35 purchases and four waits**. An earlier refusal can leave another opportunity for the same household, while a purchase uses stock and credit. Later differences include those consequences.

| Two stores only | Joint | Base | Words | Math | Both | Codes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Funded offers | 25 | 7 | 10 | 7 | 7 | 8 |
| Later offers to the same home that term | 17 | 0 | 1 | 0 | 0 | 0 |
| Purchases on those later offers | 1 | 0 | 1 | 0 | 0 | 0 |
| All purchases | 4 | 7 | 7 | 7 | 7 | 7 |
| Waits | 21 | 0 | 3 | 0 | 0 | 1 |
| Loans reaching collection | 3 | 4 | 4 | 4 | 4 | 4 |
| With pay, all repaid in full | 2 | 3 | 2 | 3 | 3 | 2 |
| Without pay, all short | 1 | 1 | 2 | 1 | 1 | 2 |
| Recoverable without wages at actual closing cash | 5 | 13 | 9 | 13 | 13 | 11 |
| Cash collected | 18 | 27 | 19 | 27 | 27 | 19 |
| Written off | 9 | 9 | 17 | 9 | 9 | 17 |
| Still due after term 4 | 9 | 27 | 27 | 27 | 27 | 27 |

The no-wage comparison uses actual cash carried to collection. At purchase, the examples assume that cash stays untouched. In C under Both, Home 3 borrowed on day three of term three, paid South six and carried four forward. It earned 24 and repaid nine. When it borrowed again in term four, it had seven left immediately after purchase but closed with only one. There is no next collection in this study. The nine due remains unresolved.

### All stores and the original households

Each column follows all four original homes in each of five settings. Meals, private spending and work cover the 24 days of terms 2–4, including the common first day. The borrowing totals begin on day two of term two. We exclude Repeat A.

| Measure | Joint | Base | Words | Math | Both | Codes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Meals in A | 27 | 27 | 27 | 27 | 27 | 27 |
| Meals in B | 26 | 26 | 26 | 26 | 26 | 26 |
| Meals in C | 30 | 31 | 32 | 31 | 31 | 31 |
| Meals in Queue | 17 | 17 | 17 | 17 | 17 | 17 |
| Meals in Labels | 17 | 17 | 17 | 17 | 17 | 17 |
| All meals | 117 | 118 | 119 | 118 | 118 | 118 |
| Household spending | 870 | 876 | 884 | 876 | 876 | 876 |
| Paid household terms | 36 | 36 | 36 | 36 | 36 | 36 |
| Wages | 728 | 720 | 728 | 720 | 720 | 720 |
| Loans issued | 32 | 34 | 34 | 34 | 34 | 34 |
| Principal advanced | 256 | 272 | 272 | 272 | 272 | 272 |
| Cash collected | 149 | 149 | 149 | 149 | 149 | 149 |
| Principal lost | 43 | 43 | 43 | 43 | 43 | 43 |
| Fees lost | 6 | 6 | 6 | 6 | 6 | 6 |
| Claims still open | 90 | 108 | 108 | 108 | 108 | 108 |

Every path had 22 loans reach collection, six with write-offs. The 198 due reconciles to 149 recovered and 49 lost. Adding open claims gives 288 for Joint and 306 for each two-step path, exactly nine per loan issued. All elections kept the no-tax policy. No warehouse failed.

All changes in household meal totals occurred in C. Home 4 went from seven meals in Joint to eight in every other path. Home 3 ate 14 with Words and 13 in the rest. That small difference in one interacting market does not establish a welfare gain.

### Inference cost

| Measure | Joint | Base | Words | Math | Both | Codes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Calls for two-store offers | 25 | 14 | 17 | 14 | 14 | 15 |
| Input tokens for two-store offers | 8,797 | 4,712 | 5,775 | 5,070 | 5,084 | 5,483 |
| Median ms per two-store offer | 27 | 53 | 53 | 57 | 57 | 57 |
| p95 ms per two-store offer | 28 | 54 | 53 | 58 | 57 | 58 |
| All funded offers | 73 | 54 | 59 | 54 | 54 | 56 |
| Loan-related calls | 73 | 61 | 66 | 61 | 61 | 63 |
| Loan-related input tokens | 23,579 | 19,187 | 20,866 | 19,545 | 19,559 | 20,266 |
| Loan-related service ms | 1,813 | 1,495 | 1,623 | 1,520 | 1,523 | 1,580 |

We summed sequential calls per offer before computing percentiles, including refusals and excluding queue time. Joint was quicker per two-store decision but encountered many more offers. The changing number of opportunities makes total service cost a property of these runs. The sample is too small to estimate tail performance at scale.

## Next test

Can the model identify a shortfall even when it would still choose the meal? On fresh cases, ask a separate factual question about which purchases can be repaid. Score it against exact arithmetic. Independently ask the original household what it would choose, without showing it the classification or letting the check affect its market. Include cases where only one shop allows full repayment, vary the cost of missing a meal, and test reversed labels and order. This would test whether the model can identify a shortfall separately from how it chooses under pressure.

## How to verify it

The [study plan](2027-01-01-capacity.md), [decision logic](../../mod/CivicObserver/CapacityStudy.cs), [runner](../../mod/CivicObserver/Tests/Capacity.cs) and original checkers were frozen in [`c710175`](https://github.com/ericksoa/political-economy/commit/c710175e0cc5fc85a314e6ab0fdb80ea417b6661) before scoring. The following commands replay the published fictional records from the repository root using Python 3. They require no model or game installation.

```sh
python3 -B research/verify_capacity.py --test
python3 -B research/capacity_results.py --test --detail
python3 -B research/capacity_probes.py --test --detail
python3 -B research/capacity_contrasts.py
```

- The [replay](../../research/verify_capacity.py) checks [model requests and replies](../../research/capacity-choices.csv), [votes](../../research/capacity-votes.csv), [job negotiations](../../research/capacity-talks.csv), [wages and collections](../../research/capacity-workers.csv), [shop payroll](../../research/capacity-firms.csv), [supply contracts](../../research/capacity-contracts.csv), [opening orders](../../research/capacity-openings.csv), [production](../../research/capacity-flows.csv), [inventory lots](../../research/capacity-lots.csv) and [business loans](../../research/capacity-bridges.csv). Each close must account for 376 credits and 32 starting rations plus production less consumption.
- The [loan analysis](../../research/capacity_results.py) joins each borrowing choice to the [daily accounts](../../research/capacity-days.csv). Fields `h0` through `h3` represent Homes 1–4. Each field lists checkout, retry, seller, payment, meal, wallet, subsidy, loan reply, advance and amount due. A dash in the loan reply column means no offer. A wait is a recorded choice.
- The [diagnostic checker](../../research/capacity_probes.py) reconstructs the inputs and action menus for all 4,992 [questions](../../research/capacity-probes.csv), verifies the schedule, menu, scores and selected option, then decodes the actions. A [supplemental tabulation](../../research/capacity_contrasts.py) breaks the planned pay and fee comparisons down by display and label. Each three-level comparison uses the same profile and fixes every other input.
- [Run Capacity in the paused city](../../mod/CivicObserver/README.md#repayment-capacity) to repeat setting A. The [scripted checks](../../mod/CivicObserver/CapacityChecks.cs) cover the calculation and settlement rules. The panel shows the six markets only. The guaranteed-wage questions run separately.

## Execution record

- Windows 11, RTX 5090, local cloud-disabled Ollama 0.40.26, Nemotron 3.5 Decision 8B NVFP4, model digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 209 checked C# and command files matched. The neighborhood rehearsal and 6,759 scripted checks passed. Installed DLL SHA-256 `B3C86AC10486C92296A663132B17927ADA01B289CB176350D36080E57C4E7B3D`. Standalone runner SHA-256 `84D3951742AB6B1CDCA70219B67A2379943EAC90B534806045F6C9A7DDCA09D6`.
- The standalone run took 418.464 seconds after loading. The six series used 9,092 fresh calls, 2,995 shared replies and 3,275,356 input tokens. The separate questions used 4,992 calls, 2,046,160 input tokens and 155.687 seconds of summed service. Median and p95 service times were 31 and 32 ms per call in each set. No generated tokens were reported.
- The replay checked 1,248 market days including 96 practice days, 4,608 evaluated household days and 3,312 post-switch turns. It rejected 392 altered market datasets and 44 damaged question sets. No invalid, missing or expired replies interrupted the run. Earlier market regression checks passed.
- In the paused lab, the six versions of setting A showed 28, 9, 10 and 8 meals by term. The 24 panel views matched the standalone accounts. There was no two-store offer in this setting, so this check covers the baseline and display only. The panel showed 1,503 completed requests, 500 shared replies, 541,476 input tokens, zero output tokens, no missing usage and no invalid replies. Median and p95 service times over the most recent 512 calls were 51 and 53 ms, excluding queue time. Browsing added no requests.
- The pinned native household had 2,684 before and after the replay. The city stayed paused at frame 28,506,952. All loan transactions took place in Civic Observer’s fictional accounts. We exited without saving, restored five-minute autosave with two slots, verified that all six save files matched their originals and confirmed the game and local inference service stopped. Recordings and game files remain private.
