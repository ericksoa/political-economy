# Two fewer meals during the delivery cut

**30 December 2026 UTC · Eight-day adaptive firms pilot.** In all four paired runs, the four households bought **four meals in the baseline and two under the delivery cut** across days 4 and 5. The average price paid rose from four credits to six or eight. This meets the [prespecified short-run prediction](https://github.com/ericksoa/political-economy/blob/37cf5d300e02e9a78eddf670d90083bf97b10a08/docs/studies/2026-12-30-firms.md). Outcomes after capacity returned differed with the order of the choices shown to the model.

Local Nemotron 3.5 Decision 8B chose retail prices, demand forecasts, wholesale orders and household purchases. The model saw current information and the same rules in both paths. A delivery limit, household budgets, stock conservation and priority rules constrained what it could do. This is a synthetic economy inside Civic Observer. The game stayed paused. No native orders or household inputs were used.

## The paired results

Each cell shows **baseline → shock**. The temporary cap fell from four deliveries to one per day across both stores. It applied only on days 4 and 5. The warehouse charged three per delivered unit throughout. Each market had eight meal opportunities during the cut and 32 over the full horizon.

| Presentation | Days 4–5 arrivals / requests | Meals on days 4–5 | Mean price posted | Mean price paid | Meals over all eight days |
| --- | --- | --- | --- | --- | --- |
| A | 4/4 → 2/8 | 4 → 2 | 5 → 6 | 4 → 8 | 20 → 18 |
| B | 4/4 → 2/6 | 4 → 2 | 5 → 6 | 4 → 6 | 18 → 18 |
| C | 4/4 → 2/6 | 4 → 2 | 4 → 6 | 4 → 6 | 16 → 14 |
| Repeat A | 4/4 → 2/8 | 4 → 2 | 5 → 6 | 4 → 8 | 20 → 18 |

The quote averages both shops on both days, even when a shop is empty. The paid price divides total retail spending by units actually bought. Days without sales contribute no units and cannot establish a transaction price. A local price increase during a two-day intervention does not establish economy-wide inflation.

## How one market changed

The separate in-game run reproduced A's daily sales and paid prices, closing balances and meal counts. The first three days were identical between its two paths.

- **Before the cut**, both shops sold out on day 2 and chose to order nothing, despite each having 30 credits. On day 3 all four homes found empty shelves while the warehouse still held 24 rations. Both shops ordered two for day 4. This shortage already existed in the baseline.
- **Day 4** delivered four rations in the baseline. Both shops quoted four. All homes first picked North. Two switched to South, so all four ate. Under the cut, North received the only unit and quoted eight. South quoted four with nothing available. Home 4 was first in the rotating queue and paid eight. Three others found both shops empty. Each shop ordered two more in this path. Neither reordered in the baseline.
- **Day 5** gave the first shipment to South. Only home 1 bought a ration, at eight. No baseline sales occurred because neither shop had ordered. Counting both days matters. Day 4 alone would overstate the loss and day 5 alone would reverse it.
- **After the cut**, both A paths served eight meals across the final three days. B served six in the baseline and eight after the cut, erasing the difference in the cumulative count. C served six on each path. The model never backfills a missed meal.

### Follow one household

Home 2 began with 40 credits and held 28 at the start of day 4. In A's baseline it lost North's last unit, switched to South and paid four. Under the cut there was no affordable stock left at either store because both were empty. Home 2 spent nothing that day. At the end it had **28 credits and four meals** under the cut compared with **24 credits and five meals** in the baseline. Retained cash alone gives a misleading picture of well-being.

| Eight-day meals | Home 1 · 32 credits | Home 2 · 40 | Home 3 · 48 | Home 4 · 56 |
| --- | --- | --- | --- | --- |
| A | 5 → 5 | 5 → 4 | 5 → 4 | 5 → 5 |
| B | 4 → 4 | 4 → 4 | 5 → 5 | 5 → 5 |
| C | 4 → 3 | 3 → 2 | 4 → 4 | 5 → 5 |

Home order, starting budget and queue position were not randomized independently. The data show unequal access in these examples. They cannot isolate a wealth effect.

### Did firms learn to compete?

**The mechanism works. A reliable competitive response remains unproven.** Shops changed quotes and orders over time and had access to their rival's previous price. In [16 isolated price tests](../../research/firm-probes.csv), however, all selected six. Moving only the rival's previous quote from four to eight never changed the chosen price. Neither did changing first requests from two to four with sales fixed at two. Scores varied, but the action stayed the same.

The shops always forecast one or fewer first requests. Across A, B and C, excluding the repeated A, this matched the realized category in 50 of 84 shop-days. Using the prior day's category matched 26 of 84. Total absolute category errors were 68 and 116 respectively. A constant low forecast can score well when stockouts suppress requests and all first picks converge on one shop. There was no demonstrated forecasting skill beyond that constant rule.

Option order mattered. Day 1 prices and inventory were identical across menus. All four households picked North first in A, South in B and North in C. With identical day 1 trading results in A and C, both shops ordered two in A and zero in C. An identical repeat of A recovered the same daily outcomes. The later paths have different histories, so their subsequent differences cannot isolate prompt position. There was no human calibration.

### Eight-day accounts

| Menu | Wholesale units received / requested | Alternate-store purchases | Retail revenue | Gross margin | Mean price paid |
| --- | --- | --- | --- | --- | --- |
| A | 16/16 → 14/20 | 10 → 8 | 96 → 96 | 36 → 42 | 4.80 → 5.33 |
| B | 14/14 → 14/18 | 2 → 6 | 88 → 92 | 34 → 38 | 4.89 → 5.11 |
| C | 12/12 → 10/14 | 2 → 2 | 100 → 84 | 52 → 42 | 6.25 → 6.00 |

All quotes were chosen from four, six or eight. Margin deducts three per unit sold, including initial stock, and omits operating expenses. No fresh household choice selected Wait. The extra missed meals in A on days 4 and 5 were due to depleted stock. The shops earned the same 96 credits over eight days on both paths while serving two fewer meals. At close their combined tills held 72 versus 78, the warehouse held 48 versus 42 credits, and households held 80 in both cases. The 32 opening units reconcile to 20 consumed and 12 at the warehouse, or 18 consumed and 14 at the warehouse. The stores had none left.

## Reproduce and audit

Use the [frozen implementation](https://github.com/ericksoa/political-economy/tree/37cf5d300e02e9a78eddf670d90083bf97b10a08/mod/CivicObserver) or inspect the exported [choices](../../research/firm-choices.csv), [daily records](../../research/firm-days.csv) and [diagnostic choices](../../research/firm-probes.csv). Run these from the repository root with Python 3.

```sh
python3 -B research/verify_firms.py --test
python3 -B research/firm_results.py
```

The [independent checker](../../research/verify_firms.py) reconstructs menus, call reuse, shipments, sales, retries and closing balances. It verified 64 market days, 256 household-day outcomes and all 16 diagnostics. It rejected 64 intentionally corrupted records. The [summary](../../research/firm_results.py) reports each period, forecast comparisons and inference costs. These scripts cannot validate human behavior or recover hidden game activity.

- Batches 1–4 denote A, B, C, repeat A. B and C rotate option order by one and two places. Rows sharing a batch and call number refer to one inference. Actor and household indices start at zero in the exports. The panel labels households 1–4. A shop's order and forecast refer to tomorrow. Day 8 has zeros in these fields because no decision was due.
- Shop columns use `n_` and `s_`. Open is stock before arrivals. Wanted counts first requests. In is delivered quantity. Warehouse and wholesale are remaining upstream stock and cash respectively. Each home field contains first choice, retry, seller, cost, meal and closing cash in that order. A dash means no retry. Empty and budget are constraints, distinct from a decision to wait.
- Standalone runs used 480 fresh calls for 604 decisions and 124 identical-state reuses. Median and p95 call times were 23 and 24 ms. Reported input was 125,059 tokens plus 4,656 for the 16 fresh probes. Total runner time was 11.903 seconds with the model warm. No failed or late replies. Zero generated tokens were reported for scoring.
- The separate [in-game replay](../../mod/CivicObserver/README.md#adaptive-firms) showed 120 fresh calls, 30 matched replies, zero invalid calls, 31,735 input tokens and median / p95 of 44 / 46 ms. Browsing results added no calls. Frame 28,506,942 stayed fixed. No conclusion about performance during normal play follows.
- Windows 11, local RTX 5090, pinned Ollama 0.40.26 and Decision 8B NVFP4 digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. The local endpoint reported 8,179,154,943 bytes on the GPU. Installed mod SHA-256 `53DA1F9A130F0B9483EB28638C48FD7806194CD1A8196E33A0B4CB790FC20431`. Runner SHA-256 `5548A4E96EE43D1BEFD7D8BD51E7AE85F172C040A975B31695407AFA60A7A359`. All 111 checked source and command files matched. Windows passed 4,070 checks and the earlier regression rehearsals. We discarded the load, restored five-minute autosave with two slots, checked all six original files and verified the local model service shut down. Captures remain private.

**Next test.** Compare autonomous ordering with a stock-replacement rule under the same delivery limits. Vary retailer names, order labels and household priority independently. Measure whether stockouts persist with normal shipping and when only the model's presentation changes. Keep these model receipts separate from native spending in [#9](https://github.com/ericksoa/political-economy/issues/9) and [#11](https://github.com/ericksoa/political-economy/issues/11).
