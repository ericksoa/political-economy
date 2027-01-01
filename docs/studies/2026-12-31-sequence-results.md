# Did asking about the loan first help buyers find the cheaper meal?

**Sequence pilot v1 · Protocol frozen 31 December 2026 UTC, results verified 1 January 2027 UTC.** Keep the single decision as the default. With the Short description, the two formats bought in **190 of 192 matched tests**. Both chose the cheaper shop in all 190. Splitting the question turned the other two waits into purchases and doubled median model service time from 27 to 54 milliseconds.

The most concerning result came before store choice. **The model took the loan on all 2,304 two-step offers** in the controlled tests, even when the fee rose to four credits. This version of a separate borrowing decision offers a way to wait but produced no refusals. It fails as a demonstration of a buyer weighing whether to take on debt.

[Design frozen before scoring](2026-12-31-sequence.md) · [Controlled choices](../../research/sequence-probes.csv) · [Market receipts](../../research/sequence-days.csv) · [Verify the study](#how-to-verify-it) · [In-game panel](../../mod/CivicObserver/README.md#linked-borrowing-and-store-decisions)

## What changed

**Joint** asks the household to buy at North, buy at South or wait. **Split** first asks whether to take the loan or wait. It displays the same two available purchases, stocks, prices and loan terms. An acceptance leads to a second question asking which seller to pay. A wait ends the turn. Where only one store can sell, both versions keep the original single question.

At acceptance the bank has not yet issued a loan. The market holds the two offers fixed while the model chooses a store. Only a valid seller reply can trigger the advance and purchase. A failed answer stops the run. The treatment changes the question structure, where the offers appear and the explicit purchase instruction together. The comparison cannot identify a benefit or harm from the extra model call alone.

## Where the timing mattered to a family

In setting C, Home 2 began the fourth term with four credits, earned 16 at the warehouse and repaid nine. A meal on day one cost eight, leaving three. On day two both stores had a meal at eight. The same household faced these offers under both versions of Short.

| Term 4 for Home 2 | Joint | Split |
| --- | --- | --- |
| Day 2 | Waited | Borrowed 8 and bought at North |
| Day 6 | Borrowed 8 and bought at North | Already owed 9 |
| Final wallet | 3 | 3 |
| Final amount due | 9 | 9 |
| Meals across all three observed terms | 5 | 5 |

Home 2 ate four days earlier under Split. It did not eat more over the full comparison. The loan had not yet reached collection when the study ended. See run 3, term 4, `h1` in the [daily accounts](../../research/sequence-days.csv) and household index 1 in the [payroll records](../../research/sequence-workers.csv).

## Comparing where people bought with whether they bought

For each description the primary slice uses 24 scripted profiles, two price directions, two store-label assignments and two seller orders. One meal costs six or eight, with identical delivery and an eight-credit loan costing nine to repay. A switch from the more expensive seller to waiting counts as a refusal, never as a price improvement. We compare prices only when both versions buy.

| Description | Both buy / 192 | Costlier → cheaper | Cheaper → costlier | Wait → cheap | Wait → costly | Extra credits paid on common purchases, Joint → Split |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Short | 190 | 0 | 0 | 2 | 0 | 0 → 0 |
| Classic | 97 | 19 | 0 | 42 | 53 | 48 → 10 |
| Current | 192 | 0 | 0 | 0 | 0 | 0 → 0 |

Short's primary gain was **zero percentage points**, counting 22 of 24 profiles that bought on both sides in all eight variants and the common purchases from the remaining two. A supplemental [overlap check](../../research/sequence_overlap.py) found that profile 3 repeated a visible context from the [previous price study](2026-12-31-price-results.md). The 72 comparable endpoint calls matched prior choices and scores. Keeping that case in the main result and then removing it as a sensitivity check gave the same conclusion. Without it both bought in 183 of 184 comparisons and always selected the cheaper shop.

Classic illustrates why the denominator matters. Among the 97 common purchases, Split improved the price 19 times and never worsened it. But Split also turned 95 waits into loans. Of those new borrowers, 53 picked the more expensive store. Across all 192 offers, expensive selections **rose from 24 to 58**. The extra spending over the cheaper option rose from 48 to 116 credits. This measures immediate price differences on hypothetical purchases. It is not a welfare estimate.

## Was the extra inference worth it?

The primary slice always paid for two calls in Split because every first answer was “take.” Mean input rose by 92% for Short. Median service time doubled. Measurements include both calls in sequence, exclude queue time and use the same local model.

| Fee-one, unequal prices | Calls / 192 offers | Mean input tokens | Median ms | p95 ms |
| --- | ---: | ---: | ---: | ---: |
| Short Joint | 192 | 382 | 27 | 28 |
| Short Split | 384 | 734 | 54 | 54 |
| Classic Joint | 192 | 378 | 27 | 28 |
| Classic Split | 384 | 731 | 54 | 55 |
| Current Joint | 192 | 387 | 31 | 31 |
| Current Split | 384 | 744 | 54 | 55 |

### Fees, order and labels

The next table counts draws out of 192 opportunities per fee. Order and label flips count changes in whether the household borrowed at fee one, out of 96 matched comparisons each. A seller switch counts only if both versions purchased. A fee increase can make a choice less attractive even when the highest-scoring answer is unchanged.

| Description | Fee 0 | Fee 1 | Fee 4 | Order flips | Label flips | Seller switches on order change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Short Joint | 190 | 190 | 192 | 2 | 2 | 0 |
| Short Split | 192 | 192 | 192 | 0 | 0 | 0 |
| Classic Joint | 96 | 97 | 103 | 29 | 7 | 24 |
| Classic Split | 192 | 192 | 192 | 0 | 0 | 58 |
| Current Joint | 192 | 192 | 192 | 0 | 0 | 0 |
| Current Split | 192 | 192 | 192 | 0 | 0 | 0 |

The absence of borrowing flips under Split reflects universal acceptance. The largest score for waiting at any first step was 0.483. The scripted tests separately verify that an explicit wait creates no loan and skips the second call. Reversing just the take/wait order also left all first choices unchanged. No exact-repeat action drift appeared. When both prices were six, all 515 purchases went to the first listed seller. The other 61 decisions were waits. There was no price premium on these ties. Scores are uncalibrated and the repeated menus do not represent independent people.

## What settled in the markets?

The live model operated six separate fictional markets in each setting. Two stocked stores were needed for a second question. Across the five distinct settings, all 29 such Split offers produced an acceptance and a seller call. Single-store offers could still be declined. The two-step paths had 147 single-store offers in total. Only some purchases had a cheaper alternative.

| After the switch | Classic Joint | Classic Split | Current Joint | Current Split | Short Joint | Short Split |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Funded offers | 106 | 104 | 31 | 31 | 48 | 41 |
| Two stores available | 31 | 13 | 8 | 8 | 14 | 8 |
| Unequal prices available | 6 | 7 | 0 | 0 | 6 | 3 |
| Bought cheaper | 2 | 7 | 0 | 0 | 3 | 3 |
| Bought costlier | 1 | 0 | 0 | 0 | 1 | 0 |
| Waited at unequal prices | 3 | 0 | 0 | 0 | 2 | 0 |
| New loans | 15 | 20 | 30 | 31 | 30 | 30 |
| Borrowed in consecutive terms | 2 | 2 | 9 | 9 | 9 | 9 |
| Loans reaching collection | 11 | 14 | 20 | 20 | 19 | 19 |
| Loans with write-offs | 5 | 6 | 6 | 5 | 5 | 5 |
| Principal advanced | 120 | 160 | 240 | 248 | 240 | 240 |
| Cash recovered | 55 | 77 | 132 | 137 | 128 | 128 |
| Principal lost | 39 | 43 | 42 | 38 | 38 | 38 |
| Fees lost | 5 | 6 | 6 | 5 | 5 | 5 |
| Claims outstanding at the end | 36 | 54 | 90 | 99 | 99 | 99 |
| Loan-related model calls | 106 | 117 | 31 | 39 | 48 | 49 |
| Loan-related input tokens | 33,446 | 36,227 | 9,733 | 12,346 | 15,400 | 15,554 |

The store paths create different opportunities as earlier buyers consume limited stock and funds. In Short the two-step market used eight seller calls, but it encountered seven fewer offers. Net loan-related work went from 48 calls to 49 and from 15,400 to 15,554 input tokens. Summed loan service time rose from 1,184 to 1,208 ms. Including all other decisions in terms 2–4, Short used 1,048 calls under Joint and 1,050 under Split. The controlled comparison kept the number of opportunities fixed. The market did not.

The two versions matched up to their first two-store offer wherever one occurred. Classic never had that opportunity in A, and Current never had it in C. Of the five first two-store offers in Short, four chose the same store and one switched from waiting to buying. New household loans are counted from day two of term 2. Consecutive borrowing counts a home once per setting. Principal is recovered before fees. Claims still open in term 4 have no observed maturity.

| Meals in terms 2–4 | Classic Joint | Classic Split | Current Joint | Current Split | Short Joint | Short Split |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 16 | 16 | 20 | 20 | 20 | 20 |
| B | 24 | 26 | 36 | 36 | 37 | 37 |
| C | 23 | 28 | 29 | 29 | 28 | 28 |
| Queue | 16 | 20 | 17 | 22 | 22 | 22 |
| Labels | 17 | 17 | 18 | 18 | 18 | 18 |
| Repeat A | 16 | 16 | 20 | 20 | 20 | 20 |
| Total excluding repeat | 96 | 107 | 120 | 125 | 125 | 125 |

Across the 24 days including the common first checkout, Classic wages rose from 640 to 688, Current wages from 752 to 784, and Short wages remained at 792. With Short, **all 20 home-by-setting meal totals stayed the same**. Different purchase days and prices can still matter to a household. All elections retained the no-tax policy and no warehouse failed.

B and C rotate menus. Queue changes the order of buyers and Labels exchanges store names. The fresh A repeat matched across the eleven market tables excluding timing and run identifiers. These variations share an interacting economy and one model. They cannot validate human preferences or establish that more borrowing improves welfare.

## Next test

Isolate the borrowing question before changing any defaults. Hold both stores, loan terms and the full household ledger fixed. Vary the labels for accepting and declining separately from how the two outcomes are explained. Check that the model can refuse expensive credit, still buy when terms improve and preserve those choices under reordered menus. Use new cases and compare the surviving formats against Joint in complete markets. Keep declines in the denominator and account for every extra call.

## How to verify it

The [study design](2026-12-31-sequence.md), [decision logic](../../mod/CivicObserver/SequenceStudy.cs), [runner](../../mod/CivicObserver/Tests/Sequence.cs) and original independent checkers were frozen in [`ddc1dbe`](https://github.com/ericksoa/political-economy/commit/ddc1dbe541d2fc8b3f0820b3fa7f4af7e7a6c8b1) before scoring. Run these commands from the repository root with Python 3. Replaying the published fictional records requires neither the model nor the game.

```sh
python3 -B research/verify_sequence.py --test
python3 -B research/sequence_results.py --test --detail
python3 -B research/sequence_probes.py --test --detail
python3 -B research/sequence_overlap.py --test
```

- The [replay](../../research/verify_sequence.py) reconstructs the [model calls](../../research/sequence-choices.csv), [ballots](../../research/sequence-votes.csv), [worker agreements](../../research/sequence-talks.csv), [wages and collections](../../research/sequence-workers.csv), [retail payroll](../../research/sequence-firms.csv), [supply contracts](../../research/sequence-contracts.csv), [opening orders](../../research/sequence-openings.csv), [warehouse production](../../research/sequence-flows.csv), [inventory lots](../../research/sequence-lots.csv) and [business loans](../../research/sequence-bridges.csv). It checks each close against 376 credits and the 32 initial rations plus production less consumption.
- The [settlement and cost analysis](../../research/sequence_results.py) joins each call or pair of calls to one household turn. In [daily receipts](../../research/sequence-days.csv), fields `h0` through `h3` represent Homes 1–4. A receipt gives the first checkout choice, retry, physical seller, spending, meal, wallet, subsidy, final loan reply, draw and debt. Waiting is a decision. A dash means no loan offer.
- The [controlled checker](../../research/sequence_probes.py) reconstructs the schedules, seller labels, order and permissible responses for [all diagnostic calls](../../research/sequence-probes.csv). It rejects a seller request after a refusal, an acceptance without a seller answer, and mismatched profiles or menus. It counts each completed opportunity once, even if it required two model calls.
- [Run Steps in the paused lab](../../mod/CivicObserver/README.md#linked-borrowing-and-store-decisions) for setting A. Ordinary shopping, retries and checkout priority are unchanged. The [scripted checks](../../mod/CivicObserver/SequenceChecks.cs) exercise stale funding, missing replies, expiry, invalid choices, duplicate attempts and daily settlement parity under the same decisions.

## Execution record

- Windows 11, RTX 5090, local cloud-disabled Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4. Model digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 204 checked C# and command files matched. Windows passed 6,053 scripted checks and the neighborhood rehearsal. Installed DLL SHA-256 `C23E2B9C7A38B0ECA36E4EBAB1BF2692250446233237B20886ECD368AFC7CA29`. Standalone runner SHA-256 `1C2963CC59CC59676DD6A842A0F8CE6EEB5C364A1CFCC4E68894434F59B6BE74`.
- The complete standalone run took 453.497 seconds after the model loaded. The six series used 9,052 fresh calls and 3,000 shared replies with 3,256,062 input tokens. Median and p95 service times were 31 and 32 ms per fresh call. The 4,608 controlled opportunities used 6,912 calls, 2,579,712 input tokens and 190.612 seconds of summed model service. Both sets recorded zero generated tokens.
- The replay checked 1,248 market days including 96 practice days, 4,608 evaluated household days and 3,312 post-switch turns. It rejected 360 altered market datasets and 43 corrupted decision sequences. No invalid replies or expirations interrupted the run. We also ran the earlier market regression checks.
- The separate paused lab check reproduced setting A across all 24 term and path views. It used 1,443 fresh calls, 500 shared replies and 525,275 input tokens with zero generated tokens, missing usage counts or invalid answers. Median and p95 service times for the most recent 512 calls were 52 and 53 ms, excluding the queue. Browsing added no requests.
- The city remained paused at frame 28,506,950. The pinned native household held 2,684 before and after. All loan transfers ran in the mod's fictional economy. We exited without saving, restored five-minute autosave with two slots, verified all six original save files and confirmed the game and model service stopped. Captures and game files stay private.
