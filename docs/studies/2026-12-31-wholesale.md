# Can a warehouse and its shops agree on a price that keeps food moving?

**31 December 2026 UTC · Wholesale pilot v1.** Freeze the rules and source before scoring. The [production study](2026-12-31-margins-results.md) set the wholesale price at three. Manual production could cover its direct cost but never the operating fee at that price. Here the warehouse can quote a price, the shops can refuse, and some paths allow a counteroffer.

## Primary comparison

Does bargaining increase meals bought by the original four homes relative to a fixed wholesale rate? Measure **Talk minus Fixed in cumulative meals during terms 2–4** in A. Zero or a negative value counts against the prediction. Require positive differences in all five distinct settings to describe a consistent improvement. Keep all homes and all three later terms, including after failure. Report the result even if nobody counters or trades.

Separate the effect of adding the counteroffer option from the effect of allowing a quote and rejection. Compare Talk with Quote, then Quote with Fixed. Repeat these contrasts at high material cost. For each rule compare the expensive and ordinary input schedules. Secondary outcomes include actual counteroffers and responses, requested, delivered and paid units, wholesale and retail prices, store revenue, dock result, empty shelves, credit, meals and spending by home, wages, unemployment and supplier failure. A survival gain without deliveries can reflect unsold stock.

## One opening, six paths

Use the [same six settings and four eight-day terms](2026-12-31-margins.md). All paths start with four shop rations, 28 donated warehouse units and 376 credits in all. No further free shipments or cash arrive. Term 1 uses the same decisions at three credits and has no warehouse jobs. Retain both practice markets. Manual production only. No shareholder payouts. Every warehouse manager decides how many funded shifts to post from term 2. Workers decide whether to accept. No machinery option. Hold retail staffing, transport, elections, fiscal rules and credit mechanics constant.

| Input bill per batch | Fixed rate of 3 | Quote with acceptance or refusal | Quote plus one counter |
| --- | --- | --- | --- |
| 8 | Fixed | Quote | Talk |
| 32 | Cost | List | Deal |

1. Run the election first. At the start of each later term an operating warehouse in the four variable paths quotes **3, 5 or 7** per unit to both shops. The seller sees cash, warehouse stock, previous units shipped and receipts, wages, input cost, fee and the retail price menu. This is a common offer for eight days. A failed warehouse makes no new offer.
2. Ask North and South independently before either answer is revealed. Each shop knows its own cash, stock and prior sales. It may accept or reject. Talk and Deal also allow one counter at exactly one credit below the ask. For each counter the warehouse chooses to match or decline. Declining ends that negotiation. There is no fallback to the original rate and no minimum order.
3. Shops observe their own terms before staffing and pay negotiations. The warehouse sees both rates before planning production. Each eight-unit batch needs one paid worker at 16 and a paid material order. Charge eight once per active term. The six-credit shop cash reserve stays fixed at every rate. Agents see their current contract when choosing prices and orders. With no contract a retailer can sell existing stock, but gets no opening refill and cannot order new supplies.
4. Request up to two units of opening shelf stock using the shop's actual affordable rate. Then order for the next day as before. Record requested quantity before warehouse stock, staff receiving limits and shared shipping limits. A delivery alone transfers both food and cash at the receiving shop's rate. Record the recipient in the alternating dock order when attributing revenue to free and paid inventory. Shops can still go without food after accepting a rate.
5. Count only realized receipts from locally produced goods in operating results. Charge the original production cost of units sold in FIFO order and the current fee. Track proceeds from opening donations separately. Reconcile every home, both stores, warehouse, supplier, treasury and lender to 376 credits each day. Require all opening and locally produced food to equal cumulative consumption plus remaining stock.
6. A warehouse closes permanently once its inventory is empty and its cash is below the cost of a new shift including the fee. The minimum is 32 or 56. Preserve the old fixed-rate control even after failure. Its shops can request at three but cannot receive from an empty, failed warehouse. No new contract is possible in the four variable paths after failure.

At full sell-through of a single batch the break-even prices are four and seven. They follow from the design. Measure the share of units actually sold and whether a high quote results in a profitable contract, an unfilled order or an idle market.

## Interpretation and presentation tests

Report realized wholesale price as payments divided by units delivered, and realized retail price as gross shop receipts divided by meals. Compute volume-weighted prices over terms 2–4 and separately by term. Show posted retail prices over all shop-days, counts with no stock at close and no-sale periods. A price with zero traded units is undefined. Record buyer spending separately from aid. Do not infer an economy-wide inflation rate from a single food market. Changing prices, product availability and which households transact can change the observed average.

Keep A, B, C, Queue, Labels, Repeat A in that order. B and C rotate all menus, Queue shifts household priority by two, and Labels swaps retail shopping action names. Compare A with its fresh repeat and compare both three-credit controls with the earlier Plan and Dear records, excluding timings and call renumbering. The main paths are dependent sensitivity checks.

After all markets close run a separate diagnostic using the same buyer prompt and question keys. Use two shops, cash 48 or 120, zero or three units on hand, 12 prior sales for 72, the three quotes and both offer types. Score those 48 cases four times in blocks. First use the ordinary menu, then rotate it one place, then replace accept, counter and reject with take, revise and pass in original order, then repeat the original. Compare decoded actions against base in each block. Separately compare three versus seven on the 16 matched base pairs. Count missing or invalid answers as failures. These diagnostics cannot settle a transaction or train the model. Order and wording effects limit interpretation of economic sensitivity.

Use the [Windows exporter](../../mod/CivicObserver/Tests/Wholesale.cmd) with local Decision 8B. Stop on a missing, expired or invalid reply or failed accounting check. Preserve any failure and freeze a dated amendment before retrying. Independently reconstruct the records with [the verifier](../../research/verify_wholesale.py) and test corruptions. Check A in the paused disposable city, compare displayed outcomes and call counts before and after browsing, exit without saving and verify settings, saves and launcher shutdown. Keep recordings and saves private. These are simulated accounts.
