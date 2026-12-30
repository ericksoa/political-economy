# Following a household payment in Cities II

**Two of three Martin replays matched a household debit to a business credit in one buying update.** In the clearest example, the Martin household lost 1,294, the account labeled LöPö gained 1,294 and its petrochemical stock fell by 34. The game’s own destination panel independently named LöPö and listed petrochemicals. This is strong evidence linking the accounts. None of the four fresh observations supplied a direct purchase record that reconciled the requested amount, delivered quantity and price.

[Compare all four checkouts](../receipt-replay.html) by opening the downloaded file in a browser. These are the original readings. The [two new traces](studies/2026-12-30-receipt-results.md) address a limitation of the earlier reader. It could display zero without an explicit money entry. That ambiguity cannot be resolved retrospectively.

## Live observations

We reloaded [Civic Observer Lab](resident-trial.md), a local copy with 8,200 residents, for each run. The game made the decisions. The owner authorized remote operation, private game-window recording and a read-only check of the selected household, members and related accounts. The mod stores one result in memory. There was no control over buying, no live AI, no stream and no transaction export.

| Run | Request holder and item | Request amount | Destination account | Household cash | Target cash | Target stock | Household resources and shopping change, each |
| --- | --- | ---: | --- | ---: | ---: | ---: | ---: |
| Carter | Yvonne · Software | 99 | Otford `#416369.1` | 2,992 → 2,312 | 0 → 0 | 0 → 0 | +680 |
| Martin 1 | Todd · ConvenienceFood | 93 | `#380425.1` | 2,684 → 1,427 | −161,876 → −160,619 | 7,775 → 7,759 | +1,256 |
| Martin 2 | Todd · Telecom | 69 | Fabius `#416367.1` | 2,684 → 2,084 | 0 → 0 | 0 → 0 | +600 |
| Martin 3 | Todd · Petrochemicals | 201 | LöPö `#380979.3` | 2,684 → 1,390 | −34,098 → −32,804 | 5,533 → 5,499 | +1,293 |

All amounts are game fields. Target stock is for the requested resource only. A target is a destination linked to a request. A zero read from the resource buffer cannot tell us whether an outside account settled the payment elsewhere. The channel is unknown. The panel prioritizes discrepancies when cash matches, so the absence of an online label is inconclusive.

**The Carters.** Devin was pinned, but the software request belonged to Yvonne. Releasing the pin verified her identity and cleared the result. Both members belonged to `#381883.1`. The native resource cost changed from 0 to 680 per month. This fresh run cannot retrospectively explain the 700 change in the first recording below.

**The Martins.** The same family at 312 Ashridge Street started with the same cash and shopping updates appeared at 11:42 on the same simulation frame. In run 1, the +1,257 credit and −1,257 debit cancel. The request target’s stock fell by 16. The panel caught the cash change before Todd’s walking avatar appeared at 11:49, with a gap in location between them. The game later displayed Fatty Bite as the destination. The mod did not resolve the company name on this build. In run 2 no target credit was observed.

In run 3, Todd `#352317.7` belonged to `#384051.3`. The game showed LöPö as his destination. Opening that destination showed the business, its stock category and its map position at **389 Ashridge Street**. The mod separately resolved the company brand and entity reference. The native household panel showed monthly resource cost 1,293. The game briefly showed Sending Mail while the sampled purpose said Shopping. We do not infer the channel from either label.

**Why a receipt is still missing.** In both cash matches the shopping change and the resource gain were one less than the debit. The stock reductions were 77 and 167 below the respective requested amounts. A request is a desired quantity. Net stock movement need not equal delivery. No explicit fee, rounding rule or unique transfer ID was observed. Other customers and restocking can affect the same account. No unit price or quantity delivered can be established from these differences.

These were four exploratory runs with deliberately selected households. The build and timing of speed changes varied and no controlled seed was exposed. Even the two runs with the final build produced different outcomes. Two matches out of three Martin runs is a description of these observations, not a citywide rate or a policy effect.

## How to check the recordings

The mod registers one system before and another after `ResourceBuyerSystem` in the game simulation phase. Both use its 16-frame update interval on this build. Each pair must share a simulation frame and household. The resident summary updates separately about twice per wall second. The recorder samples at four frames per wall second. **Paired checks** counts comparisons, including idle checks.

| Local source clip | Request first visible | First result frame | Elapsed | Simulation frame | Summary catches up |
| --- | ---: | ---: | ---: | ---: | ---: |
| CarterA | 317 | 318 | 79.511 s | 28,563,206 | 320 |
| Martin | 272 | 273 | 68.263 s | 28,513,222 | 274 |
| MartinRepeat | 162 | 163 | 40.764 s | 28,513,222 | 163 |
| MartinThird | 167 | 168 | 42.011 s | 28,513,222 | 169 |

Frame numbers are zero-based in each original recording, before editing. In MartinThird frame 170, the game’s household panel first displayed 1,293 per month. Compare the retained result at the bottom with its own time stamp. The live balance at the top continues to change. Account and resident IDs are only meaningful in a single loaded city.

| Build and coverage | Synthetic checks | Installed SHA-256 |
| --- | ---: | --- |
| CarterA · first paired readings | 49 | `35C4611E68018C216A5B2220C6360E99D4EBEC5AC7787384ED789A2B40639D77` |
| Martin · member recheck and conflict handling | 55 | `3EAF6E0EA9619F748522136563E88E3AB9782023CAB64DED5CEA2E48AE47DE68` |
| MartinRepeat and MartinThird · cash comparison and brand display | 57 | `538F7C889D8BB9B91E96BEC25605A78C6164DFFD2F93B60AEC4EC7412DE0B51D` |

