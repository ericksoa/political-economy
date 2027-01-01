# Is a second answer worth the cost?

**Paired choices · 1 January 2027 UTC.** On fresh meal contracts, asking the buyer twice with the shop names exchanged reduced forgone profit from **262 to 208 credits**. Replacing the names with Supplier and Receiver did better at **184 credits**, using one call. Both methods stopped the same two signs from changing who ate on profitable offers.

Then we gave the other parties a choice. With only the buyer’s prompt anonymized, the receiving shops earned ten more credits, but **families ate 24 fewer meals**. When the buyer countered instead of paying the asking price, the supplier sometimes walked away.

One local Nemotron 3.5 Decision 8B model played the actors in separate calls on an RTX 5090. The two studies used 7,594 requests in total. All accounts and travel times were fictional. Cities II was closed. These repeated situations measure a specific model and decision process. They cannot establish a result about real shoppers or an entire city.

## How two answers became a third choice

The receiver had 16 credits. A customer would pay six before closing. Willow offered a meal for three and the courier charged two. Direct purchase would arrive at minute eleven and earn one. A counteroffer at one would arrive at minute fourteen, two minutes after closing, and lose three. Passing left the till unchanged.

These [recorded calls](../../research/pairing-calls.csv) come from case 1 with buy listed first and the letters c, b and a assigned to buy, counter and pass. We chose this example after scoring. The scores below are shown in **action order**. They are uncalibrated model scores.

| Input | Buy | Counter | Pass | Highest |
| --- | ---: | ---: | ---: | --- |
| 2078 · Willow supplies Jasper | 0.401 | 0.431 | 0.168 | Counter |
| 2079 · Jasper supplies Willow | 0.386 | 0.082 | 0.533 | Pass |
| Average before rounding | **0.393** | 0.257 | 0.350 | Buy |

Neither original pick was buy. Buying was a strong second choice twice. The average selected it, so the receiving shop paid the supplier three and the courier two, sold the meal for six and closed at 17. **Two calls, one sale.** A separate named call, 2073, countered and lost three. The role-only call, 2077, bought and earned one.

Run `python3 -B research/pairing_receipt.py --case 1 --pair Willow --mapping cba` to see the full scores and both name assignments. Raising just the wage by two in case 3 made direct purchase unprofitable. In the same presentation the role-only buyer still bought and the paired buyer countered. Both lost money. An improvement on one deal did not guarantee a correct response to the next price change.

## First test · One shopkeeper, guaranteed terms

