# When should a city spend more time thinking?

**Research proposal · 1 January 2027 UTC.** A household reaches the checkout just as a shop changes its credit terms. Should it follow yesterday’s plan, choose again immediately, or spend longer comparing the offers? Now put a thousand households in that queue. A better answer that arrives after the last ration sells may leave someone hungry.

We propose measuring **when additional computation changes a decision, what it costs, and who experiences the consequences**. Start with one buyer, then replay the same shock in five versions of a city. No model, training run or change to ordinary gameplay is selected here.

**First pilot completed · 1 January 2027 UTC.** The [frozen household test](studies/2027-01-01-effort.md) ran on the public rehearsal grid. Its [results](studies/2027-01-01-effort-results.md) count against the predicted gain on that grid. The longer limit produced seven fully repaid meals versus thirteen in 24 matched opportunities. A separate Decision 8B reference improved with a total-cost display. We retired these budgets for confirmatory use. The original proposal follows, including the display-only fallback that was unnecessary for this run. The interactive markets and city comparisons are still proposals.

**Presentation controls completed · 1 January 2027 UTC.** The [second pilot](studies/2027-01-01-order-results.md) crossed physical menu order, action letters and submitted answer order. Qwen’s larger budget reduced fully repaid meals from 27 to 18 of 48 on raw terms. The difference reversed for one order. Of 144 requests without the early transition to an answer, 119 ran out of tokens and 25 chose to wait. Decision 8B did better with price plus fee than with an equally long stock code. Its five remaining waits all occurred on the same budget and shop assignment. These cases are now retired.

**Shared warehouse completed · 1 January 2027 UTC.** The [paired market study](studies/2027-01-01-allocation-results.md) ran 1,176 local requests. Giving Qwen shops more inference added 14 meals under first-come allocation across 288 comparisons. It helped in four menu orders and hurt in two. With Decision 8B orders, alternating deliveries added 71 meals when both districts needed three. With four families near North and two near South, it cost 41 meals. These market replays waited for replies. The effect of deadlines remains open.

**Paid delivery completed · 1 January 2027 UTC.** The [courier study](studies/2027-01-01-transfer-results.md) asked both shops to negotiate and a courier to choose whether to work. All 71 eligible deals reached the family exactly at minute ten. The model took a median of 102 milliseconds of service across the four decisions per deal. Bargaining time was an imposed rule. When a longer trip made bargaining too slow, showing arrival times reduced counteroffers from 72 to three in a separate test. Giving the shop cash consequences too led to 72 passes at a break-even price.

**Delivery funding completed · 1 January 2027 UTC.** The [municipal fund study](studies/2027-01-01-subsidy-results.md) compared three ways to pay for the last meal. With original shop names and arrival times, the city funded 20 sales for a gain of six meals over private terms. A seller discount added two. Showing the cash consequences reversed the ranking of the two interventions. The first 20 credits reached different markets when the application order was reversed.

**Shop identity completed · 1 January 2027 UTC.** The [incentive test](studies/2027-01-01-identity-results.md) found 36 sale reversals in 192 profitable name swaps across fresh labels. Adding cash calculations removed these reversals but did not eliminate loss-making purchases. Role labels alone did not resolve the problem. Across 192 role-only choices the calculated display increased forgone cash from 45 to 76 credits.

**Paired choices completed · 1 January 2027 UTC.** In the [second-opinion study](studies/2027-01-01-pairing-results.md), exchanging names and averaging the scores reduced forgone profit from 262 to 208 credits across 768 decisions. A single role-only call cut it to 184. In the cash-display sensitivity check the ranking reversed. At a hypothetical 50 ms cutoff, 575 of 768 primary paired decisions would have arrived too late. No such cutoff was imposed in the actual experiment.

**Second chance completed · 1 January 2027 UTC.** In the [new negotiation test](studies/2027-01-01-reoffer-results.md), advance notice that the original quote might return led to 144 supplier refusals and 45 completed retries. Every one of those families ate under the previous rule too. Another 119 lost dinner. In the unannounced condition no supplier rejected a counter, so the option never became available. A separate replay of earlier refusals required additional customer waiting time. The imposed market clock remains separate from client service.

