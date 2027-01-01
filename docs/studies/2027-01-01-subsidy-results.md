# How many extra dinners did twenty public credits buy?

**1 January 2027 UTC · The last credit.** A municipal fund paid shops for 20 verified sales. Only seven of those families missed dinner under the private arrangement. One other family ate privately but went without when the city offered support. **The net gain was six meals, at 3.33 public credits per extra meal.**

In this particular comparison the subsidy fed four more families than a seller discount. **The ranking changed when we showed the receiving shop its cash gain.** Even exchanging the two shop names changed which families ate. The result describes a model and its instructions. It is too sensitive to presentation to support a policy recommendation.

The [frozen study](2027-01-01-subsidy.md) held the previous 288 [warehouse markets](2027-01-01-allocation-results.md) fixed. One local Nemotron 3.5 Decision 8B model made the choices for both shops and the courier using separate prompts. The city budget, payment rules, travel and loans are fictional. The game was closed. The grid reuses two underlying directions and a small number of economic states. The meal counts refer to repeated market configurations. They cannot estimate behavior in a population of distinct real households.

## The three offers

A family has ten minutes to buy a meal. Another shop has one to spare. The ride takes eight minutes. A direct deal arrives at minute nine. A counteroffer would arrive at twelve. Each seller can offer the assigned price or keep the meal. The receiver can accept, counter at one or pass. The seller can reject a counter and the courier can refuse work.

- On **private terms**, the receiver pays three to the seller and two to the courier, then collects five from the family. It breaks even.
- With the **seller discount**, the seller asks two. The receiver clears one on a sale.
- With **municipal support**, the seller asks three. The receiver still prepays five. The treasury adds one to its till only after a verified on-time retail sale. When no money remains, that market uses the same negotiation as the private comparison.

The original checkout served 1,563 of 1,728 possible meals. Of 165 missed dinners, 71 had a spare unit at the other shop and could start a negotiation. Another 94 meals remained at the warehouse, outside these contracts. We shuffled applications once before scoring. Only the treasury balance carries forward. The 20-credit cap was chosen to make the constraint bind if enough offers succeeded.

## Who ate under each arrangement?

The primary comparison uses the original shop names and shows arrival times. Each contract was tested with the same menu order and answer letters for the same family. All sellers offered their assigned price. Receivers bought or passed. Nobody countered. Every courier who received an offer accepted. The [previous pilot](2027-01-01-transfer-results.md) used other terms and wording, so its bargaining rate is not a control for this question.

| Arrangement | Additional sales after first checkout | Total meals | Gained vs private | Lost vs private | Net vs private | Public spend |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Private | 51 | 1,614 | — | — | — | 0 |
| Seller discount | 53 | 1,616 | 10 | 8 | +2 | 0 |
| City, 20-credit cap | 57 | 1,620 | 7 | 1 | +6 | 20 |
| City, 71-credit cap | 67 | 1,630 | 18 | 2 | +16 | 67 |

The city could guarantee payment to the first 22 eligible applications. Twenty sold and two passed. One pass also occurred privately. The other pass accounts for the lost meal. The remaining 49 cases used private terms, yielding another 37 sales. **Thirteen of the grants, or 65%, paid for a sale that also succeeded privately.** All twenty receipts were genuine. Eligibility and additional benefit are different tests.

The seller discount produced ten gains and eight losses despite making a direct purchase cheaper. N2 ate in five private negotiations, one discount negotiation and ten capped municipal negotiations. S2 ate in 46, 52 and 47 respectively. Those totals span 15 opportunities for N2 and 56 for S2. In these replays, the discount's small net gain conceals several changes in who got dinner.

### Four receipts tell different stories

| Market | Family | Private | Discount | City policy | Treasury before → after |
| --- | --- | --- | --- | --- | --- |
| 98 | N2 | Missed | Missed | Ate with a grant | 18 → 17 |
| 125 | S2 | Ate | Ate | Missed | 11 → 11 |
| 161 | S2 | Ate | Ate | Ate with the last grant | 1 → 0 |
| 97 | S2 | Ate | Ate | Ate on private terms | 0 → 0 |

In **market 98**, South received warehouse priority. North passed on the private offer in [calls 1959–1960](../../research/subsidy-calls.csv) and on the cheaper offer in calls 1636–1637. In calls 1005–1007, South quoted three, North accepted and the courier took the job. North started with 14, prepaid five, received five from N2 and collected one from the city. South closed at 18, North at 15 and the courier at two. N2 borrowed eight, paid five, earned six, repaid ten and kept three.

In **market 125**, South accepted the private offer in calls 396–398 but passed with the subsidy available in calls 195–196. S2 had no meal or new loan. The model gave up a profitable sale. The recorded answers establish what happened. They cannot establish why.

