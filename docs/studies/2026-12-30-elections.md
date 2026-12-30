# Do personal receipts change the government that takes office?

**30 December 2026 UTC · Binding elections pilot v1.** Freeze this protocol and the source before the first new model calls. The [advisory experiment](2026-12-30-policy-results.md) left policy assignment outside the vote. Here the four votes must be counted before the market can collect a tax or pay a subsidy.

## First test

Compare the **winner of the second election** in the receipt and name-only paths for presentation A. Both start from identical opening ballots, government, market and receipts. Does adding each household's own record to the next ballot change the winning platform? The same winner counts against a decisive effect, even when one or more votes move. Also report the number of individual switches, whether either path replaces its incumbent, the tax collected, aid paid and meals served. Record each later winner without selecting only elections that changed the result.

The engineering test requires four valid votes before any levy, the correct winner, and exact agreement between that government's market and the matching fixed-policy market for the same term. A change of government must switch the rules immediately before the first prices of the new term. A failed or expired ballot must stop the run without opening that term. Demonstrate switches and ties in scripted checks even if none appear in the AI series. A scripted change does not establish a model response.

## Constitution and timing

Each of four continuing household roles casts one vote for a single-issue government. The largest count wins, including 2–1–1. In a 2–2 tie the existing ballot of a rotating chair decides between the tied platforms. The chair is Home 1 in term 1, Home 2 in term 2 and so on. No extra vote is cast. Require all four valid choices. There are no parties beyond these platforms, no campaigning, abstentions, coalitions or legislative vetoes.

| Winning platform | Opening taxes for homes 1 to 4 | Benefit at each completed meal |
| --- | --- | --- |
| No tax | 0, 0, 0, 0 | None |
| Targeted | 0, 4, 12, 16 | Four credits for Home 1 only |
| Universal | 0, 4, 12, 16 | One credit for any home |

The [existing market rules](2026-12-30-policy.md#four-budgets) apply for eight days per term. Firms price, forecast and order. Households choose where to buy and can try again after losing stock. The shop receives the posted price. The levy and discount determine who pays. The total starting funds of 200 and stock of 32 must reconcile in each term.

1. Run two normal practice markets to create the same two private shop records for all subsequent terms. Never expose voters to the practice accounts.
2. Hold the opening election. Each voter sees its endowment, its tax under either program and the rules. The first election is shared by both political paths. Winners govern all eight days of term 1.
3. At the close of each of terms 1–3, ask the four voters to choose the next government. **Receipts** gives each voter the incumbent policy plus its own last term's meals, taxes, aid, private spending and closing cash. **Name** identifies only the incumbent in addition to the common opening facts. Neither reveals other votes, other homes' experience, the coming supply limits or the other path. Use the earlier [ballot wording](../../mod/CivicObserver/PolicyStudy.cs) to keep the action menu comparable.
4. Enact the winner before any transactions in terms 2–4. Only in term 2, cut the delivery limit from four units to one on days 4 and 5. No vote is taken for an unobserved fifth term.
5. Compare each term with three markets that always apply no tax, targeted aid or universal aid. Each is recomputed on a separate ledger. Keep economic openings identical, including the common shop records. Matched questions for the same actor, stage, menu and information within a term share one choice. Clear all answer caches between terms. An elected path runs before the fixed comparisons. No winner is selected by comparing economic outcomes.

Households keep their role. Each term starts with fresh endowments, shelves and treasury. Closing cash, stock and unused grants are reported and do not roll over. The previous government and the personal information on the next ballot are the only channels for political feedback. These are repeated budget experiments, not a simulation of accumulated wealth. Only the second election is a direct comparison after an identical past. Once the histories diverge, later differences include the effects of earlier governments.

## Evidence and stopping rule

Run six [standalone series](../../mod/CivicObserver/Tests/Elections.cmd) in order A, B, C, Queue, Labels and Repeat A. As in the policy pilot, B and C rotate the order of all choices, Queue shifts household checkout priority by two places, and Labels exchanges the visible retail names while preserving physical ownership and position. Repeat A starts fresh. Print the full sequence of governments, ties, individual ballots, priced purchases, taxes, aid and household meal totals. Compare first-term, restricted-term and subsequent outcomes and sum over 32 modeled days. Compare matched paths and ranges across the five settings. These are related observations of one model, not samples of real voters. Keep ballot changes, government changes and economic changes separate.

Use the pinned local Nemotron 3.5 Decision 8B on the RTX 5090, cloud disabled and loopback only. Use validated top-scoring actions with no model seed, sampling or substitute policy. Stop on an invalid or expired choice (20 seconds), broken history or failed account audit. Preserve failures and date any revised protocol before a new run. Count fresh calls, reuses, tokens and elapsed time. The [checker](../../research/verify_elections.py) must recount elections independently and reconstruct every daily account. Check the new path and the earlier advisory market separately.

Run A in the paused disposable lab and inspect the observer, ballots and previous-term evidence. Browsing must not issue new calls. Return to the pin, exit without a trial save, verify the six original files, restore autosave and confirm service shutdown. The [elections](../../mod/CivicObserver/ElectionStudy.cs) govern simulated accounts only. Keep all captures private.
