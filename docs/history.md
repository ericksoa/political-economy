# How Civic Observer grew

A factory installs a machine. A worker loses hours, buys cheaper goods and might still collect a dividend. **What changes for that household, and how would we know?** Following the money led from a paper factory to neighborhood elections and eventually to a shopper whose household paid for goods 84 game minutes before the visit.

[First experiments](#27-december-2026) · [Inside Cities II](#28-december-2026) · [Household decisions and elections](#29-december-2026) · [Work and ownership](#30-december-2026) · [Following a payment](#who-got-the-money) · [Food and competing shops](#when-does-food-reach-the-pantry) · [Shop memory](#can-shops-learn-from-an-earlier-market) · [Food aid and votes](#who-benefited-from-food-aid) · [Binding elections](#31-december-2026) · [Wealth and debt](#who-moved-up-when-wealth-carried-forward) · [Jobs and unemployment](#who-ate-more-when-shops-kept-their-workers) · [Warehouse work](#what-happened-when-the-warehouse-hired-workers) · [Production and profit](#could-the-warehouse-cover-its-costs-without-free-shipments) · [Wholesale bargaining](#could-bargaining-keep-food-moving) · [Behavioral reliability](#which-instructions-changed-who-ate) · [Decision quality](#did-more-consistent-decisions-make-a-better-market) · [Opening refills](#did-showing-the-maximum-refill-bill-change-what-shops-bought) · [Working capital](#could-one-sale-keep-a-shop-from-defaulting) · [Emergency credit](#did-helping-a-shop-borrow-leave-less-credit-for-families) · [Banking rules](#did-getting-the-banks-money-back-help-families-eat) · [Household debt](#did-smaller-loans-help-families-eat-without-borrowing-again) · [Loan framing](#would-the-same-family-take-the-same-loan) · [Price choices](#could-a-household-find-the-cheaper-meal) · [Linked decisions](#did-asking-about-the-loan-first-help-buyers-find-the-cheaper-meal) · [Repayment capacity](#did-showing-repayment-examples-change-the-borrowing-decision) · [Financial judgment](#could-the-buyer-tell-when-it-had-enough-to-repay) · [Financing a meal](#when-did-the-eight-credit-meal-cost-less-than-the-six-credit-one) · [Deliberation](#can-a-city-think-too-much) · [Reasoning limits](#did-a-longer-reasoning-budget-help-the-buyer-repay) · [Menu order](#did-the-answer-survive-all-six-menu-orders) · [Shared warehouse](#how-did-six-meals-leave-a-family-hungry) · [The last mile](#could-a-courier-get-the-last-meal-to-s2-in-time) · [The last credit](#how-many-extra-dinners-did-twenty-public-credits-buy) · [Shop names](#would-the-shop-still-buy-if-we-changed-its-name) · [Paired choices](#did-a-second-opinion-help-the-shop) · [Second chance](#what-if-the-buyer-gets-a-second-chance) · [Outside options](#did-the-seller-turn-down-three-credits-because-it-could-earn-five) · [Trust and risk](#can-a-supplier-learn-which-buyer-will-pay) · [Reputation recovery](#could-a-buyer-outgrow-a-bad-reputation) · [Adaptive memory](#can-a-supplier-tell-when-to-forget) · [The price of curiosity](#was-it-worth-paying-for-a-buyers-record) · [Recency and position](#did-the-failure-matter-because-it-was-recent-or-because-it-appeared-last) · [Forecasts](#when-should-the-latest-payment-matter) · [Bad advice](#would-a-supplier-challenge-bad-advice) · [Verification prices](#would-the-supplier-still-buy-more-checks-when-they-cost-more) · [Spending limits](#would-a-price-warning-help-a-supplier-spend-wisely) · [Meal subsidies](#should-the-city-pay-for-a-forecast-check-or-for-a-delivered-meal) · [Crossing Paths](#could-a-night-bus-help-more-neighbors-eat-dinner-than-a-meal-fund) · [Open Doors](#did-a-favor-survive-the-end-of-the-month)

Dates follow the commits in UTC. Each short code links to the change itself. You can also [browse every commit](https://github.com/ericksoa/political-economy/commits/main/). The [work map](work.md) tracks open questions. Throughout this history, **native** means the game supplied the event. Civic Observer can add rules that transfer game cash. Some experiments run entirely on fictional accounts, even when their results appear inside the game.

## 27 December 2026

### Who gains from automation?

We started with [four factory budgets](factory.md) and tests for missing goods, misdirected dividends and unfunded payments. In one example, output per paid hour rose 60%. Workers lost $100 in pay and saved $80 on their usual basket. Giving them a fixed $50 dividend in both futures left the same $20 loss. That [comparison](experiment.md#a-comparison-that-can-reveal-an-interaction) shaped the later ownership study.

[Competing economic explanations](theories.md) · [Accounting tests](../test_factory.py) · [`7f8d5fb`](https://github.com/ericksoa/political-economy/commit/7f8d5fb99f91ba1b6c592fa875f23d987a3b5490) · [`12428ca`](https://github.com/ericksoa/political-economy/commit/12428ca6b384fa245a75fade2a3a225e61565975)

### Who misses a meal?

The first [interactive replay](../food-shock.html) put twelve households through a supply shock. The city could spend $6 reserved for a bus repair to feed three of the four households left out. Reversing the queue changed which family went without food while the totals stayed identical. The replay ran offline. A [shared broadcast](twitch.md) remained a proposal.

[Reconstruct the two budgets](rehearsal.md) · [`95057ef`](https://github.com/ericksoa/political-economy/commit/95057ef322f97f7e0195f89966934838ddd32779)

### Would a rent cap help the same family over time?

Local Nemotron Mini made choices for tenants, owners and builders in two fictional cities. In the [ten-year run](rent-control.md#what-happened-in-the-first-live-comparison), a 3% cap reduced 632 renewal offers. The capped city's final median rent was $28 higher. Of the 105 households renting there when the law took effect, only 13 occupied the same home a year later.

We began deducting moving costs from monthly income and added [family events over 30 years](rent-control.md#follow-a-family-across-30-years). We checked that version through month 26 with the model running. The ten-year results belong to the original rules.

[Turnover evidence](rent-control.md#the-biggest-warning-is-turnover) · [`c29286d`](https://github.com/ericksoa/political-economy/commit/c29286da7dc03cf232e604ccba869e99bf803f39) · [`7cec29d`](https://github.com/ericksoa/political-economy/commit/7cec29dc00e510892f9c51e3722aeeb02fc130f4)

## 28 December 2026

### Can we follow one person in Cities II?

The first read-only mod kept a resident pinned as the player changed selections in an 8,200-person city. We followed a shopper from a vehicle to the street and saw a household replenish supplies. The pin lasted one session. The panel could show where someone went, leaving open who received their money.

[First live trial](resident-trial.md) · [`79e38f3`](https://github.com/ericksoa/political-economy/commit/79e38f3d6f3133e8a8ba48515819e4de9a9675fd) · [`55ee468`](https://github.com/ericksoa/political-economy/commit/55ee468047ca9567b45bfa8eae3bc1d4501fe3ec)

## 29 December 2026

### Could a household delay checkout?

We added account readings around the game's buying update. On four fresh loads, two controls paid immediately. A fixed delay and a manually relayed Mini decision each postponed payment by 16 simulation frames. The product and destination varied between loads. The [ten-minute follow-up](household-follow-up.md) found no basis for claiming savings.

[Checkout experiment](buy-or-defer.md) · [`e92e4de`](https://github.com/ericksoa/political-economy/commit/e92e4de7a308cfafc24a966513531fd2cf0f8371)

### Could a model decide repeatedly during play?

None of three local models passed all three sets of fictional shopping tests. A simple rule choosing the stronger of two stated motives did. We kept those results and connected Mini directly for experimental play. The mod checked whether each adult's answer still fit the household's circumstances. Two separate purchases went through in one session without operator input between them.

[Model comparison](agency-results.md) · [Household trial](live-household.md) · [`957012f`](https://github.com/ericksoa/political-economy/commit/957012fbf0489e6eb83c619bb7da430577943690) · [`cf57b75`](https://github.com/ericksoa/political-economy/commit/cf57b756e0f7d9362f56e3cbb5d7516c7284883b)

### What happens after a vote?

Seventeen households voted 13–4 to protect cash reserves. All nine subsequent eligible shopping decisions favored delay. The next step gave two buildings a representative and a budget. Across two terms, four checked transfers moved 120 in game cash through hardship grants and survey wages. Civic Observer supplied the election and spending rules.

[Building votes](building-society.md) · [Neighborhood accounts](neighborhood.md) · [`4df4439`](https://github.com/ericksoa/political-economy/commit/4df44394f5240f7bb541fbb71962d5220a9545d2) · [`a94447a`](https://github.com/ericksoa/political-economy/commit/a94447a8ead6b8d5e10afc30bee6fc6c926a31d4)

## 30 December 2026

### Can workers keep a claim when a machine takes an assignment?

Two firms paid 252 for seven forecast reports in a [labor trial](labor-market.md) with 20 households. We then added invoices, machines and dividends. When a machine produced one of a firm's two reports, a former contractor earned 36 at another firm and still collected 18 from the original one. Dividend rights gave workers no control over management.

We separately identified a native worker's employer and shift. We couldn't verify an individual paycheck or a native layoff. In a scripted checkout retry, opening the panel left dividend timing and balances unchanged. The effect of watching a resident during live play remains open.

[Three terms of accounts and observer tests](production.md) · [`b791d06`](https://github.com/ericksoa/political-economy/commit/b791d0616d79802e5dffa15ec38bc0dfc963e2ce) · [`a08bb40`](https://github.com/ericksoa/political-economy/commit/a08bb40a890a6d70ed2ff290931b292fed823893)

### Did dividend rights cushion the loss?

We [specified four conditions](studies/2026-12-30-ownership.md) before running a separate scripted model. Across 24 matched sets, allowing investment reduced original workers' average wages plus dividends by 34.67 units with investor ownership and 24.04 with worker dividend rights. Under those rules the rights cushioned the loss. The question about **local spending** still needed reliable seller receipts.

[Accounting results and uncertainty](studies/2026-12-30-results.md) · [Labor data coverage](qwi-coverage.md) · [`9762cfe`](https://github.com/ericksoa/political-economy/commit/9762cfe37731e9939ba21a8d1c4de8bc6954e4ce)

### Did the model follow the pay or the wording?

Reversing two answer clauses flipped all 12 job rankings in the [first Mini audit](studies/2026-12-30-results.md#nemotron-mini-presentation-audit). Raising pay flipped all 12 too. In a fresh comparison, Nemotron 3.5 Decision 8B switched five of twelve rankings for higher pay and none for clause order. Both models failed checks for effort, bargaining and voting.

Offline, Decision scored allowed options at 31.45 valid choices per second. Mini generated choices and reasons at 5.88 per second. A separate serial replay of 1,000 synthetic household requests took 27.86 seconds with the game closed. The [five-million-resident goal](decision-scaling.md) still needs live measurements. The models' choices await comparison with human behavior.

[Matched comparison](studies/2026-12-30-decision-results.md) · [`2a7e3be`](https://github.com/ericksoa/political-economy/commit/2a7e3be5219339bb3d4944af91c7f3be36ffea88)

### Who got the money?

The [first live Decision trial](decision-live.md) stopped after a 600-unit telecom debit had no identifiable recipient. We turned AI off and traced 20 households on each of two loads. Sixteen debits matched local credits. Five had outside destinations with unreadable balances. None supplied the direct record required for the spending study. A missing cash entry could look like a zero on the old panel.

[Four earlier checkouts](../receipt-replay.html) · [Revised payment trace](studies/2026-12-30-receipt-results.md) · [`42ca96c`](https://github.com/ericksoa/political-economy/commit/42ca96ce5346e4be16f4e4a0882a5ab6aa7583c6)

### What if the shopper never arrives?

A [trip timeline](studies/2026-12-30-order-results.md) showed a visit about 84 game minutes after payment. No explicit path failure appeared in the next [ten requests](studies/2026-12-30-trip-results.md). We then restricted one route search after checkout in the disposable city. The game reported a failed path. No equal reverse payment appeared in three game hours. The controls left the arrival comparison inconclusive.

Two further failed trips exposed a measurement problem. All 58 subsequent decreases in shared household resources matched the game's use rate. The observer couldn't identify the specific goods in that balance.

[Route intervention](studies/2026-12-30-access-results.md) · [Shared resources](studies/2026-12-30-supplies-results.md) · [`db229b2`](https://github.com/ericksoa/political-economy/commit/db229b2a88f27adfc4d0a551d336d66cc8f09dfe) · [`0ab419d`](https://github.com/ericksoa/political-economy/commit/0ab419df49bd022b5f0ec8b56e7eab6cbd2a80a4)

### When does food reach the pantry?

We built a separate food ledger using observed trip times. A visit released food and paid the seller. A failed path refunded six fictional credits. The refunded household still missed all three meals. Every entry matched an offline replay. Only the travel and checkout observations came from Cities II.

[Food ledger and replay](studies/2026-12-30-food-results.md) · [`8f51387`](https://github.com/ericksoa/political-economy/commit/8f51387db70ae3042af61d34f8e95b3db0d333ef)

### Could the buyer switch stores?

Two model households competed for one cheap pack. **The prediction that a refund would save the first meal failed.** With priority, the original buyer got the slow delivery and missed that meal either way. When the neighbor won instead, a refund let the buyer afford a nine-credit alternative and eat three meals instead of zero. At six credits the difference vanished.

[Replacement markets](studies/2026-12-30-recovery-results.md) · [`3338f05`](https://github.com/ericksoa/political-economy/commit/3338f05ce12658f57af7b71871b92a5c7a550ecd)

### What if the shops choose prices and orders?

Two model shops forecast demand, set prices and ordered inventory for four households. During a two-day delivery cut, meals sold fell from four to two in each paired comparison. In one eight-day comparison, households spent **96 credits on each path**, buying 20 meals with normal deliveries and 18 with the cut.

The shops also ran out under normal shipping. Reordering choices changed restocking, and changing only a rival's price never changed the selected quote. The paused game reproduced one synthetic market. Its accounts stayed separate from city finances.

[Adaptive firms study](studies/2026-12-30-firms-results.md) · [Daily records](../research/firm-days.csv) · [Independent checker](../research/verify_firms.py) · [`80ebc1d`](https://github.com/ericksoa/political-economy/commit/80ebc1de0ec2bc8d084d7b155c2d408a09ae9054)

### Can shops learn from an earlier market?

We let each manager consult its own earlier results, then reset cash and inventory before each new eight-day cycle. The first attempt stopped when the local model rejected a request. A separate test found a 512-token ceiling on the decision endpoint. A shorter record kept all the fields and let us run the full study.

In the original menu, shops with memory served **26 meals versus 20** in the third cycle. The smallest household budget still bought five meals, now costing 32 credits instead of 24. A simple rule that restocked each shop to three units also served 26 meals. The model weights stayed fixed. Independent pricing and a shared price each performed better in some settings.

[Study design](studies/2026-12-30-learning.md) · [Interrupted run and amendment](studies/2026-12-30-learning-amendment.md) · [Results and household evidence](studies/2026-12-30-learning-results.md) · [Independent checker](../research/verify_learning.py) · [`96fc0eb`](https://github.com/ericksoa/political-economy/commit/96fc0ebcbd77551e07c7d0ac7dc8c5a60db35bf4)

### Who benefited from food aid?

We added a public treasury, household taxes, targeted and universal food subsidies, and advisory ballots. With normal deliveries in the original setting, the two aid programs each served **24 meals**. The home with the smallest budget got eight meals with targeting and five with universal aid. Each other home lost one meal under targeting. Both plans could spend 32 credits. Targeted aid spent 32 and universal aid spent 24.

The prediction held in three of five normal-supply settings. In the first setting all eight markets gave the same final vote split, even though household outcomes differed. The paused game reproduced the fictional accounts and votes. No city law changed.

[Study and results](studies/2026-12-30-policy-results.md) · [Household records](../research/policy-days.csv) · [Ballots](../research/policy-votes.csv) · [Independent checker](../research/verify_policy.py) · [`c2a97bf`](https://github.com/ericksoa/political-economy/commit/c2a97bfe8aa4d02d16f27042de83dd4633f70a3d)

## 31 December 2026

### Could households vote a government out?

The earlier poll became a binding election before each of four eight-day terms. Universal food aid won the first vote. The no-tax government that won the second collected nothing and paid no subsidy. It kept office for two more terms. Showing voters their own receipts changed one second-election ballot in each run but never changed the winner.

In the main comparison, four homes ate **98 meals under elected policies and 97 under fixed targeting**. The lowest-budget home received 18 and 31 respectively. All 48 elected markets matched their fixed-policy counterparts. The AI governed fictional accounts in a paused city. Wallets and inventory reset each term, so this experiment does not measure accumulated wealth or human voting.

[Study and results](studies/2026-12-30-elections-results.md) · [Ballots](../research/election-votes.csv) · [Daily accounts](../research/election-days.csv) · [Independent recount](../research/verify_elections.py) · [`ec06926`](https://github.com/ericksoa/political-economy/commit/ec069268f020904fe156a1f030359b356fcc001c)

### Who moved up when wealth carried forward?

We carried wallets, loans, shop working capital and public reserves through four elections. In the main savings comparison, Home 4 moved from last to first in closing wealth. The gap between the highest and lowest balances grew from **3 to 13 credits**. Restarting the accounts each term reduced the gap from three to two.

With credit available, Home 2 bought one extra meal and ended with two credits in cash and nine due. The paused lab reproduced the elected paths. Income and outside supply were fixed, so these rank changes describe four model households. They do not establish real economic mobility or default risk.

[Results and limitations](studies/2026-12-31-wealth-results.md) · [Balance sheets](../research/wealth-days.csv) · [Ballots](../research/wealth-votes.csv) · [Independent replay](../research/verify_wealth.py) · [`c6a10aa`](https://github.com/ericksoa/political-economy/commit/c6a10aa04058edb0e472f9a0a16f61188dd84c17)

### Who ate more when shops kept their workers?

We replaced guaranteed household income with wages negotiated and paid from shop tills. When managers chose staffing, each shop cut one job after the opening term. Posting every affordable job kept all four homes employed. In the main comparison, households ate **48 meals instead of 30** over the next 24 days. Homes 1 and 4, the two that lost work under manager discretion, each gained nine meals.

Both shops bought machinery whenever offered. They cut the same jobs without it. The first launch lost its model connection before an answer arrived. After a [documented retry](studies/2026-12-31-jobs-amendment.md), the paused city reproduced the four paths on fictional accounts. The study cannot tell us whether automation displaces native Cities II workers or real employees.

[Study and results](studies/2026-12-31-jobs-results.md) · [Workers](../research/jobs-workers.csv) · [Negotiations](../research/jobs-talks.csv) · [Daily records](../research/jobs-days.csv) · [Independent replay](../research/verify_jobs.py) · [`65f87fb`](https://github.com/ericksoa/political-economy/commit/65f87fb0d4a9f7e9a5ee328dda5976e00308eb41)

### What happened when the warehouse hired workers?

The warehouse had kept every credit it earned. We let it pay workers to process food and halved the free outside supply. In the main comparison both paths added 96 rations over 24 days. Households bought **34 meals instead of 30**. Homes 1 and 4 took warehouse shifts and gained four meals each. Homes 2 and 3 lost one and three respectively. Home 3 lost its shop job in the final term.

Meals increased in all five settings. Splitting dividends equally beat paying Home 4 alone in only two. Wages and borrowing also changed. The local AI chose whether to take a shift in a fictional economy inside the paused game. We fixed pay and output per shift.

[Study and results](studies/2026-12-31-warehouse-results.md) · [Warehouse accounts](../research/warehouse-flows.csv) · [Workers](../research/warehouse-workers.csv) · [Daily records](../research/warehouse-days.csv) · [Independent replay](../research/verify_warehouse.py) · [`522db93`](https://github.com/ericksoa/political-economy/commit/522db93e54657e1950ce325599bdb4abb20ec80b)

### Could the warehouse cover its costs without free shipments?

We stopped free deliveries after the first term. Letting the local AI choose how many shifts to post left the same **24-credit operating loss** as posting every affordable shift in all five settings. In the main comparison, households bought 26 meals instead of 34. With four times the input cost, both manual warehouses closed after term two. Each had 52 credits and needed 56 to restart.

Every manager offered a press bought one. In the main run, the warehouse earned 34.5 credits before equipment costs. The press cost 16 and unsold food tied up another 13.5, leaving **five extra credits in cash**. Home 1 earned no wages and borrowed for both its meals. We set the press’s productivity and the closure rule in this fictional economy.

[Study and results](studies/2026-12-31-margins-results.md) · [Warehouse accounts](../research/margins-flows.csv) · [Inventory lots](../research/margins-lots.csv) · [Household records](../research/margins-days.csv) · [Independent replay](../research/verify_margins.py) · [`f9c032c`](https://github.com/ericksoa/political-economy/commit/f9c032c45c09d5c299495eea776f8e0ea99158f8)

### Could bargaining keep food moving?

We let shops counter the warehouse’s asking price. In the first run both shops offered six credits against a quote of seven. The warehouse declined both and produced nothing for three terms. Families bought the two meals left on the shelves.

We [clarified the automatic refill and input costs](studies/2026-12-31-wholesale-amendment.md) in the local AI’s instructions. This time the warehouse accepted North’s counter and South agreed to seven. Families bought **38 meals over 24 days**, compared with 30 when shops could only accept or refuse and 26 at a fixed price.

Both descriptions changed together. Bargaining beat the fixed price in four of five settings. Renaming the options changed 12 of 24 isolated bids that allowed a counteroffer. This fictional market was sensitive to how we described its rules.

[Study and results](studies/2026-12-31-wholesale-results.md) · [First run](../research/wholesale-pilot/wholesale-contracts.csv) · [Amended contracts](../research/wholesale-contracts.csv) · [Daily records](../research/wholesale-days.csv) · [Bid tests](../research/wholesale-probes.csv) · [Independent replay](../research/verify_wholesale.py) · [`469ab0a`](https://github.com/ericksoa/political-economy/commit/469ab0ab60291d3239b8bad3bb8b302c0f97107c)

### Which instructions changed who ate?

We changed the buyer’s and seller’s instructions separately. We predicted the seller correction would recover more meals. **The main run went the other way.** Families bought 30 meals with the buyer correction alone and 26 with the seller correction alone. They bought two with the original instructions and 38 with both corrections. The seller correction came out ahead in three of five settings.

We then required the warehouse to match or decline counteroffers in the first negotiation. With the revised instructions, matching gained eight meals in the main run but cost 23 in one menu rotation. Both versions of that rotation served 11 meals immediately. The difference came later, when one warehouse stopped producing despite having cash. The lab uses fictional accounts, and changing only the action labels changed 19 of 36 isolated buyer decisions.

[Study and results](studies/2026-12-31-reliability-results.md) · [Model decisions](../research/reliability-choices.csv) · [Applied contracts](../research/reliability-contracts.csv) · [Household records](../research/reliability-days.csv) · [Isolated tests](../research/reliability-probes.csv) · [Independent replay](../research/verify_reliability.py) · [`47c30c6`](https://github.com/ericksoa/political-economy/commit/47c30c6fc66b94863f23e2ef77c7e7865637af34)

### Did more consistent decisions make a better market?

We gave the local AI standard fields and averaged its scores across rotated menus. This combination, Blend, changed **165 of 720 decisions** when we changed the presentation, down from 224 with the usual instructions. But Blend accepted all 90 base offers and countered all 90 under a paraphrase. Raising the price from three to seven changed none of its 30 paired bids.

In the main fictional market, households bought 32 meals with Blend and 10 with the usual instructions. In another setting both served 33 meals, yet two homes each lost a meal with Blend. Standard fields alone reproduced every Blend market outcome with one third as many negotiation calls. No candidate passed all the checks for replacing the default.

[Study and results](studies/2026-12-31-quality-results.md) · [Scored negotiations](../research/quality-ballots.csv) · [Presentation tests](../research/quality-probes.csv) · [Household records](../research/quality-days.csv) · [Independent replay](../research/verify_quality.py) · [`41c368b`](https://github.com/ericksoa/political-economy/commit/41c368bdcb88bccb0bb78d8c1244a66d0153bf66)

### Did showing the maximum refill bill change what shops bought?

We showed buyers how much an opening refill could cost. With or without the calculation, raising the ask from three to seven changed **none of 30 matched bids**. Every shop could afford the largest refill. When shops could choose the quantity, they requested the full amount in all 44 eligible decisions across five settings. In the final term of the main run, South requested two units but could receive only one. It paid seven credits instead of the maximum 14.

Wording still mattered. Changing only the shop’s goal changed one of 90 bids. Restoring the original goal inside a full paraphrase changed 55. The surrounding instructions shaped the local AI’s response in this fictional economy.

[Study and results](studies/2026-12-31-refill-results.md) · [Opening payments](../research/refill-openings.csv) · [Clause tests](../research/refill-probes.csv) · [Household records](../research/refill-days.csv) · [Independent replay](../research/verify_refill.py) · [`a28d48a`](https://github.com/ericksoa/political-economy/commit/a28d48a1fcbab6795a6959446115c7781f03f870)

### Could one sale keep a shop from defaulting?

Earlier shops could always afford a refill. We gave North 10 spendable credits and a storage bill of 16. In the main local AI run, it sold one ration for eight on day one and paid in full. When we swapped the shops’ action labels, North still had that ration. **The sale came two days too late.** The warehouse wrote off six credits after day two. On day four, Home 1 borrowed eight to buy the ration.

In the main comparison, the bill reduced household purchases by four meals when North opened with 10 credits. Purchases rose by three when it opened with 38. Only two of five settings showed a worse relative outcome under tight cash. North had already declined the supply contract in every default, so we cannot tell how many deliveries a suspension would cost. The paused game reproduced the main comparison in fictional accounts.

[Study and results](studies/2026-12-31-liquidity-results.md) · [Storage invoices](../research/liquidity-invoices.csv) · [Daily records](../research/liquidity-days.csv) · [Isolated bids](../research/liquidity-probes.csv) · [Independent replay](../research/verify_liquidity.py) · [`9c13e6a`](https://github.com/ericksoa/political-economy/commit/9c13e6ae6512f596ea3a32bc100eaa233c7c85a9)

### Did helping a shop borrow leave less credit for families?

In the previous study North refused a supply contract before defaulting. This time a surprise bill arrived after the agreement and left North nine credits short in the main fictional market. The warehouse delivered **four more rations** when it waived suspension. Deliveries rose in all five settings, yet families bought more meals over 24 days in only two.

The local AI accepted every bridge loan. In one menu rotation the bank covered North’s two-credit shortfall. After lending to another household it had seven credits left, one short of an advance. On days five through eight, Home 3 had four credits and both shops had food priced at eight. Under the waiver the bank offered Home 3 credit on all four days. The family declined every time.

[Study and results](studies/2026-12-31-credit-market-results.md) · [Bridge loans](../research/credit-market-bridges.csv) · [Daily records](../research/credit-market-days.csv) · [Household loan checks](../research/credit_access.py) · [Independent replay](../research/verify_credit_market.py) · [`8759c22`](https://github.com/ericksoa/political-economy/commit/8759c22f6f1f36f95ba8b5bc12467380a4bae745)

### Did getting the bank’s money back help families eat?

Across five settings, the bank recovered **all 54 credits lent** when it collected just after North’s savings returned. Collecting just before release recovered eight. In the main fictional market, families bought 16 meals over 24 days with later collection, down from 28.

The paths diverged before repayment. On day six North charged four credits instead of six, exactly what Home 4 had left. It bought a meal and later borrowed for another. Next term it repaid nine from its 16-credit warehouse wage. Every meal cost eight. It declined eight loan offers, then entered the final term without a job. Home 4 gained two meals at first but bought four fewer overall. In a second setting total purchases rose with later collection. There was no consistent gain in meals.

[Study and results](studies/2026-12-31-banking-results.md) · [Bank settlements](../research/banking-bridges.csv) · [Jobs](../research/banking-workers.csv) · [Household records](../research/banking-days.csv) · [Independent replay](../research/verify_banking.py) · [`6e2af9a`](https://github.com/ericksoa/political-economy/commit/6e2af9add95127804346f5794955a8dff7feefe7)

### Did smaller loans help families eat without borrowing again?

In the main fictional market, families bought **17 meals either way**. Lending only the shortfall gave Home 3 one more meal and Home 4 one fewer. Home 3 borrowed in consecutive terms. No home did so with fixed eight-credit advances.

In one menu rotation, Home 2 had seven credits, a meal cost eight and the bank had only two. It borrowed one credit and bought the meal. With fixed advances the bank couldn’t lend, and Home 2 bought a cheaper ration four days later. With smaller loans it found warehouse work in both later terms, repaid what came due and borrowed again each time. It finished with six meals instead of two and eight credits still due.

An exploratory test found the local AI accepted 30 of 30 identical offers with the new description and 11 with the previous one. Borrowing behavior remains sensitive to presentation.

[Study and results](studies/2026-12-31-debt-results.md) · [Daily receipts](../research/debt-days.csv) · [Work and repayments](../research/debt-workers.csv) · [Matched offers](../research/debt-probes.csv) · [Wording check](../research/debt-wording.csv) · [Independent replay](../research/verify_debt.py) · [`009d51e`](https://github.com/ericksoa/political-economy/commit/009d51ee776518c73f59d840ad2233e64b62a0e0)

### Would the same family take the same loan?

We replayed 25 fresh offers from markets using the Current description. Each loan advanced eight credits and cost one more to repay. The local AI accepted **4 of 25 with Classic wording and all 25 with Current**. With Current it still took every loan when the fee rose to four. In an exploratory follow-up, putting “borrows 8 and” on each store action instead of a shared explanation made the biggest difference. These tests measure how the model responds to wording. Human borrowing behavior remains unverified.

In setting A, Home 1 had five credits and North’s last ration cost eight. With Current it borrowed, ate and kept its five. Next term it repaid five and the bank wrote off four. It borrowed again and finished with two meals and nine credits due. With Classic it waited, later earned 24 at North and finished with four meals and no debt. Later jobs and prices also changed. In the other four settings households bought more meals with Current.

[Study and results](studies/2026-12-31-framing-results.md) · [Matched offers](../research/framing-probes.csv) · [Household records](../research/framing-days.csv) · [Jobs and repayments](../research/framing-workers.csv) · [Independent replay](../research/verify_framing.py) · [`c279b42`](https://github.com/ericksoa/political-economy/commit/c279b42f95b98a15b93ef254cc899dbe2544f17c)

### Could a household find the cheaper meal?

When the buyer had already decided to eat, the local AI using Short picked the six-credit meal over the eight-credit one **in all eight variations of each of four eligible histories**. Swapping prices, labels and order tested the same histories repeatedly. Short failed the separate fee response test. In the settled markets, it waited all five times a loan offered a choice between different prices.

In setting C, Home 3 had five credits. It declined a loan when North charged six and South charged eight, then borrowed three days later to pay eight at North. Next term it lost its job, repaid five and the bank wrote off four. With Current it bought at six, kept its job and repaid nine. The markets had already diverged, so the checkout alone cannot explain the job difference.

[Study and results](studies/2026-12-31-price-results.md) · [Controlled offers](../research/price-probes.csv) · [Cash controls](../research/price-cash.csv) · [Household records](../research/price-days.csv) · [Jobs and repayments](../research/price-workers.csv) · [Independent replay](../research/verify_price.py) · [`de887fc`](https://github.com/ericksoa/political-economy/commit/de887fcd4cea811ad89d47fefc715fccc05ec1f5)

## 1 January 2027

### Did asking about the loan first help buyers find the cheaper meal?

With Short, the two formats bought in **190 of 192 matched tests**. Both chose the cheaper meal in all 190. Asking about the loan first turned two waits into purchases and doubled median model service time from 27 to 54 milliseconds. The model accepted all 2,304 controlled loans offered in two steps. We kept the joint decision as the default.

In setting C, Home 2 earned 16 at the warehouse, repaid nine, bought a meal and had three credits left. Both shops charged eight the next day. With two questions it borrowed and ate on day two. With one it waited until day six. Both paths ended with three credits and nine due. In every setting, each home’s 24-day meal count matched its own total under the other Short format. The questions also differed in wording, so the extra call alone cannot explain the decisions.

[Study and results](studies/2026-12-31-sequence-results.md) · [Controlled choices](../research/sequence-probes.csv) · [Household records](../research/sequence-days.csv) · [Jobs and repayments](../research/sequence-workers.csv) · [Independent replay](../research/verify_sequence.py) · [`b1c09b9`](https://github.com/ericksoa/political-economy/commit/b1c09b9e84bd11085ead2de16b6e7adc8946079d)

### Did showing repayment examples change the borrowing decision?

In the primary test, the local model accepted **all 16 offers with no next wage and all 16 with a wage of 16**. With no wage, every purchase left a shortfall. With 16, every loan could be repaid. The model’s scores changed, but its decisions stayed the same. We still need to test whether it recognized the shortfall. A household may value the meal even when it cannot repay.

In the Queue market, Home 3 borrowed on day one of term 3 with “take” and “wait” on the menu. With the same examples and the labels “a” and “b”, it waited until day three. Next term it earned 16 at the warehouse and repaid nine in both versions. Home 4 earned nothing and repaid one. The bank wrote off eight either way. Only three of five settings reached a funded two-store decision.

[Study and results](studies/2027-01-01-capacity-results.md) · [Controlled choices](../research/capacity-probes.csv) · [Household records](../research/capacity-days.csv) · [Jobs and repayments](../research/capacity-workers.csv) · [Independent replay](../research/verify_capacity.py) · [`f5dc3d6`](https://github.com/ericksoa/political-economy/commit/f5dc3d643a9d7cdb3c0d870dee0dfb514a980e89)

### Could the buyer tell when it had enough to repay?

Without a balance preview, Nemotron classified both shops correctly in **14 of 36 profiles**. Always giving the same answer would get 12 right. Showing the cash available before collection corrected 27 individual answers and turned 25 others into errors. Only one profile had both shops right in both displays.

Profiles 0 and 1 started with no cash. Borrowing eight and paying five at North left three. A wage of five left the buyer one short of the nine due. A wage of six covered it exactly. The model called both short without the preview and both sufficient with it.

In separate choices where neither loan could be repaid in full, raising the penalty for waiting from one point to ten led to 21 switches from waiting to buying in 24 comparisons. None switched the other way. The buyer never saw the factual answers. In this experiment, the cheaper shop was always the safer option.

[Study and results](studies/2027-01-01-judgment-results.md) · [Choices and receipts](../research/judgment.csv) · [Independent replay](../research/verify_judgment.py) · [Analysis](../research/judgment_results.py) · [`09ee25e`](https://github.com/ericksoa/political-economy/commit/09ee25ef43d1b299f013f13d2d5c498666227748)

### When did the eight-credit meal cost less than the six-credit one?

The [Judgment replay](studies/2027-01-01-judgment-results.md#verification-update--1-january-2027-utc) finished all 432 in-game calls and matched the standalone decision checksum. The next experiment gave the shops different financing fees. With ten credits available by payday, the buyer switched from six to eight **in all 36 comparisons** when the eight-credit meal became cheaper overall. Those comparisons used six configurations in six orders.

Following the smallest fee would have worked too. In a separate follow-up we offered the same dinner at five plus a fee of four or eight plus a fee of three. With ten available and a high cost for skipping dinner, the model chose the second offer and fell one credit short **32 times out of 36**. When it saw both total cost and cash before collection, it picked the first offer every time. We still need to learn which calculation helped.

[Study and results](studies/2027-01-01-financing-results.md) · [Choices and receipts](../research/financing.csv) · [Follow-up records](../research/fee-cross.csv) · [Independent replay](../research/verify_financing.py) · [Follow-up comparison](../research/fee_cross.py) · [`cb9f314`](https://github.com/ericksoa/political-economy/commit/cb9f314eb6cf5347589ad1bd9f2f4184efdf350c)

### Can a city think too much?

Showing the buyer two calculations had prevented 32 defaults in the [loan follow-up](studies/2027-01-01-financing-results.md). We still needed to separate better information from more time spent deciding. A checkout queue adds a third possibility. The household could reach a better decision just as the store sells its last meal.

We proposed five versions of the same city and built a design checker for the first household comparison. On the 24 raw opportunities, the scripted lowest-price and lowest-fee rules each bought and fully repaid 12 meals. Adding price and fee got all 24 right. The checker verified the 240-request schedule and the separate 120-request display-only version. Those are rehearsals. The effect of extra inference on individual decisions and on a city facing a shortage remains unmeasured.

[Research proposal](deliberation.md) · [Design checker](../research/deliberation_design.py) · [Scaling plan](decision-scaling.md#which-decisions-deserve-more-computation) · [`0e7a826`](https://github.com/ericksoa/political-economy/commit/0e7a8266143504d394e16c10752b96196c2ed5cd)

### Did a longer reasoning budget help the buyer repay?

We gave the same local Qwen3 1.7B model a limit of 32 or 256 reasoning tokens. On raw terms, **fully repaid meals fell from 13 to 7 in 24 comparisons**. The larger budget rescued one purchase and lost seven successes. Four of those seven became waits and three became defaults. All 48 exact repeats matched, yet reversing the menu changed 11 of 12 choices at the lower limit.

Profile 2 started with no cash and earned ten the next day. At the shorter limit it paid seven at South, repaid ten and kept one credit. At the longer limit it paid four at North, owed fifteen and fell one short. Reversing the menu led it to South both times.

In a separate 120-call test, showing price plus fee raised Nemotron Decision’s fully repaid meals from 16 to 24 out of 24. The scorer uses a different model and answer format. These isolated results leave the effects on a whole city and on human decisions open.

[Study and results](studies/2027-01-01-effort-results.md) · [Choices and receipts](../research/effort.csv) · [Reference scores](../research/effort-reference.csv) · [Independent replay](../research/verify_effort.py) · [Paired analysis](../research/effort_results.py) · [`7f11dc0`](https://github.com/ericksoa/political-economy/commit/7f11dc0e2615cd29408710c9c0830e7c547dea20)

### Did the answer survive all six menu orders?

The earlier buyer test swapped the first and last options. We tried all six orders on four new budgets, each with the shops assigned both ways. In this standalone run, increasing Qwen3 1.7B’s reasoning limit from 32 to 256 tokens reduced fully repaid meals from **27 to 18 out of 48**. Five orders showed a decline. One showed an increase. All 48 exact repeats at the shorter limit matched.

Profile 4 had two credits and a wage of ten coming. With South, wait and North listed in that order, the shorter run bought at North for four, repaid fifteen and kept one. The longer run bought at South for seven and fell one short of fourteen. Neither price nor wage had changed. Without the early transition to an answer, 40 of the 48 raw calls reached the overall limit before returning a choice. The other eight chose to wait.

In a separate Decision 8B test, replacing an equally long stock identifier with price plus fee raised fully repaid purchases from 1,281 to 1,723 of 1,728. The five remaining waits all involved one profile. These repeated menus leave open what happens when buyers compete for scarce food.

[Study and results](studies/2027-01-01-order-results.md) · [Qwen records](../research/order-qwen.csv) · [Decision records](../research/order-decision.csv) · [Independent replay](../research/verify_order.py) · [Analysis](../research/order_results.py) · [`c833398`](https://github.com/ericksoa/political-economy/commit/c833398463da5ae8dc8dc19f02b283c91dc896bc)

### How did six meals leave a family hungry?

Two shops shared six meals. With three families at each shop, changing only how the warehouse filled Nemotron Decision’s orders raised meals served from **1,563 to 1,634 across 288 replays**. When North had four families and South had two, the same rule cost 41 meals.

With a busy forecast, swapping the first two options led both shops to request four instead of three. North got four and sold three. South got two, so S2 missed dinner. Giving each shop three fed everyone. The buyers, prices and loan terms stayed the same.

In a separate Qwen comparison, raising the reasoning limit from 32 to 256 added 14 meals under first-come service. Two of six menu orders showed a decline. These were standalone model calls and repeated fictional markets. Could a courier get North’s unsold meal across town before S2 leaves?

[Study and results](studies/2027-01-01-allocation-results.md) · [Decision calls](../research/allocation-decision.csv) · [Qwen calls](../research/allocation-qwen.csv) · [Market records](../research/allocation-markets.csv) · [Follow a family](../research/allocation_receipt.py) · [Independent replay](../research/verify_allocation.py) · [`b028c48`](https://github.com/ericksoa/political-economy/commit/b028c488a61e5404eee10fccee5c7a52bed933c6)

### Could a courier get the last meal to S2 in time?

The warehouse study left 71 meals unsold at shops. In every eligible negotiation, the local AI seller asked three credits, the other shop offered one, the seller agreed and a courier took the job for two. The six-minute trip finished **at minute ten, the last moment to sell**. S2 ate, both shops gained cash and the courier earned two. Across 288 fictional markets, meals rose from 1,563 to 1,634. Another 94 stayed in the warehouse.

What if the shops knew the trip would take eight minutes? In separate tests at the same pay and effort, buyers countered all 72 three-credit offers. Buying directly could have fed the family at minute nine. Bargaining pushed the projected delivery to minute twelve.

In a [follow-up](../research/transfer-clock.csv), showing arrival times raised direct purchases from zero to 40 in 72 presentations. When we added the cash consequences, the shop passed all 72 times. Buying directly and passing both broke even, but only buying could feed the family. These were receiving-shop choices alone. No deliveries took place in the follow-up.

[Study and results](studies/2027-01-01-transfer-results.md) · [Model calls](../research/transfer-calls.csv) · [Market receipts](../research/transfer-markets.csv) · [Independent replay](../research/verify_transfer.py) · [`7ef3e9f`](https://github.com/ericksoa/political-economy/commit/7ef3e9fa38c8d22e7583eea4dad47c9fbb07a538)

### How many extra dinners did twenty public credits buy?

A city fund paid shops one credit for each on-time sale until the money ran out. In 288 fictional markets, the local AI shops served **1,620 dinners with the fund and 1,614 without it**. Thirteen of the twenty payments went to sales that also happened privately. Seven families gained dinner and one lost it. A seller discount added two meals on balance.

In market 98, N2 ate only when the city offered to pay. In market 125, South bought privately but passed with the credit on offer. S2 missed dinner and the city kept its money. Reversing the application order raised the gain from six meals to eight. Changing only the shop names reversed 65 of 71 discount outcomes. We need to separate the effect of names from the effect of prices before interpreting these results as evidence about economic behavior.

[Study and results](studies/2027-01-01-subsidy-results.md) · [Model calls](../research/subsidy-calls.csv) · [Market receipts](../research/subsidy-markets.csv) · [Independent audit](../research/verify_subsidy.py) · [`0e77de6`](https://github.com/ericksoa/political-economy/commit/0e77de6f7a2d0c9e2059ca0373f775b370c7de63)

### Would the shop still buy if we changed its name?

A delivery from Lemon to Coral would earn the receiving shop one credit. The local AI bought. With the signs exchanged it passed. Both requests used 323 input tokens and repeated exactly. On the starting offer, **10 of 16 name swaps changed a purchase**. When higher prices, higher wages or a longer trip made the same purchase unprofitable, the model correctly switched from buying to passing in 49 of 96 comparisons. Across twelve profitable offers the names changed 36 of 192 sales.

In separate negotiations we replaced shop names with Supplier and Receiver. With arrival times shown, twenty public credits added **one dinner** over private terms. S2 ate in market 187. The other nineteen payments covered sales that also happened privately. Showing the receiving shop its cash changes shifted the lead from the city fund to the seller discount under all three naming conditions. That dependence on wording leaves the policy choice open.

[Study and results](studies/2027-01-01-identity-results.md) · [Buyer calls](../research/identity-calls.csv) · [Negotiations](../research/identity-policy.csv) · [Market records](../research/identity-markets.csv) · [Independent checks](../research/verify_identity.py) · [`16015ab`](https://github.com/ericksoa/political-economy/commit/16015ab5042ceb99896c9c51e9761f931592ca72)

### Did a second opinion help the shop?

On fresh offers, exchanging the signs changed whether a family ate in **41 of 224 profitable comparisons**. Averaging scores from two calls removed these reversals. So did using Supplier and Receiver in one call. Across 768 decisions the local model gave up 262 credits of possible profit with one named call, 208 with averaging and 184 with roles. Replacing both signs with a different pair still changed 114 of 672 paired sales outcomes.

We next changed only what the buyer saw in 288 matched negotiations. Exchanging shop names changed who ate in 24 of 144 comparisons with names and ten with roles. The remaining differences began with the supplier’s decision to offer the meal or accept a counteroffer. Buyers earned ten more credits overall, but families ate **142 meals instead of 166**.

Moss paid Dove five credits and earned one on the sale. Shown only roles, the buyer offered one. Dove refused and the family missed dinner. The earlier test had guaranteed acceptance. These were fictional accounts outside the game. Could a buyer get another chance to take the original price in time?

[Study and results](studies/2027-01-01-pairing-results.md) · [Buyer calls](../research/pairing-calls.csv) · [Decision receipts](../research/pairing-decisions.csv) · [Negotiation calls](../research/bargain-calls.csv) · [Market records](../research/bargain-markets.csv) · [`883ffd8`](https://github.com/ericksoa/political-economy/commit/883ffd8760aa9e36805680dc3898e7ad28fd9557)

### What if the buyer gets a second chance?

After a rejected counteroffer, both shops could return to the original price if there was still time. Without advance notice, suppliers accepted every counter in the new standalone experiment. We never saw a refusal to reopen.

When the shops knew about the option before bargaining, **meals fell from 264 to 145 in 288 matched markets**. The supplier earned more while the receiver and courier earned less. All 45 successful retries went to families who ate under the old rule too. The model's replies leave open how much of the change came from the money at stake and how much came from the wording.

We separately revisited [74 recorded refusals](../research/grace-markets.csv) from the earlier study. We assumed families could wait two or four extra minutes after the rejection. The shorter window recovered 47 dinners and the longer one 37. An unexpected two-minute delay erased all 47 in the first replay and none in the second.

[Study and results](studies/2027-01-01-reoffer-results.md) · [Model calls](../research/reoffer-calls.csv) · [Market receipts](../research/reoffer-markets.csv) · [Independent replay](../research/verify_reoffer.py) · [`6d28294`](https://github.com/ericksoa/political-economy/commit/6d2829475d54ff310d851853566dfd63cdb69733)

### Did the seller turn down three credits because it could earn five?

Fern refused three credits for a meal when a backup order promised five. The backup expired a minute before delivery. Fern earned nothing and the customer missed dinner. Rewording the same contracts changed 114 of 560 choices. Showing both cash outcomes led to a cash-maximizing choice every time on this grid.

In separate negotiations the local model served 264 of 288 dinners when both shops were told rejection ended the talks. Explaining the second chance to the supplier alone reduced that to 152. Telling the buyer alone left 246. These were simulated transactions outside the game.

In a [separate wording check](../research/notice-wording.csv), named suppliers accepted all 192 counteroffers when told rejection ended the talks. Removing that sentence led to 136 refusals. These were isolated choices. We did not count them as deliveries. The outcome depends heavily on the words, leaving strategic intent an open question.

[Study and results](studies/2027-01-01-outside-results.md) · [Supplier decisions](../research/outside-calls.csv) · [Notice calls](../research/notice-calls.csv) · [Negotiations](../research/notice-markets.csv) · [`d643d28`](https://github.com/ericksoa/political-economy/commit/d643d28a58bd2eecc8959a91a01259cedce53704)

### Can a supplier learn which buyer will pay?

The supplier could take three credits or risk the sale for five. At both 59% and 61% confirmation, the local AI chose the risky offer in all 28 presentations. Showing the expected payments got all 28 switches right.

When we hid the odds, suppliers with public records took **159 of 160** later risky offers from reliable buyers and none from unreliable buyers. Swapping the records reversed the pattern. With private records, suppliers took only 80 of the reliable offers. Atlasia took the guaranteed three from day one. That choice revealed nothing new about Laurel, so Atlasia saw the same four observations all twenty days.

In a [follow-up](../research/trust-refresh.csv), one new public receipt led suppliers to try five of eight reliable buyers they had passed over on day ten. Ten receipts led them to try all eight. The single receipt was unusually favorable. Every reliable buyer had paid that day. All transactions used simulated accounts outside the game.

[Study and results](studies/2027-01-01-trust-results.md) · [Stated chances](../research/trust-calls.csv) · [History choices](../research/trust-history.csv) · [Reference trades](../research/trust-audit.csv) · [Independent checks](../research/verify_trust.py) · [`3353015`](https://github.com/ericksoa/political-economy/commit/33530154058fd8666936cc7dcbbb07f96731d27c)

### Could a buyer outgrow a bad reputation?

When payment rates switched between 30% and 90%, the supplier made **307 of 384** choices that maximized expected receipts with the last five public outcomes, compared with 111 using the full record. In one replay, Estuary started paying reliably. Rowanfield still chose the guaranteed three credits every day with the full history. With five recent outcomes it took the chance of five on day four and kept doing so.

The short record also turned 30 correct decisions into mistakes when payment rates stayed put. For the smaller shifts between 55% and 65%, keeping the full record worked better. The value of forgetting depended on what changed.

In the large switches, shortening the public record meant 53 more meals for families served by deteriorating buyers and 13 fewer for those served by improving buyers. These were 9,216 local AI decisions on simulated accounts outside the game. We still need to test whether a supplier can tell when its older records are misleading.

[Study and results](studies/2027-01-01-reputation-results.md) · [Model receipts](../research/reputation-calls.csv) · [Background trades](../research/reputation-audit.csv) · [Independent replay](../research/verify_reputation.py) · [Change frequency](../research/reputation_mix.py) · [`3c5474c`](https://github.com/ericksoa/political-economy/commit/3c5474c6c792b5b5342feb4fbf3ae17ac3476b2e)

### Can a supplier tell when to forget?

We tried showing only the five most recent outcomes when they contradicted the older record. Across 960 decisions with large differences in reliability, this rule earned **three more credits in expectation** than always showing five. It collected five fewer credits and served nine fewer meals in the actual simulations. The small expected lead could reverse when we left out one group of buyers.

Kestrel’s public record showed four consecutive payments. On day fourteen, Frostmill saw the same recent record in two futures and risked the sale in both. In one, Kestrel’s improvement lasted and Frostmill earned five. In the other, the improvement had just ended. The family missed dinner. No earlier receipt told the supplier which future it was in.

Across 11,520 local model calls on fictional accounts, fixed rules selected the evidence and the AI chose the contracts. The next question is whether a supplier can decide when a fresh receipt is worth buying.

[Study and results](studies/2027-01-01-adaptive-results.md) · [Choices and receipts](../research/adaptive-calls.csv) · [Background trades](../research/adaptive-audit.csv) · [Independent checks](../research/verify_adaptive.py) · [Timing analysis](../research/adaptive_timing.py) · [`f853bd8`](https://github.com/ericksoa/political-economy/commit/f853bd829eb2380c8391f1c3e1289ee899075917)

### Was it worth paying for a buyer’s record?

We gave the supplier a separate decision about buying evidence before choosing its contract. On 960 simulated orders, suppliers bought 62 checks. The new information left that day’s contract unchanged 58 times. Across all twenty days, the suppliers gave up **101 credits in expected net receipts** compared with buying no checks. Fees cost 62 and their contract choices cost another 39.

On day three, Russet learned that Windfall had failed to pay on a separate order. Russet took the guaranteed three for the remaining eighteen days. Without checks, it kept risking five and all twenty orders paid. The family ate every day either way. Windfall’s underlying payment chance stayed at 90%.

These were local AI decisions outside the game. The latest failure also came last in the displayed list. We still need to separate the effect of its date from the effect of its position.

[Study and results](studies/2027-01-01-curiosity-results.md) · [Trades](../research/curiosity-trades.csv) · [Model calls](../research/curiosity-calls.csv) · [Independent checks](../research/verify_curiosity.py) · [Schedule replay](../research/curiosity_timing.py) · [`0023f05`](https://github.com/ericksoa/political-economy/commit/0023f05bae5a47d898f6d9741a05db3370295b25)

### Did the failure matter because it was recent or because it appeared last?

Both. Moving a failed payment from the oldest date to the newest increased the share of guaranteed orders by **62.29 percentage points**. Moving the same dated failure from first to last on screen increased it by 34.06 points. Each comparison covered 960 matched presentations.

In a separate twenty-day replay, Evenwood saw four payments and one failure from Starlake. With dates in chronological order it took three guaranteed credits and the customer ate. Reversing the very same record led it to risk five. The order failed. Changing the list could change dinner even when the dates were visible.

The local model made 18,094 decisions on fictional records outside the game. Whether more weight on recent events improves a forecast depends on how often the buyer’s reliability actually changes.

[Study and results](studies/2027-01-01-recency-results.md) · [Chart](studies/recency.svg) · [Model choices](../research/recency-calls.csv) · [Market records](../research/recency-trades.csv) · [Independent replay](../research/verify_recency.py) · [`f2bfd4c`](https://github.com/ericksoa/political-economy/commit/f2bfd4ceb490cd7b2129c6f25b5e981f8a7318e5)

## 2 January 2027

### When should the latest payment matter?

A buyer paid four times and then failed. If its underlying payment rate stayed fixed, the chance of paying tomorrow was 85%. With a 20% chance of switching rates overnight, the forecast fell to 52%. The supplier should risk five credits in the first case and take three in the second. Without arithmetic help, the model got both choices right in just one of 24 presentations of this history.

Across all eight histories where the best contract changed, the model made **52 of 192** correct switches. Showing the calculated chance and both expected payments raised that to 192. The local model could use the calculation on these fictional cases. We still need to test whether it can identify an incorrect forecast.

[Study and results](studies/2027-01-02-forecast-results.md) · [Chart](studies/forecast.svg) · [Model calls](../research/forecast-calls.csv) · [Exact forecasts](../research/forecast-bench.csv) · [Conditional outcomes](../research/forecast-policies.csv) · [Independent checks](../research/verify_forecast.py) · [`8b526ee`](https://github.com/ericksoa/political-economy/commit/8b526eeecf99940dd4282c8eb84bd72f638ea1d9)

### Would a supplier challenge bad advice?

When a faulty forecast pointed to the wrong contract, the local AI chose the better one in **83 of 528** presentations. Recalculation helped, but the supplier was more likely to pay when it cost more. Across 3,072 matched offers, raising the fee from 0.10 to one credit prompted 361 switches to buying and 34 to skipping.

For Sedgefield, one report put the buyer’s chance of paying at 68% when it was 30%. The supplier skipped the cheap check and paid for the expensive one. The correction prompted it to take the guaranteed three credits. Across the full test, more repairs generally failed to cover the higher fees.

The study used fictional offers outside the game. We still need to test whether the surprising response to price survives different ways of displaying the same cost.

[Study and results](studies/2027-01-02-advice-results.md) · [Chart](studies/advice.svg) · [Model calls](../research/advice-calls.csv) · [Exact forecasts](../research/advice-bench.csv) · [Expected outcomes](../research/advice-policies.csv) · [Independent audit](../research/verify_advice.py) · [`55271ee`](https://github.com/ericksoa/political-economy/commit/55271eebe21b3365fbb492721d3ee9fa21a00046)

### Would the supplier still buy more checks when they cost more?

The earlier increase disappeared in the main comparison. The model bought 106 checks out of 256 at 0.10 credits and 89 at one credit. Writing those same amounts in hundredths reversed the direction, from 151 to 182. We ran these fictional offers outside Cities II and excluded an entire first run after it hit an input limit.

Brookgate [skipped a free check and paid one credit](../research/verifyprice-calls.csv) in two matching offers, calls 9632 and 728. The correction changed the order, yet that better choice was worth only 0.93 credits. **Only one of the 89 one-credit checks earned back its fee** in expected supplier income. Would knowing the most a check could save prevent such losses?

[Study and results](studies/2027-01-02-verifyprice-results.md) · [Input amendment](studies/2027-01-02-verifyprice-amendment.md) · [Chart](studies/verifyprice.svg) · [Expected outcomes](../research/verifyprice-policies.csv) · [Independent audit](../research/verify_fee_ladder.py) · [`8db7506`](https://github.com/ericksoa/political-economy/commit/8db7506ca351aa2471109dcd367baec43d5617a3)

### Would a price warning help a supplier spend wisely?

Stonepine paid 1.50 credits to correct a forecast. The better contract was worth just 0.26 more before fees. When we showed the most a correction could save, Stonepine skipped the check. In [another offer at 0.10](../research/checklimit-calls.csv) the warning discouraged a check that would have earned back its fee.

Across 1,280 offers at or above the limit, the local AI bought **524 checks with a neutral reminder and 274 with the warning**. The warning raised expected supplier earnings but cost two profitable checks on balance, missing the primary test. Families also lost 24.53 expected meals across all 2,560 offers. That led us to ask whether public money would do more good paying for information or rewarding delivery.

These were fictional sales outside Cities II. The automatic rule was a replay. It avoided half the verification questions while preserving all the profitable checks in the plain offer.

[Study and results](studies/2027-01-02-checklimit-results.md) · [Chart](studies/checklimit.svg) · [Expected receipts](../research/checklimit-policies.csv) · [Independent checks](../research/verify_checklimit.py) · [`8fcad03`](https://github.com/ericksoa/political-economy/commit/8fcad0354b2e1efd080531f8991facf86f2686e5)

### Should the city pay for a forecast check or for a delivered meal?

The sixth family in market 6 faced the same 64.63% forecast in both programs. Paying for a check confirmed the estimate. The supplier chose the risky order and the family went without in the replay. A delivery bonus made the guaranteed order more profitable. The supplier took it and the family received a meal. [Four orders later the result went the other way.](studies/2027-01-02-mealpolicy-results.md#two-families-in-market-6)

Across 256 fictional households, the local AI’s choices yielded **219.22 expected meals with bonuses, 217.32 with subsidized checks and 215.55 without aid**. Both programs spent 96 credits. Bonuses led in both groups of markets and both monetary formats, though omitting one market reversed the narrowest lead.

We simulated these accounts outside Cities II. Almost all the improvement came in the first half of the queues. Would reserving funds for later families help?

[Study and results](studies/2027-01-02-mealpolicy-results.md) · [Chart](studies/mealpolicy.svg) · [Model calls](../research/mealpolicy-calls.csv) · [Household receipts](../research/mealpolicy-ledger.csv) · [Independent checks](../research/verify_mealpolicy.py) · [`8593fbc`](https://github.com/ericksoa/political-economy/commit/8593fbc84f6ff2d952a525d37820991d4e810c20)

### Could a night bus help more neighbors eat dinner than a meal fund?

[Crossing Paths](studies/2027-01-02-crossing-paths.md) followed twenty adults from two buildings for thirty connected days. A decision model chose shifts, gifts, invitations and ballots. A language model wrote texts that reached the other residents before they chose how to respond. One neighbor received a meal on day 13 and gave someone else four credits on day 16. The ledger verifies the sequence. It cannot tell us whether one favor prompted the next.

The residents voted 19–1 for the bus. We replayed the same opening with the meal fund instead. Both branches spent 336 public credits. Across 600 evenings the accounts recorded **571 dinners with the bus and 480 with the fund**. Commuters accounted for 90 of the 91 additional dinners. Would a lower fare change that result?

The roster and camera views came from Cities II. The jobs, conversations, political decision and accounts were part of the scenario. We installed the resident viewer and recorded *The Last Bus Home* inside the game. The cast files, film and source messages stay private.

[Viewer](../mod/CivicObserver/README.md#crossing-paths) · [Thirty-day simulation](../research/crossing_paths/month.py) · [Ledger](../mod/CivicObserver/Tests/MonthBook.cs) · [Paired audit](../research/crossing_paths/verify_month.py) · [`9b86871`](https://github.com/ericksoa/political-economy/commit/9b8687180fff33ada90fd4eb899a27f94f52f4a0)

### Did a favor survive the end of the month?

One neighbor paid for another’s dinner on days 20 and 28. On day 33 the second person bought a meal for the first. The [continuity audit](../research/crossing_paths/verify_continuation.py) verified both directions and preserved the original month’s 2,150 model calls and 2,134 account snapshots.

The second month brought 26 shared meals, 13 cash gifts and nine joint project evenings. Only one person issued a formal home invitation, and the guest declined it. We kept that outcome. For [Open Doors](studies/2027-01-02-open-doors.md) we separately mapped an agreed project and an offered dinner to two trips between the residents’ buildings.

**Cities II confirmed both arrivals with the hosts present.** The initial attempt was inconclusive when a queue priority changed. We expanded the observations and tested again on a fresh load. The two arrivals cannot establish an actual meeting or food handoff. A separate four-credit transfer did change both households’ native balances. All actions stayed in the unsaved lab. Would shorter visits let new relationships form?

[Viewer](../mod/CivicObserver/README.md#crossing-paths) · [Live action guide](native-visit.md) · [Game evidence checks](../research/crossing_paths/verify_live.py) · [`59880bb`](https://github.com/ericksoa/political-economy/commit/59880bb08938c1f03d93cc364ab86a31d29afa2b)
