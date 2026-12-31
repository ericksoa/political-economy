# Who ate more when the shops kept hiring?

**31 December 2026 UTC · Jobs pilot v1.** Two of the four households lost work when the shops chose staffing. Posting all affordable jobs kept those two employed. In the main setting they bought **nine more meals each** over the next 24 days. Neither of the other homes gained or lost a meal in total.

[Study design](2026-12-31-jobs.md) · [Frozen implementation](https://github.com/ericksoa/political-economy/tree/78366b2c190e02e06f088419c8fbf5e873569eaa/mod/CivicObserver) · [Interrupted launch and retry](2026-12-31-jobs-amendment.md) · [Run the panel](../../mod/CivicObserver/README.md#jobs-and-unemployment)

## The comparison

The [previous experiment](2026-12-31-wealth-results.md) gave each home income every term. Here, the only earned income is a negotiated wage paid once from the shop's till. An unemployed home can spend savings or borrow if eligible. A paid worker also increases the shop's daily receiving limit. Changing hiring can therefore affect both purchasing power and the movement of food.

In setting A all paths shared an eight-day opening with four workers, 152 credits of payroll and 30 meals. Then each employer could choose up to two affordable positions under **Hiring**. **Max slots** required it to post every affordable position. Workers could still decline. Both paths used manual equipment. These are the predeclared results for terms 2–4, out of 96 possible meals per path.

| Setting | Hiring | Max slots | Difference | Optional machine | Forced machine |
| --- | ---: | ---: | ---: | ---: | ---: |
| A | 30 | 48 | +18 | 27 | 27 |
| B | 32 | 57 | +25 | 30 | 30 |
| C | 28 | 52 | +24 | 28 | 28 |
| Queue | 28 | 43 | +15 | 28 | 28 |
| Labels | 30 | 48 | +18 | 29 | 29 |
| Repeat A | 30 | 48 | +18 | 27 | 27 |

The prediction held in all five distinct settings. B and C rotate menus, Queue shifts priority by two homes, and Labels swaps the shopping action names. A fresh repeat matched every A choice and economic record, excluding the run number and elapsed times. These are dependent sensitivity checks on a single model. There is no population confidence interval.

| A, terms 2–4 | Hiring | Max slots | Optional | Forced |
| --- | ---: | ---: | ---: | ---: |
| Paid contracts out of 12 | 6 | 12 | 6 | 6 |
| Lost renewals | 2 | 0 | 2 | 2 |
| Wages paid | 152 | 296 | 152 | 152 |
| Machine spending | 0 | 0 | 48 | 48 |
| Rations received | 33 | 47 | 29 | 29 |
| Posted prices of 4 / 6 / 8, shop-days | 9 / 22 / 17 | 3 / 20 / 25 | 1 / 21 / 26 | 1 / 21 / 26 |
| Household spending | 182 | 318 | 192 | 192 |
| Meals by term | 15 / 6 / 9 | 18 / 17 / 13 | 11 / 10 / 6 | 11 / 10 / 6 |
| Meals by home, 1 through 4 | 2 / 11 / 14 / 3 | 11 / 11 / 14 / 12 | 2 / 10 / 12 / 3 | 2 / 10 / 12 / 3 |
| New advances | 7 | 7 | 6 | 6 |
| Defaults / credits written off | 2 / 10 | 0 / 0 | 2 / 16 | 2 / 16 |
| Debt still due at end | 18 | 27 | 18 | 18 |
| Closing shop / warehouse stock | 5 / 63 | 1 / 49 | 4 / 67 | 4 / 67 |
| Closing warehouse cash | 183 | 225 | 219 | 219 |

Across all 32 days, A served 60 meals under Hiring and 78 under Max slots. The first path closed with 68 unsold rations, the second with 50. Each accounts for 128 units including the opening stock and three outside shipments. The model allows a missed meal even if a ration remains upstream or a household waits. It does not model malnutrition.

## One lost renewal and one successful counteroffer

| Home 1 in Hiring, A | Wage | Meals | Closing cash | Still due | Repaid | Written off |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 · North | 40 | 7 | 2 | 0 | 0 | 0 |
| 2 · No renewal slot | 0 | 1 | 6 | 9 | 0 | 0 |
| 3 · No job | 0 | 0 | 0 | 0 | 6 | 3 |
| 4 · No job | 0 | 1 | 0 | 9 | 0 | 0 |

Home 1 began with eight credits. North offered no renewal in term 2. After waiting on seven loan offers, the household borrowed eight on day eight and bought a ration at South for four. The bank collected the remaining six at the next opening, wrote off three and barred borrowing for that term. The home voted for no tax at every election, including the one after its term without a meal. The last nine remain due. We observed no fifth repayment.

Home 3 kept its role at South. In term 2 it countered an offer of 24, the employer agreed to 32 and the till paid 32 once. Counting each common opening once per series, 152 of 204 negotiations ended in immediate acceptance. Employers matched 49 of 52 counters. One employer held its offer by choice and two could not fund a raise. All three workers accepted the original offers. No worker walked away in these runs. Refusal and rehiring were exercised separately in [scripted checks](../../mod/CivicObserver/JobsChecks.cs).

## What the model repeatedly chose

- **Hiring.** All 108 discretionary staffing choices posted one job. In 104 cases two were affordable. Four choices were between zero and one. Every cut occurred in term 2 and none of those workers regained employment on that path. Under the rule for renewing workers, priority helps determine who loses the job.
- **Equipment.** Managers bought a machine on all 12 voluntary opportunities. Optional and Forced matched on hiring, pay, ballots, household accounts and daily trading in every setting. Each machine raised a one-worker shop's receiving limit from two to three per day. The dock still restricted the pair to one delivery on days 4 and 5 of term 2. The same job cuts occurred without equipment. We cannot attribute the cuts to automation or estimate what a reluctant investor would do.
- **Politics.** No tax won every election. Of 312 distinct ballot calls, 310 chose no tax and two chose targeting. Taxes and subsidies stayed at zero. No change of government, assistance effect or reason for voting can be inferred from these outcomes.
- **Credit.** Across 78 market terms counting the six opening terms once each, there were 204 paid contracts, 36 cuts and 36 later defaults by those displaced homes. Recoveries on default were partial in 22 cases and zero in 14. There were 147 distinct advances. Counting each branch in full gives 150, because a loan in C's common opening belongs to all four paths. The full books reconcile 150 claims of nine each to 612 collected, 270 written off and 468 due on 52 outstanding claims.

## How to reproduce the measurements

From the root of the repository, run these commands with Python 3. The saved records need no model or game.

```sh
python3 -B research/verify_jobs.py --test
python3 -B research/jobs_results.py
```

The [independent checker](../../research/verify_jobs.py) reconstructs the decisions, contracts, votes, inventories, household purchases and money flows. It verified 864 days including 96 practice days, 3,072 evaluated household-days, 384 recorded ballots and 276 negotiation rows. It rejected 177 deliberately corrupted exports. The [summary](../../research/jobs_results.py) also matches payroll to accepted wages, seller receipts to spending plus aid, shop cash to sales less outflows and bank claims to amounts resolved or outstanding.

- Runs 1–6 follow the first table. The four paths are `jobs`, `full`, `invest` and `forced` for Hiring, Max slots, Optional and Forced respectively. Term 0 is practice. Household indices 0–3 correspond to displayed homes 1–4. Join by run, term and path, then home or shop. A call number is local to its run. Count repeated calls only once for inference.
- [Choices](../../research/jobs-choices.csv) give the available labels, selected action, time and usage. [Votes](../../research/jobs-votes.csv) record each ballot. [Negotiations](../../research/jobs-talks.csv) give the offer, reply, employer response and any final acceptance. [Workers](../../research/jobs-workers.csv) show wages, cuts, recoveries, losses and tax. [Shops](../../research/jobs-firms.csv) show slots, contracts, equipment, capacity and payroll. In the [daily ledger](../../research/jobs-days.csv), each home field contains first choice, retry, seller, spending, meals, cash, aid, loan choice, advance and debt. The warehouse field counts stock and wholesale counts cash including machinery receipts.

## Run record

All the model choices came from local Nemotron 3.5 Decision 8B NVFP4 on an RTX 5090 with Windows 11 and cloud-disabled Ollama 0.40.26. The model digest was `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. The [C# study](../../mod/CivicObserver/JobsStudy.cs) sets the roles, rules and prompts. Menu and queue rotations follow the fixed run schedule. There was no random assignment of people or treatment.

| Evidence | What we checked |
| --- | --- |
| Build and rehearsal | All 133 checked source and command files matched. The Windows build passed 4,321 checks and the earlier rehearsals. SHA-256 of the installed DLL was `49571362407CDCE4BC477D9EE96EAE094B63008AB651D8646ADF2052E29D1959`. The [standalone runner](../../mod/CivicObserver/Tests/Jobs.cmd) was `1B2D5FBB5E878A46E139CCA4B50340B8F25110E113C9D97EF56D8F97815592EB`. |
| Six standalone series | 191.664 seconds, including practice. 6,929 fresh calls and 1,836 reuses. Median and p95 call times were 27 and 32 ms. Total input was 2,447,832 tokens, largest input 432, generated output zero. No invalid or expired decisions. |
| Interrupted first launch | A five-minute limit on the temporary launcher task ended the service before the panel could get a first answer. Zero completed calls or markets. We discarded the load and [recorded a single retry](https://github.com/ericksoa/political-economy/blob/df0de6abb40c1dcd7b86f8bcc7278b3e57754de7/docs/studies/2026-12-31-jobs-amendment.md) with a longer launcher window. We retained all six standalone series. |
| Fresh panel check of A | All 16 term and path views agreed with the standalone staffing, payroll, meals, household debts, losses and bank balances. The panel counted 1,143 calls and 306 reuses before and after browsing, 404,978 input tokens, zero generated and zero invalid replies. Median and p95 were 48 and 53 ms for the last 512 calls, excluding queue time. This compares displayed outcomes. The panel does not export a second full decision trace. |
| Native observation | The pinned household balance stayed at 2,684 and the simulation stayed paused at frame 28,506,946. We discarded the load without saving. All six original save files matched their backup hashes, autosave returned to five minutes and two slots, and the game and model service exited. The captures and save files remain private. |

## Where the result stops

This is a four-household economy inside Civic Observer. It uses a short wage menu, gives incumbents priority, models one earner per household and omits other living expenses and unemployment insurance. The same model plays every role. Uniform staffing and voting decisions limit the behavior we can study. No native employee changed jobs, no game account paid these wages and no human behavior has been validated.

The warehouse takes three credits per ration and keeps every equipment payment. It never spends its receipts. In A it ended with **183 of 376 credits** under Hiring and **225 of 376** under Max slots. Falling consumption may partly reflect the way we remove cash from circulation. The next test should compare that rule with paid upstream work and separately vary who receives any distributable surplus. Keep outside food, wages, production costs and dividends visible in the accounts.
