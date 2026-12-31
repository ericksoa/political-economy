# Why did a change of instructions move meals from two to 38?

**31 December 2026 UTC · Reliability pilot v1.** The original and corrected [wholesale results](2026-12-31-wholesale-results.md) both reproduced exactly. We predicted that correcting the warehouse's instructions alone would restore more meals than correcting the shops' instructions alone. **The main run went the other way.** Four homes bought 30 meals with only the buyer correction and 26 with only the seller correction over the same 24 days.

[Study design](2026-12-31-reliability.md) · [What each actor decided](../../research/reliability-choices.csv) · [Contracts actually applied](../../research/reliability-contracts.csv) · [How to verify the result](#how-to-verify-the-result)

## Two decisions opened different routes to trade

The four paths shared a first term in which households bought 30 meals. Two rations remained on shop shelves, the warehouse held 84 credits and its donated stock was gone. Each path then ran three more eight-day terms. Shops could accept the warehouse's quote, refuse it or counter one credit lower. All four paths used the same refill, production and payment rules.

In the second term the seller asked seven in all four paths. North always offered six. South's bid and the warehouse's answer to North were the two decisions that changed.

| First negotiation in A | Pilot | Buyer only | Seller only | Both |
| --- | --- | --- | --- | --- |
| South's bid | Counter 6 | Accept 7 | Counter 6 | Accept 7 |
| Seller's reply to North | Decline | Decline | Match | Match |
| Seller's reply to South | Decline | No counter | Decline | No counter |
| Shops with a contract | Neither | South | North | Both |
| Dock shifts filled | 0 | 1 | 1 | 2 |
| Units delivered | 0 | 8 | 8 | 14 |
| Wholesale receipts | 0 | 56 | 48 | 90 |
| Meals in this term | 2 | 10 | 9 | 13 |
| Meals across all three later terms | 2 | 30 | 26 | 38 |

**Buyer only** told the shop that accepting a rate can trigger a paid opening refill after payroll. The original instructions incorrectly implied that there was no minimum order. The first different choice was South taking the offer. **Seller only** described the price of eight inputs in credits, separating money from physical quantity. Both shops still countered. The first different choice was the warehouse matching North's bid. The revised seller description was used for both the initial quote and the response. Only the latter changed in A.

The pilot served the two remaining shelf rations and never delivered another unit. With both corrections, 14 deliveries in term 2 became 38 over the three terms. Only actual deliveries moved money. Deliveries and meals are distinct events even when the totals happen to coincide.

## How much did each correction matter?

The outcome is the number of meals bought in terms 2–4, out of a possible 96. The primary comparison is Seller only minus Buyer only. The interaction measures how much the contribution of one edit changed with the other edit in place.

| Setting | Pilot | Buyer only | Seller only | Both | Seller − Buyer | Interaction |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 2 | 30 | 26 | 38 | −4 | −16 |
| B | 11 | 11 | 27 | 34 | +16 | +7 |
| C | 10 | 10 | 18 | 18 | +8 | 0 |
| Queue | 18 | 18 | 31 | 30 | +13 | −1 |
| Labels | 2 | 34 | 26 | 36 | −8 | −22 |
| Repeat A | 2 | 30 | 26 | 38 | −4 | −16 |

In A the buyer correction added 28 meals with the original seller message but only 12 with the revised one. The seller correction added 24 meals with the original buyer message but only eight with the revised one. Adding both separate gains would overstate the observed increase by 16 meals. The interaction is 38 − 30 − 26 + 2 = −16.

The seller-only path outperformed the buyer-only path in three of five settings. It improved on Pilot in every setting, but its advantage over Buyer **did not meet the predeclared consistency criterion**. B and C rotate action menus across the entire market. Queue shifts household priority. Labels swaps retail shopping names. The exact A repeat is a reproducibility check. The five settings are related trajectories, not independent estimates of an effect on people.

### Follow the original households

| A, terms 2–4 | Pilot | Buyer only | Seller only | Both |
| --- | ---: | ---: | ---: | ---: |
| Contracts that delivered food | 0 | 4 | 3 | 6 |
| Units requested / delivered | 16 / 0 | 46 / 32 | 33 / 24 | 42 / 38 |
| Wholesale payments | 0 | 224 | 160 | 237 |
| Average price paid by shops | — | 7.00 | 6.67 | 6.24 |
| Average price paid per meal | 8.00 | 7.73 | 7.77 | 7.16 |
| Shop-days empty at close, out of 48 | 48 | 38 | 37 | 18 |
| Paid household-terms, out of 12 | 5 | 10 | 8 | 12 |
| Wages paid | 136 | 216 | 168 | 248 |
| Meals by home, 1 to 4 | 0 / 1 / 0 / 1 | 2 / 9 / 11 / 8 | 2 / 10 / 8 / 6 | 7 / 11 / 13 / 7 |
| Household spending | 16 | 232 | 202 | 272 |
| Bank loss | 0 | 0 | 7 | 0 |
| Debt due at close | 0 | 9 | 27 | 27 |

Home 1 lost its shop job under all four descriptions. With the seller correction alone it earned no wages and bought two meals on credit. The bank wrote off seven credits. With both corrections, Home 1 earned 48 at the dock, spent 52 on seven meals and still owed nine. Home 4 bought one fewer meal under Both than Buyer only. Aggregates conceal these differences. All 150 elections, counting the common first term once per series, returned the no-tax policy. The realized retail price here is spending divided by meals. A dash means no shipment and hence no measured price.

## What if the warehouse had to give the opposite answer?

We kept each original proposal and imposed a rule **only on counteroffers in term 2**. Minus declines all of them and plus matches all of them. A direct acceptance at seven stays binding under either rule. Old uses the original instructions, New the two revised instructions. After that negotiation all further decisions are live. The rule can change two contracts, one or none.

| Meals in terms 2–4 | Old− | Old+ | Match − decline | New− | New+ | Match − decline |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 2 | 10 | +8 | 30 | 38 | +8 |
| B | 11 | 11 | 0 | 34 | 11 | −23 |
| C | 2 | 10 | +8 | 2 | 18 | +16 |
| Queue | 18 | 31 | +13 | 23 | 30 | +7 |
| Labels | 2 | 10 | +8 | 34 | 36 | +2 |
| Repeat A | 2 | 10 | +8 | 30 | 38 | +8 |

In A, requiring acceptance of the two original counters created two supply contracts, eight deliveries and 48 in wholesale payments. Immediate meals rose from two to ten. It produced no further meals in terms 3–4. With the revised descriptions there was only one counter. Matching it gave the second shop a contract. Deliveries rose from eight to 14, wholesale payments from 56 to 90, and the average price paid per meal fell from 8.00 to 7.23. Immediate meals rose from ten to 13 and cumulative meals from 30 to 38. Even holding the first seller rule fixed, changing the descriptions moved total meals by 28 under either rule. The first seller reply alone cannot account for the entire reversal.

**Menu rotation B shows why the follow-up matters.** With revised descriptions, both response rules delivered eight units and served 11 meals in term 2. Under New−, South received all eight for 56. Under New+, North received five for 30 and South three for 21. The warehouse then rejected both counters in term 3 under New+. It posted no shifts even when North later ordered 16 units. It finished with 103 credits, still open but idle. New− instead shipped eight and then 16 more units. The 23-meal difference emerged after the intervention expired.

In all 24 intervention paths the ballots, quote, bids and original seller proposals matched the corresponding unrestricted path before settlement. Eleven interventions changed a proposed reply, eleven agreed with every proposal, and two had no counter to act on. Every one of the 13 paths without a changed reply reproduced its comparison path across all nine market files, ignoring branch name, request numbers and timings. No warehouse failed.

## Do incentives matter more than presentation?

The [separate diagnostic](../../research/reliability-probes.csv) scored 132 new buyer and seller decisions under seven descriptions or presentations, then switched the shop name for the 108 decisions that mention one. None of these 1,032 calls could place an order or pay a worker. We compared decoded actions, so a different name for the same action does not count as a different decision.

| Changed choice vs revised base | Buyer bids | Seller quotes | Seller replies to counters |
| --- | ---: | ---: | ---: |
| Rotate menu | 12/36 | 2/24 | 4/72 |
| Rename action labels | 19/36 | 3/24 | 12/72 |
| Paraphrase the same information | 19/36 | 2/24 | 20/72 |
| Restore original instructions | 9/36 | 2/24 | 11/72 |
| Switch shop name only | 4/36 | — | 8/72 |
| Repeat 1 | 0/36 | 0/24 | 0/72 |
| Repeat 2 | 0/36 | 0/24 | 0/72 |

Both exact repeats reproduced every selected action and score vector. With a changed description the results were less stable. Switching from the original to revised seller text changed 11 replies from matching to declining and none the other way in these cases. In A, the seller's first answer to North changed in the opposite direction. The shop name and menu also mattered with cash, price and inventory unchanged.

The [predeclared comparison](2026-12-31-reliability.md#matched-behavioral-diagnostic) asked whether the fraction of actions changed by an economic difference exceeded each fraction changed by menu rotation, label choice, paraphrase and the two exact repeats. Shop identity and the original wording are reported separately. This is a frequency comparison, not a test of whether a choice was sensible.

| Economic change | Choices changed | Direction | Exceeded all five controls? |
| --- | ---: | --- | --- |
| Buyer faces an ask of seven instead of three | 8/12 | All eight switched from accepting to countering | Yes |
| Seller faces a counter of six instead of two | 12/24 | All twelve switched from declining to matching | Yes |
| Input bill rises from eight to 32, seller sets ask | 2/12 | Both quotes fell from seven to five | Yes |
| Same bill increase, seller responds to counter | 4/36 | Three switched to matching and one to declining | No |

The first seller comparison changes both the ask and the counter, which is always one less. It cannot isolate the offered amount alone. A higher cost changed seller replies less often than renaming the options or paraphrasing the facts. The quote comparison clears the frequency threshold, but both changed quotes went down when costs rose. **Passing this check is insufficient to validate an economic decision model.**

### A limitation in the diagnostic cases

The planned profile formula gave seller cases 2, 5, 8 and 11 prior receipts of eight per unit, above the market's seven-credit ceiling. We kept the planned grid. A supplemental calculation excludes those four profiles from seller comparisons. The change counts become 8/16 for replies to higher offers, 2/8 for quotes under higher costs and 2/24 for replies under higher costs. All three pass/fail verdicts remain the same. The buyer cases still allow an eight-credit retail sale.

The remaining profiles are constructed stress cases, not historical observations. None reproduces the opening balance of 28 donated units across prior shipments and remaining stock. The cases share information across tests. The results describe this model and menu. They do not establish human realism, general price sensitivity or calibrated scores. A better validation set would sample reachable states, preserve inventory provenance and test equivalent descriptions on the same records before giving a new policy control of the market.

## How to verify the result

The [design](2026-12-31-reliability.md) and [code](https://github.com/ericksoa/political-economy/tree/b036dd5eecfa1a9ec39e199c0ef31083560344ff/mod/CivicObserver) were frozen before scoring. Run these commands with Python 3 from the repository root. No live model or game is necessary for replay.

```sh
python3 -B research/verify_reliability.py --test
python3 -B research/reliability_results.py --detail
python3 -B research/reliability_probes.py --test
```

The [replay](../../research/verify_reliability.py) reconstructs what each eligible seller proposed and which response governed settlement. The [summary](../../research/reliability_results.py) compares earlier runs, finds the first changed choices and computes the contrasts. The [probe audit](../../research/reliability_probes.py) decodes alternate labels, checks distributions and compares matched decisions. See [the panel and exporter instructions](../../mod/CivicObserver/README.md#behavioral-reliability) for fresh runs.

- Join on run, path and term. Runs 1–6 follow A, B, C, Queue, Labels and Repeat A. The common practice markets are term 0. Each series shares term 1 across its eight paths. Term 2 onward uses fresh calls. Count each request number once within a run.
- For a proposal, find stage `answer` in [choices](../../research/reliability-choices.csv). Actors 0 and 1 identify the North and South counters. The [contract](../../research/reliability-contracts.csv) records the applied reply and rate. A direct acceptance has no seller response. Only received units move money. The [warehouse ledger](../../research/reliability-flows.csv) and [inventory lots](../../research/reliability-lots.csv) separate revenue from donated and locally made rations.
- [Workers](../../research/reliability-workers.csv), [shop staffing](../../research/reliability-firms.csv), [negotiations](../../research/reliability-talks.csv) and [ballots](../../research/reliability-votes.csv) use the same four homes throughout. In [daily accounts](../../research/reliability-days.csv), `h0` represents Home 1. The ten fields are first choice, retry, seller, spending, meals, cash, aid, loan choice, amount drawn and closing debt. See the [wholesale accounting rules](2026-12-31-wholesale.md).
- [Diagnostic decisions](../../research/reliability-probes.csv) never affect the markets. Scores are in displayed menu order. The `pick` field preserves the raw label and `choice` gives the decoded action. Cases reuse profiles across questions. A score is not an estimate of a human response frequency.

## Execution record

- Windows 11, RTX 5090 and local, cloud-disabled Ollama 0.40.26 with Nemotron 3.5 Decision 8B NVFP4, digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 153 checked C# and command files matched. Windows passed 4,531 checks and the neighborhood rehearsal. Installed DLL SHA-256 `041F98A818CBF659B4180C674441F3EE00771AE178BBEA23485207BF2B2EDE54`. Exporter SHA-256 `416735E95E7408101A1FB8603E46789455F42ECADE58453B2FF29E686385B93D`.
- The six series plus the separate test grid finished in 348.736 seconds after model load. The markets made 11,539 fresh calls, reused 4,284 common opening replies and used 4,081,294 input tokens. Median and p95 call times were 27 and 32 ms. The 1,032 isolated calls used 298,634 input tokens and had 23 and 25 ms median and p95. Neither produced text tokens or logged a failed decision.
- The independent replay verified 1,632 days including 96 practice days, 6,144 evaluated household-day receipts, 768 recorded ballots and 384 shop contract rows. It rejected 299 deliberately altered market records and 44 damaged diagnostic sets. Both historical Talk paths and the A repeat matched across the nine economic files. The replay checks the internal consistency of the records. It cannot authenticate arbitrary alternative model scores from receipts alone.
- A separate [A run in the paused city](../../mod/CivicObserver/README.md#behavioral-reliability) recorded 1,940 completed requests, 714 reused replies, 687,813 input tokens, no generated tokens and no invalid answers. Median and p95 call times were 51 and 53 ms over the last 512 calls, excluding queue time. All 32 term and path views matched the standalone records for the proposals, applied replies, purchases, warehouse balances and household payments shown. Browsing the finished comparison did not change the call count. These comparisons cover the fields on the screen, not all hidden model scores.
- The game stayed paused at frame 28,506,938. After closing the panel the pinned household still held 2,684 in native cash. We exited without saving, restored five-minute autosaves and two slots, and verified all six original save files against their backups. The game and model service stopped. Saves and recordings remain private.
