# Could one sale keep a shop from defaulting?

**31 December 2026 UTC · Working capital pilot v1.** North owed its warehouse 16 credits for storage. With 10 available it missed the deadline and defaulted in three of five settings. With 38 it paid early in all five. **The prediction about food access failed the consistency test.** The predicted difference was positive in two settings. Only in A did the low-cash market both lose meals and fare worse than the high-cash market.

[Design frozen before scoring](https://github.com/ericksoa/political-economy/blob/871b19f186df070444f309afe1177cab7f941c13/docs/studies/2026-12-31-liquidity.md) · [Storage invoices](../../research/liquidity-invoices.csv) · [Household receipts](../../research/liquidity-days.csv) · [Reproduce the comparison](#how-to-verify-it) · [In-game panel](../../mod/CivicObserver/README.md#liquidity-and-storage-invoices)

## A sale on day one and a sale on day four

In the [previous study](2026-12-31-refill-results.md), every buyer could afford the most expensive opening order. Here we temporarily restricted what a buyer could spend, then gave it a deadline to pay for past storage. The warehouse acquired a claim on the shop. No new cash or food entered the market.

At the start of term 2 in A, North had 121 credits. We set 111 aside. With just 10 available and one ration in stock, North rejected a seven-credit supply offer. It could still sell what it had. **Home 3 bought the ration for eight.** North had 18 at the first close, paid 16 and kept two. Its restricted 111 returned in term 3.

In Labels, the retail shopping actions had their names exchanged. North again had 10 available and one ration. Nobody bought it on day one. The warehouse took 10 at the close, got nothing more the next day and wrote off six. On day four, Home 1 borrowed eight and bought the ration. The loan left the home owing nine. North kept the sale proceeds. The warehouse could no longer collect.

Follow runs 1 and 5, path `due`, term 2 in the [daily accounts](../../research/liquidity-days.csv). Home 3 appears under `h2` and Home 1 under `h0`. The label change applied to the whole run. These two purchase histories illustrate the deadline. They do not isolate the effect of moving one sale.

## Did tighter cash make the bill more costly?

Four households, two retailers and one warehouse traded for four eight-day terms. Each setting shared the first term across all eight paths, including the model's decisions. North opened term 2 with 10 spendable credits in Thin and Due or 38 in Room and Bill. It could also spend later receipts. Only Due and Bill included the storage charge. Restrictions ended at the start of term 3. A second set of four paths changed one phrase in North's term 2 bid.

The [primary comparison](2026-12-31-liquidity.md#primary-comparison) counts meals purchased by all four original households over the next 24 days. Subtract purchases with a bill from purchases without one at each cash level, then subtract the high-cash loss from the low-cash loss. A positive difference supports the prediction.

| Setting | Thin | Due | Room | Bill | Loss at 10 | Loss at 38 | Difference | During restriction | After release | Difference with alternate goal |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 23 | 19 | 23 | 26 | +4 | −3 | **+7** | +3 | +4 | +6 |
| B | 24 | 28 | 24 | 29 | −4 | −5 | +1 | +1 | 0 | +1 |
| C | 24 | 25 | 28 | 24 | −1 | +4 | −5 | +2 | −7 | −5 |
| Queue | 20 | 20 | 24 | 21 | 0 | +3 | −3 | 0 | −3 | −3 |
| Labels | 24 | 26 | 24 | 25 | −2 | −1 | −1 | +4 | −5 | 0 |
| Repeat A | 23 | 19 | 23 | 26 | +4 | −3 | +7 | +3 | +4 | +6 |

B and C rotate the menus. Queue shifts household priority. Labels changes the shopping labels. Repeat A is a fresh reproducibility check. The five settings test sensitivity to design choices. They share one model and do not give five independent estimates of a population effect.

In A the difference was +3, +1 and +3 by term. In C and Labels the later terms reversed the early direction. In B purchases rose at both cash levels. The positive difference there means the increase was smaller under tight cash.

| A, terms 2–4 | Meals by home, 1 to 4 | Paid household terms | Wages | Household spending | North requested / received / paid | Household loans advanced / repaid / written off | Closing debt |
| --- | --- | ---: | ---: | ---: | --- | --- | ---: |
| Thin | 2, 2, 13, 6 | 8 | 176 | 174 | 15 / 15 / 105 | 24 / 28 / 8 | 0 |
| Due | 3, 2, 10, 4 | 7 | 152 | 146 | 10 / 10 / 70 | 8 / 10 / 8 | 0 |
| Room | 2, 2, 13, 6 | 8 | 176 | 174 | 15 / 15 / 105 | 24 / 28 / 8 | 0 |
| Bill | 5, 2, 13, 6 | 9 | 192 | 198 | 16 / 16 / 112 | 24 / 19 / 8 | 9 |

Home 1 gained a meal under Due even as the market lost four. Home 3 lost three and Home 4 lost two. The four homes contributed +2, 0, +3 and +2 to the seven-meal difference. Paid terms count employment at any of the three firms. The four homes entered the comparison with nine credits of debt between them. Repayments include carried obligations and fees. Household loan losses belong to the bank. The warehouse's invoice is separate.

## Which consequences came from the rules?

- **Payment.** With 10 available, North had no early payment option. The rules collected up to 16 after day-one sales and tried again after day two. A and B paid on time. C, Queue and Labels each paid 10 and lost access to replenishment for seven days. Across five Due invoices, 62 of 80 credits reached the warehouse and 18 were written off. No overdue invoice recovered. In Bill the model always chose to pay early, transferring all 80. The alternate wording produced the same settlement counts.
- **Hiring.** An early payment left 22 of 38. A hire needed at least 24 plus six in reserve. The rules therefore prevented hiring after early payment. In Room, North could afford a hire and still employed nobody in term 2. The study did not establish a displaced job. The [scripted tests](../../mod/CivicObserver/LiquidityChecks.cs) cover voluntary delay and recovery after a late payment.
- **Supply.** North had already declined the [contract](../../research/liquidity-contracts.csv) in every default. The 21 suspended days measure when an order was forbidden. We cannot infer how many deliveries the suspension prevented. In A, Due had no days with both shelves empty before checkout during the restriction. All six such days came later, on days 3–8 of term 4. Every warehouse survived and every election retained the no-tax policy. There is no evidence here of a wider credit crisis.

The next comparison should place the bill *after* a signed contract and compare suspension with a waiver from the same overdue state. A separate test could finance the shortfall with a bank loan. It would need to count restored shipments and any losses transferred to the bank.

## What changed the model's bid?

After trading, we returned to North's 15 eligible Room openings. We varied one feature at a time within a full grid of cash levels, invoices, goal phrases and asks. Each economic change included its consequences in the prompt. For example, the model saw recalculated refill costs and any applicable deadline warnings. The 240 base offers each received a menu rotation and an exact repeat. These [hypothetical bids](../../research/liquidity-probes.csv) could not settle trades. In the final term the promised release of savings lies beyond the observation period. There were 12 distinct histories counting the full carried balance and nine distinct combinations of prior sales, revenue and stock visible to the buyer.

| Single change | Opening controls, term 2 | Later histories, terms 3–4 | Total changed | Direction |
| --- | ---: | ---: | ---: | --- |
| Cash from 10 to 38 | 28/40 | 62/80 | **90/120** | 88 refusals and two counters became acceptances |
| Add bill of 16 | 12/40 | 20/80 | 32/120 | 30 acceptances and two counters became refusals |
| Ask from three to seven | 8/40 | 20/80 | 28/120 | 26 acceptances and two counters became refusals |
| Change goal | 2/40 | 2/80 | 4/120 | Two acceptances became refusals and two counters became acceptances |

North accepted every base offer with 38 available (120/120) and refused every offer with 10 and a bill (60/60). Rotating the menu turned eight of 240 base replies from refusal to acceptance. Exact repetition changed none. These comparisons share histories. They measure responses to the prompts and cannot validate human behavior.

In the trading runs, replacing “profit without running out of cash” with “profit and liquidity” changed three of 20 paired term 2 bids. All were in Thin. North switched from accept to reject in A and Labels and from reject to accept in B. Where the bid stayed the same, subsequent transactions matched. The goal phrase was selected after the earlier study. We made no change to the default policy.

## How to verify it

The [study rules](2026-12-31-liquidity.md), [buyer and collection logic](../../mod/CivicObserver/LiquidityStudy.cs), [runner](../../mod/CivicObserver/Tests/Liquidity.cs) and independent checks were frozen together in [`871b19f1`](https://github.com/ericksoa/political-economy/commit/871b19f186df070444f309afe1177cab7f941c13). From the repository root, these commands use only Python 3 and the saved fictional records.

```sh
python3 -B research/verify_liquidity.py --test
python3 -B research/liquidity_probes.py --test
python3 -B research/liquidity_results.py --detail
```

- [Market replay](../../research/verify_liquidity.py) uses the [choices](../../research/liquidity-choices.csv) to reconstruct [ballots](../../research/liquidity-votes.csv), [hiring](../../research/liquidity-talks.csv), [jobs](../../research/liquidity-workers.csv), [store accounts](../../research/liquidity-firms.csv), [opening orders](../../research/liquidity-openings.csv), [warehouse flows](../../research/liquidity-flows.csv) and [inventory lots](../../research/liquidity-lots.csv). The market contains 376 credits including restricted cash. Rations begin at 32, increase with production and decrease with meals.
- In the [invoice ledger](../../research/liquidity-invoices.csv), `day1_cash` and `day2_cash` precede automatic collection. Face value equals early payment plus day-one collection plus late collection plus loss. The [results check](../../research/liquidity_results.py) reconciles both counterparties after each close, verifies release of the restricted cash and excludes invoice collections from food revenue.
- The [bid checker](../../research/liquidity_probes.py) reconstructs the inputs from prior closes. The results script pairs offers by run, carried cash, stock, prior sales and revenue, available cash, bill, goal, ask and menu. All 32 comparable North bids in term 2 matched the decoded isolated answers. A and Labels repeated the same inputs, leaving 24 distinct prompts. The test excludes the duplicate A and C's second menu rotation, which the diagnostic did not score. The shared opening reproduced the previous Refill Prose records. The first four ballots and warehouse quote were identical within each setting before North's bid.

## Execution record

- Windows 11, RTX 5090, local cloud-disabled Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4, digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 168 checked C# and command files matched. The Windows build passed 4,720 checks and the neighborhood rehearsal. Installed DLL SHA-256 `A41436B311E898A2B954BE8331EF349350AE84923FB4AB876C7338C438ACD793`. Standalone exporter SHA-256 `CD0DF3D06641E3B9A843FC5DE8FF3F920212CA6B565020E0C11C342A05AC4A16`.
- Six market series plus the 720 isolated bids took 385.712 seconds after model load. Markets used 12,874 fresh calls, 4,214 shared replies and 4,599,621 input tokens. The probes used another 290,664 input tokens. Both sets had median and p95 service times of 28 and 32 ms, with zero generated tokens, invalid answers or expirations.
- Repeat A matched all eleven market records after excluding run identifiers and timing. Independent checks covered 1,632 market days including 96 practice days, 6,144 evaluated household days, 384 shop openings and 192 invoice records. They rejected 351 deliberately corrupted market cases and 41 damaged bid sets.
- The fresh [paused lab run](../../mod/CivicObserver/README.md#liquidity-and-storage-invoices) used 2,151 calls, 707 shared replies and 768,080 input tokens. It reported zero generated tokens, missing usage counts or invalid answers. Median and p95 service times were 51 and 53 ms over the last 512 calls, excluding the queue. Browsing all eight paths in four terms left the call count unchanged. The city stayed paused at frame 28,506,950. The pinned native household had 2,684 before and after. These payments occurred in the mod's separate fictional ledger.
- All 32 term and path views matched the standalone run in the panel checks. We exited without saving, restored five-minute autosaves with two slots, verified all six original save files and confirmed the game and model service had stopped. Private recordings and game saves remain outside this repository.
