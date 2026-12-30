# How to tell whether the simulated economy is credible

When a factory automates, does giving workers a share of the profits cushion the drop in local spending? Does the resulting change in revenue affect public services, turnout and the next policy vote? Each link needs its own evidence. Five million simulated residents can give a precise answer to a question about this model while leaving the real-world answer uncertain.

## Separate the effects

In [the factory example](factory.md), paid hours fall from 80 to 60 at $5 an hour. Workers lose $100 in wages. Branch D redirects $50 of dividends from outside owners to worker households, replacing half the lost wages. Branch R pays $60 from the treasury instead. A separate hypothetical combination of both measures would bring the change in worker income to **+$10** before taxes and purchases. That combination lies outside the four tested cases. What households spend, who buys cheaper goods and how voters react remain open questions.

Compare otherwise identical runs with and without automation, each under concentrated and shared ownership. Hold the dividend rule fixed within each ownership regime. Compare the automation effect under shared ownership with its effect under concentrated ownership. This difference measures how much ownership changes the response to automation. State how workers acquired their stake and who financed it. A required buy-in could reverse a short-run spending gain.

For a concrete test, measure the change in inflation-adjusted local purchases per initially exposed worker household over four quarters, including households that later lose work or move away. Define which purchases count as local before inspecting results. Track consumer savings on the cheaper product separately. Compare fixed policy with a vote that can trigger relief, then compare payment and no-payment scenarios under the same prior conditions. This separates electoral selection from the effect of receiving money.

The [proposed QWI labor test](labor-validation.md) defines jobs, hires, separations and earnings and reserves a second county for evaluation. The [coverage check](qwi-coverage.md) found one matching row in each of 30 county-quarters. All 150 status flags were marked OK. We have yet to inspect indicator values, verify positive denominators or test predictive accuracy.

The [paired behavior audit](studies/2026-12-30-results.md) tests presentation sensitivity. It does not calibrate behavior to real households.

## Candidate public benchmarks

These US examples illustrate what can be checked at each geographic scale. A study would still need a defined jurisdiction, period and population. The sources below do not jointly observe the same households.

