# What should a researcher be able to see?

Imagine selecting a factory gate in Cities II when the evening shift usually leaves. Today fewer people come out. Did a new machine eliminate jobs, did the employer shorten everyone's shift, or did a bus simply arrive early? The proposed web observatory would let a researcher ask for evidence at three scales and follow a disputed claim back to the people involved.

These are reading tasks and acceptance examples. No portal, data format, synchronization method or game integration has been approved or built.

## Scenario control and observation

In the [first crisis storyboard](first-demo.md), the human selects when a shipment fails and how much is lost. Public institutions decide how to respond. A resident selected **after** the crisis should have the same history they would have had if nobody had selected them. Show the branch, simulated time, information available at the decision, observation coverage and any missing link between a simulated history and a live game resident. The [observer comparison](first-demo.md#does-the-observation-itself-change-the-result) tests the cost of paying attention.

## One broadcast and many questions

The intended shared experience is [a human-hosted Twitch broadcast](twitch.md). A person visiting the web observatory could watch the host's chosen viewpoint while inspecting another resident. The distinction between what everyone can see and what one viewer selects is central to the research.

| In the shared picture | Beside it, under each viewer’s control | Reserved for the experimenter |
|---|---|---|
| Host camera, commentary, declared branch, simulated date and source | Inspect events already revealed, browse household histories, compare demographic groups and return to the host’s point | Set shocks and timing, choose approved institutional conditions and start or change a run |
| The host follows B-04 in the response history | Compare B-06 with the original renter cohort, including people without a camera match | Verify the payment, release a correction or identify a break in the evidence |

An embedded stream could remove the need to distribute a separate video feed for each household. Its camera cannot follow a different person for each viewer. The independent view is the record of a person’s life. Any live camera availability and the fraction of residents with verified histories must be reported separately.

The timeline must stay meaningful if two viewers see different moments, a broadcaster pauses the game, or a replay shows a different future. Try the [delay and branch challenges](twitch.md#keep-video-and-figures-together) with adjacent indicators before claiming synchronization. If the video is unavailable, readers can still inspect the last verified, clearly dated state when permitted. No audience input, including chat, can command the game, reveal unreleased outcomes or allocate model turns.

## A walk from the street to the ballot

**At street level**, follow an illustrative worker, Alex, from the gate to a shop. At the time of departure Alex might know the new rota, their own bank balance, a posted price and a neighbor's rumor. The researcher's later knowledge of an election result cannot enter that earlier decision. A short statement recorded when choosing is evidence of what the agent reported. It does not demonstrate why a model produced the choice.

| Moment | Evidence to request | What the observer can conclude |
|---|---|---|
| A shift disappears | Employer schedule, employment status and payroll | A cancelled shift need not imply termination or an immediate loss of pay. |
| Alex considers buying | Household need, current alternatives, accessible funds and stated intention | The household has a plan. A second earner could still shop first. |
| The game accepts the trip | Acceptance time, destination, route and any interruption | If the game redirects Alex, retain both the request and the observed destination. |
| A shop appears on screen | Arrival evidence, camera target and current building | If Alex disappears indoors, identify the building and the last observed moment. |
| Money changes hands | Payer, seller, amount, good, quantity and attributable evidence | An online order may settle without a visit. Missing financial evidence leaves the purchase unconfirmed. |
| Relief is debated | Eligibility, information received, turnout and the tally under each rule | A ward majority says nothing certain about Alex's ballot. |
| Relief is paid | Treasury debit, recipient credit, time and eligibility | Only a matched payment changes the confirmed cash position. |

**At household and neighborhood level**, ask which households experienced a loss like Alex's. Compare exposed renters, owner-occupiers, shareholders and commuting workers. Display the eligible count, observed count and missing count for each comparison. A resident who moved away remains in the original worker cohort even when the map no longer shows their home.

**At city level**, ask whether higher productivity reached people through wages, prices, rents, dividends or public services. Compare outcomes on the same simulated date, identify the earliest difference between runs and show the spread across repeated controls. A household story is compelling only if the reader can also discover how rare it was.

## A paper test for the web view

The following values refer to the **whole worker group** from [the factory case](factory.md). They cannot be assigned to Alex personally.

| Claim to inspect | Expected result | Mistake a reader should catch |
|---|---|---|
| Workers benefited from automation | Cash fell from $220 to $200. Cash divided by price rose from 36.7 to 40 units. Only 10 and 30 units remained in stock respectively. | Reporting welfare as settled from either measure alone |
| Sharing the dividend mitigated the shock | Worker deposits rose by $50 in each ownership comparison. The [interaction](experiment.md#a-comparison-that-can-reveal-an-interaction) is zero. | Omitting the shared-dividend branch without automation |
| Relief passed | Five yes, four no, three abstentions among twelve eligible people. The outcome depends on the rule. | Reporting 55.6% as the share of all eligible residents in favor |
| Relief reached the workers | A paid case shows $260 for workers and $178 for the treasury. At authorization alone those amounts remain $200 and $238. | Paying on announcement, or showing only the recipient's credit |

A useful comprehension test would hide two errors among correct observations and ask an independent reader to locate both, recover the right denominators and cite the confirming events. Record errors, time and places where evidence ran out. No public access or individual-level publication is implied by the term *web observatory*.

## Where NemoClaw Agent Configs might fit

In [NemoClaw v0.1.2](https://github.com/NVIDIA/NemoClaw/releases/tag/v0.1.2), the [travel team example](https://github.com/NVIDIA/NemoClaw/tree/v0.1.2/examples/features/travel-team) configures multiple roles with separate sandboxes. [Agent settings](https://github.com/NVIDIA/NemoClaw/blob/v0.1.2/docs/agents-inference/agents.md) can express instructions, skills, tools and model routes. A running agent can receive a decision request through Fabric. An [MCP example](https://github.com/NVIDIA/NemoClaw/blob/v0.1.2/examples/features/mcp.yaml) illustrates scoped access to an existing tool. None supplies a city integration.

Potential tests include asking workers with identical resources but different information whether to act now or wait. Compare a simple rule, a model with the current facts and a model with its own history. Test whether the choice makes any measurable difference after game refusals and late responses. Use equivalent observations and a fixed decision window. Include a case in which a coworker is wrong.

A separate agent per participant, a sampled group of agents or reuse of runtimes across people would carry different costs and risks of information leakage. [Keeping files alone does not guarantee conversation continuity](https://github.com/NVIDIA/NemoClaw/blob/v0.1.2/docs/build-deploy/state.md). Reloading the city must be tested against an agent remembering events from the discarded future. A role description cannot enforce spending authority. These are questions for human review before any deployment.

## Evidence that could stop the experiment

A city reload might change resident identifiers. An action might execute twice after a timeout. A game may settle a transaction invisibly while an experimental calculation counts it again. In each case the reader needs to know which claims remain supportable. If attribution fails, a movement study may remain valid while the corresponding household spending claim is withdrawn. The [city trial](city-and-scale.md#first-pc-trial-card) lays out how to establish that distinction.
