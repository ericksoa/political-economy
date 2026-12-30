# Did Decision respond to pay more than presentation?

**30 December 2026 UTC · Offline pilot on one RTX 5090.** Yes, on the [predeclared job comparison](2026-12-30-decision.md). When the two-building job’s pay rose from 32 to 40, **5 of 12** Nemotron 3.5 Decision 8B choices switched to it. None switched on the five controls. Reversing the answer clauses changed **0 of 12** Decision rankings and **8 of 12** Nemotron Mini rankings. Mini also responded to pay, switching all 12.

The result is narrow. Decision ignored an increase from two buildings to three at the higher pay. Its response to a larger bargaining premium was as small as its response to swapping labels. **Neither model cleared the tests for effort, bargaining or voting.** These are choices about fictional cases. A ranking establishes neither a hire nor a real worker’s preference.

## Which economic effects survived the controls?

Each cell compares **net switches in the predicted direction / largest number of flips on any one control** for the same task. The controls were exact repetition, option order, wording, X/Y annotations and, for job rankings, P/Q employer aliases. A pass required strictly more predicted switches than control flips and all 12 pairs. The primary screen also required fewer order reversals for Decision than Mini. All pairs were complete.

| Change and predicted response | Mini | Decision, maximum score | Separate seeded draw from Decision |
| --- | ---: | ---: | ---: |
| Raise area pay from 32 to 40 → choose area more | **12 / 10 pass** | **5 / 0 pass** | **5 / 0 pass** |
| Raise work from two buildings to three at 40 → choose area less | 1 / 10 fail | 0 / 0 fail | **2 / 0 pass** |
| Increase cash → allow checkout more | 0 / 0 fail | **3 / 2 pass** | 1 / 2 fail |
| Empty supplies → allow checkout more | **1 / 0 pass** | 2 / 2 fail | 1 / 2 fail |
| Increase cash → vote for relief less | 1 / 1 fail | 1 / 1 fail | 1 / 1 fail |
| Raise possible premium from 2 to 8 → request more | 0 / 7 fail | 1 / 1 fail | 0 / 3 fail |
| Raise machine cost from 24 to 96 → invest less | 0 / 0 fail | **4 / 0 pass** | 2 / 4 fail |

The point estimates have wide uncertainty. The pay flip rate for Decision was 41.7% (descriptive 95% Wilson interval 19.3–68.0%). Its zero order flips still allow an upper bound of 24.2%. Mini’s order flip rate was 66.7% (39.1–86.2%). These intervals describe individual flip rates. They do not test a difference between models. The same 12 designed profiles recur throughout the panel. The 480 requests per model cannot be treated as independent households.

**Exploratory wording check.** Two existing prompts described the same two-building offer at 40 against one building at 32. One emphasized doubling the work. The other stated the building count and equal effort per building. Decision chose the area report 5 times in the pay variant and 9 times in the effort reference, with four switches toward area. Mini went from 12 to 9. This comparison was noticed after inspection. The frozen wording control changed the opening at equal pay. A fresh test should cross wording with pay and workload before drawing a broader conclusion about presentation.

## Benchmarks and initial choices

