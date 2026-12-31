# Will a storage bill crowd out wages and orders?

**31 December 2026 UTC · Working capital pilot v1.** Freeze this study and its implementation before scoring. In the [refill study](2026-12-31-refill-results.md), the smallest balance after payroll was 39 credits and the largest possible refill cost 14. The shop never needed to choose between an opening order and another payment. This experiment gives one shop a short-term cash restriction and, separately, a supplier invoice with a deadline.

## Primary comparison

Does the same invoice reduce meals more when North has less cash? In setting A, compute **(Thin − Due) − (Room − Bill)** using cumulative household meals over terms 2–4. First subtract the billed path from the corresponding no-bill control at each cash level. A positive difference between those losses supports the prediction. Zero or negative counts against it. Require a positive sign in all five distinct settings to call the direction consistent.

Measure direct consequences in term 2 and persistence after release in terms 3–4. Keep every original household in every comparison, including homes without work. Report the bill, employment, payroll, requested and delivered inventory, trading suspensions, household purchases, credit and losses. Compare actual missed deadlines separately from default, early settlement and a history with no invoice. Do not infer a credit crisis or contagion from a contract rule.

## Design

Use the [same six settings, practice markets and opening accounts](2026-12-31-refill.md). Two retailers, one warehouse, an input supplier, four homes, a bank and a treasury hold a total of 376 credits. North starts with 137, South 121, and the warehouse 30. Reuse the common first eight-day term including all model answers. Validate the opening against the earlier Refill records. Then score every later branch independently. Apply the ordinary eight-credit material bill, a single round of counteroffers, optional day-one orders, quoted refill ceilings, paid employment, elections and household credit as before. No presses or dividends.

| North in term 2 | Spendable cash cap | Storage bill | Goal at the bid |
| --- | ---: | ---: | --- |
| Thin | 10 | 0 | Profit without running out of cash |
| Due | 10 | 16 | Same |
| Room | 38 | 0 | Same |
| Bill | 38 | 16 | Same |
| Thin2, Due2, Room2, Bill2 | As above | As above | Profit and liquidity |

1. At the second opening, place North's cash above the cap in a separate restricted account belonging to North. Never increase the balance of a cash-poor shop. The restriction is allocated when opening the books, before voting. Voters see their prior receipts only. No shop, worker, creditor or government can spend restricted funds. Return the balance once at term 3. This temporary restriction changes liquidity without changing total cash.
2. In the billed paths, assign a pre-existing 16-credit storage payable to North and the matching warehouse receivable at the same opening. The fee is an experimental liability for a past service. There is no cash, food or current sales receipt when it is assigned. There is no previous sale being charged twice. No other terms or shops receive a bill.
3. North's term 2 bid sees its spendable balance, maximum opening bills at both possible rates, the due date and suspension consequences. Only the stated goal clause differs between each path and its suffixed partner. The warehouse uses the same pricing prompt in all paths. After both contracts are settled but before hiring, a shop able to cover the full invoice may pay now or wait. Below 16 there is no early option. Record that constraint separately. An early payment leaves 22 out of 38. One hire requires 24 plus the existing six-credit inventory reserve. Paying early therefore prevents a hire by construction. Waiting permits but does not require hiring.
4. Pay each accepted wage once. The warehouse can use an early collection toward production. Each eligible shop chooses its opening order using cash after payment and payroll. No new goods move on a bid alone. Charge only for deliveries and process sales, retries and household loans. At the end of day 1, before tomorrow's order, automatically collect the lesser of North's remaining bill and available till. Track the remaining claim as overdue. Collection is not a discretionary model choice.
5. Arrears block replenishment for day 2. Existing shelf stock can still be sold. After day 2 sales, collect again up to the outstanding balance. A cure restores orders for day 3. Write off any remainder and block further inbound deliveries through day 8. Count zero, one or seven days of suspended eligibility. These counts are not estimates of lost deliveries. Restore ordinary access next term and never collect a written-off balance from released funds. South retains its normal options.
6. Reconcile payroll, refills, later payments, the reserve, invoice and both counterparties. Face equals early plus first-close collection plus second-close collection plus loss. Separate supplier credit loss from household bank default. Keep collection out of food revenue and operating margin. Every day must still contain 376 credits and the original 32 rations plus actual production, net of meals eaten.

## Isolated choices

After all settlements, sample North at each eligible Room opening in terms 2–4 from A, B, C, Queue and Labels. Include only histories with at least 38 in carried funds including released reserves, and a warehouse still open. Verify each history against the preceding close. The term 2 histories are opening controls. Treat later histories separately as new evaluation records. No training or policy selection uses these cases.

For each history cross spendable cash of 10 or 38, bill of zero or 16, both goal phrases, and asks of three or seven. Score each of the 16 variants with the canonical order, one menu rotation and the exact original order again. Use the same buyer decision code as the market. These 48 calls per eligible opening are hypothetical offers and restrictions on actual histories, including a hypothetical future release after the final term. They cannot settle any trade. Report changes and directions holding the other factors constant. Separate wording and order effects from changes in cash and debt. Check duplicates and observed response counts before interpreting isolated changes. The sole alternate goal was selected after the earlier study. No prompt is optimized on this bank.

## Verification and limits

Run A, B, C, Queue, Labels and Repeat A with the pinned local Decision 8B. B and C rotate menus, Queue shifts household priority and Labels exchanges retail shopping action names. Check the fresh duplicate against A, excluding timing and run ID. These are linked trajectories and designed tests, not independent population estimates.

Stop on an invalid or missing answer, expiry, broken journal or failed balance check. Record interruptions and date amendments before repeating a failed comparison. Retain negative results. Reconstruct the [market](../../research/verify_liquidity.py) and [isolated offers](../../research/liquidity_probes.py) independently with deliberate corruption tests. Run A in the paused lab, verify costs, outcomes, native balance and browsing request counts, exit without saving, restore settings and verify original files and model shutdown. Only fictional records and code are public.
