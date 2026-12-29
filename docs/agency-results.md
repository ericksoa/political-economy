# Household purchase decisions on fictional cases

**Test system.** Windows 11, RTX 5090, driver 617.14. The game was closed. The [portable Windows build of Ollama v0.40.26](https://github.com/ollama/ollama/releases/tag/v0.40.26) matched the official archive digest. The runtime reported CUDA on the 5090. The model endpoint was bound to 127.0.0.1, with cloud operation disabled, context 2,048, parallelism one and one model loaded at a time. Only fictional facts and traits were used in these calls.

| Ollama tag | Digest prefix | File size, decimal MB | GPU allocation reported by Ollama, MiB |
| --- | --- | ---: | ---: |
| [qwen3:0.6b](https://ollama.com/library/qwen3:0.6b) | `7df6b6e09427` | 523 | 659.3 |
| [qwen3:1.7b](https://ollama.com/library/qwen3:1.7b) | `8f68893c685c` | 1,359 | 1,397.7 |
| [nemotron-mini:latest](https://ollama.com/library/nemotron-mini) | `ed76ab18784f` | 2,697 | 2,438.5 |

The [Qwen release table](https://qwenlm.github.io/blog/qwen3/) classifies both small Qwen models as dense. Sizes in their names are release labels. All three files used Q4_K_M quantization. The GPU readings are model allocations from the running-model API, not peak graphics memory. We did not measure energy or dollars. A lighter model lowers the working memory requirement in this setup. A cheaper accepted decision depends on reliability as well.

The first presentation was recorded in [28ac2e6](https://github.com/ericksoa/political-economy/tree/28ac2e641de5d3f4303ef45db49adfacd94b012f/mod/CivicObserver), the second in [fc6edbe](https://github.com/ericksoa/political-economy/tree/fc6edbe1487dabc37066bec32d43c6e6e96ee135/mod/CivicObserver), the last in [ee64485](https://github.com/ericksoa/political-economy/tree/ee64485ebb3f5c96edb6bb064ff46671c741d15c/mod/CivicObserver). Run `Benchmark.cmd` with an approved local tag and `primary`, `transfer` or `fresh` in the final version. Each batch includes two delayed repeats. The first presentation used only primary and the second used primary and transfer.

**No model passed every required set.** Qwen3 1.7B and Nemotron Mini each passed two of the three final sets. The [registered screen](agency-benchmark.md) ended with model control disabled. The owner later selected Nemotron Mini for [live gameplay](live-household.md). That decision does not change the scores. The test asked whether to allow a purchase now or wait one buying update. It measured no purchase, savings or household welfare.

## What changed across presentations

The 18 retained batches contain **324 attempts, 321 valid decisions and three timeouts**. Each batch had 18 cases. Counts below use the recorded actions, including exact repeats. The explanations never override the actions.

| Presentation | Qwen3 0.6B | Qwen3 1.7B | Nemotron Mini 4.2B |
|---|---|---|---|
| Traits and pressures, 18 per model | 15 allow, 3 missing | 6 allow, 12 defer | 18 defer |
| Numeric motives, 36 per model | 36 allow | 36 allow | 36 defer |
| Motives in first person and reason first, 54 per model | 46 allow, 8 defer | 25 allow, 29 defer | 21 allow, 33 defer |

In the first screen Qwen3 0.6B cases 1–3 logged `WebException` after 20.007–20.057 seconds against a 20-second deadline. The saved summary counted a missing choice as a disposition difference. The only complete disposition pair gave two allows. Qwen3 1.7B distinguished dispositions but always deferred for the middle profile. In the second screen each model gave the same answer in both sets.

## Final screen

All 162 calls returned decisions with reasons. Both delayed repeats matched in every set. Each cell gives the result and the number of allows out of 18.

| Model | Primary | Transfer | Fresh | What failed |
|---|---|---|---|---|
| Qwen3 0.6B | Fail, 14 | Fail, 17 | Fail, 15 | Allowed both anchors and never varied with circumstances. Also missed both disposition contrasts in transfer. |
| Qwen3 1.7B | Fail, 5 | Pass, 11 | Pass, 9 | Deferred for the middle profile throughout primary, even with depleted supplies and ample cash. |
| Nemotron Mini | Pass, 7 | Fail, 6 | Pass, 8 | Deferred for both dispositions at both transfer budgets. |

The table counts pairs where the choice changed. Case numbers follow [Benchmark.cs](../mod/CivicObserver/Benchmark.cs). The middle profile has one comparison that changes several facts together and three that change one underlying fact each.

| Change | Cases | Qwen3 0.6B | Qwen3 1.7B | Nemotron Mini |
|---|---|---:|---:|---:|
| Disposition at fixed facts | 3 vs 4, 5 vs 6 | 2/6 | 5/6 | 4/6 |
| Several circumstances together | 7 vs 8 | 0/3 | 2/3 | 3/3 |
| Student to worker | 9 vs 10 | 0/3 | 1/3 | 0/3 |
| Two dependents added | 10 vs 11 | 0/3 | 0/3 | 1/3 |
| Lower health | 10 vs 12 | 0/3 | 1/3 | 1/3 |
| Recent cash strain vs shortage | 13 vs 15, 14 vs 16 | 4/6 | 4/6 | 3/6 |

Only Qwen3 1.7B in transfer switched from defer as a student to allow as a worker. In all seven history changes for Qwen3 1.7B and Nemotron Mini, the model deferred after cash strain and allowed after a shortage. Qwen3 0.6B changed twice in each direction. Changing role or history also changes the supplied scores. These differences alone cannot establish learning.

## Two simple comparisons

| Model | Disagreed with needs first | Disagreed with larger score |
|---|---:|---:|
| Qwen3 0.6B | 34/54 | 24/54 |
| Qwen3 1.7B | 19/54 | 9/54 |
| Nemotron Mini | 17/54 | 9/54 |

Needs first allowed 12 of 54 cases based on supplies or the rent buffer. Recomputing the [two motives](../mod/CivicObserver/HouseholdMind.cs) with C# integer division and bounds of 0–100 gave **zero ties**. Choosing allow when replenishment scored higher and defer when cash protection scored higher yielded 9, 9 and 8 allows in primary, transfer and fresh. That comparison alone met the anchor, repeat, disposition and circumstance checks in all three sets. Neither comparison is ground truth.

## Final call costs

| Model | First call, ms | Warm median, ms | Warm P95, ms | Input tokens | Output tokens |
|---|---:|---:|---:|---:|---:|
| Qwen3 0.6B | 2,544 | 95 | 144 | 13,655 | 1,889 |
| Qwen3 1.7B | 2,566 | 112 | 149 | 13,655 | 1,466 |
| Nemotron Mini | 2,724 | 164 | 179 | 13,513 | 1,541 |

Token counts cover all 54 calls per model. Warm elapsed times exclude only the first primary call per model, which includes loading. Median and nearest-rank P95 are observations 27 and 51 among the remaining 53 sorted times. These serial Ollama measurements on one Windows machine cannot establish game performance or citywide throughput. The sets share a structure, and the final presentation changed both wording and output order. Their individual effects remain unresolved.
