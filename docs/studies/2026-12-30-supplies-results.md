# The city kept using household supplies after both shopping trips failed

**30 December 2026 UTC · Two paired live observations.** In both failed trips the household started with zero aggregate resources, received a credit at checkout and continued drawing on it after the game reported a failed path. All **58 post-failure decreases** occurred during household behavior updates and matched the reported use rate exactly. Neither balance received another increase or returned to zero within three game hours. The [predefined descriptive test](https://github.com/ericksoa/political-economy/blob/5c985a36eccafbe357297476dcad67a5dbebbc55/docs/studies/2026-12-30-supplies.md) passed in both loads.

This answers the question for the **shared household resource balance**. We never obtained a unique household quantity for the specific textile or beverage resource. The result does not establish that anyone received, wore or drank the purchased product.

## The closest comparison

Rose and Sterling lived in different one-person households. Both requested 45 textiles from Woven Wool at the same leased building. Each household lost 223 in cash while the company gained 223. The shop's net textile stock fell by three around each buying update. Each household's aggregate resources rose from zero to 222. The one-unit difference between cash and the resource gain is unexplained. These fields have different units.

Rose reached the building about 55 game minutes after checkout. Sterling’s route failed about 25 minutes after his own checkout. At failure his balance was 214. The first three observed decreases took it through **212, 210 and 208**. Each decrease was two, and the reported daily use at each reading was 512. The rule for this game version gives 512 ÷ 256 = 2. At three hours Sterling had 157 and Rose had 156.

### Balances at the same elapsed time from each checkout

| Load and shopper | Trip outcome | Before | At checkout | +30 min | +60 min | +120 min | +180 min |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A · Rose | Visit | 0 | 222 | 212 | 201 | 178 | 156 |
| A · Sterling | Failed path | 0 | 222 | 212 | 202 | 180 | 157 |
| B · Ashton | Visit | 0 | 192 | 182 | 172 | 151 | 129 |
| B · Cedric | Failed path | 0 | 889 | 859 | 829 | 761 | 694 |

Ashton and Cedric requested beverages from the same company and leased site at Crazy Colibri. Ashton’s household had one member, requested 48, lost 192 in cash and gained 192 resources. Cedric’s had two members, requested 96, lost 890 and gained 889 resources. The company gained the corresponding cash amounts. Net stock declines were three and fourteen. The larger order and different daily use mean the closing levels cannot be interpreted as an effect of failing to arrive.

## The test after each event

| Load and shopper | Checkout frame | Visit or failure frame | Balance at event | Subsequent decline | Later rate matches / drops | Three-hour balance |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A · Rose | 28,515,286 | 28,525,289 | 204 | 48 | 23 / 23 | 156 |
| A · Sterling | 28,526,886 | 28,531,473 | 214 | 57 | 28 / 28 | 157 |
| B · Ashton | 28,508,262 | 28,516,779 | 176 | 47 | 24 / 24 | 129 |
| B · Cedric | 28,533,574 | 28,535,643 | 877 | 183 | 30 / 30 | 694 |

- In A the mod removed five destination options from one pending search at frame 28,531,464. The game reported the failure nine frames later, then a going-home purpose eight frames after that.
- In B the mod removed six options at frame 28,535,634. The game again reported failure nine frames later, followed by a going-home purpose eight frames later. Cedric's first three subsequent declines were six each, from 877 through 871 and 865 to 859. Each agreed with 1,536 ÷ 256.
- The intervention used the existing [access experiment](2026-12-30-access-results.md) and left origin, game results, shop, accounts and inventories alone. Neither restricted trip had a matching visit during the observation. A going-home purpose does not by itself establish arrival home or cancellation.
- The two earlier visits and two failures all had 512 pairs of readings around the household system and 32 observed decreases over the full window. Across the four traces, all 128 decreases fit the rate, 105 came after the visit or failure and 58 came after a failed path. There were no other observed decreases, increases or gaps. No observed full or partial opposing cash pair met the [reversal detector](../../mod/CivicObserver/ReverseFlows.cs) rule. A hidden or later transfer remains possible.

The check compares each decrease times 256 with the daily value immediately after that update. The rate can change. At checkout the daily value was zero in all four traces. The final values in table order were 512, 768, 512 and 1,536. Agreement with the reported rate is a consistency check within the game, not independent evidence of a physical handoff.

## Decision for the political economy simulator

**Use a separate item ledger for experiments where delivery matters.** A checkout can create usable aggregate resources even when the trip fails. If a ration never arrives, this game balance can still decline as if the household had supplies. That makes it unsuitable as the sole measure of household food availability, a failed delivery or a welfare loss.

Keep the native cash observations as evidence of the game’s behavior. For a delivery-sensitive study, give each research order an identifier. Record reserved stock, payment, dispatch, confirmed receipt, failed delivery, any refund and actual use separately. Only confirmed receipt adds to usable household units of that product. Track undelivered stock explicitly. Require both sides of any refund and reconcile opening units plus receipts less use and returns to closing units. Use a single payment authority so a native debit and a research record cannot charge the household twice. Start with a shadow ledger that changes no game balances. This is a design recommendation. The new mod measures the native economy and does not impose these new rules.

## Reproduce and challenge the result

Download the [measurements](../../research/supplies.csv) and [Python checker](../../research/verify_supplies.py), or run from the repository root with Python 3.

```sh
python3 -B research/verify_supplies.py
```

The checker reconciles the opening, checkout, event and closing balances, checks reported counts and tests the first three post-event examples per household. A blank item field is unknown. `stock_out` is the target's net stock decline. `daily1` through `daily3` are the daily values immediately after the respective drops. The checker cannot reobserve the game, recover the remaining individual samples or verify the private identity links from merchant labels alone.

The [frozen implementation](https://github.com/ericksoa/political-economy/tree/5c985a36eccafbe357297476dcad67a5dbebbc55/mod/CivicObserver) uses [Supplies](../../mod/CivicObserver/README.md#household-supplies) on two fresh loads of the same [8,200-resident lab save](2026-12-30-receipt-results.md#reproduction-and-limits). The original save and managed game library hashes matched. Cities II 1.7.0f1 on the local RTX 5090. Installed mod SHA-256 `B6BEA8E9495D223FF08B6565DBD631C0179A7E338DA002B81CEC63A3E0A6A53E`. All 91 checked source and command files matched the development copy. Windows passed 402 checks, the separate paired-study and access tests, and the trip, observer, labor, production, neighborhood and retained-choice rehearsals.

| Coverage | A | B |
| --- | ---: | ---: |
| Homes screened per load | 384 | 384 |
| Checkout rows screened before selection, including the selected row | 45 | 55 |
| Passive trips / visits at pairing | 26 / 7 | 29 / 8 |
| Interrupted passive candidates | 0 | 3 |
| Matched cases interrupted / restrictions applied | 0 / 1 | 0 / 1 |
| Pin frame → last observer frame | 28,506,934 → 28,559,670 | 28,506,944 → 28,566,358 |
| Simulation ticks / detected gaps | 52,720 / 0 | 59,398 / 0 |
| Wall seconds per game hour at fastest setting | 106.05 | 106.30 |
| Running frame samples at that speed | 7,021 | 8,062 |
| Frame p50 / p95 in ms | 78 / 79 | 78 / 79 |
| Completed / invalid model calls | 0 / 0 | 0 / 0 |

The two loads did not supply 768 independent households. The same save was reused. Three passive candidates in B were interrupted before matching and did not enter either pair. Each trace ended 32,768 simulation frames after its own checkout. The observer finished on a subsequent buying update, 16 frames after the later cutoff in each load. Times were sampled after the traces while the game continued running. Frame percentiles use the latest 4,096 samples. No model service, prompt or inference spending was involved. Both loads were discarded, the six original save and companion files matched their backups and autosave was restored to five minutes and two slots. Captures and entity identifiers remain private.

The earlier household was chosen because it had already visited. The later household faced the restriction. This was a descriptive comparison with uncontrolled native randomness and different households, times and potential route conditions. Both pairs support persistent use of the native pool following failure. Neither estimates a general treatment effect or identifies consumption by product. Keep [#9](https://github.com/ericksoa/political-economy/issues/9) open for order-linked settlement and [#11](https://github.com/ericksoa/political-economy/issues/11) open for the spending experiment.