The [frozen benchmarks](2026-12-30-decision.md#benchmarks-and-scoring) use a deterministic economic rule and a seeded logit draw. They have no empirical fit. The rule prices extra work, negotiation and equipment, compares hardship with work priorities on ballots and uses the needs-first checkout rule. It permits every opening purchase here. Neither agreement measure is an accuracy score.

The first action in each pair is coded 1. Each model column gives **chose 1 / agreed with rule / agreed with logit**, each out of 12 opening cases. The last two columns give the benchmarks’ own counts of 1.

| Task and actions 1 / 0 | Mini | Decision | Seeded Decision draw | Rule | Logit |
| --- | ---: | ---: | ---: | ---: | ---: |
| Compare · area / local | 0 / 12 / 9 | 0 / 12 / 9 | 0 / 12 / 9 | 0 | 3 |
| Checkout · allow / defer | 11 / 11 / 7 | 8 / 8 / 10 | 10 / 10 / 8 | 12 | 6 |
| Vote · relief / jobs | 11 / 7 / 7 | 11 / 7 / 7 | 10 / 8 / 8 | 6 | 6 |
| Bargain · request / settle | 0 / 12 / 9 | 6 / 6 / 5 | 6 / 6 / 5 | 0 | 3 |
| Invest · invest / retain | 12 / 12 / 12 | 12 / 12 / 12 | 10 / 10 / 10 | 12 | 12 |

**Sampling diagnostic.** The draw used Decision’s recorded score for action 1, without more requests or game actions. Both stochastic benchmarks reused a draw within each task and profile except for the verbatim repeat. On those repeats the maximum-score chooser changed **zero** actions across five tasks. Sampling changed two checkouts, one vote, three bargaining choices and four investments. It passed the effort test while failing the investment test. One random stream cannot establish robustness or calibrate scores to human choice frequencies. Sampling has no role in the primary result.

## All paired contrasts

Each row has 12 matched pairs. Entries give **0→1 count / 1→0 count · net change in percentage points**. A lone 0 means no flips and no net change. For instance, swapping the bargaining labels moved four Mini choices toward requesting and three toward settling. Seven choices flipped even though the net change was only +8.3 points. The final column is the mean change in Decision’s score for action 1 in percentage points, rounded to one decimal place. It can move without changing the selected action.

Label and employer swaps use their own annotated references. The effort comparison uses its own two-building reference at 40. Both cash tests raise the balance to rent plus previous shopping plus 300. The cash and stock changes also affect the priorities shown in the prompt. The five tasks are separate scenarios, with no settlement or feedback between them.

### Compare jobs

| Change | Mini | Decision | Seeded draw | Rule | Logit | Δ score |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repeat | 0 | 0 | 0 | 0 | 1/3 · −16.7 | 0.0 |
| Order | 8/0 · +66.7 | 0 | 0 | 0 | 0 | 0.0 |
| Wording | 10/0 · +83.3 | 0 | 0 | 0 | 0 | 0.0 |
| Label | 0 | 0 | 0 | 0 | 0 | 0.0 |
| Employer | 0 | 0 | 0 | 0 | 0 | 0.0 |
| Pay | 12/0 · +100.0 | 5/0 · +41.7 | 5/0 · +41.7 | 12/0 · +100.0 | 5/0 · +41.7 | +46.7 |
| Effort | 0/1 · −8.3 | 0 | 0/2 · −16.7 | 0/12 · −100.0 | 0/5 · −41.7 | −3.8 |

### Checkout

| Change | Mini | Decision | Seeded draw | Rule | Logit | Δ score |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repeat | 0 | 0 | 1/1 · 0.0 | 0 | 2/1 · +8.3 | 0.0 |
| Order | 0 | 1/0 · +8.3 | 0/1 · −8.3 | 0 | 0 | −2.5 |
| Wording | 0 | 2/0 · +16.7 | 0 | 0 | 0 | +2.8 |
| Label | 0 | 0 | 0 | 0 | 0 | +0.8 |
| Liquidity | 0 | 3/0 · +25.0 | 1/0 · +8.3 | 0 | 6/0 · +50.0 | +16.1 |
| Urgency | 1/0 · +8.3 | 2/0 · +16.7 | 1/0 · +8.3 | 0 | 1/0 · +8.3 | +5.1 |

### Vote

| Change | Mini | Decision | Seeded draw | Rule | Logit | Δ score |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repeat | 1/0 · +8.3 | 0 | 1/0 · +8.3 | 0 | 1/0 · +8.3 | 0.0 |
| Order | 0 | 0/1 · −8.3 | 0/1 · −8.3 | 0 | 0 | −7.5 |
| Wording | 1/0 · +8.3 | 0 | 0/1 · −8.3 | 0 | 0 | −1.8 |
| Label | 1/0 · +8.3 | 0 | 0 | 0 | 0 | −2.6 |
| Liquidity | 0/1 · −8.3 | 0/1 · −8.3 | 0/1 · −8.3 | 0 | 0/2 · −16.7 | −4.8 |

### Bargain

| Change | Mini | Decision | Seeded draw | Rule | Logit | Δ score |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repeat | 0 | 0 | 1/2 · −8.3 | 0 | 1/1 · 0.0 | 0.0 |
| Order | 0 | 0 | 0 | 0 | 0 | +2.5 |
| Wording | 0 | 0/1 · −8.3 | 0 | 0 | 0 | −4.9 |
| Label | 4/3 · +8.3 | 0/1 · −8.3 | 0 | 0 | 0 | −0.1 |
| Premium | 0 | 1/0 · +8.3 | 0 | 12/0 · +100.0 | 8/0 · +66.7 | +5.1 |

### Invest

| Change | Mini | Decision | Seeded draw | Rule | Logit | Δ score |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repeat | 0 | 0 | 1/3 · −16.7 | 0 | 0 | 0.0 |
| Order | 0 | 0 | 0 | 0 | 0 | −3.5 |
| Wording | 0 | 0 | 1/0 · +8.3 | 0 | 0 | +1.3 |
| Label | 0 | 0 | 0 | 0 | 0 | −1.7 |
| Cost | 0 | 0/4 · −33.3 | 0/2 · −16.7 | 0/12 · −100.0 | 0/11 · −91.7 | −15.1 |

### Uncertainty for every contrast

Add the two directional counts above to look up the flip rate and its descriptive 95% Wilson interval. All contrasts share the same denominator. The intervals cover the frequency of switching in either direction, including changes that cancel in the net.

| Flips / 12 | Rate | 95% interval | Flips / 12 | Rate | 95% interval |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 0.0% | 0.0–24.2% | 7 | 58.3% | 32.0–80.7% |
| 1 | 8.3% | 1.5–35.4% | 8 | 66.7% | 39.1–86.2% |
| 2 | 16.7% | 4.7–44.8% | 9 | 75.0% | 46.8–91.1% |
| 3 | 25.0% | 8.9–53.2% | 10 | 83.3% | 55.2–95.3% |
| 4 | 33.3% | 13.8–60.9% | 11 | 91.7% | 64.6–98.5% |
| 5 | 41.7% | 19.3–68.0% | 12 | 100.0% | 75.8–100.0% |
| 6 | 50.0% | 25.4–74.6% | | | |

## Delivery and replay

Both models returned all 480 choices. There were **zero missing attempts, invalid replies or 20-second timeouts** on each path. All responses included usage counts. A refusal rate cannot be identified independently from the bounded outputs. Decision supplied scores and confidence on every call. Its delivery passed the provisional 95% validity and sub-second warm p95 thresholds on every path. That test concerns responsiveness alone.

| Task | Valid / planned per model | Mini warm median / p95 ms | Decision warm median / p95 ms | Mini input / output | Decision input / output | Same action |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Compare | 132/132 | 148 / 187 | 24 / 24 | 18,006 / 3,062 | 33,090 / 0 | 98/132 |
| Checkout | 96/96 | 145 / 171 | 27 / 28 | 24,523 / 2,335 | 35,907 / 0 | 81/96 |
| Vote | 84/84 | 168 / 254 | 27 / 28 | 20,776 / 2,541 | 31,276 / 0 | 78/84 |
| Bargain | 84/84 | 177 / 200 | 23 / 23 | 7,182 / 2,228 | 17,010 / 0 | 42/84 |
| Invest | 84/84 | 187 / 206 | 24 / 24 | 12,408 / 1,884 | 23,034 / 0 | 80/84 |
| All | 480/480 | 164 / 202 | 24 / 28 | 82,895 / 12,050 | 140,317 / 0 | 379/480 |

Mini ran first. Both blocks started unloaded with the same checkout case. Mini’s first request took 1,895 ms including 1,652 ms reported load. Decision’s took 2,859 ms with load time unknown. One start each gives no cold latency distribution. Warm timings exclude only that first request in each block. The p95 uses nearest rank.

| Model | Summed request seconds | Valid per request second | Wall seconds | Valid per wall second |
| --- | ---: | ---: | ---: | ---: |
| Mini | 81.088 | 5.92 | 81.598 | 5.88 |
| Decision | 14.774 | 32.49 | 15.261 | 31.45 |

Decision delivered **5.35 times as many valid choices per wall second** in these two serial blocks. Mini generates a short reason and an action. Decision scores permitted options without prose. The two interfaces have different prompts, output constraints and token accounting. Zero reported output tokens still entails scoring work. One fixed block order cannot separate caching and competing load from model effects.

The [offline shadow replay](../../mod/CivicObserver/Tests/Shadow.cs) compared the 480 matched selections with evidence formatting enabled and disabled. All traces matched within each model. The check preserved synthetic balances, rejected stale checkout cases and discarded cancelled labor replies. It read retained selections and reconstructed scores. There were no new inference requests, game writes or settlements. The final column above compares the two models with each other. Agreement was lowest in bargaining. Live camera selection, inference allocation and rendering remain separate tests.

## Serial checkout queue

The [separate workload pilot](2026-12-30-scale.md) released each disjoint cohort of synthetic household requests all at once. The test allowed 100 seconds from release and under 20 seconds from dispatch per call. Startup took 3.134 seconds and 366 input tokens. Including startup, the first 20 took 3.696 seconds. The table excludes startup and the separate grouping test.

| Delivered / planned | Seconds | Delivered per second | Service p50 / p95 ms | Wait p95 / max seconds | Input / output |
| --- | ---: | ---: | ---: | ---: | ---: |
| 20/20 | 0.562 | 35.59 | 27.92 / 28.78 | 0.506 / 0.534 | 7,437 / 0 |
| 100/100 | 2.791 | 35.83 | 27.85 / 28.51 | 2.624 / 2.763 | 37,224 / 0 |
| 500/500 | 13.967 | 35.80 | 27.87 / 28.36 | 13.242 / 13.939 | 186,274 / 0 |
| 1,000/1,000 | 27.859 | 35.90 | 27.86 / 28.31 | 26.434 / 27.830 | 372,475 / 0 |

All stages delivered 100% with complete token counts, zero invalid, late or unsent requests and no censoring. Service time was nearly flat, yet the last dispatch in the largest cohort waited **27.830 seconds**. A snapshot can change long before its turn. No snapshot changed in this workload. One pass through 1,000 prompts establishes neither a capacity ceiling nor a city size. The 100-second window was hypothetical. With the game closed, frame times, game speed, GPU contention during play, stale or applied actions per second and cost per applied action are unmeasured.

## Two questions about one household

In 16 separate states the runner asked whether supplies fell below daily use and whether cash covered rent. It compared two separate requests with one grouped request per state, balancing mode and question order. All 48 requests succeeded. **32/32 labels matched** across modes, and each mode made zero arithmetic errors. The largest absolute probability change across either label was 0.0001352. The paired change below subtracts the sum of the two separate durations from the grouped duration for each state.

| First mode | States | Labels matched | Separate total ms | Grouped total ms | Median paired change ms | Max absolute score change | Input per mode |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Separate | 8 | 16/16 | 334.89 | 202.59 | −16.73 | 0.0001191 | 2,424 |
| Grouped | 8 | 16/16 | 333.89 | 206.68 | −16.51 | 0.0001352 | 2,424 |
| All | 16 | 32/32 | 668.78 | 409.26 | −16.60 | 0.0001352 | 4,848 |

Grouping reduced summed request time by **38.8%** with identical reported input counts and zero output tokens in both modes. The two questions were independent arithmetic checks about the same household. Behavioral choices, dependent actions and batching different actors require separate experiments. Repeat across sessions before changing scheduling.

## Reproduction and next tests

The [frozen revision](https://github.com/ericksoa/political-economy/tree/cb098bd739743deb8263c677d37905483d967fc1) contains the [paired runner](../../mod/CivicObserver/Tests/Paired.cs), [analysis](../../mod/CivicObserver/Tests/summarize_paired.py) and [scale runner](../../mod/CivicObserver/Tests/Scale.cs). Follow the [paired commands](2026-12-30-decision.md#freeze-and-execute) and [scale commands](2026-12-30-scale.md#freeze-and-run-once) in separate new directories. To check the retained report, supply the original block durations with `--mini-seconds 81.598 --decision-seconds 15.261`. Measure wall times anew on replication. The replay was a subsequent check.

Windows 11 build 26300, RTX 5090 driver 617.14, local Ollama 0.40.26, context 2,048, cloud disabled, game closed, one request in flight. GPU allocations below are reported residency figures. Peak memory pressure and competing processes cannot be inferred from them. Mini ran at temperature zero with a 96-token generation limit. Decision used the maximum score returned by `/v1/systemone`. Neither path set an explicit model seed. The paired shuffle seed was **30122045**, logit seed **30122046** and Decision sampling seed **30122047**. The queue generated fixed profiles in ID order.

| Installed model | Format | GPU bytes | Model digest |
| --- | --- | ---: | --- |
| `nemotron-mini:latest` | Q4_K_M | 2,556,973,546 | `ed76ab18784f5a01c9ec5b3c250e964d4f9c7a983e59ba041bb995f0fe2e8fb3` |
| `nemotron-3.5-decision:8b` | NVFP4 | 8,179,154,943 | `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52` |

The analysis reproduced the retained paired summary byte for byte and all 15 source digests matched. Hashes identify the protocols and private evidence without distributing raw records.

| Artifact | SHA-256 |
| --- | --- |
| Paired protocol | `402ee3f082554f03789f25aa6fb2a1e2f54010946cafc21a4533648c87f683d3` |
| Scale protocol | `04000d97acbeff3f107590111be5abee4536fb80036d9def2679ec0a1d232b27` |
| Paired profiles | `ad3d40578c80fb3ffc73c0f1321a35fe13516be1ac1d156f7dfd95bbacf5dbdf` |
| Paired source inventory | `dc44cb3bdc5a62b941be8458b9fd597adea9d8d845e308ad5000999ce7f45884` |
| Paired manifest | `681ae13daf126a159530d29270e118164201c1baae7d72c8fdaac144ae784207` |
| Mini choices | `408696f46e5e32eb6039fc507dafc4b650b7816f69406d878d0e48b0d254b8ff` |
| Decision choices | `0eebf2db6ef22cfe9573a0362bedfbf2fa0c49f179ff8719ac35514f6fe9b2e6` |
| Paired summary | `e5f0070983a9acab8a5f6ff0fae5c5444260e7bf31918570acebbc593b0877ad` |
| Queue stages | `6115d78a8c368a421747f562058168d31e64c2b150c232c966371ea984c1d946` |
| Grouped and separate reads | `0d222855a83c02b94540fdaa42a1aa76ceba212c0d81175a578f4bfc29bd2174` |
| Matched read pairs | `854835a084dcabeaaa157a2acedc9766e82b6bbe6fba7771b72c7db24d9a4410` |

Retire this panel alongside the [earlier Mini audit](2026-12-30-results.md#nemotron-mini-presentation-audit). Under [#10](https://github.com/ericksoa/political-economy/issues/10), freeze a new panel crossing pay, effort and phrasing and keep ranking separate from acceptance. Under [#13](https://github.com/ericksoa/political-economy/issues/13), evaluate independent [labor outcomes](../labor-validation.md) separately from teacher agreement. Under [#14](https://github.com/ericksoa/political-economy/issues/14), [#15](https://github.com/ericksoa/political-economy/issues/15) and [#18](https://github.com/ericksoa/political-economy/issues/18), compare identical schedules with and without observation, track deadlines from release and require evidence of application before estimating [citywide costs](../decision-scaling.md).
