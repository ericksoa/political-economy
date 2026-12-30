# A refund mattered only when the cheaper pack sold out first

**30 December 2026 UTC · Engineering pilot with local Nemotron 3.5 Decision 8B.** Both households tried to buy the same cheap pack. The household that won it missed the first meal because delivery took 70 minutes. The other household got a chance to switch to the faster store, provided it could pay.

The [prespecified prediction](https://github.com/ericksoa/political-economy/blob/bb8c34a3ad0fe1f1ef505aff5487d96548268df5/docs/studies/2026-12-30-recovery.md) **failed**. With the original buyer first in line and Fast priced at nine, returning six credits did not get food to that household before its first meal. The buyer won the slow pack under either policy.

A different pairing produced the biggest change. When the neighbor won the cheap pack and Fast cost nine, the buyer could afford Fast only with the refund. That changed the buyer’s modeled meals from **zero to three**. The neighbor still ate twice. Cutting Fast's price to six eliminated the difference.

## What changed across the eight markets

The [earlier city run](2026-12-30-food-results.md) provided one number, the 2,079 simulation frames from checkout to a failed path. In this replay the failure occurs about 11.4 game minutes after checkout. Fast arrives near minute 31.4, Saver near 81.4. Both homes try to eat at minutes 60, 120 and 180. Each replacement store has one pack of three rations. Both households can decline to order.

| Fast price | First claim on Saver | Buyer meals, held → refunded | Neighbor meals, held → refunded | Combined meals, held → refunded |
| ---: | --- | ---: | ---: | ---: |
| 9 | Buyer | 2 → 2 | 3 → 3 | 5 → 5 |
| 9 | Neighbor | **0 → 3** | 2 → 2 | **2 → 5** |
| 6 | Buyer | 2 → 2 | 3 → 3 | 5 → 5 |
| 6 | Neighbor | 3 → 3 | 2 → 2 | 5 → 5 |

All four standalone batches and a separate run inside the paused game gave the same allocations. These are four comparisons of a single recorded timing under constructed conditions. They do not estimate the probability that a refund helps a real household.

### Follow the money in the nine-credit case with neighbor priority

Both homes chose Saver. The neighbor paid three for its pack and had six credits left. The original buyer's losing request reserved no stock and cost nothing. What happened next depended on whether the six credits from the failed order were released.

| Closing account | Six credits held | Six credits refunded |
| --- | ---: | ---: |
| Buyer cash | 6 | 3 |
| Neighbor cash | 6 | 6 |
| Held for the original order | 6 | 0 |
| Fast till | 0 | 9 |
| Saver till | 3 | 3 |
| Original till | 0 | 0 |
| **Credits accounted for** | **21** | **21** |
| Original shop stock | 3 | 3 |
| Fast stock | 3 | 0 |
| Saver stock | 0 | 0 |
| Pantries at close | 1 | 1 |
| Rations consumed | 2 | 5 |
| **Rations accounted for** | **9** | **9** |

With six credits held, Fast was unaffordable. The buyer never received a retry question. Three rations sat unsold at Fast while the buyer missed three meals. With the refund, the model chose Fast on a fresh menu containing Fast and Wait. A distinct replacement order moved nine credits into escrow, then credited the seller and pantry at the simulated handoff. The buyer finished with three credits. No live game household or shop paid for these orders.

## What the model actually chose

Across four standalone batches the model made 24 fresh first choices and 20 fresh retries. All 24 first choices were Saver. All 20 retries were Fast. There were 48 additional uses of identical answers in the same household and batch. Each priority pair began with identical first choices. No decision failed or timed out.

The repeated first choices changed **0 of 12** times with identical presentation and **0 of 12** times with the option sequence reversed. Scores did move. Among three-option first decisions, the Saver score ranged from 0.868 to 0.982. Saver was always the middle option in those menus, and the names themselves carry meaning. The test cannot establish a general preference for low prices, robustness to position, or human realism. The scores do not explain motives.

| Evidence | What it supports | What remains unknown |
| --- | --- | --- |
| Earlier Cities II checkout and path failure | The elapsed time that starts the replay | Native refund or delivery |
| Live local model calls | Initial preference and the response to losing stock in these prompts | Human purchasing behavior |
| [Market rules](../../mod/CivicObserver/RecoveryMarket.cs) | Budget, order ownership, timing, settlement, meal checks and priority | Actual replacement travel, welfare or hunger |
| [Observer](../../mod/CivicObserver/RecoveryPanel.cs) on the paused lab save | Fresh inference in the game and all eight outcomes browsable at a fixed frame | Performance while the city advances or general observer independence |

## Reproduce and check

From the repository root, run the [Python checker](../../research/verify_recovery.py) without a game, model or extra packages.

```sh
python3 -B research/verify_recovery.py --test
```

The [calls](../../research/recovery-calls.csv) and [household outcomes](../../research/recovery.csv) come from the Windows runner. Within a batch, call numbers start at one. A reused answer points back to its first call, including when the source is another market. Home 0 is the original buyer and home 1 is the neighbor. Even markets give the buyer priority. Markets 0–3 charge nine, 4–7 charge six. Markets 0, 1, 4 and 5 refund the failed purchase. Shared balances repeat on each household row. Count them once. A blank retry denotes no second call. A blank score means the action was absent.

The checker reconstructs affordable menus, shared choices, tie resolution, retries, delivery times, meal outcomes and balances from the exported decisions. It reconciled 32 markets and rejected 32 deliberately damaged records. The [Windows checks](../../mod/CivicObserver/RecoveryChecks.cs) also exercised 158 feasible scripts plus invalid, delayed, duplicated and missing responses. The full Windows build passed 1,046 checks and separate access, receipt, trip, neighborhood, labor, production, display and retained-choice tests. All 104 checked source and command files matched between machines.

Use the [mod guide](../../mod/CivicObserver/README.md#recovery-after-a-failed-order) and [frozen implementation](https://github.com/ericksoa/political-economy/tree/bb8c34a3ad0fe1f1ef505aff5487d96548268df5/mod/CivicObserver) for new model calls. Batches 1 and 4 use normal menus, 2 and 3 use reversed menus. Only identical household, prompt and question combinations within a batch can reuse a reply. No generated rationales, random seed or fallback policy. The four exports preceded the separate in-game run.

- Windows 11 on RTX 5090, Ollama 0.40.26, loopback only, cloud disabled. Decision 8B NVFP4 digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. The loaded model reported 8,179,154,943 bytes in GPU memory and a 2,048-token context.
- With the game at its main menu, the standalone runner took 1.529 seconds for 44 fresh calls after model warmup. Median 26 ms and p95 44 ms. It reported 11,276 input tokens and zero generated tokens. Choice scoring still uses computation.
- Inside the paused lab at frame 28,506,940, the observer reported 11 fresh calls, 12 reused decisions, zero invalid answers, 2,819 input tokens and zero generated tokens. Median 44 ms and p95 94 ms. Browsing choices and receipts did not increase the count. These short samples cannot measure speed while playing.
- Installed mod SHA-256 `364856B160D1869FFAEC4F0B0EBEF7700CB030193DBBFF76CEB439F6E2121177`. Standalone runner SHA-256 `7867255C227505062E60A512A3474F713B8D7A9FF0F2133D719D30B8C6680E59`. Same [lab save](2026-12-30-receipt-results.md#reproduction-and-limits). The in-game run used the recorded delay. Starting from another newly failed trip was not tested live. The replay closed back to the same pin, game frame and household cash. We exited without saving and verified all six original files against their backups. Autosave was restored to five minutes and two slots. The local model service stopped when the game closed. Captures remain private.

**Next research question.** Does the preference survive when Saver appears first or last, the shops have neutral names and the delivery times trade places? Hold the economic options fixed for the presentation tests. Then vary price and time separately. Keep [#9](https://github.com/ericksoa/political-economy/issues/9) open for native transaction evidence and keep these fictional transfers out of [#11](https://github.com/ericksoa/political-economy/issues/11).
