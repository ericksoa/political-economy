# When the destination disappears after checkout

**30 December 2026 UTC · Exploratory live test.** Todd’s household lost 1,257 units of game cash. A local business gained 1,257. About 29 game minutes later the mod removed all 45 destination options from one pending route search for Todd. Cities II reported a failed path nine simulation frames later. Eight frames after that, the travel purpose changed to going home. No matching visit or equal reverse cash movement appeared in the three game hours after checkout.

The strongest observation is the sequence of the route change, the game’s own failure signal and the separate account readings. The game had already increased the household resource balance by 1,257. We cannot conclude that Todd lost the goods, that going home was a formal cancellation or that the game never issues refunds.

## What changed

The [earlier read-only study](2026-12-30-trip-results.md) found no path failures. This time the observer selected the first eligible local debit accompanied by an equal credit, a stable seller and reciprocal lease, and a matching queued shopping trip. The experiment was confined to the disposable lab save. The shopper's first eligible pending destination search could be restricted once. The city’s road network, business, payment instructions and stock were left alone. A subsequent search could proceed normally.

The [route check](../../mod/CivicObserver/AccessRoute.cs) ran on the main thread after path setup. It selected a unique unscheduled action for the linked traveler, completed its setup dependency and checked that no path or result was present. In the revised build the logical destination of every option had to match the company or its verified site. In treatment, clearing the destination count in a copied list header and reading the query back showed **45 → 0** endpoints, **1 → 1** origin, still pending. These are routing options, not 45 separate shops or physical doors. The mod did not set a failure flag, remove money, change inventory or decide whether to retry.

## The restricted trip, frame by frame

| Simulation frame | Change | Frames from checkout |
| ---: | --- | ---: |
| 28,513,222 | A request for 93 convenience food units entered the trip queue. Cash changed by 1,257 in opposite directions. | 0 |
| 28,513,225 | Request first absent | +3 |
| 28,513,273 | Shopping purpose and linked traveler | +51 |
| 28,513,275 | A diversion was pending. The observer left it alone. | +53 |
| 28,518,475 | New pending path | +5,253 |
| 28,518,480 | One eligible query restricted. No destination options remained. | +5,258 |
| 28,518,489 | The game's traveler path flags showed failed and updated | +5,267 |
| 28,518,497 | Travel purpose changed to going home | +5,275 |
| 28,545,990 | Cash follow-up closed | +32,768 |

The cash monitor ran for three game hours from checkout, including about 151 game minutes after the failure. It recorded 32,781 adjacent comparisons with zero cash gaps and zero missing comparisons. The household’s later positive changes summed to 296. None equaled 1,257. We saw no smaller or full household rise matched by an equal original-target loss in the same step. This test can miss offsetting transfers, returns through another account or later events. The [detector](../../mod/CivicObserver/ReverseFlows.cs) cannot establish who initiated a payment.

## Why four loads?

The [original plan](2026-12-30-access.md) required a qualifying control before the intervention. **A** provided an unchanged baseline. The observer saw a cached route, rejected a mailbox search and then rejected a 71-end search. The first filter compared the store with the network entity field. A did not test denial.

The [dated amendment](2026-12-30-access-amendment.md) changed the check to the logical target. It also allowed one recalculation of a cached path in each revised arm if there was no eligible search. **B** needed the refresh. All five ends remained intact and the path updated, but the observer lost its household or site match 8,132 frames after checkout. The trace stopped early, so it cannot establish a visit or a complete refund outcome. Before C, we [specified one additional control](2026-12-30-access-repeat.md) regardless of C's result.

**C** was the only denial. **D** was the extra route control. Neither C nor D needed the optional recalculation. Each had a pending diversion followed by an eligible search. The arms used different products and sites. The earlier A and the restricted C had the same shopper, product, requested amount and checkout frame but different stores, cash amounts and observer builds. No two loads were identical counterfactuals.

| Load in order | Shopper and request | Household debit / business credit | Search ends | Next path evidence | Visit within window |
| --- | --- | ---: | ---: | --- | --- |
| A · unchanged diagnostic | Todd · convenience food × 93 | 1,254 / 1,254 | No eligible search under first filter | No failure seen | Yes, +24,903 frames |
| B · route control | Magnus · chemicals × 48 | 370 / 370 | 5 → 5 | Updated nine frames later | Interrupted |
| C · restrict one search | Todd · convenience food × 93 | 1,257 / 1,257 | 45 → 0 | Failed and updated nine frames later | No visit before going home |
| D · extra route control | Todd · chemicals × 93 | 1,167 / 1,167 | 5 → 5 | Updated nine frames later | Still shopping at cutoff |

