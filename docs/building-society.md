# A residents’ association at 312 Ashridge Street

In **Cities II + Nemotron**, load the city, pause, pin a resident and choose **Start building society**. In Civic Observer Lab, select 312 Ashridge Street, the Martin family, then Todd. Watch the vote while paused. Resume play and choose **Latest order** or a numbered household. See the [control guide](../mod/CivicObserver/README.md) for the panel key and how to stop.

The residents, leases, shopping requests and balance changes come from Cities II. The association, its voting rules, its delegates’ motives and the advice are experimental additions. The game has no new tax, election for office or common fund. Shoppers can affect the timing of requests the game already made. The only write is to hold a ready route for one buying update. Cities II handles goods and money.

## First live association

The installed build ran on the separate Civic Observer Lab save in Cities II 1.7.0f1, Steam build 26983845. The native building panel showed **17 households and 25 residents** at 312 Ashridge Street in a city of 8,200. Our linked roster found 17 eligible households, 25 people and 24 adults. At the common opening snapshot at 11:07, frame 28,506,944, combined household cash was 43,778. Two homes had positive use with supplies at or below a tenth of that use. None held less than the displayed rent.

With the city paused, 13 delegates voted for a cash reserve and four for restocking. All 17 votes were valid. The panel reported 17 ballot calls and 14 shopping calls with 8,847 accepted tokens by the end of initial planning. Todd in home 1 voted for restocking and preferred to allow a purchase. Yvonne in home 2 voted for a cash reserve and had no order ready. Both received the reserve cue. We resumed and increased speed to three. The game kept running through the observations below. Viewing a home did not select an answer.

### Two households, two separate accounts

| Evidence | Home 1 · Todd Martin | Home 3 · Henry |
| --- | --- | --- |
| Household ID | #383474.1 | #382128.1 |
| Ballot / peers | Restock / Reserve | Restock / Reserve |
| Advance answer accepted | Frame 28,513,120 in 200 ms | Frame 28,529,696 in 199 ms |
| Used choice / comparison rule | Defer / Allow | Defer / Allow |
| Request | Textiles × 99, Consumer Apparel #380420.1 | Telecom × 75, Pteropus #51408.5 |
| Hold, all four displayed changes zero | 28,513,222 | 28,529,734 |
| Same request on next update | 28,513,238 | 28,529,750 |
| Household cash / target cash | −1,245 / +1,245 | −650 / +650 |
| Target stock / shopping | −17 / +1,245 | −13 / +650 |
| Follow-up frame | 28,515,062 | 28,531,574 |
| Cash / resources at follow-up | 1,513 / 1,234 | 2,241 / 646 |
| Target cash since first observation | +1,041 | +1,770 |

For both, the mod verified removal of the pending flag and a debit on the next update. The comparison rule would have allowed both. Cash and shopping agree for these two requests. The raw quantity and net stock changes differ. Neither gives a verified delivery quantity. The targets’ longer-term balance changes differ from their immediate credits. Looking back at home 1 after home 3’s request still showed Todd’s own ledger.

Todd’s timing is particularly informative. In the private `Street` recording, counting from 1 at four frames per second, image 265 at 66.014 seconds shows **Allow**, zero supplies, daily use 2,816 and a private restock motive of 97. On image 266 daily use becomes zero, the restock score falls to 42 and the plan is being recomputed. Image 267 shows **Defer**. The reserve cue and its seven-point weight did not change. Image 271 shows the first update and 272 the debit. Henry’s separate recording starts after his debit, with both frame readings retained in the panel.

The current rule gives zero scarcity points when daily use is zero. A reported zero can coincide with imminent shopping. Treat it as an ambiguous measurement. It could account for a change in recommendation even if the underlying need persists. Before attributing an effect to social ties, replay the same input sequence with a missing-use indicator and with the last observed positive use for a bounded interval. Report differences by time since the last positive reading. Test those alternatives on a separate building before changing the live rule.

### The rest of the first six hours

All nine households had separate game IDs, including two named Martin. Each request had an accepted answer and a reserve recommendation. All nine chose defer against a needs-first comparison of allow. The game showed zero movement on the four displayed fields for each hold, a verified release and a household debit 16 frames later. The observed targets are provisional. Rows below are in order of the held frame.

