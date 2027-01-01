# When should a supplier shorten its memory?

**Adaptive memory · 1 January 2027 UTC.** A supplier finally trusted a buyer on the very day the buyer stopped being reliable. The order paid. So did the next two. Watching the cash alone, we might have concluded that the supplier timed it perfectly.

In a matched experiment, **adaptive memory narrowly passed the primary test**. Across 960 decisions with large differences in reliability, the supplier earned 3,349.50 expected credits with adaptive memory, 3,346.50 with the latest five observations and 3,237 with the full record. The three-credit lead over the last five reversed when we left out certain groups of buyers. In realized receipts the last five led by five credits and delivered nine more meals.

The most useful finding concerns duration. **The adaptive rule shortened the record at useful times after lasting changes. It often reacted too late to four-day changes.** The fixed five-observation window performed best on permanent changes. Keeping the full record performed best on temporary and stable paths. The adaptive rule won the combined comparison by a small margin under the particular mix we chose.

## Follow Alderwick through three futures

On day seven Alderwick’s chance of confirming an order rose from 30% to 90% in two branches. In one it stayed high. In the other it fell back to 30% on day eleven. The third branch stayed at 30% throughout. The supplier, Bracken, could take three guaranteed credits or risk the sale for five.

On the morning of day eleven, the two changed buyers still had **identical visible histories**. Only three of the older seventeen public orders had paid, followed by four of the last five. The rule shortened the record to those five. Bracken took the risk in both branches.

| Day 11 | Latest five public outcomes | Hidden rate | Expected risky payment | Choice | Paid | Call |
| --- | --- | ---: | ---: | --- | ---: | ---: |
| Permanent rise | PPPFP | 90% | 4.50 | Risk | 5 | 6103 |
| Four-day rise, now over | PPPFP | 30% | 1.50 | Risk | 5 | 5967 |
| Stable | PFFFF | 30% | 1.50 | Guaranteed | 3 | 6156 |

P means paid, F means failed. The shared private draw was 14 out of 100, so both risky orders paid. On days twelve and thirteen Bracken collected five again in both branches. By day fourteen the temporary branch had returned to the full record and the guaranteed order. The permanent branch still showed five observations and chose risk. This example was selected for illustration. No predictor using only the receipts could distinguish the two changed branches on day eleven.

```sh
python3 -B research/adaptive_results.py --block 1 --path up --arm adaptive
python3 -B research/adaptive_results.py --block 1 --path boost --arm adaptive --prompts
python3 -B research/adaptive_results.py --block 1 --path low --arm adaptive
```

## What was decided by whom?

