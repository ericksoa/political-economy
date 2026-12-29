# What changed ten game minutes later?

The [first decision experiment](buy-or-defer.md) showed that a one-update hold could move a debit by 16 simulation frames. We went back to the same recordings to ask whether cash stayed higher after the retry. This is a retrospective measurement. These four runs cannot establish what the same household would have spent on the same order without the delay.

## Recheck the recordings

The columns use the upper, live household display at 11:40, 11:42 and 11:52. The retained panel below it refers to a specific buying update and can outlive the balance it recorded. Each pair lists cash first and aggregate resources second.

| Run | 11:40 cash / resources | 11:42 cash / resources | 11:52 cash / resources | Cash change after payment | Target credit at payment |
| --- | ---: | ---: | ---: | ---: | ---: |
| Unchanged | 2,684 / 0 | 2,084 / 600 | 2,158 / 578 | +74 | 0 |
| Allow | 2,684 / 0 | 2,084 / 600 | 2,158 / 578 | +74 | 600 |
| Defer once | 2,684 / 0 | 1,477 / 1,206 | 1,551 / 1,184 | +74 | 1,207 |
| Nemotron chose defer | 2,684 / 0 | 1,441 / 1,243 | 1,515 / 1,232 | +74 | 1,243 |

In every row, cash at 11:52 equals opening cash minus the recorded debit plus 74. The last visible balance event was a credit of 74 at 11:50. We cannot identify its source from the panel. In the model run, 2,684 − 1,243 + 74 = 1,515. A positive balance change after a purchase is not, by itself, evidence of savings.

**The unchanged and allow runs look identical from the household side.** Both requested software, lost 600 and had 578 in resources ten game minutes later. Yet one destination showed zero cash change and the other gained 600. Those findings have different implications for a local merchant. Nothing here establishes a transfer outside the city. The old recordings have no continuous counterparty balance after the request disappeared.

The source recordings are Base, Pass, Hold and Model in the private trial folder. Compare zero-based frames 262, 276 and 346 in each unedited video. The 11:52 samples correspond to simulation frames 28,515,194, 28,515,128, 28,515,140 and 28,515,118, respectively. The display reports whole minutes and refreshes independently of the simulation. The readings span 76 simulation frames within the same minute. The immediate and retry measurements in the earlier report remain the source for ordering.

## What would count as repeated agency?

Two decisions on separate eligible requests in one uninterrupted household history would demonstrate repetition. The same order retrying, another reading of the same component, or a decision made after a reload does not count as the second request. Keep a record of the previous decision and its observed consequence only while the same household and load remain in scope. Compare the model and a simple rule on identical information available before the request. Mark a rule scored on the same snapshot as a hypothetical action unless a separate run actually applies it.

For each opportunity, distinguish getting a valid decision in time, applying the intended action, observing payment and following up after ten game minutes. Show missing and rejected decisions in the denominator. A choice based on the household’s finances in advance cannot be described as accepting a specific quote. Treat depleted resources, a reserve shortfall and net cash as distinct observations. No one measure establishes household welfare.

### A check on two possible reserve rules

At the original pause, cash of 2,684 minus prior-day shopping of 1,260 leaves 1,424. If a household deferred when this amount fell short of a chosen reserve, the result would depend on the preference.

| Illustrative reserve | Threshold | Margin above threshold | Hypothetical instruction |
| --- | ---: | ---: | --- |
| One month of household income | 2,400 | −976 | Defer once |
| One month of rent | 52 | +1,372 | Allow |

The prior-day shopping total is a proxy for a prospective outlay. A day of shopping and a single order are different quantities. The model previously chose defer without either reserve instruction. This calculation neither assigns a preference retrospectively nor shows that a particular rule would improve outcomes. All four opening snapshots give the same answer for each rule. Testing adaptability requires situations on both sides of the chosen threshold.

## Where NemoClaw could fit

The [v0.1.2 agent documentation](https://github.com/NVIDIA/NemoClaw/blob/v0.1.2/docs/agents-inference/agents.md) separates model routes, permissions and deployment from Fabric’s adapter-specific input and result contracts. That could give different roles different instructions and tool access. A role would still need a constrained city interface and a deadline. A role description alone cannot grant authority over a household. There is no need for a household agent to have desktop access, file-management tools or a way to set balances.

The [state guide](https://github.com/NVIDIA/NemoClaw/blob/v0.1.2/docs/build-deploy/state.md) distinguishes workspace files, retained adapter state and conversation history. A fresh runtime can inherit files from another branch. Before testing such a deployment, demonstrate that a reload or alternate future cannot recall a discarded decision, that a delayed response cannot reach another household, and that a failed invocation leaves the game in control. Record model tokens, latency and deployment overhead separately. A successful outer invocation alone does not prove that the model returned an authorized decision. No NemoClaw deployment was used in the first timing trial.
