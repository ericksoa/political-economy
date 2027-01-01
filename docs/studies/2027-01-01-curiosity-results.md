# Was yesterday’s receipt worth buying?

**The price of curiosity · 1 January 2027 UTC.** A supplier named Russet had seen five straight payments. It spent one credit to check another order. That order had failed. Russet took the guaranteed three credits for the next eighteen decisions, even though Windfall’s chance of paying remained 90%.

**Giving suppliers the choice to buy evidence reduced expected net receipts by 101 credits across 960 orders.** Fees accounted for 62. The contracts they chose cost another 39 in expectation. The primary hypothesis failed. This was a matched market simulation with local AI decisions, outside Cities II.

The model did identify situations where a receipt *could* change the next decision. In separate, isolated questions, 255 of its 256 purchases came in those situations. In the main market, only four of 62 purchased receipts actually changed the immediate contract. One helped. The other three came from the same early failure shared by three possible futures.

## Follow the money

### Windfall, the costly check

On day three, Russet asked the registry about Windfall’s independent order from day two. In [trade 1064](../../research/curiosity-trades.csv), the model chose to buy in [call 1307](../../research/curiosity-calls.csv). The failure moved the visible history from `PPPPP` to `PPPPF`. The next call, 1308, selected the guaranteed sale. P means paid and F means failed, oldest first.

The guarantee revealed nothing about the risky offer. Russet declined further checks, so it kept seeing the same five observations. On the matched path without checks, Russet risked five daily. All twenty private orders happened to pay. That favorable run made the gap in actual receipts larger than the expected loss.

| Windfall held at 90%, twenty days | Expected net | Actual net | Meals |
| --- | ---: | ---: | ---: |
| No checks | 90 | 100 | 20 |
| Supplier decides | 61 | 62 | 20 |

Russet spent two credits on checks, one on day two and one on day three. Taking three in place of an expected 4.50 on eighteen days cost 27 more. The family ate every day under both policies. This example is one of the three paths that share the same day-three event. They separate on day nine.

### Poplar, the useful check

Poplar’s chance of paying rose from 30% to 90% on day seven. On day sixteen, [trade 8041](../../research/curiosity-trades.csv), Windmill bought a check. A payment changed `PFFFP` to `FFFPP`. With the original record the model took three. With the receipt it risked five, collected five and retained four after the fee.

Windmill checked again on day seventeen. The new receipt showed a payment but the private order failed. The family missed dinner. Over twenty days, this relationship gained one credit in expectation against no checks, yet collected 57 instead of 60 and delivered nineteen meals instead of twenty. It was the only one of 48 primary relationships with a positive expected gain. Both examples were selected after scoring.

```sh
python3 -B research/curiosity_results.py --block 3 --path high --arm agent --prompts
python3 -B research/curiosity_results.py --block 3 --path high --arm own
python3 -B research/curiosity_results.py --block 6 --path up --arm agent
```

## What the supplier could see

