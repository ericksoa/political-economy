# Who received food on day 2?

**Paper reconstruction for [#16](https://github.com/ericksoa/political-economy/issues/16).** Emergency purchases reached three of the four households left without a ration. Reversing the queue changed who missed out. The citywide totals stayed identical.

The [storyboard](first-demo.md) gives the starting conditions. Use these results to check the [offline demonstration](../food-shock.html). The independent paper reconstruction came before the browser comparison.

## Reconstruct the four cases

Districts A and B each have six one-adult households. Each needs one ration daily. All twelve received food on day 1. Ordinary supply is prepaid. Nothing carries over. On day 2, A receives six rations. B receives six under normal supply or two after the disruption.

The city opens with $12. Another commitment protects $6. Fixed policy reserves the other $6 for a possible bus repair. With discretion, the example office can buy missing rations at $2 each, up to the seller's limit of three.

| Day 2 conditions | Ordinary + emergency | Households served | Unserved | Paid to seller | City cash left |
|---|---:|---:|---:|---:|---:|
| Normal, fixed | 12 + 0 | 12 | 0 | $0 | $12 |
| Normal, discretion | 12 + 0 | 12 | 0 | $0 | $12 |
| Disrupted, fixed | 8 + 0 | 8 | 4 | $0 | $12 |
| Disrupted, discretion | 8 + 3 | 11 | 1 | $6 | $6 |

In the last case the seller releases three units and receives the city's $6. All remaining cash is committed. The city can no longer afford the day 3 repair from these funds. In the other cases the repair remains affordable. There is no evidence anyone performed it.

## Find the missing receipt

B-01 and B-02 own their homes. B-03 through B-06 rent. During disruption the first two households in line get ordinary deliveries. With relief, the next three get emergency deliveries.

| Queue and policy | B-04 | B-06 | B renters unserved | All unserved in B |
|---|---|---|---:|---|
| Ascending, fixed | None | None | 4/4 | B-03 through B-06 |
| Ascending, relief | Emergency | None | 1/4 | B-06 |
| Descending, fixed | None | Ordinary | 2/4 | B-01 through B-04 |
| Descending, relief | Emergency | Ordinary | 0/4 | B-01 |

The queue explains the difference in renter outcomes. Tenure alone cannot explain who received food.

> **Two false claims**
>
> “The order left just one household unserved.” Until delivery, four households still lacked a confirmed receipt.
>
> “Both $6 debits paid for the shipment.” The seller received $6 once. A duplicate debit leaves zero city cash, breaches the commitment and creates a $6 discrepancy.

## What the reviewers established

Two AI reviewers worked without the repository or answer key. The first independently reconstructed the four served counts and payments from the opening conditions and caught the duplicate debit.

The second received a two-stage text reading. Before the outcome was revealed, the listener counted four unserved households and three rations ordered for $6. Delivery and payment were still unverified. After the reveal, the listener identified B-06, the lost repair option and B-01 under reversal. The listener inferred no consumption, completed repair or election result.

## Offline browser verification

The project owner approved the stated twelve-household rules and one local HTML file with embedded CSS and vanilla JavaScript for this prototype. It compares a fixed budget with a municipal rule that orders up to three missing rations at $2 each. Only deliveries settle. The supplier failure setting stays outside the purchasing decision. A person can deliberately reveal the setting, so a blind read-through should leave it covered.

On 27 December 2026 UTC the local file ran in an offline Chromium browser. The following observations concern the fictional experiment.

- All eleven in-browser checks passed, including rejection of an invented delivery and duplicate debit. The checks panel summarizes independent cases and may reveal answers. Open it after a blind read-through.
- Two passes covered all 56 closing combinations each. Seven disruption sizes (zero through six), two queue orders, two supplier outcomes and two policies gave 112 branch observations. City totals, district totals, renter shortfalls and receipts matched the expected amounts. These are deterministic checks, not independent empirical trials.
- Selecting all twelve households for each paired comparison kept the public accounts and group totals unchanged. Both maps selected the same household. No resident model or inference allocation exists in this exercise.
- A continuous replay reached the order at 45 seconds with payment unconfirmed, the delivery at 60 seconds with a $6 receipt and the closing chapter at 75 seconds. It ended at approximately 90.06 seconds including the test button click. The browser requested only the local file. Separate checks covered pause, resume, seeking, reversal and supplier failure.
- The first browser pass exposed the result on entry and attributed a failed delivery to a household beyond the order limit. The revised opening starts at day 1, and an excluded household now remains distinct from an intended recipient whose delivery failed.

**Still open.** A timed human reading is pending. Can someone listening distinguish a promise from a receipt and a lost opportunity from a breakdown? The two text reviews were AI reviews. No human study, game session, broadcast or paid simulation call took place. Development work included reconstruction, implementation, review and offline browser testing. Actual Codex token use is unknown.
