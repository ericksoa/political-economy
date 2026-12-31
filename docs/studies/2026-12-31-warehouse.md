# Can warehouse receipts put people back to work?

**31 December 2026 UTC · Warehouse pilot v1.** Freeze this design, the prompts and the accounting code before scoring. The [jobs study](2026-12-31-jobs-results.md) left 183 of the economy's 376 credits at a warehouse that never spent them. It also added outside food without a production bill. This follow-up gives that firm a supplier, a hiring rule, a reserve requirement and alternative dividend obligations. All amounts and responses are experimental. The city stays paused.

## Primary question

Does replacing part of the outside supply with locally paid processing increase meals purchased by the four original homes? Measure **Work minus Retain in cumulative meals in terms 2–4**, a maximum of 96 meals per path. A positive value in A supports the prediction. Zero or a negative value counts against it. Require positive differences in all five distinct settings to call the direction consistent. Retain every original home whether employed or unemployed. Report which homes change jobs and who gains or loses meals.

Measure the effects of reducing outside supply separately with Limited. Compare Work with Limited to see what hiring and output together add at the lower outside supply. For a separate question about distribution, compare Shared with Owner. Both apply the same payout formula. Compare meals by original home and in total, spending, payouts, job counts, losses and debt still due. Compare each to Work to examine the effect of paying out versus retaining surplus. Ownership here means a right to a distribution. There is no shareholder vote or change of management.

## Common opening and branches

Use the [jobs rules](2026-12-31-jobs.md) for four eight-day terms, with the same two practice markets, initial cash of 376, four rations on shop shelves, 28 at the warehouse and no initial supplier balance. Practice is outside the evaluated accounts. The first term is identical in all paths including the model calls. Only manual shops operate. After term 1 both managers can choose staffing, compete for workers and negotiate wages on every path. Keep the binding election, the term 2 delivery bottleneck, prices, priorities, lending, recovery and aid rules unchanged. Further decisions are fresh within each path.

| Path | Free outside food each later term | Dock jobs | Surplus |
| --- | ---: | --- | --- |
| Retain | 32 | None | Retained, replicating Hiring |
| Limited | 16 | None | Retained |
| Work | 16 | Up to two | Retained |
| Owner | 16 | Up to two | Pay Home 4 |
| Shared | 16 | Up to two | Pay all four equally |

1. Carry the previous balances, stock, debt and supplier receipts into the same path. Add the listed outside rations. Voting comes before any new wages or distributions. A returning voter can see any prior dividend along with their own previous employment and consumption.
2. Settle both shops' hiring first. After term 1 a participating warehouse reserves eight credits and posts up to two shifts it can fully fund at 24 each. Visit jobless households once in the retail hiring order, with no priority for a former dock worker. Ask each via Decision 8B to accept 16 or decline until all shifts are filled or no eligible worker remains. One job per home. No wage, purchase or production from a refusal. A lost shop renewal stays visible even if that home now works on the dock.
3. Per filled shift, buy eight inputs at one credit each from a separately accounted supplier. Process one ration per input immediately and pay 16 in wages. The input supplier retains its receipts. Production adds stock at the warehouse and still requires normal wholesale sales and transport. No outside replacement for missing shifts. These contracts and the conversion rate are institutional assumptions. The model handles acceptance, shop employment, shopping, borrowing and voting.
4. Distribute only after funding inputs and wages. The available amount is the smaller of last term's wholesale receipts and opening warehouse cash less eight, minus this term's input and wage bills, floored at zero. Pay half rounded down to a multiple of four on the two payout paths. For example, 84 in both opening cash and prior receipts, less eight reserved and 48 spent, leaves 28 available. Pay 12 to Home 4 or three each. Current sales cannot finance the current opening. This is a cash rule, not audited accounting profit.
5. Recover prior loans from available money including wages and dividends. Apply cash-limited taxes. Trade, consume and carry open claims as in Jobs. At every daily close require all 376 credits across wallets, tills, warehouse, supplier, bank and treasury. Reconcile remaining food plus cumulative meals to the initial 32 plus later outside food and actual output. Never count an input and its finished ration twice.

## Evidence and limits

Run A, B, C, Queue, Labels and Repeat A in that order with the pinned local Decision 8B. B and C rotate menus, Queue shifts household priority by two and Labels exchanges shopping names. Check the repeated A and the historical Hiring control, identifying any drift. These are related settings and one repeat. Do not treat interacting homes or branches as independent observations. The warehouse may change both incomes and supply. Even when total units match, production changes payment flows. Report posted opportunities separately from accepted contracts. Show the supplier balance, changes in circulating cash, defaults and votes alongside meals. No claimed long-run growth, human calibration, change to native employment or independent causal estimate.

Run [the standalone exporter](../../mod/CivicObserver/Tests/Warehouse.cmd), then [independent reconstruction](../../research/verify_warehouse.py) and corruption tests. Stop on invalid or late selections or a failed audit. Preserve and date any amendment before rerunning a failed series. Run A once within the paused disposable lab and inspect the term and household panels. Compare timing and call counts before and after browsing. Exit without saving, restore settings and verify the originals and launcher shutdown. Only code and fictional results are public.
