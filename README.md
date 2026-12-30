# Political economy in a city of five million

*A private research project exploring how to follow one resident through Cities: Skylines II and test competing explanations of what happens to an entire city.*

A factory installs a machine. Output rises, the evening shift gets shorter and the price of the product falls. Who gets the gains? A researcher should be able to follow a worker home, inspect what changed in the household budget, and find out whether people in similar circumstances turned out to vote. Then they should be able to return to the same starting city and change one condition.

## Play Cities II with Nemotron Mini

On the Windows desktop, open **Cities II + Nemotron** and choose **Play** if the launcher appears. Load a city, pause, select a resident, and use **Pin → Neighborhood** in Civic Observer. Choose **Council and labor market** for employer contracts or **Council only** for the existing neighborhood fund. Read the transfer limits first. For shopping only, choose **Household** for one family or **Building society** for one association. Resume play. **Stop**, **Release** or a reload ends the session. Game saves and autosaves work normally. Code mods disable achievements.

The [installed mod and local launcher](mod/CivicObserver/README.md) let up to 24 households in two buildings elect a representative every three game hours. Their elected program divides up to 60 in actual game money between hardship relief and a paid neighborhood survey. Two households fund it through direct assessments. The optional labor market adds short demand reports, competing wages and collective bargaining. Each of two firms can pay up to 120 per term from its own game cash. Cities II controls regular employment. An adult can allow a ready shopping request or hold it for one buying update. Cities II decides the item, destination, price and settlement. The model can change timing without improving the household’s finances.

[Labor market](docs/labor-market.md) · [Neighborhood evidence](docs/neighborhood.md) · [Building society](docs/building-society.md) · [Household gameplay evidence](docs/live-household.md) · [Model comparison](docs/agency-results.md) · [Psychological hypotheses](docs/life-course.md)

## Demonstrate effects of rent control