In **market 161**, the last public payment went to a family that ate under all three policies. **Market 97**, the [earlier S2 example](2027-01-01-transfer-results.md#follow-family-s2), was the 43rd eligible application. Its city row links back to private calls 173–175. The money was gone, and the family ate anyway.

## Who kept the money?

These figures sum the changes in cash caused by second deliveries, relative to stopping after the first local checkout. The shop profit column includes earnings on the original sales too. Courier pay is an expense for the receiving shop and income for the worker. Counting it again as a public expense would double count it.

| Arrangement | Sending shops | Receiving shops | Couriers | Treasury | Total shop profit |
| --- | ---: | ---: | ---: | ---: | ---: |
| Private | +153 | 0 | +102 | 0 | 4,700 |
| Seller discount | +106 | +53 | +106 | 0 | 4,706 |
| City, cap 20 | +171 | +20 | +114 | −20 | 4,738 |

Compared with private terms, the capped city policy increased seller receipts by 18, receiver earnings by 20 and courier pay by 12. The six extra purchases generated 30 more retail credits. The other 20 came from the treasury. The discount reduced seller receipts by 47 relative to private sales. Its lack of public spending does not make it costless to sellers.

On the original family queues, bank write-offs were 576 in each arm. The capped city branch recorded 16,200 due and 15,624 collected. All remaining claims were written off. Reversing both shops’ lines kept meal totals fixed but moved the gains to households with one starting credit. Bank losses were then 462, 464 and 468 respectively. A grant requires an on-time purchase, independent of how much the bank later collects.

**Fiscal threshold.** To cover the public outlay on dinners alone, each additional dinner would need to be worth at least 20/6, or 3.33 credits, compared with private terms. Against the discount the same outlay bought four more meals, or five credits each. These ratios do not measure taxpayer welfare. We did not levy a tax, value unpaid time or specify a competing use of the fund. A shop gain is not automatically a gain to the community.

## Why the application order matters

Reversing the application queue at cap 20 produced eight net additional dinners. None of the same 20 markets received grants. Seven markets had a sale only in the original queue and nine only in the reversed queue. The total changed by two meals, while sixteen family outcomes changed.

| Maximum spend | Net meals, assigned order | Net meals, reversed order |
| ---: | ---: | ---: |
| 0 | 0 | 0 |
| 5 | +1 | +1 |
| 10 | +1 | +4 |
| 20 | +6 | +8 |
| 40 | +7 | +10 |
| 71 | +16 | +16 |

**One more credit can lose a dinner.** At cap 40, the last grant went to market 199. At cap 41, S2 in market 97 encountered an offer with public support and the receiving shop passed. The unused credit then went to market 213, where the family would have eaten privately. Net additional meals fell from seven to six. The city did not buy a failed delivery. The offer itself changed a choice.

### Exploratory check across all queue orders

After seeing the reversal, we calculated the [exact distribution across uniformly shuffled queues](../../research/subsidy_queue.py) using the existing decisions. This adds no model calls. With funding available for all, the matched cases comprise 18 new sales, 49 sales under either contract, two private-only sales and two misses under both. The first 20 funded successes are drawn from the 67 successes. A private-only sale is lost if it comes before the twentieth funded success. Cases with neither sale cannot change the count.

The expected gain is 20 × 18/67 minus 2 × 20/68, or **4.78 additional meals**. That gives 4.18 credits per expected net meal. In 99.39% of uniformly ordered queues the 20-credit policy gains at least one meal. Increasing the cap from 40 to 41 reduces the meal count in 2.13% of orders. These are exact shares of possible application orders conditional on recorded choices. They do not describe uncertainty across people or models. The calculation was checked against direct enumeration of small queues.

## The ranking changes when the prompt changes

We exchanged North and South only in the text, keeping physical shops and customers fixed. In the cash condition we added one sentence giving the receiving shop its cash changes for buying, countering and passing. This left the feasible actions unchanged.

| Display | Private meals | Discount meals | City meals, cap 20 | City minus private |
| --- | ---: | ---: | ---: | ---: |
| Original names, arrival times | 1,614 | 1,616 | 1,620 | +6 |
| Swapped names, arrival times | 1,585 | 1,579 | 1,601 | +16 |
| Original names, times and cash | 1,563 | 1,631 | 1,583 | +20 |
| Swapped names, times and cash | 1,563 | 1,613 | 1,583 | +20 |

With arrival times alone, swapping names changed the meal outcome in **41 of 71** private negotiations and **65 of 71** discount negotiations. When all city guarantees were funded, six of 71 outcomes changed. With the cash calculation visible, private receivers passed every time at the break-even price and the seller discount served the most meals. The direction of the city effect versus private terms held in all four displays. Its size and the better of the two incentives depended on presentation.

A surprise four-minute road delay eliminated all extra sales in all branches. In the city replay, all 67 accepted trips went late. The grant fund stayed at 20 so every later case still received a guarantee. Couriers kept 134 credits and sending shops 201, leaving receivers down 335. Payment after delivery protected the budget while leaving the risk with the receiving shop.

## Model work and checks

A single RTX 5090 served Nemotron 3.5 Decision 8B NVFP4 over loopback. The cloud-disabled service started and warmed up in 6.211 seconds and stopped after the run. The batch took 60.939 seconds. All 2,291 requests were valid. None were late or retried. The sequential paths used 464 distinct visible prompts. Model service time does not advance the simulated clock.

| Questions | Calls | Input tokens | Sum of service times | Median / p95 |
| --- | ---: | ---: | ---: | ---: |
| 852 original negotiations | 2,226 | 703,488 | 57.796 s | 26 / 28 ms |
| 24 repeat negotiations | 65 | 20,340 | 1.676 s | 26 / 27 ms |
| Total | 2,291 | 723,828 | 59.472 s | 26 / 28 ms |

The scorer returned bounded choices with zero generated tokens. All 24 repeated negotiations matched, including all 65 repeated actions and score vectors. Across originals and repeats we recorded 876 seller calls, 876 buyer calls and 539 job calls. No counteroffer reached a second seller call. This is repeatability for identical inputs, even though changing the shop names could reverse the sale.

The Windows client executable had SHA-256 `0a514c25c491d67d2836d39bac12eb936db3b02d51a383eef82df6fcda8481cb`. The original reply file had SHA-256 `18faefecd28f69bef3ca76727252aa723ed918f45641c7a2ab75454f309fe88a`. The [protocol](2027-01-01-subsidy.md) records the input digest and runtime settings.

## Reproduce the comparison

Run from the repository root with Python 3. The replay requires no model service, game or third-party packages. Market 97 follows S2. The last market example gives the treasury enough money for every eligible trade.

```sh
python3 -B research/subsidy.py
python3 -B research/subsidy_design.py --test
python3 -B research/subsidy_design.py
python3 -B research/subsidy_results.py --test
python3 -B research/subsidy_results.py --check research/subsidy-markets.csv
python3 -B research/subsidy_results.py --market 97
python3 -B research/subsidy_results.py --market 97 --budget 71
python3 -B research/subsidy_queue.py
```

- The [study code and protocol](https://github.com/ericksoa/political-economy/commit/f2070cd0d2563fc14b3a09f2b4df2112e281f690) were frozen before scoring. The [plan](2027-01-01-subsidy.md) specifies menu assignment, random seeds and the budget rule. The [schedule](../../research/subsidy_design.py) reconstructs every prompt and checks which actor should answer next. A skipped slot means the previous actor ended or redirected the negotiation.
- The [model calls](../../research/subsidy-calls.csv) identify each instruction by hash. Within a market the three policies share the same order of actions and assignment of letters. The [market records](../../research/subsidy-markets.csv) contain 288 markets × three policies × two name assignments × two displays, a total of 3,456 rows. Select `names=original` and `display=arrival` for the primary comparison. Use `position` to follow the treasury. `episode` is zero when there was no spare shop unit. `change` compares with the matching private result.
- The `policy` column identifies the scenario. The `terms` column identifies the contract actually offered. When the city runs out of money a city row uses the matched private negotiation and links to the same calls. It incurs no second inference charge. The 71-credit comparison and other sensitivities are reconstructed from the calls. Each [settlement](../../research/subsidy.py) is checked against the [independent verifier](../../research/verify_subsidy.py).
- Before scoring we reconciled 6,912 scripted markets and rejected 34 corrupted settlements or budget sequences and 32 damaged call logs. We tested an interrupted negotiation at each of the four stages. We also checked the full-budget and empty-budget cases and the case where every subsidized family would have eaten anyway. The original schedule, exported calls, market records and report reproduced byte for byte from the frozen code and the local reply file.

## Next experiment

Do the funding effects survive when an address is only an address? Start with the same eight-minute ride. Compare named shops with anonymous roles, exchange the labels and use fresh combinations of prices, travel times and courier wages. Include deals that are genuinely profitable, break even or lose money. Hold one menu and payment rule fixed while changing one economic fact. Then hold the economics fixed and change only the identifiers. Compare both against a transparent cash-maximizing rule, including explicit handling of ties.

Measure how often a name change reverses a profitable purchase before giving this evidence to a simulated city council. A policy ranking that depends more on names than on costs should stay an engineering finding.