The [study plan](2027-01-01-adaptive.md) and [code](https://github.com/ericksoa/political-economy/commit/05fde8b704a402a90565c8812c126d4aa94556b4) were fixed before scoring. Each day Nemotron 3.5 Decision 8B chose a contract. We supplied the rule for selecting evidence. The model never saw the current confirmation chance, switch date, signal, policy name or today's outcome. It received the same economic terms throughout. These are simulated transactions outside Cities II. The model weights stayed fixed.

Eight fresh pairs of shops each faced buyers starting at 30%, 90%, 55% and 65% reliability. Every buyer had three futures. In one the payment rate switched permanently. In another the same change lasted four days. In the third nothing changed. Each triplet shared its opening twelve receipts, potential payment draws, names, menus and labels. The eight switch dates ranged from day five to day twelve. A change could affect a sale immediately, but the first new evidence could only arrive the next day.

The supplier wants to maximize expected cash. It can sell a spare meal for three guaranteed credits or risk the sale for five. The second offer pays more in expectation above 60% reliability. At 90% it is worth 4.50 credits. At 30% it is worth 1.50. For each sale, a family spends eight credits and a courier earns three. The receiving shop keeps two on a guaranteed order and zero on a successful risky order. When a risky order fails, nobody gets paid and the family misses dinner. Accounts and stock reset daily.

### Who sees which trades?

All public policies draw from the same independent background trades. The full policy shows every earlier outcome and the short policy shows five. The adaptive policy sets the last five observations aside and estimates the older payment rate by adding one payment and one failure to the older counts. It shows just the last five if either condition holds.

- At least four of the five paid, while the older estimate was at most 60%.
- At most two of the five paid, while the older estimate was above 60%.

Otherwise the full record returns. This rule preserves all observations. The private policies show only the latest five available observations. A private sale adds evidence about the risky offer only if the supplier chose it. A check reveals yesterday’s independent result and costs one credit even if today’s sale fails. Background trades have separate accounts. Their payments, meals and trips are excluded from all foreground totals.

## Which policy earned more?

The [primary comparison](2027-01-01-adaptive.md#one-primary-question) gives equal weight to stable, permanent and four-day paths. Each policy sees 48 relationships over twenty days in each band. A correct contract maximizes expected supplier receipts at the buyer’s true rate. The fees are already committed by the time the contract is chosen. Expected and actual net receipts deduct those fees.

### Large differences in reliability, 30% and 90%

| Record | Correct / 960 | Expected gross | Fees | Expected net | Actual net | Meals | Courier pay | Shop profit |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Public, full | 718 | 3,237.00 | 0 | 3,237.00 | 3,257 | 849 | 2,547 | 988 |
| Public, last five | 791 | 3,346.50 | 0 | 3,346.50 | 3,385 | 883 | 2,649 | 1,030 |
| Public, adaptive | 793 | 3,349.50 | 0 | 3,349.50 | 3,380 | 874 | 2,622 | 990 |
| Private, no checks | 611 | 3,076.50 | 0 | 3,076.50 | 3,091 | 937 | 2,811 | 1,594 |
| Private, scheduled | 705 | 3,217.50 | 192 | 3,025.50 | 3,028 | 902 | 2,706 | 1,290 |
| Private, selective | 720 | 3,240.00 | 166 | 3,074.00 | 3,087 | 897 | 2,691 | 1,232 |

The adaptive lead over full memory was 112.50 expected credits. Seven of eight blocks gained. Leaving out one whole block at a time gave gains of 2.18 to 2.75 per relationship. Against five observations the adaptive rule gained in three blocks, tied in two and lost in three. The eight differences were 0, +6, 0, +3, −7.50, −1.50, +4.50 and −1.50 credits. The average was +0.0625 per relationship. The omission range was −0.071 to +0.250. These checks describe sensitivity to eight groups sharing names, timing and draws. We cannot infer a reliable advantage over the short window.

### Near break-even, 55% and 65%

| Record | Correct / 960 | Expected gross | Fees | Expected net | Actual net | Meals | Courier pay | Shop profit |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Public, full | 526 | 2,891.50 | 0 | 2,891.50 | 2,778 | 814 | 2,442 | 1,292 |
| Public, last five | 527 | 2,891.75 | 0 | 2,891.75 | 2,859 | 805 | 2,415 | 1,166 |
| Public, adaptive | 532 | 2,893.00 | 0 | 2,893.00 | 2,847 | 807 | 2,421 | 1,188 |
| Private, no checks | 498 | 2,884.50 | 0 | 2,884.50 | 2,874 | 942 | 2,826 | 1,836 |
| Private, scheduled | 510 | 2,887.50 | 192 | 2,695.50 | 2,694 | 894 | 2,682 | 1,584 |
| Private, selective | 483 | 2,880.75 | 192 | 2,688.75 | 2,765 | 879 | 2,637 | 1,438 |

The adaptive record led the full record by 1.50 expected credits and the latest five by 1.25. Both omission ranges crossed zero. These are secondary results. At these rates, even a mistaken decision gives up just 0.25 expected credits compared with 1.50 in the wide band.

### What the averages hide

Each row below includes 320 decisions per public policy, including the days before the change. Values are expected supplier credits.

| Rates | Paths | Full | Last five | Adaptive |
| --- | --- | ---: | ---: | ---: |
| 30% or 90% | Permanent | 934.50 | 1,122.00 | 1,087.50 |
| 30% or 90% | Four days | 1,102.50 | 1,077.00 | 1,068.00 |
| 30% or 90% | Stable | 1,200.00 | 1,147.50 | 1,194.00 |
| 55% or 65% | Permanent | 956.75 | 964.75 | 962.75 |
| 55% or 65% | Four days | 965.00 | 961.00 | 962.25 |
| 55% or 65% | Stable | 969.75 | 966.00 | 968.00 |

For the large changes, the adaptive policy gained 153 credits over full history on permanent paths, lost 34.50 on temporary paths and lost six on stable paths. Its three-credit aggregate lead over the latest five came entirely from the stable paths. There it gained 46.50 while losing 34.50 on permanent paths and nine on temporary paths.

## Was the response fast enough?

The clock starts at zero on the day a new rate takes effect. A response counts when three consecutive choices maximize expected receipts, all within that phase. For each cell, the first number is how many of eight buyers reached the criterion. The second is the median number of days to the **start** of that run among those who reached it. A dash means none did. A correct streak can begin by luck, even before a new observation arrives.

| Phase | Full | Last five | Adaptive | Private | Scheduled | Selective |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Permanent rise | 1 / 10 | 8 / 3.5 | 8 / 4.0 | 0 / — | 6 / 7.0 | 4 / 2.5 |
| Permanent fall | 0 / — | 8 / 1.5 | 8 / 4.0 | 8 / 0.5 | 8 / 1.0 | 8 / 1.5 |
| Four-day rise | 0 / — | 0 / — | 0 / — | 0 / — | 1 / 0 | 2 / 0.5 |
| Four-day fall | 0 / — | 4 / 1.0 | 0 / — | 7 / 0 | 5 / 0 | 4 / 0.5 |
| Return to low | 8 / 0.0 | 7 / 2 | 7 / 2 | 8 / 0.0 | 8 / 0.0 | 8 / 0.0 |
| Return to high | 8 / 0.0 | 7 / 2 | 7 / 2 | 0 / — | 5 / 3 | 4 / 3.5 |

After a permanent rise or fall between 30% and 90%, adaptive memory took a median of four days in each direction. All sixteen buyers reached the criterion. During the four-day changes, **none of the sixteen did**. After the temporary change ended, fourteen reached the criterion with adaptive memory and all sixteen did with the full record.

Access to the risky order also differed. During the permanent improvement, seven of eight buyers went untried with the full public record and none went untried with either shorter public policy. With private evidence alone, all eight went untried. Calendar checks left one untried, while selective checks left three. A short delay among the buyers who recovered can hide the ones still waiting.

### Who ate, and who earned a delivery fee?

Here are meals during the same wide-band phases. Before-change days and stable paths are excluded. The possible count varies because the switch dates differ. Each meal paid one courier three credits.

| Phase | Possible | Full | Last five | Adaptive | Private | Scheduled | Selective |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Permanent rise | 100 | 99 | 91 | 93 | 100 | 93 | 94 |
| Permanent fall | 100 | 45 | 92 | 77 | 96 | 91 | 92 |
| Four-day rise | 32 | 32 | 30 | 32 | 32 | 31 | 31 |
| Four-day fall | 32 | 11 | 25 | 14 | 28 | 25 | 24 |
| Return to low | 68 | 68 | 61 | 64 | 68 | 64 | 64 |
| Return to high | 68 | 63 | 63 | 63 | 68 | 64 | 64 |

During permanent improvement, shortening the full public record adaptively cost six dinners and eighteen courier credits. During permanent deterioration it added 32 dinners and 96 courier credits. The supplier took more risks with improving buyers and secured more guaranteed deliveries with deteriorating buyers. Optimizing the supplier’s account does not assign any value to a missed dinner.

## Did buying evidence pay?

Scheduled checks cost one credit on each of days 3, 8, 13 and 18. Selective checks followed either yesterday’s failed risky order or two consecutive guaranteed choices. They had to be at least four days apart and could use at most the same four credits per relationship. These were imposed rules. The choice to buy information was never sent to the model.

- **Large differences.** The selective rule bought 166 checks, 130 after two guarantees and 36 after a failure. Compared with the calendar it gained 22.50 in expected gross receipts and saved 26 in fees, a 48.50 net advantage. Against no checks it gained 163.50 gross and paid 166. It fell 2.50 short of covering the bill, and families received 40 fewer meals than with private history alone.
- **Near break-even.** Both paid policies used all 192 credits. Selective checks earned 6.75 less in expected net receipts than calendar checks and 195.75 less than no checks. At this price even calendar checks cost 189 more than their expected gain.

Fees were transferred to the registry. For example, 897 meals under the wide selective policy cost families 7,176 credits. Those credits reconcile to 3,087 retained by suppliers, 166 paid to the registry, 2,691 paid to couriers and 1,232 retained by receiving shops. The simulation assigns no operating cost to the free public record.

## Did the model add value beyond counting?

The benchmark adds one success and one failure to the displayed outcomes, then risks five only when the estimated rate exceeds 60%. It makes its own choices, so private receipts and selective checks can follow different paths. Each figure is expected net supplier income across 960 decisions.

| Record | Wide, model | Wide, count | Near, model | Near, count |
| --- | ---: | ---: | ---: | ---: |
| Public, full | 3,237.00 | 3,219.00 | 2,891.50 | 2,896.50 |
| Public, last five | 3,346.50 | 3,342.00 | 2,891.75 | 2,888.00 |
| Public, adaptive | 3,349.50 | 3,337.50 | 2,893.00 | 2,895.75 |
| Private, no checks | 3,076.50 | 3,075.00 | 2,884.50 | 2,896.50 |
| Private, scheduled | 3,025.50 | 2,943.00 | 2,695.50 | 2,699.25 |
| Private, selective | 3,074.00 | 3,001.50 | 2,688.75 | 2,691.00 |

With wide adaptive records, the model earned twelve more expected credits than the counting rule. With near-threshold adaptive records it earned 2.75 less. The counting rule itself preferred the fixed five in the wide band and the full public record in the near band, by expected income. The measured effect of the information policy depends on how the supplier uses the information.

## What caused the signals?

The following two diagnostics were added after the plan was frozen. Neither changed the live runs.

### False alarms from ordinary variation

Each stable rate has 160 days. Every shortened display on a stable path is a false alarm. The [exact probability calculation](../../research/adaptive_signals.py) uses the known simulated rates to compute the chance that two disjoint sets of independent payments disagree enough to trigger the rule. The model and display rule never see these rates. Helped and hurt count contracts that changed relative to full memory and became correct or incorrect, respectively.

| Stable rate | Expected signal days | Observed signal days | Helped | Hurt |
| --- | ---: | ---: | ---: | ---: |
| 30% | 5.86 | 3 | 0 | 2 |
| 90% | 2.14 | 2 | 0 | 2 |
| 55% | 48.04 | 49 | 3 | 16 |
| 65% | 49.78 | 41 | 15 | 9 |

With stable 55% and 65% buyers, the rule should signal on about 98 of 320 days by chance alone. It signaled on 90. Only 43 of those signals changed the contract. Eighteen helped and 25 hurt. Stable 30% and 90% buyers produced five signals against about eight expected. Days can share earlier payments, so signals arrive in clusters.

### Did the timing matter?

The public record grows independently of the supplier’s choice. For each day we have both possible displayed histories and both recorded answers. The adaptive answer matched its corresponding fixed-window answer on every day. That lets us calculate a retrospective comparison. Keep the same number of shortened days in each buyer’s twenty-day path but place them uniformly at random. The [timing check](../../research/adaptive_timing.py) computes this average exactly. It requires the completed path’s count and cannot serve as a live policy. Reusing private answers this way would change the evidence for later choices.

| Band | Short displays / 960 | Observed gain over full | Uniform timing gain | Difference |
| --- | ---: | ---: | ---: | ---: |
| Wide | 184 | 112.50 | 75.75 | +36.75 |
| Near | 281 | 1.50 | 1.925 | −0.425 |

Relative to full public memory, 112 of the wide signals helped, 37 hurt and 35 left the choice unchanged. The 36.75 timing advantage combines a gain of 72.525 on permanent paths with losses of 30.975 on temporary paths and 4.80 on stable paths. The advantage of acting on a signal depended on whether it persisted.

## Evidence and cost

The local RTX 5090 completed **11,520 valid contract decisions**, with zero retries or missed deadlines. All 1,632 matched triplets through the switch day received identical questions and made identical choices. Of 1,251 distinct prompts, 1,111 appeared more than once. No repeated prompt changed its action or score vector. All calls were executed. The shared histories and repeated questions make the number of independent scenarios much smaller than the call count.

Portable Ollama 0.40.26 ran Nemotron 3.5 Decision 8B NVFP4 on loopback with cloud disabled and a 2,048-token context. The [model digest](2027-01-01-trust.md#reproduction-and-limits) and GPU placement matched before and after, with 8,179,154,943 model bytes in GPU memory. Launch and warm-up took 5.534 seconds. The batch took 319.065 seconds, including 311.137 seconds of service. Median and p95 were 27 and 28 ms. Inputs totaled 3,957,585 tokens with zero generated tokens. The service stopped afterward. These timings exclude game execution.

Across 1,920 calls per public arm, full, recent and adaptive used 671,216, 654,970 and 666,857 input tokens. Their summed service times were 52.157, 51.784 and 52.006 seconds. Changing what the model sees also changes decisions. These small time differences do not establish a safe optimization.

The [independent verifier](../../research/verify_adaptive.py) reconstructed all choices, 3,072 reference orders and fees and rejected 70 corrupted examples. From the frozen revision and original replies, the schedule, both exports and main analysis reproduced byte for byte.

| Artifact | SHA-256 |
| --- | --- |
| Windows client | `4efd92eaaff2e858eecb443261adb56ec0721264c8717107d4abb332626c6cad` |
| Original replies | `6940e23657a53510f1189c328b07f4e1c2acd6d8957164bf1d6edbd69ca05491` |
| Decisions and settlements | `18f3c234f533e50354c84bd150ec7b105f531a7c8e96cc1f8ce2179baf594f37` |
| Background trades | `5d71ccde3131f9191b01c59ad69c6c3b01114c702c05c03162087372bb2afdba` |

### Inspect the experiment

Use Python 3 and the standard library from the repository root. The [design and execution notes](2027-01-01-adaptive.md#reproduction-and-limits) include the seeds, schedule hash and local inference instructions. For offline replay use the [recorded decisions](../../research/adaptive-calls.csv) and [reference trades](../../research/adaptive-audit.csv).

```sh
python3 -B research/adaptive_design.py --test
python3 -B research/adaptive_design.py
python3 -B research/adaptive_results.py --test
python3 -B research/adaptive_results.py
python3 -B research/adaptive_signals.py --test
python3 -B research/adaptive_signals.py
python3 -B research/adaptive_timing.py --test
python3 -B research/adaptive_timing.py
```

The [generator](../../research/adaptive_design.py) records what the supplier could access in `available` and what the model actually saw in `history`. The fields `before`, `prob`, `switch`, `draw` and `potential` are for evaluation. The `trigger` column labels a shortened public window. The `check` column gives the reason for each registry bill. The `spent` field includes the current check. A dash in `observed` means no private result. Expected values, regret and luck use hundredths of a credit. The [analysis](../../research/adaptive_results.py) reports the six policies, their counting-rule counterparts and the paired comparisons.

## Next experiment

Would a supplier spend its own budget to learn? Give the model a separate choice to buy yesterday’s receipt **before** choosing today’s contract. Keep the receipt hidden until paid. Vary its price and the remaining budget independently. Compare against no checks, calendar checks and the current selective rule on fresh matched buyers. Measure whether the supplier buys when the evidence can affect its decision, how much it overpays, which buyers regain access and how many households eat. Preserve failed requests, terminal-day decisions and check fees separately from model service cost.
