# What happens when the next government inherits the books?

**31 December 2026 UTC · Four-term wealth and mobility pilot.** In the main comparison, the gap between the highest and lowest closing household net worth grew from **3 to 13 credits** when balances carried over. With accounts reset, the gap narrowed from **3 to 2**. The difference in those changes was **11 credits**. It was positive in all five distinct settings, meeting the [prespecified test](https://github.com/ericksoa/political-economy/blob/f2281d6604bb093a9be96dd47ceb1a118b299920/docs/studies/2026-12-31-wealth.md).

The extra meals went to different households. Saving added two meals for Home 3 in the main run. Credit added one for Home 2, which finished with two credits in cash and nine due. Home 1, the lowest-income household, ate 18 meals under each of the three elected systems.

## What changed between terms?

Four homes vote before each eight-day term. They receive 32, 40, 48 and 56 credits of outside income per term. Two shops set prices and replenish from a warehouse. A delivery cut in term 2 limits the two shops together to one incoming ration on each of days 4 and 5. All elected paths chose universal assistance in term 1, then no tax or food aid in terms 2–4 across all six runs. Financial circumstances entered later ballots, but no difference in winners emerged.

- **Reset** reopens the original accounts and inventory. Each home still votes with its last receipt.
- **Save** carries cash and stock across terms. Previous public reserves remain available to the treasury. Shops buy their opening refill at cost. Each new term adds 176 credits of outside household income and 32 outside rations at the warehouse. The shops' opening stock, public accounts and voter information therefore also change relative to Reset.
- **Credit** adds an optional purchase on credit if a household cannot afford a meal and stock remains after ordinary purchases and retries. It can decline or borrow eight, buy a ration and owe nine at the next opening. Only one loan per home per term. Debt service precedes new taxes. Outstanding debts at the end of term 4 remain liabilities.

All these accounts belong to the fictional market. Cities II hosted the interface while the game was paused. No native citizen received a loan or paid tax.

## The gap and the households behind it

Closing household net worth is wallet cash minus the full amount payable. The two columns of gaps below summarize all four homes. The range is the largest net balance less the smallest. The mean gap averages the six absolute pairwise differences.

| Path in A | Ranges by term | Mean gap, first → last | Final net worth, homes 1–4 | Total meals out of 128 |
| --- | --- | ---: | --- | ---: |
| Reset | 3, 8, 2, 2 | 1.67 → 1.33 | 4, 2, 4, 2 | 98 |
| Save | 3, 11, 12, 13 | 1.67 → 6.67 | 5, 2, 6, 15 | 100 |
| Credit | 3, 11, 12, 22 | 1.67 → 11.17 | 5, −7, 6, 15 | 101 |

Home 4 had the highest recurring income. It went from **last to first** in closing wealth under Save. Home 2 went from joint first to last. Income rank did not change. A high income and money left over after shopping are different measures.

| Save in A | Income per term | Net worth at the four closes | Wealth ranks, highest first | Meals in 32 days |
| --- | ---: | --- | --- | ---: |
| Home 1 | 32 | 3, 5, 3, 5 | 3, 4, 3, 3 | 18 |
| Home 2 | 40 | 4, 6, 0, 2 | 1, 3, 4, 4 | 24 |
| Home 3 | 48 | 4, 16, 12, 6 | 1, 1, 1, 2 | 28 |
| Home 4 | 56 | 1, 9, 11, 15 | 4, 2, 2, 1 | 30 |

Equal balances share rank. All four homes ended term 1 with fewer than eight credits, the maximum gross meal price. Homes 3 and 4 crossed that threshold in term 2. Home 3 fell back below it in term 4. Home 2 crossed into net debt only when credit was available in the main comparison. These are changes in a short-term purchasing buffer. They do not identify real social classes, and the model assigns no household a claim on shop profits.

### An extra meal, a lower balance sheet

On day 7 of term 4, Home 2 had two credits. In Save it could buy nothing. In Credit, one unit remained at South after other purchases. The AI accepted an eight-credit advance and paid eight for the meal. Home 2 still held two credits afterward, but its net worth was **2 − 9 = −7**. It ate six times that term instead of five. The bank held 24 in cash and a separate nine-credit claim. Counting that claim as circulating cash would overstate the money supply.

A separate fixed no-tax path shows actual repayment within the simulation. Home 1 borrowed eight in term 3, closing with two cash and nine owed. In term 4 it opened with 2 + 32 − 9 = 25 spendable credits. It borrowed another eight on day 7 and finished with one in cash and nine due. Bank cash moved from 24 to 33 at repayment, then to 25 on the second loan. The first fee was collected. The second was still due.

### Where the money and food went

In A's Save path the shops' combined working capital rose from 120 after term 1 to **404** after term 4. North held 231 in cash and no stock. South held 170 cash and one ration at the wholesale cost of three. Both began with 18 in working capital. Replenishment converts cash into inventory. Only the modeled retail margin increases this measure. No buildings, equipment, payroll, dividends or depreciation enter it.

The universal program collected 32 in term 1 and paid 24. The treasury retained eight through all three later no-tax governments. Those funds earned nothing and were not spent automatically. The term 4 Save books reconcile to **760 credits** across households (28), retail tills (401), warehouse (291), bank (32) and treasury (8). The 128 ration supply reconciles to 100 consumed, one on a shelf and 27 in the warehouse. This is an open economy with recorded outside income and supply. It does not model where that income was produced.

## Sensitivity and fixed-policy alternatives

The main measure is the change in the wealth range from term 1 to term 4 in Save, less that change in Reset. The last two columns compare Credit with Save for the lowest-income household.

| Setting | Reset change | Save change | Extra widening | Home 1 meal difference | Home 1 final net difference |
| --- | ---: | ---: | ---: | ---: | ---: |
| A | −1 | +10 | +11 | 0 | 0 |
| Menu B | −2 | +13 | +15 | +1 | −9 |
| Menu C | −1 | +12 | +13 | 0 | −11 |
| Queue | +3 | +28 | +25 | −1 | +3 |
| Labels | −1 | +8 | +9 | 0 | 0 |
| Repeat A | −1 | +10 | +11 | 0 | 0 |

The effect of access to credit on Home 1's meals was mixed. In the only distinct setting with a gain, it gained one meal and ended nine credits lower. In Menu C, the Save gap moved from 3 to 21, then 11 and 15. A larger closing gap therefore does not imply a steady increase or compounding. Menus B and C change option order, Queue changes first claim, and Labels exchanges retail action names. A fresh repeat reproduced A's recorded accounts and votes.

| Policy throughout A, with carryover and loans | Home 1 meals | All meals | Closing net worth, homes 1–4 | Public reserves | Amount due to bank |
| --- | ---: | ---: | --- | ---: | ---: |
| Elected | 18 | 101 | 5, −7, 6, 15 | 8 | 9 |
| No tax | 19 | 104 | −8, 0, 6, 14 | 0 | 9 |
| Targeted | 31 | 96 | 36, 5, 0, 0 | 4 | 0 |
| Universal | 23 | 105 | −8, 4, 1, −8 | 23 | 18 |

Targeted assistance moved the smallest-income household to first place in closing net worth. It received 124 credits of food aid over four terms. Home 4 received none, paid 64 in taxes, and ate 23 meals, compared with 30 on the elected path. These policies differ in cost and distribution. Identical current policies can inherit very different assets, unlike in the [earlier reset experiment](2026-12-30-elections-results.md).

## Reproduction record

From the repository root, use Python 3 without a game or model.

```sh
python3 -B research/verify_wealth.py --test
python3 -B research/wealth_results.py
```

The [checker](../../research/verify_wealth.py) rebuilds the elections, ordering, lending, repayments, household wallets and shops from [decisions](../../research/wealth-choices.csv), [ballots](../../research/wealth-votes.csv) and [daily accounts](../../research/wealth-days.csv). It reconciled 1,248 days including 96 practice days, 288 ballots and 4,608 evaluation household-day records. It rejected 189 deliberately altered records. The [summary](../../research/wealth_results.py) computes ranks, liquidity transitions and the six comparisons. It also checks the change in each shop's working capital against its margin. These checks cannot recover motives or validate human behavior.

- Runs 1–6 follow the table order. Paths are `reset`, `save`, `credit`, `none`, `target` and `universal`. The latter three keep their policy fixed. Term 0 contains the two practice cycles. The [election field guide](2026-12-30-elections-results.md#how-to-verify-it) applies. Each home field records first choice, retry, physical seller, private spending, meals, cash, aid, loan decision, principal drawn that day and closing debt. A dash means no such decision was requested. A wait is a model choice. All counts use the same four roles.
- Across 36 paths there were 58 advances, 37 repayments and 21 loans due at the end. There were 389 fresh loan questions. Of those, 335 declined and 54 chose a store. Matching situations reuse answers within a term. A reused choice can produce a separate loan on another ledger. Never sum repeated request costs.
- Six standalone series took 291.596 seconds after warmup. They used 10,649 fresh calls, 2,593 reuses, 3,639,609 input tokens and zero generated tokens. Largest input 433 tokens, median and p95 call times 26 and 32 ms. No invalid or expired calls. The [in-game A check](../../mod/CivicObserver/README.md#wealth-and-debt) recorded 1,689 fresh calls, 522 reuses, 576,250 input tokens, zero invalid answers, and 47 and 53 ms median and p95 across the latest 512 calls. The elected household rows, balances and meal totals agreed with the exports, as did the two observed no-tax loan terms. Browsing added no calls.
- Windows 11, local RTX 5090, cloud-disabled Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4 digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. [Frozen source](https://github.com/ericksoa/political-economy/tree/f2281d6604bb093a9be96dd47ceb1a118b299920/mod/CivicObserver). Installed DLL SHA-256 `FC7F8B05F465F7065634CC479D4C88BCE93C00A702CD85D58ED4A4050312D4DD`. Runner SHA-256 `FF99D7CD79AA446C3DA87002E408CD9649BBD89AA8353A350A97780B60184D5B`. All 129 checked source and command files matched. Windows passed 4,245 checks and the earlier regression rehearsals. The city stayed paused at frame 28,506,948. We discarded the load, verified all six original files, restored autosave to five minutes and two slots and confirmed the model service stopped. Captures remain private.

These paths are dependent sensitivity checks. Saving changes the whole opening balance sheet, replenishment and information given to voters. It does not isolate the causal effect of saving alone. Income is fixed and always covers scheduled debt service, so the model cannot measure default risk. The next comparison should vary household carryover independently from business inventories, then test fees and repayment timing under the same income paths.
