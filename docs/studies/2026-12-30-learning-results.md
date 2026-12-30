# Better stocked shops, but no extra meals for the smallest budget

**30 December 2026 UTC · Learning and competition pilot.** In the third eight-day market, managers who saw their own past trading records served **26 meals versus 20** in the main comparison. The average price paid rose from **4.80 to 6.46 credits**. Home 1 spent its entire budget of 32 instead of 24 and still ate five times. Home 4 gained three meals.

The [primary test](2026-12-30-learning.md) passed in all five settings and the repeat. A conventional three-unit inventory target matched or beat Memory on meals in each of the five settings in cycle 3. Independent prices did not consistently beat one common price. These are results from a small fictional economy. No household cash or inventory in Cities II changed.

## What counted as experience?

One shop saw its own sales, gross margin, first choices, orders, receipts, empty openings, skipped reorders and sales by price in each completed cycle. It received no record of the other shop's private accounts. The other shop had its own record. The AI made fresh decisions with this information. Model weights stayed fixed. Cash and stock restarted each cycle. No household remembered an earlier cycle.

Fresh and Memory shared all cycle 1 choices. In cycles 2 and 3 only Memory managers received prior records. There was no performance feedback from a later cycle. The last cycle restricted deliveries on days 4 and 5. The shops received no advance notice.

### How many more meals did Memory serve than Fresh?

| Setting | Cycle 1 | Cycle 2 | Cycle 3, primary | Cycle 4, supply cut |
| --- | ---: | ---: | ---: | ---: |
| A, original menu | 0 | +6 | +6 | +6 |
| B, rotate one position | 0 | +8 | +7 | +3 |
| C, rotate two positions | 0 | +9 | +9 | +10 |
| Shift household priority | 0 | +6 | +6 | +6 |
| Exchange store labels | 0 | +6 | +6 | +6 |
| Repeat A, fresh calls | 0 | +6 | +6 | +6 |

In A the Memory sequence was **20, 26, 26, 24** and Fresh was **20, 20, 20, 18**. Every recorded daily outcome in repeat A matched A. Most of the improvement came with the first exposure to a prior record. More history did not consistently help. In B, Memory fell from 26 to 25 before the shock.

This compares access to records, including the added text and its formatting. It cannot separate informative experience from a response to a longer prompt or prove that the model learned a lasting skill. Settings are related checks of one design, not independent neighborhoods. No population confidence interval follows from the household count.

## Five ways to manage the same two shops

Each row below is cycle 3 in A. Each store opened with two rations and twelve credits. The warehouse had 28 rations. Managers chose from 4, 6 and 8 credits per ration. Households had one meal opportunity per day and could decline to buy. All policies used live local AI for feasible household choices.

| Policy | Meals out of 32 | Days with stock somewhere | Empty shop openings out of 16 | Mean price paid | Gross margin | North / South units | Outlet HHI |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Fresh | 20 | 5 | 6 | 4.80 | 36 | 10 / 10 | 5,000 |
| Memory | 26 | 8 | 0 | 6.46 | 90 | 14 / 12 | 5,030 |
| Fill 2 | 25 | 8 | 0 | 6.80 | 95 | 15 / 10 | 5,200 |
| Fill 3 | 26 | 8 | 0 | 6.23 | 84 | 12 / 14 | 5,030 |
| Shared | 26 | 8 | 0 | 6.31 | 86 | 15 / 11 | 5,118 |

Fresh and Memory use AI to set prices, forecast demand and order stock. Fill 2 and Fill 3 use independent AI prices but order the difference between their target and remaining shelf stock, subject to cash and delivery capacity. Shared uses the Fill 2 rule and a common price set by one AI manager. Gross margin deducts three credits per unit sold, including opening stock. It excludes wages, rent, holding costs and spoilage. Empty openings are counted after deliveries, before shopping.

**What changed on day 2?** Both Fresh shops sold out and ordered nothing. On day 3 nobody could buy food. With Memory, both shops ordered two and four households ate on day 3. Across the full cycle Memory requested 28 units, received 24 and sold 26 including opening stock. Fresh requested and received 16 and sold 20. More stock came with higher spending. Total retail revenue rose from 96 to 168.

| Household | Opening cash | Fresh meals → Memory meals | Fresh spending → Memory spending |
| --- | ---: | ---: | ---: |
| 1 | 32 | 5 → 5 | 24 → 32 |
| 2 | 40 | 5 → 6 | 24 → 38 |
| 3 | 48 | 5 → 7 | 24 → 46 |
| 4 | 56 | 5 → 8 | 24 → 52 |