**Outside option completed · 1 January 2027 UTC.** The [supplier test](studies/2027-01-01-outside-results.md) found the same refusal response to a higher backup price even when the backup had expired. Stating the collectible cash amounts produced optimal choices in 560 of 560 questions on this grid. Independent advance notice to the two shops had distinct effects on meals. A further test showed that saying rejection ends talks and saying nothing produced different choices.

**Risk and learning completed · 1 January 2027 UTC.** In the [risk study](studies/2027-01-01-trust-results.md), moving confirmation from 59% to 61% produced zero switches in 28 presentations with plain percentages and 28 with expected payments shown. With hidden odds, the supplier made 319 of 320 later choices correctly by expected cash using public histories, 320 with public counts alone and 240 with its own records. A safe sale revealed nothing about the risky offer. Changing the evidence available in the question required no further training.

**Reputation recovery completed · 1 January 2027 UTC.** The [recovery study](studies/2027-01-01-reputation-results.md) held model and task constant. Five recent public observations yielded 307 correct choices after large switches and 354 in stable controls. A simple counting rule scored 293 and 368, respectively. Each scored 661 of 768 when the groups were weighted equally. This makes the information supplied to each decision an important part of the comparison.

**Adaptive memory completed · 1 January 2027 UTC.** In the [adaptive study](studies/2027-01-01-adaptive-results.md), a fixed rule decided which earlier outcomes to show. The model chose contracts. In the wide comparison the rule shortened the record on 184 of 960 decisions, improving 112 choices and worsening 37 compared with full history. Adaptive memory narrowly led the five-observation window on expected receipts. The counting benchmark ranked the five-observation window first. The evidence policy and the decision-maker both matter.

**Information purchases completed · 1 January 2027 UTC.** In [The price of curiosity](studies/2027-01-01-curiosity-results.md), giving suppliers a separate decision to buy evidence reduced expected net receipts by 101 credits across 960 orders in the primary comparison. The extra 778 calls took 21.260 seconds of service. In a separate test, 255 of 256 choices to buy fell on histories where an update could change the contract. In the main simulation only four of 62 purchases changed the immediate choice. The value of asking another question depended on the evidence the answer actually supplied.

**Recency and position completed · 1 January 2027 UTC.** The [dated evidence experiment](studies/2027-01-01-recency-results.md) found a larger response to the date than to the position of a failure. Both mattered. All eighty exact repeats matched, yet simply exchanging two successful observations changed 1,520 of 14,400 paired contract decisions. The same evidence can lead to different decisions about buying more information before any further computation occurs.

**Forecast study completed · 2 January 2027 UTC.** With identical dated observations, changing the market rule sometimes changes the best contract. The [forecast pilot](studies/2027-01-02-forecast-results.md) found 52 of 192 correct switches without help and all 192 with calculated odds and expected receipts. At a fee of one credit, no check was worth purchasing. Without calculations, the changing-market choices imply about 600 purchases per 1,000 offers. With the check’s gross value supplied, the model skipped them all. The aided task tested use of a calculation supplied by the experiment.

**Advice study completed · 2 January 2027 UTC.** On 528 matched presentations where a bad report favored the wrong contract, the supplier made 369 correct choices without advice and 83 after reading the report. The [verification experiment](studies/2027-01-02-advice-results.md) measured what a second opinion added. The model requested more checks at the higher price. Contract choices improved in this subset while the fees made the policy costly across the broader market. Asking whether to verify took 6,144 extra calls across the two fee panels.

**Verification prices completed · 2 January 2027 UTC.** The model chose the more valuable contract in 560 of 1,024 direct questions and all 1,024 questions with the certified calculation. [Letting it buy the calculation](studies/2027-01-02-verifyprice-results.md) raised expected earnings at 0.10 credits and lowered them at one credit in all eight formats. Converting to hundredths changed 2,083 of 6,144 purchase decisions. Asking whether to check used 12,288 calls and 381.477 seconds across both displays.

**Verification limits completed · 2 January 2027 UTC.** In [the check limit experiment](studies/2027-01-02-checklimit-results.md), the warning reduced purchases that could never cover the fee and raised expected supplier income. It also lost two profitable checks on balance and reduced expected deliveries by 24.53 meals compared with a neutral reminder. The automatic rule would have bypassed 1,280 verification questions representing 39.247 seconds of recorded work. This measures the cost of buying outside information. The model’s internal deliberation remains unmeasured.

