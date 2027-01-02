# Should a city pay for better forecasts or for meals that arrive?

**Meal policy study · 2 January 2027 UTC.** In the [spending limit study](2027-01-02-checklimit-results.md#why-did-expected-meals-fall), a warning raised supplier income and reduced expected deliveries. This time the city can spend money. We freeze the following test, [assignment](../../research/mealpolicy_design.py), [analysis](../../research/mealpolicy_results.py) and [independent audit](../../research/verify_mealpolicy.py) before collecting local AI decisions.

## Primary question

Does a one-credit delivery bonus buy more meals than either a one-credit verification subsidy or no subsidy? Compare total expected meals delivered to the **same 256 households in markets 1–8 in credits**, conditional on the recorded choices and integrating over all possible payment paths. The bonus succeeds only if it strictly exceeds both alternatives. A transfer with no additional deliveries fails. Report both policies against no subsidy and against each other, the number of markets favoring each, and totals after omitting each market in turn. Treat a tie for first as inconclusive.

Markets 9–16 are a separate, disjoint replication set. Freeze them now and report them separately without tuning to either set. Repeat both panels with all amounts in whole hundredths of a credit. Call a subsidy’s lead robust here only if the same subsidy is strictly first in all four comparisons. The units share orders and outcomes. These are presentation checks over a designed set of markets, not four independent city trials.

## Three uses of the same budget

Each market contains one supplier and 32 single-meal orders for different households. The city has 12 credits for that queue. All three policies start from this balance. Families pay eight on delivery in every arm.

| Policy | City’s commitment while funded | Supplier’s net contract receipts before any private fee |
| --- | --- | --- |
| None | Keep the budget unspent | Three guaranteed or five on confirmation |
| Check | Pay one credit to the verifier when ordered, even on delivery failure | Three guaranteed or five on confirmation |
| Bonus | Pay one extra credit to the supplier only on delivery | Four guaranteed or six on confirmation |

For either subsidy, reserve one credit before the supplier decides if money remains. Release it immediately if the supplier declines verification under Check or the order fails under Bonus. Otherwise spend it once. No new funding, borrowing, carryover to another queue or dependence on the camera. After exhaustion the household faces exactly the unsubsidized offer, using the same answer. The supplier knows whether funding is available for the current order and optimizes only that sale. It sees no future orders. This deliberately omits strategic waiting, budget anticipation, price adjustments, competing suppliers and repeat relationships.

A guaranteed contract delivers one meal. A risky contract delivers one only if the buyer confirms. The family pays nothing on failure. The courier receives three on delivery. The shop keeps two on a guaranteed order and zero otherwise. The verifier receives one for each check. Unless Check is funded, the supplier pays that fee even on failure. A supplier may therefore lose one. Require **family payment + city spending = supplier net + courier pay + shop profit + verifier fee** on every path and in expectation. Keep fees distinct from public spending and report both the appropriation and the unused balance.

## Why a bonus can change the decision

If the probability of payment is p, compare three with 5p under None and Check. Risk is better above 60%. With a delivery bonus, compare four with 6p. Risk now needs a probability above two thirds. A buyer in between can gain a guaranteed meal even when the forecast stays the same. In market 6, order 6, the forecast is accurate and falls in this interval. Use this preselected illustration whatever the model chooses.

The city buys no new observations. A check independently recalculates the correct probability from the same twelve receipts and the actual market rule. For every possible offer collect three independent replies, whether to verify, which contract to take directly and which to take after a certified recalculation. Show expected receipts including any bonus and explicitly price the verification question. When choosing after a check, the fee is sunk. Use only the reached contract and charge once. Scores for other possibilities are counterfactuals. There is no additional model call when a balance changes without changing eligibility.

## Orders and accounting

Each buyer’s hidden confirmation rate starts equally likely to be 30% or 90%. It is fixed or switches with a 20% chance each night, including the last night. Conditional on that rate the daily outcomes are independent. The model sees twelve dated outcomes in chronological order and either a correct estimate or one computed under the other rule. It sees no accuracy label, hidden state or simulated draw. Recalculate the reported and certified payments with the policy-specific payoffs.

Enumerate all 4,096 twelve-day histories in F, P order. Group them by whether each of the fixed and changing forecasts exceeds 60%. Use seed 20270218 to shuffle each group. For each market, draw without replacement two histories from each group for every combination of actual market rule and report source. Shuffle those 32 orders, then shuffle eight copies of each option-order and letter pairing. Hold each household’s history, market, report, position, menu, labels and draw fixed across the three policies and both monetary units. Each household appears once per policy and unit. This balancing is a challenge set. It does not estimate how frequently poor information occurs.

- **Expected deliveries.** Carry the full probability distribution over the 13 treasury balances. At each balance use the eligible replies. For risky sales, integrate over confirmation and failure at the true conditional probability, independently across buyers. Update the balance distribution after each order. Compute totals with exact fractions. The ledger displays expectations to ten decimals.
- **Illustrative receipts.** For each order use the next uniform integer from 0 to 999,999 from the assignment generator. Risky orders succeed if this draw divided by one million is below the true probability. Run the treasury in sequence using these common draws. Report who gains and loses a meal, actual payments within this simulated path and when subsidies run out. Keep this finite replay separate from the primary expectation.

Report expected and simulated meals, checks, public spending, unused funds, supplier net, family payments, courier pay and shop profit. Count families with improved or reduced delivery probabilities separately from changed deliveries on the shared draw. Split meal changes between positions 1–16 and 17–32. Report public spending per additional meal relative to no subsidy only for positive gains. Compare the reached choices and funding after converting every amount to hundredths. A difference can propagate through earlier budget use.

## Execution and replay

Use the [pinned local settings](2027-01-01-trust.md#reproduction-and-limits) on one RTX 5090 with Cities II closed, loopback only and cloud disabled. Verify model digest and GPU placement before and after. Use one warm-up and a 20-second deadline, with no retries or substitution. Shuffle all 9,216 original questions with seed 20270219 and append 80 exact repeats. Exclude repeats from settlement, include them in usage and report agreement on choices and scores. Withhold conclusions for an incomplete run, failed account checks or changed model. Measure input and generated tokens, startup, batch time, timed calls, median and p95.

```sh
python3 -B research/mealpolicy_design.py --test --prepare mealpolicy.tsv
python3 -B research/mealpolicy_results.py --test
```

The ASCII schedule has 9,296 slots and SHA-256 `f6b44808de6d51fc8cbabe09e227350fa3b8a3d9408358e447730fe540985ed4`. The [standalone client](../../mod/CivicObserver/Tests/Transfer.cs) accepts that specific schedule. Use [its build command](../../mod/CivicObserver/Tests/Transfer.cmd) with the schedule and `--check` or an unused replies path. On a checkout without exports, run `python3 -B research/mealpolicy_design.py --ingest mealpolicy-replies.csv`. To replay the stored results use `python3 -B research/mealpolicy_results.py`.
