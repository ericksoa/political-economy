# Civic Observer

**Who gets the gains when a city becomes more productive?** Civic Observer is a personal research project that uses Cities: Skylines II as a place to follow a resident, inspect a payment and experiment with political and economic institutions.

Todd Martin asked for 44 to write a demand forecast. The firm agreed. He turned it down. Three other residents completed reports for 36 each. The interesting question is whether Todd’s choice reflects his circumstances, the way the question was asked, or ordinary model variation.

[Follow the project’s history](docs/history.md) from the first paper factory to live city experiments, including failed predictions and the evidence behind each change.

## Open Doors

On day 20, a neighbor covered someone else’s dinner. On day 28, they did it again. On day 33 the recipient bought dinner for the original giver.

[The second month](docs/studies/2027-01-02-open-doors.md) continues all 20 residents’ accounts, conversations and relationships. The cast shared 26 more dinners, exchanged 13 cash gifts and made time for nine joint projects. They sent 356 messages, all between people who had already talked in month one.

In a separate live lab session, **Cities II routed two residents to their neighbors’ buildings**. In both cases the traveler and host were present at arrival. A four-credit gift also changed the two actual game balances. The [action guide](docs/native-visit.md) explains the evidence and the limits. These are individually confirmed enactments in the lab. Watching the [60-day timeline](mod/CivicObserver/README.md#crossing-paths) or either private film cannot change the city.

## The Last Bus Home

Two neighbors go for a walk instead of working late. By the following evening neither has enough for dinner. One eventually sends four credits to the other. Three days later four credits go back the other way.

[Crossing Paths](docs/studies/2027-01-02-crossing-paths.md) follows the same 20 residents for 30 days. A decision model chooses shifts, votes and favors. A separate language model writes the messages that neighbors actually receive. Their relationships and account balances carry into tomorrow. The [in-game viewer](mod/CivicObserver/README.md#crossing-paths) follows one person or the ensemble, with a shorter film cut drawn from the recorded messages.

On day three the residents voted 19–1 to keep the night bus. The city spent 336 credits. We replayed the same opening with the rejected meal fund instead. Across 600 evenings, the bus branch recorded **571 dinners** and the meal fund **480**. Commuters accounted for 90 of the 91 extra dinners. That result depends on the assumed fare, wages and aid rules.

Cities II supplied the roster, homes and camera views. Civic Observer simulated the month, including the relationships, side jobs and public accounts. This was one fictional comparison. The [code and audit](research/crossing_paths/verify_month.py) are public. The game capture and individual conversations stay private.

## Should the city pay for better forecasts or for meals that arrive?

In the sixth household’s order, the forecast was already right. The city spent a credit to double-check it, the supplier took the risk and the meal never arrived. With the same credit offered as a delivery bonus, the supplier chose the guarantee. The family received its meal. [Four places later, another family lost out.](docs/studies/2027-01-02-mealpolicy-results.md#two-families-in-market-6)

Across the first 256 fictional households, the same 96 public credits bought **3.67 extra expected meals with bonuses** and **1.77 with subsidized checks**. Bonuses led in a second set of markets and in both ways of writing the prices. Almost the entire benefit went to families in the first half of each queue.

![Additional expected meals under delivery bonuses and forecast checks in four matched comparisons](docs/studies/mealpolicy.svg)

[Read the study](docs/studies/2027-01-02-mealpolicy-results.md) or run `python3 -B research/mealpolicy_results.py --market 6 --order 6 --prompts`. These are local model choices and simulated accounts outside Cities II. [A proposed follow-up tests whether reserving funds for later families improves access.](docs/studies/2027-01-02-mealpolicy-results.md#next-experiment)

## When saving money costs a meal

A shop could pay one credit to check a forecast. We told it that even a perfect correction could save at most 0.90. It skipped the check. The shop came out ahead, but the family’s chance of receiving its meal **fell from 100% to 52%**.

[Across 2,560 matched offers](docs/studies/2027-01-02-checklimit-results.md), showing that limit cut purchases that could never pay off from 524 to 274 compared with a neutral reminder. Suppliers earned 392.43 more expected credits. Families received 24.53 fewer expected meals. **The intervention missed our test** because it also lost two profitable checks on balance.

![Verification choices, income and meals with plain wording, a neutral sentence, a stated limit and an automatic rule](docs/studies/checklimit.svg)

[Follow Stonepine’s order](docs/studies/2027-01-02-checklimit-results.md#a-meal-at-stonepine) or run `python3 -B research/checklimit_results.py --block 1 --process switch --price 100 --menu 10 --unit hundredths --prompts`. These are local AI decisions on fictional orders outside Cities II. The [follow-up study](docs/studies/2027-01-02-mealpolicy-results.md) compares spending on forecasts and deliveries.

## Is one credit the same as 100 hundredths?

A supplier can pay to double-check a forecast before selling its last meal. Raise the price of checking from 0.10 credits to one credit and the AI bought **106 checks, then 89**, out of 256 offers at each price. Write the same amounts in hundredths and purchases went the other way, **from 151 to 182**.

[We tested eight ways of showing the prices](docs/studies/2027-01-02-verifyprice-results.md). Four produced an increase and four a decrease. In the main comparison, 38 of the 89 one-credit checks corrected a bad choice. **Only one earned back its fee** in expected supplier income. These were local model decisions on fictional offers outside Cities II.

![How often the supplier paid for verification at six prices under eight displays](docs/studies/verifyprice.svg)

[Follow Greenmoor’s last sale](docs/studies/2027-01-02-verifyprice-results.md#one-sale-at-greenmoor) or run `python3 -B research/verifyprice_results.py --block 7 --prompts` and repeat with `--unit hundredths`. The [follow-up](docs/studies/2027-01-02-checklimit-results.md) tested a warning about the most a check could save.

## Would an AI supplier challenge bad advice?

The supplier saw six receipts and knew the market rule. When a faulty forecast favored the worse contract, it chose correctly in **83 of 528** matched cases. On those same cases it got 369 right without a report and 521 right with an accurate one.

A second opinion helped, but the price response surprised us. Raising the fee from 0.10 to one credit prompted 361 switches from skipping to buying and only 34 in the opposite direction across 3,072 matched questions. [Read the study](docs/studies/2027-01-02-advice-results.md) to see when correcting a bad choice actually covered the fee.

![How accurate advice, misleading advice and paid checks affected contract choices](docs/studies/advice.svg)

Run `python3 -B research/advice_results.py --block 1 --process fixed --history FFFFPP --source other --prompts` to inspect one price reversal. These local model choices used fictional accounts outside Cities II. The [six-price follow-up](docs/studies/2027-01-02-verifyprice-results.md) found that the direction depended on how the amounts were shown.

## When should a failed payment change your mind?

A buyer paid four times, then missed a payment. If its underlying reliability stays fixed, its chance of paying tomorrow is **85.23%**. If its rate can switch overnight, that chance is **52.16%** under our second market rule. The supplier should risk five credits in the first market and take three guaranteed credits in the second.

We gave the model the same five receipts in both markets and explained the rules. Across the cases where the best contract changed, it made **52 of 192** correct switches unaided. Showing the calculated odds and both expected payments raised that to **192 of 192**. The [forecast study](docs/studies/2027-01-02-forecast-results.md) also traces the cost of buying evidence and the effects on meals, courier pay and shop profit.

![Calculated probability of payment on day six and the model’s choices after a single failure](docs/studies/forecast.svg)

Run `python3 -B research/forecast_results.py --history PPPPF --prompts` to inspect the questions. These were local model choices on fictional records. The economic figures are expectations per 1,000 offers. The [follow-up](docs/studies/2027-01-02-advice-results.md) tests how the supplier reacts to an inaccurate calculation.

## Was the failure recent, or just last on the list?

A supplier saw four successful payments and one failure. The failure happened yesterday. Put it first and the supplier chose the guaranteed sale **20 times out of 192**. Put the same entry last and it chose the guarantee **190 times out of 192**.

[We varied dates and list positions independently](docs/studies/2027-01-01-recency-results.md). Across 960 matched comparisons each, making the failure newer raised the guarantee rate by 62.29 percentage points. Moving a fixed failure to the end raised it by 34.06 points. The date mattered more. The order of the list still changed who ate.

![How the date and position of one failed payment affect contract choices and purchases of evidence](docs/studies/recency.svg)

In a separate twenty-day market with local AI decisions and fictional accounts outside the game, reversing both lists changed 83 of 960 contracts. Families gained seventeen meals and lost eleven on other days. [Follow one missed dinner](docs/studies/2027-01-01-recency-results.md#who-got-dinner) or run `python3 -B research/recency_results.py --block 4 --path down --arm contract_reverse`. The [follow-up experiment](docs/studies/2027-01-02-forecast-results.md) tests when a recent failure should change a forecast.

## Would you pay for one more piece of evidence?

Russet saw five straight payments from Windfall, then spent one credit to check a separate order. That order had failed. For the next eighteen days Russet chose a guaranteed three credits. Each safe sale left it with the same evidence, even though Windfall’s chance of paying stayed at 90%.

In [The price of curiosity](docs/studies/2027-01-01-curiosity-results.md), we gave AI suppliers a budget and asked them to buy or skip a receipt before selecting a contract. Across 960 orders in the main comparison, suppliers bought 62 checks. Only four changed that day’s choice. **Expected net receipts fell by 101 credits** compared with no checks. Fees cost 62 and the resulting contract choices cost another 39 over twenty days. Families received one additional meal.

In isolated questions, 255 of 256 decisions to buy came when a receipt could change the contract. Why did so few purchases help in the simulation? [Follow Windfall and Poplar](docs/studies/2027-01-01-curiosity-results.md#follow-the-money) or run `python3 -B research/curiosity_results.py --block 3 --path high --arm agent --prompts`. All transactions used fictional accounts outside Cities II. The [dated evidence study](docs/studies/2027-01-01-recency-results.md) separates when the failure happened from where it appeared in the list.

## When should a supplier forget?

Alderwick became a reliable buyer on day seven. Its supplier finally trusted it on day eleven. In one future the recovery lasted. In another it had ended that morning. [Both buyers looked identical to the supplier](docs/studies/2027-01-01-adaptive-results.md#follow-alderwick-through-three-futures), and both paid. Seeing a successful sale told us little about whether the choice was sound.

We tested a rule that shows the latest five outcomes when they contradict the older record. A local AI chose each contract in a fictional market outside Cities II. Across 960 decisions with large differences in reliability, adaptive memory earned **112.50 more expected credits than full history and just three more than always showing five**. That small lead depended on which buyers we included. In actual payments, always showing five earned five more credits and delivered nine more meals.

[Read the findings](docs/studies/2027-01-01-adaptive-results.md) or replay Alderwick with `python3 -B research/adaptive_results.py --block 1 --path boost --arm adaptive --prompts`. Change `boost` to `up` to see a lasting recovery. In the [next experiment](docs/studies/2027-01-01-curiosity-results.md) the model chose whether to buy evidence.

## Can a buyer recover from a bad reputation?

Estuary paid for one of its first twelve orders. Then it paid for fifteen straight. With the full public record, its supplier still took three guaranteed credits every day. With only the latest five outcomes, the supplier risked the sale for five credits on day four and kept doing so.

In the [reputation experiment](docs/studies/2027-01-01-reputation-results.md), showing five recent trades helped when payment rates switched between 30% and 90%. Suppliers chose the higher expected payment **307 times in 384 decisions**, up from 111 with the full record. The shorter record cost 30 correct decisions when rates stayed put. For smaller shifts between 55% and 65%, the full record worked better.

The shorter public record also delivered 40 extra meals after large switches. [Who ate?](docs/studies/2027-01-01-reputation-results.md#whose-dinner-changed) Families served by deteriorating buyers received 53 more meals, while families served by improving buyers received 13 fewer. These were local AI choices on fictional accounts outside Cities II.

Run `python3 -B research/reputation_results.py --block 4 --path up --arm recent` to follow Estuary. Try `python3 -B research/reputation_mix.py --share 0.10` to see what happens if only one buyer in ten changes. The [adaptive memory experiment](docs/studies/2027-01-01-adaptive-results.md) tests when older records become misleading.

## Can a supplier learn who will pay?

Laurel paid three times in four tries. Atlasia could take three guaranteed credits or risk the sale for five from Laurel. It took the guarantee for twenty days straight. Each time, it learned nothing about Laurel. In a replay with access to an independent record of Laurel’s other trades, Atlasia took the risk on day twenty and collected five.

In our [study of trust and risk](docs/studies/2027-01-01-trust-results.md), suppliers with public records chose the higher expected payment **319 times in 320 decisions** over the last ten days. With their own records alone, they did so 240 times. Across all twenty days, public records earned suppliers 452 more credits than having no records, while families missed 32 more meals. A simple counting rule matched or beat the AI on both kinds of records.

When we gave the model the odds directly, it chose the risky five at both 59% and 61% in all 28 presentations. Showing the expected payments of 2.95 and 3.05 made it switch at the right point every time. These were local model decisions on simulated accounts outside the game. The two hidden payment rates were fixed at 30% and 90%.

Run `python3 -B research/trust_trace.py --block 11 --arm own --day 20 --prompts` and change `own` to `public` to see what Atlasia knew. The [follow-up study](docs/studies/2027-01-01-reputation-results.md) tests recovery and the price of fresh evidence.

## Was the supplier holding out for a better offer?

Fern can take three credits now or refuse and collect five if a backup order arrives by its deadline. In the [supplier experiment](docs/studies/2027-01-01-outside-results.md), the AI refused three in **all 28 presentations**, even when the five-credit order expired a minute before delivery. Rephrasing the same expired deal cut refusals to four. Across the wider test, that rewrite led to more mistakes.

In [separate negotiations](docs/studies/2027-01-01-outside-results.md#second-test--which-shop-received-the-notice), the family’s chances depended on which shop heard about a second chance. Across 288 markets the shops served 264 meals with neither told, 152 with only the supplier told, 246 with only the buyer told and 145 with both told. But “neither” included a sentence saying rejection ended the talks. [Removing that sentence](docs/studies/2027-01-01-outside-results.md#what-if-the-prompt-says-nothing) changed 136 of 192 named supplier answers in an isolated test. The evidence leaves the supplier’s motive open.

Run `python3 -B research/outside_trace.py offer` to inspect the cash flows or `python3 -B research/outside_trace.py notice` to follow the four negotiations. The decisions ran locally and the accounts were simulated outside the game. The [risk experiment](docs/studies/2027-01-01-trust-results.md#did-the-model-find-the-threshold) tests when an uncertain five-credit offer should beat a guaranteed three.

## Can a second chance cost a family dinner?

Fern offered a spare meal for four credits. Copper countered at one. Fern accepted and the family ate. When both shops knew Fern could restore the original price after a refusal, Fern rejected the same counter. Copper walked away.

In the [second-chance experiment](docs/studies/2027-01-01-reoffer-results.md), announcing the option cut dinners from **264 to 145 across 288 matched markets**. The supplier earned more, the buyer earned less and couriers lost 119 jobs. All 45 sales that used the new option went to families who also ate under the old rule.

With no advance notice, suppliers accepted every counter, so the unexpected retry never came up. In a [separate test](docs/studies/2027-01-01-reoffer-results.md#could-a-longer-wait-recover-an-earlier-refusal) we reopened 74 earlier refusals and assumed customers could wait longer. Adding two minutes recovered 47 dinners. A two-minute road delay erased all 47. The model made the shop and courier choices. The clock, customer wait and payments were simulated outside the game.

Run `python3 -B research/reoffer_results.py --case 1` to follow Fern and Copper, or try `--case 7` to see a retry that succeeds. The [supplier study](docs/studies/2027-01-01-outside-results.md) tests how the terms and the wording each influence refusals.

## Did a second opinion help the shop?

The buyer had three options for getting dinner to a family. With Willow supplying Jasper, the model wanted to bargain. With the signs exchanged, it wanted to pass. **Averaging the two sets of scores led to a third choice.** The shop bought directly, dinner arrived on time and the shop earned one credit.

Across [768 fresh decisions per method](docs/studies/2027-01-01-pairing-results.md), averaging two calls cut forgone profit from 262 credits to 208. One call with just the roles *Supplier* and *Receiver* did better at 184. Both methods stopped the same pair of signs from changing a profitable sale. Pairing nearly doubled median service time to 51 milliseconds.

Then we [let the other parties refuse](docs/studies/2027-01-01-pairing-results.md#second-test--would-the-other-parties-agree). Changing only the buyer's view to role labels raised total buyer profit from 18 to 28 credits in 288 matched negotiations. Families ate **24 fewer meals** and couriers earned 92 fewer credits. These were local model decisions with simulated payments, outside the game.

Run `python3 -B research/pairing_receipt.py --case 1 --pair Willow --mapping cba` for the scores and `python3 -B research/bargain_trace.py` for the negotiation. The [follow-up](docs/studies/2027-01-01-reoffer-results.md) tests whether the original price should remain available.

## Would the shop still buy if we changed its name?

Lemon offers a meal to Coral. Buying it and paying the courier earns Coral one credit. The AI buys. Exchange the signs, keep the deal identical, and the AI passes. Both decisions repeated exactly.

In the [shop identity experiment](docs/studies/2027-01-01-identity-results.md), changing only the names changed **10 of 16 purchases** on the starting deal. When higher prices, wages or travel times turned the same profit into a loss, the shop correctly switched from buying to passing in **49 of 96 comparisons**. Across all profitable offers the names changed 36 of 192 sales. Showing the cash calculation removed those 36 reversals, but the buyer still took losing deals.

We also [reran the city fund](docs/studies/2027-01-01-identity-results.md#did-hiding-the-names-stabilize-the-funding-result). With arrival times shown, twenty credits bought six extra dinners under the original shop names, sixteen with the names exchanged and one using roles alone. This sensitivity limits what we can infer about actual policy.

Run `python3 -B research/identity_receipt.py --pair Lemon --prompts` to [inspect the three answers](research/identity_receipt.py) with no model or game running. The [paired-choice study](docs/studies/2027-01-01-pairing-results.md) tests two ways of reducing that sensitivity.

## How many dinners did twenty public credits buy?

The city paid a shop one credit each time it got food to a waiting family before closing. Twenty receipts passed the checks. **How many families would have eaten anyway?**

In the [funding experiment](docs/studies/2027-01-01-subsidy-results.md), 13 paid sales also went through privately. Seven families gained dinner and one lost it, for **six extra meals on balance** across 288 fictional markets. Having the seller cut its price by one added two meals without spending public money.

The model’s choices depended heavily on the wording. Swapping only the two shop names changed the sale outcome in 65 of 71 discount negotiations. Showing the receiving shop its cash gain changed which policy served the most meals. These local AI choices and simulated transactions leave the real policy question open.

Run `python3 -B research/subsidy_results.py --market 98` to follow a dinner the city payment helped secure. Try `--market 125` to see a sale that went through only without the city offer. The [follow-up](docs/studies/2027-01-01-identity-results.md) separates the shop names from the deal.

## Can the courier make it in time?

S2 is still waiting at the empty shop. Across town North has a meal to spare. Its manager asks three credits. South offers one. North agrees. A courier takes the job for two. The bargaining takes four minutes and the ride takes six. **Dinner arrives at minute ten, the last moment S2 can buy it.**

In [71 negotiations](docs/studies/2027-01-01-transfer-results.md), Nemotron Decision 8B made the choices for both shops and the courier. The deals recovered all 71 meals stranded at shops. Another 94 meals stayed in the warehouse. The decisions ran locally, with fictional payments and travel times outside the game.

When the ride took eight minutes, bargaining could no longer work. In a [separate test](docs/studies/2027-01-01-transfer-results.md#would-showing-arrival-times-change-the-offer), showing arrival times cut counteroffers from 72 to three. Adding a line showing that buying directly and walking away both broke even led the shop to pass all 72 times. Only buying could feed the family.

Run `python3 -B research/transfer_results.py --episode 63` to [follow the contract](research/transfer_results.py), including what happens when the courier arrives late. The [funding study](docs/studies/2027-01-01-subsidy-results.md) follows the deal through the city’s accounts.

## Who gets the last meal?

Two shopkeepers, six families and six meals. Both shops ordered four. The first received four and sold three. The second received two, sold both and had to turn **family S2** away. Across town, a meal sat unsold.

In the [shared warehouse experiment](docs/studies/2027-01-01-allocation-results.md), both orders maximized the shop’s expected profit on the busy forecast. We replayed the same Nemotron Decision orders under two delivery rules. With three families at each shop, splitting stock evenly served **71 more meals across 288 comparisons**. With four families at North and two at South, the same rule served **41 fewer meals**. This was a standalone model experiment on fictional accounts.

Run `python3 -B research/allocation_receipt.py` to [follow the payments](research/allocation_receipt.py). Try `--north 4` to see the reversal or `--reverse` to change who reaches the counter first. The [courier study](docs/studies/2027-01-01-transfer-results.md) starts from those same orders.

## Can a city think too much?

A buyer who double-checks a loan might avoid a debt. If a thousand shoppers all pause to reconsider, the last family in line might miss dinner. **When does giving each person more time to think make the city better off?**

Our [new research program](docs/deliberation.md) proposes five versions of the same city. Residents choose quickly, follow a still-valid habit, deliberate every time, reserve extra thought for unfamiliar decisions, or live among neighbors who use different strategies. Start them with the same resources. Cut four of six deliveries to one district and count missed meals over eight days. Repeat with the clock waiting for answers to separate changes in behavior from delays.

In the [first experiment](docs/studies/2027-01-01-effort-results.md), giving Qwen3 1.7B a larger reasoning budget reduced fully repaid meals from 13 to 7 in 24 opportunities. But reversing the menu changed 11 of 12 choices at the shorter limit. What would happen if we tested **every possible order**?

The [follow-up on four new budgets](docs/studies/2027-01-01-order-results.md) repeated the decline overall. Qwen bought a meal and repaid in full **27 times out of 48 with a 32-token reasoning limit and 18 times at 256**. Five menu orders got worse and one improved. Defaults fell, too. In 14 matched cases the buyer switched from buying to waiting.

In a separate test, **Nemotron Decision 8B** saw either a stock code or the price plus fee in the same space. Showing the total raised fully repaid meals from **1,281 to 1,723 of 1,728**. Those are repeated presentations of the same eight profiles. Even a change in the order of the legal answer keys could [turn a purchase into a wait](docs/studies/2027-01-01-order-results.md#a-loan-that-changes-when-the-response-format-changes).

Run `python3 -B research/verify_order.py --test` and `python3 -B research/order_results.py --test --detail` to replay the records offline. In the [warehouse comparison](docs/studies/2027-01-01-allocation-results.md#did-more-reasoning-help-the-shops), more reasoning at the shops added 14 meals under first-come delivery. Two of six menu orders still showed a decline.

## What works today

The Windows mod runs alongside the game with local inference. The largest live neighborhood reported here began with **20 households and 30 residents** in an 8,200-person city. Five million is a research target. A native citizen, an active AI decision-maker and a person visible on screen are different counts.

| Milestone | Evidence from separate runs | Where the evidence stops |
| --- | --- | --- |
| [Follow one citizen](docs/resident-trial.md) | Track a pin through changes of selection, travel, home, work and balances. | Location gaps remain visible. Identity resets on reload. |
| [Change a shopping decision](docs/live-household.md) | One order waited an update before a household debit of 1,243 and a matching store credit. | The shopping counter differed by one. Price and units delivered remain uncertain. |
| [Organize a building](docs/building-society.md) | 17 families voted 13–4 to protect reserves, then 9–7 with one abstention. | Different votes coexisted with nine identical checkout decisions. |
| [Elect a representative](docs/neighborhood.md) | Two terms moved 120 in game cash through grants and survey wages. | These are mod-created institutions and side jobs. |
| [Negotiate with employers](docs/labor-market.md) | Two companies paid 252 for seven reports across two terms. | Reordering equal offers reversed all six early test choices. This is a research prototype. |
| [Own and automate a reporting firm](docs/production.md) | Smeltingmore kept output at two reports. One came from a machine. Jeremy took work elsewhere and still received his dividend. | These are added report contracts. No native production change or layoff was established. |

### Does the cheapest loan have the smallest fee?

The [financing experiment](docs/studies/2027-01-01-financing-results.md) looked like a clean success. Buyers switched from the six-credit meal to the eight-credit meal **in all 36 comparisons** when financing made it cheaper overall. A shortcut could explain that result. The smallest fee also led to the lowest total whenever the totals differed and the fees were unequal.

In a separate check, dinner at five plus a fee of four cost less than dinner at eight plus three. With ten credits available, the buyer chose the unaffordable meal **32 times out of 36**. Showing the total cost and cash before collection together reduced those defaults to zero. The test used six matched configurations under six menu orders. The two calculations still need to be tested separately.

[Open Financing in the paused lab](mod/CivicObserver/README.md#financing-a-meal) for the first study. Run `python3 -B research/fee_cross.py --test` to inspect the follow-up without a game or model.

### Can a buyer tell which meal it can repay?

In the [financial judgment experiment](docs/studies/2027-01-01-judgment-results.md), Nemotron correctly classified both shops in **14 of 36 profiles**. A constant answer gets 12 right. Showing cash before collection corrected 27 individual errors and introduced 25 new ones.

The household made its purchase without seeing the factual answers. When neither loan could be repaid, increasing the cost of skipping a meal from one wellbeing point to ten changed 21 of 24 decisions from waiting to buying. The cost is a fictional rule. The experiment tells us how the model responds to it, while the buyer’s reasoning and human preferences remain unknown.

[Open Judgment in the paused lab](mod/CivicObserver/README.md#financial-judgment) or run `python3 -B research/judgment_results.py --detail` to follow each choice through the next paycheck.

### Did knowing the next paycheck change the decision?

In the [repayment experiment](docs/studies/2027-01-01-capacity-results.md), Nemotron accepted **all 16 loans when every purchase left a shortfall and all 16 when every purchase was covered**. With the arithmetic shown, higher pay raised the mean score for borrowing from 0.8785 to 0.9548. We still need to distinguish misunderstanding a debt from choosing to eat despite it.

When future pay was uncertain, changing the labels from “take” and “wait” to “a” and “b” delayed one household’s meal by two days. It later earned 16 and repaid nine in both versions. Only three of five simulated market settings offered a funded choice between two shops.

[Open Capacity in the paused lab](mod/CivicObserver/README.md#repayment-capacity) for the baseline. Run `python3 -B research/capacity_probes.py --detail` for the guaranteed-wage questions and `python3 -B research/capacity_results.py --detail` for jobs, purchases and loan collections.

### Should a buyer decide whether to borrow first?

In the [linked decision experiment](docs/studies/2026-12-31-sequence-results.md), a buyer could answer one question about a meal or decide whether to borrow before choosing a shop. Using the Short wording, both versions chose the cheaper seller on **all 190 purchases they had in common**. The second format turned two waits into purchases. Median service time per opportunity doubled from 27 to 54 milliseconds.

The model accepted every one of 2,304 controlled two-step offers, including the most expensive loans. In the fictional markets a household sometimes ate earlier without eating more. The joint decision remains the default.

[Open Steps in the paused city](mod/CivicObserver/README.md#linked-borrowing-and-store-decisions) or run `python3 -B research/sequence_probes.py` for the matched choices and `python3 -B research/sequence_results.py --detail` for jobs, prices and payments.

### Can a buyer follow the lower price?

In the [price-choice experiment](docs/studies/2026-12-31-price-results.md), two stores guaranteed identical rations for six or eight credits. With the short loan description and an explicit decision to buy, the model found the cheaper store in **all eight variations of each of four eligible histories**. Short failed a separate test of fee sensitivity. In the markets it waited on all five funded offers with two different prices.

The menu also mattered without credit. In a scripted cash test showing prices alone, the model never chose to wait. Removing that unused option still changed 22 of 192 decisions from the expensive store to the cheaper one. We kept the defaults unchanged.

[Open Prices in the paused lab](mod/CivicObserver/README.md#prices-and-purchase-decisions) or run `python3 -B research/price_probes.py` to compare identical offers and `python3 -B research/price_results.py --detail` for the purchases that actually settled in the fictional market.

### Would a family take the same loan if we changed the wording?

In the [loan framing experiment](docs/studies/2026-12-31-framing-results.md), the local model accepted **4 of 25 offers under the Banking description and all 25 under the Debt description**. Each offer advanced eight credits, with nine due next term. In a follow-up on the same examples, moving the explanation of borrowing into each store action changed 71 of 100 comparisons from waiting to borrowing. Moving the fee and total due had a much smaller effect.

Only the Banking description passed the original pilot screen for fee response, repetition and menu order. Even there, rotating the choices changed three answers. In the main market, Home 1 borrowed and ate immediately under Debt but finished with two meals and a loan still due. Under Banking, it waited, later found a job and finished with four meals and no debt.

[Open Framing in the paused lab](mod/CivicObserver/README.md#loan-framing) or run `python3 -B research/framing_probes.py` to inspect the matched comparisons and `python3 -B research/framing_results.py` to trace simulated outcomes. The wording tests measure the model’s choices. Human borrowing behavior remains unverified.

### Did smaller loans help families eat without borrowing again?

In the [household debt experiment](docs/studies/2026-12-31-debt-results.md), families bought **17 meals either way** in the main setting. Lending only the shortfall gave Home 3 one more meal and Home 4 one fewer. Across five settings, meals rose from 98 to 110 in total, and the number of households borrowing in consecutive terms rose from eight to 13 out of 20 setting-household pairs.

**How the loan was explained mattered.** In an exploratory check of 30 identical offers, the model accepted all 30 under the new description and 11 under the older Banking description. These simulated decisions cannot establish that people would borrow the same way.

[Open Debt in the paused lab](mod/CivicObserver/README.md#household-debt) or run `python3 -B research/debt_results.py --detail` to trace [purchases](research/debt-days.csv) through [employment and repayment](research/debt-workers.csv). Run `python3 -B research/debt_wording.py` to inspect the additional wording check.

### Did getting the bank’s money back help families eat?

In the [banking experiment](docs/studies/2026-12-31-banking-results.md), collecting after the shop's savings returned recovered **all 54 credits lent** across five settings. Collecting just before release recovered eight. In four settings North changed a price or order before collection. Over 24 days, household purchases fell in three settings, rose in one and stayed level in one.

An eight-credit lending floor protected the bank's capacity to offer a household loan. In the only setting where it blocked the business loan, families received 11 offers over the next seven days and declined all of them. The warehouse absorbed a 17-credit loss.

[Open Banking in the paused lab](mod/CivicObserver/README.md#banking-rules-and-creditor-rights) or run `python3 -B research/banking_results.py` to compare [settlements](research/banking-bridges.csv). Use `python3 -B research/banking_access.py --detail` to follow household credit, refusals and shortages in the fictional market.

### Did helping a shop borrow leave less credit for families?

The [credit experiment](docs/studies/2026-12-31-credit-market-results.md) starts with a signed supply contract. After checkout, North gets a surprise storage bill. Compared with enforcement, waiving suspension brought North **one to five extra rations** on days 2–8 in all five settings. Over the three eight-day terms, households bought more meals in two settings, fewer in two and the same number in one.

North accepted every bridge loan. Across the five settings the bank advanced 54 credits, recovered eight and lost 46 in principal. In one setting the bank had seven credits left at Home 3's turn, one short of the fixed eight-credit loan. In the waiver comparison Home 3 could borrow on four days and declined each time. The records let us distinguish the opportunity to buy from the purchase.

[Open Credit in the paused lab](mod/CivicObserver/README.md#credit-and-supplier-suspensions) or run `python3 -B research/credit_results.py` for the [bridge ledger](research/credit-market-bridges.csv) and `python3 -B research/credit_access.py --detail` for the [household decisions](research/credit-market-days.csv). The accounts are fictional.

### Could one sale keep a shop from defaulting?

In the [working capital experiment](docs/studies/2026-12-31-liquidity-results.md), North had 10 credits to spend and owed the warehouse 16. Selling one ration for eight on day one let North pay in full. In a second run with the shops' action labels swapped, that ration sold on day four. By then the warehouse had written off six credits.

North defaulted in **three of five** low-cash settings and paid early in all five with more cash. The effect on meals was mixed. In the main run, purchases fell by four meals at low cash and rose by three at higher cash. Three other settings reversed that relative result. In every default North had already turned down the supply contract, so we cannot attribute any missed deliveries to the suspension.

[Open Liquidity in the paused lab](mod/CivicObserver/README.md#liquidity-and-storage-invoices) or run `python3 -B research/liquidity_results.py` to inspect the [fictional accounts](research/liquidity-invoices.csv) and compare the [household receipts](research/liquidity-days.csv).

### Does a shop need to see its maximum bill?

The [refill experiment](docs/studies/2026-12-31-refill-results.md) tells each shop what an opening shipment could cost, then follows the request through payroll, delivery and payment. South could have paid 14 credits for two rations. Its receiving limit allowed one, so it paid seven.

Showing both cash ceilings changed **none of 30 matched price responses**. Shops allowed to choose ordered the full amount in 44 of 44 eligible decisions across the five settings. All had enough cash, leaving the effect of a tight budget unresolved. Changing only the buyer's goal phrase changed one of 90 bids in the original fields and 55 when the same phrase was restored within a paraphrase.

[Open Refill in Civic Observer](mod/CivicObserver/README.md#opening-refills) or run `python3 -B research/refill_results.py` to compare [payments](research/refill-openings.csv) and [wording tests](research/refill-probes.csv). This market uses fictional accounts inside a paused city.

### Did more consistent decisions make a better market?

The [decision quality benchmark](docs/studies/2026-12-31-quality-results.md) rebuilds every test history from completed markets. It compares the existing prose, standard fields, averaging scores over menu rotations, and both changes together. We kept the model weights fixed and ran the diagnostic separately from the markets.

The combined policy reduced presentation-related changes from **224 to 165 out of 720 comparisons**. It also accepted all 90 base offers and countered all 90 under a paraphrase. Raising the price from three to seven changed none of its 30 paired bids. Fields alone produced the same market decisions and payments as the combined policy with one third of the negotiation calls.

No candidate passed all the checks for a default change. [Open Decision quality in the lab](mod/CivicObserver/README.md#decision-quality) or run `python3 -B research/quality_results.py` to compare [requests and scores](research/quality-ballots.csv), [household receipts](research/quality-days.csv) and [presentation tests](research/quality-probes.csv).

### Which instructions changed who ate?

The [reliability study](docs/studies/2026-12-31-reliability-results.md) separates two corrections that previously moved a four-household market from two meals to 38. In the main run, explaining the automatic opening refill to buyers alone led to **30 meals** over 24 days. Clarifying input costs to the warehouse alone led to **26**. The seller correction did better in three of five settings, so neither change consistently mattered more.

We also held the warehouse's first counteroffer decisions fixed, then returned control to the model. In one menu rotation, requiring acceptance and requiring refusal both led to 11 meals immediately. Only the refusal path kept trading. Over the next two terms it served 23 more meals.

Both exact repeats of 132 isolated decisions matched. Renaming options changed 19 of 36 buyer bids. The tests used one local model and fictional accounts in a paused city. [Open Reliability in the mod](mod/CivicObserver/README.md#behavioral-reliability) or run `python3 -B research/reliability_results.py` for the matched comparisons, including the [diagnostic limits](docs/studies/2026-12-31-reliability-results.md#a-limitation-in-the-diagnostic-cases).

### Who sets the wholesale price?

[Wholesale bargaining](docs/studies/2026-12-31-wholesale-results.md) lets a warehouse quote a price and each shop accept, refuse or counter. In the main run North negotiated a price of six and paid 48 for eight deliveries. South accepted seven and paid 42 for six. The shops requested 18 units between them. Only 14 arrived.

**Changing two prompt descriptions reversed the result.** In the first version, households bought two meals under bargaining over 24 days. We clarified the automatic opening refill and the cost of inputs before examining the outcomes. With the corrected descriptions, households bought 38 meals. The fixed-price comparison stayed at 26. Both versions repeated exactly. Renaming the choices alone changed 12 of 24 isolated bids that allowed a counteroffer.

[Open Wholesale in Civic Observer](mod/CivicObserver/README.md#wholesale-prices-and-bargaining) or run `python3 -B research/verify_wholesale.py --test` to check the [contracts](research/wholesale-contracts.csv) and [receipts](research/wholesale-days.csv). This is one simulated food market inside a paused city. The [buyer tests](research/wholesale_probes.py) illustrate why these responses need further validation.

### Can the warehouse pay for itself?

[Production and profit](docs/studies/2026-12-31-margins-results.md) ends free supply after one opening term. A local AI manager chooses how many shifts to post and whether to buy a press. Civic Observer follows each batch through the warehouse, accounts for unsold stock and closes a firm when it has no stock and too little cash to restart.

The manager posted fewer shifts than the automatic rule. Both manual paths lost **24 credits** in every setting. In the main comparison households bought 26 meals with manager discretion and 34 with automatic posting. The manager bought the press whenever offered. In the main run it earned 34.5 credits on operations. Equipment cost 16 and unsold food tied up 13.5, leaving **five extra credits in cash**. Home 1 earned no wages and paid for both its meals on credit.

[Open the in-game panel](mod/CivicObserver/README.md#production-and-profit) or run `python3 -B research/verify_margins.py --test` to reconstruct the [warehouse accounts](research/margins-flows.csv) and [batches](research/margins-lots.csv). These are simulated firms in the paused lab. We set the price schedules, productivity increase and failure rule.

### Where does the warehouse money go?

In [the warehouse experiment](docs/studies/2026-12-31-warehouse-results.md), the warehouse can buy inputs, pay displaced shop workers to process food and distribute cash to one household or all four. The shops negotiate wages, households decide whether to take shifts and the bank records unpaid debts.

With the same total food supply, households bought **34 meals instead of 30** over 24 days when the warehouse hired workers. Two homes gained four meals apiece. The other two lost one and three. In the final term, Home 3 lost its shop job after South posted no openings. Both warehouse shifts went to other homes. Home 3 borrowed to buy its only meal that term.

Warehouse work raised meals in all five settings. Equal dividends did better than a single owner in two settings and worse in three. The experiment runs on fictional accounts in a paused city. [Open the Warehouse panel](mod/CivicObserver/README.md#warehouse-work-and-dividends) or run `python3 -B research/verify_warehouse.py --test` to check the [money flows](research/warehouse-flows.csv) against the [decisions](research/warehouse-choices.csv).

### What happens when a paycheck disappears?

[Jobs and unemployment](docs/studies/2026-12-31-jobs-results.md) replaces guaranteed income with paid contracts. Two shops post openings, bargain over wages and decide whether to invest. Four households buy food, borrow, repay what they can and vote again. The game stays paused while Civic Observer runs these fictional markets.

In the main comparison the managers cut two jobs after the first term. Posting every affordable vacancy instead kept all four homes employed. Over the next 24 days they bought **48 meals versus 30**. The two households that lost renewals accounted for the entire difference, nine meals each. Machines raised receiving capacity, yet shops cut the same two jobs with and without them.

[Open Jobs in Civic Observer](mod/CivicObserver/README.md#jobs-and-unemployment) or run `python3 -B research/verify_jobs.py --test` to check the [negotiations](research/jobs-talks.csv), [paychecks and defaults](research/jobs-workers.csv) and [daily purchases](research/jobs-days.csv). The experiment leaves native employment and money alone.

### What changes when wealth survives an election?

[Four terms of household accounts](docs/studies/2026-12-31-wealth-results.md) now carry savings, debt, shop inventory, merchant cash and public reserves across elections. In the main comparison, the gap between the highest and lowest household net worth grew from **3 to 13 credits** with saving. It went from 3 to 2 when accounts reset.

Credit let one household buy an extra meal in the final term. It finished with two credits in cash, nine due and net worth of −7. The lowest-income home gained no meals from credit in that run. These are fictional balance sheets with fixed outside income and supply.

[Run Wealth and debt in Civic Observer](mod/CivicObserver/README.md#wealth-and-debt) or run `python3 -B research/verify_wealth.py --test` to reconstruct the [daily accounts](research/wealth-days.csv).

### Can households vote a government out?

Four AI households elected a food policy for each of four eight-day terms. In [the main run](docs/studies/2026-12-30-elections-results.md), universal aid won the opening election. The next government abolished both the tax and the subsidy. Giving voters their personal receipts changed one vote in that election. The no-tax platform won either way.

Over 32 days, the lowest-budget home ate 18 meals under the elected governments and 31 under a fixed targeted program. The four homes together ate 98 and 97, respectively. These ballots set the rules inside a fictional market while Cities II was paused. They did not change native city laws.

[Run binding elections](mod/CivicObserver/README.md#binding-elections) or use `python3 -B research/verify_elections.py --test` to recount the [ballots](research/election-votes.csv) and reconstruct the [daily accounts](research/election-days.csv).

### Who benefits from food aid?

[Four households and two shops tested two food programs](docs/studies/2026-12-30-policy-results.md) with the same 32-credit public budget. In the main comparison both programs delivered 24 meals. Targeting the lowest-budget home gave it eight meals instead of five. The other three homes each lost one meal. Targeted aid used all 32 credits, while universal aid spent 24.

The result depended on the order of choices and who got first claim on stock. The advisory ballots were sensitive to presentation too. These are model responses in a simulated market. The experiment never taxed a Cities II household.

[Open Food aid in Civic Observer](mod/CivicObserver/README.md#food-aid-and-household-votes) or run `python3 -B research/verify_policy.py --test` to reconstruct [the accounts](research/policy-days.csv) and [ballots](research/policy-votes.csv).

### Do shops learn from earlier markets?

Giving managers a record of their earlier trades increased meals served from **20 to 26** in the third cycle of the [main comparison](docs/studies/2026-12-30-learning-results.md). The shop shelves opened empty six times without memory and never with it. A simple rule that restocked each shop to three units also served 26 meals.

The gains were uneven. The household starting with 32 credits spent eight more for the same five meals. The household with 56 credits gained three meals. A separate test of shared versus independent pricing gave mixed results. These are fictional markets, with fixed model weights and fresh local decisions.

[Run the study inside Civic Observer](mod/CivicObserver/README.md#learning-and-competition) or check the [120 markets](research/learning-days.csv) with `python3 -B research/verify_learning.py --test`.

### What happens when the shops set their own prices?

[Two AI shops and four households](docs/studies/2026-12-30-firms-results.md) traded over eight simulated days. Each shop chose prices, forecast demand and ordered stock. Cutting deliveries for two days halved meals sold during that window from four to two in every comparison. The average price paid rose from four credits to six or eight.

The first in-game comparison ended with **96 credits spent on both paths, buying 20 meals in the baseline and 18 after the cut**. The model also left shelves empty while food sat at the warehouse. Changing menu order changed purchases and restocking. In separate tests changing only a rival's price never changed the selected quote.

[Run Firms in the paused lab](mod/CivicObserver/README.md#adaptive-firms) with local Decision 8B, or check the [daily records](research/firm-days.csv) with `python3 -B research/verify_firms.py --test`. The economy is fictional. The pilot measures behavior in this setup and leaves game accounts unchanged.

### Can a refund get dinner on the table?

[Two AI households competed for one cheap pack](docs/studies/2026-12-30-recovery-results.md). Both chose the slower store every time. The buyer who won the pack missed the first meal. The other household could still order from a faster shop if it had enough money.

When the neighbor won and fast delivery cost nine credits, **the original buyer went from zero meals to three with a refund**. When delivery cost six, the same buyer could afford it even with the original payment held. In the planned test where the original buyer had priority, the refund made no difference to meals.

[Recovery replay](mod/CivicObserver/README.md#recovery-after-a-failed-order) runs local Nemotron Decision 8B in the paused lab. An earlier Cities II trip supplies the failure timing. The replacement shops, neighbor, payments and meals are simulated. Check all 32 standalone markets with `python3 -B research/verify_recovery.py --test`.

### What happens when a shopper’s route fails after checkout?

In a [live comparison at one food store](docs/studies/2026-12-30-food-results.md), Benjamin reached the shop after 117 game minutes. Denton’s path failed after one route restriction. Cities II kept drawing down both households’ shared resources. No matching cash reversal appeared in three game hours.

The new [Food ledger](mod/CivicObserver/README.md#food-ledger) tracks fictional rations and payments independently. Benjamin’s household missed the first meal before the model credited its pantry. Denton’s household got its six credits back and missed all three meals. The model balanced eight rations and 24 credits at every step. Neither physical delivery nor an in-game refund was verified.

Run `python3 -B research/verify_food.py --test` to compare a refund, a visit and an unresolved order with the same timing. No game or model service is needed.

### Can a household keep using supplies after a failed trip?

[Two same-store comparisons](docs/studies/2026-12-30-supplies-results.md) showed that Cities II kept drawing down a household's shared resources after a path failure. At Woven Wool two one-person households each paid 223 and received 222 in resources. Rose reached the store. Sterling’s path failed. Three game hours after checkout, their balances were 156 and 157.

All 58 observed decreases after the two failures matched the game's reported use rate. The observer could not identify textiles or beverages in the households' item balances. Delivery-sensitive experiments need a separate inventory record. [Try the lab feature](mod/CivicObserver/README.md#household-supplies) or check the [published readings](research/supplies.csv) with `python3 -B research/verify_supplies.py`.

### Who got paid?

**What if the shopper loses access after checkout?** In [one controlled route test](docs/studies/2026-12-30-access-results.md), Todd’s household spent 1,257. [Access lab](mod/CivicObserver/README.md#access-lab) removed all 45 destination options from one pending route search. Nine simulation frames later Cities II marked the path failed. Todd’s next travel purpose was going home. The observer found no paired cash reversal in three game hours. The household resource counter had already risen at checkout. Delivery and the general refund policy remain unknown.

In the earlier read-only comparison, [Trip outcomes](mod/CivicObserver/README.md#trip-outcomes) followed the first request per household and watched both accounts for three game hours after checkout. In [ten live cases](docs/studies/2026-12-30-trip-results.md), five shoppers reached a matching site. One took 143 game minutes. All four smaller reverse cash movements belonged to a shopper who arrived. No explicit path failure appeared in that sample.

In [two earlier order timelines](docs/studies/2026-12-30-order-results.md), the household debit and an equal business credit appeared when the shopping trip entered the queue. In one run, Todd reached the business’s building about **84 game minutes later**. Neither run yielded a direct receipt. To follow the sequence yourself, pause, pin a resident and select [Follow order](mod/CivicObserver/README.md#follow-order) before resuming. This read-only mode needs no model.

Todd made two telecom requests during the same [six-hour game run](docs/studies/2026-12-30-receipt-results.md). At 11:42 his household lost 600. The destination was an outside connection with a stock entry of zero and **no cash entry**. At 17:02 the household lost 550 and a local business gained 550. We can distinguish a missing balance from a measured zero. Neither request supplied a direct receipt.

The [read-only payment trace](mod/CivicObserver/README.md#trace-payments) followed 20 households on each of two loads with AI off. Sixteen requests showed equal cash movements at local sites. Five had outside destinations with unreadable credits. We still cannot identify local spending under the [study rules](docs/studies/2026-12-30-receipts.md). Open the [earlier four-checkout replay](receipt-replay.html) locally to see why we changed the measurement.

### What failed the test?

On 12 fresh fictional profiles, reversing two answer clauses changed **all 12 job rankings**. A wage increase also changed all 12, so pay failed to beat presentation. This is why model explanations cannot be taken as observations of personal motives.

In a separate four-condition accounting pilot, allowing automation reduced workers’ average receipts by 34.67 under concentrated ownership and 24.04 with worker dividend rights. The **10.625-unit difference** is a property of the scripted model. We still cannot identify how local spending changes.

[Results and limitations](docs/studies/2026-12-30-results.md) · [Frozen behavior plan](docs/studies/2026-12-30-behavior.md) · [Ownership plan](docs/studies/2026-12-30-ownership.md) · [Labor data validation](docs/labor-validation.md)

## How we plan to scale to five million residents

Five million residents need individual histories. They can keep a job from one day to the next without asking a language model to reconsider it every morning. A pay cut, a new offer or a conversation with a neighbor could change that decision.

1. **Reuse plans until circumstances change.** Test which events should trigger a fresh choice. Watching a resident must never give them extra decisions.
2. **Score choices, generate conversations.** Use Nemotron 3.5 Decision to compare feasible actions. Reserve language generation for deliberation, negotiation and communication. Check budgets and payments independently.
3. **Post-train and shrink the models.** Test low-rank adaptation on job choices, then train smaller models from the teacher’s scores and independently observed choices where available. Test lower precision separately. A faster model must still respond to pay and effort more than to the order of the offers.
4. **Measure capacity in stages.** Start with 20–1,000 synthetic household requests. Then test populations from 1,000 to five million distinct residents, reporting how many actually live in Cities II, make AI decisions and move on screen.

The first [matched comparison](docs/studies/2026-12-30-decision-results.md) measured 31.45 valid choices per second with Decision and 5.88 with Mini, including startup. A separate serial replay of **1,000 synthetic households** finished in 27.86 seconds. These are offline model measurements.

At one simulated day per real hour, one fresh choice per person per day requires **about 1,389 choices per second** across the city. That is a demand estimate. The [scaling and post-training research plan](docs/decision-scaling.md) explains how we will measure speed, cost and behavioral accuracy together.

## Run an experiment

- **No game or model needed** — Download [The missing shipment](food-shock.html) for an interactive two-futures experiment, or run the [Python accounting checks](#start-with-a-result-you-can-check).
- **Local model** — Explore the [rent-control simulation](docs/rent-control.md) with paired household histories.
- **Windows and Cities II** — Start with the [mod build and setup guide](mod/CivicObserver/README.md). The repository provides source. You supply the game, its managed assemblies and local model. The launcher is currently configured for the development PC’s Steam path and pinned runtime versions.

## Play Cities II with a local model

**Mini is the default.** For the experimental scored path on a configured PC, open **Cities II + Decision 8B**, pin a resident while paused, select **Neighborhood** and click the model selector before starting. Decision displays scores without generated explanations. In the first [live trial](docs/decision-live.md) the civic transfers balanced. A separate native telecom debit of 600 had no identified recipient. We stopped the trial. Use a disposable save and read the evidence boundaries before enabling actions.

For Mini on the configured test PC, open **Cities II + Nemotron** and choose **Play** if the launcher appears. Load a city, pause, select a resident, and use **Pin → Neighborhood** in Civic Observer. Choose **Add ownership and production** to see the firms, **Council and labor market** for employer contracts or **Council only** for the existing neighborhood fund. Read the transfer limits first. For shopping only, choose **Household** for one family or **Building society** for one association. Resume play. **Stop**, **Release** or a reload ends the session. Game saves and autosaves work normally. Code mods disable achievements.

The [installed mod and local launcher](mod/CivicObserver/README.md) let up to 24 households in two buildings elect a representative every three game hours. Their elected program divides up to 60 in actual game money between hardship relief and a paid neighborhood survey. Two households fund it through direct assessments. The optional labor market adds short demand reports, competing wages and collective bargaining. Each of two firms can pay up to 120 per term from its own game cash. Cities II controls regular employment. An adult can allow a ready shopping request or hold it for one buying update. Cities II decides the item, destination, price and settlement. The model can change timing without improving the household’s finances.

[Labor market](docs/labor-market.md) · [Neighborhood evidence](docs/neighborhood.md) · [Building society](docs/building-society.md) · [Household gameplay evidence](docs/live-household.md) · [Model comparison](docs/agency-results.md) · [Psychological hypotheses](docs/life-course.md)

## Demonstrate effects of rent control

Start the included [local server](serve_rent.py) and open the printed address. For setup, assumptions and limits, read the [rent control guide](docs/rent-control.md).

Follow families across **30 years** in two cities with 108 opening homes each. Live Nemotron Mini choices determine renewals, moves, rent offers, repairs and construction. At the beginning of year three Mayor Lina Reyes signs an annual 3% renewal ceiling in one city. New leases remain at market rates. The other city continues without the cap.

Choose **Run both cities**. In **Families through time**, pick a birth, separation, relocation or retirement. Use **Next lease choice** to see how that household responds. When a dependent starts a household at 21, follow the link to compare the two generations. Check bedroom needs, crowding, travel and moving costs alongside rents.

Keep the tab open. The full 360 months can take several hours. The browser holds the comparison in memory, pauses on failed inference and discards the run on reset or reload. This example has no game connection or broadcast. The guide separates the [new family experiment](docs/rent-control.md#follow-a-family-across-30-years) from the previous ten-year results.

## Try the offline food experiment

Download [The missing shipment](food-shock.html) and open the file in a browser. Everything runs inside that one file. No installation, server or credentials are needed.

1. Choose **Play 90s replay** or jump to **Order**. Can you tell whether B-04 has received food?
2. Choose **Delivery** and select any house on either map. Inspect the same household in both histories and compare the public payment with the seller's receipt.
3. Reverse the queue. The number of rations stays the same but the identity of the excluded household changes. Set emergency delivery to **Failed** to see why an order cannot establish a payment.

[Read the rehearsal and verification record](docs/rehearsal.md). This fictional exercise has eleven in-browser checks. The separate factory examples have eight Python tests. The food exercise has no model calls. The housing experiment above uses live local inference. The game experiments above are separate. No public broadcast or five-million-person experiment has run.

## The shared view on Twitch

The intended viewing experience is a continuing, human-hosted broadcast of the city on the owner's RTX 5090. Imagine following B-04 on the shared camera while another viewer checks what happened to B-06 in the household explorer. Neither viewer can change the experiment. A human player’s decisions must be distinguished from later claims about autonomous government.

**[Read the 90-second running order and recovery tests](docs/twitch.md).** The local rehearsal is ready for a human read-through. Streaming, recording, accounts, credentials and deployment remain outside its scope. Continuous availability still needs evidence.

## A city that governs itself

The long-term goal is for simulated public institutions to handle budgets, zoning, infrastructure and services. A person sets the conditions and timing of an experiment, then follows its consequences from citywide demographics down to an individual life. Imposing a supply shock and measuring electoral change is a different study from setting political sentiment directly.

The [first demonstration](docs/first-demo.md) compares two responses to one missing food shipment. A resident gets food in only one future. A bus repair loses its funding. Who else did the city leave out?

- [Development and experiment budget](docs/budget.md) allocates the next effort across the backlog, separates runtime calls from development usage and gives conditions for spending more.
- [Permissions and evidence](docs/clearance.md) separates independent work, supported modding, unattended control and a possible future showcase.
- [Rehearsal review](https://github.com/ericksoa/political-economy/issues/16) needs no game, provider or hardware deployment. The proposed first slice is 8% of a future development allowance. No spend has been authorized.

## Start with a result you can check

Read [the factory accounts](docs/factory.md) and run the checks from the repository root with Python 3. They use only the standard library.

```sh
python3 -B test_factory.py
```

In the example, output per paid hour rises 60%. Workers lose $100 of pay and save $80 on the same basket of goods. They end with $20 less cash. At posted prices their cash is equivalent to 40 units, up from 36.7. Only 30 units remain in stock, up from 10. The answer to “Are they better off?” depends on what happens to rent, debt, employment and the rest of the basket.

Giving workers $50 of dividends raises their balance. But if they would also have received $50 without automation, it changes their loss from automation by **zero**. The [missing comparison](docs/experiment.md#a-comparison-that-can-reveal-an-interaction) explains why a better outcome in one branch can mislead.

## Research charter

The aim is to study how production, ownership, prices and political power interact over time. The long-run target is a population of five million with enough continuity to distinguish job loss from migration, a visit from a sale, and a campaign promise from a paid benefit.

| Researcher's question | Where to look |
|---|---|
| Which theories disagree, and what observation could change our minds? | [Smith, Ricardo, Marx, Keynes, Friedman, Hayek, Fair and Ostrom](docs/theories.md) |
| What changes across branches? How could citizens change the rules? | [Automation, ownership and the ballot](docs/experiment.md) |
| Who acquired an asset, who owes money and where did the cash go? | [Factory balances](docs/factory.md) and [rent, default and external trade](docs/boundaries.md) |
| Can we follow a particular person and influence a real purchase? | [Account observations and timing](docs/transaction-attribution.md) |
| What could an observer see and challenge? | [Street, household and city views, with possible NemoClaw roles](docs/observatory.md) |
| What would make a result credible outside the simulation? | [Empirical benchmarks, controls and failure criteria](docs/validation.md) |

### What would count as progress?

1. **Arithmetic.** Find a missing counterparty, an unfunded payment or a wrongly credited household even when a citywide total looks right.
2. **Agency.** Show that a decision changed an identifiable outcome relative to repeated controls. A rendered journey alone establishes movement.
3. **Political consequences.** Trace a material change through information, participation, collective choice, funding and subsequent action. Show who lost and who was excluded.
4. **External evidence.** Compare a predeclared prediction with held-out observations and simpler explanations. Preserve failed predictions and unresolved disagreements.
5. **Scale.** Report unique people, actual game residents, visible movement, decision throughput and simulated time per wall hour separately. Quantify how scale changes coverage and conclusions.

The [five milestones](https://github.com/ericksoa/political-economy/milestones) and [work map](docs/work.md) connect these tests to individual issues, dependencies and evidence. Work on economic examples and empirical design can proceed independently of access to the Windows PC.

### Project status

This independent research prototype has no official affiliation or endorsement. The game handles ordinary employment and shopping. Added institutions can make transfers using real game balances. Use a disposable city and read the limits before enabling them.

[Study plans](docs/work.md) and source are public. Saves, recordings, model files, credentials, connection details and restricted data stay out of the repository. [Usage boundaries](docs/clearance.md) cover modding, automation, footage and potential future broadcasts.
