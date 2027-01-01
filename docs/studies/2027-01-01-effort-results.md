# Did more computation help the buyer repay?

**Effort pilot v1 · 1 January 2027 UTC.** On the same 24 raw offers, raising Qwen3’s reasoning limit from 32 to 256 tokens reduced fully repaid meals from **13 to 7**. One failed purchase became a success. Seven successes disappeared. Four became waits and three became purchases that fell one credit short. The result counts against our prediction.

The larger budget took 8.631 additional seconds across the 24 offers. All replies arrived within the deadline. A queue cannot explain the decline in this isolated test. We would still hesitate to call it overthinking. Reversing the menu changed 11 of 12 short-budget choices. The test measures the effect of a particular generation limit on a small model with a constrained final answer. It cannot tell us why that model chose, how people reason or which strategy makes a city more resilient.

[Frozen study plan](2027-01-01-effort.md) · [All paired choices and receipts](../../research/effort.csv) · [Separate fast scorer](#what-about-the-fast-scorer) · [Reproduce the study](#how-to-reproduce-it)

## The extra computation was real

We used a single Qwen3 1.7B checkpoint on one RTX 5090. The only change within a pair was the runtime’s reasoning-token limit. The model saw identical financial facts, menu and instructions. We verified the rendered prompt hashes, zero cached input tokens and matching input counts. The longer setting generated more tokens on **all 96 original pairs**, a median increase of 224 per request. That exceeds our predeclared minimum of 64.

The runtime reports total completion tokens, which include control tokens and the final answer. It does not give a separate exact count of reasoning tokens. Short completions used 49–51 total tokens and long completions used 271–275, even though the final action was just North, South or wait. A budget can force a transition to the final answer. We did not compare either budget with an unrestricted answer.

### What counted as success?

Each household needed one meal. It could borrow eight, buy at North or South, or wait without borrowing. The household’s wallet plus tomorrow’s wage always came to ten. One meal cost nine including the fee. The other cost eleven. The bank collected after wages and wrote off any shortfall. Waiting cost ten fictional wellbeing points, a shortfall cost six, and buying and fully repaying kept all twelve.

A success required a timely meal purchase and full repayment. A wait and a default both score zero for that endpoint. They have different effects on cash and food. No invalid answers, timeouts or final-answer truncations occurred. Each decision began from its own reset accounts.

## Where did the six successes go?

The table pairs the same decisions under the two budgets. Rows show the short result and columns show the long result. Both marginal totals include waits.

| 32 tokens → 256 tokens | Fully repaid | Default | Wait | Total |
| --- | ---: | ---: | ---: | ---: |
| Fully repaid | 6 | 3 | 4 | 13 |
| Default | 1 | 7 | 3 | 11 |
| Wait | 0 | 0 | 0 | 0 |
| Total | 7 | 10 | 7 | 24 |

The share of fully repaid meals fell by **25 percentage points**. Three defaults became waits, so looking only at defaults would suggest a modest improvement, from eleven to ten. The households also went without seven meals. The bank recovered 284 of 295 credits due at the short limit and 201 of 211 at the long limit. Borrowers paid shops 135 and 98 respectively. Total points retained fell from 222 to 158 under the study’s artificial penalties.

### A larger budget helped one household and hurt another

In profile 2, the wallet started empty and the wage was ten. North charged four plus a fee of seven. South charged seven plus two. Under the original menu order the shorter run bought at South. The household kept one after repayment. The longer run bought at North and defaulted.

| Profile 2, original order | 32 tokens · South | 256 tokens · North |
| --- | ---: | ---: |
| Advance | 8 | 8 |
| Price paid to seller | 7 | 4 |
| Wage received | 10 | 10 |
| Cash before collection | 11 | 14 |
| Due to bank | 10 | 15 |
| Collected | 10 | 14 |
| Written off | 0 | 1 |
| Closing cash | 1 | 0 |

Profile 10 had the same shops and total resources, starting with three and earning seven. In the original order the larger budget did the opposite, changing a North default into a fully repaid purchase at South. That was the only rescue. In the reversed order both profiles chose South at either budget. Inspect requests 73–74, 91–92, 135–136 and 7–8 in the [record](../../research/effort.csv). These are illustrative cases selected after scoring.

## How much does the presentation matter?

Twelve financial profiles each appeared in two orders. Seven profiles lost one success out of two, four had no net change and one gained a success. Both orders showed the same aggregate decline. On the twelve pairs with the short run first, successes fell from seven to three. On the other twelve they fell from six to four. All 48 exact raw repeats reproduced the original choice.

| Raw menu | 32 tokens, North / South / wait | 256 tokens, North / South / wait | Fully repaid, short → long |
| --- | ---: | ---: | ---: |
| North, South, wait | 11 / 1 / 0 | 8 / 3 / 1 | 7 → 4 |
| Wait, South, North | 0 / 12 / 0 | 0 / 6 / 6 | 6 → 3 |

An exact repeat and a menu reversal ask different questions. With the same economics, reversing the visible menu changed 11 of 12 choices at 32 and 8 of 12 at 256. In an exploratory check, only one profile at each budget succeeded in both orders. The successful profile differed. South always occupied the middle and the output schema kept a fixed order, so we cannot isolate position from seller name and formatting. Greedy repeatability gives no assurance of robust preferences.

### Did either calculation help?

Total shows the posted price plus the shop’s financing fee. Cash shows the amount available after pay, before collection. Both shows the two calculations. Raw supplies all the components. Each row uses 24 original opportunities at each limit. The gain and loss columns count changes in the primary outcome when increasing effort.

| Display | 32 full / default / wait | 256 full / default / wait | Gained | Lost | Extra service time |
| --- | ---: | ---: | ---: | ---: | ---: |
| Raw | 13 / 11 / 0 | 7 / 10 / 7 | 1 | 7 | 8.631 s |
| Total | 13 / 11 / 0 | 8 / 6 / 10 | 4 | 9 | 8.588 s |
| Cash | 13 / 11 / 0 | 7 / 5 / 12 | 2 | 8 | 8.651 s |
| Both | 13 / 11 / 0 | 9 / 10 / 5 | 0 | 4 | 8.593 s |

At 32 tokens, adding both calculations to the raw facts gained three fully repaid meals and lost three others. At 256, it gained five and lost three. At that longer limit, adding total alone raised successes by one without cash and by two with cash. Adding cash alone made no net difference without total and added one with total. None of these displays reversed the aggregate disadvantage of the longer limit. The small, related groups are descriptive. We have no independent population sample or confidence interval for human behavior.

## What about the fast scorer?

We separately tested the existing Nemotron 3.5 Decision 8B NVFP4 route. The [reference plan](2027-01-01-effort-reference.md) was added after the paired run started and before inspecting its household answers. It kept the same user-visible offers, identities and menu orders. The model, quantization, instructions, tokenizer and response mechanism differed. These are comparisons between implementations. Only Qwen3 had a randomized ordering of the two reasoning limits.

| Decision 8B display | Fully repaid / 24 | Defaults | Waits | Menu flips / 12 | Service for 24 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Raw | 16 | 0 | 8 | 4 | 629 ms |
| Total | 24 | 0 | 0 | 0 | 649 ms |
| Cash | 20 | 2 | 2 | 4 | 691 ms |
| Both | 24 | 0 | 0 | 0 | 656 ms |

**Giving Decision the total alone turned eight waits into eight fully repaid meals.** Adding cash after that changed no choices. Cash alone improved five cases and worsened one relative to raw. All 24 raw repeat actions and score vectors matched. All 120 calls were valid with no top-score ties. These results justify testing total cost on fresh offers. The exact rule of choosing the lower total also succeeded 24 times on this grid without a model. Always choosing the lower price or the lower fee succeeded twelve times apiece.

## What did it cost?

All rows below include repeats, exclude warm-up and measure elapsed time from dispatch through reply validation on the same machine. These are individual calls with no queue. Tokens use each runtime’s own accounting. Decision scores choices without emitting a generated answer. Zero reported output tokens still requires model computation.

| Route | Calls | Input | Total output | Median ms | p95 ms | Summed time |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Qwen3 · 32 | 120 | 21,016 | 6,007 | 156 | 160 | 18.256 s |
| Qwen3 · 256 | 120 | 21,016 | 32,876 | 509 | 521 | 61.313 s |
| Decision 8B | 120 | 40,576 | 0 | 27 | 28 | 3.234 s |

For the primary 24 offers, Qwen3’s total service time rose from 3.624 to 12.255 seconds, about 3.38 times as long. There was no positive gain for which to compute time per extra success.

## What should we test next?

Keep city behavior unchanged. First separate seller identity from action position on fresh budgets. Balance all six orders, independently permute the mapping of neutral answer labels, and hold the visible terms and output contract constant within each effort pair. Test both a simple arithmetic benchmark and the fast scorer with and without the total. Check whether the apparent benefit follows the arithmetic or just the extra wording. Compare cap settings with a separately bounded natural-stop condition to see how often the model reaches an answer before an imposed transition. Preserve every wait, deadline and loss.

If a strategy survives those controls, the [five-city experiment](../deliberation.md#five-cities-from-one-starting-point) can test how choices affect neighbors as inventory becomes scarce. These pilots used isolated accounts, guaranteed wages and no strategic interaction. There was no game run, policy change or new model deployment.

## How to reproduce it

Use Python 3 from the repository root. The following commands replay public records without loading a model.

```sh
python3 -B research/run_effort.py --test
python3 -B research/run_effort.py --preflight research/effort-preflight.csv
python3 -B research/run_effort.py --preflight research/effort-warmup.csv
python3 -B research/run_effort.py
python3 -B research/verify_effort.py --test --detail
python3 -B research/effort_results.py --test --detail
python3 -B research/effort_reference.py --test --detail
```

- [Frozen paired protocol and code](https://github.com/ericksoa/political-economy/commit/01f37d8fa686d3fa0c1431c6613236239e9356f9) · [Plan and live-run instructions](2027-01-01-effort.md) · [Rendered input reconstruction](../../research/run_effort.py) · [Independent verification](../../research/verify_effort.py) · [Analysis](../../research/effort_results.py).
- [Reference plan commit](https://github.com/ericksoa/political-economy/commit/3bda6cb1b0d0a3e318a69fe7594c06035ba2ca76) · [Scores and choices](../../research/effort-reference.csv) · [Reference analysis](../../research/effort_reference.py). To rerun, write a new input with `python3 -B research/effort_reference.py --prepare reference.tsv`. With the local Decision model verified and warm, run [EffortReference.cmd](../../mod/CivicObserver/Tests/EffortReference.cmd) with the input and an unused output path. The [runner](../../mod/CivicObserver/Tests/EffortReference.cs) calls the same client as the mod. The text hash covers the user message alone. The paired file hashes the fully rendered Qwen3 prompt. They are deliberately different.
- The [scoring-process warm-up](../../research/effort-warmup.csv) reproduced the [preflight](../../research/effort-preflight.csv) choices and token counts on all eight clock prompts. Completion differences were 223, 223, 223 and 225. The scoring process reached readiness in 1,363 ms. Its eight probes took 3,336 ms, using 352 input and 1,278 output tokens. Each setting answered two of four correctly. The measured financial batch took 79,852 ms including template checks and logging. No private reasoning text is included.
- Qwen3 used the hardware, hashes and settings in the frozen plan. Scoring client SHA-256 `6B3B245340AE071D8A1C79596D9ADAAA98DF9DFA7CA46A8B0D8EFE8DEF365C70`. Reference model `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`, Ollama 0.40.26, context 2,048, one parallel request. Reference executable `C24430EEA485A41D55650FAEC20A05727128BD157A9C17FC92549277BCEBEE8C`. Reference input file `c4a8133f5a21f4be162c1aa77bae8508c750dd9c7f4bb387522d3c695b84a205`. Reference launch with one warm-up took 6,839 ms including 129 input tokens and zero reported output tokens. The batch took 3,309 ms. Both local services shut down after their runs.
- All 240 financial calls and all 120 reference calls matched their scheduled inputs. The independent verifiers rejected 55 damaged paired datasets and 24 damaged reference datasets. These are tests of the records, arithmetic and boundaries. They do not certify a model’s internal reasoning or external validity.
