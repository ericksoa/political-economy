# Where does the borrowing instruction belong?

**31 December 2026 UTC · Exploratory addendum.** We chose this question after seeing the [primary study](2026-12-31-framing.md) results and recorded the comparison before scoring its variants. No original outcomes or market rules change.

At the standard fee, every one of 25 retained cases switched from waiting with description 13 to borrowing with 15. That comparison moved the advance, changed where the total due appeared, itemized the fee and changed how each shop's purchase was described. Simply deleting the separate fee amount from 15 did not change any of the 25 choices.

Re-use these same cases to locate the change. Keep the reminder of future eligibility, cash left after the purchase, household context, loan terms and wait action fixed. Cross three edits from 13 toward 15. Add the edit numbers to identify a form.

| Value | Edit |
| --- | --- |
| 1 | Replace the general sentence about choosing a store and borrowing eight with “borrows 8 and” on each funded store action. |
| 2 | Move the total due from the common text to each store choice and itemize the fee alongside it. |
| 4 | Use the shorter purchase wording, omit the redundant posted price and move stock to the end. |

Form 0 must reproduce description 13. Form 7 must reproduce 15. Check exact prompt and menu identity on all 250 shared endpoint calls before inference. Each form gets the same five slots as before. For case j and call k, both zero based, schedule (11j ± 17k) modulo 40, adding for even j and subtracting for odd j. Divide by five for the form, using the remainder for the slot.

Compare each edit with the other two held fixed in all four combinations. Report the directions, conditional effects, store switches, changes when fees increase and sensitivity to rotation and repetition. Report original endpoint drift. This is exploratory analysis of the same 25 cases that motivated the question. No new human validation or independent test set is implied.

[Tests/FramingTerms.cmd](../../mod/CivicObserver/Tests/FramingTerms.cmd) builds the [diagnostic](../../mod/CivicObserver/Tests/FramingTerms.cs). Use `--check` and the absolute path to [framing-probes.csv](../../research/framing-probes.csv) for an offline prompt check. To score with the local model, supply the absolute input file and a new absolute output file. The [checker](../../research/framing_terms.py) reconstructs the cases and the scoring order.
