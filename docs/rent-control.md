# Demonstrate effects of rent control

Two residents are looking at the same apartment. One already lives there and has a lease coming up for renewal. The other is looking for a place to live. When a mayor changes the law, the first person may have a cheaper offer while the other never sees the apartment listed. How often does either thing happen? What else changes?

The politician's enactment is the intervention. The study asks what residents and property owners do afterward. A rent saving, a construction slowdown, a longer search or a change in support for the mayor each needs separate evidence.

## Run the live experiment

The [local experiment](../rent-control.html) uses the installed **nemotron-mini:latest** through Ollama on the same computer. With that model already available at `127.0.0.1:11434`, run `python3 serve_rent.py` from the project directory. The [small Python server](../serve_rent.py) uses the standard library and serves only this page. If the server is already running, open [the experiment on this Mac](http://127.0.0.1:8765/). Opening the HTML as a file does not provide the browser origin accepted by this Ollama installation.

See [the 30-year scenarios](#follow-a-family-across-30-years) for the current model. The [ten-year run](#what-happened-in-the-first-live-comparison) and [turnover warning](#the-biggest-warning-is-turnover) describe the original experiment.

1. Choose a seed and press **Run both cities**. Allow several hours for the 360-month comparison. Keep the browser tab open and the computer awake. The first model load can take time. The view advances when both cities finish the same month.
2. **Pause** lets the current request finish. If the model is unavailable or returns an invalid choice, the run waits for **Retry choice**. There is no substitute decision. Reset, closing the tab or reloading discards the in-memory experiment. The server never stores a run.
3. Once the relevant months exist, compare **Before law** and **Signing**. Move the time control back and select **Find a difference**. Follow that household through both markets. **Latest** returns to the advancing comparison.
4. Select a month, actor type and city in the decision record. Open an entry to see the information provided, feasible options and returned selection. The model returns an action number. The experiment makes no claim about the model’s private reasoning.
5. Inspect **Checks**. Applicable tests use completed months. A pending check awaits data. A passing check verifies a property of the exercise, without validating the economy against real households.

## Follow a family across 30 years

The current experiment covers **360 months**, with the same year-three intervention and 108 opening homes. The [original ten-year results](#what-happened-in-the-first-live-comparison) below belong to the earlier model. A new run starts again at opening day, even with the same seed.

The comparison asks whether a cheaper renewal can make an ill-fitting home worth keeping. For example, a household might keep a crowded apartment close to work rather than give up the capped lease for a larger apartment at market rent. It might also move. The law acts on the renewal offer alone. Family growth, a new job or retirement never directs a household to move.

### Three stories to investigate with seed 1

1. **H019 has a child in month 20.** In **Families through time**, filter to **Birth or adoption**, select the event and examine the bedroom target. Select **Next lease choice** once a later review has completed. Compare the affordable options, moving bill and home retained or leased in each city.
2. **H051 separates in month 13.** Follow the link to H103. The departing partner becomes a separate would-be renter with their own income. A new household can spend time searching. Formation itself does not guarantee a lease.
3. **H002 has a dependent turn 21 in month 45.** Follow H114 back to its parent household. Look for changes on both sides of the split. Does the original home still feel crowded? Can the new household afford anything? Moving back before month 45 should show that H114 does not yet exist.

These are dates in the seed's external event schedule. They say nothing about what Nemotron will decide. **Y10**, **Y20** and **Y30** take you to the end of each decade once available. Selecting a past event leaves the run advancing independently. **Latest** resumes following it.

### What changes a housing decision?

- **People and households.** Each resident belongs to one household at a time. A birth, adoption or partner joining from outside adds a person to the population. A separation or a dependent turning 21 transfers a person to a new household. Transfers do not create people or count as incoming migration. The original lease stays with a surviving adult. The last adult’s death closes the household and releases any occupied home. A closing household without a lease releases nothing.
- **Space.** Homes have one to three bedrooms. The illustrative target is one bedroom for an adult or couple plus one for each pair of dependents, rounding up. A household can renew while crowded. Adults who live with their family through age 20 count as dependents for this exercise. The target differs from a legal occupancy limit and from the Census measure of people per room.
- **Income and travel.** An adult’s job may move to another district. The commute is 12, 28 or 42 minutes each way depending on the districts. Retired adults have no commute. Starting at 65 their modeled income is 72% of their trend-adjusted earnings before the yearly income shock. Partner income travels with the person. Changes in income can make a renewal infeasible even when it is capped.
- **Timing.** Family events occur before the month’s housing decisions. They update conditions while contracts continue. The tenant reviews the lease on its scheduled anniversary. Households without a lease search monthly. The 40% rent ceiling applies at signing. Rent can exceed that share later after income falls.
- **Two live decisions.** First, Nemotron sees a renewal if affordable, a single moving option summarizing eligible listings if any, and a search option without a lease. It receives household size, ages of dependents, bedroom target, recent changes, current tenure, rent, commute and moving cost. A move then prompts a choice among the actual affordable units. There is no tie-break call for a single unit, or a call to search when there is no feasible offer. Owners and builders still use live choices. If a model request fails, the simulation pauses without silently choosing.
- **Moving expense.** A household pays a one-time expense when leasing a different home after a previous lease, even after a gap. First leases and returns to the same unit have no moving fee. The base of $480–$1,500 plus $120 per additional household member grows with costs. The view deducts that bill and rent from the month's income. No bank balance, credit limit, deposit or moving-company accounts are modeled.

### How to read the results

**What happened at renewal?** counts decisions on expiring leases in the last twelve months. Each row shows renewals, immediate moves and exits to search. Life changes and no recorded change partition the reviews. Crowding and affordability overlap those groups. A move after an event does not establish that the event caused the move. Later re-leasing after a gap can add to the move count without changing the original review.

**Same home a year later** follows previously housed households still active twelve months later. It includes returns after an absence. **In pre-law home** keeps the original pre-law denominator fixed and reports closures separately. Compare the share crowded alongside the number unable to secure any lease. Leaving a crowded lease to search can improve a crowding statistic without improving housing access.

All dates, ages and probabilities are synthetic. The point of matching the external history is to compare how two housing markets respond to the same lives. This design cannot estimate whether rent control itself affects birth rates, partnership formation, migration or the decision to leave the parental home.

### Assumptions to challenge

The opening population mixes single adults and couples, some with children. One outside household can arrive each month after the first with probability 31%. Working adults have a 0.35% monthly chance of job relocation. A couple has a 0.15% monthly chance of separation. An eligible single adult below age 61 has a 0.25% monthly chance of a partner joining. For households whose lead adult is aged 21–42 with fewer than three dependents, the monthly chance of adding a child is 0.7% for couples and 0.2% otherwise. Of those additions, 15% are adoptions. Adult lifespans end between ages 79 and 92. These settings create varied lives for a demonstration. They do not estimate hazards for any jurisdiction.

In the [Census Bureau’s 2022 US moving survey](https://www.census.gov/library/stories/2023/09/why-people-move.html), 41.6% of movers named housing and 26.5% named family as their principal reason. Those are shares among movers. They cannot supply monthly event probabilities or tell us who wanted to move but stayed. The [Survey of Income and Program Participation](https://www.census.gov/programs-surveys/sipp/about.html) offers longitudinal data for challenging assumptions about how family composition, income and employment change together.

### Verification of the 30-year version

**Live model, seed 1, through month 26 only.** The two cities matched for the first 24 months. At that point both had 108 active households, 182 residents and 31 dependents. Of the 95 households renting a year earlier and still active, 39 occupied the same home. Turnover remains high. At month 26 both cities had 32 dependents, six births or adoptions had occurred since opening, and two partners had formed separate households. The last observation showed nine households searching without a cap versus eight with it. One renewal offer had hit the ceiling. Two months of policy exposure cannot support a long-run conclusion.

The browser took approximately 9 minutes 35 seconds to reach month 26. It made 638 accepted local calls, including 402 tenant calls (113 to choose a unit), 225 owner calls and 11 builder calls. It reused 582 identical choices across futures. All 22 checks in that live test passed. One additional check on the final page explicitly tests release of a home after the last adult dies. The 30-year live run was left unstarted.

**Long-run verification without model calls.** Tests supplied controlled choices to exercise the accounts through month 360, including different construction decisions across cities. All 23 final browser checks passed. The tests also traversed all three decade controls, every type of family event, parent and child links, dates before a household existed, renewal totals and all chart measures. Separate population checks exercised 160 seeded external histories. These are correctness tests. Their policy outcomes are not research results.

One edge case surfaced during verification. A dependent arriving one month before their 21st birthday was being counted a month too old. The corrected admission date keeps them with the parent for that month and transfers them exactly once on their birthday. A separate check confirms that the event list stays on the last completed month even while the next month is processing.

## What happened in the first live comparison?

This historical **ten-year** run predates household life events and the two-stage tenant choice. It used seed 1, local Nemotron Mini and [the housing experiment at d9f2f32](https://github.com/ericksoa/political-economy/blob/d9f2f32735faf7be3b8e81da247fb6756264bffe/rent-control.html). It followed the same opening households in two futures. The rule constrained the offer at renewal. It never prescribed a change in aggregate rents, movement, repairs or supply.

| Month | Median rent without cap | Median rent with cap | Searching without / with cap | Offers limited to date |
|---|---:|---:|---:|---:|
| 24 · last month before law | $1,385 | $1,385 | 1 / 1 | 0 |
| 25 · mayor signs | $1,393 | $1,393 | 1 / 1 | 3 |
| 36 · first full year | $1,431 | $1,427.50 | 2 / 1 | 52 |
| 48 | $1,499 | $1,500 | 2 / 3 | 123 |
| 60 | $1,527 | $1,517 | 2 / 5 | 186 |
| 66 | $1,531 | $1,551 | 4 / 1 | 218 |
| 72 | $1,596 | $1,566.50 | 3 / 2 | 253 |
| 84 | $1,645 | $1,640 | 2 / 5 | 336 |
| 96 | $1,746 | $1,758.50 | 3 / 2 | 429 |
| 108 | $1,869 | $1,857 | 10 / 8 | 527 |
| 120 · end of year 10 | $1,962 | $1,990 | 10 / 11 | 632 |

**In this run the difference changed sign.** In month 60 the cap city's median was $10 lower. Six months later it was $20 higher. At the end of year 10, its median was $28 higher even though the ceiling had reduced 632 renewal offers. Those were offers, including ones tenants declined. That count does not establish the number of distinct people helped.

| Other year-10 outcomes | No cap | 3% renewal cap |
|---|---:|---:|
| Median new lease rent in the last 12 months | $1,956 across 109 contracts | $2,005.50 across 110 contracts |
| Mean share of income spent on rent, housed households | 32.52% | 32.50% |
| Households renting / all households | 129 / 139 | 128 / 139 |
| Households arriving since enactment still searching | 3 / 33 | 5 / 33 |
| Homes completed, including the original 108 | 139 | 139 |
| Additional homes still under construction | 6 | 7 |
| Repairs completed over 10 years | 316 | 319 |

**Follow H001.** In month 26 the same household rented Unit 101 for $1,252 in both histories. In month 38 it moved to different homes, paying $1,681 without the cap and $1,800 with it. In month 110 it had no lease in the comparison city. It moved again there in month 111. By month 120 it paid $1,988 in Unit 021 without the cap and $1,869 in Unit 131 with it. That $119 gap runs opposite the citywide median difference. It compares different apartments and paths through the market. It is not a direct discount on the same lease.

### Execution record

The full browser run took approximately 32 minutes on the local machine. Its 4,677 accepted Nemotron Mini calls comprised 2,461 tenant, 2,129 owner and 87 builder decisions. The same 458 pre-law choices also applied to the second city. In total there were 5,135 actor choices across the two histories. Local Ollama reported 943,021 input tokens and 9,355 generated tokens for the completed comparison. These totals exclude separate development probes, a discarded pilot and retry testing.

All 15 in-browser checks passed by the end of the run. The two cities matched through month 24. The browser contacted only the local page and the local model. A separate failure test blocked an inference request and verified that no action advanced until retry. An early pilot exposed a problem with comparing unit numbers after different construction decisions. The completed run identifies new projects by district and opportunity month in both futures. This note records selected observations only. There is no saved game or replay database.

### The biggest warning is turnover

Of the 105 households renting immediately before enactment, only 15 in the comparison city (14.3%) and 13 in the cap city (12.4%) were in the same home twelve months later. A tenant can leave and return between observations. Someone who moves starts a new market-rate lease, so fast turnover limits how long the rule can protect any individual tenant.

As a rough diagnostic, the [2024 American Community Survey table B07413](https://api.census.gov/data/2024/acs/acs1/groups/B07413.html) measures where people lived one year earlier. Summing the 50 states and Washington, DC in the [one-year table file](https://www2.census.gov/programs-surveys/acs/summary_file/2024/table-based-SF/data/1YRData/acsdt1y2024-b07413.dat) gives 80,641,712 people in the same home out of 101,268,096 living in renter households a year earlier, or 79.6%. Use state rows beginning with `040`, excluding Puerto Rico, and divide the sum of `B07413_E006` by the sum of `B07413_E003`.

The survey counts people age one and older in households. This exercise counts synthetic households in a small market without out-migration. The comparison flags a large discrepancy. It cannot identify its cause or establish an appropriate target for this fictional city.

One hypothesis from that run was that an agent facing a list of many possible moves gives too little weight to the single renewal option. Another was that a stated moving cost without a cash debit could weaken the incentive to stay. The new version changes both factors alongside the demographics, so comparing versions cannot isolate any single cause. Evidence that distinguishes these would include behavior under reordered equivalent options, moves at unchanged rents, and choices with equivalent housing quality. The observed turnover was left intact. Calibrating to a particular city or changing how decisions are made requires a separate human decision.

## How the market works

The following describes the current 30-year version.

### Monthly order of events

This is a small synthetic market. On opening day, 99 households occupy 108 homes in three districts. Once a year, each lease comes up for renewal. The signing is a fixed intervention by fictional Mayor Lina Reyes at the start of month 25. No election or voter reaction is simulated.

| Stage | What is imposed | Where a live choice enters |
|---|---|---|
| Population and resources | Both cities have the same starting households and stocks. A seeded schedule gives them the same new households, earnings shocks, cost trends and site opportunities. | Residents cannot choose which external events happen to them. |
| Pricing and condition | A district reference price responds to vacancy, unmet local demand, trend and noise. A home's quality affects the range of rents an owner may ask. | At lease expiry or vacancy review the owner chooses among three asking prices. Below the condition threshold the owner can also choose an improvement at a quoted cost. The legal limit applies only to a continuing lease. |
| Construction | A site has a quoted capital cost, expected local income, recurring cost and a 12-month build time. | The builder starts one unit or passes. A later project keeps its own identity even if an earlier project is skipped in one future. |
| Tenure and search | An annual contract must fit the household's 40% income ceiling. The browser enforces availability and processes contenders in seeded order. | A tenant chooses whether to renew, move or search. When moving, the tenant then chooses from the currently affordable vacancies if there are alternatives. With no eligible offer, searching is the sole feasible state. |
| Settlement | Occupied contracts pay in full each month. Counts include every unmatched household. A vacancy offered to a replacement tenant has no incumbent ceiling. | The model cannot mint cash, allocate the same home twice or override a signed contract. |

The incoming renter's first price is a posted market offer. A unit released during the month may be rented to another household later in that month's queue. The incumbent's ceiling does not follow the home. Neither the tenant nor the owner can inspect the paired city's outcome.

### Reproducibility and interpretation

Each actor gets a bounded set of actions in a new local request. The choices are ordered by the seed. Where the actor, month, prompt and options are identical in both cities, one answer is reused for the pair. Otherwise the model sees each case independently. Keep the seed, model version and conditions fixed for a replay. Inference may still vary. Repeating a single history does not supply many independent cities.

The starting price references are $1,580, $1,130 and $1,350. They change monthly with a 0.265% drift, a vacancy response around 5.5%, a response to search demand and seeded disturbances. Monthly price movement is bounded between −1.2% and +1.5%. Owners can quote 95.5%, 100% or 104.5% of their quality-adjusted reference. A repair adds 12 condition points for an explicit quoted cost. Construction decisions compare a project with a 5.9% alternative. Annual earnings trend at 3.4% and costs at 3.2%, with household-specific income variation. These illustrative values are assumptions, not estimates.

These agents represent recurring roles with access to current state. They have no private long-term conversation history. Only the model selects among competing actions. Outcomes can depend strongly on the wording, ordering and range of those actions. A tenant choosing a costly move may reflect model behavior rather than a realistic preference. Rental receipts, maintenance costs and construction costs inform the exercise without establishing complete owner balance sheets. Moving costs enter the prompt and reduce the household’s reported income after housing for that month. There are no arrears, conversions to owner occupancy, out-migration, forced evictions or explicit homelessness outcomes. New lease medians can come from very small samples and should always be read with the count.

## How to tell whether the law did anything

Trace a case in which an owner wanted to raise rent and a case in which the owner would have offered a lower rent anyway. Compare the asking price before the ceiling, the legally available offer, the tenant’s choice and the amount actually paid. A legal maximum does not require an owner to charge it. A rejected offer produces no rent receipt.

Even a binding cap does not measure the full effect on a person. If a household would have moved to a less expensive apartment in the comparison city, the gap between the unrestricted offer and the ceiling can overstate what that household saved. If the household no longer rents at all, zero rent cannot be counted as an affordability gain. Report time without housing alongside rents among housed residents.

| Question | Evidence to compare | An easy mistake |
|---|---|---|
| Did the law protect existing renters? | Follow everyone renting immediately before the law, including those who later move or lose a lease. Distinguish staying with a cheaper offer from staying because alternatives disappeared. | Measuring only tenants who subsequently renewed |
| Could households entering the city find a home? | Use the same arrival cohort in both futures. Show the share still searching alongside completed leases. | Comparing prices only among people who got leases |
| What changed for owners? | Separate scheduled rent, collected rent, costs and vacancies. | Treating forgone asking rent as a cash loss |
| Did supply change? | Distinguish units on the market, vacant units and completed dwellings. Name any omitted ways to enter or leave the rental stock. | Inferring construction from the number of listings |
| What happened to a specific resident? | Locate the first divergence in the same person's two histories and the information available at that time. | Treating a model's explanation of an event as evidence it occurred |

## What real evidence can tell us

[Diamond, McQuade and Qian (2019)](https://www.aeaweb.org/articles?id=10.1257/aer.20181289) studied a 1994 expansion in San Francisco. They report reduced tenant mobility and displacement, and a reduction in rental supply among affected landlords through sales to owner-occupants and redevelopment. A city with no ownership conversion cannot test the sale channel. An experiment that reproduces the headline magnitudes by construction would not independently explain them.

The relevant counterfactual is what the same city would have experienced in the absence of the change. A within-city comparison before and after enactment is vulnerable to coincident demand and cost shocks. Run comparisons across different starting conditions before claiming a pattern. Preserve exceptions. A small fictional example can test its own logic. Estimating what a city should expect requires evidence on local laws, leases, incomes, construction, enforcement and moving behavior.

[Jofre-Monseny, Martínez-Mazza and Segú (2023)](https://doi.org/10.1016/j.regsciurbeco.2023.103916) report a 4–6% reduction in average rents under Catalonia’s high-coverage policy. Their [short-run evidence](https://discovery.ucl.ac.uk/10181899/1/Martinez_final_manuscript_postprint_UB.pdf) did not detect a contraction in active rental stock. New supply decisions and an existing rental stock can take different amounts of time to change. The Catalan and San Francisco findings need not imply a contradiction.

[Autor, Palmer and Pathak (2014)](https://doi.org/10.1086/675536) studied the end of rent control in Cambridge, Massachusetts. They found property value effects extending to nearby never-controlled homes. A neighboring building may be affected even if its own lease is outside the law. Property prices, tenant payments and resident welfare answer different questions.

## Paper challenges for the comparison

- **No bite.** Under a hypothetical 3% renewal limit, a $1,000 rent with an owner offer of $990 stays at $990. A $1,080 offer could be limited to $1,030. The second example has a $50 gap only while that offer is relevant.
- **Vacancy.** Suppose an incumbent leaves before the next contract and a new household offers $1,100. A ceiling on the incumbent’s renewal alone cannot establish what the incoming household will pay. A ceiling that follows the home has a different effect.
- **Who is missing?** Suppose two incoming households paid $900 and $1,100 in the earlier comparison. In another scenario only the $900 applicant signs. Mean rent among successful applicants fell by $100 while the success rate fell by half. No one got a price cut in the observed pair.
- **Neutral setting.** With no restriction, the same external events should reproduce identical histories in both cities. Watching a different person must not change their offers or the city totals.
