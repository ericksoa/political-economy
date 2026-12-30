# Can the model reproduce hiring, separations and earnings?

**Proposed historical test · 2026-12-30.** Can a model fitted to earlier private manufacturing jobs in King County reproduce later labor flows there and transfer to Los Angeles County? This extends the [validation plan](validation.md) for [issue 4](https://github.com/ericksoa/political-economy/issues/4).

The [R2026Q4 coverage check](qwi-coverage.md) found one row for each of the 30 proposed county-quarters. All 150 indicator flags were `1` (OK). Indicator values remain unexamined, so we still need to verify positive denominators. No model has been fitted or scored against these data.

## What counts as a job?

The [labor pilot](labor-market.md) settled seven forecast reports for 252 units. These are supplemental payments. Count offers, refusals, renewals, completed reports and paid amounts in their own ledger. A machine replacing a report leaves the native employee's job status unresolved. Exclude report pay, civic payments, invoices and dividends from ordinary payroll.

First follow one native worker read-only. Match the worker's employer to its employee roster and workplace before and after a pay cycle. Record the shift if available, income attributable to this job, other household flows and any changes to both records. A payroll total, shift assignment or household balance change alone cannot establish that person's earnings. Keep missing observations unknown. A reload or a lost worker identifier cannot establish separation.

For a county comparison, require persistent worker and employer identities, a workplace and industry mapping, complete ordinary earnings histories and a documented conversion to calendar quarters and nominal US dollars. Include commuters at the workplace. Count simultaneous jobs with different employers separately. Report coverage of workers and establishments. The two selected firms and 20 households cannot stand in for a county. Withhold each comparison that lacks its required data.

## Build the same measures on both sides

Use the Census Bureau's [QWI definitions](https://lehd.ces.census.gov/doc/QWI_101.pdf), [field dictionary](https://lehd.ces.census.gov/data/schema/V4.14.0/variables_qwi.csv) and [quarter requirements](https://lehd.ces.census.gov/data/schema/V4.14.0/lags_qwi.csv). For each worker and employer, establish positive reported earnings in each quarter before grouping by workplace. Verify continuity across establishment moves.

| Quarterly Workforce Indicator | Simulated counterpart for quarter t |
|---|---|
| `EmpTotal` | Count jobs with positive earnings in t. |
| `HirA` | Count those jobs with no earnings at that employer in t−1. Includes recalls. |
| `Sep` | Count those jobs with no earnings at that employer in t+1. The reason for leaving is unknown. |
| `EmpS` | Count jobs with positive earnings at that employer in t−1, t and t+1. |
| `EarnS` | Sum quarter t earnings for those stable jobs and divide by `3 × EmpS`. This is mean monthly earnings in dollars, including part-time work. Hours remain unobserved. |

**Hand check.** One job pays $900, $1,200 and $900 in successive quarters. A second pays only $300 in the middle quarter. The middle quarter has two jobs, one hire, one separation, one stable job and $400 in average monthly stable earnings. If the last quarter is missing, only the two jobs and the hire are identified.

## Reproduce the extract

Use US Census Bureau QWI release **R2026Q4**, schema **V4.14.0**. The all-firm series `QWI_F` ends in 2026 Q1 in both [Washington](https://lehd.ces.census.gov/data/qwi/R2026Q4/wa/version_qwi.txt) and [California](https://lehd.ces.census.gov/data/qwi/R2026Q4/ca/version_qwi.txt). Series end dates do not guarantee that measures needing a later quarter are available.

1. Use the [recorded archives, hashes and reproduction steps](qwi-coverage.md#reproduce-the-check) to check row keys and flags before opening outcomes. Record retrieval date, version lines, file hashes, row counts and filters. Retain this vintage for reproduction. Document any replacement as a new analysis.
2. Match `periodicity=Q`, `seasonadj=U`, `geo_level=C`, `ind_level=S`, `industry=31-33`, `ownercode=A05`, `sex=0` and `agegrp=A00` for unadjusted private manufacturing, all sexes, ages 14–99. Preserve five-digit workplace codes as text, [King 53033](https://lehd.ces.census.gov/data/schema/V4.14.0/label_geography_wa.csv) and [Los Angeles 06037](https://lehd.ces.census.gov/data/schema/V4.14.0/label_geography_ca.csv). Require one row per county, year and quarter. Never add state rows or demographic subtotals.
3. Keep [status flags](https://lehd.ces.census.gov/data/schema/V4.14.0/label_flags.csv) for each measure and denominator, including `sEmpTotal`, `sHirA`, `sSep`, `sEmpS` and `sEarnS`. For the primary analysis accept 1, 6 and 10. Report unavailable (−2, −1), withheld (5, 11), significantly distorted (7, 9, 12), unknown flags, absent rows and zero denominators separately. Omit affected comparisons and report coverage. Never substitute zero or recover withheld cells by differencing county and state totals. Even published values contain disclosure protection noise.

## Freeze before opening outcomes

| Stage | Data allowed |
|---|---|
| Calibration | King County, 2019 Q1 through 2022 Q2. Start the simulated history in 2018 Q4 to classify the first hires. Fit hiring, exit and pay rules, currency conversion and initial conditions here only. Include pandemic quarters and disclose their influence. |
| Boundary | Leave 2022 Q3 and Q4 unscored. The last training measure can use Q3 earnings. The first test measure can use Q4 earnings. These windows share no quarter. |
| Later period | King County, 2023 Q1 through 2024 Q4. Simulate continuously from frozen starting conditions through 2025 Q1 to resolve the last separations and stable jobs. |
| Geographic transfer | Los Angeles County, the same eight test quarters. Apply the frozen model and baseline without local fitting. Exclude California and linked regional aggregates from training, prompts, memory and parameter selection. Report this comparison separately. |

Use **separations per 100 active jobs** (`100 × Sep / EmpTotal`) as the primary outcome. Also score hires per 100 (`100 × HirA / EmpTotal`) and `EarnS`. These two shares are study definitions. Retain the underlying counts. Compute ratios separately for each simulated run and the Census data.

Before scoring, freeze the commit, inputs, calendar, seed list, repeat count, tolerances and exclusions. Compare the mean prediction across independent runs with the last available King calibration value for the same calendar quarter, repeated each year. Report both methods' mean absolute errors on identical cells in percentage points and dollars, signed quarterly errors, missing quarters and uncertainty across runs. Never treat neighboring quarters or workers as independent replications. If the model fails to beat persistence or exceeds the frozen error tolerance, withhold a predictive claim for that endpoint.

This revised release permits a historical comparison. Real-time forecasting would require information available on each forecast date and a fresh prospective test. Once opened for tuning, a test becomes development data. Even good aggregate fit cannot establish individual realism, automation-driven layoffs or the [effect of dividend rights on household spending](experiment.md).
