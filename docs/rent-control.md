# Demonstrate effects of rent control

Two residents are looking at the same apartment. One already lives there and has a lease coming up for renewal. The other is looking for a place to live. When a mayor changes the law, the first person may have a cheaper offer while the other never sees the apartment listed. How often does either thing happen? What else changes?

The politician's enactment is the intervention. The study asks what residents and property owners do afterward. A rent saving, a construction slowdown, a longer search or a change in support for the mayor each needs separate evidence.

## Run the live experiment

The [local experiment](../rent-control.html) uses the installed **nemotron-mini:latest** through Ollama on the same computer. With that model already available at `127.0.0.1:11434`, run `python3 serve_rent.py` from the project directory. The [small Python server](../serve_rent.py) uses the standard library and serves only this page. If the server is already running, open [the experiment on this Mac](http://127.0.0.1:8765/). Opening the HTML as a file does not provide the browser origin accepted by this Ollama installation.

For the completed comparison, see [the first live run](#what-happened-in-the-first-live-comparison) and [the turnover warning](#the-biggest-warning-is-turnover).

1. Choose a seed and press **Run both cities**. Expect thousands of local decisions. The first model load can take time. The view advances when both cities finish the same month.
2. **Pause** lets the current request finish. If the model is unavailable or returns an invalid choice, the run waits for **Retry choice**. There is no substitute decision. Reset, closing the tab or reloading discards the in-memory experiment. The server never stores a run.
3. Once the relevant months exist, compare **Before law** and **Signing**. Move the time control back and select **Find a difference**. Follow that household through both markets. **Latest** returns to the advancing comparison.
4. Select a month, actor type and city in the decision record. Open an entry to see the information provided, feasible options and returned selection. The model returns an action number. The experiment makes no claim about the model’s private reasoning.
5. Inspect **Checks**. Applicable tests use completed months. A pending check awaits data. A passing check verifies a property of the exercise, without validating the economy against real households.

## What happened in the first live comparison?

This private run used seed 1, local Nemotron Mini and [the housing experiment at d9f2f32](https://github.com/ericksoa/political-economy/blob/d9f2f32735faf7be3b8e81da247fb6756264bffe/rent-control.html). It followed the same opening households in two futures. The rule constrained the offer at renewal. It never prescribed a change in aggregate rents, movement, repairs or supply.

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

One hypothesis worth testing is that an agent facing a list of many possible moves gives too little weight to the single renewal option. Another is that a stated moving cost without a cash debit weakens the incentive to stay. Evidence that distinguishes these would include behavior under reordered equivalent options, moves at unchanged rents, and choices with equivalent housing quality. The observed turnover was left intact. Calibrating to a particular city or changing how decisions are made requires a separate human decision.

## How the market works

### Monthly order of events

This is a small synthetic market. On opening day, 99 households occupy 108 homes in three districts. Once a year, each lease comes up for renewal. The signing is a fixed intervention by fictional Mayor Lina Reyes at the start of month 25. No election or voter reaction is simulated.

| Stage | What is imposed | Where a live choice enters |
|---|---|---|
| Population and resources | Both cities have the same starting households and stocks. A seeded schedule gives them the same new households, earnings shocks, cost trends and site opportunities. | Residents cannot choose which external events happen to them. |
| Pricing and condition | A district reference price responds to vacancy, unmet local demand, trend and noise. A home's quality affects the range of rents an owner may ask. | At lease expiry or vacancy review the owner chooses among three asking prices. Below the condition threshold the owner can also choose an improvement at a quoted cost. The legal limit applies only to a continuing lease. |
| Construction | A site has a quoted capital cost, expected local income, recurring cost and a 12-month build time. | The builder starts one unit or passes. A later project keeps its own identity even if an earlier project is skipped in one future. |
| Tenure and search | An annual contract must fit the household's 40% income ceiling. The browser enforces availability and processes contenders in seeded order. | A tenant sees the affordable renewal if any, all currently affordable vacancies, moving costs, quality, location and an option to search without a lease. With no eligible offer, searching is the sole feasible state. |
| Settlement | Occupied contracts pay in full each month. Counts include every unmatched household. A vacancy offered to a replacement tenant has no incumbent ceiling. | The model cannot mint cash, allocate the same home twice or override a signed contract. |

The incoming renter's first price is a posted market offer. A unit released during the month may be rented to another household later in that month's queue. The incumbent's ceiling does not follow the home. Neither the tenant nor the owner can inspect the paired city's outcome.

### Reproducibility and interpretation

Each actor gets a bounded set of actions in a new local request. The choices are ordered by the seed. Where the actor, month, prompt and options are identical in both cities, one answer is reused for the pair. Otherwise the model sees each case independently. Keep the seed, model version and conditions fixed for a replay. Inference may still vary. Repeating a single history does not supply many independent cities.

The starting price references are $1,580, $1,130 and $1,350. They change monthly with a 0.265% drift, a vacancy response around 5.5%, a response to search demand and seeded disturbances. Monthly price movement is bounded between −1.2% and +1.5%. Owners can quote 95.5%, 100% or 104.5% of their quality-adjusted reference. A repair adds 12 condition points for an explicit quoted cost. Construction decisions compare a project with a 5.9% alternative. Annual earnings trend at 3.4% and costs at 3.2%, with household-specific income variation. These illustrative values are assumptions, not estimates.

These agents represent recurring roles with access to current state. They have no private long-term conversation history. Only the model selects among competing actions. Outcomes can depend strongly on the wording, ordering and range of those actions. A tenant choosing a costly move may reflect model behavior rather than a realistic preference. Rental receipts, maintenance costs and construction costs inform the exercise without establishing complete owner balance sheets. Moving costs enter the prompt only. There are no arrears, conversions to owner occupancy, out-migration, forced evictions or explicit homelessness outcomes. New lease medians can come from very small samples and should always be read with the count.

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
