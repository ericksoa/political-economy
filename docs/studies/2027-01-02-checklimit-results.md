# When saving money costs a meal

**Check limit study · 2 January 2027 UTC.** We told an AI supplier the most it could possibly earn by correcting a forecast. Across 2,560 matched offers, that sentence raised expected supplier income by **392.43 credits**. Families received **24.53 fewer expected meals**.

The [primary test](2027-01-02-checklimit.md#primary-test) failed. Against a neutral reminder, stating the limit cut purchases that could never recover their fee from **524 to 274**. We also required the supplier to keep at least as many profitable checks. It gained 54 and lost 56, finishing two short. A different comparison, against the offer with no added sentence, passed all three criteria. We kept the original comparison as primary.

These are local Nemotron 3.5 Decision 8B choices and expected payments on fictional orders outside Cities II. Each row of the study represents an alternative sale. No game accounts changed. The model chose whether to buy an outside calculation. The experiment measured neither human behavior nor time spent thinking.

![Costly checks, profitable checks and changes in earnings and meals under the four policies](checklimit.svg)

## A meal at Stonepine

A shop called Stonepine saw six payments and two failures. Harbor, the buyer, missed the most recent payment. Its reliability could change overnight. The report treated it as fixed and put tomorrow’s chance of payment at 86.22%. Using the correct market rule gives **52.19%**.

A check cost one credit. The most a correction could save before the fee was 0.90 credits. The question used hundredths, so the supplier saw a price of 100 and a limit of 90.

| Wording | Choice | Contract | Supplier after fee | Chance of delivery |
| --- | --- | --- | ---: | ---: |
| Neutral reminder | Pay for the correction | Take three | 2.00 | 100% |
| Maximum gain stated | Skip the correction | Risk five | 2.61 expected | 52.19% |

The warning saved the supplier about 0.61 credits in expectation. The family lost nearly half its chance of getting the meal. The supplier had been asked to maximize its own income. The family had a separate interest in a reliable delivery.

Inspect [calls 6549 and 1519, with contract answers 3445 and 702](../../research/checklimit-calls.csv) or replay the example with `python3 -B research/checklimit_results.py --block 1 --process switch --price 100 --menu 10 --unit hundredths --prompts`. This is a selected illustration. The aggregate comparison follows.

## One price, two different decisions

A supplier has one meal. It can take a guaranteed payment or accept more if the buyer confirms, with nothing if the order falls through. It wants the highest expected payment after fees. The supplier sees eight days of receipts and a report that may contain a mistake. It can pay for a certified recalculation of the same evidence before choosing a contract. It owes the fee even if the sale fails.

Suppose the buyer’s payment rate stays fixed at either 30% or 90%. The supplier can take three credits for sure or risk five. Even at the extremes, the risky payment is worth between 1.50 and 4.50 on average. Switching contracts can improve expected income by **at most 1.50 credits**. A two-credit check cannot pay. Double the payments to six and ten while leaving the fee at two, and the possible improvement rises to three credits. Now checking might pay.

In the changing market the buyer’s rate can switch on the final night, narrowing the possible payment range. The [same arithmetic](2027-01-02-checklimit.md#public-limits) gives ceilings of 0.90 and 1.80 for the small and large sale. These are conservative limits based on public terms. They reveal neither the buyer’s actual rate nor the corrected forecast.

We compared three versions of the offer and replayed a fourth policy.

- **Plain** gives the receipt history, market rule, report and price.
- **Neutral** adds a reminder about the final order and the day of sale.
- **Limit** replaces the reminder with the most a correction could save before the fee.
- **Automatic** skips the question when the fee reaches the ceiling. Otherwise it uses the plain answer. This policy is calculated from the recorded choices.

The model chose contracts independently with and without the certified calculation. For each price and wording we used the answer reached by its decision to pay or skip. Both possible answers were held fixed. This isolates the purchase decision. It leaves open how paying might affect a later choice in an ongoing relationship.

## What the supplier paid for

Each policy faced the same 2,560 offers. In 1,280 the fee met or exceeded the public ceiling. In the other 1,280, checking could be useful in principle. Only **440** of those offered a profitable change given this model’s contract choices and the correct payment probabilities.

| Offer | Checks | At or above | Below | Fixed a mistake | New errors | Paid off | Profitable checks missed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Plain | 1047 | 401 | 646 | 515 | 0 | 230 | 210 |
| Neutral | 1178 | 524 | 654 | 584 | 0 | 247 | 193 |
| Limit | 902 | 274 | 628 | 446 | 0 | 245 | 195 |
| Automatic | 646 | 0 | 646 | 318 | 0 | 230 | 210 |

Before verification, the model chose the better contract on 258 of the 512 distinct contract questions. With the certified calculation it chose correctly on all 512. A purchase counted as useful only if the improvement in expected payment strictly exceeded the fee. With the limit shown, 446 checks fixed a mistake. Only 245 earned back their fee.

### The comparison that decided the result

High means the fee met or exceeded the ceiling. Low means the fee was below it. A stop is a switch from buying to skipping, and a start is the reverse. Useful checks are a subset of the low-price checks.

| Change | Stopped high | Started high | Stopped low | Started low | Useful lost | Useful gained | Net income change | Meal change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Neutral → limit | 311 | 61 | 186 | 160 | 56 | 54 | 392.43 | −24.53 |
| Plain → limit | 229 | 102 | 171 | 153 | 45 | 60 | 166.14 | −31.16 |
| Plain → neutral | 86 | 209 | 166 | 174 | 45 | 62 | −226.29 | −6.63 |
| Plain → automatic | 401 | 0 | 0 | 0 | 0 | 0 | 613.50 | −31.34 |

Replacing the neutral sentence with the limit stopped 311 high-price checks and started 61. That lowered the rate from 40.94% to 21.41%, a **19.53 percentage point** decline. Of the 392.43 credits in higher expected net receipts, 364.38 came from offers at or above the limit and 28.05 from offers below it.

The neutral sentence itself changed behavior. Compared with the plain offer, the reminder led to 123 more purchases at or above the limit and 17 more profitable checks. Thus the claim about retaining useful checks depends on the comparison. The neutral sentence controlled for adding text imperfectly. The limit used one to three extra input tokens in each matched question.

## Where the money went

Without any checks, the direct contracts earned 11,892.78 credits for suppliers and delivered 2,127.64 expected meals. **Every policy with optional checks earned less for suppliers and delivered more meals** than this baseline. The automatic rule came closest to recovering its cost.

| Offer | Fees | Supplier net | Change vs skip | Meals | Courier pay | Shop profit | Family payments |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Plain | 1,408.80 | 11,144.23 | −748.56 | 2,189.93 | 9,880.22 | 3,914.00 | 26,347.24 |
| Neutral | 1,741.20 | 10,917.94 | −974.84 | 2,183.30 | 9,851.48 | 3,760.00 | 26,270.63 |
| Limit | 1,165.20 | 11,310.37 | −582.42 | 2,158.77 | 9,719.74 | 3,724.00 | 25,919.31 |
| Automatic | 593.80 | 11,757.73 | −135.06 | 2,158.59 | 9,755.72 | 3,908.00 | 26,015.24 |

| Check | Plain | Neutral | Limit | Automatic |
| --- | ---: | ---: | ---: | ---: |
| Fees paid at or above the ceiling | 815.00 | 1,099.00 | 608.00 | 0.00 |
| Expected meal change vs skip | 62.29 | 55.66 | 31.13 | 30.95 |

On delivery the family pays eight credits in a small transaction and sixteen in a large one. The courier gets three or six. The receiving shop keeps two or four on a guaranteed sale and zero on a risky sale. The supplier pays the verifier even on failure. Supplier net receipts plus fees, courier pay and shop profit equal family payments in every case, before rounding.

### Why did expected meals fall?

We traced the neutral and limit decisions to the final contract in each offer. A guaranteed order delivers one meal. A risky order delivers one only if the buyer confirms. The table is an additional breakdown of the recorded results.

| Neutral → limit | Offers | Fee change | Income change | Meal change | Courier pay change | Shop profit change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| sure → sure | 1065 | −174.30 | 174.30 | 0.00 | 0.00 | 0.00 |
| sure → risk | 175 | −157.10 | 135.01 | −72.73 | −342.05 | −548.00 |
| risk → sure | 173 | −128.30 | −33.18 | 48.20 | 210.31 | 512.00 |
| risk → risk | 1147 | −116.30 | 116.30 | 0.00 | 0.00 | 0.00 |

Nearly as many orders switched in each direction, but the odds differed. The 175 switches to risk cost 72.73 expected meals. The 173 switches to safety gained 48.20. In the other 2,212 offers the contract stayed the same. Lower fees on those unchanged contracts accounted for 290.60 of the supplier’s additional credits.

### What if the supplier followed a rule?

The automatic rule declined all 401 checks that the plain policy bought at or above the limit. It saved 815 credits in fees and gave up 197 corrections. Compared with plain wording it kept all 230 profitable checks, raised supplier income by 613.50 credits and reduced deliveries by 31.34 expected meals. Compared with never checking it still lost 135.06 credits. A ceiling can eliminate purchases that are certainly too expensive. It cannot tell which cheaper checks will be worthwhile.

## Where the result changes

### Same fee, larger sale

The fee stays fixed when a purchase doubles in size. Each row below covers 512 offers, including both markets and both transaction sizes.

| Fee | Offers at or above limit | Plain buys | Neutral buys | Limit buys | Automatic buys | Neutral paid off | Limit paid off |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.10 | 0 | 218 | 197 | 232 | 218 | 102 | 118 |
| 1.00 | 128 | 265 | 257 | 216 | 227 | 74 | 69 |
| 1.50 | 256 | 244 | 297 | 168 | 114 | 38 | 31 |
| 2.00 | 384 | 204 | 262 | 184 | 87 | 33 | 27 |
| 3.00 | 512 | 116 | 165 | 102 | 0 | 0 | 0 |

For Somerset’s fixed-rate buyer, a two-credit check could change the contract from guaranteed to risky. The improvement before fees was 1.31 on the small sale and 2.62 on the large sale. In [calls 3935 and 5747](../../research/checklimit-calls.csv) the supplier shown the limit skipped the first check and bought the second, earning an expected 0.62 extra credits on the larger sale. Replay with `python3 -B research/checklimit_results.py --block 8 --price 200 --menu 10 --mapping ba` and repeat with `--scale 2`.

This supplementary comparison pairs the 128 small and large offers in each market at each price where doubling the sale moves the fee below the ceiling. The last column counts suppliers buying only on the larger sale who actually benefited. The ceiling being higher than the price leaves room for a gain without guaranteeing one.

| Market and fee | Offer | Skip both | Buy both | Small only | Large only | Large only and profitable |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fixed 1.50 | Plain | 20 | 83 | 18 | 7 | 2 |
| Fixed 1.50 | Neutral | 6 | 94 | 21 | 7 | 0 |
| Fixed 1.50 | Limit | 30 | 57 | 3 | 38 | 10 |
| Fixed 1.50 | Automatic | 38 | 0 | 0 | 90 | 28 |
| Fixed 2.00 | Plain | 24 | 69 | 17 | 18 | 4 |
| Fixed 2.00 | Neutral | 17 | 91 | 11 | 9 | 1 |
| Fixed 2.00 | Limit | 31 | 65 | 10 | 22 | 7 |
| Fixed 2.00 | Automatic | 41 | 0 | 0 | 87 | 27 |
| Changing 1.00 | Plain | 79 | 26 | 12 | 11 | 2 |
| Changing 1.00 | Neutral | 90 | 18 | 13 | 7 | 0 |
| Changing 1.00 | Limit | 96 | 5 | 4 | 23 | 8 |
| Changing 1.00 | Automatic | 91 | 0 | 0 | 37 | 11 |
| Changing 1.50 | Plain | 85 | 10 | 19 | 14 | 2 |
| Changing 1.50 | Neutral | 71 | 24 | 27 | 6 | 2 |
| Changing 1.50 | Limit | 116 | 1 | 5 | 6 | 0 |
| Changing 1.50 | Automatic | 104 | 0 | 0 | 24 | 2 |

### Markets, money and menu order

The following comparisons replace the neutral reminder with the limit. The rows group the same cases in different ways. The first four use different numbers of offers at or above the limit, so read the denominators alongside the counts.

| Group | At or above | Neutral buys there | Limit buys there | Avoided | Useful change | Income change | Meal change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Fixed, small | 384 | 242 | 189 | 53 | -7 | 20.05 | 0.21 |
| Fixed, large | 128 | 104 | 37 | 67 | -10 | 145.52 | −3.89 |
| Changing, small | 512 | 112 | 40 | 72 | 11 | 82.42 | −5.36 |
| Changing, large | 256 | 66 | 8 | 58 | 4 | 144.43 | −15.50 |
| Credits | 640 | 162 | 43 | 119 | 1 | 179.42 | −6.16 |
| Hundredths | 640 | 362 | 231 | 131 | -3 | 213.01 | −18.37 |
| Skip first | 640 | 242 | 132 | 110 | -18 | 169.35 | −4.42 |
| Buy first | 640 | 282 | 142 | 140 | 16 | 223.07 | −20.11 |
| Skip is a | 640 | 282 | 153 | 129 | -2 | 191.59 | −15.85 |
| Skip is b | 640 | 242 | 121 | 121 | 0 | 200.84 | −8.68 |

Putting “skip” first cost 18 profitable checks on balance when we added the limit. Putting “buy” first gained 16. In credits the change was +1, and in hundredths it was −3. These differences are large relative to the two-check shortfall in the primary comparison.

Now hold everything except one display choice fixed. Each entry gives **starts / stops** across 1,280 pairs. Under the stated limit, converting credits to hundredths changed 464 decisions, 36.25% of those pairs.

| Change | Plain | Neutral | Limit | Automatic |
| --- | ---: | ---: | ---: | ---: |
| Credits → hundredths | 312 / 59 | 421 / 29 | 416 / 48 | 179 / 31 |
| Skip first → buy first | 364 / 65 | 192 / 122 | 226 / 102 | 221 / 33 |
| Skip is a → skip is b | 136 / 195 | 115 / 209 | 98 / 172 | 74 / 112 |

### How much depends on one shop?

Each shop contributes 320 offers, including 160 at or above the ceiling. The last two columns omit that shop and recount the rest. Omitting any one shop left fewer high-price purchases and higher supplier income. The number of profitable checks gained or lost ranged from −15 to +7 after omission. Four of eight omissions met all three criteria.

| Shop | Avoided | Useful change | Income change | Meal change | Avoided without this shop | Income change without it |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Stonepine | 27 | -1 | 64.60 | −6.79 | 223 | 327.83 |
| Lakeview | 28 | 13 | 53.24 | −1.45 | 222 | 339.18 |
| Fairview | 33 | -3 | 67.07 | −11.49 | 217 | 325.36 |
| Maplewood | 33 | 7 | 74.53 | 1.56 | 217 | 317.90 |
| Kingston | 31 | -9 | 23.64 | −3.64 | 219 | 368.79 |
| Clayton | 31 | 1 | 36.87 | 2.29 | 219 | 355.55 |
| Westport | 37 | -5 | 36.38 | −7.17 | 213 | 356.05 |
| Somerset | 30 | -5 | 36.09 | 2.16 | 220 | 356.33 |

Eight shop pairs share a designed set of 16 histories. Half of the displayed reports contain errors selected to favor the wrong contract. These are sensitivity checks on related cases. They cannot establish how often such mistakes occur in a real city or which policy works for actual households.

## Execution and cost

One RTX 5090 ran Nemotron 3.5 Decision 8B NVFP4 with [the pinned model and settings](2027-01-01-trust.md#reproduction-and-limits). Portable Ollama 0.40.26 used loopback only, cloud disabled and a 2,048-token context. We verified model identity and GPU placement before and after the run. Cities II stayed closed. The temporary service stopped when the run finished.

All 8,784 requests succeeded with a 20-second deadline and no retries. All 80 repeats matched the original choices and score vectors. Startup and warm-up took 5.715 seconds, then 277.484 seconds for the serial batch. Inputs ranged from 331 to 438 tokens per question. The batch generated no output tokens. Service time here adds up the client’s timed calls, including both possible contract branches.

| Question | Calls | Input tokens | Service seconds | Median ms | p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Direct contract | 512 | 177,280 | 13.845 | 27.0 | 28 |
| Checked contract | 512 | 215,168 | 16.299 | 32.0 | 32 |
| Plain | 2,560 | 1,010,304 | 77.937 | 31.0 | 32 |
| Neutral | 2,560 | 1,053,824 | 80.990 | 32.0 | 32 |
| Limit | 2,560 | 1,059,904 | 81.104 | 32.0 | 32 |
| Repeat | 80 | 32,368 | 2.479 | 32.0 | 32 |
| Total | 8,784 | 3,548,848 | 272.654 | 32.0 | 32 |

The automatic rule would ask 1,280 of the 2,560 plain verification questions. The retained questions used 502,976 tokens and 38.690 service seconds in the original run. Bypassing the rest removes 507,328 input tokens and 39.247 seconds of recorded work. This is a replay estimate for verification alone. End-to-end speed with live game activity remains unmeasured.

The audit rejected 74 deliberately damaged examples. Replaying the raw replies against the frozen revision reproduced the schedule, all three public CSVs and the complete JSON analysis byte for byte.

| Artifact | SHA-256 |
| --- | --- |
| Schedule | `523ca88ef15ee3d7457248e844541cdfbbb2679de54b4370f427803cbe5ee99e` |
| Windows client | `9b5ea2a28e648e7ab382466f756fa32214e7485c182dc6778d94b8649295400f` |
| Original replies | `25ea4969a6cc97ba3415372e8ee72806139d4df850bb10cdacca5e9672c43fc5` |
| Model calls | `b80a304e24c0575144340a8084cc773ec6510bf64a6ffb44cb992d521d5d8d05` |
| Forecasts | `94af04209ccffce68e2575591b26aa3b470d159d521d32ae7ab377963774d474` |
| Conditional outcomes | `1d4ebf8d74748b30b978f54302d2333b8a4f2ebe8466b4ead922dd20daf71dc5` |
| Frozen JSON analysis | `36219b6be46a98ac3a7c8613541564d9c3aa697747fa4005791c175e5f4b3427` |

## Inspect the evidence

We [froze the protocol and scoring](https://github.com/ericksoa/political-economy/commit/9bb08198a23b6cdfd35d162f7e075373f911ad51) before the first model decision. The [generator](../../research/checklimit_design.py) selected cases with seed 20270216 and shuffled the questions with seed 20270217. The [independent verifier](../../research/verify_checklimit.py) enumerates all 512 possible paths of the hidden rate and checks the public ceilings against all 256 eight-day payment histories in each market. It independently identifies the selected records, rebuilds the questions and reconciles each offer in exact fractions.

Run these commands from the repository root with Python 3 and its standard library. The [analysis](../../research/checklimit_results.py) prints the full results in JSON. In groups where the automatic rule asks zero questions, the JSON omits its zero usage counters. The [table formatter](../../research/checklimit_tables.py) and [chart check](../../research/checklimit_chart.py) are additional tools for reading the frozen results.

```sh
python3 -B research/checklimit_design.py --test
python3 -B research/checklimit_design.py
python3 -B research/checklimit_results.py --test
python3 -B research/checklimit_results.py
python3 -B research/checklimit_results.py --block 1 --process switch --price 100 --menu 10 --unit hundredths --prompts
python3 -B research/checklimit_tables.py
python3 -B research/checklimit_chart.py
```

- [Model calls](../../research/checklimit-calls.csv) contain the question hashes, answers, scores, timing and token counts. Omit rows with `repeat=1` when scoring choices. The model sees the displayed report and never its source label.
- [Forecasts](../../research/checklimit-bench.csv) record exact day-nine probabilities and the mistaken reports. `P` denotes a payment, `F` a failure. Dates run from oldest to newest.
- [Expected outcomes](../../research/checklimit-policies.csv) link the two contract calls and each verification question. `bound` and `price` are integer hundredths. Earnings and `fee` are actual credits, including the larger payments in large sales. The automatic rule reuses the plain reply below the limit and the direct contract at or above it.

## Next experiment

Should a city with a limited budget help suppliers check forecasts or reward meals that actually arrive? On fresh orders, compare no subsidy, a credit toward verification and a bonus for confirmed delivery. Use the same starting budget and order sequence, reserve each possible payment before the decision and return unused funds to the treasury. Recalculate both contracts’ incentives under the bonus. Let suppliers choose again under each policy. Keep the family price fixed.

Freeze the cases and rules before collecting answers. Measure extra meals against no subsidy, public credits spent, funds left over, supplier income, courier pay and which households gain or lose service. Include actual spending alongside the appropriation. Check the ranking on held-out orders and across equivalent units. A policy that merely transfers money without improving deliveries fails the primary objective.