| Question | Evidence and limits |
| --- | --- |
| How common is displacement? | The [Census Annual Business Survey](https://www.census.gov/library/stories/2025/09/technology-impact.html) reports employer responses by technology for 2020–22. Among robotics users, 9.5% reported increased headcount and 8.1% reported a decrease. Census found no statistically significant difference. Compare shares of employers. Fewer paid hours can coexist with unchanged headcount. |
| Who loses income and who owns assets? | [Quarterly Workforce Indicators](https://www.census.gov/data/developers/data-sets/qwi.html) cover jobs, hires, separations and earnings by county and industry. Count jobs at workplaces and account for commuters. The [Federal Reserve Survey of Consumer Finances](https://www.federalreserve.gov/econres/scfindex.htm) measures family assets, debts and business equity nationally. Use survey weights, replicate weights and all five imputations. Local ownership of a particular firm remains unknown. |
| Where does spending change? | [BEA personal consumption expenditures](https://www.bea.gov/data/consumer-spending/state) provide annual state totals by category. Compare like price bases and geographic coverage. Resident consumption includes purchases outside the city and spending on residents’ behalf. A city merchant’s receipts require separate evidence. |
| What did governments collect and spend? | [Census government finance files](https://www.census.gov/data/datasets/2024/econ/local/public-use-datasets.html) report amounts by government unit and item for the annual sample. Check fiscal years, transfers between governments and which services a school district or county funds separately. |
| Who voted? | The [Election Assistance Commission](https://www.eac.gov/research-and-data/studies-and-reports) publishes election jurisdiction returns on participation and administration. [Census voting tables](https://www.census.gov/data/tables/time-series/demo/voting-and-registration/p20-590.html) report survey estimates by demographic group. Compare a ballot measure with certified local results and obtain the enacted text and disbursements separately. Aggregate returns cannot reveal how displaced individuals voted. |

### Two tests with observable targets

**Turnout.** [Census reports](https://www.census.gov/newsroom/press-releases/2025/2024-presidential-election-voting-registration-tables.html) that 65.3% of the US citizen voting-age population reported voting in November 2024. A hypothetical run representing that national survey population with 2,040,000 voters among 3,000,000 voting-age citizens yields 68.0%, an error of **+2.7 percentage points**. Compare survey and simulation uncertainty before judging fit. Using registered voters as the denominator or scoring a single city against this national figure would invalidate the comparison.

**Policy.** [Seattle’s payroll expense tax](https://www.seattle.gov/city-finance/business-taxes-and-licenses/seattle-taxes/payroll-expense-tax) used a 2020 Seattle payroll threshold of $7 million and a 2021 compensation threshold of $150,000 for its 2021 tax year. Test firms immediately above, at and below each threshold with exemptions held constant. Compare a historical replay against [annual financial reports](https://www.seattle.gov/city-finance/financial-and-audit-reports/annual-financial-reports/annual-comprehensive-financial-report), distinguishing liability, collection dates and [budget appropriations](https://www.seattle.gov/city-budget-office/budget-archives). A correct liability calculation leaves behavioral responses to taxation untested.

## Protect the historical test

Before fitting, record the primary outcome, comparison group, forecast horizon, minimum meaningful effect, acceptable error and reasons to exclude observations. Calibrate initial distributions and transitions on earlier periods. Reserve later periods and entire comparable regions for evaluation. Keep households, firms and tightly linked commuting areas together across splits. Compare against persistence, regional trends and a simple response to disposable income. Report errors by income group and region alongside population-weighted averages.

Use information available as of each forecast date. Revised statistics, future election results, end-of-period population weights and agent memories can leak outcomes. A language model may recognize a historical episode from training. Repeat with masked dates and place names, and reserve a prospective test for claims about forecasting. After tuning on a failed holdout, label it development evidence and reserve a fresh test.

Automation often follows rising demand or labor shortages. Credit conditions, industry decline, migration and campaign spending can move several outcomes together. Check pre-existing trends, anticipation, spillovers into supplier regions and placebo dates. Compare exposed areas with plausibly comparable lower-exposure areas. If adoption timing lacks credible independent variation, describe historical associations and simulated counterfactuals separately.

## Replication and reasons to reject a claim

Pair runs using the same starting population and external shocks. Repeat across independent starting populations and random draws. Report the mean paired effect, its Monte Carlo standard error and the distribution of outcomes. Vary ownership concentration, dividend timing, household saving, migration and turnout assumptions separately. Show when the sign flips. Treat cities or independent runs as units of replication where shocks are shared.

Reject a run if dividends appear without a payer, inventories fail to reconcile or relief reaches recipients before authorization without an explicit advance. Withdraw a predictive claim if it fails the predeclared error bound or consistently loses to a simpler baseline on unseen data. If several plausible calibrations fit history equally well and predict opposite election outcomes, report the direction as unresolved.

Record release dates, revisions, units, exclusions, weights, assumptions, model versions, prompts, random seeds and deviations from the study plan. Check each release’s terms, attribution, redistribution rights and disclosure restrictions before reuse. Preserve suppression flags and avoid attempts to identify real people. For the city view and portal, label featured households as simulated and show how common their trajectories were across the full study population.

## Two possible historical rehearsals

These settings can test individual links before attempting the full automation hypothesis. The [Census coverage check](qwi-coverage.md) applies only to private manufacturing in the specified quarters. Other industries, including motion pictures, and the budget and election sources still need checks for coverage and suppression. Review data quality and access terms before using any source.

| Candidate, 2019–24 | What a researcher could compare | Where the inference stops |
|---|---|---|
| King County, Washington | Compare employment and earnings by industry in [Washington QWI](https://lehd.ces.census.gov/data/qwi/latest_release/wa/), planned spending across [county budget periods](https://kingcounty.gov/en/dept/executive/governance-leadership/budget-grants/budget) and participation in the [November 2024 results](https://kingcounty.gov/en/dept/elections/results/2024/november-general). The Seattle tax example can separately test a city rule. | County workers are not all Seattle taxpayers. The pandemic and remote work changed demand, workplace reporting and mobility. A county budget cannot establish what Seattle spent. |
| Los Angeles County, California | Examine employment around 2023 work stoppages in motion picture and sound recording industries, subject to availability in [California QWI](https://lehd.ces.census.gov/data/qwi/latest_release/ca/). Compare [adopted budgets](https://ceo.lacounty.gov/budget-archives/), [audited finances](https://auditor.lacounty.gov/annual-comprehensive-financial-report/) and [certified election results](https://www.lavote.gov/home/voting-elections/current-elections/election-results/past-election-results). | Industry totals include other productions, miss many contractors and do not identify households. A temporary stoppage differs from permanent displacement. |

Neither collection identifies who owned the plant or links dividends to a person's vote. A first study could restrict its claim to the adjustment of hours, hiring or public revenue where measured. A stronger ownership study would need independent evidence of exposure and ownership rights. [Issue 4](https://github.com/ericksoa/political-economy/issues/4) tracks the human choice of setting and the pre-analysis plan.
