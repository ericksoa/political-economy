# Do worker dividends cushion the loss of paid work?

**Private protocol v1 · 2026-12-30 · Accounting pilot.** Freeze this file and the [runner](../../mod/CivicObserver/Tests/Factorial.cs) in the same commit before opening results. Treat prior play, debugging and hand calculations as exploratory. Keep the original commit, date any amendment, explain what changed and identify results already seen. Report this pilot even if the answer is negative.

## The spending question remains open

Does granting dividend rights to the original worker households change the effect of allowing automation on their spending at local sellers? Follow the original cohort even after nonrenewal, relocation or a job change. The [purchase observations](../transaction-attribution.md) include promising debit and credit matches. A request target can differ from the final payee. We lack reliable seller attribution and locality across a complete cohort. Neither a cash change nor a permitted checkout identifies local spending.

A future [spending study](../experiment.md) needs a frozen city boundary, a common price base and four quarters of linked receipts. Count a payment once when the household debit is attributable to a settled purchase and the payee's local establishment is verified. Keep confirmed outside purchases separate. Report unlinked payments by count and value. Bound each cell from verified local spending to that amount plus all unresolved purchase payments. For the interaction below, minimize by using lower bounds for positive terms and upper bounds for negative terms, then reverse for the maximum. If missing amounts cannot be bounded, report spending as unidentified. Never record a missing household as zero spending.

## Separate preregistered endpoint

**Does the right to dividends raise the effect of allowing automation on the cash retained from this project per original worker household over four terms?** Both H0 and H1 work for the focal producer in term 1. Include them through term 4 even if neither gets another payment. No machine can operate in term 1. Terms have no assigned calendar duration. The outcome `y` is their combined settled wages plus their combined dividends divided by two. This equals their mean change in cash because this synthetic ledger permits no other household flows. It does not measure purchases, saving preferences, welfare or native income.

| Who receives producer A's dividends? | Machines unavailable | Investment permitted |
|---|---|---|
| The two wealthiest opening households, H3 at 75% and H2 at 25% | `investors_no_machines` | `investors_permitted` |
| First paid workers H0 and H1 at 50% each, permanently | `worker_share_no_machines` | `worker_share_permitted` |

Only the recipients of A's distributable earnings change under the grant. Neither workers nor investors pay for rights. There is no loan, control right or change in the investment rule. B receives the opposite charter in the mod but remains at the cash floor, ineligible, without contracts, machines or sales. Check its inactivity. The [paper example](../experiment.md#a-comparison-that-can-reveal-an-interaction) gives workers half of a fixed dividend. Here workers together receive the full distribution when granted rights.

Compute each matched block's difference in differences using the four descriptive cells.

    worker effect   = worker_share_permitted − worker_share_no_machines
    investor effect = investors_permitted − investors_no_machines
    interaction     = worker effect − investor effect

Predict a positive mean interaction if machine savings increase paid dividends enough to offset some lost pay. A nonpositive mean counts against this direction. An interval spanning zero leaves the direction unresolved. Call a positive result a cushion only when the investor effect is negative. Show both effects even when the interaction is zero. Include every permitted world, including nonbuyers. This tests availability under a fixed policy. Forced adoption and the effect among self-selected adopters are separate questions.

## Frozen inputs and decisions

Use 24 independently seeded synthetic worlds as matched blocks. For each block rebuild all four cells plus an identical `investors_no_machines_repeat` from scratch. The Windows .NET Framework `System.Random(20261230)` stream supplies two successive `Next()` values per block. Use the first seed for economic inputs, the second for a descending Fisher–Yates shuffle of all five runs. Record both and the one-based position. Reinitialize the economic stream in each run. Draw even for unused offers. No clock, game events or model decisions enter the ledger.

