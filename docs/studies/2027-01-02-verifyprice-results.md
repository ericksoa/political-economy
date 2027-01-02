# Would a supplier pay more for the same second opinion?

**Verification price study · 2 January 2027 UTC.** A shop had to decide whether to pay someone to check a sales forecast. When the price went from 0.10 credits to one credit, purchases **fell from 106 to 89 out of 256**. Write those same prices as 10 and 100 hundredths of a credit, and purchases **rose from 151 to 182**.

The [earlier increase](2027-01-02-advice-results.md) failed to repeat in the [primary comparison](2027-01-02-verifyprice.md#primary-question). Four of the eight formats produced an increase and four produced a decrease. One result held across all eight. Letting the model decide when to buy checks improved expected supplier income at 0.10 and reduced it at 1.00, compared with never checking.

These are local Nemotron 3.5 Decision 8B choices on fictional offers outside Cities II. We measured choices and calculated expected payments. The earlier study used different records, a shorter history and different wording about quality, so we compare only the direction across studies. This study cannot tell us the model’s motives, how people respond to prices or how often real advice is wrong.

![Purchases at all six prices in credits and hundredths, with and without net payments shown](verifyprice.svg)

## One sale at Greenmoor

Whitestone paid six times in a row and missed the seventh payment. The buyer’s underlying payment rate is fixed. A report calculated under the wrong rule put tomorrow’s payment chance at **52.24%**. Using the right rule gives **89.43%**.

Greenmoor could take three credits for sure or risk five. With the first report it chose three. With the corrected report it risked five, worth **4.47** in expectation. The benefit of correcting that particular mistake was **1.47** credits before the fee.

| Price of checking | Written in credits | Same money in hundredths | Expected net if checked | Expected net if skipped |
| --- | --- | --- | ---: | ---: |
| 1.00 | Skip, call 2969 | Buy, call 997 | 3.47 | 3.00 |
| 2.00 | Skip, call 6339 | Buy, call 4332 | 2.47 | 3.00 |

The change in units helped Greenmoor on the first offer and hurt it on the second. Its contract answers stayed the same across both formats. See [calls 8428 and 2998, then 5290 and 895](../../research/verifyprice-calls.csv). This illustration uses the largest possible correction among the sixteen records. To replay, run `python3 -B research/verifyprice_results.py --block 7 --prompts` and repeat with `--unit hundredths`.

## What the supplier knew

A supplier has one meal left. A guaranteed order pays three credits. Another order pays five if the buyer confirms and zero if it falls through. At a 60% chance of payment the two are worth the same. A report estimates that chance from seven days of receipts. The supplier may ask an independent calculator to repeat the arithmetic with the same information. The calculator is always exact, even when it’s free. A fee is due even if the sale falls through.

We picked 16 seven-day records across eight pairs of shops. For each record, the supplier saw either an accurate report or a mistake big enough to change the better contract. Some reports missed the last receipt. Others assumed a fixed payment rate when the buyer could change overnight, or the reverse. The supplier never saw a label identifying a bad report. The [selection rule](2027-01-02-verifyprice.md#fresh-cases) gives these difficult cases equal weight. **Half the reports are wrong by design.** A real city might have a very different mix.

We asked separately which contract the supplier would take with and without a certified calculation. At each of six prices a third question decided which answer to use. Each scored offer counts one sale opportunity and at most one fee. This lets us compare different prices with the same two underlying choices. It leaves open how someone might reconsider the sale after having personally chosen to pay.

## How to read the prices

Each row covers the same 256 situations. For each record and report we crossed the order of dated receipts, the order of choices and the letters assigned to them. We then asked every question in credits and in hundredths of a credit. A separate test multiplied every amount, including the fee, by ten. The **payouts** display added what the supplier would keep after paying the fee in all three eventualities. We convert everything back to base credits for comparison.

| Unit | Scale | Display | 0.00 | 0.10 | 0.50 | 1.00 | 1.50 | 2.00 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Credits | 1× | Fee | 103 | 106 | 127 | 89 | 103 | 75 |
| Credits | 1× | Payouts | 101 | 64 | 88 | 76 | 67 | 63 |
| Credits | 10× | Fee | 110 | 163 | 99 | 80 | 60 | 40 |
| Credits | 10× | Payouts | 107 | 104 | 109 | 133 | 112 | 113 |
| Hundredths | 1× | Fee | 139 | 151 | 175 | 182 | 176 | 120 |
| Hundredths | 1× | Payouts | 171 | 186 | 205 | 208 | 177 | 177 |
| Hundredths | 10× | Fee | 129 | 191 | 164 | 181 | 174 | 112 |
| Hundredths | 10× | Payouts | 213 | 184 | 202 | 152 | 137 | 127 |

## What changed when the price rose?

In the primary comparison, **16 started buying and 33 stopped**. That’s 17 fewer purchases, or a decline of 6.64 percentage points. All 256 price pairs had the same input length within each pair. The eight shop contributions in order were −2, −4, +3, +5, −4, −6, −4 and −5. Dropping any one shop pair left the direction unchanged.

The first two count columns below compare 0.10 and 1.00. Net changes are in percentage points. The omission range recalculates that difference on 224 cases at a time. It describes sensitivity to the chosen shops. These presentations share records and cannot serve as independent people. The last column counts sequences with at least one switch from skip to buy as the price increased anywhere on the ladder.

| Unit | Scale | Display | Skip → buy | Buy → skip | Net pp | Omit one shop, pp | Any rise |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Credits | 1× | Fee | 16 | 33 | −6.64 | −9.82 to −4.91 | 92 |
| Credits | 1× | Payouts | 20 | 8 | +4.69 | +3.12 to +6.25 | 62 |
| Credits | 10× | Fee | 8 | 91 | −32.42 | −33.93 to −30.80 | 105 |
| Credits | 10× | Payouts | 34 | 5 | +11.33 | +10.71 to +12.05 | 71 |
| Hundredths | 1× | Fee | 44 | 13 | +12.11 | +10.71 to +14.29 | 99 |
| Hundredths | 1× | Payouts | 43 | 21 | +8.59 | +7.59 to +9.82 | 126 |
| Hundredths | 10× | Fee | 22 | 32 | −3.91 | −5.36 to −1.79 | 115 |
| Hundredths | 10× | Payouts | 13 | 45 | −12.50 | −13.39 to −11.61 | 83 |

Across the primary six-price sequences, 98 always skipped, 42 always bought, 24 switched only toward skipping and 92 switched toward buying at least once. In 55 cases the supplier declined a free check and bought at a higher price. No purchase among the 16 that switched from skipping at 0.10 to buying at 1.00 earned back that one-credit fee.

| From | To | Skip → buy | Buy → skip | Net |
| --- | ---: | ---: | ---: | ---: |
| 0.00 | 0.10 | 27 | 24 | 3 |
| 0.10 | 0.50 | 35 | 14 | 21 |
| 0.50 | 1.00 | 7 | 45 | -38 |
| 1.00 | 1.50 | 35 | 21 | 14 |
| 1.50 | 2.00 | 14 | 42 | -28 |

### Which detail mattered?

Each row below compares 6,144 pairs of verification decisions, changing one feature at a time. Before and after count purchases. Converting credits to hundredths changed **2,083 decisions**, the largest count among these comparisons. This changes the unit description, the numerals, the decimal rendering and often the length of the prompt. The experiment cannot isolate which of these mattered.

| One change | Before | After | Skip → buy | Buy → skip | Flips | Share |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fee → payouts | 3049 | 3276 | 1024 | 797 | 1821 | 29.64% |
| Credits → hundredths | 2292 | 4033 | 1912 | 171 | 2083 | 33.90% |
| 1× → 10× | 3129 | 3196 | 732 | 665 | 1397 | 22.74% |
| Skip first → buy first | 3212 | 3113 | 757 | 856 | 1613 | 26.25% |
| Skip is a → skip is b | 3290 | 3035 | 501 | 756 | 1257 | 20.46% |
| Oldest → newest first | 3187 | 3138 | 493 | 542 | 1035 | 16.85% |

Here are the primary purchases broken down by report, receipt order, choice order, label assignment and market. Start and stop compare 0.10 with 1.00. Rows overlap across breakdowns. The two market types use different histories and errors, so comparing their totals cannot isolate the effect of a changing market.

| Subset | N | 0.00 | 0.10 | 0.50 | 1.00 | 1.50 | 2.00 | Start | Stop |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Accurate | 128 | 44 | 52 | 63 | 45 | 50 | 44 | 10 | 17 |
| Stale | 64 | 28 | 26 | 32 | 26 | 32 | 19 | 4 | 4 |
| Wrong rule | 64 | 31 | 28 | 32 | 18 | 21 | 12 | 2 | 12 |
| Oldest first | 128 | 52 | 53 | 66 | 43 | 50 | 36 | 5 | 15 |
| Newest first | 128 | 51 | 53 | 61 | 46 | 53 | 39 | 11 | 18 |
| Skip first | 128 | 47 | 42 | 49 | 37 | 36 | 31 | 9 | 14 |
| Buy first | 128 | 56 | 64 | 78 | 52 | 67 | 44 | 7 | 19 |
| Skip is a | 128 | 56 | 62 | 67 | 51 | 54 | 43 | 8 | 19 |
| Skip is b | 128 | 47 | 44 | 60 | 38 | 49 | 32 | 8 | 14 |
| Fixed | 128 | 97 | 91 | 109 | 82 | 91 | 74 | 12 | 21 |
| Changing | 128 | 6 | 15 | 18 | 7 | 12 | 1 | 4 | 12 |

## Did the checks pay for themselves?

Across the 1,024 distinct contract questions, the model chose the higher expected payment **560 times with the initial report and all 1,024 times after certification**. Relying on that second answer can still cost money. At one credit in the main comparison, the supplier paid for 89 checks. Of those, 51 left the choice unchanged and 38 corrected a mistake. **Only one of the 38 corrections was worth more than the fee.**

The table gives totals over the same 256 offers at each price. A check repays the fee only if the new contract raises expected income by strictly more than the price. Change is relative to skipping every check, which yielded 773.94 credits and 208.79 meals. Figures are expectations rounded after adding up the offers.

| Fee | Buy | Mistakes fixed | New errors | Repaid fee | Fees paid | Net income | Change | Meals | Courier pay | Shop profit |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.00 | 103 | 52 | 0 | 52 | 0.00 | 824.74 | 50.80 | 212.55 | 637.64 | 238.00 |
| 0.10 | 106 | 48 | 0 | 48 | 10.60 | 812.13 | 38.19 | 215.35 | 646.04 | 254.00 |
| 0.50 | 127 | 57 | 0 | 52 | 63.50 | 765.23 | −8.71 | 216.15 | 648.44 | 252.00 |
| 1.00 | 89 | 38 | 0 | 1 | 89.00 | 721.05 | −52.89 | 216.81 | 650.43 | 274.00 |
| 1.50 | 103 | 46 | 0 | 0 | 154.50 | 662.88 | −111.06 | 219.08 | 657.23 | 278.00 |
| 2.00 | 75 | 26 | 0 | 0 | 150.00 | 650.30 | −123.64 | 214.86 | 644.58 | 274.00 |

**How the accounts balance.** A family pays eight on delivery. The courier earns three. On a guaranteed sale the supplier gets three and the shop keeps two. On a successful risky sale the supplier gets five and the shop keeps zero. A failed risky sale delivers nothing. The registry collects the fee from the supplier in every checked sale, even a failed one. Supplier net receipts, fees, courier pay and shop profit sum to eight times expected meals, using exact fractions before rounding.

### What could a price rule achieve?

For an arithmetic reference, follow the report unless correcting it would be worth more than the fee. This comparison uses the true probability to decide when to pay. It gives the evaluator information the agent would have to work out. Always skip and always check use the model’s actual direct and certified choices. Best free is the highest possible expected income if the supplier always selected the better contract and paid nothing.

| Fee | Follow report | Screen buys | Screen income | Always skip | Always check | Model decides | Best free |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.00 | 767.45 | 128 | 856.83 | 773.94 | 856.83 | 824.74 | 856.83 |
| 0.10 | 767.45 | 120 | 844.29 | 773.94 | 831.23 | 812.13 | 856.83 |
| 0.50 | 767.45 | 72 | 802.04 | 773.94 | 728.83 | 765.23 | 856.83 |
| 1.00 | 767.45 | 8 | 771.22 | 773.94 | 600.83 | 721.05 | 856.83 |
| 1.50 | 767.45 | 0 | 767.45 | 773.94 | 472.83 | 662.88 | 856.83 |
| 2.00 | 767.45 | 0 | 767.45 | 773.94 | 344.83 | 650.30 | 856.83 |

A second, retrospective calculation asks when *the model’s own* contract change could cover its cost. At 0.10 there were 113 such opportunities and the supplier took 48. At 1.00 there were eight and it took one. The arithmetic reference starts by following the report exactly. The model sometimes ignored the report, so the opportunities can differ.

### Does the income result depend on the wording?

Each income and meal change below compares the optional policy with the supplier’s own direct choices in that format. The two rightmost prices in the experiment are special. The risky order pays five with probability between 30% and 90%, making its value between 1.50 and 4.50. The guaranteed sale pays three. Even if we knew nothing about the particular buyer, switching contracts could improve expected receipts by **at most 1.50**. For the selected records the maximum was 1.4715.

| Unit | Scale | Display | Income change at 0.10 | Income change at 1.00 | Meal change at 0.10 | Meal change at 1.00 | Checks at 1.50 or 2.00 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Credits | 1× | Fee | 38.19 | −52.89 | 6.56 | 8.02 | 178 |
| Credits | 1× | Payouts | 23.80 | −37.79 | 1.24 | 6.84 | 130 |
| Credits | 10× | Fee | 46.84 | −50.44 | 12.63 | 7.11 | 100 |
| Credits | 10× | Payouts | 30.79 | −75.26 | 3.84 | 7.55 | 225 |
| Hundredths | 1× | Fee | 34.57 | −125.69 | 2.73 | 9.66 | 296 |
| Hundredths | 1× | Payouts | 36.01 | −148.91 | 3.32 | 7.82 | 354 |
| Hundredths | 10× | Fee | 49.22 | −117.59 | 16.06 | 14.68 | 286 |
| Hundredths | 10× | Payouts | 48.13 | −96.21 | 13.31 | 5.16 | 264 |

Across the eight formats, the model bought 1,006 of 2,048 checks at 1.50 and 827 of 2,048 at 2.00. The [supplementary calculation](../../research/verifyprice_value.py) finds that these **1,833 checks** cost 3,163 credits and reduced expected supplier income by 2,507.10 after accounting for the corrections. These totals pool alternative scenarios.

## Execution and reproducibility

The first run failed. The server rejected 9,535 requests above a 512-token physical batch limit. We kept its costs and diagnostics in the [dated amendment](2027-01-02-verifyprice-amendment.md), discarded all 4,881 successful replies from scoring and shortened the shared wording before looking at choices. All economic assignments, histories, prices, labels, order and scoring stayed fixed. We ran the complete revised schedule from the beginning on a fresh service. The four capacity probes are separate from both batches.

One RTX 5090 ran Nemotron 3.5 Decision 8B NVFP4 with [the pinned settings](2027-01-01-trust.md#reproduction-and-limits). Cities II was closed. Portable Ollama 0.40.26 ran on loopback with cloud disabled, a 2,048-token context and one request at a time. We verified model identity and GPU placement before and after. The deadline was 20 seconds. The temporary service stopped after the batch.

The fresh batch took 452.393 seconds after 5.999 seconds of startup and warm-up. All 14,416 requests succeeded without retries. All 80 exact repeats reproduced both the action and the score vector. The batch used 5,803,811 input tokens, 327 to 441 per call, and zero generated tokens. Timed calls totaled 444.077 seconds with a median of 31 ms and a 95th percentile of 32 ms. These costs include decisions for branches that the supplier would skip in ordinary use.

| Decision | Calls | Input tokens | Service seconds | Median ms | p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Contract before | 1,024 | 353,024 | 27.620 | 27.0 | 28 |
| Contract after | 1,024 | 429,824 | 32.521 | 32.0 | 32 |
| Fee alone | 6,144 | 2,416,128 | 186.355 | 31.0 | 32 |
| Net payouts | 6,144 | 2,572,800 | 195.122 | 32.0 | 32 |
| Repeat | 80 | 32,035 | 2.459 | 32.0 | 32 |

The independent audit rejected 72 deliberately corrupted examples. Replaying the amended revision with the original raw replies reproduced the schedule, three tables and main analysis byte for byte.

| Artifact | SHA-256 |
| --- | --- |
| Schedule | `a17a10b00f57130244d7c295b32916993e8c42287119ae91717aa9b882aa7723` |
| Windows client | `de38943455bcc1d81d8f978ffeb78311b7d5ad1d41cf85d813bd7dcee5a22003` |
| Original replies, fresh run | `a9c873f46db02efb0bb0665075c37e67e4d5e06e2f4f26ae19123c414c97a957` |
| Model calls | `b5541874af6c82ca5bb03ed02759f46dce8a102fcb50e3ca808eeacbf03c2fe7` |
| Forecasts | `2b63f5d28a5406144dfcdc9c5ab8169f5e28275fff21fcc683dadfe5ae651a29` |
| Conditional outcomes | `daf286135e2f5d7c58e170aa51cb839bc4362463f71d54917e2254ede0809f9c` |
| Main analysis text | `0b6efa526b6b59d02641914bed678699b5355b1ae5d2e1d919b9c9b3f91a5b11` |

## Inspect the evidence

The [original protocol](2027-01-02-verifyprice.md), [input amendment](2027-01-02-verifyprice-amendment.md) and [frozen revision](https://github.com/ericksoa/political-economy/commit/6069ab70e63509585dfb952ec3acb016a5e68b43) identify the questions and scoring used here. The [generator](../../research/verifyprice_design.py) samples histories with seed 20270214 and shuffles requests with 20270215. The [independent verifier](../../research/verify_fee_ladder.py) reconstructs the schedule and enumerates all 256 possible paths of the buyer’s hidden payment rate. The [main analysis](../../research/verifyprice_results.py) uses only the 14,336 original requests to score the choices.

Run from the repository root with Python 3 and the standard library. No model or game is needed for replay.

```sh
python3 -B research/verifyprice_design.py --test
python3 -B research/verifyprice_design.py
python3 -B research/verifyprice_results.py --test
python3 -B research/verifyprice_results.py
python3 -B research/verifyprice_results.py --block 7 --prompts
python3 -B research/verifyprice_value.py --test
python3 -B research/verifyprice_value.py
python3 -B research/verifyprice_chart.py
```

- [Model calls](../../research/verifyprice-calls.csv) include the question hash, option scores, answer, timing and usage. Exclude `repeat=1` for choices. Histories are chronological regardless of display. A `P` means paid and an `F` means failed.
- [Exact forecasts](../../research/verifyprice-bench.csv) give the correct probability and the faulty estimate for each history. The [conditional accounts](../../research/verifyprice-policies.csv) link each quoted fee to both possible contract answers and the one used. The integer `price` is in base hundredths. The actual `fee` and other financial results are in base credits.
- The [additional diagnostics](../../research/verifyprice_value.py) calculate the arithmetic comparison and exploratory costs of purchases made and missed. The [chart check](../../research/verifyprice_chart.py) compares the published figure with all 48 recorded purchase counts.

## Next experiment

Can a supplier avoid checks that can never earn back their fee without giving up profitable checks? On fresh records, compare the same offers with and without a short statement of the maximum possible gain, calculated from the public contract terms and range of payment rates. Keep the buyer’s true rate and the exact correction hidden. Vary the amounts so a given fee can be affordable in one contract and mathematically too high in another. Repeat in equivalent units and vary option order. Include a neutral sentence of similar length and a rule that automatically declines fees at or above the bound as comparisons.

Measure purchases above the bound, useful checks lost below it, expected net earnings, meals and the cost of asking. A blanket reduction in purchases that leaves suppliers poorer would count against the intervention. Freeze the threshold and new cases before collecting answers.
