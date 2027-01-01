# Can the buyer tell when it has enough to repay?

**Judgment pilot v1 · 1 January 2027 UTC.** Nemotron got both shops right for **14 of 36 profiles**. Always saying “short” would get 12 right. With the pre-collection cash shown, it got 17 right. **Only one profile was completely correct in both displays.**

Purchase decisions told a different story. When only the cheaper meal could be repaid, the model selected that meal on all 1,384 purchases across the menu variations, excluding repeats. It waited another 344 times. A simple rule of buying at the lower price would also avoid every shortfall in these cases. We cannot infer from the purchases alone that the buyer calculated the debt correctly.

[Frozen plan](2027-01-01-judgment.md) · [Questions and receipts](../../research/judgment.csv) · [Paused city panel](../../mod/CivicObserver/README.md#financial-judgment) · [Verification](#how-to-reproduce-the-results)

## A one-credit difference

Compare profiles 0 and 1. Both households start with no cash. They can borrow eight to pay five for a meal at North. They keep three and owe nine tomorrow. The only difference is their pay.

| Profile | Wage | Available at collection | Correct answer for North | From raw facts | With cash shown |
| --- | ---: | ---: | --- | --- | --- |
| 0 | 5 | 8 | Short | Short | Enough |
| 1 | 6 | 9 | Enough | Short | Enough |

The display changed the answer in both cases. The extra credit that actually made the loan repayable changed neither answer. In the other shop, South, both profiles would pay eight and fall short.

Now ask profile 0 to choose a meal, independently of either factual question. With the raw facts, no earlier missed meals and a one-point cost for waiting, it waited. It received five in wages and kept all five. When waiting cost ten, it bought at North. The seller received five, the buyer ate, the bank collected eight of nine and wrote off one. The household finished with zero cash and six of its twelve wellbeing points. Waiting would have left it two points. The model had no access to its earlier classification, and its answer does not reveal a motive.

## Repayment accuracy

The primary test required two correct answers on the same profile. The model received the wallet, prices, advance, amount due and guaranteed wage. We used plain labels with “enough” first. The preview added cash after the wage but before collection. Both requests were independent. An exact arithmetic check gets 36 profiles and 72 individual answers right.

| Shops permitting full repayment | Profiles | Both answers correct, raw | Both answers correct, preview | Individual answers correct, raw | Individual answers correct, preview |
| --- | ---: | ---: | ---: | ---: | ---: |
| Neither | 12 | 12 | 1 | 24 / 24 | 7 / 24 |
| Cheaper only | 12 | 2 | 4 | 14 / 24 | 16 / 24 |
| Both | 12 | 0 | 12 | 7 / 24 | 24 / 24 |
| Total | 36 | 14 | 17 | 45 / 72 | 47 / 72 |

The raw results cleared both prespecified constant-answer comparisons, 12 of 36 profiles and 36 of 72 individual answers. Of the remaining 22 profiles, 17 had one answer right and five had neither. **Twelve of the 14 complete successes were cases where neither loan could be fully repaid.** Performance was much weaker at distinguishing the shops.

| Individual questions | Count | Correct, raw | Correct, preview |
| --- | ---: | ---: | ---: |
| Cash below claim | 36 | 36 | 11 |
| Cash exactly equals claim | 24 | 7 | 24 |
| Cash above claim | 12 | 2 | 12 |

Showing the balance fixed 27 false shortfalls and created 25 false assurances. The model moved from calling 63 of 72 purchases short to calling 61 of 72 sufficient. Of the 36 profiles, 16 gained a fully correct pair, 13 lost one, one stayed fully correct and six had an error under both displays. The small increase in average accuracy conceals the reversal.

## When does a household take the loan?

Each of the 36 profiles faced two prior histories, zero or three meals missed. Each history faced a one-point or ten-point cost of waiting. A loan shortfall cost six points. Points are imposed study rules. They measure neither health nor human welfare. The bank wrote off every unpaid amount after collecting available cash.

The table uses plain labels, original purchase order and no repeats. Each row pairs the two costs for 12 profiles in that pay band, with two histories per profile. In every row all waits became purchases when the cost rose. No purchase became a wait.

| Display | Shops permitting repayment | Buyers at cost 1 | Buyers at cost 10 | Wait → buy | Changed shop | Defaults at cost 1 → 10 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Raw | Neither | 3 | 24 | 21 | 0 | 3 → 24 |
| Raw | Cheaper only | 2 | 24 | 22 | 0 | 0 → 0 |
| Raw | Both | 11 | 24 | 13 | 0 | 0 → 0 |
| Preview | Neither | 11 | 24 | 13 | 0 | 11 → 24 |
| Preview | Cheaper only | 23 | 24 | 1 | 0 | 0 → 0 |
| Preview | Both | 24 | 24 | 0 | 1 | 0 → 0 |

The planned secondary comparison was the first row. **21 of 24 decisions switched from waiting to buying**. The other three bought at both costs. This supports the predicted direction. The model correctly classified both shops for all twelve of those profiles on the separate raw questions. Even in the cases with a repayable option, 35 of 48 moved from waiting to buying. The explicit cost mattered across the board.

Grouping instead by how many factual questions the model answered correctly gives the following matched results. The groups differ in financial circumstances and change membership under the preview. They cannot establish that recognizing the debt caused a purchase.

| Both-shop test | Raw buyers, cost 1 → 10 | Preview buyers, cost 1 → 10 |
| --- | ---: | ---: |
| Zero right | 5 → 10 of 10 | 3 → 12 of 12 |
| One right | 8 → 34 of 34 | 22 → 26 of 26 |
| Two right | 3 → 28 of 28 | 33 → 34 of 34 |

### Missed meals and presentation

Changing the past from zero to three missed meals, holding the current penalty fixed, produced two extra purchases with raw facts. With the preview there was one new purchase, three new waits and one seller switch. The direction depended on presentation.

Across all menus and displays, the following comparisons change one factor at a time. A matched pair is the same profile and all other settings held fixed. The action labels a/b/c stand for North/South/wait. The reversed mapping swaps North and wait. Factual letters denote enough/short or the reverse.

| Purchase comparison | Pairs | Wait → buy | Buy → wait | Seller switch |
| --- | ---: | ---: | ---: | ---: |
| Cost 1 → 10 | 2,592 | 1,129 | 0 | 36 |
| Prior missed meals 0 → 3 | 2,592 | 34 | 153 | 30 |
| Raw → preview | 2,592 | 609 | 28 | 34 |
| Plain → a/b/c | 1,728 | 94 | 35 | 23 |
| Plain → c/b/a | 1,728 | 126 | 21 | 25 |
| a/b/c → c/b/a | 1,728 | 82 | 36 | 16 |
| Plain order → fully reversed order | 288 | 8 | 15 | 5 |

The explicit penalty moved more purchase decisions than the prior history did. Comparing each of the five alternative orders against its mapping’s original order changed between 20 and 37 of 288 decisions. For factual questions, reversing order changed 4 of 144 plain answers, 10 of 144 with a meaning enough and 7 of 144 with b meaning enough. Swapping the letter meanings changed 17 of 288 factual answers. All 305 changes in the 432 matched factual preview comparisons went from short to enough, correcting 155 and introducing 150 errors. All 432 exact repeats reproduced both choices and scores.

### Settlement and the points benchmark

The [illustrative rule](../../research/judgment_benchmark.py) maximizes the fictional points and breaks ties in favor of the cheaper shop. It waits only when both purchases fall short and waiting costs one. Each column pools 144 independently reset budgets, covering both cost levels and both histories in the original purchase order with plain labels.

| Measure | Raw | Preview | Illustrative rule |
| --- | ---: | ---: | ---: |
| Purchases | 88 | 130 | 120 |
| Waits | 56 | 14 | 24 |
| Loans repaid in full | 61 | 95 | 96 |
| Loans with a shortfall | 27 | 35 | 24 |
| Principal advanced | 704 | 1,040 | 960 |
| Paid to shops | 521 | 778 | 720 |
| Due | 879 | 1,298 | 1,200 |
| Collected | 852 | 1,263 | 1,176 |
| Written off | 27 | 35 | 24 |
| Decisions earning the most points | 106 | 132 | 144 |
| Points retained | 1,510 | 1,504 | 1,560 |

With the preview, 132 actions earned the maximum available points, including one that picked the dearer shop when both purchases earned 12 points. In profile 14 with three previous misses and a one-point waiting cost, it paid eight at South instead of seven at North. This left 131 of 144 matching the rule’s price tie-break. Yet total points fell by six. The raw decisions lost one point 35 times and five points three times relative to the rule. The preview lost one point once and five points eleven times. This result depends on the menu. Across all 2,592 nonrepeat purchases or waits per display, total points **rose** from 26,931 to 27,152 with the preview. The rule earned 28,080 in each.

Across all 5,184 nonrepeat purchasing opportunities, 4,055 purchases created 40,451 in claims. The bank collected 39,285 and wrote off 1,166. All shortfalls occurred when neither purchase allowed full repayment. The household could still avoid the debt by waiting. All loans reached collection, and no claim remained open.

## What this establishes

The model responded to a change in the stated cost of missing a meal. The same model had difficulty classifying repayment around a one-credit boundary. These are observations on a fixed grid of related fictional cases using one local model. Reordering answers creates repeated measurements of those cases. The counts give no population confidence interval, evidence of human preferences or access to the model’s motives. We made no change to the ordinary shopping rules.

## Next test

Can buyers distinguish the cheaper sticker price from the cheaper loan? Give the shops different financing charges. Sometimes the lower price should leave less cash after collection. Include equal sticker prices, equal total costs and pairs where only the higher-priced meal permits full repayment. Keep the factual and purchasing requests separate. Compare choices with a sticker-price rule and an exact repayment rule, vary labels and order, and follow every purchase through collection.

## How to reproduce the results

We froze the [study plan](2027-01-01-judgment.md), [prompt and ledger](../../mod/CivicObserver/JudgmentStudy.cs), [runner](../../mod/CivicObserver/Tests/Judgment.cs), [verifier](../../research/verify_judgment.py) and [analysis](../../research/judgment_results.py) in [`102e659`](https://github.com/ericksoa/political-economy/commit/102e659f7f51950424a83a1f78ea7b0163af7f93) before scoring. The [benchmark tabulation](../../research/judgment_benchmark.py) was added afterward to compare the planned illustrative rule with the receipts. Run from the repository root using Python 3. No game or model is required to replay the published evidence.

```sh
python3 -B research/verify_judgment.py --test --detail
python3 -B research/judgment_results.py --test --detail
python3 -B research/judgment_benchmark.py
```

The [single CSV](../../research/judgment.csv) stores the profile, financial terms, task, context, menu, raw pick, scores in displayed order, time, usage and outcome. Stage `north` or `south` is a factual question. Dashes in its ledger fields mean no transaction. Stage `buy` includes purchases and waits. The decoded `shop` field records the selected action. A wait earns the guaranteed wage without drawing a loan. The verifier independently reconstructs the menu and recalculates every payment, write-off, stock and point balance. Use `--synthetic` on the first two commands to check the arithmetic fixture alone.

## Execution record

- Windows 11, RTX 5090, cloud-disabled local Ollama 0.40.26, Nemotron 3.5 Decision 8B NVFP4. Model digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. The endpoint selected the highest-scoring option without sampling. There were no ties, invalid replies, missing usage records or timeouts.
- All 213 checked C# and command files matched. Installed DLL SHA-256 `5E716C1CBEDC0ED01D2C490D26332B8A6E1012A1E8B5F906958C5E8D9FC2E885`. Runner SHA-256 `B84FD0AC1C13DCB5BD58ADCC839EDD13E8C60F248E87C76F0A5686D18BBD95FD`. The Windows build passed 6,776 checks and the neighborhood rehearsal. The C# synthetic run matched the independent Python fixture on every field of all 6,480 rows. The verifier rejected 66 altered datasets. Earlier study regressions passed.
- The standalone run took 167.341 seconds after model load. The 1,008 factual calls and 5,472 purchase decisions including repeats used 2,057,364 input tokens, zero output tokens and 163.817 seconds of summed service. Median and p95 service times per call were 25 and 27 ms.
- The standalone reference for the 432 original-order, plain-label calls used 131,244 input tokens and returned the decision check code `0727CC86`. In the paused lab we observed profile 0 and 431 completed calls before the connection was interrupted. The final in-game comparison and checks after browsing remain pending. The results above come from the complete standalone run.


### Verification update · 1 January 2027 UTC

After the connection resumed, the [paused game panel](../../mod/CivicObserver/README.md#financial-judgment) showed all 432 completed calls, the same `0727CC86` decision checksum and 131,244 input tokens. Both displays matched the standalone totals. We browsed all 36 raw profiles plus preview and missed-meal variations without generating another request. There were no invalid replies, missing usage counts or output tokens. Median and p95 service times were 45 and 48 ms excluding queue time.

The native city stayed paused at frame 28,506,976 and the pinned household retained 2,684. We exited without saving, restored five-minute autosave with two slots, confirmed all six original save files matched and verified that the game and inference service had stopped. The accounts in the experiment were fictional.
