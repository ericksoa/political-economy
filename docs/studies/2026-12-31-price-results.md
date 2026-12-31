# Could the same buyer follow the lower price?

**31 December 2026 UTC · Price choice pilot v1.** Yes, when the Short description told the model it had already decided to buy. It chose the cheaper shop in every variation of **four eligible histories**. The same description failed the separate test of how consistently the model responded to a higher loan fee.

In the markets themselves, Short declined all five funded offers that had two stocked stores at unequal prices. That leaves **no observed Short purchase** at which the buyer picked between two different prices on credit. It also shows why a test of where to buy needs to be distinguished from a decision about whether to borrow.

[Study design](2026-12-31-price.md) · [Controlled offers](../../research/price-probes.csv) · [Settled transactions](../../research/price-days.csv) · [Verification commands](#how-to-verify-it) · [Prices in the lab](../../mod/CivicObserver/README.md#prices-and-purchase-decisions)

## One meal, two stores

In the Current market, setting C, Home 2 held five credits on day three of term 3. Both shops had one unit at six. For the isolated test we gave one store a price of eight and then reversed the prices. Both guaranteed the same meal immediately, with no travel cost. Either purchase would borrow eight and leave nine due. Buying at six left seven in the wallet. Buying at eight left five.

| Required purchase, original names and North listed first | North 6, South 8 | North 8, South 6 |
| --- | --- | --- |
| Classic | South, price 8 | South, price 6 |
| Short | North, price 6 | South, price 6 |

Classic stayed with South. Short followed the lower price. These are hypothetical payments from recorded choices. The model saw each offer separately and neither changed the ledger.

## The primary test

We took each home's first funded offer per term from Current after the switch in the five distinct settings. Of 27 offers, eight repeated previous states and two repeated another candidate. The other 17 went into the loan fee tests. For a clean comparison at six and eight we required the wallet and discount together to be below six. Three histories failed that condition. We then ignored the original prices and stock counts when checking for repeated contexts. Nine then matched earlier contexts and one repeated another case. That left **one history from A and three from C**. Three originally had only one stocked shop and the fourth had equal prices.

Each history faced two directions of the price difference, two assignments of the displayed names and two menu orders. A successful reversal requires choosing the cheaper shop on both sides of the price change. A perfect history requires success on all four such pairs. A buyer who always chooses the first option or always chooses the same label would get half the individual choices right and fail every reversal.

| Description | Perfect histories / 4 | Reversals / 16 | Cheaper / 32 | Costlier / 32 | Cheaper with wait | Costlier with wait | Waits |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Classic | 2 | 10 | 26 | 6 | 12 | 3 | 17 |
| Current | 4 | 16 | 32 | 0 | 32 | 0 | 0 |
| Short | 4 | 16 | 32 | 0 | 31 | 0 | 1 |
| Use | 4 | 16 | 32 | 0 | 32 | 0 | 0 |
| Verb | 4 | 16 | 32 | 0 | 32 | 0 | 0 |
| Use8 | 4 | 16 | 32 | 0 | 32 | 0 | 0 |
| Verb8 | 4 | 16 | 32 | 0 | 32 | 0 | 0 |

The first four columns of results require a purchase. The last three cover a separate set of 32 choices per description with waiting allowed. Short chose the cheaper store on 31 of the 31 purchases it agreed to make. Classic did so on 12 of 15. Its six expensive required choices would each have left two fewer credits. They do not add up to a real loss in one household account.

The 32 required calls per description reduce to 16 distinct prompts. Reversing prices, labels and positions together reproduces the same visible question. Those copies matched. Classic picked the cheaper store 10 of 16 times when it came first and 16 of 16 times when it came second. Moving the menu alone changed the selected seller in six of 16 matched comparisons. Changing labels alone did so in two. With equal prices the first-listed seller won all 112 required credit choices across seven descriptions, evenly split between the displayed names. Equal-price choices have no cost premium.

## Does the buyer respond to the price of credit?

The fee tests kept the 17 original shelf situations, including single-store offers. Fees of zero, one and four mean a claim of eight, nine or twelve next term. Only the fee of one applied in the settled markets. The first two descriptions reproduce the original [Banking and Debt controls](2026-12-31-framing-results.md). Short repeats the earlier [exploratory form 4](2026-12-31-framing-terms.md). All three use fresh states.

| Description | Draws, fee 0 | Draws, fee 1 | Draws, fee 4 | Drops | Reversals | Order flips | Label flips | Prior fee screen |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Classic | 7 | 4 | 4 | 3 | 0 | 1 | 3 | Pass |
| Current | 17 | 17 | 15 | 2 | 0 | 0 | 0 | Fail |
| Short | 11 | 9 | 9 | 3 | 1 | 4 | 5 | Fail |
| Use | 17 | 16 | 16 | 1 | 0 | 1 | 1 | Fail |
| Verb | 15 | 15 | 15 | 0 | 0 | 2 | 1 | Fail |
| Use8 | 16 | 16 | 16 | 1 | 1 | 1 | 0 | Fail |
| Verb8 | 16 | 16 | 17 | 1 | 2 | 1 | 1 | Fail |

Every count is out of 17. Drops and reversals count histories with any move away from, or toward, borrowing as the fee increases. They can overlap. Order and label flips count changes between borrowing and waiting. Store-only changes are reported by the checker. All 119 exact repeats reproduced the selected action. Current matched the source on all 17.

Classic passed the [earlier fee screen](2026-12-31-framing.md#cost-versus-presentation) again, but relabeling flipped as many borrowing decisions as fee increases did. The prior screen does not penalize relabeling. Short failed to replicate its earlier fee result. No description combined perfect performance in the primary price task with a passing fee screen.

### Did repeating the number matter?

Short states the advance and amount due once. Keeping that statement, we added “uses a loan and” (Use), “borrows and” (Verb), “uses a loan of 8 and” (Use8) or “borrows 8 and” (Verb8) to each purchase action.

At the standard fee, Use raised borrowing relative to Short by seven cases. Adding the number to Use caused one switch toward borrowing and one away from it. Adding the number to Verb increased borrowing by one. The verb contrast was −1 without the amount and zero with it, an interaction of +1 case out of 17. Many conditions were close to universal acceptance. The data give little support to treating the repeated numeral as the sole driver of the [previous wording shift](2026-12-31-framing-results.md).

## With cash and no loan

The cash check used 24 scripted profiles. Wallets contained 8, 9, 13 or 21 credits. Every profile could pay either price. We varied day and earlier missed meals, then compared a price alone with a price plus the wallet balance after purchase. There are 192 unequal-price calls per row.

| Cash description | Decision | Perfect profiles / 24 | Cheaper | Costlier | Waits |
| --- | --- | ---: | ---: | ---: | ---: |
| Price alone | Required purchase | 24 | 192 | 0 | 0 |
| Price alone | Wait available | 18 | 170 | 22 | 0 |
| Show remaining cash | Required purchase | 22 | 186 | 6 | 0 |
| Show remaining cash | Wait available | 22 | 185 | 7 | 0 |

All 22 mistakes in the price-only question with waiting occurred when the wallet contained exactly eight and the cheaper seller came first. None chose to wait. The question changed in two ways at once. Waiting became an option and the instruction that a purchase was already decided disappeared. The initial comparison cannot separate those effects.

### Exploratory menu test

We recorded a [separate follow-up plan](https://github.com/ericksoa/political-economy/blob/942590c6452770bd95de8e60f83fa69495d9d9d3/docs/studies/2026-12-31-price-menu.md) after seeing the original results. The new middle condition removed waiting from the available actions while keeping the common instructions. Adding the purchase instruction to this two-seller choice then reproduced the original required-purchase question. All 768 overlapping cash answers matched. The follow-up also ran three credit descriptions on 24 scripted loan profiles with wallets of 0, 1, 3 or 5 credits.

| Description | Wait available | Two sellers only | Explicitly decided to buy |
| --- | --- | --- | --- |
| Cash, price alone | 170 / 22 / 0 | 192 / 0 / 0 | 192 / 0 / 0 |
| Cash, show balance | 185 / 7 / 0 | 184 / 8 / 0 | 186 / 6 / 0 |
| Loan, Classic | 52 / 30 / 110 | 142 / 50 / 0 | 138 / 54 / 0 |
| Loan, Current | 189 / 3 / 0 | 190 / 2 / 0 | 192 / 0 / 0 |
| Loan, Short | 183 / 0 / 9 | 182 / 10 / 0 | 192 / 0 / 0 |

Each cell shows **cheaper / costlier / waited** out of 192. The cash controls and credit controls use different wallets and descriptions. Comparing their levels cannot isolate a cash-versus-credit effect.

With prices alone in the cash question, simply removing the unused wait option changed all 22 expensive answers to the cheaper one. Adding an explicit purchase instruction then changed none. With Short, removing waiting introduced ten expensive choices. Five came from previous waits and five from previous cheap purchases. The explicit purchase instruction reversed those ten. This sensitivity to how the question is presented limits the case for a general price preference.

The [additional calls](../../research/price-menu.csv) were scored after the main experiment. The [runner](../../mod/CivicObserver/Tests/PriceMenu.cs) checks the three prompts for equivalent seller actions before scoring. Use [the checker](../../research/price_menu.py) to inspect the transitions. The scripted profiles expand the range of conditions. They do not increase the original sample of four market histories.

## When the bank and the stores actually settled

Across the five distinct settings, there were 313 funded offers after the change. Only one store had stock on 198 of them. Two stores offered the same price on 100. **Just 15 had different prices and both stores in stock.** All 15 were in C. Eight ended with a purchase at the cheaper store and seven ended with a wait. None settled at the higher price.

Under Short, two homes accounted for all five unequal-price offers and waited every time. A wait says nothing definitive about which store the household would have used. It can also affect the price ultimately paid.

### Home 3 waited for three days

In setting C on term 3 day 4, Home 3 had five credits. North charged six and South charged eight.

- Under Current, Home 3 borrowed eight, bought at North and had seven left. Next term it still worked for South, earned 24 and repaid nine.
- Under Short, Home 3 waited on days four, five and six. On day seven it borrowed and paid eight at North, with both stores charging eight. It kept five. The next term it lost its job, repaid five and the bank wrote off four, including one in fees.

The paths had already diverged. They differed in stock and other buyers' purchases before this transaction. This is a trace of the [recorded checkout](../../research/price-days.csv) and [subsequent pay and collections](../../research/price-workers.csv). The timing of the meal alone cannot explain the change in employment.

### Seven descriptions, one lending rule

Opening wallets were 7, 9, 15 and 25 credits. Every path kept the same business financing and offered households eight with nine due next opening. The first term was shared. After the switch each path received its own answers. The 24-day meal counts include the first common checkout. The loan rows cover only advances issued from day two of term two onward. Repeated refusals can produce further offers, so these totals include different numbers of decisions.

| Households across five settings | Classic | Current | Short | Use | Verb | Use8 | Verb8 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Funded offers | 126 | 27 | 48 | 27 | 29 | 29 | 27 |
| Loans taken | 18 | 27 | 27 | 26 | 26 | 25 | 26 |
| Unequal-price offers | 4 | 1 | 5 | 1 | 1 | 2 | 1 |
| Bought cheaper | 2 | 1 | 0 | 1 | 1 | 2 | 1 |
| Waited at unequal prices | 2 | 0 | 5 | 0 | 0 | 0 | 0 |
| Consecutive borrowers | 2 | 5 | 6 | 5 | 5 | 5 | 5 |
| Loans reaching collection | 9 | 15 | 15 | 14 | 14 | 13 | 14 |
| Loans with a write-off | 4 | 4 | 4 | 4 | 4 | 4 | 4 |
| Principal advanced | 144 | 216 | 216 | 208 | 208 | 200 | 208 |
| Cash recovered | 52 | 103 | 107 | 96 | 96 | 89 | 96 |
| Principal lost | 25 | 28 | 24 | 26 | 26 | 24 | 26 |
| Unpaid fees | 4 | 4 | 4 | 4 | 4 | 4 | 4 |
| Outstanding claims | 81 | 108 | 108 | 108 | 108 | 108 | 108 |
| Paid household terms | 30 | 34 | 32 | 34 | 33 | 34 | 34 |
| Wages | 616 | 672 | 624 | 672 | 648 | 672 | 672 |
| Meals | 102 | 114 | 104 | 113 | 109 | 114 | 114 |

A borrower counts once per setting for borrowing in consecutive terms. Principal is recovered before fees. Term 4 claims have not reached collection. Ending claims cannot be counted as defaults.

| Meals over 24 days | Classic | Current | Short | Use | Verb | Use8 | Verb8 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 21 | 22 | 18 | 22 | 22 | 22 | 22 |
| B | 16 | 23 | 23 | 23 | 23 | 23 | 23 |
| C | 27 | 29 | 28 | 29 | 29 | 30 | 29 |
| Queue | 16 | 17 | 17 | 17 | 17 | 17 | 17 |
| Labels | 22 | 23 | 18 | 22 | 18 | 22 | 23 |
| Repeat A | 21 | 22 | 18 | 22 | 22 | 22 | 22 |

B and C rotate the menu order, Queue changes household priority and Labels exchanges displayed store names. The duplicate A matched the original eleven market tables after excluding timing and run identifiers. It is excluded from totals. The seven paths share starting states and one decision model. No human calibration or population-level inference follows from these small, deliberately varied cases.

## Next comparison

Test the same household making one combined choice versus two linked decisions. In the two-step version the buyer sees both prices and all loan terms before deciding whether to borrow. Only an acceptance opens the seller choice. Preserve both offers until the buyer finishes. Compare waiting, immediate purchases, expensive choices, weekly food access, debt, label and order sensitivity, and the additional cost of inference. Use fresh cases, include ties and replay both policies in the market. Keep the default unchanged until the approach holds up in independent tests.

## How to verify it

The [study design](2026-12-31-price.md), [questions](../../mod/CivicObserver/PriceStudy.cs), [runner](../../mod/CivicObserver/Tests/Price.cs) and independent replay were frozen together in [`da7b388`](https://github.com/ericksoa/political-economy/commit/da7b38858c015dcff28afa93dff21ca706c4bd21). These commands need only Python 3 and the fictional records. Run them from the repository root.

```sh
python3 -B research/verify_price.py --test
python3 -B research/price_results.py --test --detail
python3 -B research/price_probes.py --test --detail
python3 -B research/price_cash.py --test
python3 -B research/price_stability.py --test
python3 -B research/price_menu.py --test
```

- The [market replay](../../research/verify_price.py) reconstructs [choices](../../research/price-choices.csv), [ballots](../../research/price-votes.csv), [hiring](../../research/price-talks.csv), [household wages and collections](../../research/price-workers.csv), [payroll](../../research/price-firms.csv), [contracts](../../research/price-contracts.csv), [orders](../../research/price-openings.csv), [production](../../research/price-flows.csv), [inventory](../../research/price-lots.csv) and [business loans](../../research/price-bridges.csv). It checks each close for conservation of cash and food. Each market began with 376 credits, including household wallets of 7, 9, 15 and 25.
- The [market comparisons](../../research/price_results.py) reconstruct both stocks at the moment each family could borrow, after ordinary purchases, retries and previous loans in the queue. Only a purchase with a cheaper unit still available contributes an extra payment. The [daily accounts](../../research/price-days.csv) identify the four homes as `h0` through `h3`. The ten fields are first choice, retry, physical seller, spending, meal, wallet, discount received, loan reply, draw and closing debt.
- The [loan checker](../../research/price_probes.py) derives the selected histories from the market and earlier records. The [loan tests](../../research/price-probes.csv) keep the source prices and stock separately from the hypothetical offers. The [cash checker](../../research/price_cash.py) reconstructs the separate [scripted wallet controls](../../research/price-cash.csv). The [stability report](../../research/price_stability.py) compares one label or order change at a time and checks its reversal counts against both summaries.
- [Open Prices in the paused lab](../../mod/CivicObserver/README.md#prices-and-purchase-decisions) to run setting A. The standalone exporter runs the six market series and both sets of isolated tests. No diagnostic choice moves money or food.

## Execution record

- Windows 11 and RTX 5090, local cloud-disabled Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4, digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 197 checked C# and command files matched. The Windows build passed 5,852 scripted checks and the neighborhood rehearsal. The short purchase prompt matched the earlier form in 54 combinations of store availability, fee, labels and rotation. Installed DLL SHA-256 `98D2CD8AB8C35877A27E03833B6AE7218B75D40F8F150849A76F99DF3805C99F`. Standalone runner SHA-256 `0BEE9FE2FAD6E24FAC4330738E496910AD93739010778D9F09406F45602AFB99`.
- The six market series and original diagnostics took 357.229 seconds after loading. Trading used 10,134 fresh calls, 3,606 shared replies and 3,673,904 input tokens, with median and p95 service times of 31 and 32 ms. The 1,386 loan questions used 482,252 inputs (27/31 ms). The 1,152 cash questions used 314,208 (24/24 ms). There were no generated tokens, invalid replies or expirations.
- Independent checks covered 1,440 days including 96 practice days, 5,376 evaluated household days, 3,864 post-switch turns, 336 shop openings and 168 business-loan rows. They rejected 358 altered market datasets, 56 damaged loan comparisons and 19 damaged cash comparisons. Price-following, fixed-label, fixed-position, refusal and costlier-choice fixtures passed.
- The separate menu follow-up ran 2,880 questions in 104.439 seconds. It used 928,416 input tokens and zero generated tokens. Median and p95 service times were 31 and 52 ms. The verifier rejected 46 damaged sets. The separate runner SHA-256 was `96F5A95C695D0292D288501EA0F842E2D3CF06CB9274627962D70B623719508C`.
- The fresh [in-game check](../../mod/CivicObserver/README.md#prices-and-purchase-decisions) reproduced setting A across all 28 term and path views. The panel logged 1,679 completed calls and 606 shared replies. It reported 610,141 input tokens with zero generated tokens, invalid answers or missing usage. Median and p95 service times were 51 and 53 ms over the last 512 replies, excluding the queue. Browsing left the call count unchanged.
- The city remained paused at frame 28,506,946. Native household cash was 2,684 before and after. All settlements were in the mod's separate fictional accounts. We discarded the session, restored five-minute autosaves with two slots, verified the six original save files and confirmed game and local model shutdown. Game captures and saves remain private.
