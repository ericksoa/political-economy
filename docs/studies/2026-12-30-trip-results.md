# Did a failed shopping trip lead to a refund?

**30 December 2026 UTC · One live observation of 20 households.** No explicit route failure or destination switch appeared in ten first requests. That left the [primary question](https://github.com/ericksoa/political-economy/blob/b2b41b8a865b18214f67f05d2a32e3e42e2388d0/docs/studies/2026-12-30-trip-outcomes.md) **untested**. We found no verified cancellation or refund. We did find four smaller opposing cash movements, all in a household whose shopper reached the original business.

## Three cases that change how we read the evidence

**The late arrival.** A shopper reached the vehicle business 26,103 simulation frames after the debit, about 143 game minutes. The [previous two-hour cutoff](2026-12-30-order-results.md) would have missed this visit. The shopping purpose ended 16 frames later. Five of the six observed shopping trips reached a matching site. The sixth, a textile request, still had a shopping purpose at the three-hour cutoff. None of these observations proves that the goods were handed over.

**The apparent reversal.** Henry's household lost 1,439 and the original destination gained 1,439. Shopping rose by 1,438. At frame 28,532,682, 1,940 frames after the debit, the household gained 56 while the business lost 56. Its item stock showed no net change during this comparison. The first pair came **before** the visit, which occurred 16,423 frames after the debit. Four partial pairs were observed in this case. Only the first amount was retained separately. The household's positive cash changes totaled 224. That total cannot tell us why any of the payments occurred or whether the other three amounts were equal.

After seeing this pattern we recorded an [additional employer check](https://github.com/ericksoa/political-economy/blob/a4d3150e6da511bb3ac114868682685c7755e2ce/docs/studies/2026-12-30-trip-employment-check.md). Once the primary observation finished, we paused the same load and matched the exact shopper and household entity versions. The native panel listed one member and showed him as retired. Civic Observer showed no worker or student record. We found no current employer relationship to explain the opposing movements. This later snapshot cannot establish employment at checkout or identify a wage, benefit, refund or other transfer.

**No recorded trip.** Three telecom requests and one financial request had debits without a sampled matching shopping queue or shopping purpose. Two had matching local credits. The other two had outside destinations whose cash could not be measured. All four requests cleared. None supplied a failed-path signal. Treating request removal or the absence of a visible trip as cancellation would misclassify these unknowns.

## Every retained case

The order below is the order of first observation. Amounts are raw game values. **Gains** sums later positive household balance changes, whatever their source. **Full / partial** counts later equal household increases and original-target decreases on the same transition. Full means equal to the original debit. Partial means smaller. A question mark means there was insufficient target cash evidence to test the pair. A dash means no matching visit was observed.

| Case | Item | Debit | Target credit | Shopping increase | Trip evidence | Minutes to visit | Gains | Full / partial |
| ---: | --- | ---: | ---: | ---: | --- | ---: | ---: | ---: |
| 1 | Furniture | 1,218 | 1,218 | 1,218 | Visit | 115.5 | 296 | 0 / 0 |
| 2 | Telecom | 800 | 800 | 800 | No trip seen | — | 448 | 0 / 0 |
| 3 | Petrochemicals | 1,439 | 1,439 | 1,438 | Visit | 90.2 | 224 | 0 / 4 |
| 4 | Telecom | 150 | ? | 150 | No trip seen | — | 184 | ? / ? |
| 5 | Food | 2,925 | 2,925 | 2,925 | Visit | 61.6 | 252 | 0 / 0 |
| 6 | Financial | 780 | 780 | 780 | No trip seen | — | 336 | 0 / 0 |
| 7 | Vehicles | 931 | 931 | 930 | Visit | 143.4 | 260 | 0 / 0 |
| 8 | Electronics | 1,480 | 1,480 | 1,480 | Visit | 59.7 | 587 | 0 / 0 |
| 9 | Textiles | 1,105 | 1,105 | 1,104 | Still shopping | — | 112 | 0 / 0 |
| 10 | Telecom | 350 | ? | 350 | No trip seen | — | 112 | ? / ? |

- **Five visits** accounted for 7,993 in debits with equal target credits. Arrival times ranged from 59.7 to 143.4 game minutes. The median was 90.2. Each showed an enabled arrival marker and a matching building at the same frame.
- **Three other local requests** had 2,685 in matching cash movements. The two service requests showed no shopping purpose. The textile request had an ongoing shopping purpose. No paired reversal appeared in these three windows.
- **Two outside requests** accounted for 500 of household debits. Their destination credit and possible reversals remain unknown. Missing readings cannot establish zero.
- **All ten households with a request** lost 11,178 at checkout. Eight target credits totaled 10,678. The 500 difference corresponds to the two unmeasurable destination accounts. Shopping increased by 11,175. The three one-unit shortfalls were in petrochemicals, vehicles and textiles. No single later household gain equaled its original debit. A combination of smaller transfers, other accounts or cash changes outside the observation window remains possible.

There were no observed exits from matching shopping without a visit, no explicit failed paths and no changed destinations in the recorded cases. There is no failure denominator for a refund rate. All paired movements remain unlinked to the order. Events within one load are dependent. No citywide or human behavior inference follows.

## How it was measured

Use [Trip outcomes](../../mod/CivicObserver/README.md#trip-outcomes) with a paused pin and no model launcher. We followed the [frozen protocol](2026-12-30-trip-outcomes.md) on one unmodified load of Civic Observer Lab on the RTX 5090. The game made the choices. We did not change roads, shopping routes, cash or stock. The read-only panel stores a first case per household in memory. The employer check came after the live windows closed. It did not change case selection, flags or follow-up.

| Coverage | Observed |
| --- | --- |
| Enrolled / active at end | 20 / 18. Two homes became ineligible. No captured case ended early. |
| First requests | 10. All ten had a positive paired household debit and finished 32,768 simulation frames of follow-up each. |
| Enrollment | 4,096 before/after buying pairs. The meter stops counting at the end of enrollment. |
| Start and final simulation frames | 28,506,934 through 28,599,510. The trace recorded 92,575 Sim samples with zero detected discontinuities. |
| Cash comparisons | 262,271 readable comparisons across eight cases. Two outside cases had 65,536 missing comparisons. There were zero detected frame gaps in the ten windows. |
| Timing | From resume capture at 14:52:42 to first captured complete panel at 15:07:54 UTC, about 912 seconds including capture delay and speed changes. |
| Later timing view | Fastest setting, 12,220 running frames, 106.10 wall seconds per game hour. Median / p95 was 78 / 79 ms on 4,096 frame samples. |
| Model | No service launched. Zero completed and zero invalid calls in the timing view. No prompt, model seed or inference cost. No controlled game seed available. |

The [detector](../../mod/CivicObserver/ReverseFlows.cs) compares adjacent readings, including different readings in the same frame. Identical repeats in one frame are ignored. This accounts for 127 comparisons beyond the ten frame windows. No comparison bridges a skipped frame or a missing balance. The [trip tracker](../../mod/CivicObserver/RefundAudit.cs) distinguishes request path failure, a linked traveler's failed path, a failed travel purpose, a switch and a visit. A component could appear and disappear between reads. The observer cannot recover a unique order identifier from these cash balances.

The installed game's public type information exposed refund helpers for roads and buildings. We did not find a public resident shopping cancellation or linked refund event. The public money transfer structure has payer, recipient and amount fields, but no readable shopping transfer stream was established. The [scripted Windows tests](../../mod/CivicObserver/Tests/Receipts.cs) covered path failure with a later full pair, a partial pair, an exit with unrelated income, changed destinations, missing versus zero cash, matching visits, replacement, stopping and display navigation. These tests verify the instrument only. They do not establish a native game refund policy.

The [frozen implementation](https://github.com/ericksoa/political-economy/tree/b2b41b8a865b18214f67f05d2a32e3e42e2388d0/mod/CivicObserver) passed 388 checks plus the separate trip, neighborhood, labor, production, observer and retained-choice rehearsals. All 82 checked source and command files matched. Installed mod SHA-256 `CFFB17690E710984D1657A54038C4F170A82DE8D8A27849B1F0288F2007AFDFE`. The [original save and managed game library](2026-12-30-receipt-results.md#reproduction-and-limits) matched their reference hashes. All three save files and their three companion files matched their backups after exit. Autosave was restored to five minutes and two slots. The footage and entity identifiers remain private.

## What would resolve it?

A [later, separately planned access experiment](2026-12-30-access-results.md) produced an explicit failed path after checkout. The result applies to that intervention only. The questions below remain open for naturally occurring failures.

Keep [#9](https://github.com/ericksoa/political-economy/issues/9) open. A new study should retain the timing and amounts of **every** candidate and check the same accounts before checkout. Compare with matched periods without a shopping request. Regular opposing changes outside the order window would argue against attributing them to the trip. For the failure question, start with a city that already has documented accessibility problems and predefine the sample before observing any debits. A refund claim still needs independent evidence linking the payment to the order. Keep the [project-income endpoint](2026-12-30-ownership.md) separate from local spending in [#11](https://github.com/ericksoa/political-economy/issues/11).
