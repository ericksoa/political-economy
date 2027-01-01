# Would a supplier pay to learn?

**Price of curiosity pilot v1 · 1 January 2027 UTC.** In the [adaptive memory pilot](2027-01-01-adaptive-results.md) the model chose contracts while a formula decided when to buy evidence. A selective check saved money against scheduled checks but failed to cover its own cost against buying nothing. This time the model has the opportunity to purchase information before each eligible contract. Freeze this protocol, code, schedule and analysis before any model scoring. Synthetic replies were used to test the pipeline, including a corrected column order for isolated questions.

## Primary question

When a check costs one credit and each relationship has a four-credit allowance, does letting the supplier decide whether to purchase increase expected net supplier receipts relative to having no access to checks? Use every day in the wide band (30% and 90% payment rates), 48 relationships per policy, 960 contracts per policy. Add the expected receipt of each actual contract at the true rate and subtract actual verification fees. A zero or negative difference counts against an advantage. Do not condition on buying or on success.

Report total and per-relationship differences, eight paired block contributions and the range after dropping each block once. These are matched fictional scenarios. The eight paths of evidence from different shop pairs carry more information about replication than treating each call as independent. Compare the same model with calendar and selective rules secondarily. Repeat at 55% and 65%, and keep the wide price and budget experiments separate. Count realized income, customer meals, courier income, receiving-shop profit and registry fees. Keep computational cost separate from these accounts.

## What the model can buy

Use the [prior contract](2027-01-01-trust.md#one-meal-two-offers) on the eight-minute route. The supplier starts with 15 credits and one spare meal. The receiving shop has 18 and its customer eight. Take a guaranteed three credits or earn five on confirmation and zero on failure. The break-even probability is 60%. A delivered meal transfers eight from the customer to the shop and three from the shop to the courier, plus the supplier payment. No confirmation means no trip or meal on the risky route. Daily accounts and stock reset. The five-observation history and unused allowance carry across days within a relationship. The allowance limits spending from supplier cash and is never counted as a grant.

1. Begin with the latest five of twelve independent reference orders. No receipt is offered on day one. Before each later eligible contract the model sees the shop names, latest five observations, order terms, day, horizon, check price and remaining allowance. Its goal is expected total receipts after fees through day twenty.
2. Ask **skip or buy** without revealing the receipt. Skip the call if the fee exceeds funds remaining. A purchase commits the fee, reduces the allowance, appends yesterday’s independent reference result and drops the oldest observation. The registry collects the fee at settlement even if today's order fails.
3. Separately ask **guaranteed or risky**. All policies use the same contract wording with the latest five observations. Price and purchase decision are absent from that question because the fee is committed. A risky contract appends its observed outcome after the answer. A guaranteed contract adds nothing. Private and independent draws are separate. Never infer a private payment from a skipped attempt.
4. Each decision stands on its current input. No actor sees its hidden reliability, scenario, switch date or potential outcome. No free-text rationale, retained conversation or model training. This is an offline supplier study outside the game.

## Matched paths and prices

Eight new shop pairs each face two reliability bands. At each starting rate create three futures, sharing presentation, identities, initial receipts and potential draws. The rate either stays stable, switches for good or switches for four days then returns. Assign one hidden switch date per block by shuffling days 5 through 12. Follow each path for twenty days. Include stable twins and temporary returns when measuring the full effect of the policy.

| Arm | Information access | Price | Allowance |
| --- | --- | ---: | ---: |
| own | No checks | — | — |
| scheduled | Days 3, 8, 13 and 18 | 1 | 4 |
| selective | Prior risky failure or two guarantees, at least four days between checks | 1 | 4 |
| agent | Model can buy every affordable day from day two | 1 | 4 |
| p1b2 | Same opportunity, wide only | 1 | 2 |
| p2b2 | Same opportunity, wide only | 2 | 2 |
| p2b4 | Same opportunity, wide only | 2 | 4 |

The [two fixed policies](2027-01-01-adaptive.md#which-receipts-get-shown) retain their earlier schedules. All contract decisions use live inference including controls. For uniform bookkeeping the own arm has a disabled one-credit offer and no spending. The dynamic price and allowance comparison measures whole paths, including changes in availability caused by prior purchases. Compare paid decisions with affordable opportunities and report exhausted days separately. Measure how many buyers never receive the risky offer during a permanent improvement or after a temporary deterioration ends. Report delay from that phase’s first day to the first such offer, retaining censored relationships. Count forgone profitable offers and risky offers below break-even.

## Isolated questions

After the live paths, separately score all 32 five-result histories for each shop pair. These questions create no payments and influence no later live choice.

- **2,048 purchase questions.** Cross day 2 or 20 with price 1 or 2 and remaining allowance 2 or 4. All offers fit. Change one input at a time on the same history, names, labels and menu. Count both directions of each switch across 1,024 matched comparisons. A high-price purchase on the final day cannot repay its cost in expectation. At the simulated rates the most any change of contract can add is 1.50 credits and there is no later opportunity. The model is not told the assigned rates. Check final-day purchases in actual paths separately, including how many agents were still eligible.
- **256 contract questions.** Recover the contract choice for each pair and history. Check agreement with every actual contract on that input. If there is drift, withhold claims that rely on substituting an isolated choice. Compare the five prior observations with two possible updates, dropping the oldest and appending a payment or a failure. Classify as conditional when the two updates produce different contracts, unchanged when neither differs from skipping, and a shift when both move to the same new contract.
- **Immediate value.** For each paid model choice, compare the contract it selected with the matched contract without the new observation. Calculate the difference in expected supplier payment at today’s rate minus the fee. Show changes that help, hurt or leave today’s contract unchanged. An earlier check can influence later evidence. This diagnostic cannot replace the full twenty-day comparison.

## Run and verify

Use the [pinned local setup](2027-01-01-trust.md#reproduction-and-limits) with the game closed, one RTX 5090, cloud disabled, one warm-up and serial Nemotron 3.5 Decision 8B calls. Check model digest and placement at both ends. The [generator](../../research/curiosity_design.py) uses seeds 20270201 and 20270202 for private and reference draws, 20270203 for within-day shuffle, 20270204 for dates and 20270205 for the isolated questions. Payment occurs if the draw from one through 100 is at or below the assigned percentage.

The [client](../../mod/CivicObserver/Tests/Transfer.cs) uses separate purchase and contract slots per order. The purchase slot contains no reference or private result. Only actual calls receive an index. There are 10,560 contracts across 528 paths, up to 4,560 purchase calls, 2,304 isolated calls and 3,072 reference trades. The last group is settled separately and excluded from all foreground totals. Do not retry failed calls. A missed purchase decision keeps the evidence sealed and still allows a contract decision. A failed contract creates no trade or observation, and any committed fee stands. Withhold primary conclusions for an incomplete panel, mismatched ledger or model change. Report status, usage and timing by stage.

```sh
python3 -B research/curiosity_design.py --test --prepare curiosity.tsv
python3 -B research/curiosity_results.py --test
```

The 23,424-slot LF-terminated ASCII schedule has SHA-256 `576981e56d45ab7f9079b0db487f85d8e1d0103170ae7dd2f2198a2739d50237`. The [build command](../../mod/CivicObserver/Tests/Transfer.cmd) takes a schedule and `--check`, or a fresh output path with the model running. In a checkout without exports, import with `python3 -B research/curiosity_design.py --ingest curiosity-replies.csv`. Use the [independent verifier](../../research/verify_curiosity.py) through the generator and replay the [analysis](../../research/curiosity_results.py) offline with `python3 -B research/curiosity_results.py`.
