# The refund restored the buyer’s cash. The pantry stayed empty.

**30 December 2026 UTC · One matched pair in Cities II.** The [engineering pilot](https://github.com/ericksoa/political-economy/blob/5f6840b15a2b532956db73acfd4331245bbf7e8b/docs/studies/2026-12-30-food-ledger.md) passed. The separate food model credited one delivery and refunded the other order to its original payer. All 13 journal entries in the game panel matched the standalone replay. Eight fictional rations and 24 credits balanced at every step.

The refund and meals were **model outcomes**. Cities II provided checkout and travel evidence. We could not establish an item handoff, a native refund or anyone's hunger.

## What happened in the city

Both shoppers bought `ConvenienceFood` at the same company and leased building. The first household had two members and the second had four. The game showed equal and opposite cash changes around each purchase. Requested quantities and net stock changes differed. We did not convert either quantity into edible units.

| Game reading | Benjamin’s household | Denton’s household |
| --- | ---: | ---: |
| Checkout frame | 28,529,238 | 28,550,918 |
| Requested units | 69 | 87 |
| Household debit and equal seller credit | 786 | 1,407 |
| Net decrease in store stock | 10 | 18 |
| Shared resources before → after | 0 → 785 | 0 → 1,407 |
| Travel evidence | Visit at 28,550,517 | Failed path at 28,552,997 |
| Elapsed game minutes from own checkout | 116.9 | 11.4 |
| Shared resources at visit or failure | 668 | 1,375 |
| Shared resources at +60 / +120 / +180 minutes | 726 / 662 / 596 | 1,237 / 1,067 / 908 |
| Later decreases fitting reported use / all after event | 12 / 12 | 30 / 30 |
| Observed full / partial reverse cash pairs | 0 / 0 | 0 / 0 |
| Household units of this product | Unknown | Unknown |

Benjamin reached the building 401 frames before Denton’s checkout. At frame 28,552,988 the existing lab intervention removed 45 destination options from **one** pending route search, leaving one starting option intact. The game reported a path failure nine frames later and a going-home purpose eight frames after that. We saw no later visit by Denton in the window. A purpose is not proof of arriving home.

Denton’s household continued to use its pooled balance, down **467** after the path failed. This agrees with the [earlier observations](2026-12-30-supplies-results.md). The difference of one between Benjamin’s debit and pool gain remains unexplained. Shared resources and cash have different units. No matching reverse cash pair appeared in either window. A later or hidden transfer could escape detection.

## What the food model did

The model assigned each household an empty pantry, twelve credits and three hourly meal checks. Both placed one three-ration order for six credits. The merchant began with eight rations and no cash. Buying moved payment into escrow and goods into transit. The model had no access to game account handles.

- Benjamin’s first meal check came before the visit. The model recorded a shortfall. At the visit it credited the pantry with three rations and paid the shop. The household used one ration at each of the next two checks and finished with one.
- At the failed path the model returned all three undamaged rations to the shop. A separate entry refunded six credits from escrow to Denton’s household. Its three demand checks all found an empty pantry. A refund restores purchasing power. Getting food still requires another source.
- Closing stock was **five in the shop + one in a pantry + two eaten = eight**. Closing credits were **six at the shop + six with Benjamin’s household + twelve with Denton’s = 24**. Nothing remained reserved, lost, in transit or in escrow. Counting the refund again would overstate total cash.

### Change only the second outcome

The other two rows below are offline replays. They use the same checkout times and the same fourth frame. No second city was run. Benjamin’s household has the same outcome in all three.

| Rule at the second event | Denton’s meals met / missed | Denton’s credits | Shop credits | Escrow | Available / in transit |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Failure and refund](../../research/food-failure.csv) using observed timing | 0 / 3 | 12 | 6 | 0 | 5 / 0 |
| [Assume a visit](../../research/food-visit.csv) | 3 / 0 | 6 | 12 | 0 | 2 / 0 |
| [Leave unresolved](../../research/food-unknown.csv) | 0 / 3 | 6 | 6 | 6 | 2 / 3 |

The first and last rows produce the same missed meals but different ability to buy again. A missing signal cannot justify either a refund or shop revenue. The comparison follows from the chosen settlement rules. It cannot tell us how people would respond, or estimate the effect of losing access across a city.

## Reproduction and limits

Run the [ledger checker](../../research/verify_food.py) from the repository root with Python 3. It matches the four event times against the [game readings](../../research/food-native.csv), reconstructs the schedule, checks every receipt and reconciles each step. Its negative tests rejected all 429 deletions, duplications, adjacent swaps and single-field changes tried across the three journals. The [pool checker](../../research/verify_supplies.py) checks the recorded totals and first three declines after each event. Neither checker can observe the original game or verify hidden transactions.

```sh
python3 -B research/verify_food.py --test
python3 -B research/verify_supplies.py research/food-native.csv
```

On Windows, reproduce the journals from the [frozen C# source](https://github.com/ericksoa/political-economy/tree/5f6840b15a2b532956db73acfd4331245bbf7e8b/mod/CivicObserver) without a save or game assemblies. From `mod/CivicObserver`, run the following. The repository CSVs use LF line endings.

```bat
Tests\Food.cmd 28529238 28550517 28550918 28552997 failure
Tests\Food.cmd 28529238 28550517 28550918 28552997 visit
Tests\Food.cmd 28529238 28550517 28550918 28552997 unknown
```

In those journals home 0 owns order A and home 1 owns order B. Meal rows belong to the household, with no order ID. Units on a failure are the undelivered quantity. Loss is the subset that never returns. Credits on reservation, delivery and refund describe different movements of the same money. The native readings use the earlier [supplies format](2026-12-30-supplies-results.md#reproduce-and-challenge-the-result). Empty item readings are unknown.

**Run record.** [Food ledger](../../mod/CivicObserver/README.md#food-ledger) on the original [8,200-resident save and game library](2026-12-30-receipt-results.md#reproduction-and-limits), both hashes checked. Cities II 1.7.0f1 on a local RTX 5090. Installed mod SHA-256 `33E726C54CC319AE05671E9D1085D94AB23A6D5366A74249F28F966389B9D0D7`. All 98 source and build files checked against the development copy matched. Windows passed 461 checks plus separate access, receipt, trip, neighborhood, labor, production, display and retained-choice rehearsals. Synthetic tests cover partial handoff, missing evidence, duplicate attempts, overflow, stock competition, replay and browsing.

One fresh load screened 384 homes and 96 checkout rows through matching. Six eligible passive trips yielded three visits by matching and no interrupted candidates. Both selected cases finished 32,768 frames after their own checkout with 512 paired household-system readings each. Start frame 28,506,938, last observer frame 28,583,702, 76,748 simulation ticks and zero detected gaps. Timing sampled after completion showed 106.05 wall seconds per game hour, 10,124 running frames at the fastest setting and frame p50 / p95 of 78 / 79 ms over the last 4,096 samples. No inference calls or tokens. The load was discarded, the six original files matched their backups and autosave was restored to five minutes and two slots. Captures remain private.

The earlier buyer was selected on visiting. Timing, households, quantities and native randomness differed. This pilot validates a bookkeeping mechanism. [#9](https://github.com/ericksoa/political-economy/issues/9) remains open for order-linked native evidence. Keep [#11](https://github.com/ericksoa/political-economy/issues/11) on the separate income endpoint. The next useful test is whether a refunded household can place a new order with another supplier before the next meal, while a household with funds still held faces the same prices and available stock. Keep the original and replacement orders distinct.
