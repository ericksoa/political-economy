# Open Doors · Who remembers a favor?

**Crossing Paths, days 31–60 · 2 January 2027 UTC.** One neighbor covered another’s dinner on days 20 and 28. On day 33 the recipient bought dinner for the original giver. Both the messages and the payments survived the month boundary. We can follow the three receipts, but we cannot tell from their order whether the earlier favors caused the return gift.

The same twenty people now have sixty evenings of history. We also asked Cities II to act on selected decisions in a disposable copy of the city. **Two residents traveled to the intended building with their host present. A four-credit transfer changed both native household balances.** Each live action required a separate, explicit command.

## The same twenty people

We continued the elected bus branch of [The Last Bus Home](2027-01-02-crossing-paths.md). A fresh [coordinator](../../research/crossing_paths/continuation.py) verified the original record, then rebuilt the state from the first thirty days with inference disabled. It had to reproduce the original people, orders, bills, conversations and decisions exactly before asking for anything new.

That restored each person’s inbox, shared threads, counts of past favors, project, shift streak, unpaid bills, dinner history and individual balance. It also restored the business till, treasury, food stock, pantry balances and all 2,134 receipt snapshots. The first 2,150 model responses were identical, down to the bytes of the original recording. A second replay of all sixty days with the models off reproduced the extended JSON byte for byte.

We continued the bus for a second term as a scenario rule. The 18–2 review on day 30 was advisory. We did not turn it into a second binding election. On day 31 the business paid the treasury 360 credits for a fresh 30-day service budget. It also spent 1,200 credits outside the neighborhood to buy 600 portions. The till fell from 10,699 to 9,139, the treasury rose from zero to 360 and stock rose from 109 to 709. Household cash stayed at 210 and unpaid bills at four. A new repair date was assigned to each person. Weekly rent, previous obligations and the rest of the calendar continued.

| Recorded outcome | Days 1–30 | Days 31–60 |
| --- | ---: | ---: |
| Paid shifts | 414 | 476 |
| Wages | 4,737 | 5,442 |
| Travel expenses | 298 | 336 |
| Dinners eaten out of 600 | 571 | 589 |
| Missed dinners | 29 | 11 |
| Gifts of food | 9 | 26 |
| Four-credit gifts | 3 | 13 |
| Joint project evenings, counted once per pair | 8 | 9 |
| Messages delivered | 356 | 356 |
| Closing household cash | 210 | 398 |
| Closing unpaid bills | 4 | 0 |
| Closing courtyard guests | 10 | 7 |

Five people attended both courtyard suppers. The 18–2 vote on day 60 repeated the day-30 individual choices. These months start in different circumstances and have different social opportunities. They cannot establish that experience alone improved food access.

### Did the social network grow?

Everyone communicated in the second month, but only 14 pairs exchanged messages. All 14 had already spoken in month one. Each day we offered two residents the chance to invite someone in the other building to visit. They declined to issue an invitation in 59 of 60 opportunities. The remaining invitation was declined by its recipient. **No formal home visit was accepted.** We kept this result even though it made a physical test less convenient.

Ordinary project invitations continued independently. On day 33 one person asked a neighbor to give up a shift and work on a courtyard film. The neighbor declined. On day 37 the pair agreed to work together. Both missed their shifts. The initiator had two credits left toward a six-credit meal and missed supper.

In the day-37 comparison, masking the incoming text changed the recorded answer from acceptance to refusal. Across the second month the same check changed 15 of 143 replies to feasible ordinary proposals. These are separate evaluations with one message withheld. The rest of the history stays present. They cannot tell us how people would have behaved without a relationship.

## From a choice to a live action

The [story exporter](../../research/crossing_paths/story.py) links the two-month timeline to nine eligible cross-building events. A project maps the invited neighbor to the initiator’s building. An accepted offer to buy dinner maps the donor to the recipient’s building. A four-credit gift maps the donor and recipient to two different household accounts. These mappings are staging rules. Both parties must still resolve in the loaded lab. The [action bridge](../../mod/CivicObserver/VisitBridge.cs) rechecks eligibility at execution.

| Recorded decision | Action in Cities II | Evidence |
| --- | --- | --- |
| Day 37, event 3375, joint project | Guest traveled to the other resident’s building | The targeted trip left the queue, the guest departed and 62 visible position samples showed up to 25.10 game units of displacement. The guest arrived after 1,857 simulation frames with the host there. |
| Day 43, event 3955, dinner offer | Donor traveled to the recipient’s building | The second journey had 49 visible position samples, up to 17.68 units of displacement and arrival after 1,825 frames. Both residents were at the destination. |
| Day 49, event 4505, four-credit gift | The mod debited one household and credited the other | Both accounts were read immediately before and after. The donor lost four, the recipient gained four and the pair’s combined balance stayed constant. The result repeated in a separate unsaved session. |