In D the control read back five ends and one start at 28,519,504. At 28,519,513 the traveler path changed to updated without the failure flag. Todd's shopping purpose was still open at the cutoff. This is a useful comparison of the solver response. Neither revised control established a completed visit, so **the controlled comparison of arrival outcomes is inconclusive**. A had a visit but used the earlier filter. Treat these as individual observations, not an estimate of the effect of closing roads, delivery loss or refund frequency.

## Account evidence

| Load | Stock decline | Shopping and resource increases, each | Positive household changes after checkout | Cash comparisons | Same-step full / partial pairs |
| --- | ---: | ---: | ---: | ---: | ---: |
| A | 16 | 1,253 | 296 | 32,783 | 0 / 0 |
| B · short window | 5 | 369 | 46 | 8,132 | 0 / 0 |
| C | 16 | 1,257 | 296 | 32,781 | 0 / 0 |
| D | 16 | 1,167 | 296 | 32,780 | 0 / 0 |

None of the individual gains equaled the original debit. They could include income or other cash flows. The shop stock fell by 16 against a request for 93 in C. The gain in aggregate household resources was already visible in the same update as the debit. Those fields do not tell us what was delivered, retained or consumed after failure. The one-unit shopping differences in A and B remain unexplained. We do not infer a fee. There was no independent order-linked refund record.

## Reproduction

Use the [Access lab controls](../../mod/CivicObserver/README.md#access-lab) on a disposable lab copy. The initial implementation is [678e5e4](https://github.com/ericksoa/political-economy/tree/678e5e417498942c34bf7889562fa104762fb5fc/mod/CivicObserver) with DLL SHA-256 `06807127CA794B8451B1FCC531155DC9ECD37F352108B990EC6257F229D42F34`. The revised implementation is [d5b2fa6](https://github.com/ericksoa/political-economy/tree/d5b2fa6cdc61dc181b7bf8d2c759ffd8821f0c9c/mod/CivicObserver) with DLL SHA-256 `0ED3D9639344FD71D3F655735853502C5DAD7B9CA476F18BDED720F68A22FACB`. We used Cities II 1.7.0f1 on the local RTX 5090, with the [original game library and lab save](2026-12-30-receipt-results.md#reproduction-and-limits) verified by hash. There was no controlled game seed. The same Todd Martin pin at 312 Ashridge Street opened at 11:07 with 2,684 cash, 51 resources and 2,816 reported use on all four loads. The versioned entity references were checked within each load only.

| Load | Pin frame | Checkout | Final observer frame | Sim samples | Timeline events | Wall seconds per game hour | Frame p50 / p95, ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 28,506,946 | 28,513,222 | 28,546,006 | 39,044 | 17 | 105.97 | 77 / 79 |
| B | 28,506,944 | 28,541,366 | 28,549,510 | 42,554 | 15 | 106.19 | 78 / 79 |
| C | 28,506,942 | 28,513,222 | 28,546,006 | 39,048 | 18 | 106.08 | 78 / 79 |
| D | 28,506,946 | 28,513,222 | 28,546,006 | 39,044 | 16 | 106.21 | 78 / 79 |

The panel finalized at the next buying comparison after the cash window closed or tracking was interrupted. A, C and D closed their cash windows at frame 28,545,990. B lost its link at 28,549,498. B skipped three earlier checkouts before the first eligible one. A, C and D skipped none. The observer reported no Sim discontinuities, no missing cash comparisons, no cash gaps and no dropped timeline entries. Timing was read after each trace while the game continued at speed 4. Frame percentiles use the last 4,096 samples. All four panels reported zero completed or invalid model calls. No model service was launched. No per-agent inference or paid compute was used.

All 87 source and command files matched between the development copy and Windows. The Windows build passed 388 checks, the [separate control and intervention tests](../../mod/CivicObserver/Tests/Access.cs), the trip and observer regressions, the neighborhood, labor and production rehearsals and the retained-choice replay. The legacy compiler required binding public generic value and list members at runtime. No private hooks or game binaries are distributed. The game was closed without saving. All three original saves and three companion files matched their backups. Autosave was restored to five minutes and two slots. Recordings and raw identifiers remain private.

## Research status

The feasibility test succeeded once. We observed the restricted search, the failure state and the trip ending in the same traveler. We cannot establish a general cancellation rule from one treated trip. The next useful experiment is to compare household resources and item consumption after a failed trip with a successful visit for the same item and store. Freeze matched selection and the treatment assignment before the next run. Separate checkout, failure, arrival, consumption and the balance changes in each case. Keep [#9](https://github.com/ericksoa/political-economy/issues/9) and [#11](https://github.com/ericksoa/political-economy/issues/11) open until settlement and spending are identifiable.
