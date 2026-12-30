# The cash moved before the shopping trip appeared

**Two unchanged loads · 30 December 2026 UTC · [Frozen design](https://github.com/ericksoa/political-economy/blob/3ff335ab8e419e2498c669a289e3e754bd1ef54b/docs/studies/2026-12-30-order-timeline.md).** In both runs the game queued a shopping trip in the buying update where Todd Martin’s household lost money and a local business gained the same amount. The request disappeared within five simulation frames. The shopping travel purpose appeared later. That order of events matters for the [spending study](2026-12-30-ownership.md). A researcher who starts looking for the debit when a shopper arrives can miss it.

## What the game showed

Each column follows the first request after pinning Todd on a fresh load. The reference frame in both was 28,513,222. The time offsets below are simulation frames relative to that update. They are not video frames or seconds of wall time.

| First observation | Run A · Convenience food | Run B · Petrochemicals |
| --- | ---: | ---: |
| Request at a building | −19 | −21 |
| Route pending | −11 | −13 |
| Ready destination, local lease verified | −3 | −5 |
| Shopping trip queued for the same destination and item | 0 | 0 |
| Household debit and equal target credit | 0 | 0 |
| Request first absent | +5 | +3 |
| Shopping request left the trip queue | +31 | +31 |
| Shopping travel purpose with the same item | +37 | +35 |
| First linked traveler visible on map | +1,165 | +1,171 |

We saw both the queue and the financial change in the after-buying sample. We cannot order them within the game update. The queue target matched the destination of the original route. The subsequent travel purpose named the product. At that point neither a current building nor a linked traveler was visible in the observation. A traveler with the reciprocal citizen link appeared later.

| Around the buying update | Run A | Run B |
| --- | ---: | ---: |
| Amount requested | 93 | 201 |
| Household cash | 2,684 → 1,429 | 2,684 → 1,388 |
| Target cash | −85,436 → −84,181 | −28,318 → −27,022 |
| Debit / credit | 1,255 / 1,255 | 1,296 / 1,296 |
| Target stock | 4,424 → 4,408 | 4,937 → 4,903 |
| Net stock decline | 16 | 34 |
| Shopping increment | 1,254 | 1,295 |
| Household resource gain | 1,254 | 1,295 |

The cash changes cancel within each comparison. The shopping increment was one below the debit in both. Neither request amount equaled the net stock decline. No observed fee, rounding rule or unit price resolves those differences. Stock changes can include other customers or deliveries. The household resource field is an aggregate. We do not convert it into item units.

## Did Todd arrive?

**Run A.** The last observed change was a linked traveler on the map. We saw no enabled arrival flag or matching current building before the window closed. That is a cutoff, not evidence of a cancelled order or a failed delivery.

**Run B.** At frame 28,528,585, the arrival flag was enabled and Todd's current building matched the original destination's leased site. The company still pointed to the building and the renter list still included the company. This was **15,363 simulation frames after the debit**, about 84 game minutes at 262,144 frames per game day. The shopping purpose cleared 16 frames later. A going-home purpose appeared 272 frames after arrival. We observed a visit. The trace did not establish a handoff or return home.

At the visit the household had 1,519 and the target had −25,177. These were 131 and 1,845 above their respective balances immediately after the original buying update. The intervening changes do not identify who paid whom. Comparing the original opening balances to these arrival readings would miss the equal cash movements.

## Did we get a receipt?

**No.** Neither run exposed a `ResourceBought` record on the payer, its roster or Todd's linked traveler at the sampled times. Neither showed an online marker. The visit in B is independent evidence of location. The negative finding concerns detectability under this sampling plan. The game can create and remove a component between reads.

We inspected the installed build's public type information. `Game.Economy.MoneyTransfer` has payer, recipient and amount fields. It does not implement a readable entity component or buffer interface. We found no public field or method on the inspected public game types exposing that transfer for the order, and no public sale callback on `ResourceBuyerSystem`. That search does not rule out other accounting paths. The observer uses public component reads only. It does not consume events or intercept private game code.

| Evidence | What we can say |
| --- | --- |
| Native account changes, queued trip, travel purpose, current building | Both debits preceded the first visible shopping purpose. B reached the linked building. |
| Observer rules | A direct record requires matching holder, payer, target and item. An explicit, unique resource entry is required for a destination balance. |
| Unobserved links | Actual quantity received, final transfer identity, fees, reason for the one-unit differences, or cancellation in A. |
| External validity | No inference about human decisions, an AI treatment effect or total consumption. |

## Reproducing the observation

Use [Follow order](../../mod/CivicObserver/README.md#follow-order) on the [published study build](https://github.com/ericksoa/political-economy/tree/3ff335ab8e419e2498c669a289e3e754bd1ef54b/mod/CivicObserver). The Windows build matched all 78 source and command files. DLL SHA-256 `C3CB51E86B5CA27F4645C27AA02556DF3E7EE03C95B25CE41D783C2EA137B6EF`. Steam build 26983845, Cities II 1.7.0f1. The game library and [lab save](2026-12-30-receipt-results.md#reproduction-and-limits) matched the earlier study. No model service ran. There were no prompts or model costs. Both used ordinary game decisions with no controlled random seed.

We ran A then B on the same computer from the same Civic Observer Lab file. After A we returned to the main menu and loaded the original again. Todd was selected from the three-person Martin household at 312 Ashridge Street in each load. Both opened at 11:07 with 2,684 cash, reported income of 2,400 and rent of 52. At the pin, resources and reported daily use were 50 and 3,072 in A versus 51 and 2,816 in B. Entity identifiers changed on reload. These are exploratory observations of one family. The differences cannot be interpreted as treatment effects.

**Coverage.** Sim counts callbacks on the per-frame simulation hook. The gap counter checks the sequence of those frame indices after the first. Post can fire while paused or after a batch. Pre and After bracket the buying update on its 16-frame schedule. The trace keeps the earliest 96 changes and counts any overflow. Timing samples came from the running game after the order window ended at speed 4. They include measurement overhead and do not establish camera invariance.

| Recorded field | A | B |
| --- | ---: | ---: |
| Pin frame | 28,506,942 | 28,506,948 |
| First request | 28,513,203 | 28,513,201 |
| Last paired frame | 28,535,062 | 28,535,062 |
| Frames from first request through final reading, by subtraction | 21,859 | 21,861 |
| Sim callbacks / discontinuities | 28,119 / 0 | 28,113 / 0 |
| Post callbacks | 3,996 | 3,911 |
| Paired buying updates | 1,758 | 1,758 |
| Timeline entries / dropped | 12 / 0 | 17 / 0 |
| Purchase records observed | 0 | 0 |
| Running frame samples | 4,016 | 3,689 |
| Frame p50 / p95, ms | 77 / 79 | 78 / 79 |
| Wall seconds per game hour | 105.83 | 106.00 |
| Completed / invalid model calls | 0 / 0 | 0 / 0 |

The closing threshold was 21,846 frames after the first request, rounded up to a paired reading. Screenshots from resume to the first observed completed panel spanned 09:19:21–09:24:29 UTC in A and 09:28:44–09:33:30 in B. Those 308 and 286 seconds include speed changes and capture delay. Both traces finished without an interruption. The three save files and their three companion files matched the backups after exit. Autosave was restored to five minutes and two slots. Original identifiers and game media remain private.

The initial Windows compilation exposed a vehicle type in the wrong namespace in the test doubles. We fixed both the reference and the doubles before freezing the study. The final build passed 379 checks and the separate [order rehearsal](../../mod/CivicObserver/Tests/Receipts.cs), neighborhood, labor, production, observer and retained-choice tests. The order rehearsal includes an explicitly disabled arrival marker, a record visible after removal, a failed path, a replacement request, a linked and an unrelated traveler and a missing money entry next to explicit zero stock.

## What this changes

Keep [#9](https://github.com/ericksoa/political-economy/issues/9) open for settlement. Use the buying update to measure paired balance changes and the later trip timeline to study visits. The [earlier trace](2026-12-30-receipt-results.md) also showed outside connections with no readable destination cash. Combining either kind of request with arrival alone would overstate our evidence. For [#11](https://github.com/ericksoa/political-economy/issues/11), use the separate [income endpoint](2026-12-30-ownership.md). Report changes in local spending only when an independent payment link is available.

The [later trip study](2026-12-30-trip-results.md) tracked visits and possible reversals. It did not find a failed route or a changed destination. A comparison of those groups remains open. Examine whether a later reversal or refund can be independently tied to the original debit. A later increase of the same amount is insufficient by itself. Freeze that comparison separately.
