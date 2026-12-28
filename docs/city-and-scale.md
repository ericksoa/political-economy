# Following a household in a city of five million

Can an observer follow a particular resident, see a choice before it takes effect, and verify who gained or lost money afterward? That is a different question from how many people the experiment represents. Both matter if the observatory is to connect a political decision to the lives it changes.

The [first private trial](resident-trial.md) observed selected residents on game 1.7.0f1 in a city starting with 8,200 residents. It found a short location gap and a household balance change coinciding with a change in goods. Purchase attribution, control by agents and capacity at larger scales remain unverified. The alternatives below remain open for human approval.

## What a trip can prove

In the [published economic model](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/economy-production), a household needs goods, selects a product and sends a member to buy it. The household owns the supplies and bears the expense. A resident and a household therefore answer different research questions. Two independently acting adults may draw on the same budget. Counting their household income twice would distort estimates of inequality.

| Evidence | What an observer can claim | What still needs proof |
| --- | --- | --- |
| [Follow and Lifepath Journal](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/citizen-simulation-lifepath) | The game records major events for selected citizens. | Continuous camera tracking through transfers, indoor stays and reloads. |
| [First Person Camera](https://github.com/Cities2Modding/FirstPersonCamera#features) and [Citizen Connect](https://github.com/cntyche/cities2-citizen-connect/blob/main/README.en.md#highlights) | Community projects demonstrate experimental entity tracking and sampled read-only household observations. | Reliable coverage of a whole population or compatibility with the target build. |
| [Realistic Trips social requests](https://github.com/ruzbeh0/Time2Work/blob/249c2773e4e5bbd1d5e23518fc9d742d178caba5/NightShift/Systems/SocialTripSystem.cs#L99-L225) | Mod code can request a particular destination, reject an invalid request and check arrival. | A completed sale, agreed price or binding choice of employer. |
| [Realistic Trips shopping logic](https://github.com/ruzbeh0/Time2Work/blob/249c2773e4e5bbd1d5e23518fc9d742d178caba5/NightShift/Systems/Time2WorkCitizenBehaviorSystem.cs#L1047-L1077) | A citizen can be assigned a resource and quantity with the household as payer. | Selection of a named seller and evidence that money and goods actually changed hands. |

Visiting a shop and purchasing goods can happen separately. The publisher describes [online shopping](https://www.paradoxinteractive.com/games/cities-skylines-ii/news/park-adventures-free-update), and [native routing](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/traffic-ai) considers travel time, comfort, cost and behavior. A camera can miss a real transaction. A beautiful walk to a store can end without one.

For a purchase claim, look for a matched household debit, acquired goods and seller receipt, allowing for any separately recorded fees. A change in cash over a day also includes wages, rent and other purchases. If transaction attribution is unavailable, report what was observed and leave settlement unresolved. The publisher also describes external sources and sinks of money. A citywide accounting residual could reflect those flows.

## What five million means

| Possible meaning | What the experiment could establish | Main limitation |
| --- | --- | --- |
| Five million distinct game residents | Individual identities and household membership in a single save | Unknown sustained simulation speed, pathfinding capacity and tracking coverage |
| Five million distinct simulated people with a visible subset | Individual economic histories for everyone, with street-level observation for the subset | The unobserved population's behavior and its effects on the visible city require independent validation |
| A weighted sample, such as 50,000 residents representing 100 people each | Estimates for a five-million-person population under explicit sampling assumptions | Only 50,000 individual histories exist. Rare coalitions, housing competition and congestion may scale differently |

The publisher describes [no fixed cap on moving agents](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/traffic-ai) and identifies [CPU pathfinding as a continuing challenge](https://www.paradoxinteractive.com/games/cities-skylines-ii/news/collected-questions). Neither statement establishes five-million-resident performance. Report distinct residents, households, concurrent travelers, visible subjects and model-driven decisions separately. A sample of pedestrians will overrepresent people who travel frequently.

[AgentSociety](https://arxiv.org/abs/2502.08691v2) reports over 10,000 agents and five million **interactions**. Its income-policy and shock experiments offer comparisons for intervention design. [EconAgent](https://arxiv.org/abs/2310.10436v4) studies heterogeneous work and consumption decisions with memory of prior experience and market conditions. It suggests a useful control experiment comparing behavior with and without personal history. Neither result demonstrates this population in Cities II.

## Capacity questions for one to four GB300s

The unit matters. NVIDIA lists a [DGX Station](https://www.nvidia.com/en-us/products/workstations/dgx-station/) with one Blackwell Ultra GPU, 252 GB of GPU memory and 496 GB of CPU memory. A [GB300 NVL72](https://www.nvidia.com/en-us/data-center/gb300-nvl72/) rack contains 72 GPUs and 36 Grace CPUs. One to four individual GPUs, desktop systems or racks imply very different resources. Inventory the exact hardware and available memory before drawing a capacity conclusion.

The following arithmetic describes hypothetical demand. It makes no throughput prediction. Assume five million distinct people, one simulated day per wall-clock hour, and a model turn of 1,024 input tokens and 64 generated tokens.

| Benchmark axis | Reproducible calculation | Measurement needed |
| --- | --- | --- |
| Time | 24 simulated hours ÷ 1 real hour = 24 simulated seconds per real second. A 365-day run takes 365 hours, about 15.2 days. | Actual clock progress under load, plus frame times and pathfinding delays |
| Decision throughput | 5,000,000 turns ÷ 3,600 seconds ≈ 1,389 turns/s for one turn per person per day | Completed turns/s and late decisions during peak periods |
| Inference | 5,000,000 × 1,024 ÷ 3,600 ≈ 1.42 million input tokens/s. The same calculation with 64 gives 88,889 generated tokens/s | Sustained input and generation rates together, model size, precision, context, batching and 95th-percentile latency |
| Memory | 5,000,000 × 4 KiB ≈ 19.1 GiB. At 64 KiB each, about 305.2 GiB | Peak host and GPU memory separately, including game state, histories, model weights and attention caches |

If only 1% of residents take one model turn per day, demand falls to about 13.9 turns/s and 889 generated tokens/s. That changes whose decisions the model makes. If selection favors politically active residents, the resulting turnout estimates may be biased. Four equally loaded GPUs would each need about 22,222 generated tokens/s in the full example. Actual scaling depends on contention and how work is distributed. Additional inference hardware alone cannot establish game simulation speed.

## First PC trial card

**Question.** Can one household's decision to buy now or defer cause an observable change in the game?

**Conditions.** After approval, use a disposable copy of a small save with an identifiable adult, household need and accessible seller. Record game build, mod versions, settings, machine, clock and initial balances. The [official toolchain](https://www.paradoxinteractive.com/games/cities-skylines-ii/modding/dev-diary-3-code-modding) depends on game interfaces that may change. [Realistic Trips replaces several native systems](https://github.com/ruzbeh0/Time2Work/blob/249c2773e4e5bbd1d5e23518fc9d742d178caba5/NightShift/Mod.cs#L120-L169), which can itself change the result.

**Comparison.** Observe an unmodified run, a run with observation alone, and runs with the same approved control mechanism issuing either a fixed buy request or a deferral. Repeat each from the same starting save in varied order over an equal interval of game time. Record seeds where exposed. Repeated controls reveal how much outcomes vary even without an intervention. A reload may produce different routes, timing or purchases.

**Evidence.** Record the resident and household, options available, decision time, stated reason supplied before action, request acceptance, travel, arrival, payment and goods received. Mark missing observations explicitly. Check whether another member bought the goods, the game overrode the request, or the household ordered online. Test whether the resident can be found again after a reload.

**Interpretation.** A verified purchase establishes a transaction. Repeated differences between conditions are evidence of control. If observation alone materially changes timing, or settlement cannot be attributed, the experiment can still document movement. Claims about household welfare or policy effects would remain open.
