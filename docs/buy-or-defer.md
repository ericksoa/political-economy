# Can one household delay a payment?

**Result on 29 December 2026 UTC.** Both deferrals moved the household debit to the next buying update, 16 simulation frames later. Both controls debited the household on the first update. The model chose to wait, then Cities II processed a payment of 1,243. We observed a timing change. The four runs cannot establish savings, delivered quantities or an advantage over a fixed rule.

This extends the [account comparison](transaction-attribution.md) for [issue 9](https://github.com/ericksoa/political-economy/issues/9) and the [agent comparison](https://github.com/ericksoa/political-economy/issues/10). The [pretrial protocol](https://github.com/ericksoa/political-economy/blob/543b435b7447d554e50d3b31f35c172b05872262/docs/buy-or-defer.md) was recorded before the intervention. The owner approved a single lab-only request delay, the three fixed conditions and one local model decision, with private recording and no trial saves.

## Four fresh loads of the same city

The starting household had three members, cash 2,684, income 2,400, rent 52 and a resource reading of 51. In every run we pinned Todd Martin at 312 Ashridge Street at 11:07. Both buying updates displayed 11:42. The first was simulation frame **28,513,222** and the next was **28,513,238**. The mod retains these specific updates independently of the latest purchase display.

| Condition in run order | Requested item and amount | Household debit at first update | Debit at next update | Target credit at debit | Stock change | Shopping increase |
| --- | --- | ---: | ---: | --- | ---: | ---: |
| Unchanged | Software · 87 | 600 | 0 | Burgh · 0 | 0 | 600 |
| Allow | Software · 87 | 600 | 0 | Luibo Digital · 600 | −15 | 600 |
| Defer once | Plastics · 87 | 0 | 1,207 | Cat In A Cabin · 1,207 | −15 | 1,206 |
| Nemotron → defer | Textiles · 99 | 0 | 1,243 | Pernu Apparel · 1,243 | −17 | 1,243 |

The debit columns show positive amounts paid. The target and stock columns refer to the update with the household debit. For unchanged and allow, the second update had no target reading. For both deferrals, the first update showed zero changes to household cash, target cash, target stock and shopping. The mod verified removal of its pending flag. It then checked the same request fields, household, resident and route before the next update. The second update showed the debit. This is a match on the observed fields. The game did not supply a unique receipt number.

The controls demonstrate that a zero target credit can coexist with household spending, even for the same requested amount. The different products, targets, run order, slight differences in pause and speed-switch frames and lack of a controlled random seed prevent a spending comparison. There is one run per condition. The two observed delays were both 16 frames. There is no defensible estimate of a population effect or of the model’s superiority.

The [ten-minute follow-up](household-follow-up.md) checks the same recordings at 11:52. All four household balances had risen by 74 from their post-payment levels.

## The model decision

With the game paused at frame **28,506,954**, Codex gave the local Mac model the current visible household facts, including the resource use reading 2,816, prior-day shopping 1,260 and no trip. The prompt described the two choices and asked it to balance current needs against conserving cash. No future price, product, destination or earlier run was supplied. The Mac made one local call to Ollama using `nemotron-mini:latest`, 4.2B Q4_K_M, digest `ed76ab18784f5a01c9ec5b3c250e964d4f9c7a983e59ba041bb995f0fe2e8fb3`, temperature zero. Ollama reported 200 input tokens, 25 output tokens and 5.154 seconds total, including 3.623 seconds to load.

The answer was **defer**. Its reason was “I want to save cash in case of unexpected expenses.” This was a generic reason despite the prompt requesting numerical grounding. Codex recorded the reply at 04:30:27 UTC and selected **Defer once** through the panel. The 04:30:50 capture still showed the same paused frame. The run resumed at 04:31:41. There was no direct model connection in the mod.

The household’s cash went from 2,684 to 1,441. Pernu Apparel went from −117,683 to −116,440. Stock fell from 6,115 to 6,098. The native household panel later showed a monthly resource cost of 1,243 and the destination panel named Pernu Apparel and listed textiles. The request was for 99, and the net stock change was 17. Neither the exact delivery nor a unit price is known. The fixed deferral had a separate one-unit difference between the debit and the shopping increment.

## Audit and recovery

The [lab controls](../mod/CivicObserver/README.md#one-shopping-decision-in-the-lab) start off and check the lab identity and the autosave setting. Only a paused, pinned selection can be armed. The mod temporarily sets the pending bit on one eligible route, verifies it, clears that bit after the buying update and checks the result. The game alone changes money, stock and household resources. The existing private recording workflow captured the game window at four frames per second.

| Original clip | First captured row, frame from zero | First capture with both rows | Time with both rows |
| --- | ---: | ---: | ---: |
| Base | 269 | 269 | 67.260 s |
| Pass | 270 | 270 | 67.512 s |
| Hold | 270 | 271 | 67.761 s |
| Model | 270 | 271 | 67.761 s |

**Failed attempt retained.** Before these four runs, a pilot observed a 1,244 debit and matching credit. The subsequent allow attempt was armed while paused but reset to unchanged when the game resumed. A previous city frame had survived in the observer. The 1,245 debit in that attempt is excluded from the allow result. We reset the frame on clear and repeated the whole comparison on a single corrected build. Neither earlier run is counted in the table.

The final Windows DLL passed 81 synthetic checks. SHA-256 `36C6C3EEE668295066EF81A3EFC1ED098A13A79371B2173C7AB42F6192B39DE3` matched the installed file. The game was closed without saving. Autosave was restored to five minutes and two slots. Both original saves, the lab and their companion files matched their backups. Temporary recording tasks were removed. The mod stays installed with intervention off by default. Raw recordings, model inputs and outputs stay local.

This completes the timing demonstration. A future experiment would need comparable needs and prices, longer follow-up and repeated, varied-order controls before attributing differences in spending or welfare. A human would need to approve any broader intervention.

## Calibration before any intervention

The first three Martin recordings all reached a household request at 11:42, simulation frame 28,513,222. Each started with 2,684 in household cash. The product, destination and debit varied. Treat them as calibration. No old run serves as a treatment or as the control for a new build.

| Source | Request indicator, zero-based frame | First result frame | Time between captured images | Household debit | Target credit |
| --- | ---: | ---: | ---: | ---: | ---: |
| Martin | 272 at 68.014 s | 273 at 68.263 s | 249 ms | 1,257 | 1,257 |
| MartinRepeat | 162 at 40.514 s | 163 at 40.764 s | 250 ms | 600 | 0 |
| MartinThird | 167 at 41.762 s | 168 at 42.011 s | 249 ms | 1,294 | 1,294 |

The indicator preceded the result by a single video frame in every case. Four samples per second cannot establish exactly when a request became actionable. An agent responding to this footage could easily choose after the money moved. The product, target, disposition and later account readings in these clips must stay out of any earlier decision.

The uncontrolled range of debits was 694. The median was 1,257. A zero target credit coincided with a real household debit of 600. Another example involved a request from Yvonne while Devin was pinned. Neither an empty seller balance nor an idle pinned resident establishes that spending stopped.

## Original comparison plan

Use separate loads of Civic Observer Lab for every condition. Select the three-member Martin family at 312 Ashridge Street and find Todd by the native panel. Check the household, pin and local entity IDs again after each reload. Record the city, build, simulation speed, selected resident, assigned condition and visible inputs before time advances.

| Condition | What it tests |
| --- | --- |
| Unchanged | What happens naturally on the same instrumented build? |
| Allow | Does registering a decision while letting the game process the request reproduce the ordinary sequence? An allow cannot force a sale. |
| Defer once | Does the first eligible update pass without a debit, and is the same request processed later? |
| Model choice | Can a bounded choice made with only the current household information be applied on time? A single decision cannot establish that a model improves household welfare. |

For a model run, keep the game paused while the decision and its reason are recorded. Supply only values from that paused view. Exclude other runs, product or price information learned later, future stock, receipts and changes after the choice. Separate model latency and input and output counts from simulation time. A failed or malformed answer counts as a failed decision.

## Evidence required

1. **Eligibility.** The request belongs to the pinned resident, the current household is the payer, the roster is unchanged, there is a single valid destination and the record has not already become a completed purchase. Record an absent or ambiguous request separately.
2. **Application.** Distinguish the time of the decision from the first eligible buying update. Show whether the action actually took effect, whether it ended on time and whether any unrelated state changed. Never interpret a missing sample as a zero.
3. **Immediate outcome.** For that specific update report the household debit, destination credit, stock movement, resource change and shopping increment. An older entry retained on the panel cannot establish this result.
4. **Retry.** Compare the following buying update, 16 simulation frames later, using the same resident, payer, destination, product and requested amount. A changed item, shopper or destination is a replacement, not evidence of the same order settling. Record any gap.
5. **Interpretation.** No debit now followed by a debit for the same request supports a short delay. A later debit rules out claiming permanent savings. A debit during the requested hold refutes a complete delay. If matching fails, report the outcome as unresolved. Compare the timing and amounts with fresh controls, including failures.

Keep the trial private. Do not claim a completed delivery or a unit price from a matching cash change. Do not generalize across a city from one household or attribute variation between reloads to an agent.