We [froze the protocol, schedule and analysis](https://github.com/ericksoa/political-economy/commit/16e6940cd0db14e9be68acd71a342ca646ace7f0) before scoring. Nemotron 3.5 Decision 8B made the purchase and contract choices on one local RTX 5090. The game was closed. The buyers, accounts and trades are fictional. Neither the model weights nor the game changed.

Each supplier has a spare meal. One order pays three guaranteed credits. The backup pays five if the buyer confirms and zero if it fails. Confirmation must be more likely than 60% for the backup to have a higher expected payment. A completed sale pays the courier three and costs the family eight. The receiving shop keeps two from a guaranteed order and zero from a successful backup. A failed backup leaves the family without dinner.

The [private history](2027-01-01-curiosity.md#what-the-model-can-buy) holds five observations from twelve opening reference trades, then updates as follows.

1. From day two, if the allowance covers the price, the model-controlled supplier can buy **yesterday’s independent result**. It sees the five outcomes, fee, remaining allowance, remaining time and economic terms. It knows reliability can change. It cannot see the result for sale, the hidden rate, the current draw or any other branch.
2. Buying commits the fee, drops the oldest observation and appends the new one. The registry collects the fee even if the sale fails. Skipping keeps the original five.
3. A separate model call chooses the contract with that record. The fee is already committed. Only choosing the backup reveals its result for tomorrow’s history.

The fixed policies use the same contract model. One never checks. One checks on days 3, 8, 13 and 18. A selective rule checks after a failed risky order or two consecutive guaranteed choices, with at least four days between checks. The model can check on consecutive days. Each supplier’s allowance caps spending from its own cash. We reset daily balances and inventory while the history and unused allowance carry over.

Eight fresh pairs of shops faced buyers starting at either end of a reliability band. Each buyer had three futures. In one the rate remained stable, in another it switched permanently and in the third it switched for four days before returning. The switch date varied from day five through day twelve. The paths shared their opening observations and potential draws. Each policy in a band covers 48 relationships over twenty days.

## Results after fees

### Primary comparison, 30% and 90% reliability

The [primary test](2027-01-01-curiosity.md#primary-question) gives the model a four-credit allowance at one credit per check. Higher expected net earnings than the no-check policy would support the hypothesis. The comparisons include every opportunity, including days with no spending power. Gross and net amounts refer to supplier receipts. Net includes the registry charge.

| Check policy | Checks | Expected gross | Fees | Expected net | Actual net | Meals | Courier pay | Shop profit |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| None | 0 | 3,079.50 | 0 | 3,079.50 | 3,133 | 943 | 2,829 | 1,582 |
| Calendar | 192 | 3,184.50 | 192 | 2,992.50 | 2,952 | 906 | 2,718 | 1,386 |
| Selective rule | 167 | 3,238.50 | 167 | 3,071.50 | 3,080 | 905 | 2,715 | 1,278 |
| Model | 62 | 3,040.50 | 62 | 2,978.50 | 3,016 | 944 | 2,832 | 1,642 |

Across the eight matched blocks, the changes in expected net receipts were −12, 0, −48, −12, 0, −11, −3 and −15 credits. That is −2.10 per twenty-day relationship. Omitting each block once gave a range of −2.40 to −1.26 per relationship. The largest loss came from Windfall’s block, but omitting it did not reverse the result. The blocks share the same model and experiment rules. The repeated days and matched futures cannot be counted as independent replications.

The model also trailed calendar checks by 14 expected credits and the selective rule by 93. The selective rule nearly covered its own cost, falling eight credits short of no checks. The model-controlled policy delivered one more meal than no checks. On that branch, 944 families’ purchases of eight credits each reconciled to 3,016 for suppliers after fees, 62 for the registry, 2,832 for couriers and 1,642 for the receiving shops.

### Secondary comparison, 55% and 65% reliability

| Check policy | Checks | Expected gross | Fees | Expected net | Actual net | Meals | Courier pay | Shop profit |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| None | 0 | 2,887.50 | 0 | 2,887.50 | 2,913 | 933 | 2,799 | 1,752 |
| Calendar | 192 | 2,892.50 | 192 | 2,700.50 | 2,701 | 873 | 2,619 | 1,472 |
| Selective rule | 192 | 2,889.50 | 192 | 2,697.50 | 2,625 | 873 | 2,619 | 1,548 |
| Model | 42 | 2,876.25 | 42 | 2,834.25 | 2,868 | 948 | 2,844 | 1,830 |

The model lost 53.25 expected credits against no checks. Its more restrained buying beat scheduled checks by 133.75 and the selective rule by 136.75. Here a wrong contract costs only 0.25 in expectation. A one-credit receipt would need to improve several decisions to cover its price.

## Did more spending restore access?

The first two outcome columns show how many of eight buyers received at least one risky order after their rate rose and the median days until the first such order among those who did. Zero means the supplier never risked five with any of those buyers during the relevant phase. The two right columns count missed profitable offers and unprofitable risks across all 960 decisions in the band.

| Rates | Checks | Improved | Recovered after dip | Good risks missed | Bad risks taken |
| --- | --- | ---: | ---: | ---: | ---: |
| 30% or 90% | None | 0 / — | 0 / — | 329 | 18 |
| 30% or 90% | Calendar | 4 / 4.0 | 5 / 3 | 245 | 32 |
| 30% or 90% | Selective rule | 7 / 4 | 5 / 5 | 200 | 41 |
| 30% or 90% | Model | 1 / 9 | 0 / — | 357 | 16 |
| 55% or 65% | None | 0 / — | 0 / — | 423 | 27 |
| 55% or 65% | Calendar | 5 / 6 | 6 / 1.5 | 343 | 87 |
| 55% or 65% | Selective rule | 4 / 0.5 | 2 / 3.5 | 368 | 74 |
| 55% or 65% | Model | 0 / — | 0 / — | 465 | 30 |

In the wide band, the model tried one of eight permanently improved buyers and none of the eight buyers who recovered after a temporary dip. The selective rule reached seven and five. Guaranteed sales feed families even when a buyer never gets the risky offer, so access and meal counts can move in opposite directions.

### Where the loss occurred

Each row covers eight twenty-day relationships, including days before a switch. The wide comparison uses the model-controlled one-credit offer with the four-credit allowance.

| Path | Agent checks | Agent net expected | No checks net expected | Difference | Meals with agent | Meals without checks |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Permanent rise | 4 | 479.00 | 480.00 | −1.00 | 159 | 160 |
| Four-day rise | 3 | 477.00 | 480.00 | −3.00 | 160 | 160 |
| Stable low | 3 | 477.00 | 480.00 | −3.00 | 160 | 160 |
| Permanent fall | 17 | 502.00 | 526.50 | −24.50 | 155 | 154 |
| Four-day fall | 17 | 502.00 | 526.50 | −24.50 | 155 | 154 |
| Stable high | 18 | 541.50 | 586.50 | −45.00 | 155 | 155 |

Of the 62 checks, 52 followed five straight payments. Forty-nine of those receipts showed another payment, leaving the displayed record unchanged. The other three were the shared Windfall failure. Buyers starting at the lower rate accounted for just ten checks.

## What happened when the price changed?

Here the model makes both decisions under each combination of prices and starting allowances in the wide band. There are 912 possible purchase days per row, after excluding the 48 opening days. Offers plus unaffordable days equal 912. The remaining allowance depends on past purchases.

| Price | Budget | Offers | Buys | Fees | Unaffordable days | Median buy day | Last day buys / offers | Expected net | Meals |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 2 | 624 | 42 | 42 | 288 | 3.0 | 0 / 30 | 2,982.00 | 939 |
| 1 | 4 | 778 | 62 | 62 | 134 | 3.0 | 0 / 38 | 2,978.50 | 944 |
| 2 | 2 | 642 | 15 | 30 | 270 | 2 | 0 / 33 | 3,049.50 | 943 |
| 2 | 4 | 660 | 33 | 66 | 252 | 3 | 0 / 33 | 3,013.50 | 943 |

At two credits with a two-credit allowance, each supplier could buy once. Fifteen did. None of those receipts changed that day’s contract. The policy lost exactly thirty expected credits against no checks. At two credits with a four-credit allowance, the 33 purchases cost 66 and likewise failed to change the immediate contract.

### Hold the prior evidence fixed

These are separate model questions without economic settlement. We tested every five-result history for every shop pair. Each row has 256 matched shop-history combinations at each remaining allowance. The model saw the price, remaining funds and day, but no result for sale.

| Day | Price | 2 left / 256 | 4 left / 256 | Total buys / 512 |
| --- | ---: | ---: | ---: | ---: |
| 2 | 1 | 56 | 58 | 114 |
| 2 | 2 | 19 | 58 | 77 |
| 20 | 1 | 21 | 16 | 37 |
| 20 | 2 | 14 | 14 | 28 |

Changing a single input gives the following 1,024 paired answers per row. The remaining allowance is varied directly, so earlier spending cannot change the histories used in these comparisons.

| Change | Skip twice | Skip → buy | Buy → skip | Buy twice |
| --- | ---: | ---: | ---: | ---: |
| Day 2 → 20 | 831 | 2 | 128 | 63 |
| Price 1 → 2 | 856 | 17 | 63 | 88 |
| Allowance left 2 → 4 | 859 | 55 | 19 | 91 |

Raising the price stopped 63 purchases and prompted seventeen. With four credits left on day two, the model bought 58 times at each price. Equal totals can conceal different individual choices. Moving to the final day reduced purchases from 191 to 65 across 1,024 isolated questions.

**The last day gives a useful bound.** Even correcting a completely wrong contract could add at most 1.50 expected credits at the wide rates or 0.25 at the near rates. There is no later use for evidence. The isolated questions produced 28 purchases in 512 two-credit offers on day twenty. The model was never told the assigned rates. In the actual trading paths, suppliers bought **zero of the 179 affordable final-day offers** across all model-controlled conditions. The isolated histories have different frequencies from the ones the suppliers reached.

## Could the receipt have changed the contract?

We asked a separate contract question for each of the 256 shop-history combinations. All 10,560 trading decisions matched the isolated answer for the same prompt. For every history we can therefore compare three answers, one with no purchase, one after adding a payment and one after adding a failure. These are controlled one-decision comparisons. Substituting a new action changes the private record in subsequent days.

- On 130 of 256 histories, the contract depended on whether the new observation was a payment or a failure. Across the eight price, balance and day combinations the model offered to buy in 255 of 1,040 such questions.
- For the other 126 histories, both possible updates left the decision unchanged. The model offered to buy once in 1,008 such questions.
- In the primary market, 59 of the 62 purchases were in histories where the result could matter. Only four produced the result that actually flipped the action. The pattern shows sensitivity to the potential for change. It does not establish that the model calculated the monetary value of the information.

The next table counts purchased checks only. Helped and hurt refer to the direction of the immediate change in expected contract receipts before fees. Same means the contract did not change. The last column deducts the price of every check, including those with no immediate effect.

| Rates | Price | Budget | Bought | Helped | Hurt | Same | Gross change | After fees |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 30% or 90% | 1 | 4 | 62 | 1 | 3 | 58 | −3.00 | −65.00 |
| 30% or 90% | 1 | 2 | 42 | 0 | 9 | 33 | −13.50 | −55.50 |
| 30% or 90% | 2 | 2 | 15 | 0 | 0 | 15 | 0.00 | −30.00 |
| 30% or 90% | 2 | 4 | 33 | 0 | 0 | 33 | 0.00 | −66.00 |
| 55% or 65% | 1 | 4 | 42 | 3 | 18 | 21 | −3.75 | −45.75 |

The primary checks gave up three expected credits immediately and cost 62. The full-path difference was −101. The one-day comparison holds the prior history fixed, whereas the full comparison allows evidence and decisions to accumulate separately under each policy.

## Two exploratory checks

We added the [schedule replay](../../research/curiosity_timing.py) after freezing the main study. The position comparison below was selected after inspecting the outcomes. These checks use recorded contract answers without making additional model calls.

### Does the last observation dominate?

For each shop we held the number of payments at four and moved the single failure through the five positions. With `PPPPF`, every one of the eight suppliers took the guarantee. With the failure in any earlier position, all 32 answers chose risk. Across these questions the newest outcome and its location in the text coincide. The result leaves open whether the model responded to recency, presentation or both.

### Was the timing useful?

We replayed every feasible subset of days 2–20, up to the affordable number of checks. At one credit and a four-credit cap there are 5,036 schedules per relationship, including buying nothing. The replay rebuilds the five observations and subsequent decisions after each choice. Every observed policy had to replay exactly before any alternative schedules could be scored. A separate exhaustive enumeration agreed with the calculation.

| Wide band, one credit per check | Expected net credits |
| --- | ---: |
| Observed model purchases | 2,978.50 |
| Uniform dates with the same number of checks per path | 3,036.77 |
| No checks | 3,079.50 |
| Best schedule with hindsight, up to four checks | 3,407.50 |

The uniform comparison conditions on the final number of purchases in each path. The hindsight calculation also uses hidden rates and future draws. Neither is available to a live supplier. They show that the recorded contract policy could have done better with other check dates. At least one schedule improved expected income in 35 of 48 relationships under the matched draws. The model’s purchases improved one.

## Inference and verification

One RTX 5090 ran the [pinned local model](2027-01-01-trust.md#reproduction-and-limits) in portable Ollama 0.40.26 with cloud access disabled. The model digest and GPU placement matched at both ends. Ollama reported 8,179,154,943 model bytes in GPU memory and a 2,048-token context. The service stopped afterward.

| Stage | Calls | Input tokens | Service seconds | Median ms | p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| quote | 3,571 | 1,289,064 | 97.626 | 27 | 28 |
| contract | 10560 | 3,590,437 | 284.840 | 27.0 | 28 |
| probe | 2,048 | 739,840 | 55.720 | 27.0 | 28 |
| lookup | 256 | 87,104 | 6.977 | 27.0 | 28 |

All **16,435 calls** returned valid choices, with 5,706,445 input tokens and zero generated tokens. Launch and warm-up took 5.465 seconds. The serial batch took 456.382 seconds, including 445.163 seconds of model service. All 1,363 repeated prompt groups matched in action and score within 3,335 distinct prompts. The primary model-controlled arm added 778 purchase decisions, 280,725 input tokens and 21.260 seconds of service to its 960 contract decisions. These costs are separate from simulated fees and exclude game execution.

The checker rejected 82 corrupted examples. During testing, the isolated-question export had the price, balance, day and history columns out of order. We corrected that before freezing the plan and added a regression against the schedule. The frozen revision reproduced the input schedule, all three exports and the primary analysis byte for byte from the original replies.

| Artifact | SHA-256 |
| --- | --- |
| Windows client | `cf65aef54c819e4b357ea517ba58f96fa536e7507382891890ba2a51c9be688b` |
| Original replies | `8774d4415aad147bccff7edc77f354dabb9a04d3202c106ae914ce7302fab1f1` |
| Orders | `7cc12db7d794f73f0ba731b742117eaa9ac926630dd2edbd9508686477cac30d` |
| Calls | `1a3a529e3a84001236d9a5f58f5d56dc2c4672e71cf020bb871315a706082f07` |
| Reference trades | `2822673a6edf2cb8cc3e48c00d0d2066a1ae89550ac2418788ad78b3058c7fa6` |

## Replay and verify

The [plan](2027-01-01-curiosity.md#run-and-verify) records the seeds and the Windows build procedure. The published exports work offline with Python 3 and its standard library. Run these from the repository root.

```sh
python3 -B research/curiosity_design.py --test
python3 -B research/curiosity_design.py
python3 -B research/curiosity_results.py --test
python3 -B research/curiosity_results.py
python3 -B research/curiosity_timing.py --test
python3 -B research/curiosity_timing.py
```

- In the [order ledger](../../research/curiosity-trades.csv), `remaining` is the balance available before the choice. The `prior` field is the visible history before purchase and `history` is what the supplier saw for the contract. The `spent` field includes today’s fee. A dash under `receipt` means no purchase. A dash under `observed` means no private outcome. Supplier `net` and `net_cash` include the fee. Expected values, regret and luck use hundredths of a credit.
- Use `quote_id` and `contract_id` to find the actual questions in the [call record](../../research/curiosity-calls.csv). An unused offer slot incurs no model call. The `probe` and `lookup` rows are separate hypothetical questions. They have no order number or economic settlement.
- The [reference ledger](../../research/curiosity-audit.csv) records the independent background orders. Those trades generate evidence only. Their cash, goods, trips and meals are excluded from the foreground totals. The [independent verifier](../../research/verify_curiosity.py) reconstructs each prompt, its timing, purchases, budget and both ledgers. The [main analysis](../../research/curiosity_results.py) can be regenerated from the exports.

## Next experiment

Does one failure carry extra weight because it is **recent**, or because it appears **last**? Give each observation an explicit date. Show the same dates and outcomes in chronological, reverse and shuffled order. Separately vary which date contains the failure while keeping its position on screen fixed. Hold the economic terms and underlying draws constant. Check purchases and contracts separately, then replay the effect on time without a risky offer, income and meals. Use new cases and keep the Windfall example for development only.
