# A missing cash entry can look like a zero

**30 December 2026 UTC · Two unchanged loads of Civic Observer Lab · [Protocol v1](https://github.com/ericksoa/political-economy/blob/f65a70bdc6d1b6b2a10449196d868bacc0ee6a08/docs/studies/2026-12-30-receipts.md).** We reproduced the Martin household’s 600-unit telecom debit with AI off. Its destination in this run was Otford, marked as an outside connection. The game exposed a stock entry of zero but no money entry before or after checkout. The recipient’s credit is unknown. The [earlier pilot](../decision-live.md) displayed zero at Fabius. We cannot reconstruct that account from a later load.

## Same family, same frame, two different requests

The primary observation in each run was the first positive debit with a request or record holder at the Martin home. Neither supplied the direct purchase record required to identify local spending. Both showed a household debit and a rise in the shopping counter. We kept both observations.

| Field at 11:42, simulation frame 28,513,222 | Run A | Run B |
| --- | ---: | ---: |
| Request held by Todd | Beverages × 117 | Telecom × 69 |
| Destination | Maito · verified local lease | Otford · outside marker |
| Household cash | 2,684 → 1,463 | 2,684 → 2,084 |
| Destination cash | −83,105 → −81,884 | absent → absent |
| Household debit / destination credit | 1,221 / 1,221 | 600 / unknown |
| Shopping increase / household resource increase | 1,220 / 1,220 | 600 / 600 |
| Target item stock | 2,840 → 2,820 | 0 → 0 |
| Service available | 2,364 → 2,344 | unknown |
| Later cash change at the target | −298 | unknown |

**What explains the old display?** The [previous reader](https://github.com/ericksoa/political-economy/blob/f65a70bdc6d1b6b2a10449196d868bacc0ee6a08/mod/CivicObserver/PurchaseProbe.cs) checked for a resource buffer and called the game’s quantity lookup. It did not verify that the buffer contained a money entry. The [trace](../../mod/CivicObserver/ReceiptAudit.cs) counts explicit entries. Its [rehearsal](../../mod/CivicObserver/Tests/Receipts.cs) distinguishes an absent entry from an explicit zero. In Run A, Henry’s telecom request for 75 targeted Fabius, also marked outside with a buffer and no cash entry. His household lost 650. Neither this observation nor Todd’s establishes an import fee, a money sink or an AI settlement error.

**Todd’s second request.** At 17:02 in Run B the same resident in the same household requested 66 telecom units from Kapine, a business with a verified local lease. Cash fell from 2,541 to 1,991 in the home and rose from −1,185,708 to −1,185,158 at Kapine. Stock fell by 11. Those matching 550 movements belong to a separate update. They cannot explain the earlier 600 debit. The second request is a secondary observation and leaves the primary finding unchanged.

**Why the product is insufficient.** In Run B, another household had a telecom request at 12:13. Lehto Electronics had a local lease with a reciprocal renter link. Its account went from −1,200,019 to −1,199,219 as the household lost 800. The same product can have either kind of destination. Even a local cash match can include other customers or offsetting changes.

**Why a longer window is insufficient.** In Run A the textile target gained 371 in the buying update, then rose by 371 again 1,648 frames later. Its net change after the first observation was +213. Neither that second rise nor the net can be attributed to the buyer. In Run B the petrochemicals business had readable cash and no observed change in all 115 follow-up pairs. Its later net was a measured zero.

## How much could we attribute?

| Six game hours | Run A | Run B |
| --- | ---: | ---: |
| Enrolled / still active | 20 / 20 | 20 / 20 |
| Homes with a retained row | 10 | 10 |
| Positive household debits | 10 totaling 10,958 | 11 totaling 11,028 |
| Request with equal credit at a local site | 7 totaling 9,398 | 9 totaling 10,028 |
| Outside destination with unknown credit | 3 totaling 1,560 | 2 totaling 1,000 |
| Direct local purchase records agreeing on all quantities | 0 | 0 |
| Debits unresolved by the protocol | 10,958 | 11,028 |
| Debits without a holder | 0 | 0 |
| Missing household cash pairs / dropped rows | 0 / 0 | 0 / 0 |
| Shopping increase and aggregate resource gain, each | 10,953 | 11,027 |
| Shopping increments one below debit | 5 | 1 |

The household debits reconcile to the two destination categories independently in each run. No credit was imputed at an outside destination. The measured net debits could represent **0–10,958** of local spending in A and **0–11,028** in B if unresolved payments are assigned to either extreme. These are identification limits on the observed rows only. They do not bound lifetime or even all six-hour spending. Transactions can occur between pairs. Counting every equal local cash movement as a sale would assign 85.8% and 90.9% of debit value to local businesses. Those percentages illustrate the consequence of relaxing the evidence rule. They are not estimates of the local share of consumption.

Every retained row showed a request, with the request still present immediately after the update. None showed a purchase record beforehand, a same-item record during follow-up or an online marker on the holder at the sampled times. A transient component can escape these checks. In all five outside cases the target had an explicit zero stock entry and no readable cash on either side. In every local case the target’s stock reduction differed from the requested amount. In the 11 cases with a service reading its decrease equaled the stock reduction. No separate fee, delivery quantity or sale price was identified. Six one-unit shopping differences remain unexplained.

## All retained rows

Each line compares one household with its request destination immediately around one buying update. Credit and debit are net cash movements. Stock out and service decline give the measured decreases in those fields. The household resource increase equaled the shopping increment in every row. **Later net** is measured from the post-update destination balance through the next 115 before/after pairs. A question mark means unavailable. Keep units separate across products.

### Run A

| Time | Item | Target | Requested | Debit | Credit | Shopping | Stock out | Service decline | Later net |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 11:42 | Beverages | Local site | 117 | 1,221 | 1,221 | 1,220 | 20 | 20 | −298 |
| 12:13 | Convenience food | Local site | 117 | 1,648 | 1,648 | 1,647 | 21 | 21 | −56 |
| 13:12 | Telecom | Outside | 75 | 650 | ? | 650 | 0 | ? | ? |
| 14:16 | Textiles | Local site | 51 | 371 | 371 | 371 | 5 | 5 | +213 |
| 15:12 | Food | Local site | 222 | 2,909 | 2,909 | 2,908 | 51 | 51 | +547 |
| 15:59 | Food | Local site | 162 | 1,668 | 1,668 | 1,667 | 29 | 29 | +1,268 |
| 16:03 | Vehicles | Local site | 24 | 931 | 931 | 930 | 7 | 7 | +906 |
| 16:16 | Financial | Local site | 60 | 650 | 650 | 650 | 10 | ? | +1,420 |
| 16:18 | Financial | Outside | 42 | 390 | ? | 390 | 0 | ? | ? |
| 16:27 | Financial | Outside | 48 | 520 | ? | 520 | 0 | ? | ? |

### Run B

| Time | Item | Target | Requested | Debit | Credit | Shopping | Stock out | Service decline | Later net |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 11:42 | Telecom | Outside | 69 | 600 | ? | 600 | 0 | ? | ? |
| 12:13 | Telecom | Local site | 87 | 800 | 800 | 800 | 16 | ? | −65 |
| 13:12 | Petrochemicals | Local site | 219 | 1,437 | 1,437 | 1,437 | 38 | 38 | 0 |
| 14:16 | Financial | Local site | 27 | 195 | 195 | 195 | 3 | ? | −262 |
| 15:12 | Food | Local site | 222 | 2,950 | 2,950 | 2,950 | 51 | 51 | +373 |
| 15:59 | Media | Local site | 66 | 780 | 780 | 780 | 12 | ? | +481 |
| 16:03 | Vehicles | Local site | 24 | 879 | 879 | 879 | 7 | 7 | +2,640 |
| 16:13 | Software | Outside | 69 | 400 | ? | 400 | 0 | ? | ? |
| 16:22 | Vehicles | Local site | 63 | 1,387 | 1,387 | 1,386 | 11 | 11 | +150 |
| 16:27 | Beverages | Local site | 108 | 1,050 | 1,050 | 1,050 | 17 | 17 | +677 |
| 17:02 | Telecom | Local site | 66 | 550 | 550 | 550 | 11 | ? | +145 |

The 15:12 food requests illustrate the limits of an implied price. Both requested 222 at a destination labeled ShopLate. Stock and service capacity each fell by 51 in each run. The household debits differed by 41. We cannot isolate pricing, fees, other buyers or rounding from those balances.

## Reproduction and limits

The [frozen protocol](2026-12-30-receipts.md) preceded the first new observation. The Windows build used [source 649024a](https://github.com/ericksoa/political-economy/tree/649024a4aa88a1e6d9ebb9ec3486a72db3a2b094/mod/CivicObserver). All 76 checked source and command files matched between the development copy and the game PC. The installed DLL SHA-256 was `02A8351AA75741514ED52A42B9E499FEB664126D09ACA31E429EAEF6EF1E6608`. Cities II 1.7.0f1, Steam build 26983845, managed Game.dll `7E90CBAFECCCA140F70E91FD7F57C5C4BDA5C1A7797187EB01BC05F6593B2760`. The [8,200-person lab save](../production.md#boundaries-and-reproducibility) had SHA-256 `B63F2E2518E1C1D4BBBA2136F7818852B42A29D1C9BE317396D6609281B2A30D`. Use [Trace payments](../../mod/CivicObserver/README.md#trace-payments) with the ordinary selection tool active. The Windows checks passed 379 assertions plus the separate trace, neighborhood, labor, production, observer and retained-choice rehearsals.

A ran first, followed by a return to the main menu and a fresh load for B. There was no controlled native seed. We re-identified the Martin family at 312 Ashridge Street by address, family, members and selected resident. Entity IDs differed between loads. Both opened at 11:07 with three members, 2,684 cash, 2,400 income, 52 rent, 50 resources and reported daily use of 3,072. We did not assume that equal seat numbers elsewhere identify the same people. The six-hour window starts at the first eligible buying pair. Pin frames differed by 16 simulation frames.

The timing view was read after each trace closed while simulation continued at the fastest setting. Frame percentiles use the last 4,096 frame samples. The throughput figure covers running time at that speed. Approximate elapsed intervals below use UTC still timestamps bracketing play and the first captured complete panel. These include speed changes and capture delay. There was no model server, prompt, sampling seed or model spending in either run. No model calls were reported. Live browsing and recording could affect timing. No estimate of observer overhead or camera invariance follows.

| Recorded field | Run A | Run B |
| --- | ---: | ---: |
| Trace start → final frame | 28,506,956 → 28,572,486 | 28,506,940 → 28,573,446 |
| Collection pairs | 4,096 | 4,096 |
| Follow-up windows closed / with missing cash | 10 / 3 | 11 / 2 |
| Resume capture → first complete capture (UTC) | 08:35:00 → 08:45:53 | 08:49:02 → 09:00:02 |
| Approximate wall seconds to completion capture | 653 | 660 |
| Running frames at speed 4 in timing view | 8,360 | 8,615 |
| Wall seconds / game hour | 105.98 | 106.20 |
| Frame p50 / p95 in ms | 78 / 79 | 78 / 79 |
| Completed / invalid model calls | 0 / 0 | 0 / 0 |

Run B’s last request occurred at frame 28,571,606. The remaining follow-up ended at 28,573,446. That extended the target observation only. Both runs collected the same number of buying pairs. The game was closed without saving. The three original saves and their three companion files matched their backups after both runs, and autosave was restored to five minutes and two slots. The game captures and original identifiers remain private. Each reported row was checked against the corresponding game panel.

## Research decision

**Follow-up.** The [later order study](2026-12-30-order-results.md) captured request removal, travel and one visit at the leased destination. The two new loads yielded no direct purchase record. The original findings below remain unchanged.

| Claim | Evidence |
| --- | --- |
| A household balance fell and a local destination’s balance rose by the same amount | Paired game readings for 16 requests across the two loads. |
| An outside target lacked a money entry while exposing zero stock | Five observed requests, including the 600-unit telecom case. |
| A local purchase settled with a specific price, quantity and recipient | No direct record met the protocol. This remains open. |
| A model caused the discrepancy, or a policy changed consumption | Neither was tested. Both runs used ordinary game decisions. |

Keep [#9](https://github.com/ericksoa/political-economy/issues/9) open. For the next read-only test, follow a request through removal, trip or cancellation, and any later purchase record across a wider range of simulation phases. Check whether the public game interface exposes a settlement event with payer, recipient and amount before assigning local sales. Freeze that test separately. If it cannot identify the recipient, report the limitation and retain the [project income endpoint](2026-12-30-ownership.md) for [#11](https://github.com/ericksoa/political-economy/issues/11). No local consumption or human behavior claim follows from the two loads.