**Meal subsidies completed · 2 January 2027 UTC.** The [meal policy experiment](studies/2027-01-02-mealpolicy-results.md) linked the purchase of a forecast check to a limited public budget. In the primary group, paying for information increased expected deliveries by 1.77 meals. Paying for delivery added 3.67 at the same public cost. In one shared replay, the checks yielded two fewer meals than no subsidy. The discrepancy illustrates why a single observed path cannot settle the policy question.

The [next study](studies/2027-01-02-mealpolicy-results.md#next-experiment) asks how much being early in line determines who benefits. The broader five-city question remains open. The original proposal follows.

## Why ask now?

The [Financing pilot and separate follow-up](studies/2027-01-01-financing-results.md) give us a reason to be skeptical of a perfect score. The buyer switched to the higher posted price in all 36 original comparisons when it became cheaper overall. A rule that checks the smallest fee first and breaks ties by sticker price would also pass every one. In the follow-up, the smaller fee could lead to the higher total. On one schedule the buyer fell one credit short in 32 of 36 trials. Providing both total cost and cash before collection removed all 32 losses. The display changed. We still do not know what extra inference on the original facts would do.

Computation also competes with time. In the [serial queue test](studies/2026-12-30-decision-results.md#serial-checkout-queue), one RTX 5090 served 1,000 synthetic checkouts in 27.859 seconds with the game closed. The 95th percentile was 28.31 milliseconds for service and 26.434 **seconds** for waiting. In a separate [plan reuse exercise](decision-live.md#separate-exploratory-startup-and-plan-reuse-checks), 100 calls reproduced the choices and scores of 180 on a deliberately repetitive trace. Neither result measures performance in a changing city.

## First study · One buyer, two budgets for inference

**Question.** On identical raw financial information, does allocating more inference to one fixed model increase the fraction of opportunities where it buys a meal and repays the entire loan on time?

Use a new set of fictional offers with the [Financing settlement rules](studies/2027-01-01-financing.md#following-the-money). Each buyer starts with 12 points. Waiting costs ten points and a loan shortfall costs six. Each shop has one identical meal. Buying advances eight credits, pays the shop immediately and leaves the bank a claim of eight plus that shop’s fee. A guaranteed wage arrives before collection. No other money moves. Reset the accounts between calls.

| Offer | Meal priced at 4 | Meal priced at 7 | Fully repayable at 10 credits |
| --- | --- | --- | --- |
| First fee schedule | 4 + 5 = 9 | 7 + 4 = 11 | Only the meal at 4 |
| Second fee schedule | 4 + 7 = 11 | 7 + 2 = 9 | Only the meal at 7 |

This is a counterexample to both shortcuts. The lowest posted price always points to four and the lowest fee always points to seven. Each rule succeeds on half the cases. A buyer adding the two costs can succeed on all of them. For a wallet of one and a wage of nine, buying at four leaves five after checkout and fourteen after pay. The bank asks for thirteen under the first schedule and fifteen under the second. The same purchase switches from one credit left to one short. A buyer who waits keeps ten credits, receives no meal and incurs no debt.

### Establish what can actually be varied

1. Before scoring, use unrelated test inputs to check whether a locally runnable checkpoint supports two documented inference budgets with the same answer format. Verify that the runtime honors the setting and reports work done, such as reasoning tokens or executed steps. Reserve enough room for the same short final answer at both levels. Record any truncation. Measure cold load and warm calls separately.
2. The existing [Decision client](../mod/CivicObserver/DecisionClient.cs) requests scores for named options. It sends no reasoning budget. Keep that route as a separate fast reference. If a candidate ignores its budget, changes the prompt or checkpoint, or exposes no way to verify different work, leave the effort question open. A delay, a longer instruction, a second vote or a different model cannot identify the effect of effort alone.
3. Freeze the model digest, precision, runtime, tokenizer, chat template, exact requests, two supported settings, action parser, decoding controls, local hardware and stop rules in a dated protocol. Hold prompts byte-identical within each effort pair. Record any serving differences. If the runtime changes the visible or hidden task instructions with the setting, describe the comparison as a change of mode. Use fresh contexts and retain action and usage records without collecting private reasoning text.

### Run 240 scored requests

- Cross wallets **0, 1 and 3** with the two fee schedules and both assignments of full offers to North and South. Set the wage to ten minus the wallet. This gives 12 budgets. Use North, South, wait and the reversed order for each. Match the same 24 opportunities at both effort levels.
- Independently switch on the **price plus fee** and the **cash available before collection** for each shop. The four displays show neither calculation, either alone or both. Every display includes the same prices, claims, fees, advance, wage and wallet. None supplies the correct choice.
- The grid takes 12 × 2 orders × 4 displays × 2 effort levels = **192 requests**. Repeat the 24 raw pairs exactly once for **48 additional requests**. The 240 exclude the capability check, warm-up and any separate model reference. Keep those costs in the run log. Interleave conditions using a recorded random schedule balanced for which effort level goes first. Separate repeats from originals. Match seeds where supported and document unavailable controls.

**Fallback if only one effort level is available.** Freeze a display-only pilot before scoring. Use the existing scoring route for 96 choices and 24 raw repeats, **120 requests** in total. Compare showing both calculations with showing neither on the same 24 opportunities. Report each calculation separately as well. Retire those budgets from confirmatory use. Reserve new ones for the effort comparison.

**Primary endpoint.** Use the 24 original raw opportunities per effort setting. Score one for a valid purchase delivered within the common deadline that settles a meal and repays in full. Score zero for a wait, default, invalid or late reply. Use the existing 20-second dispatch deadline for this isolated pilot, with one request in flight. A timeout is an execution failure, never an observed refusal. Report the high-minus-low difference in shares, both directions of switching, unchanged decisions, waits, failed calls, credits written off and points retained. Report the two orders together for each of the 12 budgets. These are related cases. Orders and repeats do not increase the number of independent households.

Estimate the effort difference again within each display. Compare each calculation with its absence at fixed effort and fixed status of the other calculation. If only the display helps, test that cheaper intervention next. A later model-family comparison must repeat the design within each eligible model and price the full serving path. Comparing a fast scorer with a different generative model answers a deployment question.

**What would count against spending more?** Zero or negative primary gain contradicts the directional prediction. Perfect results at both levels leave no measured gain. A result that changes sign with order, disappears on repeat or comes with extra defaults calls for diagnosis. Check actual effort separation before interpreting a null. Keep every failed attempt. Stop on model drift or broken accounting, report an incomplete run as such and date any amendment. Advance a positive result to fresh budgets and unfamiliar fees only if it survives those checks. Before replication, use the pilot’s paired variability and measured service costs to set the smallest useful gain, latency limit and number of independent runs.

### Reproduce the design

Run the [design check](../research/deliberation_design.py) from the repository root with Python 3. It uses only the standard library. These public examples are a rehearsal. No holdout has been frozen and no model is called.

```sh
python3 -B research/deliberation_design.py --seed 20270101 --test
python3 -B research/deliberation_design.py --seed 20270101 --fallback --test
```

Add `--detail` to print one JSON record per planned request. The seed shuffles 96 matched conditions. Within each display, short goes first in 12 pairs and long in 12. The 24 raw pairs repeat at the end in their original relative order, reversing which effort goes first. At least 23 other pairs intervene. The fallback retains one request per condition and one per raw repeat, with no effort assignment. The checker rejects it as an effort comparison.

The price and fee rules each settle 12 of 24 meals with full repayment. The total-cost rule settles all 24. Tests check those benchmarks, the signs of known differences, action identities under menu reversal and conservation of money, food and claims. These checks say nothing yet about model performance.

## Five cities from one starting point

These cities are experimental branches. They share the same residents, ownership, jobs, institutions, legal actions, observation schedule and opening books. Start by changing only household shopping. Keep firm and government decision rules fixed while allowing them to respond to actual orders, receipts and votes.

| City | When a household chooses | Prediction and a way to disprove it |
| --- | --- | --- |
| Fast | Make a fresh low-effort choice at each eligible turn. | Short queues may protect access. Check whether slower decisions produce more fully paid meals even at peak demand. |
| Habit | Continue a resident’s still-valid plan until a scheduled review or an observed material change. Use the fast choice at review. | Routine demand may cost less to serve. End the claim if missed changes, stale plans or unequal service erase the saving. |
| Always revisiting | Reconsider every eligible turn with the higher effort budget. | Better individual choices may reduce defaults. Measure whether the queue grows and deliveries fall instead. |
| Selective reasoning | Decide afresh. Use higher effort only on a predeclared trigger, initially a change in contract terms or disagreement between the price and fee rankings. | Targeting may preserve most benefits. Compare with random allocation of the same extra work. Audit a random sample of apparently easy turns for hidden failures. |
| Mixed | Assign persistent shares of households to the four policies before the shock, initially equal shares balanced across districts and opening resources. | One group’s changes may alter others’ opportunities. Compare outcomes with the weighted average of the four uniform cities and rotate assignments across runs. |

Habit and selective reasoning test different decisions about computation. The first changes how often an actor chooses. The second changes effort on fresh choices. A plan must belong to that actor, have an expiry and still pass every eligibility, stock and funding check. Log why every plan continued or expired. The mixed shares are experimental assignments. They carry no claim about which people form habits or reason more.

## Let the decisions change the city

First replay identical recorded opportunities without settlement to isolate choice changes. Then let the decisions affect the next opportunity. Adapt the [food shock rehearsal](first-demo.md) to the five policies. For each independently initialized economy, branch each city into normal supply and a day-two loss of four of six deliveries to the east district. Hold outside events and their timing fixed wherever possible. Record when each actor first learns of the shock. Restocking, prices, credit, hiring and demand then evolve inside each branch.

The proposed market endpoint is **missed meals per original household over eight days**. Count an unmet household-day when no meal is consumed. Compute shocked minus normal for each policy, then subtract the corresponding change in Fast. A negative difference means fewer additional misses after the shock. Report the unshocked levels too. Follow one preselected household through the queue, receipt and next payday, plus the distribution by starting resources and district. Separate a refusal, a late reply, an empty shelf, an unpaid loan and a lost wage. Keep displaced workers and movers in their starting cohorts.

For every baseline, run two clock conditions. In the first, the simulation waits for each scheduled decision or recorded failure. In the second, give all branches the same wall-time allowance and expiry rules. The first comparison measures feedback from choices. The second includes competition for service. A selective policy might prevent one default and still deprive the next buyer of food by taking the last ration. Reject a claim of broad improvement if the aggregate hides a prespecified material loss for the poorest households. Freeze the distributional limits before opening the replication sample.

Pair random shocks by outside event and time so an extra request cannot consume another actor’s random draw. Randomize branch order, replay unchanged controls and retain divergent or unseeded events. Estimate uncertainty across independent matched economies, keeping all branches of one baseline together. A single interacting city and its thousands of residents provide one run. In later experiments, change one institutional rule at a time. Test whether lost sales precede reduced hiring, whether dividend rights change household spending, and whether a relief vote leads to funded deliveries. Use the [ownership experiment](experiment.md) and the [economic hypotheses](theories.md) to specify rival explanations before each intervention.

### When a better answer can make things worse

Consider two shops. Each can buy four of the warehouse’s six remaining rations. If both request four, the first shop can receive four while the second gets two. If each district needs three meals today, ration number four at the first shop sits unsold while a customer goes hungry at the second. Ordering three apiece would have served both districts. This example assumes first-come allocation and no transfers between shops. A proportional allocation rule could remove the effect. The example demonstrates a possible interaction, not an observed effect of deliberation.

Test the mechanisms separately before calling a result “overthinking.”

| Explanation | Diagnostic comparison | Evidence against it |
| --- | --- | --- |
| More work worsens the individual answer | Compare the same model on the same snapshots without shared deadlines. Count changes from full repayment to loss and the reverse. | The ordering disappears when presentations are reversed or when actual computation is held fixed. |
| The service queue makes good plans arrive too late | Replay the same planned decisions with and without the measured delays. Count expired offers and whether stock remains. | The loss persists with the clock paused and identical opportunities. |
| Similar decisions amplify a shortage | Give each shop its own sales history. Measure simultaneous increases in orders, unfilled demand and leftover food. Then vary who learns about the disruption first, preserving total supply. | Timing changes coordination but has no effect on unmet demand, or all shops face the same binding constraint. |
| Different habits stabilize the market | Compare Mixed with repeated assignments that redistribute the same effort at random across turns. Keep total work comparable and record any gap. | The advantage remains equally large after persistent differences are removed. |
| Extra care prevents a costly mistake | Compare ordinary days with a sudden fee or wage change. Track losses avoided per extra unit of computation. | The selective trigger misses the harmful cases or performs no better than random escalation. |

Preserve residents’ distinct contexts in every branch. In a later [life-course comparison](life-course.md), allow a wage interruption, a new dependent or a recent failed payment to trigger a review. Separately shuffle histories among households with comparable current resources. This tests whether the history helps beyond what the current balance already predicts. Income, age and camera attention should never decide how much intelligence a resident is assigned by default.

Later tests can replace the delivery failure with a rent increase, a credit freeze, an automation wave or a contested relief election. Follow original tenants through moves, track unpaid balances and bank losses, and count actual job changes and enacted policies separately from votes. Choose one primary outcome and a horizon for each shock before running it. These simulations can test decision policies. A claim about human rumination needs independent evidence about people and how they spend time deciding.

## What earns a larger run?

| Stage | Evidence required to advance |
| --- | --- |
| Single decision and repeated household | Reconcile cash, food, claims and points. Show a repeatable response on new cases. Compare against exact arithmetic, both shortcuts and the cheaper information treatment. |
| Two shops and a neighborhood | Reproduce ordinary and disrupted histories, including unchanged controls. Trace every changed action to a receipt or a documented failure. Compare fixed and time-constrained runs. |
| 20, 100, 500 and 1,000 households | Test progressively. Measure queueing, missed deadlines, subgroup service, memory, frame times and simulation progress against game-only and observer-only controls. Pause scaling at a measured bottleneck. |
| Districts, then larger populations | Replicate stable policy contrasts with new initial economies. Separate the game, economic simulation and inference limits. Treat [five million residents](city-and-scale.md#what-five-million-means) as a target with no assumed hardware multiplier. |

For each branch record requested, reused, dispatched, valid, expired, rejected and applied decisions. Track input, generated and reasoning tokens where available without double-counting, wall time, GPU time when measurable, median and p95 queue and service times, and game hours per wall hour. Report total cost and cost per applied decision. For a matched comparison with extra successes, divide additional measured cost by additional fully repaid meals. If there are none, report the cost difference without a savings ratio. Keep development effort separate from experiment cost.

At every scale, estimate demand from opportunities per simulated hour, the share requiring new work and calls per such opportunity. Compare with delivered capacity over the same wall time, including the busiest interval. A city that clears the average load can still miss the morning hiring round. Benchmark the actual hardware and report uncertainty before extrapolating to another system.

No camera, resident selection or audience request may change who gets inference. Repeat observation on and off and with different residents selected, checking invitations, priority, model requests, deadlines and settlements. A change beyond unchanged-run drift blocks an observer-invariance claim. Maintain the distinction between [fictional and native accounts](boundaries.md), individual state, visible movement and delivered decisions. Use the [scaling plan](decision-scaling.md) for batching and post-training comparisons only after fixing the evaluation cases. Reserve independent [external validation](validation.md) for claims about real households.

## Where the questions come from

- [Herbert Simon (1955)](https://doi.org/10.2307/1884852) develops choice under limits on information and calculation. Vary the computational allowance while holding feasible offers fixed.
- [Wendy Wood, Jeffrey Quinn and Deborah Kashy (2002)](https://doi.org/10.1037/0022-3514.83.6.1281) study habits in everyday contexts. Compare a familiar setting with an unexpected change. The simulated plan rule is a hypothesis to test.
- [Christopher Sims (2003)](https://doi.org/10.1016/S0304-3932%2803%2900029-1) models limits on processing information. Vary what a household learns separately from how much compute it receives. Tokens have no established conversion into human attention.
- [Falk Lieder and Thomas Griffiths (2017)](https://doi.org/10.1037/rev0000075) examine how people select strategies under computational costs. Test whether a fixed trigger beats spending the same resources at random.
- [Charlie Snell and colleagues (2024)](https://arxiv.org/abs/2408.03314) find that the returns to additional inference vary with the problem and method. Their results motivate measuring the tradeoff separately for buying, bargaining and voting. They provide no city throughput estimate.
