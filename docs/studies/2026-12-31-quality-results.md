# Fewer choices flipped, but the shops stopped bargaining

**31 December 2026 UTC · Decision quality pilot v1.** We predicted that presenting facts in standard fields and averaging model scores across menu rotations would reduce the number of decisions changed by presentation alone. **The combined policy passed that test and failed the replacement checks.** It accepted all 90 diagnostic purchase offers under the base description. With the same numbers and a paraphrase it countered all 90. Raising the price from three to seven changed none of the 30 matched base bids.

Keep the existing policy as the comparison point. All four policies can be selected inside the disposable lab. No new approach earned a recommendation for ordinary play, a training target or a model of human conduct.

[Study design](2026-12-31-quality.md) · [Decision scores](../../research/quality-probes.csv) · [Market receipts](../../research/quality-days.csv) · [Reproduce the benchmark](#reproduce-the-benchmark)

## What we tested

The [earlier diagnostic](2026-12-31-reliability-results.md) included seller histories that the market could never have produced. This time we ran a fresh four-home economy. We moved 13 opening credits from North and eight from South to the warehouse. The total remained 376. We froze the selection rule and the policies before scoring. There was no training or tuning on the resulting market states.

We took all 15 operating warehouse openings reached by Normal in terms 2–4 of the first five settings. We rebuilt each actor's own cash, stock, sales volume and receipts from the previous close. All **63 actual negotiation decisions** that could be compared with the exact same prose and menu were reproduced, including their score vectors. The diagnostic then substituted prices, costs and counteroffers, without changing any market result. The model saw its own facts and options, never a prior answer, policy identity, outcome or preferred action. The model can see the prompt format itself.

| Policy | Input format | How the action is chosen |
| --- | --- | --- |
| Normal | Existing corrected prose | Take the model's single selection |
| Facts | Standard field order | Take the model's single selection |
| Cycle | Existing corrected prose | Average each action's scores over cyclic rotations |
| Blend | Standard field order | Average each action's scores over cyclic rotations |
| Simple rule | Numerical fields only | Apply the predeclared price and cost thresholds outside the market |

Only wholesale quotes, buyer bids and seller replies change policy. In a cycle each action appears in each position once. For a three-choice bid, each action's three scores are averaged before any contract is signed. Ties go to the first canonical action. A single pass preserves the service's selected label.

## Presentation changes

Each cell counts decisions that changed after a change of labels, an alternate description or, for three-choice questions only, a reversal of the menu. Lower is better for this test alone.

| Policy | Buyer bids / 270 | Seller quotes / 90 | Seller replies / 360 | Changes / 720 | Pooled | Equal weight per distinct state |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Normal | 93 | 10 | 121 | 224 | 31.11% | 30.40% |
| Facts | 88 | 27 | 43 | 158 | 21.94% | 20.48% |
| Cycle | 88 | 15 | 110 | 213 | 29.58% | 29.60% |
| Blend | 90 | 34 | 41 | 165 | 22.92% | 20.79% |
| Simple rule | 0 | 0 | 0 | 0 | 0.00% | 0.00% |

Blend avoided 59 changes overall relative to Normal. **Seller replies account for 80 fewer changes, while seller quotes changed 24 more times.** The headline improvement hid that regression. Standard fields alone produced seven fewer changes than Blend. The simple rule is invariant by construction. It cannot establish the right behavior.

There were 300 conditional decision cases and 210 distinct combinations of actor, economic state and question after removing run and term IDs. The final column averages each distinct state's mismatch rate once. Repeated histories do not explain the direction of the result. Each opening contributes 48 comparisons in the pooled result. Binary order changes are excluded for every policy because reversing an averaged two-action menu reuses both calls. For three choices, the three reversed rotations are disjoint from the three used in the forward average.

Blend made zero base-to-renamed and zero forward-to-reversed buyer changes. **All 90 of its buyer changes came from rephrasing the fields.** Facts changed 88 of those 90 decisions. These are bundled renderings. For example, the prose calls the opening refill a request, while the field descriptions refer to an automatic refill with cash and capacity limits. Those phrases may suggest different certainty. We cannot attribute the effect solely to layout or identify the model's motives.

## Responses to economic incentives

The table counts changed actions within matched pairs. A larger count indicates sensitivity. It does not tell us whether the direction was reasonable.

| Policy | Buyer, ask 3→7 / 30 | Seller quote, costs 8→32 / 15 | Seller reply, ask 3→7 / 60 | Seller reply, costs 8→32 / 90 |
| --- | ---: | ---: | ---: | ---: |
| Normal | 15 | 0 | 27 | 7 |
| Facts | 0 | 2 | 33 | 41 |
| Cycle | 23 | 5 | 28 | 8 |
| Blend | 0 | 4 | 32 | 42 |
| Simple rule | 30 | 15 | 30 | 60 |

- All 15 Normal and 23 Cycle buyer changes went from accepting to countering as the ask rose. The field policies lost the counteroffer action entirely under base wording. No AI policy rejected a base ask outright. A rare refusal cannot be considered preserved when it was never observed.
- Higher materials costs moved four Blend quotes from five to seven. All five Cycle quote changes went the other way. Normal always quoted seven. No AI policy used the lowest quote of three under the base wording.
- All 42 Blend seller changes under higher costs went from matching to declining. In the price comparison, raising the ask also raises the offered counter from two to six. This cannot identify the effect of the counter alone.
- The reference buyer reserves a margin of two against its previous average retail receipt, and counters if a one-credit reduction would cover it. The supplier quotes five or seven and requires full one-batch cost recovery to match. This rule is a diagnostic yardstick only. It ignores demand uncertainty, future trades and household welfare.

## What happened when the policies traded?

These paths made fresh model decisions and settled real transfers within a fictional ledger. The table counts meals for the same four homes over the 24 days after their common opening term. There were 96 possible meals per path. The market-level menu rotations in B and C affect many decisions beyond negotiation. All policies use the same priorities within a setting. The bank test above instead varies presentation on fixed economic facts.

| Setting | Normal | Facts | Cycle | Blend |
| --- | ---: | ---: | ---: | ---: |
| A | 10 | 32 | 10 | 32 |
| B | 33 | 33 | 31 | 33 |
| C | 11 | 27 | 11 | 27 |
| Queue | 30 | 27 | 12 | 27 |
| Labels | 11 | 37 | 22 | 37 |
| Repeat A | 10 | 32 | 10 | 32 |

In A, the warehouse started term 2 with 99 credits and two units left from the grant. Normal quoted seven, hired one worker and shipped ten units. Neither shop obtained a contract in term 3. In term 4 one shop accepted seven and requested 16 units. The warehouse hired nobody and shipped nothing. It remained open with 137 in cash. A solvent supplier can still leave the shops empty.

Facts and Blend quoted five throughout A. In term 2 North received seven units for 35 and South received nine for 45. In the following two terms the warehouse delivered nine and eleven units. Five shifts produced 40 new units. The warehouse sold 34 of those plus two donated units. The shops ended with four unsold units. These quantities reconcile the 36 deliveries to 32 meals.

| A, terms 2–4 | Normal | Facts | Cycle | Blend |
| --- | ---: | ---: | ---: | ---: |
| Units delivered | 10 | 36 | 10 | 36 |
| Wholesale receipts | 70 | 180 | 60 | 180 |
| Local operating result | 24 | 44 | 16 | 44 |
| Paid household-terms / 12 | 6 | 11 | 5 | 11 |
| Wages by home, 1 to 4 | 0 / 72 / 32 / 40 | 32 / 72 / 80 / 48 | 0 / 72 / 32 / 16 | 32 / 72 / 80 / 48 |
| Meals by home, 1 to 4 | 0 / 3 / 6 / 1 | 4 / 9 / 14 / 5 | 1 / 3 / 5 / 1 | 4 / 9 / 14 / 5 |
| Spending by home, 1 to 4 | 0 / 22 / 44 / 8 | 30 / 60 / 92 / 38 | 8 / 20 / 34 / 8 | 30 / 60 / 92 / 38 |
| Bank losses | 9 | 0 | 7 | 0 |
| Debt due at close | 0 | 9 | 0 | 9 |

Facts and Blend reproduced the same decoded market decisions and all economic outcomes across all six settings. Each accepted all 36 live bids. Normal countered 21 of 36 and Cycle countered 29. No warehouse failed. The no-tax program won all 78 elections counting each series' opening once. Repeat A matched A on all ten market files, excluding elapsed times and run ID.

**No policy protected every household.** In setting B both Normal and Blend served 33 meals. Home 3 gained two, while Homes 2 and 4 each lost one. In Queue, Blend cost Home 1 one meal and Home 3 two. Counting each of four homes in five distinct settings once, Facts and Blend each had four losses relative to Normal. Cycle had eight, including all four homes in Queue. Home 3 fell from six meals to zero there. These comparisons describe linked model trajectories, not independent household samples or effects on human welfare.

## What did averaging cost?

| Policy | Negotiation decisions | Actual negotiation calls | Mean input tokens per applied choice | Median / p95 ms | Calls per choice on common grid | Mean input tokens on grid | Mean summed ms on grid |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Normal | 75 | 75 | 300.9 | 24 / 25 | 1.0 | 289.0 | 23.85 |
| Facts | 54 | 54 | 318.9 | 24 / 26 | 1.0 | 304.1 | 24.35 |
| Cycle | 83 | 220 | 799.2 | 70 / 71 | 2.4 | 703.3 | 55.87 |
| Blend | 54 | 162 | 956.6 | 71 / 76 | 2.4 | 735.4 | 56.69 |

The first four columns after policy cover only negotiation decisions and include Repeat A. The live mix differs because a shop taking the seller's first offer generates no counteroffer response. Blend used three times as many negotiation calls as Facts for identical choices and market outcomes. Neither met the conditions for replacing Normal. Cycle preserved response counts but made warehouse quotes less stable and left some homes worse off.

The last three columns compare policies on the same 300 base questions, derived from the separate diagnostic grid. A three-way question takes three calls under averaging and a binary question two. Summed service time for a reconstructed diagnostic cycle peaked at 78 ms. This excludes scheduling and cannot measure a wall-clock deadline. Market choices use a single 20-second deadline across their calls. No choice was missed, interrupted or expired. Numbers here measure local model work, not dollar costs or citywide capacity.

## Reproduce the benchmark

The [study plan](2026-12-31-quality.md), [C# runner](https://github.com/ericksoa/political-economy/tree/4c0c9cd6c87e1181f48983e1398433a9d5701588/mod/CivicObserver) and independent replay were frozen before scoring. From the repository root, use Python 3 without the model or game.

```sh
python3 -B research/verify_quality.py --test
python3 -B research/quality_probes.py --test
python3 -B research/quality_results.py --detail
```

The [market replay](../../research/verify_quality.py) reconstructs eligibility, menu order, payments, costs and inventories. The [diagnostic replay](../../research/quality_probes.py) checks the actor's own prior ledger, every price and every permutation. The [results script](../../research/quality_results.py) computes the pooled and distinct-state comparisons, compares repeated choices, checks the four economic contrasts and reports effects on the original homes. See [Decision quality in Civic Observer](../../mod/CivicObserver/README.md#decision-quality) to run the live A comparison or export a fresh series.

- The [choice log](../../research/quality-choices.csv) tracks logical decisions. Count each call number once within a run. The [scored calls](../../research/quality-ballots.csv) give individual model requests for quotes, bids and responses. The former already includes the latter's usage. Do not sum the two. The [votes](../../research/quality-votes.csv) are separate political choices.
- [Contracts](../../research/quality-contracts.csv) show accepted rates, requests, deliveries and cash paid. [Warehouse flows](../../research/quality-flows.csv) and [inventory batches](../../research/quality-lots.csv) separate donated receipts from local production. [Retailers](../../research/quality-firms.csv), [wage negotiations](../../research/quality-talks.csv) and [worker records](../../research/quality-workers.csv) identify who earned a wage. In [daily accounts](../../research/quality-days.csv) Home 1 is `h0`. See [the wholesale field guide](2026-12-31-wholesale-results.md#reproduce-the-comparison).
- [Isolated scores](../../research/quality-probes.csv) never settle a transaction. Each row retains the displayed menu, selection and score vector in the same order. Each case identifies its Normal run and term. A seller's answer names the shop as counterparty but uses the warehouse's own books. Prices, counteroffers and current input costs in the diagnostic grid are conditional substitutions. Only the histories and the matched subset of choices were observed in the market.

## Execution record

- Windows 11, RTX 5090, cloud-disabled Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4. Model digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 158 checked source and command files matched. Windows passed 4,566 checks and the neighborhood rehearsal. Installed DLL SHA-256 `C752CE67D3CBE0D37C432C9902EE521001CF5ED347AD255B29A17CD7E2B12AAE`. Exporter SHA-256 `6EBFF88FC55BB559E8BBC8417300212097BDE581BD04C01B8869E984C96B8FC8`.
- Six series plus diagnostics finished in 361.140 seconds after model load. Markets used 7,274 fresh decisions, 1,812 reused opening replies, 7,519 physical calls and 2,637,603 input tokens. Of those physical calls 511 were negotiation scores. The separate 6,480 diagnostic calls used 1,980,756 input tokens. Neither generated text tokens. There were no reported failures.
- The independent checker reconstructed 864 days including 96 practice days, 3,072 evaluated household-day receipts, 192 shop contract records and all 511 individual negotiation calls. It rejected 275 damaged records. The diagnostic checker rejected 45 altered grids. Score validation checks internal consistency and the chosen action. It cannot independently authenticate the responses.
- A fresh [in-game A run](../../mod/CivicObserver/README.md#decision-quality) completed 1,180 decisions using 1,221 calls plus 303 reused replies. The service reported 430,159 input tokens, zero generated and no invalid answers. Median and p95 were 51 and 53 ms over the most recent 512 calls, excluding scheduling. All 16 term and policy views matched the standalone records for contracts, payments, household results and negotiation cost. Browsing did not increase requests. The service timing counts individual calls, while the market display counts decisions.
- The city stayed paused at frame 28,506,946. The pinned household still had 2,684 in native game cash when the panel closed. We exited without saving, restored five-minute autosaves with two slots, verified all six original files against backups and confirmed that the game and launcher service stopped. The new policies run only in the fictional lab. Captures and saves stay private.

## Limits and next experiment

The replay can check internal consistency and recompute choices from saved scores. It cannot independently authenticate model scores or establish which response a human would choose. Scores share states and calls, so the 720 comparisons are not independent observations. The fixed case order, the small number of histories and the absence of rare actions constrain the result. Normal supplied the case distribution. A different reference policy could reach other states.

Next, isolate the buyer's understanding of automatic refills. Change one clause at a time, state the possible cash debit explicitly and test on newly held-out records. A separate treatment could let the shop choose its opening order. Keep these evaluation cases out of future training and distillation.
