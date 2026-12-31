# What happened when the warehouse hired workers?

**31 December 2026 UTC · Warehouse pilot v1.** In the main comparison four households bought **34 meals instead of 30** over 24 days. Both economies added exactly 96 rations. When the warehouse paid for local work, Homes 1 and 4 each bought four more meals. Homes 2 and 3 lost one and three respectively.

[Study design](2026-12-31-warehouse.md) · [Warehouse cash and output](../../research/warehouse-flows.csv) · [Replay the records](#reproduce-the-comparison) · [Use the in-game panel](../../mod/CivicObserver/README.md#warehouse-work-and-dividends)

## Does returning money to households change trade?

All five paths began with the same four paid retail jobs. In A the shops paid 152 credits in the first eight days. The households bought 30 meals. Shops bought 28 rations from the warehouse for 84 credits. In the [previous study](2026-12-31-jobs-results.md), that money stayed at the warehouse. Here it can finance jobs, supplier orders and dividends at the next opening.

The table counts meals in terms 2–4. The four homes together could buy up to 96 meals in those 24 days. The primary comparison was Work minus Retain.

| Setting | Retain | Limited | Work | Work − Retain | Owner | Shared | Shared − Owner |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 30 | 30 | 34 | +4 | 42 | 46 | +4 |
| B | 32 | 32 | 46 | +14 | 46 | 43 | −3 |
| C | 28 | 28 | 38 | +10 | 42 | 40 | −2 |
| Queue | 28 | 28 | 36 | +8 | 41 | 40 | −1 |
| Labels | 30 | 30 | 39 | +9 | 41 | 42 | +1 |
| Repeat A | 30 | 30 | 34 | +4 | 42 | 46 | +4 |

**Work served more meals than Retain in every distinct setting.** The difference ranged from four to fourteen. The exact size depended on the menu and queue. The A repeat reproduced all 1,907 recorded choices and the resulting accounts, excluding elapsed times and the run number. Retain reproduced the previous Hiring path across all settings after allowing for different call numbers and timings.

**The supply control mattered.** Retain added 32 free rations each term. Limited added 16 and paid nobody. Shop deliveries, choices and purchases matched between them in every setting. Limited ran out at the dock on the last day of term 2 in B and Labels. This never prevented a delivery the shops would otherwise have received. In Work, each pair of accepted dock shifts turned 16 purchased inputs into 16 additional rations. That restored the original total supply while changing who got paid.

## Who got the money?

| A, terms 2–4 unless marked | Retain | Limited | Work | Owner | Shared |
| --- | ---: | ---: | ---: | ---: | ---: |
| Free outside rations | 96 | 48 | 48 | 48 | 48 |
| Local output | 0 | 0 | 48 | 48 | 48 |
| Paid retail contracts | 6 | 6 | 5 | 6 | 6 |
| Dock shifts filled | 0 | 0 | 6 | 6 | 6 |
| Retail wages | 152 | 152 | 136 | 152 | 168 |
| Warehouse wages | 0 | 0 | 96 | 96 | 96 |
| Dividends to Homes 1–4 | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 12 | 3 / 3 / 3 / 3 |
| Wholesale receipts | 99 | 99 | 105 | 132 | 138 |
| Household spending | 182 | 182 | 246 | 280 | 296 |
| Meals in each term | 15 / 6 / 9 | 15 / 6 / 9 | 15 / 11 / 8 | 17 / 12 / 13 | 19 / 13 / 14 |
| Meals by home, 1–4 | 2 / 11 / 14 / 3 | 2 / 11 / 14 / 3 | 6 / 10 / 11 / 7 | 6 / 11 / 14 / 11 | 8 / 14 / 14 / 10 |
| Defaults / bank loss | 2 / 10 | 2 / 10 | 0 / 0 | 0 / 0 | 0 / 0 |
| Debt still due at close | 18 | 18 | 9 | 18 | 27 |
| Unsold rations at close | 68 | 20 | 64 | 56 | 52 |
| Warehouse cash at close | 183 | 183 | 45 | 60 | 66 |
| Supplier cash at close | 0 | 0 | 48 | 48 | 48 |

In Work the warehouse began term 2 with 84 credits, received another 105 from the shops over three terms, paid 96 in wages and spent 48 on inputs. That left **45 at the warehouse and 48 with the supplier**. Counting both, upstream cash fell by 90 relative to Retain. Of that difference, 74 ended up in the two shops, 14 in the bank and just two in household wallets. A home can spend more during a term without ending it much richer.

### Two workers found new jobs. A third missed a shift.

In A, Homes 1 and 4 lost their retail renewals in term 2. Both took dock shifts in all three later terms, earning 48 each. Home 1 bought two meals in every later term. Under Retain it bought one, then none, then one on credit.

Home 3 kept its job at South for two more terms under Work. In term 4 the manager could afford two positions but chose zero. Home 4 reached the dock queue first and Home 1 second. Both accepted, leaving Home 3 without an offer. Home 3 began with three credits. After waiting four days, it borrowed eight to buy a meal on day five. It closed with three in cash and nine due. See A's [staffing and dock choices](../../research/warehouse-choices.csv), calls 1249, 1252 and 1253, and the [daily ledger](../../research/warehouse-days.csv), path `work`, term 4, column `h2`.

### Did equal dividends work better?

The answer changed across settings. In A, Shared paid three to each household and Owner paid all twelve to Home 4. Shared served four more meals. It also paid 16 more in retail wages and closed with nine more credits of debt. With rotated menus or a different queue, Owner served more meals. In Queue the same distribution formula ultimately paid 16 under Owner and 12 under Shared. The experiment does not isolate an effect per credit of dividend.

All 108 funded dock shifts across the six series were offered and accepted. No household defaulted along a path with warehouse work. The no-tax platform won every election, so there was no food aid. Counting the common opening once per series gives 96 elections and 384 fresh ballots, of which 382 chose no tax and two chose targeting. Rejection of a shift and the accounting consequences of refusal were checked in scripted cases only.

## Reproduce the comparison

The [frozen protocol](2026-12-31-warehouse.md) and [implementation](https://github.com/ericksoa/political-economy/tree/09bcf5431ff5ee7477deef1e72c29868ae985f6a/mod/CivicObserver) precede the model runs. From the repository root, use Python 3 without the game or a model.

```sh
python3 -B research/verify_warehouse.py --test
python3 -B research/warehouse_results.py
```

The [independent reconstruction](../../research/verify_warehouse.py) starts with [choices](../../research/warehouse-choices.csv) and the study rules. It calculates who was eligible for a shift, how much food they produced, what the warehouse could distribute and what each household could pay. The [summary](../../research/warehouse_results.py) also reconciles household cash and retail revenue, compares the historical control and reports repeat agreement. Use `python3 -B research/warehouse_results.py --detail` for full balances and the breakdown by home. For a fresh local run, see [the mod instructions](../../mod/CivicObserver/README.md#warehouse-work-and-dividends).

- Join by run, term and path. The run numbers follow A, B, C, Queue, Labels, Repeat A. B and C rotate menus. Queue moves household priority two places. Labels switches shopping action names. Term 0 contains practice and term 1 shares all answers across the five paths. Count each call number once per run. Only choices at stage `dock` establish actual offers. The number of slots is a funding limit.
- In the [warehouse ledger](../../research/warehouse-flows.csv), opening and closing are cash, receipts are this term's wholesale sales, outside counts free rations at the dock and supplier is cumulative supplier cash. The separate input and output columns describe the same conversion. The supplier holds the eight credits per shift. Columns `d0` through `d3` credit the four original homes. A claim still outstanding after term 4 is not a default.
- [Workers](../../research/warehouse-workers.csv) include every home, with index zero representing Home 1. A lost retail renewal and a new dock contract can coexist. [Shops](../../research/warehouse-firms.csv) and [negotiations](../../research/warehouse-talks.csv) cover retail only. [Ballots](../../research/warehouse-votes.csv) precede the current term's payouts. The [daily receipts](../../research/warehouse-days.csv) use the [same ten household fields as Jobs](2026-12-31-jobs-results.md#how-to-reproduce-the-measurements). Add the supplier balance from the warehouse ledger when reconciling the 376 credits.

## Execution record

- Windows 11, RTX 5090, cloud-disabled Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4, digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 140 checked C# and command files matched between machines. The Windows build passed 4,367 checks and the neighborhood rehearsal. Installed DLL SHA-256 `4F52F438CC90D8E3CDCA947CE571C48DBB6003F4B302BDA9988C95A53FF95AA0`. Exporter SHA-256 `775F41E14370AB4D5BB48D4FDC1DAE8291821887AA447B135902313D0B24090A`.
- Six standalone series ran in 243.958 seconds after the model loaded. There were 8,859 fresh calls, 2,448 reuses, 3,129,827 input tokens, zero generated tokens and no failed answers. Largest input 432 tokens. Median and p95 call times were 27 and 32 ms.
- The independent replay verified 1,056 days including 96 practice days, 3,840 evaluated household-day receipts, 120 warehouse records and 480 recorded ballots. It rejected 259 deliberately damaged cases. Earlier income, election, market and accounting replays passed after introducing the supplier and production rules.
- A fresh [in-game run](../../mod/CivicObserver/README.md#warehouse-work-and-dividends) of A showed 1,499 calls, 408 reused replies, zero invalid answers, 530,128 input tokens and no generated tokens. Median and p95 times over the latest 512 replies were 48 and 53 ms excluding queue time. The 20 path and term views agreed with the standalone wage, dividend, meal, wallet and warehouse balances. This compares the displayed results. Individual hidden scores were not captured. The total call count stayed fixed while browsing after completion.
- The city stayed paused at frame 28,506,942 and the pinned resident's household still had 2,684 in game cash when the panel closed. The warehouse market holds fictional accounts separate from this resident. The session was discarded without saving. All six original files matched their backups after exit. Autosave was restored to five minutes with two slots. The game and local model service stopped. The save and recordings remain private.

## Interpretation limits

The model chooses whether to take a shift. The post, wage, input contract, production rate, reserve and distribution rule are imposed. Processing eight units for 24 credits covers its direct cost only if all eight sell at three each. The warehouse also receives free finished food. Its previous receipts can fund dividends even without profitable local production. The supplier spends nothing in this experiment. Cash can still accumulate upstream.

Dividend rights do not convey management control. A recipient can see their dividend while shopping and voting. Changes can reflect that information as well as money. The payout rule is fixed, but realized payouts can diverge after the branches develop different sales. These are linked trajectories for four homes with one decision model. They cannot establish sustained growth, human behavior or a policy effect for a real city.