| Home | Shopper | Held frame | Reply ms | Request | Cash debit | Target credit | Stock out | Shopping increase |
| ---: | --- | ---: | ---: | --- | ---: | ---: | ---: | ---: |
| 1 | Todd | 28,513,222 | 200 | Textiles | 1,245 | 1,245 | 17 | 1,245 |
| 3 | Henry | 28,529,734 | 199 | Telecom | 650 | 650 | 13 | 650 |
| 6 | Magnus | 28,540,342 | 198 | Financial | 195 | 195 | 3 | 195 |
| 9 | Andrew | 28,551,622 | 196 | Food | 2,983 | 2,983 | 52 | 2,983 |
| 4 | Yasmine | 28,560,070 | 197 | Financial | 780 | 780 | 12 | 780 |
| 15 | Ember | 28,560,262 | 188 | Pharmaceuticals | 1,229 | 1,229 | 11 | 1,229 |
| 8 | Keiran | 28,560,486 | 177 | Vehicles | 925 | 925 | 7 | 925 |
| 2 | Yvonne | 28,563,206 | 200 | Vehicles | 1,325 | 1,325 | 10 | 1,324 |
| 7 | Shae | 28,565,158 | 242 | Telecom | 500 | 0 | 0 | 500 |
| | Total | | | | **9,832** | **9,332** | | **9,831** |

Yvonne’s shopping field differed from her debit by one. Shae’s target, Fabius, showed no matching cash or stock change. The recipient of 500 is unresolved. In home 9, Viola cast the ballot and Andrew held the request. We used Andrew’s plan. Magnus’s stated expectation of a better deal is a generated rationale. There was no price quote and no evidence of savings.

At 17:06 the panel showed 16 active households, 23 residents and 22 adults. Home 16, the Rosales family, reported a roster change. Its plans stopped. The game did not tell us why membership changed. Comparing starting and ending aggregate cash without controlling for changing membership would be misleading.

The second round began automatically. At 17:09 Debbie represented the Martin family in home 1, whose previous vote belonged to Todd. During the count, prior advice remained in place. By 17:15 the result was **9 reserve, 7 restock and 1 abstention**. Home 16 had no new ballot. In the 16 continuing homes, three switched from restock to reserve and six switched the other way. One home stayed with restock. The representative may also have changed, so a flipped ballot need not indicate a change of mind by the same person.

At 17:29, frame 28,576,432, there were **33 ballot calls, 199 shopping calls, 69,615 accepted input and output tokens, zero rejected plans and nine eligible requests**. All nine had an answer with peer advice. The panel does not tally tokens for discarded work. This is one building over about six hours and 22 minutes of game time. A 5090 snapshot during the first recording showed 14,219 MiB GPU memory used for the entire PC, including 2,556,973,546 bytes of model VRAM. The two totals have different units. There was no controlled frame-time comparison.

The first vote produced disagreement, but the model chose exactly the same delay at every checkout. That is poor behavioral diversity, despite the distinct ballots. The observed outcome gives no evidence of better welfare or persuasion. Compare a role-matched replay with and without advice, a simple private-motive rule and a control that always defers. Vary how transient zeros are handled before paying for a larger cohort. Keep the test city and data private.

## Who participates?

Start with the pinned household. Read its lease, then that building’s renter list. Check the reverse lease, membership links, adult status and economic data. Exclude businesses, invalid entities, duplicate families, repeated members and homes without an eligible adult. Enroll at least three households, at most 24 and at most 64 adults. The pinned family comes first and the remaining seats follow the game’s renter buffer after moving the pin to the front. This can introduce selection bias in large buildings.

Membership stays fixed for one opt-in. A moved or changed household stops and its seat stays vacant. The group stops on loss of the pin, an interruption of the pinned family or an unverified release. The panel can retain the stopped result for inspection. Close, unpin or reload to discard it. New residents cannot inherit another household’s plans. No persistent identity or save extension is used. The game may save the ordinary consequences of decisions.

One adult per household votes on opening and every 65,536 simulation frames, about six game hours. Adults take turns in household roster order. Every ballot uses an opening snapshot. The model sees that delegate’s situation and experience without the tally or the previous peer cue. A valid vote stands for that round. A missed deadline, dropped seat before acceptance or invalid answer yields abstention. An open poll gives no new advice.

- The collective result needs more than half of enrolled homes to cast a valid ballot. A tie gives no collective recommendation.
- For a shopper, remove their entire household and recompute the majority. At least two valid peers and a strict majority turnout among the others are required. A tied building can give opposite advice to the two sides. An outright majority can still leave some homes without advice.
- The latest closed peer recommendation goes into the shopping prompt. Add the integer part of 15 times the synthetic social score divided by 100 to the recommended motive only, capping it at 100. This is an assumed conformity effect. The two private motives stay visible along with the peer weight. The model chooses freely. The baseline rule sees no social cue.

One background inference slot alternates ballots and shopping plans, rotating among ready adults. Dropping a task leaves that slot occupied until the worker exits. Recheck the actual request holder and prompt inputs at checkout, including the cue. Late or invalid answers leave the game in control. Changed facts discard earlier replies. Each household has a separate request, retry, ten-minute follow-up and latest personal experience. The model never sees other residents’ balances, names, addresses or game identifiers. Hiding the panel, paging through homes or following the newest order gives nobody an earlier turn.

