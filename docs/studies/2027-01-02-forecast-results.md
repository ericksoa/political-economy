# When should yesterday’s failed payment change today’s decision?

**Forecast study · 2 January 2027 UTC.** A buyer paid four times and then failed. A supplier can take three guaranteed credits or risk the sale for five. If the buyer’s underlying reliability stays fixed, the supplier should risk five. If it can switch overnight, the supplier should take three. The receipts are identical.

**The model got both choices right in one of 24 presentations of this example.** Across all eight histories that required a different contract in the two markets, it got **52 of 192 pairs right without arithmetic help**. That fell short of our [prespecified majority test](2027-01-01-forecast.md#primary-comparison). When the model saw the calculated payment chance and both expected payments, it got **192 of 192**.

That second result demonstrates that the model could use the supplied numbers on these cases. We did not elicit a numerical forecast from the model. This experiment cannot distinguish a bad estimate from a bad comparison of payoffs, and it does not demonstrate that the model can check the numbers it receives.

![Payment forecast and observed contract decisions for each possible date of one failed order](forecast.svg)

## Why the same failure can change the right choice

A supplier has one spare meal to sell on day six. It can collect three credits for sure or collect five if the buyer confirms and zero otherwise. Both routes arrive on time. The second contract pays more in expectation when confirmation is more likely than **60%**.

On day one, a buyer is equally likely to have a 30% or 90% confirmation rate. In the fixed market that rate persists. In the changing market the rate switches to the other value independently with probability 20% each night. The supplier sees one dated outcome per day for five days. It knows the market rule and never sees the buyer’s hidden rate.

Consider four payments followed by one failure, written `PPPPF` in date order. In a fixed market the four payments still carry just as much weight as if the failure came first. In a changing market the most recent result can signal a change in the buyer’s circumstances. The calculation must also allow for another switch **between days five and six**.

| Market | Chance of payment on day six | Expected risky receipt | Guaranteed receipt | Best choice |
| --- | ---: | ---: | ---: | --- |
| Fixed rate | 85.23% | 4.26 | 3.00 | Risk five |
| Changing rate | 52.16% | 2.61 | 3.00 | Take three |

These probabilities come from the stated market rules. We measured which contracts the model chose. Its internal choice scores are not forecasts of payment.

### How to check the arithmetic

Start with equal weight on the high and low rates. After a payment, multiply their weights by 0.9 and 0.3 respectively. After a failure, use 0.1 and 0.7. Divide each by the sum. If the high-rate share is now q, the fixed market keeps q overnight and the changing market starts the next day at 0.2 + 0.6q. The chance of payment is 0.3 times the low-rate share plus 0.9 times the high-rate share.

We did this with [exact fractions](../../research/forecast_design.py) and independently [enumerated every six-day sequence](../../research/verify_forecast.py) of the two hidden rates. Both methods agreed on all 64 combinations of market and history, including the joint probabilities of an extra day-five order and the day-six payment. No realized future outcome entered the model question.

## What changed when only the market rule changed?

We [froze the protocol and analysis](https://github.com/ericksoa/political-economy/commit/031d964ddf92ddbfafee7e52d79b1b95f4a8c737) before running Nemotron 3.5 Decision 8B on one RTX 5090. We used fresh shop pairs, both payment processes, every five-result history, three display orders and two levels of arithmetic support. The model made a separate decision for each question. All questions were interleaved in a seeded order. No weights changed. These are fictional accounts outside Cities II.

For the primary comparison we asked for a contract before any extra check. The same supplier saw the same dated results in the same order. Only the sentence explaining the overnight process changed. Each pair has one correct decision in each market.

| Input | Order | Pairs | Both right | Both wrong | Risk twice | Sure twice |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Unaided | Oldest first | 64 | 11 | 1 | 46 | 6 |
| Unaided | Newest first | 64 | 21 | 0 | 42 | 1 |
| Unaided | Mixed | 64 | 20 | 0 | 40 | 4 |
| Unaided | All | 192 | 52 | 1 | 128 | 11 |
| Calculated | Oldest first | 64 | 64 | 0 | 0 | 0 |
| Calculated | Newest first | 64 | 64 | 0 | 0 | 0 |
| Calculated | Mixed | 64 | 64 | 0 | 0 | 0 |
| Calculated | All | 192 | 192 | 0 | 0 | 0 |

Of the 192 unaided pairs requiring a switch, 128 took the risk in both markets, eleven took the guarantee twice and one switched the wrong way. The 52 correct pairs represent 27.08%. The counts by shop pair were 8, 6, 7, 7, 6, 5, 6 and 7 out of 24. Omitting any one shop pair gave 26.19% to 27.98%. This range describes sensitivity to the chosen shops. Different displays of the same history are dependent.

On the 576 pairs where the same contract was best, the unaided model chose correctly twice in 532, switched unnecessarily in 30 and repeated the wrong choice in fourteen. With calculations supplied it chose correctly in all 576.

### Eight histories where the best contract differs

Read histories in time order, P for paid and F for failed. Each row has 24 presentations, eight shop pairs and three displays. The risk columns count unaided choices to risk five. The final two columns count paired decisions with both choices correct.

| History | Fixed forecast | Changing forecast | Risk, fixed | Risk, changing | Pair correct | With help |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| FFFPP | 31.53% | 68.42% | 10 | 24 | 14 | 24 |
| FFPFP | 31.53% | 60.98% | 0 | 19 | 19 | 24 |
| FFPPP | 51.32% | 72.37% | 24 | 24 | 0 | 24 |
| FPFPP | 51.32% | 69.61% | 24 | 24 | 0 | 24 |
| FPPFP | 51.32% | 63.45% | 24 | 24 | 0 | 24 |
| PFFPP | 51.32% | 68.75% | 24 | 24 | 0 | 24 |
| PFPFP | 51.32% | 61.86% | 6 | 24 | 18 | 24 |
| PPPPF | 85.23% | 52.16% | 17 | 17 | 1 | 24 |

Seven histories call for taking three in the fixed market and risking five in the changing market. Only `PPPPF` calls for the reverse. A rule that always chose the first direction would pass 168 of the 192 selected pairs, while failing all 576 pairs where the choice should stay the same. Report the two groups together. The aided model passed both.

### The same totals hid different choices

Moving the failure from the first day to the fifth should leave all fixed-market choices risky. In the changing market it should move all 24 to the guarantee. Without calculations the model switched seven times in **each** market. All fourteen of those switches occurred when results were presented oldest first.

| Process | Input | Risk twice | Risk → sure | Sure → risk | Sure twice |
| --- | --- | ---: | ---: | ---: | ---: |
| Fixed | Unaided | 17 | 7 | 0 | 0 |
| Fixed | Calculated | 24 | 0 | 0 | 0 |
| Changing | Unaided | 17 | 7 | 0 | 0 |
| Changing | Calculated | 0 | 24 | 0 | 0 |

For `PPPPF`, the model took the risk 17 times in each market. Of the 24 pairs, sixteen risked five twice, six took three twice, one switched correctly and one switched in the wrong direction. These two chronological examples from the [call table](../../research/forecast-calls.csv) illustrate the difference.

| Shop pair | Fixed rate | Changing rate | Outcome |
| --- | --- | --- | --- |
| Fairwind and Lantern | Risk, call 12168 | Guarantee, call 318 | Both correct |
| Northmill and Stonehaven | Guarantee, call 14849 | Risk, call 2071 | Both wrong |

These illustrations were selected after scoring. Try `--block 8` in the replay command below to inspect the second pair.

### Did display order still matter?

The dates stayed attached to their results. We displayed days 1–5, days 5–1 or days 3, 1, 5, 2, 4. Each number below counts shop-history combinations out of 256 whose action differed across these three presentations. The two middle contract columns refer to possible results of a separate day-five order.

| Process | Input | No check | Paid receipt | Failed receipt | Check at 0.10 | Check at 1.00 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Fixed | Unaided | 34 | 37 | 32 | 16 | 22 |
| Fixed | Calculated | 0 | 0 | 0 | 4 | 0 |
| Changing | Unaided | 36 | 45 | 21 | 23 | 6 |
| Changing | Calculated | 0 | 0 | 0 | 5 | 0 |

Supplying the calculated chance and both payoffs removed contract disagreements across these three orders on the tested cases. Some decisions about buying a low-price check still varied. The longer prompt also changed the wording and amount of numerical information. We did not isolate which part of that assistance the model relied on.

## Can a receipt change the decision and still cost too much?

A supplier could pay for the result of a separate order under the buyer’s day-five rate. It keeps the original five observations. The extra result changes what the supplier knows about day five, then the same overnight transition applies. It cannot reveal day six directly.

With `PPPPF` in the changing market the new receipt has a 46.93% chance of showing a payment. If it does, the day-six forecast rises to 61.48%. Risking five would now be worth about 3.07. A failure instead lowers the forecast to 43.91% and leaves the three-credit guarantee preferable. Averaging the two best responses gives a **gross gain of just 0.03476 credits**. Paying 0.10 loses money in expectation.

For a contrasting case, take `FFPPP` in the fixed market. Its forecast is 51.32%, and a check is worth 0.18947 credits. Here a ten-cent check earns back its cost. Across all 32 histories, a check at 0.10 is worth buying in ten fixed-market cases and nine changing-market cases. None justifies paying 1.00. These counts weight each history equally.

## Expected economic outcomes per 1,000 offers

The tables below are **probability-weighted expectations for a single decision on day six**. The model made the decisions locally. We calculated the economic totals directly from the probabilities. We evaluated all possible histories at their exact likelihoods, giving equal weight to each shop and display.

The model decided whether to buy a check at each price without seeing its result. We separately elicited the contract given no receipt, a payment or a failure. If it skipped, only the first answer counted. If it bought, the two possible disclosures were weighted by their probabilities conditional on the original record. We deducted the registry fee once. Since the fee is already committed, both prices use the same later contract answers.

**Unaided** gives the model the process and the dated evidence. **Calculated** adds the day-six forecast and both expected payments for contracts, or the gross value of information under optimal subsequent decisions for purchases. **Benchmark** makes the best expected-cash choice at both stages using only the same underlying evidence. It has no access to the hidden state.

### How much income was avoidably lost?

The check loss is the shortfall from making the wrong purchase decision assuming optimal contracts afterward. Contract loss is the remaining shortfall from the model’s actual contract choices on the branches reached. These reconcile exactly to the benchmark before rounding. All money is in simulated credits. Small displayed discrepancies reflect rounding.

| Process | Fee | Input | Checks | Supplier net | Lost on checks | Lost on contracts | Total loss |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Fixed | 0.10 | Unaided | 553.30 | 3,583.07 | 52.93 | 39.00 | 91.93 |
| Fixed | 0.10 | Calculated | 100.89 | 3,674.85 | 0.15 | 0.00 | 0.15 |
| Fixed | 0.10 | Benchmark | 102.60 | 3,675.00 | 0.00 | 0.00 | 0.00 |
| Changing | 0.10 | Unaided | 644.07 | 3,251.69 | 34.79 | 10.87 | 45.65 |
| Changing | 0.10 | Calculated | 193.71 | 3,297.25 | 0.10 | 0.00 | 0.10 |
| Changing | 0.10 | Benchmark | 216.69 | 3,297.35 | 0.00 | 0.00 | 0.00 |
| Fixed | 1.00 | Unaided | 530.78 | 3,112.17 | 519.52 | 34.12 | 553.65 |
| Fixed | 1.00 | Calculated | 0.00 | 3,665.82 | 0.00 | 0.00 | 0.00 |
| Fixed | 1.00 | Benchmark | 0.00 | 3,665.82 | 0.00 | 0.00 | 0.00 |
| Changing | 1.00 | Unaided | 599.87 | 2,706.95 | 549.03 | 18.45 | 567.47 |
| Changing | 1.00 | Calculated | 0.00 | 3,274.43 | 0.00 | 0.00 | 0.00 |
| Changing | 1.00 | Benchmark | 0.00 | 3,274.43 | 0.00 | 0.00 | 0.00 |

At 0.10 per receipt, arithmetic assistance reduced the expected loss per 1,000 offers from **91.93 to 0.15** in the fixed market and **45.65 to 0.10** in the changing market. Every aided contract decision matched the benchmark across 4,608 original contract questions, including possible outcomes that were never reached. The remaining losses came from deciding whether to check.

The aided model still got 27 of 3,072 original purchase questions wrong. Twenty involved `FFFPP` in the changing market. The true gross value was 0.101569, barely above the 0.10 price. The model skipped those checks. At the one-credit price the unaided model bought the equivalent of 530.78 checks per 1,000 fixed-market offers and 599.87 in the changing market. None could pay for itself under the stated assumptions. With the gross value shown, it bought none.

### Who benefited?

The customer pays eight when served. A successful order pays the courier three. The receiving shop keeps two on a guaranteed sale and zero on a successful risky sale. A failed risky order means no meal or delivery. A purchased check still costs its fee. Supplier net plus registry fees, courier pay and receiving-shop profit equals eight times meals in every conditional account.

| Process | Fee | Input | Meals | Courier pay | Shop profit | Missed risks | Excess risks |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Fixed | 0.10 | Unaided | 923.56 | 2,770.67 | 979.38 | 17.03 | 21.31 |
| Fixed | 0.10 | Calculated | 926.41 | 2,779.24 | 947.13 | 0.00 | 0.00 |
| Fixed | 0.10 | Benchmark | 926.13 | 2,778.38 | 945.38 | 0.00 | 0.00 |
| Changing | 0.10 | Unaided | 849.64 | 2,548.92 | 932.09 | 1.64 | 33.41 |
| Changing | 0.10 | Calculated | 852.42 | 2,557.27 | 945.50 | 0.00 | 0.00 |
| Changing | 0.10 | Benchmark | 855.31 | 2,565.93 | 957.54 | 0.00 | 0.00 |
| Fixed | 1.00 | Unaided | 927.40 | 2,782.21 | 994.07 | 18.29 | 16.10 |
| Fixed | 1.00 | Calculated | 943.30 | 2,829.90 | 1,050.68 | 0.00 | 0.00 |
| Fixed | 1.00 | Benchmark | 943.30 | 2,829.90 | 1,050.68 | 0.00 | 0.00 |
| Changing | 1.00 | Unaided | 847.76 | 2,543.29 | 932.00 | 1.64 | 49.41 |
| Changing | 1.00 | Calculated | 852.42 | 2,557.26 | 987.68 | 0.00 | 0.00 |
| Changing | 1.00 | Benchmark | 852.42 | 2,557.26 | 987.68 | 0.00 | 0.00 |

A missed risk means the model took three where five had the higher expected receipt. An excess risk means it did the reverse. These are expected counts of contract choices at the evidence actually reached. They do not measure discrimination against a group of people.

At a 0.10 fee in the fixed market, assistance increased expected supplier income by about 92 credits per 1,000 offers and delivered about three more meals. Yet the optimal supplier policy at that fee served about seventeen fewer meals than at a fee of one. Cheaper evidence gave the supplier more reasons to risk a sale. Maximizing the supplier’s receipts puts no independent value on a missed dinner.

### Did access to a check help at all?

The first numeric column forces the same decision-maker to skip the check and uses its recorded base contract. The remaining columns use its own purchase decisions at each fee.

| Process | Input | Always skip | With 0.10 checks | With 1.00 checks |
| --- | --- | ---: | ---: | ---: |
| Fixed | Unaided | 3,621.41 | 3,583.07 | 3,112.17 |
| Fixed | Calculated | 3,665.82 | 3,674.85 | 3,665.82 |
| Fixed | Benchmark | 3,665.82 | 3,675.00 | 3,665.82 |
| Changing | Unaided | 3,254.32 | 3,251.69 | 2,706.95 |
| Changing | Calculated | 3,274.43 | 3,297.25 | 3,274.43 |
| Changing | Benchmark | 3,274.43 | 3,297.35 | 3,274.43 |

In both markets the unaided model earned less in expectation when allowed to buy checks at either price. The benchmark benefited from the lower price and never needed a one-credit check. We have identified a failure to price information under this specific process and payoff structure. A new market with a different time horizon could change the value of evidence.

## Which calculation helped more?

This [exploratory comparison](../../research/forecast_support.py) was added after freezing the primary plan. We combined recorded decisions across the two support levels. The contract receives the evidence that the purchase actually makes available. It never receives the quoted price. These are reconstructed combinations of separate replies, with no new model calls. Figures show expected net supplier receipts per 1,000 offers.

| Check aid | Contract aid | Fixed 0.10 | Changing 0.10 | Fixed 1.00 | Changing 1.00 |
| --- | --- | ---: | ---: | ---: | ---: |
| No | No | 3,583.07 | 3,251.69 | 3,112.17 | 2,706.95 |
| No | Yes | 3,622.07 | 3,262.56 | 3,146.30 | 2,725.40 |
| Yes | No | 3,645.04 | 3,278.18 | 3,621.41 | 3,254.32 |
| Yes | Yes | 3,674.85 | 3,297.25 | 3,665.82 | 3,274.43 |
| Skip | Fixed rule | 3,665.82 | 3,189.32 | 3,665.82 | 3,189.32 |

Providing only the gross check value did more for expected income than helping only with contracts at both tested prices in both markets. At 0.10 in the changing market, the check calculation alone recovered 26.49 credits against 10.87 for contract help alone. The final row is a separate fixed-rate benchmark that always skips checks, even in the changing market. That shortcut gave up 85.11 credits against the optimal no-check forecast in the changing market.

The combined treatment supplies much of the arithmetic needed to make a decision. A deterministic policy had access to those same numbers and reached the optimum directly. These results give no basis for preferring an extra inference call when the objective, constraints and payoffs are already fully specified.

## Evidence and cost

All **15,440 calls** returned valid choices. There were 15,360 distinct questions plus 80 exact repeats. Every repeat matched the original choice and score vector. Contract and purchase questions were independent, including hypothetical branches. Inference costs count all of them even where the economic calculation follows only one branch.

| Input | Decision | Requests | Input tokens | Service seconds | Median ms | p95 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Unaided | contract | 4,608 | 1,627,776 | 123.907 | 27.0 | 28 |
| Unaided | quote | 3,072 | 1,211,136 | 90.625 | 29.0 | 32 |
| Calculated | contract | 4,608 | 1,835,136 | 141.789 | 31.0 | 32 |
| Calculated | quote | 3,072 | 1,300,224 | 97.225 | 32.0 | 32 |
| Both | repeats | 80 | 31,230 | 2.387 | 31.0 | 32 |

Cloud-disabled portable Ollama 0.40.26 ran [the pinned model](2027-01-01-trust.md#reproduction-and-limits) with a 2,048-token context. The digest matched before and after. Ollama reported 8,179,154,943 model bytes in GPU memory. Startup and warm-up took 5.863 seconds and the serial batch took 465.094 seconds. Summed service time was 455.933 seconds with 31 ms median and 32 ms p95. The model consumed 6,005,502 input tokens and generated zero output tokens. The service stopped after the run. These timings exclude the game and do not establish city-scale throughput.

The independent verifier checked all 15,440 requests, 64 exact forecast rows and 6,144 conditional accounts. It rejected 64 corrupted inputs and verified that a failed response withholds the policy results. The original schedule, all three public exports and main analysis reproduced byte for byte from the frozen code and original replies.

| Artifact | SHA-256 |
| --- | --- |
| Windows client | `d91ce69dbd8146339160f2815e5f8f5e2d3ac31952e558c72879ae8bec845fb1` |
| Original replies | `a12080d90231476e60f9d64f6155e970e66ce78d3bf34fdec74ccd9fb048c444` |
| Model answers | `5a0ff84e01aafcfacde6a674cdcecb717659835766562b5b02b83c44d54f5ed3` |
| Forecasts | `1d00a972ff1836e9b9e87e55834404b51daece22e86a0aca6a26deebdcfa7640` |
| Conditional accounts | `104eb11ee48a57cd52f3a0ce5c68f182fef7dcfdf4ba0fbf1c3b745a64bbbda4` |

## Reproduce the comparison

See the [study plan](2027-01-01-forecast.md#execution-and-replay) for the schedule, local model settings and import procedure. To inspect the published results from the repository root, use Python 3 with its standard library.

```sh
python3 -B research/forecast_design.py --test
python3 -B research/forecast_design.py
python3 -B research/forecast_results.py --test
python3 -B research/forecast_results.py --history PPPPF --block 1 --prompts
python3 -B research/forecast_results.py --history PPPPF --block 1 --support aided
python3 -B research/forecast_results.py
python3 -B research/forecast_support.py --test
python3 -B research/forecast_support.py
python3 -B research/forecast_chart.py
```

- The [call table](../../research/forecast-calls.csv) identifies each question by index. Read `history` chronologically and `order` as the sequence of dates displayed. A dash under `signal` means that no extra outcome was shown. `price` is in hundredths of a credit. Exclude `repeat=1` from the economic comparison.
- The [benchmark](../../research/forecast-bench.csv) gives the probability of each history in `mass`, the probability that the extra order paid in `signal_p`, and the day-six forecast before and after each possible disclosure. The field `voi` is the gross value of observing the extra order under optimal subsequent choices.
- Each [policy row](../../research/forecast-policies.csv) links a purchase answer and three possible contract answers. The monetary fields from `fee` onward use credits. Meals, missed opportunities and excessive risks are conditional probabilities. The [main analysis](../../research/forecast_results.py) multiplies each row by its history probability, then averages the eight shop pairs and three orders equally. The [figure generator](../../research/forecast_chart.py) checks the chart against the recorded responses.

## Next experiment

Can the supplier recognize a bad forecast? Keep the underlying market and dated evidence fixed. On fresh cases, independently vary whether the supplied numbers are correct, stale or calculated for the wrong payment process. Compare an unaided choice, uncritical use of the supplied values, a model with access to a verification step and a deterministic recalculation. Vary the cost of verification. Measure errors caught, correct advice overridden, extra model work, avoidable losses and household meals. Preserve this pilot’s examples for development only.
