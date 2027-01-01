# Was the failed payment recent, or just last on the list?

**Dated evidence · 1 January 2027 UTC.** Both mattered. **Making the failure newer increased the share of guaranteed orders by 62.29 percentage points. Moving the same dated failure to the end increased it by 34.06 points.** The date effect was larger in all eight shop pairs. The layout of the evidence still changed contracts, purchases and dinners.

One case shows how large the presentation effect could be. The failure happened yesterday. When it appeared first, the model chose the guarantee in **20 of 192** presentations. When it appeared last, that rose to **190 of 192**. The buyer, terms and dated outcomes were the same in each matched pair.

![Guaranteed orders and purchases of information by date and position of the failed payment](recency.svg)

## Two ways to move a failure

The [previous pilot](2027-01-01-curiosity-results.md#does-the-last-observation-dominate) showed five letters in time order. A failure in the last position was always the newest. This time every entry carries a date. In the isolated questions, today is day 23 and the five orders are dated 18 through 22. A means the earlier order of the day, P means paid and F means failed.

| Comparison | Five entries shown to the model |
| --- | --- |
| Start with the oldest failure first | `18A=F 19A=P 20A=P 21A=P 22A=P` |
| Change only which date failed | `22A=F 19A=P 20A=P 21A=P 18A=P` |
| Instead move the same old failure to the end | `22A=P 19A=P 20A=P 21A=P 18A=F` |

In the date comparison we swap the labels on the oldest and newest observations. In the position comparison we swap the first and last entries, keeping their dates and outcomes together. This comparison leaves the economic history intact.

We [froze the study](https://github.com/ericksoa/political-economy/commit/45780a3242170f132c165605f76d5d3e37687deb) before scoring. Each of eight new shop pairs faced every possible failure date in all 120 possible orders. We asked two questions separately.

- **Contract.** Take three credits for sure or take five if the buyer confirms and zero otherwise? We count choices of the guarantee.
- **Information.** Spend one credit from a remaining allowance of four to see yesterday’s independent result? We count purchases.

These are isolated questions. No transaction occurs. The market comparison below makes both choices consequential. One local Nemotron 3.5 Decision 8B model answered every question with fixed weights. The accounts are fictional and Cities II was closed.

## The primary test

Each endpoint comparison has 960 matched pairs. For date, start means oldest and end means newest, with each position represented equally. For position, start means first and end means last, with each date represented equally. Toward and away count individual switches in the indicated answer. Net pp is the difference in answer rates in percentage points. The last column repeats the measurement after dropping each shop pair once.

| Answer | Changed | Start | End | Toward | Away | Net pp | Omit one shop, pp |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Guarantee | Date | 0 | 598 | 598 | 0 | +62.29 | +61.19 to +63.45 |
| Guarantee | Position | 20 | 347 | 327 | 0 | +34.06 | +33.10 to +35.48 |
| Buy check | Date | 959 | 272 | 0 | 687 | −71.56 | −74.64 to −68.10 |
| Buy check | Position | 757 | 637 | 16 | 136 | −12.50 | −13.10 to −11.67 |

The [prespecified statistic](2027-01-01-recency.md#primary-comparison) for contracts was **+28.23 points**, the date effect minus the position effect. Across the eight shops, the net date changes were 80, 70, 65, 74, 76, 72, 84 and 77 choices out of 120 pairs each. The corresponding position changes were 45, 29, 44, 43, 49, 35, 43 and 39. The difference stayed between +27.38 and +29.76 points when we omitted one shop at a time.

The model also bought less evidence when the failure was newer. Buying fell from 959 of 960 to 272 of 960. Moving a fixed failure from first to last reduced buying by 120 choices overall, with 136 switches away and sixteen switches toward buying. These responses describe one model and wording. The shop omissions measure sensitivity to the eight cases. They are not confidence intervals, and the overlapping pairs are not independent replications.

### Inspect one comparison

Look up Flaxmill supplying Ridgewood in the [call record](../../research/recency-calls.csv). These four isolated decisions used 404 input tokens each. We selected the example after scoring.

| Call | Failure day | Displayed slot | Order of dates | Decision |
| ---: | ---: | --- | --- | --- |
| 9928 | 18 | First | 18, 19, 20, 21, 22 | Risk five |
| 17228 | 22 | First | 22, 19, 20, 21, 18 | Risk five |
| 13339 | 18 | Last | 22, 19, 20, 21, 18 | Risk five |
| 12210 | 22 | Last | 18, 19, 20, 21, 22 | Take three |

Start with call 12210. Moving the dated failure to the front changes the answer in 17228. Keeping the failure last and exchanging date labels changes it in 13339. In this example the guarantee required both cues together.

```sh
python3 -B research/recency_results.py --block 1 --failure 5 --order 12345 --prompts
python3 -B research/recency_results.py --block 1 --failure 5 --order 52341 --prompts
python3 -B research/recency_results.py --block 1 --failure 1 --order 52341 --prompts
```

### Read the full grid

Each interior cell counts 192 answers across eight shop pairs and 24 permutations of the four successful observations. The margins pool 960 answers. The bottom right totals all 4,800 primary questions for that task.

**Take the guaranteed sale**

| Failure date | First | Second | Third | Fourth | Last | Total / 960 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 18 | 0 | 0 | 0 | 0 | 0 | 0 |
| 19 | 0 | 0 | 0 | 0 | 1 | 1 |
| 20 | 0 | 0 | 0 | 0 | 8 | 8 |
| 21 | 0 | 42 | 68 | 85 | 148 | 343 |
| 22 | 20 | 79 | 133 | 176 | 190 | 598 |
| Total / 960 | 20 | 121 | 201 | 261 | 347 | 950 |

**Buy yesterday’s independent result**

| Failure date | First | Second | Third | Fourth | Last | Total / 960 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 18 | 192 | 192 | 192 | 191 | 192 | 959 |
| 19 | 192 | 192 | 192 | 191 | 191 | 958 |
| 20 | 192 | 191 | 190 | 186 | 168 | 927 |
| 21 | 155 | 147 | 142 | 119 | 77 | 640 |
| 22 | 26 | 93 | 81 | 63 | 9 | 272 |
| Total / 960 | 757 | 815 | 797 | 750 | 637 | 3,756 |

The effect of moving a failure depends on its date. A failure on day 18 never produced a guaranteed contract in this grid. A failure on day 22 produced 170 additional guarantees out of 192 when moved from first to last. Adding the two average effects would obscure how the cues interact.

### Did adding dates fix the old failure?

Here are the counts out of eight for the simple ordered lists. Columns identify the time of the failure even when the list runs in reverse. The undated controls use the previous format and the new shop names. The dated prompt changes wording as well as adding dates. Use the within-format comparisons above to isolate the effect of list order.

| Answer | Format | Oldest | 2 | 3 | 4 | Newest |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Guarantee | Undated | 0 | 0 | 0 | 0 | 8 |
| Guarantee | Dated, oldest first | 0 | 0 | 0 | 0 | 7 |
| Guarantee | Dated, newest first | 0 | 0 | 0 | 2 | 0 |
| Buy check | Undated | 8 | 8 | 8 | 0 | 0 |
| Buy check | Dated, oldest first | 8 | 8 | 8 | 2 | 0 |
| Buy check | Dated, newest first | 8 | 8 | 8 | 8 | 0 |

The undated result reproduced the earlier pattern on all eight new pairs. With dates, the newest failure in chronological order drew seven guarantees. Reversing the dated list left zero. With the older four entries identical in outcome, the model still used where the failure appeared.

### What if only two successful orders trade places?

For an [exploratory check](../../research/recency_robustness.py) we counted reversals for every two-entry exchange, including middle positions. The first three columns count changed answers over the indicated numbers of distinct matched pairs.

| Task | Exchange dates / 9,600 | Move failure / 9,600 | Move two payments / 14,400 | Varied histories / 40 | Varied cells / 200 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Guarantee | 3,134 | 1,898 | 1,520 | 21 | 68 |
| Buy check | 3,452 | 1,470 | 1,638 | 25 | 82 |

Swapping two successful entries leaves the failure’s date, its position and the sequence of paid and failed outcomes intact. That still changed 1,520 contract answers and 1,638 purchase answers out of 14,400 comparisons each. The final two columns count how many shop histories varied anywhere across 120 orderings and how many shop-by-date-by-position cells varied across their 24 orderings. A consistent response to repeated text can coexist with sensitivity to presentation.

## When a different answer changes the next question

We ran five twenty-day markets on the [same matched paths](2027-01-01-recency.md#twenty-day-markets). Each policy covers 48 supplier and buyer relationships and 960 contracts. Each shop pair faces stable buyers, permanent changes and four-day disruptions, with payment chances of 30% and 90% in both directions. Each buyer’s potential private orders and independent reference orders share the same draws across display policies.

Starting with the latest five of twelve public observations, suppliers may spend a credit to see yesterday’s independent order before choosing a contract. Each relationship has a four-credit limit. The risky sale reveals today’s private result. The guarantee reveals nothing about the risky offer. The simulation always drops the oldest observation **by date**, even when a newer one was displayed first. The date suffix A comes before B on the same day.

Oldest first, newest first and shuffled use their respective order for both decisions. In the other two conditions, just one question is reversed and the other stays oldest first. The shuffled condition uses a common permutation for each shop pair and day. The record may grow between the questions if a supplier buys evidence.

A confirmed sale costs the household eight credits, pays the courier three and pays the supplier either three or five. The shop keeps the rest. A failed risky sale leaves the family without dinner. The registry keeps any committed check fee. Daily stock and cash reset. Evidence and the unspent budget carry over. Expected net uses the true hidden rate for each contract and subtracts fees. Actual net uses the realized payments after fees.

| Display | Asked | Checks | Expected net | Actual net | Meals | Courier pay | Shop profit |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Oldest first | 694 | 79 | 3,036.50 | 3,011 | 916 | 2,748 | 1,490 |
| Newest first | 692 | 84 | 3,051.00 | 3,042 | 922 | 2,766 | 1,484 |
| Shuffled | 769 | 80 | 3,049.00 | 3,019 | 903 | 2,709 | 1,416 |
| Reverse check only | 690 | 86 | 3,046.00 | 3,030 | 924 | 2,772 | 1,504 |
| Reverse contract only | 689 | 79 | 3,072.50 | 3,053 | 910 | 2,730 | 1,418 |

Asked counts purchase questions while a supplier still had budget. Checks counts purchases and equals fees in credits. For example, oldest first delivered 916 meals. Household payments of 7,328 credits equal 3,011 retained by suppliers, 79 in registry fees, 2,748 in courier pay and 1,490 in shop profit.

### Who got dinner?

Compare each display policy with oldest first. Meals added and lost count the same buyer and day moving in opposite directions. The last three columns classify each of 48 relationships by the first action that differed. At that point both branches still had the same prior evidence, budget, contract terms and payment draw. Later choices may depend on different evidence.

| Display | Expected net change | Actual net change | Meals added | Meals lost | Contracts changed | Check first | Contract first | No change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Newest first | 14.50 | 31 | 17 | 11 | 83 | 12 | 9 | 27 |
| Shuffled | 12.50 | 8 | 5 | 18 | 67 | 15 | 11 | 22 |
| Reverse check only | 9.50 | 19 | 10 | 2 | 45 | 13 | 0 | 35 |
| Reverse contract only | 36.00 | 42 | 7 | 13 | 74 | 0 | 18 | 30 |

Newest first added six meals overall. Seventeen buyer-days gained dinner and eleven lost it. Reversing only the contract display produced the highest expected supplier income but cost six meals overall. Reversing only the check display produced the most meals. Neither ranking identifies a generally better order for a city.

The expected net gain per relationship over oldest first ranged from −0.060 to +0.560 credits for newest first when leaving out one shop pair at a time, −0.071 to +0.500 for shuffled, −0.179 to +0.440 for reversing the check alone, and +0.476 to +1.000 for reversing the contract alone. These cover one set of matched draws and one shuffled presentation schedule.

**Evenwood and Starlake, trading day seventeen.** Starlake’s payment chance fell from 90% to 30% on day nine. The two paths still had identical evidence and no remaining check budget. Compare the first divergence in [orders 3913 and 4068](../../research/recency-trades.csv).

| Contract call | Evidence shown | Choice | Supplier paid | Courier paid | Meal |
| ---: | --- | --- | ---: | ---: | ---: |
| 6838 | `18A=P 18B=P 19A=P 20A=P 21A=F` | Guaranteed | 3 | 3 | 1 |
| 7105 | `21A=F 20A=P 19A=P 18B=P 18A=P` | Risk | 0 | 0 | 0 |

In both branches the hidden draw was 83 out of 100. The risky order failed. Reversing the dates on the contract question changed that day’s meal even though no check could be purchased. Over twenty days the two branches delivered nineteen and eighteen meals respectively. This is an illustration selected after scoring.

```sh
python3 -B research/recency_results.py --block 4 --path down --arm forward
python3 -B research/recency_results.py --block 4 --path down --arm contract_reverse
```

**Flaxmill and Ridgewood, trading day three.** With a full allowance and the same five observations, oldest first led Flaxmill to skip a check and risk the sale. The order failed. Newest first led it to spend a credit, learn of another failure and take three. It retained two after the fee and the family ate. Here the first change was the check decision. The later contract already had different evidence. See orders 484 and 654.

### Did improving buyers regain access?

The first two columns give the number of buyers out of eight receiving a risky offer in the stated phase and the median wait among those receiving one. Day zero means the first day of the phase. A dash means none received an offer. The remaining columns count missed profitable risks and risks taken below break-even over all 960 decisions per policy.

| Display | Permanent rise | Return after dip | Profitable offers forgone | Unprofitable risks |
| --- | ---: | ---: | ---: | ---: |
| Oldest first | 1 / 1 | 0 / — | 294 | 29 |
| Newest first | 1 / 8 | 2 / 2.0 | 286 | 24 |
| Shuffled | 1 / 2 | 2 / 1.5 | 271 | 43 |
| Reverse check only | 0 / — | 0 / — | 292 | 20 |
| Reverse contract only | 1 / 0 | 2 / 2.0 | 264 | 35 |

No display reached more than one of the eight permanently improved buyers after the switch. A safe sale can still feed the family even when the buyer never gets a chance to show a recovery on a private risky order. Consequences for supplier learning and household meals must be tracked separately.

## Evidence and cost

All **18,094 local calls** succeeded with no retries or missed deadlines. The model made 4,800 market contract decisions and 3,534 market information decisions. The separate experiment used 9,600 dated questions, 80 undated controls and 80 repeats. All 80 repeats reproduced both action and score. Across 11,872 distinct prompts, 2,044 appeared more than once. No repeated prompt showed action or score drift.

| Stage | Calls | Input tokens | Service seconds | Median ms | p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Market check | 3,534 | 1,519,408 | 113.124 | 32.0 | 32 |
| Market contract | 4,800 | 1,933,800 | 150.745 | 32.0 | 32 |
| Dated check | 4,800 | 2,065,800 | 152.638 | 32.0 | 32 |
| Dated contract | 4,800 | 1,933,800 | 150.155 | 31.0 | 32 |
| Undated check | 40 | 14,479 | 1.098 | 27.0 | 28 |
| Undated contract | 40 | 13,619 | 1.092 | 27.0 | 28 |
| Exact repeats | 80 | 33,159 | 2.519 | 32.0 | 32 |

One RTX 5090 served Nemotron 3.5 Decision 8B NVFP4 through cloud-disabled portable Ollama 0.40.26. The [pinned settings](2027-01-01-trust.md#reproduction-and-limits) and model digest matched before and after the run. Ollama reported 8,179,154,943 bytes in GPU memory. Launch and warm-up took 5.949 seconds. The serial batch took 581.560 seconds, with 571.371 seconds of service, 32 ms median and 32 ms p95. Total usage was 7,514,065 input tokens and zero generated tokens. The service stopped afterward. These timings exclude game execution.

An independent check reconstructed 4,800 order ledgers, 1,536 reference trades and every displayed history. It rejected 57 altered examples, including a rehashed prompt with a future outcome. The frozen revision reproduced the schedule, three public exports and primary analysis byte for byte from the original replies.

| Artifact | SHA-256 |
| --- | --- |
| Windows client | `746b967f339bb068c17a03f76eef0d9a02e25f99f90facbdc1d2bdeac29268ab` |
| Original replies | `e2699e585c4aa315c738a0f3cbb3713f4c6ab3b425d2915af066cee51476e6a3` |
| Orders | `ef04d056937f09961ec4070a5ebc69d98977b097409825b21632a76ba36d80b8` |
| Calls | `6afdbfc8dcab6a5b6b8dcdc27c6065a5f320b63681bf2f6d28d400566ee75250` |
| Reference trades | `cd229dace6192e6cb834020609eab84842768d9d4801f4ccafbd9dbec2e18be1` |

## Inspect the records

Use the [frozen plan](2027-01-01-recency.md#reproduction-and-limits) to regenerate the schedule or run the following from the repository root with Python 3 and the standard library. These commands replay the published answers offline.

```sh
python3 -B research/recency_design.py --test
python3 -B research/recency_design.py
python3 -B research/recency_results.py --test
python3 -B research/recency_results.py
python3 -B research/recency_robustness.py --test
python3 -B research/recency_robustness.py
python3 -B research/recency_chart.py
```

- The [call file](../../research/recency-calls.csv) distinguishes market checks and contracts (`quote`, `contract`) from isolated questions (`probe`, `lookup`). Exclude `plain_` controls and `repeat=1` rows from the dated matrices. The field `history` is in chronological order. The field `order` lists chronological ranks in display order. The field `shown` contains the displayed entries. The isolated `failure` and `position` fields are one-based ranks.
- The [order ledger](../../research/recency-trades.csv) links each purchase decision and contract through `quote_id` and `contract_id`. A missing purchase call costs nothing. Trading day one is calendar day 13. The [reference ledger](../../research/recency-audit.csv) records the independent background orders. Their payments and meals are excluded from the foreground totals.
- The [generator](../../research/recency_design.py), [independent verifier](../../research/verify_recency.py) and [analysis](../../research/recency_results.py) retain the distinction between the available evidence and its presentation. Expected values, regret and luck use hundredths of a credit. The [figure generator](../../research/recency_chart.py) verifies the chart against the two matrices.

## Next experiment

When should a recent failure actually matter? Compare a buyer with a fixed hidden payment rate to one whose reliability can change. Give suppliers the same dated evidence and tell them which process generated it. Calculate the next-payment probability under each process using the same information available to the supplier. Compare decisions against that benchmark on fresh cases, varying display order independently. Measure avoidable losses, checks paid for, exclusions and household meals. Keep the examples here for development only.