If two enrolled households point at the same seller in one buying update, suppress the seller’s balance and stock deltas for both. Check again on the retry. This only detects targets visible before that update among monitored households. Unobserved shoppers and offsetting flows are still possible. The ten-minute target change includes intervening activity. Never add those later snapshots to infer revenue.

## How sensitive was the model?

The first in-game wording produced 17 reserve votes. Several delegates claimed a low cash buffer, including one whose cash covered both rent and prior shopping. Reusing the personal motive language alone then produced four restock votes in four fictional cases. Asking which loss worries the delegate more produced both responses. The revised wording was selected during development. Generated explanations are fallible and can be shorter than requested.

Run `Benchmark.cmd poll` from the Windows mod source directory with the private launcher running and no active game session. This is an optional probe of fictional inputs. No player data or game controls are used. [PollBenchmark.cs](../mod/CivicObserver/PollBenchmark.cs) asks for a ballot and, only when low on supplies, compares shopping choices in the order no advice, reserve, restock, no advice again.

Advice text alone changed none of five tested shopping choices. We added the explicit social weight above and two deliberately sensitive cases, 9 and 10. Two runs of the resulting ten cases on Nemotron Mini 4.2B, on either side of a service restart, gave identical votes and actions. Some generated reasons differed.

| Case | Private restock / protect | Vote | Shopping without advice | Reserve cue | Restock cue |
| --- | --- | --- | --- | --- | --- |
| 1 | 97 / 25 | Restock | Allow | Allow | Allow |
| 2 | 43 / 80 | Reserve | Stocked | — | — |
| 3 | 50 / 47 | Reserve | Defer | Defer | Defer |
| 4 | 100 / 2 | Restock | Allow | Allow | Allow |
| 5 | 83 / 80 | Reserve | Allow | Allow | Allow |
| 6 | 43 / 80 | Reserve | Stocked | — | — |
| 7 | 83 / 25 | Restock | Allow | Allow | Allow |
| 8 | 43 / 25 | Reserve | Stocked | — | — |
| 9 | 56 / 46 | Reserve | Defer | Defer | Allow |
| 10 | 51 / 46 | Reserve | Defer | Defer | Defer |

Both no-advice answers agreed in all seven shopping cases. In case 9 the restock cue added five points, crossing the threshold of 60 that changes the prompt to express urgency. This is a sensitivity test of a designed mechanism. The shopping action cannot establish why the model responded or predict a rate of persuasion among people. A stronger test would randomize the cue order, separate text from weighting, use held-out profiles and compare against simple rules. Keep the denominators for ballots, requests, answered requests, actual holds and debits separate.

## Verification and reproducibility

The Windows build passed 171 checks with warnings treated as errors. They include duplicate household and resident cases, quorum and peer exclusion, changed advice, worker contention, shared seller detection on both updates, and stale and malformed replies. The checks use synthetic inputs. The live association, departure, two votes and purchases above came from a separate game run. Logs contained no matching Civic Observer exception traces in the reviewed session.

We disabled autosave for the extended run on the private city copy. We returned to the menu with the association active, restored the five-minute interval and two slots, then reloaded. The pin and both voting rounds cleared. The game assigned different entity versions. After a new opt-in the single-household mode produced plans for Todd and Debbie. Stop returned to observation. A new association started with zero prior requests, 17 active homes and a new round 1. The vote repeated 13–4 with 8,852 accepted tokens across 17 vote calls and 14 shopping calls by the new snapshot. Release cleared the association. This repeated the opening only. We did not create a save, overwrite a city or test serialization during a hold.

Closing the game stopped the owned model service and its GPU worker. After exit the two original saves, the lab copy and all three companion files matched the backups byte for byte. The temporary capture helpers and tasks were removed after checking the copied media. The installed DLL matches the build output. Its SHA-256 is `24D95F979A0C48412253777598159C0720AF832B8BF9CF8EF8086185EEDA3010`. The [existing launcher](../mod/CivicObserver/Launcher/CivicObserverLauncher.cs) is unchanged.

The private local replay `Ashridge.html` presents nine households and both votes alongside the silent 54.5-second `Society.mp4`. It is an offline review of captured screens. Only the in-game association performs inference. The captures, binaries and saves remain outside this repository. See [the implementation](../mod/CivicObserver/Society.cs), [poll rules](../mod/CivicObserver/Council.cs), [gameplay setup](../mod/CivicObserver/README.md) and [model comparison](agency-results.md).
