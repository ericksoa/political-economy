# Changing two descriptions reversed the bargaining result

**31 December 2026 UTC · Wholesale pilot.** With the corrected instructions, four households bought **38 meals in 24 days** when shops could bargain, compared with **26 at a fixed wholesale price**. With the original instructions they bought just **two** under bargaining. Both versions repeated exactly in the main setting. This experiment demonstrates sensitivity to the description of the market. It does not establish that bargaining generally improves food access.

[Design](2026-12-31-wholesale.md) · [Dated amendment](2026-12-31-wholesale-amendment.md) · [Buyer and seller decisions](../../research/wholesale-choices.csv) · [Contracts](../../research/wholesale-contracts.csv) · [Reproduce the comparison](#reproduce-the-comparison)

## Where the two runs diverged

The initial buyer prompt said there was no minimum order. In fact, after payroll the shops automatically request enough stock to reach two units on the shelf, up to what they can afford. The seller prompt also described a bill of 32 credits in a way that could be read as 32 inputs. The order buys eight inputs in either price setting.

A review identified these issues while the first series was running. We [recorded both corrections](https://github.com/ericksoa/political-economy/commit/bfa72c1393821d5f6fdb778be3ba039d5bb513e2) before examining the economic outcomes. We kept the first series, ran all six settings and the separate probes again, and used the amended version for the main comparison. **The two edits moved together.** The data do not separate their effects.

In A, all paths started term 2 with two rations left on shop shelves. In both versions of Talk the warehouse asked seven and North countered at six. South made the first different decision.

| Term 2, Talk in A | Original pilot | Amended run |
| --- | --- | --- |
| South's reply | Offered six | Accepted seven |
| Warehouse response | Declined both counters | Matched North at six |
| Dock jobs | None | Two, filled by Homes 4 and 1 |
| North | No contract | Requested ten, received eight, paid 48 |
| South | No contract | Requested eight, received six, paid 42 |
| Household meals | 2 | 13 |

In the pilot, North later accepted seven and requested 16 units in term 3. The manager posted no shifts. No shipments or payments followed. The two rations already on the shelves were the only meals consumed after the common opening. In the amended run, the warehouse produced 48 units in three terms and delivered 38. Four deliveries came from opening refill requests and cost 25. Later discretionary orders accounted for 34 deliveries and 212 credits. See the [first contracts](../../research/wholesale-pilot/wholesale-contracts.csv) alongside the [amended contracts](../../research/wholesale-contracts.csv).

## Did bargaining improve food access?

The table excludes the common first term. Each path follows the same four homes for three more eight-day terms, with at most 96 meals. Fixed, Quote and Talk have an eight-credit input bill per batch. Cost, List and Deal raise it to 32. Fixed and Cost set the wholesale rate at three. Quote and List let the warehouse quote three, five or seven, and the buyer accept or refuse. Talk and Deal also permit one counteroffer exactly one credit below the quote.

| Setting | Fixed | Quote | Talk | Talk − Fixed | Talk − Quote | Cost | List | Deal | Deal − Cost | Original Talk |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 26 | 30 | 38 | +12 | +8 | 10 | 25 | 26 | +16 | 2 |
| B | 27 | 35 | 34 | +7 | −1 | 11 | 27 | 11 | 0 | 11 |
| C | 26 | 26 | 18 | −8 | −8 | 10 | 26 | 18 | +8 | 10 |
| Queue | 25 | 30 | 30 | +5 | 0 | 9 | 24 | 17 | +8 | 18 |
| Labels | 26 | 35 | 36 | +10 | +1 | 10 | 26 | 10 | 0 | 2 |
| Repeat A | 26 | 30 | 38 | +12 | +8 | 10 | 25 | 26 | +16 | 2 |

The amended primary prediction held in A and four of five distinct settings. It **missed the predeclared consistency criterion**. The original Talk result fell below Fixed in all five settings. Comparing Talk with Quote narrows the change to the availability of counteroffers, which also changes the seller's prompt. Meals increased twice, fell twice and tied once. Under high input costs Deal served fewer meals than List in four settings and one more in A.

B and C rotate decision menus. Queue shifts the household queue by two places. Labels exchanges the visible shop names for retail purchases. Repeat A reproduced choices and accounts in each version after excluding run number and timing. Both fixed-price paths reproduced the [earlier Plan and Dear records](2026-12-31-margins-results.md), allowing for different call numbers and elapsed times. These are dependent checks with one model, not independent cities.

## What did each side actually pay?

| A, terms 2–4 | Fixed | Quote | Talk | Cost | List | Deal |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Requested units | 94 | 33 | 42 | 94 | 63 | 51 |
| Opening refill deliveries | 10 | 5 | 4 | 2 | 8 | 5 |
| Later deliveries | 14 | 26 | 34 | 6 | 16 | 19 |
| Wholesale payments | 72 | 217 | 237 | 24 | 168 | 155 |
| Mean wholesale price paid | 3.00 | 7.00 | 6.24 | 3.00 | 7.00 | 6.46 |
| Mean posted retail price | 7.54 | 7.67 | 7.33 | 7.67 | 7.88 | 7.83 |
| Mean retail price paid | 6.62 | 7.47 | 7.16 | 6.80 | 7.44 | 7.54 |
| Meals purchased | 26 | 30 | 38 | 10 | 25 | 26 |
| Private spending | 172 | 224 | 272 | 68 | 186 | 196 |
| Shop-days empty at close, out of 48 | 41 | 13 | 18 | 45 | 27 | 39 |
| Days with no sales, out of 24 | 14 | 10 | 9 | 20 | 13 | 10 |
| Dock operating result | −24 | 108 | 99 | −32 | 0 | −13 |
| Closing dock cash | 60 | 189 | 153 | 52 | 84 | 71 |
| Unsold units at dock | 0 | 1 | 10 | 0 | 0 | 0 |
| Paid household-terms, out of 12 | 9 | 9 | 12 | 7 | 8 | 8 |
| Wages paid | 200 | 192 | 248 | 176 | 176 | 176 |
| Debt still due | 0 | 27 | 27 | 0 | 0 | 18 |

The warehouse's wholesale price is receipts per delivered unit. Retail price paid is shop revenue per meal sold. The posted average counts each shop-day equally, including days without sales. In Talk the posted average was lower than Fixed even though the average price paid was higher. These differences can reflect which homes bought, which shops had stock and the price choices. One food market cannot measure general inflation.

In A, Cost sold eight units at three, closed the second term with 52 credits and no inventory, and needed 56 for another batch. The remaining 64 requests in its fixed-rate control in terms 3 and 4 went unfilled. A transaction price for those terms is undefined. List sold all 24 units at seven and exactly covered costs. Deal stayed open while losing 13. It charged different rates and declined South's counter in the final two terms. Negotiation can change who receives stock as well as who earns the margin.

### Quotes are different from purchases

Across all six amended series, including the repeat, the warehouse made 72 variable quotes. It asked seven 68 times and five four times. The shops accepted 98 of 144 offers directly and countered 46. They never chose outright refusal. The warehouse matched 29 counters and declined 17. Of 127 agreements, four got no order and six got orders but no delivery. Refusals and insufficient funding were also exercised in separate [scripted checks](../../mod/CivicObserver/WholesaleChecks.cs).

**Example.** In Quote, South accepted seven at the start of term 3 in A and ordered nothing. It paid zero. In Deal, South offered six instead. The warehouse declined, so South had no supply contract. In that case the same zero payment reflects a different decision.

In Talk, the volume-weighted wholesale prices in terms 2, 3 and 4 were 6.43, 6.00 and 6.33. The corresponding prices paid per retail meal were 7.23, 7.20 and 7.00. The [detailed report](../../research/wholesale_results.py) prints each term's price series, including periods with no transaction.

### Which homes could eat?

| A, terms 2–4 | Home 1 | Home 2 | Home 3 | Home 4 |
| --- | ---: | ---: | ---: | ---: |
| Fixed wages | 0 | 72 | 80 | 48 |
| Talk wages | 48 | 72 | 80 | 48 |
| Fixed meals | 0 | 8 | 10 | 8 |
| Talk meals | 7 | 11 | 13 | 7 |
| Fixed spending | 0 | 52 | 66 | 54 |
| Talk spending | 52 | 76 | 90 | 54 |
| Talk debt at close | 9 | 9 | 9 | 0 |

Homes 1 and 4 both lost their retail renewals. Under Fixed, only Home 4 got a warehouse job. Under Talk, both worked all three later terms at the dock. Home 1 bought seven meals and ended with five credits and nine due. Home 4 earned and spent the same amount as in Fixed but bought one fewer meal. The 12 extra meals across homes came with six loan draws, 27 in repayments and 27 still owed. No default occurred in either of these A paths. All 114 distinct term elections chose no tax, counting one common opening per series. No subsidy was paid.

## Can we trust the bids?

The separate diagnostic asks exactly the same retail buyer questions across matched states. The table reports changes in decoded actions. Price tests compare three and seven on the original menu. Presentation and repeat tests include all three prices. The probe does not reproduce the seller's response or the rest of the market.

| Amended buyer menu | Price 3 vs 7 | Rotate choices | Rename choices | Identical repeat |
| --- | ---: | ---: | ---: | ---: |
| Accept or reject | 0/8 | 0/24 | 0/24 | 0/24 |
| Counteroffer allowed | 8/8 | 3/24 | 12/24 | 0/24 |

When the only choices were accept or reject, every base buyer accepted. With counters available, all eight accepted at three and all countered at seven. Renaming the options changed 12 counteroffers to acceptances, even though the financial terms stayed identical. In the original pilot, the corresponding rotation and renaming counts were four and twelve. Only one of the 48 original-menu buyer decisions changed between prompt versions, while matches by the seller in the full market rose from four of 54 counters to 29 of 46. Later actor states also changed. This comparison cannot isolate seller sensitivity.

The price and label fractions have different denominators. They describe one set of fictional choices. Exact repeatability neither validates human bargaining behavior nor proves that prices caused changes in earnings, meals or firm survival.

## Reproduce the comparison

The [original study](2026-12-31-wholesale.md) specified the comparison, order controls and stopping rules. The [dated amendment](2026-12-31-wholesale-amendment.md) corrected two prompt descriptions. These scripts use only Python 3 and the fictional records in this repository.

```sh
python3 -B research/verify_wholesale.py --test
python3 -B research/wholesale_results.py --detail
python3 -B research/wholesale_probes.py --test
```

Append `--pilot` to each command for the [initial series](../../research/wholesale-pilot). To rerun the live market or export a fresh comparison, see the [mod instructions](../../mod/CivicObserver/README.md#wholesale-prices-and-bargaining).

- The [market replay](../../research/verify_wholesale.py) reconstructs the timing, offers, eligible orders, per-unit deliveries, costs and household outcomes. The [summary](../../research/wholesale_results.py) validates the historical controls and Repeat A. The [probe audit](../../research/wholesale_probes.py) verifies the separate [buyer diagnostic](../../research/wholesale-probes.csv), including the mapping back from renamed options.
- Join by run, term and path. Term 0 contains practice. Count each call once per run. The common opening is shared across paths. Use [choices](../../research/wholesale-choices.csv) for the available menus and [contracts](../../research/wholesale-contracts.csv) for each shop's quote, bid, warehouse response and effective rate. A zero rate means no agreement. A fixed-rate row can persist after failure without any delivery.
- [Warehouse flows](../../research/wholesale-flows.csv) separate receipts from donated and locally produced rations at their actual selling prices. [Batch records](../../research/wholesale-lots.csv) track original production cost in half credits. `margin2`, `stock2`, `cogs2` and `unit_cost2` must be divided by two. Supplier cash includes purchased materials and the operating fee. No press or dividend enters these paths.
- [Daily receipts](../../research/wholesale-days.csv) record units and prices at the two shops and purchases by all four homes. Opening refill deliveries occur on day one. Later shipments are against discretionary orders. Home 1 corresponds to index zero. [Workers](../../research/wholesale-workers.csv), [retail firms](../../research/wholesale-firms.csv), [wage negotiations](../../research/wholesale-talks.csv) and [votes](../../research/wholesale-votes.csv) retain the original cohort. A household can miss meals even when it has enough cash to pay.

## Execution record

- Windows 11, RTX 5090, cloud-disabled Ollama 0.40.26, Nemotron 3.5 Decision 8B NVFP4 digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 148 checked C# and command files matched between machines. A pre-study label test used the wrong question key and the build script missed a negative crash status. Both were corrected before scoring. Zero, positive and negative exit codes were tested. The amended build passed 4,473 checks and the neighborhood rehearsal.
- [Pilot source](https://github.com/ericksoa/political-economy/tree/c0784c0979a9d6ead8f17f0d314372e4c0eb0918/mod/CivicObserver). DLL SHA-256 `C38E5ECAC325E539135D0AA19E4EDE6DA82E5AE797342A7B5EAFC16ACF91573C`, exporter `D96CC9D3F2634F4E599ACB0488DB07C8B82C0FD7E917CBBE13F218774BA0AE94`. The market made 8,707 calls, reused 3,060 replies and reported 3,104,960 input tokens. Median and p95 times were 27 and 32 ms. An additional 192 probes used 51,240 input tokens. Total elapsed time was 249.540 seconds.
- [Amended source](https://github.com/ericksoa/political-economy/tree/bfa72c1393821d5f6fdb778be3ba039d5bb513e2/mod/CivicObserver). DLL SHA-256 `7CADEBFD12D7B5959E1F300D529A17AABE1FBF6C1D3D2C301A80F6C8E91401C0`, exporter `510A2FE38C5D3A9714A52C02E952FD62B9F6B5AE0524A23E42569926B81B7901`. The market made 9,470 calls, reused 3,060 replies and reported 3,367,633 input tokens. Median and p95 times were 28 and 39 ms. Another 192 probes used 57,576 input tokens. Total elapsed time was 283.539 seconds, partly overlapping game startup. Neither build generated output tokens or logged a failed selection. The difference in runtimes is not an isolated prompt benchmark.
- Each replay verified 1,248 days including 96 practice days, 4,608 evaluated household-day receipts, 576 recorded ballots, 144 warehouse records and 288 contract rows. The pilot had 125 lot rows and the amended run had 166. Each version rejected 318 damaged market cases and 32 damaged diagnostic sets.
- The [in-game panel](../../mod/CivicObserver/README.md#wholesale-prices-and-bargaining) reproduced the amended A comparison with 1,652 fresh calls, 510 reused replies, zero invalid decisions, 586,243 input tokens and no generated tokens. The last 512 calls took 50 ms at the median and 53 ms at p95, excluding queue time. Requests did not increase while browsing the completed markets. The displayed contracts, delivery payments, wages, meals and balances in all 24 term/path views agreed with the standalone records. This checks the visible outcomes. The panel does not export its individual hidden scores.
- The city remained paused at frame 28,506,940. The pinned resident’s household retained its 2,684 in native game cash. The new market uses separate fictional accounts. No native producer, wage, price or law was changed. We exited without saving, restored five-minute autosaves with two slots and verified all six original save files against backups. The game and model service stopped. Recordings and saves remain private.