1. H0 through H3 open with 100, 100, 200 and 300 units. A draws uniformly from 3,080 to 3,400 by 20. The buyer draws enough above its 1,000 reserve to cover two, three or four full invoices with equal probability. B and the supplier each start at 1,000. All amounts are artificial test values within the mod's rules.
2. Each term draw five independent fair bits in order. Select H0 or H1 first, post 32 or 40, request an extra 8 or keep posted pay for H0 and H1 respectively (one bit each), then set the observed supply signal for both homes to ample or scarce. The bids are solo. A accepts each requested raise. Each available worker accepts and submits a scripted weak forecast. Settle actual reservations through `LaborMarket.Settle` and `LaborBook.Pay`. A machine takes the second opening and produces the mod's forecast from the two observations. These synthetic inputs describe no physical inventory.
3. The buyer pays 60 per report in one indivisible invoice when funded. Unpaid reports expire. Reconcile each term's reports to sold plus unsold, and sales to the buyer debit. Profit equals settled sales less payroll and depreciation. The mod limits distributions to half of positive profit, retained earnings and project cash. Round each recipient's share down, leaving the residue with A.
4. Only after closing and distributing, use `Production.NeedsDecision` to test eligibility. A permitted project needs positive sales, no unexpired machine and 24 of project cash. Opening company wealth cannot substitute for earnings. Through `Production.Choose`, invest only if two full service terms remain and the buyer still has at least one full invoice above reserve. Otherwise retain. Verify the supplier credit through `Production.Purchase`. Equipment first operates next term, depreciates by 12 each service term and expires after two. Record the purchase term separately from machine reports. There is no outside financing, salvage or cash injection.

## Verification and reporting

Run [Tests/Factorial.cmd](../../mod/CivicObserver/Tests/Factorial.cmd) on Windows from the mod directory. It uses the [labor test stand-ins](../../mod/CivicObserver/Tests/Labor.cs) with an inference dispatcher that throws. No game, save, model, prompt, GPU or paid service is needed. A new output directory defaults to `out\factorial`. To reproduce independently, pass a fresh directory such as `out\factorial-repeat` and compare output hashes. Keep outputs private.

| File | Expected data rows on success | What to inspect |
|---|---:|---|
| `runs.csv` | 120 | Baseline funding, run order, failure and reason, cumulative flows, distinct paid workers, paid contracts, purchase term (0 means none), closing cash for both household groups, primary `y` |
| `terms.csv` | 480 | Priority and offers, paid headcount, reports, machine forecast, sales, unsold reports, profit, margin (profit/sales, blank without sales), distributions, decision, asset and counterparty balances |
| `households.csv` | 1,920 | Original membership, rights and each term's opening cash, pay, dividend and closing cash. Trace H0 in block 1 across all four cells regardless of adoption. Report dispersion across both original workers and blocks. |
| `blocks.csv` | 24 | Failed run count, untreated drift flag, both effects and interaction. Cross-check against the household receipts independently. |

Check the fixed-dividend interaction first, `(250 − 270) − (200 − 220) = 0`. Require zero residual for total cash, every household's receipts, A's cash bridge and retained earnings including equipment, client payments and supplier credits. Compare all term and household rows between untreated copies, excluding position and condition. Report the number of divergent pairs. Never pool repeats as evidence. An unfunded invoice, absent investment or unrenewed contract is a valid outcome. A failed transfer, inconsistent ledger, drift, missing row or interrupted run invalidates the block. Retain failures and report coverage. Do not impute, reseed or replace. If any block is invalid, withhold the planned estimate and describe the failure before a dated revision.

Report the unweighted mean, sample standard deviation, range and signs of the 24 block interactions. Monte Carlo standard error is the sample deviation divided by √24. Use the approximate 95% interval of mean ± 2.069 standard errors. This describes variation under the chosen draw distribution only. Households, terms and contracts are dependent observations. The 24-block pilot bounds work at 480 short term closes with zero model calls. It estimates variance and cost for planning. There is no prior variance estimate or power claim. Before a larger test, set a meaningful half-width, use the pilot deviation and measured cost to size fresh blocks, and freeze those choices separately.

| Claim | Evidence boundary |
|---|---|
| Engine event | None in this pilot. The earlier live checkout observations cannot supply these outcomes. |
| Mod rule | Actual payroll, capital accounting, eligibility and transfer code applied to synthetic accounts. |
| Simulated outcome | Paid report contracts, machine forecasts, cash and dividends under the fixed scripts. No native hiring, layoffs, stock movements, purchases or votes measured. |
| External validity | Untested. Use [validation](../validation.md) to separate calibration from held-out hiring, separation and earnings evidence before claiming human realism. |

Attach the frozen commit, test executable and CSV hashes, OS and runtime, launch command, elapsed cost, seed and order records, failed decisions, receipts and deviations to the private result. Save, game build, model and prompt revisions are inapplicable here. Link the result to [#6](https://github.com/ericksoa/political-economy/issues/6). The next independent check is an exact replay into a fresh directory. Verified local settlement in [#9](https://github.com/ericksoa/political-economy/issues/9) and a separately frozen cohort plan in [#4](https://github.com/ericksoa/political-economy/issues/4) precede a spending claim.
