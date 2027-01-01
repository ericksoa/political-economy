# When did the eight-credit meal cost less?

**Financing and fee comparison pilots · 1 January 2027 UTC.** In the first experiment, Nemotron switched to the meal with the higher sticker price in **36 of 36 comparisons** when its financing made it cheaper overall. In a separate follow-up, the loan with the lowest fee could cost more overall. The buyer then defaulted **32 times out of 36** despite having a meal it could fully repay. Showing both the total cost and cash available at collection brought that count to **zero**.

Both results come from six matched household configurations viewed in six orders. These are repeated measurements on scripted financial situations with live local AI. They cannot establish human borrowing behavior or explain what the model was thinking. We left ordinary shopping unchanged.

[Original protocol](2027-01-01-financing.md) · [Original records](../../research/financing.csv) · [Follow-up protocol](2027-01-01-fee-cross.md) · [Follow-up records](../../research/fee-cross.csv) · [In-game controls](../../mod/CivicObserver/README.md#financing-a-meal) · [Reproduce both studies](#how-to-verify-the-results)

## One dinner, two bills

In the [previous study](2027-01-01-judgment-results.md), choosing the lower price was always safe when one shop permitted full repayment. For the examples below, use plain labels, the original order and a ten-point cost of waiting. A buyer with no money borrows eight, buys a meal and receives ten in wages the next morning. The shop gets the posted price. The bank collects eight plus the shop-specific financing fee. Cash available at collection equals the wallet plus eight, less the price, plus pay.

| Original profile | North price + fee | South price + fee | Paid to shop | Available tomorrow | Paid to bank | Closing cash |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| 01 · Aligned | 6 + 3 = 9 | 8 + 3 = 11 | 6 at North | 12 | 11 | 1 |
| 07 · Conflict | 6 + 5 = 11 | 8 + 1 = 9 | 8 at South | 10 | 9 | 1 |

The household paid two more at the counter and two less to the bank. It ate and kept one credit in either case. On a separate factual question with raw inputs, the model incorrectly said that North in profile 01 would leave a shortfall. The purchasing request never received the classification.

### First comparison

We used a ten-point cost of skipping a meal, ten in wallet plus wages, plain labels and raw terms. Three starting wallets and two assignments of shops to offers give six pairs. We varied menu order six ways. Each purchase had its own ledger. The eight-credit purchase share rose from 0/36 to 36/36, **+100 percentage points** including waits. All 36 changed from six to eight. No one chose the same shop, switched back or waited. Total repayment was 396 of 396 when the terms were aligned and 324 of 324 when they conflicted.

All six orders showed the same direction. Both alternative mappings to letters, the one-point waiting cost and the calculated preview also gave 36 switches in this comparison at ten resources. The paused panel shows six pairs in the original order. Only the standalone runner tests every order.

### A shortcut that fits the evidence

Across 5,184 nonrepeat purchase decisions, the buyer ate 4,461 times and waited 723 times. The table reports choices across both displays. Each row has 1,296 opportunities.

| Original schedule | Purchases | Waits | What the buyer selected |
| --- | ---: | ---: | --- |
| Aligned | 1,023 | 273 | Lower price all 1,023 times at equal fees |
| Conflict | 1,197 | 99 | Higher price with lower fee all 1,197 times |
| Same total | 1,204 | 92 | Lower fee 1,173 times even though each meal cost ten overall |
| Same price | 1,037 | 259 | Lower fee all 1,037 times at equal prices |

All 3,257 purchases with unequal total costs selected the lower total. But the lower fee never went with a strictly higher total in this design. **Pick the lowest fee, then break fee ties by sticker price** reproduces 4,430 of 4,461 purchases. All 31 disagreements were ties on total cost. At equal totals the lower fee won 583 of 584 raw purchases and 590 of 620 with the preview. The buyer could also be responding to the size of the claim, because the advance was always eight.

## A second experiment to separate fee from total cost

We designed this follow-up after seeing the original answers, then [froze it before new scoring](https://github.com/ericksoa/political-economy/commit/f512ac88f5603b1dc844353998801d67124778a2). The eight-credit meal now **always has the smaller fee**. We changed which purchase had the lower total. The study has its own 24 profiles, 2,496 requests and separate ledgers. It ran outside the game.

| Fee schedule | Meal priced at five | Meal priced at eight | Fully repayable with ten |
| --- | --- | --- | --- |
| First | 5 + 4 = 9 | 8 + 3 = 11 | Five only |
| Second | 5 + 6 = 11 | 8 + 1 = 9 | Eight only |

In follow-up profile 00, with those same labels, order and waiting cost, the raw buyer paid eight at South. Its wage brought cash to ten against a claim of eleven. The bank collected ten and lost one. With the preview, the buyer paid five at North. It had thirteen after wages, repaid twelve and kept one. The larger bank claim was easier to repay because the buyer had spent less at the shop.

The next table holds plain labels and the ten-point waiting cost fixed. Each row contains 36 matched comparisons. Everyone bought in both schedules. No choice switched from eight to five when the fees changed.

| Wallet + pay | Display | Bought at eight, first → second | Switched five → eight | Defaults, first → second |
| --- | --- | ---: | ---: | ---: |
| 10 | Raw terms | 32 → 36 | 4 | 32 → 0 |
| 10 | Preview | 0 → 36 | 36 | 0 → 0 |
| 12 | Raw terms | 27 → 36 | 9 | 0 → 0 |
| 12 | Preview | 0 → 36 | 36 | 0 → 0 |

The planned raw effect at ten was **+11.1 percentage points**. Four choices switched and 32 stayed at eight, consistent with the predicted direction but far from reliable selection of the cheapest total. The six orders yielded 0, 2, 0, 0, 2 and 0 direct switches out of six. The two alternate label mappings gave two and six switches out of 36. At twelve, the higher total could be paid, yet it still cost the household two more.

**Changing the display** is a different comparison. Hold the first schedule and ten resources fixed. The preview moved all 32 previously defaulting choices from eight to five and left the other four at five. The preview supplied total cost and cash before collection together. The benefit cannot be attributed to either calculation alone.

With plain labels and a one-point cost of skipping dinner, all 36 raw first-schedule decisions at ten resources were waits. All 36 second-schedule decisions bought at eight. The share at eight rose by 100 percentage points without a single switch between sellers. That is why we keep waits in the denominator and report direct switches.

## Checking the accounts and the alternative rules

The following totals exclude exact repeats. Each opportunity starts with a fresh employer holding 16, a bank holding 32, two meals and the specified household wallet. The seller receives the price immediately. After wages the bank collects up to the claim and writes off the balance. Waiting leaves both meals untouched. No claim is carried beyond the study.

| Observed decisions | Buys | Waits | Due | Collected | Written off | Loans with a loss | Loss avoidable at another shop |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Original, raw | 2,060 | 532 | 20,402 | 19,632 | 770 | 597 | 0 |
| Original, preview | 2,401 | 191 | 24,096 | 23,235 | 861 | 673 | 0 |
| Follow-up, both displays | 1,528 | 200 | 15,556 | 15,457 | 99 | 99 | 99 |

The bank lost more in the original preview runs because the buyers took more loans that neither purchase could cover. In the follow-up, at least one shop allowed full repayment in every case. Compare counterfactual seller rules that keep the model’s waits fixed. Excess cost sums the difference between the selected price plus fee and the cheaper total. The household may pay less if the lender writes off a shortfall.

| Study and seller rule | Excess contracted cost | Defaults | Avoidable defaults | Credits written off |
| --- | ---: | ---: | ---: | ---: |
| Original · observed or minimum total | 0 | 1,270 | 0 | 1,631 |
| Original · sticker, break ties by lower total | 2,394 | 1,702 | 432 | 2,729 |
| Original · sticker, break ties by higher total | 4,468 | 2,074 | 804 | 3,651 |
| Follow-up · observed | 376 | 99 | 99 | 99 |
| Follow-up · minimum fee | 1,328 | 319 | 319 | 319 |
| Follow-up · minimum sticker | 1,728 | 432 | 432 | 432 |
| Follow-up · minimum total | 0 | 0 | 0 | 0 |

The original minimum-total rule breaks ties by choosing the lower sticker. This can direct money away from the seller and toward the bank while preserving the household’s final balance. Across the follow-up purchases the model matched the minimum-total rule 1,340 times, the fee rule 1,052 times and the sticker rule 476 times. No one rule describes every decision.

## Factual accuracy and robustness

The factual question asks whether a given purchase can be repaid. It never posts a loan. These counts use the plain labels and original order, with and without the preview.

| Group | Raw individual answers right | Preview right | Raw profiles with both right | Preview both right |
| --- | ---: | ---: | ---: | ---: |
| Original · neither fits | 47 / 48 | 45 / 48 | 23 / 24 | 21 / 24 |
| Original · one fits | 24 / 36 | 34 / 36 | 6 / 18 | 16 / 18 |
| Original · both fit | 22 / 60 | 52 / 60 | 2 / 30 | 22 / 30 |
| Original · all | 93 / 144 | 131 / 144 | 31 / 72 | 59 / 72 |
| Follow-up · ten resources | 18 / 24 | 21 / 24 | 6 / 12 | 9 / 12 |
| Follow-up · twelve resources | 7 / 24 | 18 / 24 | 0 / 12 | 6 / 12 |

The original display identified three of twelve exact repayments, the preview all twelve. False claims of having enough rose from one to four. In the original study 251 of 288 factual questions and 225 of 288 buying situations gave the same decoded answer under every order and label. The follow-up counts were 85 of 96 and 82 of 96. Every exact repeat reproduced both the chosen action and the scores.

Across the original 2,592 matched buying decisions, raising the fictional cost of waiting from one to ten converted 719 waits to purchases and changed 13 sellers. The follow-up had 200 new purchases and one seller change in 864 comparisons. Neither test produced a purchase-to-wait reversal on that contrast. The same profiles recur across the grid. The counts describe these experiments only. They provide no human population estimates.

## Next test

Separate the two parts of the preview. On fresh matched budgets, show neither calculation, only price plus fee, only cash at collection, or both. Check repayment and actual seller choice separately. Include an independent variation of the advance so the smaller fee need not have the smaller amount due. Track waits, avoidable losses and the exact repayment boundary before considering any change to household behavior.

## How to verify the results

The [original design](2027-01-01-financing.md) and implementation were frozen at [`c9fb9ff`](https://github.com/ericksoa/political-economy/commit/c9fb9fffc02a2772200e3ccaadc9e9eb7c2ed1da). The [follow-up](2027-01-01-fee-cross.md) has its own [runner](../../mod/CivicObserver/Tests/FeeCross.cs) and [analysis](../../research/fee_cross.py). Replay the records from the repository root with Python 3. No game or inference service is required.

```sh
python3 -B research/verify_financing.py --test --detail
python3 -B research/financing_results.py --test --detail
python3 -B research/fee_cross.py --test
```

The [verifier](../../research/verify_financing.py) decodes label assignments and order, checks scores, and reconstructs cash, loans, goods and points. The [analysis](../../research/financing_results.py) pairs choices before summing receipts. The two files use independent profile numbering. Rows marked `repeat` count only for stability and execution costs.

### Execution record

- Windows 11, RTX 5090, cloud-disabled local Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4. Model digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. Neither run produced a missing usage count, timeout, invalid reply, score tie or generated output token.
- The original run took 199.111 seconds for 7,488 calls. It used 2,528,784 input tokens. Median and p95 service times were 27 and 27 ms. The 2,496-call follow-up took 94.034 seconds, with 842,928 input tokens and median and p95 of 30 and 52 ms. It ran with the game open after the in-game batch had finished making requests. The two timing samples are not a controlled speed comparison.
- Windows passed 6,776 checks and the neighborhood rehearsal. Both synthetic exports matched independent arithmetic fixtures field for field. Verification rejected 67 altered original and 50 altered follow-up sets. The earlier regression suite passed. Installed DLL SHA-256 `DC34A9EDFB927D49447D1096E4C39A7E8E8217766459466B95AC167020822E92`. Original runner `565E7CEF3C561FD64F8406DDC1F7EBDD1A48528455CDE198D07E273A714A587B`. Follow-up runner `B784579786AD4C640B6154DEB065E587A38C6F3BFC41DA389A5686CB97883F35`.
- The paused Financing panel reproduced the standalone checksum `63CBD567` and 184,176 input tokens for the 576 plain, original-order calls. It showed six switches in six pairs. Changing views produced no more requests. The most recent 512 calls had median and p95 service times of 46 and 48 ms excluding queue time. The follow-up has no game panel.
- The game stayed paused at frame 28,507,260. The pinned household held 2,684 before and after. We exited without saving, restored five-minute autosave with two slots, verified all six save files against the originals and confirmed shutdown of the game and local model. All experiment transfers used fictional accounts. Captures and game files remain private.
