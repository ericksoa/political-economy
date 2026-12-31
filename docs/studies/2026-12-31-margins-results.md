# The press earned 34.5 credits. Why did cash rise by only five?

**31 December 2026 UTC · Production and profit pilot v1.** We ended free shipments after one opening term. The AI warehouse manager bought a press in every run that allowed it. In the main setting the warehouse earned 34.5 credits on local sales after production costs and operating fees. It paid 16 for the machine. Nine unsold units still held 13.5 in production costs. That left **five credits of additional cash**. In two other settings cash from local production fell despite positive operating results.

[Study design](2026-12-31-margins.md) · [Warehouse accounts](../../research/margins-flows.csv) · [Inventory batches](../../research/margins-lots.csv) · [Reproduce the study](#reproduce-and-inspect-the-run) · [In-game instructions](../../mod/CivicObserver/README.md#production-and-profit)

## The manager cut shifts without improving the operating result

Our [previous warehouse experiment](2026-12-31-warehouse-results.md) supplied free food each term and posted every affordable shift. Here, Auto keeps the posting rule while Plan gives the decision to a local model. Both end free shipments after the opening eight days. All later production must have a paid worker and purchased inputs.

**The primary prediction failed.** In every setting Plan and Auto each lost 24 credits on operations over the next 24 days. One manual shift makes eight units that cost 24 to produce and sell for at most 24. Each term with production adds a fee of eight. Both paths ran all three terms, so the same operating loss follows from the rules. How much food was made, who earned wages and how much cash remained were different.

| Setting | Auto meals | Plan meals | Plan − Auto meals | Plan − Auto operating result | Press meals | Press operating result | Press cash change excluding grants |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 34 | 26 | −8 | 0 | 35 | 34.5 | +5 |
| B | 46 | 27 | −19 | 0 | 37 | 34.5 | +5 |
| C | 37 | 26 | −11 | 0 | 33 | 25.5 | −13 |
| Queue | 40 | 25 | −15 | 0 | 35 | 31.5 | −1 |
| Labels | 38 | 26 | −12 | 0 | 36 | 34.5 | +5 |
| Repeat A | 34 | 26 | −8 | 0 | 35 | 34.5 | +5 |

B and C rotate menus. Queue moves household priority by two. Labels exchanges shopping action names. The manager chose one shift on all 60 occasions with a choice, including every high-price opportunity. All 100 offers were accepted. This consistency leaves little evidence of adaptation to costs. Repeat A matched all choices and accounts after excluding run number and elapsed time. The shared opening matched the earlier warehouse study across the six runs.

## One opening, six paths

The first eight days in A produced 30 household meals and 84 credits of wholesale receipts from selling all 28 donated warehouse rations. All paths below start from that same point. The operating result counts paid local production only. A wholesale sale means a shop took delivery. A meal means a home bought and consumed a ration.

| A, terms 2–4 | Auto | Plan | Dear | Press | Force | Shock |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Shifts filled | 6 | 3 | 1 | 3 | 3 | 1 |
| Warehouse pay | 96 | 48 | 16 | 48 | 48 | 16 |
| Input bill | 48 | 24 | 32 | 24 | 24 | 32 |
| Operating fees | 24 | 24 | 8 | 24 | 24 | 8 |
| Units made | 48 | 24 | 8 | 48 | 48 | 8 |
| Units sold to shops | 35 | 24 | 8 | 39 | 39 | 8 |
| Local sales revenue | 105 | 72 | 24 | 117 | 117 | 24 |
| Cost of units sold | 105 | 72 | 48 | 58.5 | 58.5 | 48 |
| Operating result | −24 | −24 | −32 | +34.5 | +34.5 | −32 |
| Equipment outlay | 0 | 0 | 0 | 16 | 16 | 0 |
| Ending warehouse inventory at cost | 39 | 0 | 0 | 13.5 | 13.5 | 0 |
| Warehouse cash change | −63 | −24 | −32 | +5 | +5 | −32 |
| Warehouse cash at close | 21 | 60 | 52 | 89 | 89 | 52 |
| Supplier cash at close | 72 | 48 | 40 | 64 | 64 | 40 |
| Meals | 34 | 26 | 10 | 35 | 35 | 10 |
| Household spending | 246 | 172 | 68 | 220 | 220 | 68 |
| Bank losses | 0 | 0 | 0 | 7 | 7 | 0 |
| Debt still due | 9 | 0 | 0 | 9 | 9 | 0 |

### Why the press changed both sales and stock

Press offered the investment. Force required it if affordable in term 2. All six optional decisions bought the press then, so both paths matched on wages, production, deliveries, payments and ballots. There is no observation of a reluctant investor. The productivity increase is a rule we imposed.

In A the press delivered 16, 11 and 12 units to shops in the three terms. Five of the last 12 came from the previous term. FIFO accounting kept their original cost of 1.5 per unit. Selling 39 units produced 117 in revenue. Subtract 58.5 for their production and 24 for three fees to get 34.5. Subtracting the full purchase price leaves 18.5 before the working capital tied up in inventory.

Across the five distinct settings, the press generated positive local operating results every time. Only three produced a positive cash change after equipment, inventory and removal of donated receipts. In C, two donated units remained after the first term. Their six credits of sales reduced the observed cash decline to seven. Removing them gives the 13-credit decline shown in the first table.

### A bad input contract can close the warehouse

Dear gives the manager a choice at the stress price. Shock posts every affordable shift at that price. In both paths and all six runs, the warehouse closed at the end of term 2. That is twelve first closures including the repeat. Keeping a failed firm in the records for later terms does not produce additional failures.

The price of eight inputs rose from eight to 32. In A the warehouse spent 32 on inputs, 16 on wages and eight on the fee. Selling all eight units brought in 24. Starting with 84, it finished with 52, no inventory and a minimum restart cost of 56. This failure follows from the price schedule once a shift runs and all stock sells. The decision worth investigating is why the model always posted that shift when it could have waited.

In the last two terms of both stress paths the retail shops still paid wages from their tills. They had no more food to sell. There were no meals. The simulation has no alternative supplier for retailers and no rescue program. Zero warehouse operating loss after closure reflects inactivity.

## The same home across different policies

| A, terms 2–4 | Home 1 | Home 2 | Home 3 | Home 4 |
| --- | ---: | ---: | ---: | ---: |
| Auto wages | 48 | 72 | 64 | 48 |
| Auto meals | 6 | 10 | 11 | 7 |
| Plan and Press wages, each path | 0 | 72 | 80 | 48 |
| Plan meals | 0 | 8 | 10 | 8 |
| Press meals | 2 | 11 | 14 | 8 |

In A, Home 4 took all three shifts under Plan and Press. The warehouse hired nobody else. Under Plan, Home 1 had no wage and made no purchases over 24 days. Under Press, it borrowed eight to buy a meal at North on day eight of term 2. The bank collected two at the next opening and wrote off seven, blocking another loan that term. The home borrowed again to buy a meal at South on the first day of term 4. It finished with no cash and nine due. The model records purchases and missed meals. It has no health or mortality response.

Press and Force each recorded one household default per run. Auto recorded none, though unpaid claims remained at the horizon. The no-tax platform won all 114 elections counting each common first term once per run. We observed no political response through a change in government. The votes, hiring and downstream shopping choices are model outputs under these experimental rules.

## Reproduce and inspect the run

The [protocol](2026-12-31-margins.md) and [model prompts and rules](https://github.com/ericksoa/political-economy/tree/1a3866bdd69c8d1c6df8f700586bf503876b0fef/mod/CivicObserver) were frozen before scoring. From the repository root, replay with Python 3. No game or model is needed for this step.

```sh
python3 -B research/verify_margins.py --test
python3 -B research/margins_results.py
python3 -B research/margins_results.py --detail
```

The [independent reconstruction](../../research/verify_margins.py) rebuilds eligible choices, hiring, payments, batch costs, deliveries, shelf inventories, sales and failure status. The [results script](../../research/margins_results.py) checks the historical opening, Repeat A, household spending, claims and the bridge from operating result to cash. See the [panel and exporter instructions](../../mod/CivicObserver/README.md#production-and-profit) for fresh runs.

| File | Reading the records |
| --- | --- |
| [Choices](../../research/margins-choices.csv) | Join on run, term and path. Term 0 contains practice. Count each call number once per run. `upgrade` and `plan` are warehouse questions, `dock` is an individual offer, `staff` is retail staffing. |
| [Warehouse flows](../../research/margins-flows.csv) | `price` buys eight inputs, `capacity` is funded shifts and `hires` counts acceptances. The input bill equals price times hires. Supplier cash is cumulative. `cogs2`, `stock2` and `margin2` use half credits. Divide by two. `failed` is the state at close. |
| [FIFO batches](../../research/margins-lots.csv) | The term a batch was made and the worker's home identify it within its run and path. Home −1 is the initial grant. Units are available this term, including carryover. Sold means shipped to shops this term. Left means still at the warehouse. Do not count carried units as new production. `unit_cost2` is in half credits. |
| [Workers](../../research/margins-workers.csv) and [negotiations](../../research/margins-talks.csv) | Home indices start at zero. The worker's employer can be a shop, the dock or none. A lost retail renewal can precede a dock job. Negotiations cover shop offers. |
| [Retail firms](../../research/margins-firms.csv) and [daily accounts](../../research/margins-days.csv) | These are separate from the warehouse. For each home, read first choice, retry, seller, spending, meals, cash, aid, loan selection, draw and debt. Include supplier cash from the corresponding term in the daily 376-credit check. |
| [Ballots](../../research/margins-votes.csv) | Votes precede the new manager and worker decisions. The first term shares replies across all paths. Later calls are separate. |

## Execution record

- The six series ran on Windows 11 with an RTX 5090 and local, cloud-disabled Ollama 0.40.26. The GPU held Nemotron 3.5 Decision 8B NVFP4, digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 144 checked C# and command files matched. Windows passed 4,420 checks and the neighborhood rehearsal. Installed DLL SHA-256 `F8C380E98416330806C95291921956A0A8DF1CC093BCFB06364B3C0A73A4A8A8`. Exporter SHA-256 `19DC0E55DD00AFAB644D673F3BF0785730C041263B89C3020E69182738B51E79`.
- Standalone scoring took 262.200 seconds after loading. There were 9,431 fresh calls, 3,060 reuses, 3,374,341 reported input tokens, zero output tokens and no failed decisions. The largest input was 432 tokens. Median and p95 times were 27 and 32 ms.
- The reconstruction verified 1,248 days including 96 practice days, 4,608 evaluated household-day receipts, 576 recorded ballots, 144 warehouse records and 164 inventory lot rows. It rejected 309 deliberately altered records. The [scripted Windows checks](../../mod/CivicObserver/MarginsChecks.cs) also covered refusal, mixed inventory costs, invalid investment replies, idle firms and permanent failure.
- The fresh in-game A comparison recorded 1,586 completed calls, 510 reused replies, zero invalid answers, 568,130 input tokens and no generated tokens. Median and p95 call times were 48 and 53 ms over the latest 512 replies, excluding queue time. All 24 path and term panels agreed with the standalone operating results, inventory, wages and household outcomes shown. Browsing the completed results left the request count unchanged. The panel does not export an independent log of every model score.
- The game stayed paused at frame 28,506,938 and the pinned household still held 2,684 in native cash after the panel closed. These payments and business failures affect only Civic Observer’s separate fictional market. We exited without saving, restored five-minute autosaves with two slots and confirmed all six original files matched their backups. The game and model service stopped. The save and recordings remain private.

## Limits

The simulation fixes the wage, selling price, fee, batch size and equipment yield. With a press the worker sees a job processing sixteen units for the same pay as eight. This also changes the information shown. The option to defer investment mentions manual production even though posting zero is permitted. The model supplies choices without explanations. Nothing here establishes why it chose an action.

The supplier keeps all payments. There is no financing for the warehouse and no market for salvage. A closed warehouse may leave the shops with stock, and a solvent warehouse may have no active workers. Stock at historical cost can overstate what the firm could recover. Results cover four original homes and a short horizon under one decision model. These related settings do not support a population confidence interval, a forecast of long-run growth or claims about native Cities II employment.
