# What gets more meals delivered?

**Meal policy study · 2 January 2027 UTC.** A city had 96 credits across eight markets. Paying suppliers one extra credit when a meal arrived produced **3.67 additional expected deliveries** across 256 orders. Paying for suppliers to check forecasts produced **1.77**. The same budget bought about twice the improvement with delivery bonuses.

| Policy | Meals | Change | Checks bought | Spent | Left | Credits per extra meal |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| No subsidy | 215.55 | 0.00 | 102.00 | 0.00 | 96.00 | — |
| Forecast checks | 217.32 | +1.77 | 160.00 | 96.00 | 0.00 | 54.24 |
| Delivery bonus | 219.22 | +3.67 | 92.30 | 96.00 | 0.00 | 26.14 |

The bonus passed the [test we set before the run](2027-01-02-mealpolicy.md#primary-question). It beat both alternatives in the first eight markets and eight held-out markets, in credits and in hundredths. The margin over subsidized checks ranged from **0.38 to 3.74 meals per 256 orders**. Removing one market reversed the narrowest lead.

The distribution matters. In the first eight markets almost the entire expected gain went to the first 16 families in each 32-household queue. Four households had a lower delivery probability under the bonus than with no subsidy.

This was a local Nemotron 3.5 Decision 8B experiment on fictional orders outside Cities II. The model made choices. We computed probabilities from the specified market rules and settled the accounts in a simulation. These results do not estimate effects on real families.

![Expected additional meals and public spending under the two subsidies across both groups of markets and both ways of writing prices](mealpolicy.svg)

## Two families in market 6

### Order 6 got a delivery

We [picked this order before collecting answers](2027-01-02-mealpolicy.md#why-a-bonus-can-change-the-decision). The buyer’s chance of confirming was **64.63%**, and the original report was accurate. With no bonus the risky order was worth 3.23 credits in expectation, a little better than three guaranteed. The delivery bonus made the guaranteed order worth four and the risky one 3.88.

The supplier chose the risky order when the city paid for a forecast check. That check confirmed the existing numbers. With a delivery bonus the supplier skipped the check and chose the guaranteed order. The two programs each spent one public credit on this family in the shared replay.

| Policy | Opening | Check call | Contract call | Delivered | City pays | Closing | Supplier net |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| No subsidy | 12 | buy #5193 | risk #3737 | 0 | 0 | 12 | -1 |
| Forecast checks | 7 | buy #5147 | risk #588 | 0 | 1 | 6 | 0 |
| Delivery bonus | 7 | skip #97 | sure #8110 | 1 | 1 | 6 | 4 |

The draw was 0.705673, above the buyer’s confirmation probability of 0.646345. Both risky orders failed. The guaranteed order delivered. The unsubsidized supplier had paid for verification and lost one credit. The city-funded check covered that fee, leaving the supplier with zero. In the bonus case the family paid eight and the city paid one. Four went to the supplier, three to the courier and two to the shop.

### Order 10 lost a delivery

Four places later the result went the other way. The report said the buyer would confirm about 74% of the time. Its true probability under the changing market rule was 50.43%. With either no subsidy or a funded check, the supplier verified the report and took the guarantee. With the bonus it skipped verification and risked the sale. The buyer failed to confirm. The city released the reserved credit, leaving five in the treasury, and the family missed the meal.

The two offers illustrate why the total matters. Market 6 had **0.66 fewer expected meals** with bonuses than with funded checks, despite the gain for order 6. Inspect [the reached choices](../../research/mealpolicy-ledger.csv) or run the trace below with `--order 6` and `--order 10`.

```sh
python3 -B research/mealpolicy_results.py --market 6 --order 10 --prompts
```

## What changed for the supplier?

A family pays eight credits if its meal arrives. The supplier chooses between a guaranteed sale and a risky order that pays only if a buyer confirms. There are 32 families in each queue. The city has 12 credits per queue.

| Offer while funds last | Guaranteed payment | Risky payment on success | Who pays the one-credit check fee? |
| --- | ---: | ---: | --- |
| No subsidy | 3 | 5 | Supplier |
| Forecast checks | 3 | 5 | City |
| Delivery bonus | 4 | 6 | Supplier |

A forecast check can correct bad advice without changing what a contract pays. A delivery bonus changes the comparison even if everyone already has the right forecast. The risky order needs a payment chance above 60% to beat three guaranteed credits. To beat four with a possible six, it needs more than two thirds.

The city reserves one credit before each eligible order. A declined check releases it. A delivery bonus goes to the supplier only if the meal arrives, so a failed delivery frees the money for the next family. An ordered check costs the city one even if the transaction later fails. After exhaustion, the supplier gets the same offer and uses the same decisions as in the unsubsidized case.

We asked for the decision to check, the direct contract and the contract after verification separately under each offer. The supplier sees the current incentives and optimizes one sale. It cannot see future buyers, the queue’s remaining budget or the hidden draw. Only the reached choices enter the accounts. All three policies use the same order of households.

### Two ways of counting a meal

**Expected meals** are the primary outcome. A guaranteed sale delivers one. A risky order delivers with the buyer’s true conditional probability. A delivery can also use up the last public credit. We therefore keep the probability of each possible balance after every sale, from zero to twelve. The next family’s delivery chance includes the possibility that funding has run out. We use exact fractions before rounding.

**Illustrative deliveries** follow one preassigned draw per household, shared across policies and monetary units. This lets us trace an actual sequence of simulated receipts and identify which households gained or lost a meal on that path. A single path can disagree with the expected ranking.

## Did the lead repeat?

Every row below represents 256 household orders. The first eight markets in credits form the primary comparison. The next eight contain disjoint histories. The last two rows re-express the same orders and fees in hundredths. They test sensitivity to presentation. Differences use unrounded totals.

| Markets and units | No subsidy | Checks | Bonus | Checks vs none | Bonus vs none | Bonus vs checks |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| First eight markets | 215.55 | 217.32 | 219.22 | +1.77 | +3.67 | +1.90 |
| Next eight markets | 216.60 | 217.75 | 221.17 | +1.15 | +4.57 | +3.42 |
| First eight in hundredths | 215.23 | 218.87 | 219.25 | +3.63 | +4.02 | +0.38 |
| Next eight in hundredths | 214.76 | 216.74 | 220.49 | +1.98 | +5.72 | +3.74 |

“Funded offers” counts orders for which the treasury could reserve a credit, including those where the credit came back. The city spent the full 96 credits under each subsidy in all four comparisons. A program can reach more than 96 offers because a released credit is available again. Cost per additional meal divides actual expected spending by the improvement over no subsidy.

| Markets and units | Policy | Spent | Left | Credits per extra meal | Funded offers |
| --- | --- | ---: | ---: | ---: | ---: |
| First eight markets | Forecast checks | 96.00 | 0.00 | 54.24 | 103.00 |
| First eight markets | Delivery bonus | 96.00 | 0.00 | 26.14 | 108.31 |
| Next eight markets | Forecast checks | 96.00 | 0.00 | 83.64 | 104.00 |
| Next eight markets | Delivery bonus | 96.00 | 0.00 | 21.00 | 106.71 |
| First eight in hundredths | Forecast checks | 96.00 | 0.00 | 26.42 | 109.00 |
| First eight in hundredths | Delivery bonus | 96.00 | 0.00 | 23.90 | 108.66 |
| Next eight in hundredths | Forecast checks | 96.00 | 0.00 | 48.43 | 104.00 |
| Next eight in hundredths | Delivery bonus | 96.00 | 0.00 | 16.78 | 107.33 |

The no-subsidy baseline for each group kept all 96 credits. With the forecast subsidy in the primary group, suppliers commissioned 160 checks in total. The city covered 96. The remaining 64 were privately financed after public funds ran out. Without a subsidy suppliers purchased 102. Thus 96 public payments corresponded to a net increase of 58 checks.

### Which households benefited?

In the two credit panels, “higher” and “lower” count households whose delivery probability increased or decreased under the first policy named, compared with the second. The last two columns split changes in expected meals by queue position. Small nonzero changes retain extra precision.

| Markets | Comparison | Higher | Lower | Same | Meal change 1–16 | Meal change 17–32 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| primary | Checks vs none | 5 | 3 | 248 | +1.77 | 0.00 |
| primary | Bonus vs none | 21 | 4 | 231 | +3.67 | +0.00094 |
| primary | Bonus vs checks | 21 | 6 | 229 | +1.90 | +0.00094 |
| held | Checks vs none | 5 | 6 | 245 | +1.15 | 0.00 |
| held | Bonus vs none | 20 | 4 | 232 | +4.57 | −0.00013 |
| held | Bonus vs checks | 24 | 7 | 225 | +3.42 | −0.00013 |

Averages conceal effects in both directions. In the first eight markets, 21 households gained probability and six lost it when switching from subsidized checks to bonuses. The combined improvement for the back half of the queue was under 0.001 expected meal. In the next eight markets the corresponding change was slightly negative. An early funding rule can concentrate benefits even when any household is eligible in principle.

### Where the money went

These are expected totals in credits. The family and the city are the payers. Gross supplier receipts include any delivery bonus. Supplier net deducts privately paid check fees. Public check fees go directly to the verifier. The family price stays at eight whenever a meal arrives.

| Markets | Policy | Family payments | City spending | Supplier net | Courier pay | Shop profit | Verifier |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| primary | No subsidy | 1,724.38 | 0.00 | 735.73 | 646.64 | 240.00 | 102.00 |
| primary | Forecast checks | 1,738.54 | 96.00 | 778.58 | 651.95 | 244.00 | 160.00 |
| primary | Delivery bonus | 1,753.76 | 96.00 | 839.47 | 657.66 | 260.33 | 92.30 |
| held | No subsidy | 1,732.79 | 0.00 | 721.99 | 649.80 | 246.00 | 115.00 |
| held | Forecast checks | 1,741.97 | 96.00 | 776.73 | 653.24 | 244.00 | 164.00 |
| held | Delivery bonus | 1,769.36 | 96.00 | 824.06 | 663.51 | 272.72 | 105.06 |

Before rounding, family payments plus city spending equal supplier net, courier pay, shop profit and verifier receipts. Public cost per extra meal can exceed the family price because many payments cover orders that would have arrived anyway. The comparison does not give the city the ability to buy additional meals directly at the household price.

## What happened on one run?

Here are the settlements from the shared draws in credits. Gained and lost count families that received a meal under only one of the two policies being compared, relative to no subsidy. “Families” is the total they paid. The supplier, courier, shop and verifier columns are their total receipts after the supplier’s verification costs.

| Markets | Policy | Delivered | Gained | Lost | Spent | Left | Supplier | Courier | Shop | Verifier | Families |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| primary | No subsidy | 215 | — | — | 0 | 96 | 733 | 645 | 240 | 102 | 1720 |
| primary | Forecast checks | 213 | 0 | 2 | 96 | 0 | 757 | 639 | 244 | 160 | 1704 |
| primary | Delivery bonus | 218 | 5 | 2 | 96 | 0 | 831 | 654 | 262 | 93 | 1744 |
| held | No subsidy | 220 | — | — | 0 | 96 | 739 | 660 | 246 | 115 | 1760 |
| held | Forecast checks | 223 | 4 | 1 | 96 | 0 | 803 | 669 | 244 | 164 | 1784 |
| held | Delivery bonus | 227 | 7 | 0 | 96 | 0 | 856 | 681 | 270 | 105 | 1816 |

In the first eight markets subsidized checks delivered two fewer meals than no subsidy on this path, despite their **positive 1.77** expected gain. A viewer watching only that run could come away with the opposite conclusion about the value of subsidized forecasts.

### Which orders changed?

The following tables use order numbers within each market. “Funds end” is the order that spent the final credit. Gains and losses compare each subsidy with no subsidy. A dash means no such order.

| Market | Check funds end | Check gains | Check losses | Bonus funds end | Bonus gains | Bonus losses |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 14 | — | — | 15 | 4 | — |
| 2 | 13 | — | 13 | 13 | — | — |
| 3 | 12 | — | — | 14 | 13 | — |
| 4 | 13 | — | — | 14 | — | — |
| 5 | 15 | — | 8 | 14 | — | 8 |
| 6 | 12 | — | — | 15 | 6 | 10 |
| 7 | 12 | — | — | 13 | 5 | — |
| 8 | 12 | — | — | 16 | 7 | — |

| Market | Check funds end | Check gains | Check losses | Bonus funds end | Bonus gains | Bonus losses |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 9 | 12 | — | — | 14 | 12 | — |
| 10 | 14 | — | 6 | 13 | 5 | — |
| 11 | 15 | 1 | — | 13 | — | — |
| 12 | 12 | 12 | — | 13 | 7, 10 | — |
| 13 | 13 | — | — | 12 | 12 | — |
| 14 | 12 | — | — | 12 | — | — |
| 15 | 13 | 6, 7 | — | 13 | 7 | — |
| 16 | 13 | — | — | 14 | 3 | — |

Both programs ran out by order 16 in every market on this credit replay. The precise point of exhaustion can differ on other paths, as the positive probability of changes after order 16 shows.

## How sensitive is the ranking?

The next table shows expected meal changes in credits within each market. Markets 1–8 form the primary panel, 9–16 the held-out panel. Values near zero retain extra precision so that a very small decrease is distinguishable from an exact tie.

| Market | Checks vs none | Bonus vs none | Bonus vs checks |
| --- | ---: | ---: | ---: |
| 1 | +0.44 | +1.01 | +0.58 |
| 2 | +0.15 | −5.2e−08 | −0.15 |
| 3 | 0.00 | +0.88 | +0.88 |
| 4 | 0.00 | +0.57 | +0.57 |
| 5 | +0.11 | +0.01 | −0.10 |
| 6 | +0.52 | −0.14 | −0.66 |
| 7 | +0.55 | +0.69 | +0.14 |
| 8 | 0.00 | +0.65 | +0.65 |
| 9 | −0.31 | +0.39 | +0.70 |
| 10 | −0.36 | +0.31 | +0.66 |
| 11 | +0.37 | +0.46 | +0.09 |
| 12 | +0.12 | +0.61 | +0.50 |
| 13 | +0.63 | +1.27 | +0.64 |
| 14 | −0.36 | +0.08 | +0.44 |
| 15 | +1.06 | +0.77 | −0.28 |
| 16 | 0.00 | +0.68 | +0.68 |

Omitting each market in turn leaves seven markets. The final column gives the range of the **total** change across those seven. The comparison counts use unrounded values.

| Markets | Comparison | More meals | Fewer | Tied | Change omitting one market |
| --- | --- | ---: | ---: | ---: | ---: |
| primary | Checks vs none | 5 | 0 | 3 | +1.22 to +1.77 |
| primary | Bonus vs none | 6 | 2 | 0 | +2.66 to +3.81 |
| primary | Bonus vs checks | 5 | 3 | 0 | +1.02 to +2.57 |
| held | Checks vs none | 4 | 3 | 1 | +0.09 to +1.50 |
| held | Bonus vs none | 8 | 0 | 0 | +3.30 to +4.49 |
| held | Bonus vs checks | 7 | 1 | 0 | +2.72 to +3.71 |

In credits the bonus led funded checks in five of the first eight markets and seven of the next eight. Its aggregate lead survived removing any one market in each panel. When amounts were written in hundredths, omitting market 8 turned the first group’s 0.38-meal lead into a **0.27-meal deficit**. The prespecified ranking held for each complete panel, but its size and stability depended on presentation.

### Same money in different units

The counts below compare the reached outcomes for 256 households per row on the shared draws. Rewriting all the amounts in hundredths can change what an earlier supplier does. This can in turn change a later household’s eligibility. “Funding changed” counts households with a different active offer after that rewrite.

| Markets | Policy | Funding changed | Check changed | Contract changed | Delivery changed |
| --- | --- | ---: | ---: | ---: | ---: |
| primary | No subsidy | 0 | 70 | 23 | 7 |
| primary | Forecast checks | 8 | 53 | 20 | 6 |
| primary | Delivery bonus | 5 | 72 | 21 | 8 |
| held | No subsidy | 0 | 76 | 24 | 8 |
| held | Forecast checks | 4 | 55 | 18 | 6 |
| held | Delivery bonus | 3 | 69 | 23 | 8 |

### What if the budget changed?

This additional replay varies the budget without eliciting new choices. The supplier only saw the offer currently available, so its recorded choices can be reused when that offer is available under a different budget. The [budget calculation](../../research/mealpolicy_budget.py) tracks how many payments would have occurred so far under continuous eligibility. A family qualifies when that count is below the appropriation. At 12 credits this reproduces the exact results of the original balance calculation.

The budget is per market. The amounts spent and changes from no subsidy are totals over eight markets in credits. Changes in supplier receipts include public transfers and private fees. These are exploratory comparisons. The original test uses 12 credits throughout.

**First eight markets**

| Budget per market | Checks spent | Meal change | Supplier change | Bonus spent | Meal change | Supplier change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 |
| 4 | 32.00 | +1.32 | +7.62 | 32.00 | +1.82 | +32.33 |
| 8 | 64.00 | +2.14 | +27.69 | 64.00 | +3.20 | +67.08 |
| 12 | 96.00 | +1.77 | +42.85 | 96.00 | +3.67 | +103.74 |
| 16 | 128.00 | +3.38 | +58.91 | 128.00 | +5.23 | +134.09 |
| 24 | 192.00 | +4.51 | +91.55 | 191.94 | +9.11 | +199.70 |
| 32 | 248.00 | +4.38 | +117.92 | 225.23 | +9.68 | +228.65 |

**Held-out markets**

| Budget per market | Checks spent | Meal change | Supplier change | Bonus spent | Meal change | Supplier change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 |
| 4 | 32.00 | +0.01 | +15.07 | 32.00 | +0.40 | +32.33 |
| 8 | 64.00 | +1.05 | +37.25 | 64.00 | +2.77 | +69.86 |
| 12 | 96.00 | +1.15 | +54.74 | 96.00 | +4.57 | +102.07 |
| 16 | 128.00 | +0.65 | +67.24 | 128.00 | +5.30 | +133.07 |
| 24 | 192.00 | +2.14 | +103.70 | 191.92 | +6.32 | +195.51 |
| 32 | 245.00 | +4.76 | +132.80 | 224.65 | +8.05 | +229.90 |

More money did not always deliver more meals. In the first group, increasing the budget for forecast checks from eight to twelve credits per market reduced its expected gain from 2.14 to 1.77 meals. A corrected forecast can make a risky sale more attractive to a supplier. The family then bears the risk of no delivery.

## Scope and cost

The [case selection](2027-01-02-mealpolicy.md#orders-and-accounting) balances histories by whether a guaranteed or risky order would be preferable under each of two market rules. Each order has a fresh twelve-day history. Half of the reports apply the wrong rule. Some still favor the right contract. This deliberately varied set is unsuitable for estimating how common those errors are. The supplier optimizes a single sale. Prices, available food and family purchasing power do not respond. The experiment ends at delivery. Later consumption and nutrition remain unmeasured.

One RTX 5090 ran Nemotron 3.5 Decision 8B NVFP4 using the [pinned model and settings](2027-01-01-trust.md#reproduction-and-limits). Portable Ollama 0.40.26 ran on loopback with cloud disabled and a 2,048-token context. Model digest and GPU placement matched before and after. Cities II stayed closed and the temporary service stopped after scoring.

All 9,296 calls succeeded with no retries or substitutions. The original 9,216 questions were distinct. All 80 repeats matched both choice and score vector. Launch and warm-up took 5.796 seconds. The serial batch took 247.752 seconds, including 242.229 seconds of timed service. The input range was 279–370 tokens, with no generated tokens. The figures include both possible contracts and offers the treasury might never reach.

| Request | Calls | Input tokens | Timed seconds | Median ms | p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Check decision | 3,072 | 1,022,944 | 81.228 | 27.0 | 27 |
| Direct contract | 3,072 | 919,520 | 75.861 | 25.0 | 25 |
| Checked contract | 3,072 | 1,070,048 | 83.061 | 27.0 | 28 |
| Repeat | 80 | 26,064 | 2.079 | 27.0 | 27 |
| Total | 9,296 | 3,038,576 | 242.229 | 26.0 | 28 |

The independent checks rejected 76 deliberately corrupted examples. The full schedule, all three CSVs and the main JSON analysis reproduced byte for byte from the frozen code and original replies.

| Artifact | SHA-256 |
| --- | --- |
| Schedule | `f6b44808de6d51fc8cbabe09e227350fa3b8a3d9408358e447730fe540985ed4` |
| Windows client | `d625579af28a40695c2cf5db617dc8435f6d00402571afca42a7b399a3cff4af` |
| Original replies | `5fdab879484bdf50cfc33ac54c11ad0f7fbb196649c6f779fce2a38c41ec1d25` |
| Model calls | `dedb3c6eebf63143de65b66426aa81a631e8dafb1e148d3783a33a502dbcec06` |
| Orders | `bfa9f2b47ee8e89f715c57ec56b5271d042881fc9f5c21ed503e5fbc63c7f93d` |
| Ledger | `1a9c8cd20e81810456b42cbeb084137069adb97ac535b4ed1ee2a6b9380813b3` |
| JSON results | `e95ec4e6aa65e0e8443d7bdd092f372e7066fff3a22a61c4edec9a60cddf9d87` |

## Replay the experiment

The [frozen revision](https://github.com/ericksoa/political-economy/commit/4eda821478c2851143afd155216fefa7e156366b) contains the protocol, generator, analysis and client. [The assignment](../../research/mealpolicy_design.py) uses seed 20270218 for histories, order, presentation and draws, then 20270219 to shuffle the model requests. The [independent verifier](../../research/verify_mealpolicy.py) reconstructs the payment probabilities with integer likelihoods and tracks amounts spent, independently of the generator’s remaining-balance calculation. It checks that a city never commits money it lacks and that each paid check or delivery is charged exactly once.

Run from the repository root with Python 3 and its standard library. The [main analysis](../../research/mealpolicy_results.py) prints JSON or a household trace. The [tables](../../research/mealpolicy_tables.py), [chart](../../research/mealpolicy_chart.py) and [exploratory replay](../../research/mealpolicy_budget.py) use those same recorded choices. No game, inference service or new model call is needed.

```sh
python3 -B research/mealpolicy_design.py --test
python3 -B research/mealpolicy_design.py
python3 -B research/mealpolicy_results.py --test
python3 -B research/mealpolicy_results.py
python3 -B research/mealpolicy_results.py --market 6 --order 6 --prompts
python3 -B research/mealpolicy_tables.py
python3 -B research/mealpolicy_chart.py
python3 -B research/mealpolicy_budget.py --panel held --budget 8
```

- [Orders](../../research/mealpolicy-orders.csv) identify one household by market and queue position. `P` is a payment, `F` a failure. The draw is in millionths. The supplier never sees the hidden draw, the source label or the true payment probability unless a correct calculation is shown.
- [Calls](../../research/mealpolicy-calls.csv) include answer, scores, prompt hash, latency and token use. Exclude `repeat=1` from settlement. An offer can have recorded answers even if the budget runs out before it arrives.
- [Ledger](../../research/mealpolicy-ledger.csv) records the budget before and after each order, the eligible offer, reached call IDs, fee, outcome and each account. The columns beginning with `ex_` integrate over all prior funding paths. They show expectations to ten decimal places. The monetary columns use credits even when the prompt uses hundredths.

## Next experiment

Can a city give later families a better chance without reducing total deliveries? Keep the 12-credit delivery budget. Compare first come, first served with a rule that holds six credits until order 17, carrying forward unused funds, and a lottery for funding priority. Include the unsubsidized comparison. On fresh queues, separate the effect of a household’s place in line from its history and the number shown to the supplier. Keep eligibility decisions independent of the hidden forecast, future payments and who is being watched.

Freeze the priority rules and the comparison before inference. Measure expected meals in both halves, the total, household gains and losses, spending and unused funds. Repeat with the same households in different orders and check the ranking in separate markets and monetary units. A shift to later deliveries that sacrifices meals overall would expose a tradeoff between access and total deliveries.
