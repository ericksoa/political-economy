# Did lending to a shop leave less credit for families?

**31 December 2026 UTC · Credit market pilot v1.** In three of five settings, adding back outstanding business loan principal would have let the bank offer household credit at times when it could not afford to. In one of those settings a family declined all four offers it received over the same four days under a different policy. Losing the chance to borrow did not necessarily cost a meal.

The [primary prediction](2026-12-31-credit-market.md#primary-question) held in all five settings. Waiving suspension increased the rations actually delivered to North by **4, 1, 5, 4 and 4**. Families bought more meals that term in every comparison. Across the full 24 days they came out ahead in two, behind in two and even in one.

[Bridge ledger](../../research/credit-market-bridges.csv) · [Household receipts](../../research/credit-market-days.csv) · [Reproduction instructions](#how-to-reproduce-the-comparison) · [Open Credit in Civic Observer](../../mod/CivicObserver/README.md#credit-and-supplier-suspensions)

## One bank balance at the exact time it mattered

Look at **B, term 2, Home 3**. This home began with two credits and earned 32. In both Grace and Offer, it bought four rations for eight, eight, six and eight. It had four credits left. Both stores had a ration priced at eight on each of the last four days. Home 3 had no outstanding debt.

| What happened in B | Grace | Offer |
| --- | ---: | ---: |
| Bank cash after first-day household loans | 17 | 17 |
| Bank pays the warehouse for North | 0 | 2 |
| Day 2 loan to Home 2 | 8 | 8 |
| Bank cash at Home 3’s turn on days 5–8 | 9 | 7 |
| Offers made to Home 3 during those four days | 4 | 0 |
| Offers accepted | 0 | 0 |
| Day 8 bank cash after North's repayment | 9 | 8 |

The final balance alone would tell the wrong story. North returned one credit **after** the last household loan decision. In Grace, Home 3 declined all four offers. See `h2` in [the daily ledger](../../research/credit-market-days.csv). The two paths have different institutional rules. We cannot know what Home 3 would have selected under Offer with two extra credits at the bank.

Across the five Offer runs, 64 shopping turns met every lending condition except possibly bank funding while a bridge was outstanding. The bank could make 36 offers. On the other **28 turns**, adding back the principal would have put the bank at or above eight. Four were in B, twelve in C and twelve in Queue. They span 15 different setting-days and six setting-household pairs. On Queue day 5, three prospective buyers faced a single remaining ration. The count measures access, with overlap. It cannot tell us how many purchases were lost.

A separate count follows the money. Of the 36 loan offers made while North owed the bank, households accepted **five**. The remaining 31 produced no cash transfer. Over those same days in Grace, households took nine loans across the five settings. The paths changed stock and demand as well as bank cash, so subtracting the two counts would not isolate the effect of credit rationing.

## The signed contract makes a difference

In the [previous study](2026-12-31-liquidity-results.md) North had refused to trade in all three defaults. This time we deliberately selected the previous Room histories and introduced a larger charge **after** bargaining, staffing, household credit and first-day checkout. As in Room, North had been told that no storage bill was due that term. A surprise assessment reversed that assurance. This design tests a shock that the shop could not anticipate.

In every setting the five paths matched the prior Room decisions and checkout up to the shock. North had a contract at seven credits per ration, no remaining shelf stock and access to a warehouse with stock. The first collection left North eight credits to spend. In Stop, deliveries were barred until the remaining bill cleared. In Grace, the warehouse waived the suspension, keeping the same rule for collecting above eight. In both paths the warehouse wrote off anything still due after day two.

| Setting | Warehouse units at shock | North orders in Grace | North delivered, Stop → Grace | Both stores delivered, Stop → Grace | Extra meals in term 2 | Extra meals over terms 2–4 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 15 | 4 | 0 → 4 | 6 → 9 | +1 | +2 |
| B | 8 | 1 | 0 → 1 | 4 → 6 | +1 | −1 |
| C | 7 | 5 | 0 → 5 | 2 → 5 | +3 | +2 |
| Queue | 17 | 4 | 0 → 4 | 0 → 4 | +3 | −1 |
| Labels | 15 | 4 | 0 → 4 | 6 → 9 | +1 | 0 |

Orders are placed on days 1–7 for delivery on days 2–8. In A, South received one fewer ration as North gained four. The two shops together received three more, and households consumed just one additional meal that term. Under Plain, with no bill, North also received **zero** deliveries after day one in every setting. It placed no further orders that term. The observed contrast belongs to the two ways of managing arrears. It cannot tell us that four deliveries already planned in Plain were canceled.

## Who absorbed the loss?

In A the till held 47 credits after checkout. Under all four billed paths the warehouse collected 39 against the 48 due. Stop left nine unpaid. With Grace, North sold enough on day two for the warehouse to collect one more. With Offer, the bank sent nine directly to the warehouse. North used the protected cash to trade. The bank recovered only two against its ten-credit claim at term end.

| Setting | First gap | Warehouse loss, Stop | Warehouse loss, Grace | Offer principal | Returned to bank | Principal lost | Bank loss with fee | Offer meals vs Stop, terms 2–4 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 9 | 9 | 8 | 9 | 2 | 7 | 8 | +11 |
| B | 2 | 2 | 2 | 2 | 1 | 1 | 2 | −4 |
| C | 17 | 17 | 16 | 17 | 3 | 14 | 15 | −7 |
| Queue | 17 | 17 | 16 | 17 | 0 | 17 | 18 | −3 |
| Labels | 9 | 9 | 8 | 9 | 2 | 7 | 8 | +8 |
| Sum of five settings | 54 | 54 | 50 | 54 | 8 | 46 | 51 | +5 |

The bank could cover every gap and North accepted every offer. Line automatically financed the same gaps. Offer and Line led to identical downstream decisions and transactions. The automatic draw is a rule. Counting those paths twice would exaggerate the evidence. Both paid the warehouse in full. Relative to Stop, Offer and Line increased North's deliveries on days 2–8 by 4, 1, 3, 4 and 4 units respectively in A, B, C, Queue and Labels. The bank lost **46 of 54 credits advanced**, plus five unpaid fees.

All of North's restricted savings returned at the next opening, after the bank's claim expired. That timing and limited recourse are imposed rules. They make nonpayment possible even for a business with substantial cash set aside. This is evidence of a loss moving between institutions and of a shared lender constraining household access. No warehouse failed. There is no demonstrated chain of business failures or estimate of real-world default risk.

## What reached the four homes?

These are the original households in A over the 24 days after the shared opening. Each home can hold one paid position per term, including warehouse work. Spending excludes subsidies. Household borrowing and bank write-offs in the last two columns exclude North's loan.

| Path | Meals by home, 1 to 4 | Total | Paid terms | Wages | Spending | Borrowed | Household claims written off |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Plain | 2, 2, 13, 6 | 23 | 8 | 176 | 174 | 24 | 8 |
| Stop | 2, 1, 8, 6 | 17 | 7 | 136 | 126 | 16 | 0 |
| Grace | 2, 3, 7, 7 | 19 | 6 | 120 | 144 | 32 | 13 |
| Offer | 5, 5, 10, 8 | 28 | 9 | 192 | 210 | 40 | 8 |
| Line | 5, 5, 10, 8 | 28 | 9 | 192 | 210 | 40 | 8 |

A illustrates a distributional tradeoff. Under Grace, Home 3 bought one fewer meal than under Stop even though total purchases rose by two. Under Offer, each home gained meals in A compared with Stop. In C the four homes together bought seven fewer than under Stop. The direction depends on the setting.

| Setting | Plain | Stop | Grace | Offer | Line |
| --- | ---: | ---: | ---: | ---: | ---: |
| A | 23 | 17 | 19 | 28 | 28 |
| B | 24 | 24 | 23 | 20 | 20 |
| C | 28 | 28 | 30 | 21 | 21 |
| Queue | 24 | 22 | 21 | 19 | 19 |
| Labels | 24 | 19 | 19 | 27 | 27 |
| Repeat A | 23 | 17 | 19 | 28 | 28 |

These are total meals in terms 2–4. A, B and C differ in menu order. Queue changes checkout priority and Labels exchanges the two shopping action names. Repeat A matched all eleven records apart from run identifiers and timing. These are interacting, deliberately selected histories from one local model, unsuitable for estimating a population effect.

Across the five distinct settings, the warehouse produced 176 units in Stop, 176 in Grace and 192 in Offer. Their corresponding food margins were 304, 316 and 300 credits. Storage payments do not count toward those margins. In A, outstanding household debt at the end of term 4 was zero under Plain and Stop. Under Grace, Offer and Line, Homes 1 and 2 owed nine credits each. Every election retained the no-tax policy. Household purchases, production and the lender's cash measure separate outcomes.

## Next comparison

Keep the same signed contracts and shared lender. Compare day-eight collection with collection immediately after the held funds return, before new hiring. Separately test a reserve protecting one household loan at the bank. Track whether North still chooses credit, whether the bank recovers more principal and which homes actually borrow and eat. A policy can prevent a write-off without improving a family's access to food.

## How to reproduce the comparison

Use Python 3 from the repository root. These commands read only the fictional records. They need neither the game nor a running model.

```sh
python3 -B research/verify_credit_market.py --test
python3 -B research/credit_results.py --detail
python3 -B research/credit_access.py --test --detail
```

- The [protocol and implementation](https://github.com/ericksoa/political-economy/commit/0639b66718d58dcd8661a815f5e44c41473ef69c) were frozen before scoring. The [independent replay](../../research/verify_credit_market.py) rebuilds the market from [choices](../../research/credit-market-choices.csv). It checks [contracts](../../research/credit-market-contracts.csv), [opening payments](../../research/credit-market-openings.csv), [wage offers](../../research/credit-market-talks.csv), [worker accounts](../../research/credit-market-workers.csv), [store payroll](../../research/credit-market-firms.csv), [warehouse flows](../../research/credit-market-flows.csv), [inventory](../../research/credit-market-lots.csv) and [votes](../../research/credit-market-votes.csv).
- The [comparison script](../../research/credit_results.py) checks North, the warehouse and the bank at each close. In the [bridge ledger](../../research/credit-market-bridges.csv), `day1_cash` and `day2_cash` precede collection. `bank` is cash available after household borrowing on day one. `overdue` is the gap **before** any bridge. `day8_cash` precedes bank recovery. The invoice equals first payment plus principal advanced plus late collection plus warehouse loss. The bank claim equals principal plus one if funded. Receipts settle principal first. Unpaid fees do not represent money advanced.
- The [household check](../../research/credit_access.py) reconstructs the rotating queue and remaining stock from [daily receipts](../../research/credit-market-days.csv). `h0` denotes Home 1. It asks whether adding back only outstanding bridge principal could fund an otherwise eligible eight-credit advance at that turn. It leaves earlier decisions fixed. Repeated opportunities can involve the same home, ration or bank funds. They cannot be added up as lost meals.
- [Rebuild and run the mod](../../mod/CivicObserver/README.md#credit-and-supplier-suspensions) to repeat the comparison with local inference. The [exporter](../../mod/CivicObserver/Tests/Credit.cs) runs six settings in order. The in-game check uses a separate fresh execution of A.

## Execution record

- Windows 11 and RTX 5090. Local cloud-disabled Ollama 0.40.26, Nemotron 3.5 Decision 8B NVFP4, 2,048 context, digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 173 checked C# and command files matched. Windows passed 4,824 scripted checks. Installed DLL SHA-256 `E5E62DE2AA95E9392B9F497D1892DA346DB64252DC0796C37CFA19E4158B58EB`. Standalone runner SHA-256 `35D781C323DDD6DCAA5157EA9FCA9B1247D60DC4940EEC50844502C4314A6FCB`.
- Six standalone series took 236.717 seconds after model load. 8,357 fresh calls and 2,408 shared replies used 2,976,743 input tokens and no generated tokens. Median and p95 service times were 27 and 32 ms. No invalid or expired replies interrupted scoring.
- The independent replay checked 1,056 market days including 96 practice days, 3,840 evaluated household days, 240 shop openings and 120 bridge records. It rejected 331 altered datasets. The no-bill control matched the earlier Room series. Repeat A matched on all eleven files excluding run and timing. The household check separately tested the loan queue, repayment timing, prior debt, defaults, retries and overlapping shortages.
- The first launcher session ended its model service before the game check. The game started after the launcher's ten-minute waiting window. We closed the game from the main menu and restarted the same launcher. No lab city had been loaded and no panel questions had been scored. The standalone series was preserved.
- A fresh execution on the paused [lab panel](../../mod/CivicObserver/README.md#credit-and-supplier-suspensions) reproduced A. All 20 path and term views matched the exported records in the panel checks. There were 1,419 calls, 404 shared replies, 505,917 input tokens and no generated tokens. The last 512 service times had median 51 ms and p95 53 ms, excluding queue time. Browsing added no calls. There were zero invalid answers or missing usage counts. The game stayed paused at frame 28,506,946. The pinned household's native cash was 2,684 both before and after. This experiment uses the mod's fictional market.
- We exited without saving, restored five-minute autosave with two slots, checked the six original save files against their backups and confirmed the game and local service stopped. The recording and game files remain private.