With Fresh, Home 1 missed meals on days 3, 5 and 7 because shelves were empty. With Memory it had only four credits after day 4. No offer it could afford remained on days 5–7. It spent the last four credits on day 8. In all five settings, Home 1 had the same number of cycle 3 meals under Fresh and Memory. The other homes got all the additional meals. Budgets and queue position are potential explanations. This design cannot estimate a general income effect.

### Did competition help?

Compare Fill 2 with Shared to hold the ordering rule fixed. In A, separate pricing served one fewer meal at a higher average price. In B it served three more meals at 6.80 versus 8.00. In C it served one more at 6.72 versus 7.08. Both queue and label variants matched A on the direction of the meal difference. All these markets had stock somewhere every day. Better aggregate availability does not guarantee that households can afford what is left.

The Herfindahl–Hirschman index (HHI) here measures sales concentration by **physical outlet**. The comparison also changes the pricing objective, the information available to the price setter and whether the two quotes can differ. In A, separate pricing concentrated sales slightly more than a shared price, while in C it concentrated them less. The shops cannot merge, enter or exit. This pilot cannot establish whether market power increased.

### Did the result transfer?

During cycle 4 in A, the five policies served 18, 24, 23, 23 and 24 meals respectively. Memory beat Fresh by 3–10 meals across the five settings. It did not always beat Fill 3. The cap changes along with experience in cycle 4. Compare policies within a cycle. A drop from cycle 3 to cycle 4 is not a pure estimate of a memory effect.

## Reproduce the evidence

From the repository root, use Python 3 with no game or model.

```sh
python3 -B research/verify_learning.py --test
python3 -B research/learning_results.py
```

The [checker](../../research/verify_learning.py) reconstructs offers, relabeling, timing of order receipt, stock allocation, cross-cycle separation and balances from [choices](../../research/learning-choices.csv). It compared all 960 [daily records](../../research/learning-days.csv) and rejected 64 deliberately corrupted inputs. The [summary](../../research/learning_results.py) reports each market's outcomes and paired comparisons. These replays cannot verify the exact input strings at the endpoint. Separate [C# checks](../../mod/CivicObserver/LearningChecks.cs) compare actual manager prompts with independently totaled prior records and check the choice payloads.

- Runs 1 through 6 follow the order of the first table. Policies are `reset`, `memory`, `par2`, `par3` and `joint`. Use the [earlier field guide](2026-12-30-firms-results.md#reproduce-and-audit) for daily quantities. A zero forecast denotes a skipped question. Fixed targets never ask for a forecast. In the labels run the choice log uses displayed names, while the daily accounts retain the physical stores.
- A call number is unique inside a run. An identical choice situation for the same actor, stage and prompt can reuse its answer within one cycle. Count each call once. Caches clear across cycles. The same names across rows refer to experimental roles. The panel numbers households from 1, while the exports start at 0.
- The [first attempt](2026-12-30-learning-amendment.md) stopped on a request failure. A synthetic test exposed a 512-token endpoint limit. We changed the format, preserved every field and restarted with the [amended implementation](https://github.com/ericksoa/political-economy/tree/96fc0ebcbd77551e07c7d0ac7dc8c5a60db35bf4/mod/CivicObserver). Completed-run metrics exclude the interruption, diagnostics and model startup.
- The standalone series took 129.863 seconds on a local RTX 5090. The 120 markets used 5,336 fresh calls and 1,936 reuses, with 1,502,510 reported input tokens, at most 441 per request, and no generated tokens. Median and p95 latency were 23 and 31 ms. No invalid or expired replies occurred in the completed series.
- A separate [in-game A series](../../mod/CivicObserver/README.md#learning-and-competition) matched all 20 meal counts. With Cities II paused at frame 28,506,942, it made 865 fresh calls and 353 reuses with 245,112 input tokens. No invalid replies. Median and p95 were 44 and 52 ms for the latest 512 calls. Browsing added no requests. The panel returned to the same resident, balance and frame. The game supplied the interface, not the fictional purchases.
- Windows 11, Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4 digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. Installed mod SHA-256 `3530218D484D89670B93273A70BA1304E4AA93EB595A6349717159CC2C4D5FDF`. Standalone runner SHA-256 `CD5D78F6AFE3494CE895FA19424F691576ED7D12C8D2A67CCBC947D01D6D3892`. All 116 checked source and build files matched. The Windows suite passed 4,093 checks plus the existing regression rehearsals. We discarded the game load, verified all six original save files, restored five-minute autosave with two slots and confirmed local inference shut down. Recordings remain private.

**Next question.** Can a policy improve meal access for the smallest budget without reducing the total meals served? Keep wholesale limits fixed. Compare an equal-cost targeted food credit and a price subsidy with an untreated baseline. Separately test accurate records against an equally long irrelevant record to distinguish information from prompt length.
