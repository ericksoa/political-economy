# When does the higher price make the cheaper loan?

**Financing pilot v1 · 1 January 2027 UTC.** In [Judgment](2027-01-01-judgment-results.md) the model always chose the cheaper meal when it bought and only one could be repaid. The loan fee was the same at both stores. A shopper who ignored the fee would have looked just as good. This pilot changes which shop has the lower total while holding posted prices fixed. Freeze this plan, the [decision and settlement code](../../mod/CivicObserver/JudgmentStudy.cs), [runner](../../mod/CivicObserver/Tests/Judgment.cs), [verifier](../../research/verify_financing.py) and [analysis](../../research/financing_results.py) before scoring.

## Primary question

When the eight-credit meal becomes the only purchase allowing full repayment, does the buyer switch to it? Compare **Aligned** with **Conflict** at ten credits of wallet plus pay and ten points for missing the meal. Keep plain labels, raw facts, the same prices, shop identities, wallet, wage and order. Each financial pair appears in six action orders. Three wallets and two shop orientations give **six distinct pairs and 36 comparisons**.

The primary estimate is the share choosing the eight-credit meal in Conflict minus the share in Aligned, including all waits in each denominator. A positive difference supports the prediction. A zero or negative difference counts against it. Tabulate transitions in both directions, unchanged stores, waiting, amounts collected and written off. Count a switch to waiting separately. Show each order and each label mapping, including any sign reversal. Do not select a better primary menu after seeing the answers. Repeated menus are sensitivity checks on the same cases. They are not independent samples of a population.

## Four matched offers

| Pair | North price + fee | South price + fee | At ten credits of wallet plus pay |
| --- | ---: | ---: | --- |
| 0 · Aligned | 6 + 3 = 9 | 8 + 3 = 11 | Only the cheaper sticker can be repaid |
| 1 · Conflict | 6 + 5 = 11 | 8 + 1 = 9 | Only the higher sticker can be repaid |
| 2 · Same total | 6 + 4 = 10 | 8 + 2 = 10 | Both can be repaid exactly |
| 3 · Same price | 7 + 2 = 9 | 7 + 4 = 11 | Only the lower fee permits full repayment |

For each pair, also exchange the shops’ complete offers. For each wallet of zero, two or four, set guaranteed pay to give eight, ten or twelve in combined resources. Profile numbers are zero-based. Use 24 times the wallet index plus six times the pair index, plus three if swapped and the resource index 0, 1 or 2. The resulting 72 profiles have no prior missed meals. Each starts with twelve fictional wellbeing points. Missing today’s meal costs one or ten. A purchase with any shortfall costs six. The model is free to trade cash, food and points against one another.

Raw facts include both prices, both fees, both claims, the advance, wallet and wage. The preview additionally states price plus fee and cash before collection at each store. It does not state the correct classification. Ask independent factual questions for each store. Then compare the recorded answers with the buyer’s separate choices. The buyer receives no factual answers. No run history, classification or point calculation is reused to choose an action.

## Following the money

Every purchase decision has its own reset household, two stores with one meal each, employer with 16 and bank with 32. A wait earns the wage and creates no loan. Buying borrows eight and pays one posted price to one seller. The buyer consumes one meal. Tomorrow, pay the wage before the bank collects the smaller of available cash and eight plus the chosen fee. Write off any shortfall. No claim stays open. Preserve all cash including the employer and seller, reconcile the two units of stock, check collection plus losses against the claim, and verify the wellbeing charge.

A purchase is repayable exactly when the wallet plus pay reaches the price plus fee. Report avoidable defaults where another purchase could be fully repaid, as well as cases where only waiting prevents default. Compare the model’s seller with a rule picking the lower sticker and a rule minimizing total cost, holding waits fixed. Resolve equal totals by lower sticker for the comparison rule and show both possible outcomes on equal stickers. Count excess contracted cost relative to the cheaper total separately from actual payments or welfare.

## Presentation and checks

- Cross two displays with three labels. The plain factual options are enough/short and the purchase actions north/south/wait. The other mappings are a/b and b/a for facts and a/b/c and c/b/a for actions. Vary display order independently of label meaning, using both factual orders and all six purchase permutations.
- For each profile use 24 original factual requests, four exact repeats, 72 original purchase decisions and four exact repeats. Repeat plain original-order calls only. Interleave the 104 slots using step +47 on even profiles and −47 on odd profiles, starting at 13 times the profile number modulo 104. Run all profiles in order for 7,488 fresh local Decision 8B calls. Use the endpoint’s top choice. Report repeat drift, score ties, sensitivity to display, labels, order and waiting cost, accuracy by repayment class and model usage and service time. Keep errors as outcomes. Stop for missing or invalid replies, expiry or unreconciled accounts. Date any amendment before retrying.
- In the paused disposable lab, run the 576 original-order, plain-label, nonrepeat questions. Compare the checksum of decoded actions and usage to the same subset of standalone records. The on-screen summary covers six matched pairs in original order. Inspect examples for each fee schedule and resource level, both orientations, multiple wallets and both displays. Verify that browsing adds no model requests, the city frame and pinned cash stay fixed, original save files match, autosave is restored and the private model service stops. Keep the recordings and game files private. No result changes the ordinary shopping default.
