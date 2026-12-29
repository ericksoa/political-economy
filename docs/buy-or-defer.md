# Can one household delay a payment?

This protocol separates a change in the **timing** of spending from a change in **how much** the household ultimately spends. It extends the [account comparison](transaction-attribution.md) for [issue 9](https://github.com/ericksoa/political-economy/issues/9) and the [agent comparison](https://github.com/ericksoa/political-economy/issues/10). The protocol alone grants no authority to operate the game or change a request.

## Calibration before any intervention

The first three Martin recordings all reached a household request at 11:42, simulation frame 28,513,222. Each started with 2,684 in household cash. The product, destination and debit varied. Treat them as calibration. No old run serves as a treatment or as the control for a new build.

| Source | Request indicator, zero-based frame | First result frame | Time between captured images | Household debit | Target credit |
| --- | ---: | ---: | ---: | ---: | ---: |
| Martin | 272 at 68.014 s | 273 at 68.263 s | 249 ms | 1,257 | 1,257 |
| MartinRepeat | 162 at 40.514 s | 163 at 40.764 s | 250 ms | 600 | 0 |
| MartinThird | 167 at 41.762 s | 168 at 42.011 s | 249 ms | 1,294 | 1,294 |

The indicator preceded the result by a single video frame in every case. Four samples per second cannot establish exactly when a request became actionable. An agent responding to this footage could easily choose after the money moved. The product, target, disposition and later account readings in these clips must stay out of any earlier decision.

The uncontrolled range of debits was 694. The median was 1,257. A zero target credit coincided with a real household debit of 600. Another example involved a request from Yvonne while Devin was pinned. Neither an empty seller balance nor an idle pinned resident establishes that spending stopped.

## Proposed comparison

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
