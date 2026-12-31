# Did showing the opening bill make buyers respond to price?

**31 December 2026 UTC · Opening refill pilot v1.** Showing the maximum bill did not restore price sensitivity. The model accepted all 90 base offers under both versions of the automatic refill message. When allowed to choose the quantity, shops requested the full affordable refill on **44 of 44 eligible occasions** in the five distinct settings.

**Cash never constrained the order.** The smallest pre-bid balance in the matched cases was 65 credits, the smallest live balance after payroll was 39, and the largest possible opening bill was 14. These results leave the question of how a cash-constrained buyer would respond open.

[Study design](2026-12-31-refill.md) · [Opening orders and payments](../../research/refill-openings.csv) · [Wording tests](../../research/refill-probes.csv) · [Reproduce the study](#how-to-verify-it) · [In-game instructions](../../mod/CivicObserver/README.md#opening-refills)

## One order, three different numbers

In the main Costed comparison, South began term 4 with 79 credits and an empty shelf. The warehouse asked seven per unit. If South accepted and both units arrived, its opening bill could be **14**. If the warehouse matched a counteroffer of six, the ceiling would be **12**. Neither figure was a debit.

South accepted seven. It had no paid retail worker, leaving the owner able to receive just one unit that day. South requested two and got one. It paid **seven**. The warehouse still had stock. The same path with buyer control, Budget, also requested two and paid seven for one. See run 1, term 4, South in the [opening ledger](../../research/refill-openings.csv), [staffing records](../../research/refill-firms.csv) and [day-one receipts](../../research/refill-days.csv).

At any possible unit price, the pre-bid ceiling is that price times the smaller of the gap below two units and the whole units affordable from cash before hiring. A lower rate can even raise this total. In a [scripted check](../../mod/CivicObserver/RefillChecks.cs), an empty shop with 12 credits can order one at seven or two at six. The maximum rises from seven to twelve. The live markets did not reach that boundary.

## Test 1 · Same books, different messages

We replayed the histories of two shops at 15 new Prose openings, holding each buyer's cash, stock and prior sales fixed. We tested asks of three, five and seven per history. The model could accept, counter one credit lower or refuse. Every probe ran after markets closed. The hypothetical asks could not change a household's purchases.

| Message | Base accept / counter / refuse | Changed at 3 vs 7, of 30 | Rotate menu, of 90 | Rename options, of 90 | Paraphrase, of 90 | Swap shop name, of 90 | Exact repeat, of 90 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Prose | 59 / 31 / 0 | 14 | 27 | 29 | 29 | 16 | 0 |
| Fields | 90 / 0 / 0 | 0 | 0 | 0 | 87 | 0 | 0 |
| Request | 90 / 0 / 0 | 0 | 0 | 0 | 48 | 0 | 0 |
| Costed | 90 / 0 / 0 | 0 | 0 | 0 | 20 | 0 | 0 |
| Choose | 90 / 0 / 0 | 0 | 0 | 0 | 41 | 0 | 0 |
| Budget | 90 / 0 / 0 | 0 | 0 | 0 | 11 | 0 | 0 |

The [primary comparison](2026-12-31-refill.md#primary-question) changed only whether the buyer saw the two ceilings and a reminder of zero payment without a deal. **Costed minus Request was zero**, with no price response gained or lost. The difference was zero within every setting and when weighting each of the 27 distinct histories once. Seven histories already had two or more rations on the shelf. The result held for those seven and for the 23 with a positive opening exposure.

Prose changed 14 responses from accepting to countering. The same comparison gave 12 changes across 27 distinct histories. The simple margin rule changed all 30, with 17 refusals and 13 counters at seven. It is a diagnostic reference built to use prices, not a measure of buyer accuracy. Fewer paraphrase changes under Costed did not meet the requirement to restore an economic response. No base field-style buyer ever refused or countered, so preservation of a rare base action could not be established. In the paraphrase, Request refused six offers and Costed refused none.

## Test 2 · Which clause changed a bid?

The two [earlier field descriptions](2026-12-31-quality-results.md) differed in ten places. Starting from the original Fields text we replaced one clause at a time. Starting from the complete paraphrase we also restored just that clause. The same prices, facts and action descriptions were used on both sides. The full paraphrase changed 87 of 90 bids and produced four price responses.

| Clause | Bids changed by swapping into Fields / 90 | Bids changed by restoring in paraphrase / 90 | Price responses after restoration / 30 |
| --- | ---: | ---: | ---: |
| Shop role | 0 | 3 | 1 |
| Goal | 1 | 55 | 15 |
| Sales history | 0 | 8 | 2 |
| Demand | 0 | 17 | 14 |
| Supplier and quote | 0 | 18 | 7 |
| Timing | 0 | 5 | 3 |
| Refill obligation | 0 | 4 | 0 |
| Payment | 0 | 3 | 1 |
| Later orders | 0 | 6 | 2 |
| Supply limits | 0 | 3 | 1 |

Replacing “profit without running out of cash” with “profit and liquidity” changed just one bid in Fields. Going the other way inside the full paraphrase changed 55. In that second context, restoring the goal created 14 new responses to price and removed three, moving the count from four to 15. Restoring the refill clause alone removed all four price responses in the paraphrase. The effect of a sentence depended on its neighbors. These are overlapping changes and cannot be added to explain the complete reversal.

The goal is a candidate for a new held-out test. It was selected after comparing ten clauses on this bank, and is not a validated fix.

## Test 3 · Did shops order less when given control?

All six paths use the same seller description and the same wholesale rules. Prose and Fields reproduce the previous buyer formats. Request describes an automatic request after wages with delivery uncertain. Costed adds the two pre-payroll ceilings. Choose and Budget replace automatic ordering with a real quantity choice. Budget shows the ceilings at the bid stage and Choose does not. At ordering time both show the actual rate and possible payments.

| Meals after the common opening | Prose | Fields | Request | Costed | Choose | Budget |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 23 | 22 | 22 | 22 | 22 | 22 |
| B | 26 | 27 | 27 | 27 | 27 | 27 |
| C | 30 | 29 | 29 | 29 | 26 | 29 |
| Queue | 23 | 23 | 23 | 23 | 23 | 23 |
| Labels | 22 | 28 | 28 | 28 | 28 | 28 |
| Repeat A | 23 | 22 | 22 | 22 | 22 | 22 |

A, B and C use different menu orders. Queue moves the household priority order. Labels exchanges retail shopping action names. The first eight days were shared across the six policies within each run. The comparison covers the next 24 days for all four homes. Both shops started with different cash balances than in the prior study. Compare paths within this experiment.

| Opening orders across five distinct settings | Prose | Fields | Request | Costed | Choose | Budget |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Eligible shop openings / 30 | 21 | 22 | 22 | 22 | 22 | 22 |
| Affordable units | 33 | 33 | 33 | 33 | 32 | 33 |
| Units requested | 33 | 33 | 33 | 33 | 32 | 33 |
| Units delivered | 32 | 31 | 31 | 31 | 30 | 31 |
| Paid to warehouse | 203 | 217 | 217 | 217 | 210 | 217 |

The two optional paths made 22 choices each. Choose placed twelve orders for one and ten orders for two. Budget placed eleven of each. None skipped or reduced a feasible order. Including the duplicate A brings the count to 52. The remaining opportunities had no contract or no gap. A short fill was always a shop with zero paid staff, limited to one receipt on the owner's labor. The independent tests separately exercised skipped orders, cash limits, missing agreements and empty supplier inventory.

Fields, Request, Costed and Budget produced identical trades and household outcomes in all six series. Only Choose in setting C departed from the other field policies. **The difference began before the opening quantity decision.** South countered at six against seven in term 3 and the warehouse declined. South could not place an opening order. The market served seven meals that term versus 12 under Budget. In term 4 it served ten versus eight. The total was 26 versus 29.

| C, terms 2–4 | Home 1 | Home 2 | Home 3 | Home 4 |
| --- | ---: | ---: | ---: | ---: |
| Choose meals | 1 | 9 | 10 | 6 |
| Budget meals | 4 | 10 | 8 | 7 |
| Budget − Choose | +3 | +1 | −2 | +1 |

Budget delivered three more meals overall, yet Home 3 lost two. C uses the second menu rotation. In contrast, the isolated diagnostic uses the base menu and its first rotation. The two comparisons ask different questions. A live path changes both the description of the contract and the institution, and subsequent decisions respond to earlier outcomes.

## Decision

Keep the existing default. The primary difference was zero. A policy that takes every offer cannot demonstrate price sensitivity even if its answers repeat perfectly. The model never needed to choose between a full refill and another expense. The next comparison should create a real working-capital tradeoff and test the goal phrase on new records. Hold the wording fixed while varying cash, then hold the economics fixed while changing the wording. Do not train on these evaluation records.

## How to verify it

The [design](2026-12-31-refill.md), [buyer messages](https://github.com/ericksoa/political-economy/blob/f07eee9d180a5ab9149c1b42ebb096c467cafabb/mod/CivicObserver/RefillStudy.cs), [runner](../../mod/CivicObserver/Tests/Refill.cs) and independent replay were frozen before model scoring. From the repository root run the following with Python 3. The saved records require neither a game nor a model.

```sh
python3 -B research/verify_refill.py --test
python3 -B research/refill_probes.py --test
python3 -B research/refill_results.py --detail
```

- The [market replay](../../research/verify_refill.py) starts from [choices](../../research/refill-choices.csv), reconstructs [contracts](../../research/refill-contracts.csv) and validates every [opening order](../../research/refill-openings.csv). In the opening records `cash` and `stock` precede hiring. `accept_max` and `counter_max` are conditional limits even if no contract follows. `postpay` is cash after payroll. `limit` is a quantity at the agreed rate. A zero limit has no choice. Only delivered units contribute to `paid`.
- The [warehouse ledger](../../research/refill-flows.csv), [FIFO batches](../../research/refill-lots.csv), [shops](../../research/refill-firms.csv), [wage offers](../../research/refill-talks.csv), [workers](../../research/refill-workers.csv) and [ballots](../../research/refill-votes.csv) keep their [wholesale definitions](2026-12-31-wholesale-results.md#reproduce-the-comparison). In the [daily accounts](../../research/refill-days.csv) `h0` represents Home 1. An opening refill counts toward the term's deliveries. Do not add it again.
- The [diagnostic checker](../../research/refill_probes.py) rebuilds the [matched bid cases](../../research/refill-probes.csv) from each prior close. Only the history is observed. The three asks are conditional tests of the same shop. The [summary](../../research/refill_results.py) reports gains, losses, transition directions, costs and the distribution across homes. For live use see [the panel instructions](../../mod/CivicObserver/README.md#opening-refills).

The actors are one model operating four fictional homes, two stores and a supplier. The diagnostic cases share states and histories. Repeat A checks reproducibility. Differences across policies include subsequent decisions and market feedback. No choices were fitted to this bank, and no buyer behavior was validated against people.

## Execution record

- Windows 11, RTX 5090, local cloud-disabled Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4, digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 163 checked C# and command files matched. The Windows build passed 4,654 checks and the neighborhood rehearsal. Installed DLL SHA-256 `C7DCB660A68274EC16663100A31223036C309C147946AF3167A778A2622ED0ED`. Standalone exporter SHA-256 `70A1288B7127B8AB0435888222D388A73D852FE91D1DCACA2A2E0FA5B2FC5A72`.
- Six market series and the separate diagnostic took 421.910 seconds after model load. Markets used 10,400 fresh calls, 3,010 shared replies and 3,690,990 input tokens. Median and p95 latencies were 27 and 32 ms. The separate 5,040 probes used 1,649,394 input tokens, with median and p95 of 24 and 27 ms. No invalid replies, expirations or generated tokens were recorded.
- All 24 comparable live Prose bids matched the decoded action in the diagnostic at the same menu order. C has no matching second rotation in the diagnostic. Repeat A matched across the ten market records except run ID and timing. The bank excludes the repeat. Independent replay checked 1,248 days including 96 practice days, 4,608 evaluated household-day records, 288 shop openings and 288 contracts. It rejected 314 deliberately altered market cases and 44 damaged diagnostic sets.
- After the standalone series, the model service was absent at the first preflight check in Cities II. The reason was not established. The city had not been loaded and no in-game study question had been asked. We closed the game from the main menu, restarted the same launcher, verified the model and kept the completed standalone records unchanged.
- The fresh [paused lab check](../../mod/CivicObserver/README.md#opening-refills) reproduced A with 1,751 calls, 505 shared replies, 622,300 input tokens, zero generated tokens and no invalid answers. Median and p95 call times were 52 and 53 ms over the last 512 replies, excluding scheduling. The 24 term and path views matched the standalone ceilings, orders, deliveries, payments and household outcomes displayed. Browsing added no calls. The game remained paused at frame 28,506,944. After closing the panel, the pinned household still held 2,684 in native game cash. We discarded the lab session, restored five-minute autosaves and two slots, verified all six original save files and confirmed that the game and model service closed. Captures and saves remain private.
