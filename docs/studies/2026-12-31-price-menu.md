# Does a buyer need an explicit instruction to buy?

**31 December 2026 UTC · Exploratory addendum chosen after the main results.** This is separate from the [original price experiment](2026-12-31-price.md). In the cash control with prices alone, the buyer chose the cheaper shop on 192 of 192 unequal-price calls when a purchase was required. With waiting allowed it chose the cheaper shop 170 times and the dearer shop 22 times. It never waited. Those two questions differed both in available actions and in whether the choice had already been made to buy. Only four original market histories were eligible for the loan comparison.

Record the following follow-up before scoring. Keep the original tests and their results unchanged. Use three versions of each decision:

1. **Pair** presents both sellers and waiting.
2. **Bare** removes just the wait action. Both sellers remain available and the model must choose one, with no additional instruction to buy.
3. **Buy** adds the sentence explaining that the buyer has decided to buy and must pick a store.

Compare Pair with Bare to measure the effect of removing an option, and Bare with Buy to measure the effect of the explicit instruction among required purchases. Keep price reversals, label assignment and option rotation matched. Report how often a choice changes between sellers and distinguish changes from waiting. Among buyers who had already selected a shop, separate cheap-to-costly from costly-to-cheap. These paired comparisons are descriptive. They do not establish an internal reason for the choice.

Use the 24 scripted cash profiles from the original control, each with prices alone or prices plus the resulting balance. Also run a scripted loan panel using wallets 0, 1, 3 or 5, days 2, 5 or 8 and zero or one missed meal. Assume 32 available at the bank, no wage, tax or discount, one guaranteed ration in each store and an advance of eight with nine due. Use Classic, Current and Short. The cash and loan populations have different wallets and prompts. Neither represents a sample of real borrowers.

There are eight unequal-price variations for each of the three questions, five descriptions and 24 profiles. For zero-based profile j and call k, interleave the 120 slots by (13j ± 17k) modulo 120, adding for even j and subtracting for odd j. Recheck the 768 overlapping cash decisions against the original results. Record any drift. No account can change. Preserve failed calls and stop on incomplete data.

The [standalone runner](../../mod/CivicObserver/Tests/PriceMenu.cs) checks prompt and seller parity before scoring. Build with [Tests/PriceMenu.cmd](../../mod/CivicObserver/Tests/PriceMenu.cmd) and pass `--check` for a dry run. To score with the local model, supply a new absolute output filename. Use [the independent checker](../../research/price_menu.py) to audit its rows and compare the choices.