[Open the housing comparison on this Mac](http://127.0.0.1:8765/) while its local server is running. For setup, assumptions and limits, read the [rent control guide](docs/rent-control.md).

Follow families across **30 years** in two cities with 108 opening homes each. Live Nemotron Mini choices determine renewals, moves, rent offers, repairs and construction. At the beginning of year three Mayor Lina Reyes signs an annual 3% renewal ceiling in one city. New leases remain at market rates. The other city continues without the cap.

Choose **Run both cities**. In **Families through time**, pick a birth, separation, relocation or retirement. Use **Next lease choice** to see how that household responds. When a dependent starts a household at 21, follow the link to compare the two generations. Check bedroom needs, crowding, travel and moving costs alongside rents.

Keep the tab open. The full 360 months can take several hours. The browser holds the comparison in memory, pauses on failed inference and discards the run on reset or reload. This example has no game connection or broadcast. The guide separates the [new family experiment](docs/rent-control.md#follow-a-family-across-30-years) from the previous ten-year results.

## Try the offline food experiment

Download [The missing shipment](food-shock.html) and open the file in a browser. Everything runs inside that one file. No installation, server or credentials are needed.

1. Choose **Play 90s replay** or jump to **Order**. Can you tell whether B-04 has received food?
2. Choose **Delivery** and select any house on either map. Inspect the same household in both histories and compare the public payment with the seller's receipt.
3. Reverse the queue. The number of rations stays the same but the identity of the excluded household changes. Set emergency delivery to **Failed** to see why an order cannot establish a payment.

[Read the rehearsal and verification record](docs/rehearsal.md). This fictional exercise has eleven in-browser checks. The separate factory examples have eight Python tests. The food exercise has no model calls. The housing experiment above uses live local inference. The in-game household feature is separate. No election, broadcast or five-million-person experiment has run.

## The shared view on Twitch

The intended viewing experience is a continuing, human-hosted broadcast of the city on the owner's RTX 5090. Imagine following B-04 on the shared camera while another viewer checks what happened to B-06 in the household explorer. Neither viewer can change the experiment. A human player’s decisions must be distinguished from later claims about autonomous government.

**[Read the 90-second running order and recovery tests](docs/twitch.md).** The local rehearsal is ready for a human read-through. Streaming, recording, accounts, credentials and deployment remain outside its scope. Continuous availability still needs evidence.

## A city that governs itself

The long-term goal is for simulated public institutions to handle budgets, zoning, infrastructure and services. A person sets the conditions and timing of an experiment, then follows its consequences from citywide demographics down to an individual life. Imposing a supply shock and measuring electoral change is a different study from setting political sentiment directly.

The [first demonstration](docs/first-demo.md) compares two responses to one missing food shipment. A resident gets food in only one future. A bus repair loses its funding. Who else did the city leave out?

- [Development and experiment budget](docs/budget.md) allocates the next effort across the backlog, separates runtime calls from development usage and gives conditions for spending more.
- [Permissions and evidence](docs/clearance.md) separates independent work, supported modding, unattended control and a possible future showcase.
- [Rehearsal review](https://github.com/ericksoa/political-economy/issues/16) needs no game, provider or hardware deployment. The proposed first slice is 8% of a future development allowance. No spend has been authorized.

## Start with a result you can check

Read [the factory accounts](docs/factory.md) and run the checks from the repository root with Python 3. They use only the standard library.

```sh
python3 -B test_factory.py
```

In the example, output per paid hour rises 60%. Workers lose $100 of pay and save $80 on the same basket of goods. They end with $20 less cash. At posted prices their cash is equivalent to 40 units, up from 36.7. Only 30 units remain in stock, up from 10. The answer to “Are they better off?” depends on what happens to rent, debt, employment and the rest of the basket.

Giving workers $50 of dividends raises their balance. But if they would also have received $50 without automation, it changes their loss from automation by **zero**. The [missing comparison](docs/experiment.md#a-comparison-that-can-reveal-an-interaction) explains why a better outcome in one branch can mislead.

## Research charter

The aim is to study how production, ownership, prices and political power interact over time. The long-run target is a population of five million with enough continuity to distinguish job loss from migration, a visit from a sale, and a campaign promise from a paid benefit.

| Researcher's question | Where to look |
|---|---|
| Which theories disagree, and what observation could change our minds? | [Smith, Ricardo, Marx, Keynes, Friedman, Hayek, Fair and Ostrom](docs/theories.md) |
| What changes across branches? How could citizens change the rules? | [Automation, ownership and the ballot](docs/experiment.md) |
| Who acquired an asset, who owes money and where did the cash go? | [Factory balances](docs/factory.md) and [rent, default and external trade](docs/boundaries.md) |
| Can we follow a particular person and influence a real purchase? | [Account observations and timing](docs/transaction-attribution.md) |
| What could an observer see and challenge? | [Street, household and city views, with possible NemoClaw roles](docs/observatory.md) |
| What would make a result credible outside the simulation? | [Empirical benchmarks, controls and failure criteria](docs/validation.md) |

### What would count as progress?

1. **Arithmetic.** Find a missing counterparty, an unfunded payment or a wrongly credited household even when a citywide total looks right.
2. **Agency.** Show that a decision changed an identifiable outcome relative to repeated controls. A rendered journey alone establishes movement.
3. **Political consequences.** Trace a material change through information, participation, collective choice, funding and subsequent action. Show who lost and who was excluded.
4. **External evidence.** Compare a predeclared prediction with held-out observations and simpler explanations. Preserve failed predictions and unresolved disagreements.
5. **Scale.** Report unique people, actual game residents, visible movement, decision throughput and simulated time per wall hour separately. Quantify how scale changes coverage and conclusions.

The [five milestones](https://github.com/ericksoa/political-economy/milestones) and [work map](docs/work.md) connect these tests to individual issues, dependencies and evidence. Work on economic examples and empirical design can proceed independently of access to the Windows PC.

### Decisions still belonging to the researcher

Two very different studies could show a worker buying groceries. In one, the game settles the purchase and the experiment verifies it. In another, a separate economic experiment settles it and the city depicts the trip. A division of responsibility by activity is also conceivable. Each supports different claims and creates different opportunities to count a transaction twice. The same question applies to employment, credit, ownership and elections.

The owner approved Python 3 standard-library checks for the fixed accounting examples and one local HTML file with embedded CSS and vanilla JavaScript for the twelve-household food experiment. For rent control, the owner separately approved a 360-month paired simulation with matched family events and two-stage tenant choices in HTML, CSS and vanilla JavaScript with a loopback-only Python server and direct calls to local Ollama. Those choices apply only to the respective exercises. The larger simulation and its interfaces remain open. The deployed Windows integration covers personal gameplay with one pinned household. Wider deployment, external communication and publication require separate authorization.

This repository is private. Keep personal connection details, game binaries, private keys, raw saves and restricted datasets out of the research materials.
