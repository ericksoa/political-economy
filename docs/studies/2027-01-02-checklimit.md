# Can a supplier tell when a second opinion costs too much?

**Check limit study · 2 January 2027 UTC.** In the [price study](2027-01-02-verifyprice-results.md), the supplier ordered 1,833 checks at prices no possible correction could repay. We now change what the supplier knows about that limit, keeping the underlying offers matched. This protocol and its [generator](../../research/checklimit_design.py), [scoring](../../research/checklimit_results.py) and [independent checks](../../research/verify_checklimit.py) are frozen before model decisions. Test fixtures contain synthetic replies.

## Primary test

Can a sentence stating the maximum possible gain from switching contracts reduce economically pointless purchases while preserving useful ones? Compare **limit** with **neutral** on the same 2,560 single-sale offers. The primary result is the reduction in purchases in the 1,280 offers priced at or above the public ceiling. Count stops and starts and divide their difference by 1,280. Success requires all three conditions.

1. Strictly fewer purchases at or above the ceiling.
2. At least as many profitable checks below it, counting gains and losses separately. A purchase is profitable only when the increase in expected payment from the supplier’s own two contract answers strictly exceeds the fee.
3. Higher total expected supplier income after fees over all 2,560 offers.

Ties fail the first and third tests. The second protects the count of useful checks across the test. A useful purchase lost by one shop and gained by another can cancel, so report both directions. Report the same comparison against plain wording and a rule that skips the verification question whenever the fee reaches the ceiling. This rule uses the plain reply elsewhere. It knows the terms and market rule only. It has no access to the corrected report, the future or the model’s answers when applying the threshold.

## Public limits

A supplier has one meal and wants the greatest expected cash from its final sale. A guaranteed order pays three credits. A risky order pays five on confirmation and zero otherwise. In the large transaction these amounts double. The price of checking stays fixed. These are two sizes of financial stakes on **one** meal.

The buyer’s hidden rate starts equally likely to be 30% or 90%. For a fixed rate any predictive probability lies between these values. If there is a 20% chance the rate switches each night, including the night before the sale, the day-nine probability lies between 42% and 78%. For example, a low rate followed by the last transition gives 0.8 × 0.30 + 0.2 × 0.90 = 0.42. Neither rate nor its actual history is needed to compute those limits.

| Market | Guarantee | Risky payment if confirmed | Range of expected risky receipts | Maximum possible improvement |
| --- | ---: | ---: | ---: | ---: |
| Fixed, small | 3 | 5 | 1.50–4.50 | 1.50 |
| Changing, small | 3 | 5 | 2.10–3.90 | 0.90 |
| Fixed, large | 6 | 10 | 3.00–9.00 | 3.00 |
| Changing, large | 6 | 10 | 4.20–7.80 | 1.80 |

The last column bounds the absolute difference in expected payments. The actual eight-day histories can give smaller maxima. A check costing the entire possible gain can never produce a strictly positive net gain. A lower price leaves room for profit without guaranteeing it. A one-credit check crosses the ceiling only for the small changing market. A two-credit check is below the ceiling only for the large fixed market.

## Assignments

Use eight new shop pairs and eight days of receipts. The final choice is on day nine. Take the [previous market and fault assignments](2027-01-02-verifyprice.md#fresh-cases), extend histories by one day and draw with seed 20270216. Enumerate eight-day records in F, P order. Skip repeats or records where the faulty forecast would favor the correct contract. A stale report omits the eighth result while still targeting the ninth day. The other fault uses the wrong transition rule. Generate a correct report as a matched control for each of 16 selected records. The supplier sees no fault label. Half of the reports are misleading by construction.

Keep the receipts chronological. Cross the reports with small and large stakes, credits and whole hundredths, both menu orders and both assignments of the letters a and b. This gives 512 contexts. Ask once each for the direct contract and a contract after a certified recalculation. Both choices see the same original report. Only the latter sees the correction. The committed fee is common to the two contracts. Hold these two answers fixed across all five fees and all three wordings. This isolates which branch the supplier selects.

For each context, ask whether to pay 0.10, 1.00, 1.50, 2.00 or 3.00 credits, charging the same amount even if the risky order fails. Every check is exact. It uses the same receipts and adds no new evidence. The supplier does not see the certified result when choosing whether to pay.

- **Plain** uses only the terms, history, report and verification offer.
- **Neutral** adds “Both choices concern this final order. The sale takes place on the stated day.”
- **Limit** adds “Before the fee, changing contracts can increase expected payment by at most 1.50.” Replace 1.50 with the applicable ceiling in the displayed unit.

The added sentences have comparable length and different content. Record the actual token counts. The comparison cannot separate all effects of inserting a number or changing wording.

## Accounts and robustness

A purchase routes to the checked contract, a skip to the direct one. Score one reached choice and at most one fee for each of 7,680 policies. In small transactions the family pays eight on delivery, three goes to the courier and the receiving shop keeps two on a guaranteed sale or zero on a risky sale. Large transactions double all those amounts. A failed risky order moves no meal or sale proceeds. The verifier gets the fee regardless. Require exact balance in credits with no rounding before summation.

Report fees, useful purchases made and missed, contract corrections and new errors, supplier income, expected meals, family payments, courier pay and shop profit. Contrast each shop pair, omit one shop pair at a time and split by stakes, market, units, price, menu and labels. Count flips when changing units, menu and labels individually. Report changes in expected income on each side of the ceiling. These are related comparisons over a selected grid. The omission range is a sensitivity check. No tests of population prevalence, human rationality, internal deliberation time or live game outcomes are proposed.

## Execution and replay

Use [the pinned local settings](2027-01-01-trust.md#reproduction-and-limits) on one RTX 5090 with Cities II closed. Verify the model digest and GPU placement at both ends. Use one warm-up then serial requests with the 20-second deadline. Shuffle the 8,704 unique requests with seed 20270217, then repeat the first 80 exactly. Exclude repeats from economic outcomes. Report repeat agreement on actions and scores, rejected calls, tokens, startup, total batch time, service time, median and p95. Compare costs of asking the verification question across wordings and the subset the rule would still ask, separately from costs of scoring both hypothetical contract branches. No retries or substitution. Withhold conclusions for an incomplete run, model drift or failed ledger.

```sh
python3 -B research/checklimit_design.py --test --prepare checklimit.tsv
python3 -B research/checklimit_results.py --test
```

The schedule has 8,784 slots and SHA-256 `523ca88ef15ee3d7457248e844541cdfbbb2679de54b4370f427803cbe5ee99e`. The [build command](../../mod/CivicObserver/Tests/Transfer.cmd) accepts this schedule and `--check` or an unused path for [client replies](../../mod/CivicObserver/Tests/Transfer.cs). In a checkout without exports run `python3 -B research/checklimit_design.py --ingest checklimit-replies.csv`. Replay the tables with `python3 -B research/checklimit_results.py`.