The first build called destination balances seller cash and stock even for an unconfirmed request. The second labels them as target balances. The final [panel](../mod/CivicObserver/README.md) distinguishes a cash match from a confirmed record and displays residuals. Comparisons with full `ResourceBought` records, competing purchases and reporting-day changes have synthetic coverage. We did not capture those cases live.

## What we knew before adding the new checks

**Finding from the first recording.** The household lost 700 in cash while its aggregate resource balance rose by 700. The game’s own monthly resource cost also rose by 700 over a longer interval. Neither view identifies the shopper, product or seller. The 700 in the resource field has no established conversion to physical units. Dividing one change by the other would give a misleading unit price.

This is the observation part of [issue 9](https://github.com/ericksoa/political-economy/issues/9). The [first resident trial](resident-trial.md) used the private Civic Observer Lab save. No participant chose to buy or defer on our instructions.

## Read the original evidence

At 312 Ashridge Street, the game listed Devin and Yvonne Carter. The household panel showed monthly resource cost 0 at 15:08 and 700 at 19:29 (stills 150 and 176). Those observations bracket more than four game hours. Both show monthly income of 3,250. The 11:35 Carter panel from the later build belongs to a **different run**.

Between those two household views we pinned Devin. The right-hand panel identified household `#381881.1` and showed Devin at home. These selected changes are from one recording, `EveningA`, with frame numbers starting at zero. They are differences between displayed samples. Several simulation steps can occur between readings.

| Captured frames | Game clock at second reading | Money | Aggregate resources | Observation |
| --- | --- | ---: | ---: | --- |
| 324 → 325 | 16:08 | 2,915 → 2,913 | 1 → 1 | A debit without resource gain |
| 329 → 330 | 16:09 | 2,913 → 3,015 | 1 → 1 | A credit without resource gain |
| 333 → 334 | 16:09 | 3,015 → 3,015 | 1 → 0 | Resources depleted without a visible cash change |
| 372 → 373 | 16:15 | 3,015 → 3,015 | 0 → 0 | Daily use changed from 2,048 to 0 |
| **381 → 382** | **16:16** | **3,015 → 2,315** | **0 → 700** | **Candidate purchase** |
| 414 → 415 | 16:21 | 2,315 → 2,315 | 700 → 692 | Daily use returned to 2,048 |

The wide window from frame 324 to 415 shows only −600 money and +691 resources. That would misstate both changes at 16:16. Even the narrowest video pair spans simulation frames 28,563,168 through 28,563,224. The recorder timestamps differ by 251 milliseconds. They measure when the display was captured, not when the game settled any particular transfer.

Three tempting matches fail. The prior-day shopping number already read 700 before the change. The company totals in this version describe Devin’s employer. A shop name under the pointer describes the map location. None is evidence that a particular seller received the payment.

## What the installed game exposes

Checked against Steam build 26983845, game 1.7.0f1, managed Game.dll SHA-256 `7E90CBAFECCCA140F70E91FD7F57C5C4BDA5C1A7797187EB01BC05F6593B2760`. These are field and system references from the installed build. Availability and timing for a particular citizen require observation during play.

| Game data | Question it can answer | Why the distinction matters |
| --- | --- | --- |
| `HouseholdCitizen.m_Citizen` and `HouseholdMember.m_Household` | Who belongs to the payer household now? | The person on screen may be a different member. |
| `HouseholdNeed` and `ResourceBuyer` | What is needed or requested, how much and for which payer? | Requests may lapse, fail or change. |
| `TravelPurpose`, `TripNeeded`, `PathInformation`, `OnlineShopping` | Was there a trip, target or online marker? | A destination alone cannot establish payment. No trip on the pinned citizen cannot establish an online purchase. |
| `Game.Citizens.ResourceBought` | What payer, seller, resource, amount and distance did the game associate with the record? | There is no explicit cash price, shopper ID or unique transaction ID in these five fields. The entity carrying the record matters. |
| `Household.m_Resources`, `m_ShoppedValuePerDay`, `m_ShoppedValueLastDay` and `m_LastDayFrameIndex` | Did the aggregate balance or current shopping total change within a reporting day? | The previous day and a day boundary can confound differences. |
| `Game.Economy.Resources` on payer and seller | Did the payer lose money, the seller gain it, and the seller’s balance of the specified resource decline? | Other customers, deliveries, fees and missing balances complicate reconciliation. |

The resident shopping path references adding `ResourceBought`. The buying system references reading and removing it. The same buying system also handles requests with an online shopping path. We cannot assume every channel leaves the same record. The type `MoneyTransfer` includes payer, recipient and amount, but its existence does not establish an accessible household shopping ledger.

## What would count as a match?

1. Identify the record holder, payer, seller and resource within one loaded city. Verify household membership. If the holder cannot be tied to a person, leave the shopper unknown.
2. Compare the same payer and seller immediately around processing. Report the recorded amount, cash changes, household resource change and seller stock change separately. Derive the cash payment from the observed debit. Do not substitute an asking price, travel cost or resource quantity.
3. Require a matching seller credit, stock movement for the correct resource and household evidence. Explain any difference through independently observed adjustments. Leave an unexplained residual visible. A candidate with only a target, missing data, overlapping purchases or multiple possible counterparties stays unresolved.
4. Check a second member, online shopping and visits without payment. Treat a missing transient record as missing evidence. Never combine a record from a replay with the original Carter debit.
5. Separate observing a sale from causing one. A causal result still needs comparable runs that change the decision, measure actual settlement, report failures and account for variation between repeats.