We compared three methods with the [same 24 fresh offers](2027-01-01-pairing.md#fresh-deals), four pairs of shop names, both directions and four menu formats. Each method faced 768 decisions per display. For this test the supplier always accepts a counteroffer and the courier always takes the job. We can therefore calculate what every available action would have earned.

**Forgone cash** is the difference between the best available profit and what the shop actually earned. Buying and passing both count as correct when they earn the same amount. For reporting meals, the arithmetic reference favors a purchase at a tie. Choosing to pass on all 128 ties delivers 448 meals at the same 896-credit profit.

### Primary result with arrival times shown

| Method | Sale reversals on profitable swaps | Best cash choices / 768 | Profit | Forgone cash | Meals | Paid late trips |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| One named call | 41 / 224 | 619 | 634 | 262 | 419 | 36 |
| One role-only call | 0 / 224 | 656 | 712 | 184 | 616 | 16 |
| Two calls averaged | 0 / 224 | 640 | 688 | 208 | 414 | 28 |
| Arithmetic reference | 0 / 224 | 768 | 896 | 0 | 576 | 0 |

Both alternatives passed the [frozen screen](2027-01-01-pairing.md#what-would-count-as-progress) of fewer profitable reversals and lower forgone cash. Roles advanced because they gave up the least cash on the primary display. All three methods had fresh requests, including the two independent executions of each exchanged pair in the opposite order.

The average saved 54 credits relative to the named call. It improved cash on 49 decisions and worsened it on 30. It served 13 more meals on profitable opportunities, 16 fewer at ties and two fewer at a loss. That adds up to **five fewer meals** despite the cash improvement.

Roles served 197 more meals than the named call. Of that difference, 71 came from profitable opportunities, 74 from cash ties and 52 from additional loss-making sales. The role-only buyer made 72 loss-making sales in total. It had the lowest overall forgone cash but did worse in the higher-price market. There it gave up 104 credits, compared with 81 for a single named call and 56 for the average.

### What did consistency mean?

Exchanging the same signs reverses the order of the two scores being averaged. When repeated inputs yield identical scores, that cannot change their mean. Role labels hide the signs entirely. We therefore also **replaced both signs with a different pair**, keeping the orientation, terms and menu fixed. On profitable opportunities, that changed sales in 141 of 672 comparisons with one named call, **114 of 672 after averaging**, and zero with role labels. Averaging removed one source of instability while leaving another.

The 224 comparisons use 14 profitable states × four name pairs × four menu formats. The 672 comparisons replace one pair with another across six combinations and both orientations. Neither denominator is a count of independent households. The transaction and its reverse share the same economic facts.

### How did the buyer react when a deal turned bad?

Each comparison below starts from a one-credit gain in one of two markets. The first three changes make passing best. The fourth keeps the original purchase profitable right at closing. The fifth lets the cheaper counteroffer arrive in time. To count as correct the buyer must choose the best action **both before and after**.

| Change | One named call | Roles | Two calls averaged |
| --- | ---: | ---: | ---: |
| Raise quote by two · buy → pass | 26/64 | 16/64 | 28/64 |
| Raise wage by two · buy → pass | 31/64 | 24/64 | 36/64 |
| Add two minutes · buy → pass | 42/64 | 56/64 | 48/64 |
| Add one minute · buy → buy | 9/64 | 32/64 | 8/64 |
| Save two minutes · buy → counter | 42/64 | 56/64 | 48/64 |

Roles responded less reliably to both cost increases. On the 192 one-credit opportunities overall, roles earned the maximum 160 times, averaging did so 110 times and a single named call did so 101 times. All methods chose the best counter on all 128 cases where it was optimal. This is a particularly favorable environment for bargaining because acceptance is guaranteed.

### What if the shop sees the cash consequences?

This was a separate sensitivity check. We added the three cash outcomes to the prompt. We did not use this result to change the method chosen for the follow-up.

| Method | Profitable reversals | Forgone cash | Meals | Loss-making sales |
| --- | ---: | ---: | ---: | ---: |
| Named | 2 / 224 | 42 | 580 | 40 |
| Roles | 0 / 224 | 128 | 704 | 128 |
| Average | 0 / 224 | 30 | 582 | 30 |

With the arithmetic supplied, the average had the smallest cash loss. A single named call with cash changes also outperformed all three methods on the arrival-only display. The role-only buyer never made the correct buy-to-pass switch when the wage or price rose in this version. **The choice of information changed the ranking.**

## Second test · Would the other parties agree?

We froze a [separate negotiation plan](2027-01-01-pairing-negotiation.md) after scoring the first study but before any new calls. Twelve fresh contracts used different names, quotes, budgets and deadlines. We changed only the buyer’s view of the names. The seller could keep the meal or refuse a counter. A courier could decline a job. A shop with several choices could no longer assume that the others would agree to its preferred deal.

| Across 288 matched negotiations per method | Named buyer | Role-only buyer |
| --- | ---: | ---: |
| Supplier offers | 241 | 241 |
| Direct purchases | 162 | 136 |
| Counters accepted / proposed | 4 / 36 | 6 / 48 |
| Jobs accepted / offered | 166 / 166 | 142 / 142 |
| Meals sold | 166 | 142 |
| Sales losing the receiver money | 57 | 43 |
| Receiving-shop profit | 18 | 28 |
| Supplier receipts | 854 | 711 |
| Courier pay | 512 | 420 |
| Sale reversals when names swap | 24 / 144 | 10 / 144 |

Both prespecified improvements carried over. Receiving shops earned ten more credits and sale reversals fell by fourteen. No paid trip arrived late. But **27 families lost a meal and three gained one**, for a net loss of 24. Here is how the shop's cash changed across the matched cases.

- Seventeen loss-making purchases became passes, saving 17 credits.
- Ten profitable purchases became rejected counteroffers, costing ten credits.
- Three passes became loss-making purchases, costing three credits.
- Two purchases became successful counters and earned an extra three credits apiece.

The changes sum to ten. The customer payments went from 1,384 to 1,159 credits. The difference of 225 matches the 143 fewer credits received by suppliers and 92 fewer earned by couriers, offset by the buyers’ ten-credit gain. These are simulated cash movements. Inferring welfare would also require valuing foregone meals, labor and other uses of money.

### Where the instability moved

In the named condition, the first differing choice behind the 24 sale reversals was the buyer’s response in 17 cases, the supplier’s opening decision in four and its reply to a counter in three. In the role-only condition, **all ten remaining reversals began with the supplier**. Four began with the decision to offer and six with a reply to a counter. Masking the buyer's inputs alone did not stabilize the whole negotiation.

In case 12 the supplier asked five, the courier charged four, and the customer could pay ten until minute sixteen.

| Call numbers | Decision sequence | Outcome |
| --- | --- | --- |
| 19–21 | Dove offers to Moss. Named buyer pays five. | Arrives at minute thirteen. The shop earns one. |
| 22–24 | Same offer. Role-only buyer counters at one. Dove refuses. | No job, no dinner and no profit. |
| 29–32 | The names are exchanged. The buyer sees the same role labels and counters again. Moss accepts. | Arrives exactly at minute sixteen. The shop earns five. |

These examples were chosen after scoring. The [calls](../../research/bargain-calls.csv) and [receipts](../../research/bargain-markets.csv) preserve all terminal paths. Run `python3 -B research/bargain_trace.py` to [recount the transitions](../../research/bargain_trace.py) and inspect all four variants. The seller’s reaction to an unmade offer is unknown. The follow-up therefore compares realized profit instead of assigning an unobserved maximum to a refused transaction.

## The cost of a second call

The comparison uses **summed sequential client time per decision**, including both parts of the pair. The model is Nemotron 3.5 Decision 8B NVFP4 served locally through portable Ollama 0.40.26 with cloud access disabled, context 2,048. The [prior runtime record](2027-01-01-identity-results.md#measured-work) identifies the model digest. Both sessions stopped after the trials.

| First test, arrival display | Calls | Input tokens | Service seconds | Median / p95 ms per decision | Would expire at 50 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Named | 768 | 251,072 | 19.682 | 26 / 27 | 0 |
| Roles | 768 | 247,904 | 19.945 | 26 / 27 | 1 |
| Average | 1,536 | 502,144 | 39.073 | 51 / 53 | 575 |

At a hypothetical 50 ms cutoff, replies taking 50 ms or more would be discarded. This leaves 98 of the paired method's 414 meals. All three methods fit 100 ms on these measured calls. At the cash display the paired median rose to 53 ms and all 768 pairs would expire at 50 ms. Neither cutoff was applied to the primary results. The real test allowed 20 seconds. The simulation waited for answers. These measurements exclude queueing, score reduction and bookkeeping. They cannot be extrapolated directly to concurrent city play.

The first call in each pair matched the separate named call on all 1,536 assigned choices and score vectors. Nothing was cached across decisions by the study. The same two scores can yield a stable answer for a poor reason. Both consistency and the ledger matter.

| Run | Scored calls | Input tokens | Generated tokens | Sum of service times | Batch elapsed | Launch and warm-up |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Guaranteed terms | 6,144 | 2,069,824 | 0 | 160.443 s | 164.643 s | 8.780 s |
| Negotiations | 1,450 | 421,205 | 0 | 35.711 s | 36.618 s | 6.500 s |

All 7,594 replies were valid. None were retried or expired. The scorer returns bounded choices and option scores. The negotiation batch used 731 calls for named buyers and 719 for role-only buyers because different paths reached the supplier and courier. The observed sequences reset between markets. We cannot infer a general effect on real families or a policy ranking.

| SHA-256 | Guaranteed terms | Negotiations |
| --- | --- | --- |
| Windows client | `8fb4d8bb8ac86165765991140dea3339e2441561e0a58c536d0c2a4fdab5fc10` | `76f93421d9decc4d43346103c22e0b2ca3334207de7aacb7d7813357485e2197` |
| Original replies | `176d460781e59af5d6bbde1416d54ddab931d3de6f0607b02d7f5c29a4840a58` | `c53d29d5f7eff6cb3e57f9506fd2b54fe19074d587b09d9f70dca697669715e7` |

## Replay one choice or the whole experiment

The [frozen revision](https://github.com/ericksoa/political-economy/commit/bd8c97ebe5eefd860f9fc8191711a8ac072f0f6c) precedes all scored calls. From the repository root use Python 3. The replay runs offline with no game or model installation.

```sh
python3 -B research/pairing_receipt.py --case 1 --pair Kestrel --prompts
python3 -B research/pairing_receipt.py --case 10 --pair Kestrel
python3 -B research/pairing_design.py --test
python3 -B research/pairing_design.py
python3 -B research/pairing_results.py --test
python3 -B research/pairing_results.py --check research/pairing-decisions.csv
```

- The [receipt reader](../../research/pairing_receipt.py) prints both orientations, every score in physical action order and one settlement per method. The [request file](../../research/pairing-calls.csv) stores the assigned supplier and receiver on both parts of a pair. Part two exchanges them in the prompt. The roles method uses Supplier and Receiver in both orientations. In each row the scores are in a/b/c order. Use `mapping` to find the letters for buy, counter and pass. The `menu` field records their visible order as digits 0, 1 and 2.
- The [decision file](../../research/pairing-decisions.csv) lists the one or two request numbers charged to each decision, the chosen action, account balances and benchmark. A time of −1 indicates that nothing was dispatched. The `retail` field is the realized receipt, zero if the family misses the meal. Case terms, including the posted price and deadline, are in the [study plan](2027-01-01-pairing.md#fresh-deals).
- The [generator](../../research/pairing_design.py) checks that no old name or request from the previous buyer grid was reused. The [independent verifier](../../research/verify_pairing.py) uses rational arithmetic to check paired decisions, derives cash outcomes independently and tests 1,080 action receipts. Before scoring we rejected 51 damaged receipts or scoring cases and 28 damaged logs. A synthetic failure in either half charged both calls and produced no transaction. We reproduced the request plan, both public exports, the [analysis](../../research/pairing_results.py) and private viewer data byte for byte from the frozen code and original replies.
- The [negotiation revision](https://github.com/ericksoa/political-economy/commit/dcdcfa3784175d5ee89b5964f81a9982b11c9070) was frozen separately. Run `python3 -B research/pairing_negotiation.py --test --check` for the 576 paths. Its [independent verifier](../../research/verify_bargain.py) covered 144 scripted paths and rejected 42 damaged records. The schedule, two public tables and report also reproduced byte for byte from that revision.

## Next experiment

Should a shop get one last chance to accept the original price when a counteroffer fails? Use new offers where the customer can wait long enough for a second reply and offers where that reply would arrive too late. Keep the first quote and the original supplier's right to refuse. Compare final rejection with a time-limited option to buy at the original price, and let the buyer decide. Track jobs, closing cash, late deliveries and who misses dinner. Separate the mechanical option to recover a sale from any change in bargaining when the parties know the rule in advance.

Cross buyer and seller name masking independently. That will test whether a change on the supplier side removes the remaining reversals without shifting even more cost to couriers and households. No ordinary game behavior was changed here.
