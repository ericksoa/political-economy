# Can emergency credit keep food moving?

**31 December 2026 UTC · Credit market pilot v1.** Freeze the comparison and implementation before scoring. In the [working capital study](2026-12-31-liquidity-results.md) all three defaulting shops had already refused to trade. Suspension could prohibit a delivery nobody had agreed to make. This pilot moves the shock after bargaining and checkout.

## Primary question

Does waiving suspension increase North's actual receipts of food under an existing contract? In setting A, sum North's units **delivered on days 2–8 of term 2** under Grace and subtract Stop. Positive supports the prediction. Zero or negative counts against it. Require a positive difference in all five distinct settings to call the direction consistent. Report signed contracts, first-close arrears, remaining shelf stock, orders, supplier inventory and shipments. If a pair has no active agreement, no arrears or unequal starting states, report the raw outcomes and flag the comparison as unidentified. Never replace an inconvenient trajectory.

Secondary contrasts compare Offer and Line separately with Stop. Plain measures the whole shock. Grace versus Line helps separate restored access from financing, but payments and messages can both change. Count North and total deliveries separately. Follow the four original homes through term 4 regardless of job status, reporting meals, private spending, paid work, payroll, loan flows, outstanding debt, household write-offs and election outcomes. Trace one household. Compare the immediate term with the two terms after cash is released. Record supplier receipts and losses, warehouse output and margin, household credit and the bank's exposure separately. An unpaid claim alone does not establish contagion.

## Matched markets

Use the [earlier Room opening](2026-12-31-liquidity.md) with the same practice markets, four eight-day terms, two stores, one warehouse, material supplier, bank, treasury and four households. All 376 cash credits stay in these accounts. Count rations as 32 plus production less consumption. Term 1 is shared. Later questions receive fresh replies. In term 2 North starts with at most 38 available and its remaining cash held until term 3. Preserve Room's opening message that no bill is due. A surprise retrospective storage assessment overturns that assurance only **after** day-one sales, household credit and consumption, before forecasting and ordering. Participants cannot anticipate the new rule. The original shipping constraint on days 4 and 5 remains.

We deliberately chose the dose using previously observed Room tills of 39–54. An assessment of 48 and protected operating cash of eight would leave an initial gap of 2–17 in those states. Eight covers one unit even at the highest quote. This is a designed stress test on known histories. We make no estimate of how often a shop encounters these conditions.

| Path | Surprise charge | Action on arrears |
| --- | ---: | --- |
| Plain | 0 | No action. Check continuity with Room. |
| Stop | 48 | Suspend receipts from day 2 until cured. |
| Grace | 48 | Waive suspension for the term while keeping both collections. |
| Offer | 48 | If fully fundable, ask North to take or pass on a bridge loan. Otherwise apply Stop. |
| Line | 48 | An automatic standing facility draws the full gap if funded. Otherwise apply Stop. |

1. The warehouse collects up to 48 from North's cash **above eight** after day-one checkout. The operating floor only limits these collections. It can be spent on deliveries. No food changes hands for storage. In all billed paths the gross gap precedes any financing.
2. The existing bank first serves household loans in their normal sequence. In Offer and Line, a positive gap no larger than the remaining bank balance is eligible. The bank pays the exact gap directly to the warehouse. No partial advances, new deposits or new goods. A funded payment clears arrears and preserves the contract. In Offer the model chooses whether to borrow. Line is a separate institutional rule. The bank follows the stated lending rule in both.
3. With an unpaid gap the warehouse collects again after day-two sales, subject to the same floor. A cure permits receipts from day 3. Write off any balance. Under enforcement that blocks all further receipts this term. Existing stock can still sell. Grace never blocks orders. South remains eligible throughout.
4. After day-eight sales and household loan decisions the bank collects from North's entire available till up to principal plus a one-credit fee. Write off the remaining claim before the held cash returns. Report principal loss separately from any unpaid fee, crediting principal first. No unpaid claim is a cash outflow at write-off. Release the held balance once at term 3.
5. A bank loan can reduce funds available to households. Check whether a household otherwise eligible for an eight-credit loan faces insufficient bank cash, and whether adding back the outstanding principal at that decision would restore eligibility. This is a mechanical check on a given history. A missed opportunity does not prove the household would have taken the loan. Compare consumption and production across whole paths. No native cash changes or human calibration are claimed.

## Runs and checks

Run A, B, C, Queue, Labels and Repeat A in that order on local Nemotron 3.5 Decision 8B. B and C rotate menus, Queue changes household priority and Labels swaps shopping action names. Use the fixed [decision and collection rules](../../mod/CivicObserver/CreditStudy.cs), [runner](../../mod/CivicObserver/Tests/Credit.cs) and [independent replay](../../research/verify_credit_market.py). Check every pre-shock sequence against Room, compare the fresh repeat excluding timing and run identifiers, and report variation across settings. The settings are designed perturbations and the households interact. Do not use either as independent statistical replications.

Stop on an invalid or late reply, broken ledger or missing record. Keep partial runs, disclose failures and date amendments before retries. Check every close, protect against duplicate payments and challenge the replay with corrupted inputs. Distinguish scripted boundary cases from actual model decisions. Re-run A in the paused disposable city, compare all 20 views and call counts, and check that browsing sends no new questions. Discard the session, restore autosave, verify original saves and close the local service. Only code, fictional records and reports enter the public repository.