All three actions were requested while city and story were paused with autosave off. For a trip, the city alone was resumed. The mod requested one leisure trip and left the engine responsible for taking the request, spawning a traveler, pathfinding and arrival. It never moved a person by writing their location. The first trip’s target appeared after seven simulation frames, the queue cleared after 37, departure followed after 39 and the linked traveler became visible after 881. The second trip reached those stages after 3, 33, 35 and 1,057 frames.

A short observation without a request preceded the first verified trip. The resident remained at home during that window. This was not a matched causal trial. On an earlier attempt the observer stopped when the trip’s fields changed. We retained the inconclusive trace and expanded the observer to record each field. The subsequent runs showed the game changing priority from 128 to 115 or 64 with destination, purpose and resource unchanged. Cancellation still requires the original exact request. An actual conflicting destination invalidates attribution even if the person later arrives.

The film depicts a recorded fictional story against the live city. The separate action recordings show the mod’s interventions. A building is a coarse location. Co-presence cannot establish a conversation, courtyard screening or dinner handoff. **Only the trip and cash readbacks are native outcomes.** A one-for-one conversion between story credits and game cash is a modeling choice. No story dinner was subtracted from native inventories. The two clocks are independent. These actions neither rewrite the archived month nor establish autonomous control across the whole population.

## Checks and costs

The second month used the same pinned local models as before. Nemotron 3.5 Decision 8B handled bounded choices and Qwen3 8B composed the messages. In total the new work used 2,159 requests, including comparison prompts, with 654,290 input and 7,798 generated tokens. Timed calls totaled 133.544 seconds. This excludes the original month, game loading, capture, verification and editing. There were no new message retries. The model can still say something at odds with the action. Receipts decide what actually settled.

The [continuity audit](../../research/crossing_paths/verify_continuation.py) verified 1,200 resident evenings and 4,377 receipt snapshots, including all 2,243 new entries. It rejected 29 altered records. The [live audit](../../research/crossing_paths/verify_live.py) checked the original event, linked household, direction, cue and trace for both successful trips and one transfer. It rejected 12 corruptions, including missing movement, altered recipient information and changed amounts. The Windows build passed 6,831 observation checks. The launcher accepted both the original and extended recordings. The six local save and companion files matched their starting hashes after the lab sessions.

| Private evidence | SHA-256 |
| --- | --- |
| Extended month | `ac733dea56a3ce11dd41c36770221d238d1dc2ccf09cf93320156fb2f3454c9b` |
| Original and additional calls | `15fc6d0ec50b89cab82dc528353f30ab46ad83267348ffea24b74f73cde57744` |
| Second film cues | `2cb0161c256ce5012c80a4ea0ff2ecffb5b30ecd976cf227610cca8bdec3664b` |
| Tested mod | `529948cd0939901983eee1dee61a1d54554eb7bb8a53cded1f927a301da533f8` |

## Continue and replay

Use the [original private inputs](2027-01-02-crossing-paths.md#reproduce-the-workflow) and rebuild the [ledger](../../mod/CivicObserver/Tests/MonthBook.cs) with the updated [FoodLedger](../../mod/CivicObserver/FoodLedger.cs). Run in a new private subdirectory of the original recording directory. Here the three original inputs live one directory above the new files. Supply the paths to the scripts in `research/crossing_paths` and your ledger executable.

```sh
python3 -B continuation.py --base ../month.json --base-tape ../tape.jsonl --roster ../roster.tsv --tape extended.jsonl --out extended.json --book ./MonthBook.exe
python3 -B verify_continuation.py --base ../month.json --base-tape ../tape.jsonl --roster ../roster.tsv --tape extended.jsonl --month extended.json --test
python3 -B story.py --base ../month.json --base-tape ../tape.jsonl --roster ../roster.tsv --tape extended.jsonl --month extended.json --out month.tsv --visits visits.tsv
```

With recorded responses, append `--offline` to the first command and use a new output filename. The [viewer](../../mod/CivicObserver/README.md#crossing-paths) binds the cast again on each load. All 1,160 original scenes remain in their original order. The full timeline has 2,287 scenes. The private second film uses 15 verbatim delivered messages and five narrator cues chosen after the run.

Read the [live action guide](../native-visit.md) before requesting an enactment. Playing a film has no authority to send a traveler or transfer funds. Keep recordings, rosters, messages, saves and action logs outside the repository.

## Next question

Will new ties form if two neighbors can meet briefly without sacrificing an entire paid shift? Compare shorter visits with the current all-evening commitment, measure new and repeated interactions separately, and check who can afford the time. Do not count a camera shot or an assigned meeting opportunity as a new relationship.
