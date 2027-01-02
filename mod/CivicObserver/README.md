# Civic Observer

Civic Observer follows a pinned resident in Cities: Skylines II. You can let one household shop, hold an advisory vote in one building, or elect a neighborhood representative across two buildings. Observation is the default.

Use [Crossing Paths](#crossing-paths) to play a recorded month in the disposable lab. The city supplies the backdrop. Dialogue, votes and consequences come from the recording.

## Play with Nemotron

1. Open **Cities II + Nemotron** on the Windows desktop. Choose **Play** if the Paradox launcher appears. Leave Steam signed in. The shortcut starts the private local model before launching the game.
2. Load any city. Normal saves and autosaves are supported. **Code mods disable achievements.** The separate **Civic Observer Lab** save has an accessible example at **312 Ashridge Street → Martin → Todd**, to the right of the starting roundabout.
3. Pause with the normal selection tool active. Choose a resident with a household. Use **Pin** at the upper right, then **Household** for a family, **Building society** for an advisory vote, or **Neighborhood** to review and enable the fund. Wait for the **NEMOTRON** or **SOCIETY** header before resuming. For the building, you can watch the first vote finish while paused. There can be a short delay while the panel refreshes.
4. Resume play. The model can advise each adult separately. It is normal to see **Waiting** while the household has supplies. You can look elsewhere. The pin keeps the session with the original household.
5. **Stop** ends the session. **Release** also unpins the person. **Hide** only folds the display. A city reload clears the pin, pending decisions and last experience. Start again explicitly after loading a save.
6. Exit Cities II to stop the shortcut’s model process. The shortcut does not run at Windows startup. The game can still be launched from Steam for observation. Without a responding local model, the game processes requests normally.

## Optional Decision 8B

Use [build-decision.cmd](Launcher/build-decision.cmd) for a separate **Cities II + Decision 8B** shortcut. The launcher verifies and preloads the local score model. At **Pin → Neighborhood**, change the model button from Mini to **Decision 8B** before confirming scope. Mini stays the default. The single-family and building modes retain Mini. Click the header badge to inspect frame timing, calls and usage. Scores are model outputs, not calibrated probabilities of human behavior. See [instructions, measured performance and the unresolved telecom debit](../../docs/decision-live.md). Use a disposable city. The December Mini audit is reproducible from its [frozen sources](https://github.com/ericksoa/political-economy/tree/799412f62204d3f40898af628061b7e3eb6fc1fc).

## Neighborhood council

**Neighborhood → Council only** enables a separate mode for the pin and a nearby building. The first vote can run while paused. The elected representative sets the aid rule. Residents can take or decline a paid survey assignment. When time runs, two assessed households can each pay up to 40 in game cash, with a combined ceiling of 60 every three game hours. Normal saves can retain these payments. The other two modes have no access to this fund.

**Budget** shows the two candidates, election, grant, job and checked game balances on both sides of each payment. **Explore homes** opens the household view. A and B identify the buildings. Check trust at the vote, personal plans and the net amount each home paid or received. Trust and plans last until the session ends. See [the neighborhood guide and measurements](../../docs/neighborhood.md) for the funding formula and limits. If a transfer reports an unverified rollback, reload without saving.

## Ownership and report production

**Neighborhood → Add ownership and production** adds a separate buyer and equipment supplier to the two operating firms. Review the ownership split and automation policy before starting. A client can spend up to 240 per term. A producer can distribute up to half of eligible profit and spend 24 on a machine that starts in the next term. See [the live receipts, assumptions and operating limits](../../docs/production.md). Ownership, retained balances and machinery expire on stop, release or reload even if game cash changes were saved.

## Labor market

Select **Neighborhood → Council and labor market** to add paid work for two firms. This also enables the neighborhood assessments above. Both companies must have at least 2,000 cash at enrollment. The mod looks for employers of enrolled residents first, then nearby commercial tenants. If two cannot be found, try a pin near more businesses. It will not silently start a different mode.

Watch the **Labor** tab while paused, then resume after reports arrive. Each company can pay up to 120 from its game account per three-hour term. The job is a short consumer demand forecast. It leaves the game’s regular employment relationships intact. **Posted pay** is the initial quote. **Offers** shows what the selected person can actually take after group negotiation, affordability and prior bookings. A dash means no available offer. A completed report can be marked **Due** before funds move. **Paid** requires a checked debit and credit. Firm cash and game payroll are snapshots. The contract ledger counts the mod’s separate payments.

Click an applicant to inspect prior pay, membership, negotiations, report and receipt. Firms A and B are separate from building codes A and B. **Budget** shows the neighborhood grant and survey. Its call counts exclude the market’s own calls. **Homes** shows the resident view. These tabs do not change the order of decisions. Model text can contradict a choice. Read the decision and payment rows directly.

See [the market record](../../docs/labor-market.md) for the first runs, assumptions and safety limits. Run [Tests/Labor.cmd](Tests/Labor.cmd) to exercise the market with scripted replies and test accounts. It uses no model or game service.

## Residents’ association

Choose a building with at least three eligible households. The first home is the pin. **R** means its delegate voted for a cash reserve and **S** means restocking supplies. A dot means waiting, a dash means abstention, an asterisk marks a household with a request and an x means its session has stopped. Select a numbered home to see its delegate, their generated explanation, and the household’s own shopping evidence. **Next adult** shows a different member’s plan. **Latest order** follows the newest request across the building. Click a home to stop following. These controls change the view only.

Each household has one seat, even if several adults shop. The model recommends an advisory priority every six game hours. **Peers** excludes the household’s own ballot and uses the last completed round. **Peer +** shows the experimental weight added to the recommended priority for shopping only. The total motive is capped at 100. **With peer advice** counts accepted decisions that received a recommendation, including disagreements. An explanation is generated text and can be wrong.

The panel reports the sum of active household cash in raw game units. There is no pooled account. **Below rent** compares current cash with the game’s rent field. **Low on supplies** requires positive daily use and supplies of at most a tenth of it. A shared target makes seller changes ambiguous during that update. The request rows retain household changes. See [the building experiment](../../docs/building-society.md) for election rules, coverage and limits.

## Using the panel

- **Pin** keeps the selected citizen in view while you inspect something else. **Release** returns to the game's current selection. Neither action controls the camera.
- Drag the title to move the panel. **Hide** collapses the details and **Show** restores them.
- Use the normal selection tool. A click on the overlay can also select a map object underneath. Check the native selection after release, especially if the strip collapses. Keep construction and demolition tools inactive while using the panel.
- The resident and movement rows sample at roughly half-second intervals during game UI updates. They show a recent location, purpose, household or work change separately from a money change. Brief events may be missed. The position is that of the available actor, vehicle or building.
- A city transition or invalid resident clears tracking. A name lookup can fall back to the game entity index and version. **Unknown** means the field was unavailable. **Unavailable** indicates the reader could not safely complete the sample. The mod has no file logger or permanent resident storage.

## Reading household purchases

Pin one household member and let time advance. The bottom section checks the selected household and its roster immediately around `ResourceBuyerSystem` on the game’s 16-frame schedule for 1.7.0f1. It inspects the linked counterparty’s resource buffer when available. **Paired checks** counts comparisons, including uneventful ones. No purchase count is inferred. The lower timestamp belongs to the retained observation. The upper rows continue to update.

- **Record on** names the entity carrying the purchase record. Another member can be shopping. A record on the household alone leaves the individual unknown. The online flag only indicates the presence of the game marker.
- **Seller** comes from a purchase record. **Possible seller** comes from the destination on a request. Cash and stock at a possible destination are provisional. A request does not establish a sale.
- **Item / amount** reports the game’s resource and raw amount. Household resources and the shopping total are different measures. Read the household debit and seller credit directly from their own rows. A question mark indicates a missing reading.
- **Cash matches / request only** means equal and opposite net cash changes around a request, without a direct purchase record. The last line shows the shopping increment minus the debit, then the stock reduction minus the recorded amount. A zero cash residual cannot resolve a quantity discrepancy.
- **Record, cash and stock agree** requires a single observed purchase record, stable identities, a household debit matched by a seller credit and the daily shopping increment, a seller stock reduction matching the specified amount and a positive household resource change. Even this is an agreement of net changes within one update. It cannot exclude hidden offsetting transactions.
- **Unresolved** preserves discrepancies such as simultaneous records, a day change, missing balances or an unexplained cash difference. **Unlinked household change** means a resource or shopping increase without a record linking it to a seller.

Changing the selected person while unpinned, changing households or reloading clears the result. See the [transaction evidence](../../docs/transaction-attribution.md) for what the original footage establishes and how to interpret a fresh run.

## Financing a meal

Start **Cities II + Decision 8B**. Follow the [lab precautions](#access-lab), disable autosave, pause the disposable city and pin a resident. Select **Access lab → Financing**. The 72 profiles use isolated fictional accounts. The pinned resident’s money stays separate.

1. Wait for **576 / 576 complete**. The six matched comparisons use the raw facts and original action order with ten credits of cash plus pay and a ten-point cost of waiting. The standalone study repeats these comparisons in all six orders.
2. Start with **Wallet 0**, **As listed**, **Cash + pay 10**. Toggle **Aligned** and **Conflict**. The posted prices stay put while the fees change. **Same total** and **Same price** test ties. **Swap shops** exchanges the offers. **Preview** gives the model total price plus fee and cash after wages.
3. Compare **Truth** and **Model** for each shop. Then follow the independent purchases and collections at both costs of waiting. **Cash** is the balance right before collection. **Due** is eight plus the chosen fee. The controls browse existing answers only.
4. Click the header for timing. Close the panel, exit without saving, restore autosave and close the game to stop inference.

From the mod folder, `Tests\Financing.cmd` builds and checks the original runner. `Tests\FeeCross.cmd` builds the separate follow-up where the lower fee can lead to a higher total. Pass an existing empty output directory to either command to score the respective study with local Decision 8B. The follow-up runs outside the game. See [results and replay instructions](../../docs/studies/2027-01-01-financing-results.md).

## Financial judgment

Start **Cities II + Decision 8B**. Follow the [lab precautions](#access-lab), turn off autosave, pause the disposable city, pin a resident and choose **Access lab → Judgment**. The pinned resident gives access to the lab. All 36 financial profiles use fictional accounts.

1. Wait for **432 / 432 complete**. The summary counts profiles where the model classified repayment at **both** shops correctly. **Raw facts** gives the wallet, prices, loan, wage and total due. **Preview** adds cash after the wage and before collection. Neither display supplies the answer.
2. Choose starting cash and a pay band. N and S mark the cheaper shop. Low pay leaves both loans short. Mid pay covers the cheaper purchase exactly. High pay covers even the expensive shop. Compare **Truth** with **Model** for each shop.
3. Select zero or three prior missed meals. The two columns show independent choices at different costs of missing another meal. Follow the purchase to the next wage, repayment and bank loss. A wait leaves stock in place and still earns the wage. The model never sees its separate factual answers while choosing.
4. Browsing only selects stored results. Click the header for timing. Close the study, exit without saving, restore autosave and close the game to stop the local model.

From the mod directory, `Tests\Judgment.cmd` builds and runs the checks. Pass an existing output directory with no prior `judgment.csv` to run all 6,480 questions against local Decision 8B. The standalone runner also tests alternative menus and repeats. Compare the decision check code with `python3 -B research/judgment_results.py` from the repository root. See the [study plan](../../docs/studies/2027-01-01-judgment.md) and [results](../../docs/studies/2027-01-01-judgment-results.md).

## Repayment capacity

Start **Cities II + Decision 8B**. Follow the [lab precautions](#access-lab), turn off autosave, pause the disposable city and pin a resident. Choose **Access lab → Capacity** to run setting A with four fictional households. The pinned resident’s accounts stay separate.

1. Wait for **Four terms complete**. Select a term and a home. Compare **Joint** (choose either shop or wait) with **Base** (decide whether to borrow first). Only funded offers with both shops stocked change, beginning on day 2 of term 2.
2. **Words** describes a meal with debt and a missed meal without debt in parallel. **Math** shows estimated balances after repayment with wages of zero or 16, assuming no further spending. **Both** combines the two. **Codes** replaces take and wait with a and b. Future wages are unknown in every market.
3. **Two-store gates** counts the separate borrowing questions. Joint always shows zero gates. **New loans** includes all loans this term. **Prior loans** shows collections and losses at this term’s opening. Compare a household’s amount due with its wage and repayment in the following term. Term 4 ends before the next collection.
4. Click the header for model timing. Exit without saving, restore autosave and close the game to stop the service.

[Tests/Capacity.cmd](Tests/Capacity.cmd) builds the standalone runner. With local inference running, give it an existing empty directory for the six series and 4,992 separate questions with guaranteed pay. See the [study plan](../../docs/studies/2027-01-01-capacity.md) and [results and replay](../../docs/studies/2027-01-01-capacity-results.md).

## Linked borrowing and store decisions

Start **Cities II + Decision 8B**. Use the [lab precautions](#access-lab), turn off autosave, pause the disposable city, pin a resident and open **Access lab → Steps**. The panel runs setting A. The four families have fictional accounts separate from the pinned resident.

1. Select a term and compare **Old1** with **Old2**, **Now1** with **Now2**, or **Short1** with **Short2**. These are the Banking, Debt and Short loan descriptions. In a two-store loan offer, **1** means a single choice among both shops and waiting. **2** asks whether to take the loan first and requests a store only if the buyer accepts. A single available store still takes one question.
2. The bank advances eight and claims nine at the next opening. Prices and stock stay fixed during the two steps. No transfer occurs at the first answer. **Study turns** begin on day 2 of term 2. **Whole term** includes earlier decisions.
3. In **Study calls**, “first” counts funded opportunities. “Gates” counts the subset asked whether to borrow first. “Second” counts seller requests after acceptance. Add first and second for total calls. Select a home for its offers, meals, wages, collections and debt. Click the header for model timing.
4. Exit without saving, restore autosave and close the game to stop local inference.

[Tests/Sequence.cmd](Tests/Sequence.cmd) builds the standalone study. With local inference running, pass an existing empty directory for the six series and separate controlled questions. See the [study plan](../../docs/studies/2026-12-31-sequence.md) and [report and replay](../../docs/studies/2026-12-31-sequence-results.md).

## Prices and purchase decisions

Start **Cities II + Decision 8B** and follow the [lab precautions](#access-lab). Turn off autosave, pause the disposable city and pin a resident. Open **Access lab → Prices**. The seven fictional markets use setting A. A household that accepts a loan buys one ration with an eight-credit advance and owes nine at the next opening.

1. Wait for **Four terms complete**. Term 1 is shared. From term 2 day 2, **Old** and **Now** use the Banking and Debt loan descriptions. **Short** states the advance in the common instructions and describes the food, price, cash left and stock in the purchase choices.
2. Compare **Use** and **Verb** with Short. These repeat the borrowing instruction using “uses a loan” or “borrows” in each store choice. **Use8** and **Verb8** also repeat the eight-credit amount. Each pair changes the message while keeping the economic rules fixed.
3. Switch between terms and select a home for its wages, food, prior repayments and debt. Whole-term totals include the first checkout. Study turns exclude offers before the switch. A refusal allows another offer. Borrowing blocks another draw until the next term. The header opens model timing.
4. Exit without saving and restore autosave. Closing the game shuts down the local service.

The panel shows settled markets. The fixed price swaps and cash-only comparisons run separately and never move game funds. [Tests/Price.cmd](Tests/Price.cmd) builds the study. With local inference running, pass an existing empty output directory followed by the absolute paths to [debt-probes.csv](../../research/debt-probes.csv) and [framing-probes.csv](../../research/framing-probes.csv) in that order. See the [design](../../docs/studies/2026-12-31-price.md) and [results and replay](../../docs/studies/2026-12-31-price-results.md).

## Loan framing

Use **Cities II + Decision 8B** and follow the [lab precautions](#access-lab). Turn off autosave, pause the disposable city, pin a resident and open **Access lab → Framing**. The panel runs setting A in fictional accounts. Every loan advances eight credits and nine are due next term.

1. Wait for **Four terms complete**. Select term 2. **Old** uses the Banking description. **Now** uses the Debt description. **Cash-** omits the calculation of cash left after the purchase. **Fee** states the loan and total due together. **Wait** shortens the explanation of declining. **Fields** uses labeled values. Only the loan description changes between paths.
2. **Whole term** includes offers before the change. **Study turns** counts only offers from term 2 day 2 onward. A home that declines can receive later offers. An accepted offer buys one ration and ends borrowing for that term.
3. Select a home to see its employment, spending, offers, unpaid claims and vote. Follow it into later terms. The same original rule can lead to different jobs and prices after an early choice changes. Click the header to inspect timing.
4. Exit without saving, restore autosave and close the game to stop local inference.

[Tests/Framing.cmd](Tests/Framing.cmd) builds the standalone study. With the local model running, supply an existing empty output directory as the first argument and the absolute path to [debt-probes.csv](../../research/debt-probes.csv) as the second. The runner excludes earlier cases before the separate fee and wording checks. Only the standalone diagnostic changes the fee, and none of those questions makes a payment. See the [design](../../docs/studies/2026-12-31-framing.md) and [results and replay](../../docs/studies/2026-12-31-framing-results.md).

## Household debt

Start **Cities II + Decision 8B**. Follow the [lab precautions](#access-lab), turn off autosave, pause the disposable city, pin a resident and open **Access lab → Debt**. The four fictional households share a bank with one of the stores. Their accounts are separate from the pinned household's native game cash.

1. Wait for **Four terms complete**. The panel runs A. Select term 2, then compare **8** and **Gap**. The first offers eight credits, the second just enough to cover the price after discounts and available cash. A borrower chooses a funded shop or waits. A wait leaves later offers possible.
2. The suffix **F** removes the one-credit fee, **P** protects the first eight wallet credits at collection, and **B** does both. **G** abbreviates Gap in those pairs. **Off** stops new lending. Changes start on day 2 of term 2. The initial checkout and its original loans still count in term totals.
3. Read the term's offers, waits and draws separately. New debt is collected at the next opening after wages. Unpaid claims are written off and block borrowing in that term. Term 4 debt is still outstanding. The bank row shows the store's bridge separately.
4. Select a home for its job, wages, spending, loans and debt. Follow it through later terms. Click the header for timing. Exit without saving, restore autosave and close the game to stop local inference.

[Tests/Debt.cmd](Tests/Debt.cmd) builds the standalone comparison. With the local model running, pass an existing empty directory to export six market series and the separate offer checks. See the [study design](../../docs/studies/2026-12-31-debt.md) and [report and replay commands](../../docs/studies/2026-12-31-debt-results.md).

## Banking rules and creditor rights

With **Cities II + Decision 8B**, follow the [lab precautions](#access-lab). Turn off autosave, pause the disposable city, pin a resident and select **Access lab → Banking**. The panel runs setting C. The city stays paused and all experimental accounts are fictional.

1. Wait for **Four terms complete**. Compare the four paths in term 2, when North receives the surprise storage bill. The bank can pay the outstanding amount directly to the warehouse. It must cover the whole gap.
2. In **Early**, the bank collects principal and a one-credit fee from the shop's till, writes off any unpaid amount and then releases North's savings. In **Late**, North's savings return just before collection. In both cases the last household has already shopped. The two events have no intervening decisions.
3. **Floor** applies the Early collection order with an additional rule. The bank can make a business loan only if it would have at least eight credits left for a household advance. **Both** combines this protection with Late. The label **floor binds** means the bank withheld the offer. **Pass** means North declined it.
4. Compare North's till before repayment, savings released, warehouse loss, bank loss and both closing balances. The bank loss includes any unpaid fee. Select a home to inspect earnings, meals, borrowing and debt. Check terms 3 and 4 to see who found work and could still buy food. Click the header for timing.
5. Leave without saving, restore autosave and close the game to stop local inference.

[Tests/Banking.cmd](Tests/Banking.cmd) builds the standalone study. With the local model running, pass an existing empty directory to write all six market series. See the [design](../../docs/studies/2026-12-31-banking.md) and [report and replay commands](../../docs/studies/2026-12-31-banking-results.md).

## Credit and supplier suspensions

Use **Cities II + Decision 8B** and follow the [lab precautions](#access-lab). Disable autosave and pause the disposable city. Pin a resident, then choose **Access lab → Credit**. The pin gives access to a four-household experiment that keeps its own books.

1. Wait for **Four terms complete**. The meal grid includes a shared first term. Select term 2 to see the surprise storage bill of 48, issued after bargaining and first-day sales. Each store can still sell its own stock. The warehouse collects from North only above eight credits.
2. **Plain** has no bill. **Stop** suspends North's deliveries for arrears. **Grace** keeps collection in place and waives the suspension. **Offer** gives North the choice of borrowing when the bank has enough cash. **Line** draws automatically when eligible. All five paths start term 2 with the same restriction on North's cash, lifted in term 3.
3. The **Day 1 bank** row shows funds after household borrowing and before any business loan. A decision of **short** means the bank cannot cover the entire gap. **None** means no facility or no unpaid balance. **Take**, **pass** and **auto** separate acceptance, refusal and an automatic draw. The bank pays the warehouse directly.
4. Compare North's units received on days 2–8 in Grace and Stop. Look at the warehouse collection, the amount borrowed and the final bank loss. A warehouse loss is an unpaid storage balance. Bank loss includes any unpaid fee. Click a home to follow its vote, job, debt and meals through the next terms. Click the header to inspect model timing.
5. Exit without saving and restore autosave. Closing the game stops local inference.

[Tests/Credit.cmd](Tests/Credit.cmd) builds the standalone study. With the local model running, pass an existing empty directory to write the six series. The in-game panel runs A. See the [protocol](../../docs/studies/2026-12-31-credit-market.md) and [results and replay](../../docs/studies/2026-12-31-credit-market-results.md).

## Liquidity and storage invoices

Start **Cities II + Decision 8B**. Follow the [lab precautions](#access-lab), pause the disposable city with autosave off, pin a resident and select **Access lab → Liquidity**. The pin opens a separate economy. These payments and restrictions never change the resident's native bank balance.

1. Wait for **Four terms complete**. The grid counts meals across four homes over each eight-day term. Start with term 2. Compare Thin with Due with 10 opening credits and Room with Bill at 38. Only Due and Bill carry the 16-credit storage invoice. A suffix of 2 changes just the wording of North's goal in the term 2 bid.
2. **Held** is cash reserved until term 3. **Working** shows the amount available before North pays its bill or hires. Later sales can fund payments. **Short of cash** means the store could not pay in full before staffing. Where funded, the store can pay early or wait.
3. **Day 1** and **Day 2** show balances after retail sales but before each collection. Missing the first deadline blocks day-two shipments. Clearing arrears restores access on day three. A write-off blocks the rest of the term. The other shop can still order. The **Opening refill** row distinguishes an order, its physical delivery and the actual amount paid.
4. Select a home for its vote, spending, work, household debt and meal comparison with the opposite invoice treatment. Household loan losses are separate from supplier losses. Click the header for model timing. Browsing completed terms submits no new calls.
5. Exit without saving. Restore autosave and close the game to stop the launcher service.

[Tests/Liquidity.cmd](Tests/Liquidity.cmd) builds the standalone study. Pass an existing empty directory to run six series and a separate set of matched bid tests after trading closes. The in-game panel runs only A. See [the protocol](../../docs/studies/2026-12-31-liquidity.md) and [results and replay guide](../../docs/studies/2026-12-31-liquidity-results.md).

## Opening refills

Follow the [lab precautions](#access-lab). Use **Cities II + Decision 8B**, disable autosave, pause the disposable city, pin a resident and open **Access lab → Refill**. All six paths use the same warehouse instructions and separate fictional accounts. None changes the pinned resident's inventory or money.

1. Wait for **Four terms complete**. The grid counts meals over four eight-day terms. The first is shared. Select a later term and a path.
2. **Prose** and **Fields** use the earlier buyer descriptions. **Request** makes clear that an automatic order does not guarantee delivery. **Costed** adds cash limits. **Choose** and **Budget** let eligible shops decide how much to order after wages. Budget also shows the limits before bidding.
3. **Max A** is the maximum opening bill if the shop accepts the warehouse price. **Max C** assumes a counter one credit lower is matched. Both use cash before hiring. The agreed **Rate** and post-payroll **Limit** determine the feasible quantity. A limit of zero means no decision. A shop with a choice can skip or request one or two units subject to that limit.
4. **Req**, **In** and **Paid** refer to the opening alone. **Term in** and **Term pay** include subsequent deliveries. Choose a home to inspect wages, spending, debt and food access. Use the header for session timing. Browsing does not submit requests.
5. Exit without saving, restore autosave and close the game to end the local service.

[Tests/Refill.cmd](Tests/Refill.cmd) builds the standalone exporter. Supply an existing empty directory to run all six settings with local inference and score the separate buyer cases after trading ends. The in-game panel runs setting A only. See the [study plan](../../docs/studies/2026-12-31-refill.md) and [results and replay guide](../../docs/studies/2026-12-31-refill-results.md).

## Decision quality

Use the **Cities II + Decision 8B** shortcut and the [lab precautions](#access-lab). Pause the disposable city with autosave off, pin a resident and choose **Access lab → Quality**. Each path uses fictional accounts with four homes, two shops and a warehouse. The pin gives access to the display. Following a home has no effect on the model requests.

1. Wait for **Four terms complete**. The grid gives meals bought in each eight-day term. Term 1 is shared. New negotiation policies begin in term 2. Only the quote, bid and response to a counteroffer change how the model is called.
2. **Normal** uses prose once. **Facts** uses standard fields once. **Cycle** scores the prose with each option in every position. **Blend** combines the fields and the rotations. Each rotation is a separate model call. The highest mean action score wins after the scores are matched to the original options.
3. Select a path, term and home. Check the agreed rate, units requested and delivered, actual payments, earnings, meals and closing wallet. A signed rate can go unused. The negotiation count applies only to the selected market. The header counts fresh decisions and shared replies for the full comparison. The timing view counts individual model calls, including each rotation.
4. Close the panel, exit without saving, restore autosave and quit the game to stop the service started by the shortcut.

[Tests/Quality.cmd](Tests/Quality.cmd) compiles a standalone runner. Pass an existing empty directory to run six settings and then a diagnostic bank built from the completed Normal markets. The in-game panel runs A without diagnostic calls. See the [frozen protocol](../../docs/studies/2026-12-31-quality.md) and [results and replay instructions](../../docs/studies/2026-12-31-quality-results.md).

## Behavioral reliability

Use **Cities II + Decision 8B** and the [lab precautions](#access-lab). Pause the disposable city with autosave off, pin a resident, then select **Access lab → Reliability**. All eight paths use fictional balances, the low material cost and a one-round bargaining rule. No native worker or shop pays for this experiment.

1. Wait for **Four terms complete**. The grid counts meals for four homes in each eight-day term. Start at term 2. All branches shared the same first term.
2. Compare **Pilot** (original wording), **Buyer** (only the automatic refill disclosure corrected), **Seller** (only the warehouse cost wording corrected) and **Both**. The original buyer message deliberately reproduces a misleading description of the automatic refill so the earlier result can be examined.
3. **Old-** and **Old+** use the Pilot wording. **New-** and **New+** use Both. In term 2 only, minus declines every counteroffer and plus matches every counteroffer. If nobody counters, nothing is overridden. Terms 3 and 4 return control to the model.
4. **Model** shows the reply returned by the warehouse. **Applied** is the reply that governs this contract. An acceptance at the quoted rate bypasses this step. **Filled** shows delivered units over requested units. Opening refill requests count toward orders. Only delivered units cost money.
5. Select a home to follow its earnings, purchases, loans and ballot. The panel compares the selected term with the displayed alternative. The study report sums the three terms after the opening. Click the header for timing. Browsing makes no new requests. Exit without saving, restore autosave and let the launcher close the service with the game.

[Tests/Reliability.cmd](Tests/Reliability.cmd) compiles the standalone study. Give it an empty existing directory to run the six settings and the separate 1,032 diagnostic calls with the verified service. The in-game panel runs A only. See the [protocol](../../docs/studies/2026-12-31-reliability.md) and [results and replay guide](../../docs/studies/2026-12-31-reliability-results.md).

## Wholesale prices and bargaining

Open **Cities II + Decision 8B** and follow the [lab precautions](#access-lab). With autosave off, pause the disposable city, pin a resident and select **Access lab → Wholesale**. The panel opens a separate economy with two shops, a warehouse and four homes. It leaves the pinned resident's finances and native employment untouched.

1. Wait for **Four terms complete**. The grid shows meals across four eight-day terms. All paths share the same first term. Choose a term and path to inspect what settled.
2. **Fixed** and **Cost** keep the rate at three. **Quote** and **List** let each shop accept or reject a warehouse quote. **Talk** and **Deal** also let each shop offer one credit less. Materials cost eight in the first three paths and 32 in the last three.
3. **Ask** is the common quote. **Buyer** shows the shop's decision or bid. **Seller** records a response to a counteroffer. A declined counter ends the negotiation. A dash under **Rate** means no contract. **Closed** means the warehouse had failed before this term. The fixed paths still display their rate if stock runs out.
4. **Order** includes the automatic opening refill request toward two units on the shelf and later discretionary orders. Only deliveries count under **Filled** and **Paid**. A shop can sell carried stock without a contract. The retail price is the average per meal sold, including any food aid.
5. Select a home for its earnings, spending, prior job cut and debt. Use the header to see timing. Leave without saving, restore autosave and close the game to stop the private service.

[Tests/Wholesale.cmd](Tests/Wholesale.cmd) compiles the exporter. Supply an empty existing directory to run all markets followed by the separate buyer diagnostic against the verified service. See [the design](../../docs/studies/2026-12-31-wholesale.md), [prompt correction](../../docs/studies/2026-12-31-wholesale-amendment.md) and [results and replay guide](../../docs/studies/2026-12-31-wholesale-results.md).

## Production and profit

From **Cities II + Decision 8B**, take the [lab precautions](#access-lab). Pause the disposable city with autosave off, pin a resident and open **Access lab → Production**. The pin opens the panel for a separate four-household economy. Its transactions never settle in native game accounts.

1. Wait for **Four terms complete**. The top grid gives the warehouse's local operating result before investment each term. The initial 28 donated warehouse rations can bring in cash but never count as locally earned revenue. No more free food arrives.
2. **Auto** posts the maximum affordable shifts, up to two. **Plan** lets the manager post fewer or none. **Dear** and **Shock** raise the cost per batch from eight to 32 for Plan and Auto respectively. **Press** lets the manager buy equipment. **Force** requires the purchase in term 2 if funded.
3. Select a term and a path. **Dock cash** gives opening, gross sales and closing credits. Subtract wages, inputs, the fee and the investment from opening cash plus sales to recover the close. **Local result** subtracts the original cost of units sold and the operating fee from local wholesale revenue. Unsold units keep their cost even after a press purchase.
4. **Failed** means the warehouse has nothing to sell and cannot fund another shift. **Open** can include an idle firm or one selling stock from an earlier term. The number of shifts funded is a limit. Only filled shifts produce goods.
5. Select a home for its previous retail renewal, ballot, purchases and debt losses. Click the header for timing. Browsing submits no new requests. Close, exit without saving and restore autosave. Closing the game stops the model service launched by the shortcut.

[Tests/Margins.cmd](Tests/Margins.cmd) compiles the exporter without game assemblies. Pass an existing empty output directory to run the six series with the verified local Decision service. See the [frozen rules](../../docs/studies/2026-12-31-margins.md) and [results and reproduction guide](../../docs/studies/2026-12-31-margins-results.md).

## Warehouse work and dividends

Using **Cities II + Decision 8B** and the [lab precautions](#access-lab), pause the disposable city with autosave off. Pin a resident and choose **Access lab → Warehouse**. The pin opens the experiment. No one in the native city changes job or receives a payment from this panel.

1. Wait for **Four terms complete**. The top table counts meals bought by four households, up to 32 per term. Only term 1 shares answers across paths. Select a term and path to view settled accounts.
2. **Retain** adds 32 outside rations each later term. **Limited** adds 16. Both leave cash at the warehouse. **Work** adds 16 and can hire two workers after retail hiring. **Owner** adds a payout to Home 4. **Shared** uses the same payout rule and splits it among all four homes.
3. **Warehouse** shows opening cash, sales and closing cash. Subtract the input bill, payroll and cash dividend from opening cash plus sales to get that close. The supplier holds cumulative payments. One accepted dock shift pays 16 and turns eight inputs into eight rations. A listed opening can go unfilled.
4. Choose a home. A shop cut and a new dock job can appear together. **Div** is the dividend. **Loss** is debt written off at the opening. **Due** is debt outstanding at the close. The ballot precedes this term's new jobs and dividends.
5. Click the header for recent model timings. Browsing costs no calls. Close the panel and exit without saving, then restore autosave. Closing the game shuts down the local model started by the launcher.

[Tests/Warehouse.cmd](Tests/Warehouse.cmd) compiles the standalone experiment. Give it an existing empty output directory to run all six series against the verified Decision service. Use [the study design](../../docs/studies/2026-12-31-warehouse.md) and [replay guide](../../docs/studies/2026-12-31-warehouse-results.md) to interpret the seven files.

## Jobs and unemployment

Use **Cities II + Decision 8B**, the [lab precautions](#access-lab) and the original disposable save. With the city paused and autosave off, pin a resident and choose **Access lab → Jobs**. The pin opens the controls. The experiment uses its own modeled households, shops, bank and treasury. It cannot change a native employer or issue a native paycheck.

1. Wait for **Four terms complete**. The grid counts filled jobs, out of four. Each term lasts eight model days. In the second term a delivery cut restricts shipments for two days. All four paths start from the same choices.
2. **Hiring** lets the two shops choose how many roles to offer after the opening term. **Optional** adds the choice to purchase a machine. **Forced** buys equipment in term 2 where affordable. **Max slots** posts every affordable job up to two per shop. A vacancy does not guarantee a contract.
3. Choose a term and a path. **Kit** shows equipment ownership. **Intake** is maximum daily receiving capacity before shared supply constraints. **Pay** is the sum of accepted wages. **Due** is outstanding debt. **Loss** is the unpaid portion of an earlier bank claim.
4. Select a home for its ballot, opening and closing wallet, repayments, taxes and negotiations. A worker can accept, counter for eight more or walk away. A match settles the counter. If the shop stands, the worker decides on the original offer. A cut means no renewal slot was available at the prior employer. That worker may still obtain a different job.
5. Click the header for timing. Browsing never submits a decision. Closing, stopping, releasing or reloading discards the session. Exit without saving, restore autosave and let the launcher stop the model.

[Tests/Jobs.cmd](Tests/Jobs.cmd) compiles the standalone runner without game assemblies. With the verified service available, pass an existing directory without the six output files to run the full comparison. See the [study design](../../docs/studies/2026-12-31-jobs.md) and [results and data guide](../../docs/studies/2026-12-31-jobs-results.md).

## Wealth and debt

Use **Cities II + Decision 8B**, the [lab precautions](#access-lab) and the original disposable save. With the city paused and autosave off, pin a resident and choose **Access lab → Wealth**. This study keeps its own accounts in memory. Your pin opens the controls. The native resident never borrows or pays for the study.

- The series runs two practice markets and six paths in each of four eight-day terms. The grid shows meal counts under the three elected paths. A dash means the term has not finished. **Reset** starts the books over each term. **Save** carries money and inventory. **Credit** also lets a priced-out household borrow for a purchase when food remains.
- Select a term and then a path. **No tax**, **Target** and **All** keep one policy fixed, with saving and borrowing enabled. All means the universal subsidy. Each path uses its own prior balances. Term 2 cuts deliveries on days 4 and 5.
- **Cash** is the household wallet at close. **Due** includes principal and fee. **Net** is cash minus that obligation. Equal values share the same rank. **Repaid** is the bank's receipt from earlier loans. **Lent** is new principal. A new loan advances eight and requires nine at the next opening. The last term shows debts still due.
- Each later persistent term receives 176 credits of outside income and 32 new units of stock at the warehouse. Shops buy opening inventory at cost. Their working capital is cash plus shelf stock at three credits each. The bank's claim is reported separately from its cash.
- Click the header for timing. An invalid or expired choice stops the run. Browsing sends no new requests. Close, Stop, release or reload discards the series. Exit without saving and restore autosave.

[Tests/Wealth.cmd](Tests/Wealth.cmd) compiles the separate Windows runner with no arguments. With the verified service running, pass an existing directory free of the three export filenames to run the six series. See the [rules](../../docs/studies/2026-12-31-wealth.md) and [study report](../../docs/studies/2026-12-31-wealth-results.md) for the records and independent checks.

## Binding elections

Use **Cities II + Decision 8B**, the [lab precautions](#access-lab) and the original disposable save. With the city paused, autosave off and a resident pinned, choose **Access lab → Elections**. This opens a fictional four-term government in the observer. The pin does not supply the voters or their accounts.

1. Wait for **Four terms complete**. The market runs two practice cycles, then five paths for each of four terms. A term lasts eight modeled days. In term 2, deliveries are limited to one unit on days 4 and 5.
2. Read the two columns of election results. **Receipts** gives a household its own previous meals, taxes, assistance, spending and cash alongside the outgoing government's policy. **Name** identifies the policy alone. Both paths have the same opening election. Most votes win. In a 2–2 tie, the home whose number matches the incoming term breaks the tie with its existing vote.
3. Choose a term, then a path. **Last** is that household's meal count in the preceding term. **Vote** is its choice for the displayed term. **Ate**, **Aid** and **Cash** show what it received and retained under that term's government. Last is visible to the reader even when the model sees only the policy name.
4. The last three tabs hold a policy fixed. **No tax** charges nothing and pays no subsidy. **Target** discounts each purchased meal for Home 1 by four credits. **All** pays one per meal for any home. Both aid plans collect 32 credits in taxes. Each term resets accounts. Only the last government and permitted information about the last term enter the next vote.
5. Click the header for timing. Switching views sends no new requests. A failed answer ends the series. **Close**, **Stop**, release and reload discard the session. Exit without saving and restore autosave. No native game account or law changes.

[Tests/Elections.cmd](Tests/Elections.cmd) compiles the standalone Windows runner with no arguments. With the verified service running, pass an existing directory free of the three export filenames to execute six series. See the [study protocol](../../docs/studies/2026-12-30-elections.md) for rules and the [report](../../docs/studies/2026-12-30-elections-results.md) for the data and checks.

## Food aid and household votes

Start with **Cities II + Decision 8B**, the [lab precautions](#access-lab) and the original disposable save. With autosave off and the city paused, pin a resident and choose **Access lab → Food aid**. The pin opens the interface. No resident's actual account is taxed. The [study](../../docs/studies/2026-12-30-policy.md) runs on fictional budgets inside the observer.

1. Wait for two practice cycles and **Eight paths complete**. A missing, late or invalid answer stops the run. The managers use the same earlier records in each path. The model's weights stay fixed.
2. Compare **Normal supply** with **Delivery cut**. Each of the four policy buttons shows total meals, meals for Home 1 and aid spent. **No tax** is untreated. **Tax only** raises 32 credits without spending them. **Target** pays up to four per meal for Home 1. **Universal** pays one per meal for any home.
3. Select a policy. **Paid** is food spending out of pocket after aid, excluding taxes. **Left** is closing cash. A completed meal can cost the household zero. The seller receives the full posted price and unclaimed aid stays in the treasury.
4. Read each home's preference for next term. **Before** has no current policy result. **Name** supplies the policy name only. **Receipt** adds the home's results. The vote labels none, target and all correspond to no intervention, targeted support and universal support. Tax only is a comparison, not a ballot option. No vote changes the experiment.
5. The header opens timing. Browsing does not call the model. Close or release to discard the in-memory series. Exit without saving and restore autosave. The local launcher shuts down its service when the game closes.

[Tests/Policy.cmd](Tests/Policy.cmd) compiles the standalone Windows runner without game assemblies. With the verified service running, pass an existing directory free of the three export filenames to run six independent launches of the study logic in one process. See the [results and data guide](../../docs/studies/2026-12-30-policy-results.md) for the exports and offline checks.

## Learning and competition

Use the **Cities II + Decision 8B** launcher, the original disposable save and [lab precautions](#access-lab). Turn off autosave and keep the city paused. Pin a citizen and choose **Access lab → Learning**. The pin opens the panel. The accounts, four households and two shops are fictional. No native orders are created.

- Wait for **20 markets complete**. The top grid shows meals served out of 32 for five policies across four eight-day cycles. Gaps mean a result is still outstanding. A failed call stops the series.
- **Cycle 3** is the primary comparison. Select **Fresh** and **Memory** to compare shops without and with previous trading records. Each cycle restarts the initial wallets and inventory. Only Memory managers can recall their own earlier results. Cycle 4 tests a temporary delivery cut.
- **Fill 2** and **Fill 3** use fixed inventory targets with independent AI prices. **Shared** uses the two-unit rule and one common AI price. Compare Shared with Fill 2 to hold inventory policy constant. The HHI is based on the outlets' shares of units sold. It does not measure who owns them.
- The household rows give meals and cash remaining. The header opens timing. Browsing sends no requests. Stop, Close, unpinning or a reload clears the study and the in-memory history. Exit without saving and restore autosave.

[Tests/Learning.cmd](Tests/Learning.cmd) compiles the standalone runner without game assemblies. Pass an existing directory free of both output files to run the six series while the verified local model is available. The two outputs are `learning-days.csv` and `learning-choices.csv`. The [study results](../../docs/studies/2026-12-30-learning-results.md) explain how to check the published data without a game or model.

## Adaptive firms

**Use the disposable lab and the local Decision 8B launcher.** Follow the [save precautions](#access-lab), pause, pin a resident and choose **Access lab → Firms**. This starts two eight-day markets inside the observer. Keep the game paused to reproduce the pilot. The pin provides access to the panel. The shops, warehouse, budgets and food economy are fictional. No service calls leave the computer.

1. Wait for **Both paths complete**. The baseline runs first. The second market shares an answer only when that actor has the same question and state at the same decision point. A failed or late call stops the batch without a fallback purchase or price.
2. **Compare** shows meals sold and average price paid per unit by day. No sales means no observed transaction price. The bottom section shows closing cash and remaining rations. Each household row shows meals served and cash left.
3. **Base** and **Shock** open the shops' books. Select a numbered day. The first number in **Open + arrivals** is stock carried from yesterday. The two forecast and order numbers are for tomorrow. Forecast 1 means one or fewer first choices, 2 means two, and 3 means three or more. A quote at an empty shop cannot be bought.
4. Follow a household from first pick to retry and purchase. The checkout queue rotates daily. Empty means both shops lack stock. Budget means no affordable pack. Wait is an explicit decision. A dash means no retry. Click **Firms** in the header for timing. Browsing never changes inference or allocation.
5. **Stop**, **Close**, unpin or reload to discard the session. Exit without saving. Restore autosave. The launcher stops the service it started.

Run [Tests/Firms.cmd](Tests/Firms.cmd) with no arguments to compile the separate Windows runner. With the verified local service running, pass an existing output directory without prior exports to run all four paired batches and 16 diagnostic questions. The input and output formats are in the [study report](../../docs/studies/2026-12-30-firms-results.md). See the [rules](../../docs/studies/2026-12-30-firms.md) for why the windows and menus matter.

## Recovery after a failed order

**Disposable lab only.** Start **Cities II + Decision 8B** with the [verified local launcher](Launcher/CivicObserverLauncher.cs). Follow the [save precautions](#access-lab). With the city paused, pin a resident and choose **Access lab → Recovery**. The pin opens the controls. It does not supply the buyer's identity or money. This option uses the [previous failure delay](../../docs/studies/2026-12-30-food-results.md) of 2,079 frames and never requests a route change. It works with the game clock paused.

The [batch](RecoveryBatch.cs) runs eight markets with fresh local model decisions. It shares an exact repeat only within the same household, state and menu in that batch. No game cash, stock or orders change. Wait for **8 / 8 closed** and check the invalid count. An error means a missing decision. It never substitutes a rule for the shopper.

- **Refund / Held** changes whether the failed order's six credits are available for a replacement. **Fast costs 9 / 6** changes the total price for three rations. Saver always costs three. Fast arrives 20 game minutes after failure, Saver arrives 70 minutes after failure.
- **Buyer first / Neighbor first** changes who wins a tie. Each shop has one pack. The other household makes a fresh choice if a pack it can afford remains. A dash in Retry means no retry decision. **Choices** shows model scores. **Order receipts** shows the original and replacement transactions. These buttons only browse the results.
- Click the header for timing. **Stop**, **Close**, releasing the pin or reloading discards the session. Exit without saving and restore autosave. Closing the game ends the service started by the launcher.

A completed [Food ledger](#food-ledger) trace can also offer **Replay this failure with Decision 8B** if a restricted failure occurred before the first meal, with no later visit or interrupted follow-up for that buyer. Food ledger itself can change one search. The replay uses only the delay from that case and starts new fictional accounts. The published pilot used the recorded-delay button.

For the four standalone batches use a running, verified local Decision 8B service and [Tests/Recovery.cmd](Tests/Recovery.cmd) from this directory. Pass an existing output directory free of either output filename. With no argument the command only compiles. It produces `recovery-calls.csv` and `recovery.csv` when run with a directory. See the [frozen rules](../../docs/studies/2026-12-30-recovery.md) and [test results](../../docs/studies/2026-12-30-recovery-results.md).

## Food ledger

**For the disposable lab only.** Start with the [Access lab precautions](#access-lab). While paused, choose **Access lab → Food ledger** and resume. As in [Supplies](#household-supplies), this can change one route search. No model runs. The [food ledger](FoodLedger.cs) itself has no game references. Its cash, stock and receipts exist in memory until the experiment ends. Exit without saving and restore autosave.

1. Wait for a second household to check out at the same store for the same food product after the first shopper visits. A match can take up to six game hours or never happen. The first order is reconstructed from the earlier observations.
2. Use **Visit**, **Deny** and **Compare** for game evidence. Check that the restriction was applied exactly once and look for a subsequent path failure. The assignment alone proves neither outcome.
3. Use **Food** for [modeled receipts](FoodShadow.cs). Each household starts with twelve credits and orders three rations for six credits. Payment is held until a visit counts as a modeled handoff. A verified restricted failure sends all three back to stock, then refunds that order's payer. An unresolved order retains its escrow. A shortfall of one means the model attempted to consume a ration from an empty pantry.
4. After three game hours from each checkout, check for gaps, interruptions and both closing readings. **Balanced** covers the eight fictional rations and 24 credits only. Game money and pooled resources cannot establish delivery, consumption or a refund. See the [pilot rules](../../docs/studies/2026-12-30-food-ledger.md) and [measured comparison](../../docs/studies/2026-12-30-food-results.md).

To reproduce just the journal on Windows without game assemblies, run [Tests/Food.cmd](Tests/Food.cmd) from this directory. Pass the first checkout, visit, second checkout and second event frames followed by `visit`, `failure` or `unknown`. This fictional example tests a meal on the visit frame.

```bat
Tests\Food.cmd 100 11023 12000 12002 failure
```

## Household supplies

**Only available in Civic Observer Lab with autosave off.** This opt-in experiment can restrict one shopper's route after checkout. Use the verified development build with the [save precautions below](#access-lab). No model is needed.

1. Load the original lab file and pause. Pin Todd in the Martin family at 312 Ashridge Street. Choose **Access lab → Supplies** and resume. The pin anchors the neighborhood search. The shoppers may be other people.
2. [SupplyStudy](SupplyStudy.cs) screens up to 384 nearby leased homes for six game hours. It waits for a verified visit and a later eligible purchase of the same product at the same company and building by a different household. It selects the first qualifying pair in observation order. Only the second trip can receive the one-search access restriction. A missing pair, route miss or interruption is possible.
3. **Visit** and **Deny** show the two orders, route evidence and first three observed decreases during household processing after the visit or failure. Deny is the assigned condition. Check for a verified loss of endpoints and the game's subsequent failure signal before interpreting it as a failed trip.
4. **Compare** shows resource levels approximately 30, 60, 120 and 180 game minutes from each household's own checkout. The separate mark is the observed visit or path failure. A question mark means unavailable. [SupplyLedger](SupplyLedger.cs) checks for increases, gaps, large falls and decreases outside the household update. A rate fit means the decrease multiplied by 256 equals the daily value just after processing. A household resource balance cannot establish delivery of a specific product.
5. Check both follow-up windows and any gaps. Stop or release prevents new actions and discards the display. Exit without saving and restore autosave. See the [two measured pairs and data checker](../../docs/studies/2026-12-30-supplies-results.md). Run [Tests/Access.cmd](Tests/Access.cmd) for the synthetic paired visit, denial, interrupted-read and tab checks.

## Access lab

**Experimental and restricted to the original Civic Observer Lab save.** This test changes one traveler's route search after a local checkout. Use the tested game build and leave without saving. The [live results](../../docs/studies/2026-12-30-access-results.md) distinguish the one verified failure from the unchanged diagnostic, the interrupted control and the control whose trip was still open.

1. Start Cities II through Steam without a model launcher. Back up the original save. Turn autosave off for the trial. Pause at the lab opening and pin **312 Ashridge Street → Martin → Todd** with the normal selection tool.
2. Select **Access lab**. Pinning identifies the starting building. The first eligible local purchase with a matching queued shopping trip in either enrolled building determines the shopper. This can be someone other than the pin.
3. **Unchanged** observes the normal route. **Route control** permits a recalculation of one cached route if needed and leaves the search options intact. **Deny once** permits the same recalculation and removes all destinations from one qualifying search. Begin with a control and check its endpoint readback. Load the same original save afresh between runs. The game can choose different items and stores.
4. Resume. Allow up to 4½ game hours for checkout, then three hours of follow-up. Check the original positive debit and equal destination credit, the number of endpoints before and after, the path flags, travel purpose, site match and cash reversals. Use **Next page** for later events. The header badge opens timing. Stop or release prevents further actions. Neither undoes an already processed search.
5. Exit without saving. Restore autosave after the last load and verify the original save files. Do not carry this treatment into ordinary play.

[AccessTrial](AccessTrial.cs) verifies a same-item trip and the linked traveler, seller and building. The refresh can mark one idle path obsolete, but never marks it failed. [AccessRoute](AccessRoute.cs) checks a unique pending search after setup and before dispatch. It uses public members on this game build. The decision to remove the ends is separate from the solver's response. An unmatched query, cached path, ineligible order or interrupted run can leave the restriction unapplied. No road, price, cash, goods or game result is edited by this mode. Do not assume compatibility with a different game build.

Run [Tests/Access.cmd](Tests/Access.cmd) for scripted safety checks on the Windows compiler. The fake queue verifies the filtering, one-time edit, control, unmodified retries, readback, display and cash evidence. It cannot establish native pathfinding behavior.

## Trip outcomes

Pause with the normal selection tool active, pin a resident with a verified home, then choose **Trip outcomes** in the first row. Resume. The observer enrolls the same two-building cohort as **Trace payments**, records the first resident-held request per home for about six game hours and checks balances for three more hours after each debit. Cases without a paired debit use the request frame as their starting point. The mode issues no shopping instructions, makes no model calls and never writes to either account. No launcher is required. The game continues running after the observation closes.

Select a row for the complete item name, destination, checkout values, travel signals and later cash movements. Use **Next** or **Previous** to inspect another home. **Back to list** returns to the summary. **Trace** in the header opens timing. **Stop**, **Close**, **Release** and reload discard the session.

- **Visited** requires the matching shopping purpose and destination building or verified leased site, plus a departure or an enabled arrival flag. **No visit seen** includes unfinished trips and requests without a visible shopping trip. **Exit / no visit** means the shopping purpose ended without a recorded visit. None of these states alone proves delivery or cancellation.
- A path flag indicates a failure signal, which can be followed by a recovery. A route change is recorded separately. A replacement, competing order, lost household or unreliable checkout can shorten the follow-up. Check **End** before interpreting a zero.
- **Home rises** is the sum of later positive household changes. **Full / partial** counts equal and opposite household gains and original destination losses visible in a single step. A full pair equals the original debit. A partial pair is smaller. **? / ?** means the comparison is unavailable. The first candidate includes the change in stock, where readable. **Refund action** stays unverified because a pair has no independent order link.
- **Paired updates** counts enrollment checks around the buying system, up to 4,096. **Ticks** continues through follow-up. **Steps** counts distinct adjacent cash readings since the debit and can include several in one simulation frame. Missing cash and frame gaps break continuity.

The [first live run](../../docs/studies/2026-12-30-trip-results.md) captured four partial pairs in one household that reached its destination. No failed path was observed. Run [Tests/Receipts.cmd](Tests/Receipts.cmd) for the separate scripted failure, income, missing-balance and visit tests.

## Follow order

To follow the next shopping request, open Cities II without a model launcher, pause and pin one resident with a verified home. Click **Follow order** in the first row before starting another mode. Resume. **Trace** in the header opens the timing counters. **Back** returns to the timeline. **Previous page** and **Next page** browse changes without starting a new request. Stop, close, release and reload clear the timeline. The mod holds no permanent history.

The [order timeline](OrderTrail.cs) waits up to about 90 game minutes for this resident's first request on the household account. It follows that request for about two more game hours. It uses the same bounded comparison households as **Trace payments** to detect shared destinations around buying updates. Trip details are collected only for the pinned resident. A changed request or lost household ends the trace. The mod issues no order, makes no AI call and changes no balances or routes in this mode.

- **Pre** and **After** are the readings around the game's buying update. **Sim** is a simulation-frame callback. **Post** can cover several frames or run while paused. **Gaps** counts jumps or repeated frame indices between Sim callbacks. **Dropped** counts timeline entries beyond the first 96.
- A request disappearing means that the component is absent. The shopping queue, travel purpose, visible traveler, enabled arrival marker and current building are separate observations. **At target** means a matching current building was seen at least once. **Cash levels** are snapshots of the household and target, in that order.
- **Receipt** reports the first purchase record observed, if any. Check the item, holder, payer, destination and amount separately. Matching balances and a visit cannot establish final settlement or delivery. The [live comparison](../../docs/studies/2026-12-30-order-results.md) shows a visit about 84 game minutes after a debit.

## Trace payments

The [two unchanged game runs](../../docs/studies/2026-12-30-receipt-results.md) used this mode to distinguish a missing money entry from a measured zero. For example, a telecom destination carried an outside marker with a stock entry of zero and no cash entry. The ordinary purchase display and model follow-up now also require explicit, unique destination entries. An absent or duplicate destination value appears as unknown. **Trace payments** can identify the entry problem in more detail. The [interactive replay](../../receipt-replay.html) covers four earlier observations.

For the read-only checkout audit, launch through Steam without either model shortcut. Pause, pin a resident with a verified home and select **Trace payments** in the first row before starting another mode. Resume. The [trace](ReceiptAudit.cs) watches up to 12 households at the pin and up to 12 at one nearby building for about six game hours. A household number identifies a seat within this trace only. **Trace** in the header opens timing. **Back** returns to the trace. **Stop**, **Close**, **Release** or a reload discards it. No files, calls to a model, route edits or account writes are needed.

Select a row for the holder, request or record, target, cash and stock changes, shopping, evidence of location and the next ten game minutes of target cash. **Local site** means a company has a verified rental property. **Outside** means a game marker was present on the destination or its property. Neither proves who received a payment. An absent or duplicate resource entry has no measurable value. A question mark means unknown. The [study plan](../../docs/studies/2026-12-30-receipts.md) defines the counts, gaps and limits. The detailed list holds 48 rows. Amber marks a conflict, unequal cash movements or a gap. Debits without a holder are counted separately and included in the total. **Local record matches** counts the value meeting all immediate tests. **Other debits** includes **Request-only cash matches**. The latter is a subset, so never add it a second time. These totals exclude missing amounts.

Run [Tests/Receipts.cmd](Tests/Receipts.cmd) for a fictional rehearsal of the measurement code without the game. This cannot verify native component behavior or actual game performance.

On 30 December 2026 UTC, the C# 5 rehearsal ran locally under .NET 8.0.25 with fictional game components. A payment at collection pair 4,096 had 115 follow-up pairs. A later increase of 5 left the original target credit at 10. An unrelated 10-unit household debit without a holder appeared in the total but never became a local receipt. The same outside-target request was tested with an explicit zero and an absent entry. They produced different readings. A separate five-update comparison with and without panel navigation preserved the ten ordered household samples and both rows. A deliberately changed displayed credit in a temporary copy failed that comparison.

The rehearsal exercises the [collector](ReceiptAudit.cs), [drawing code](ReceiptPanel.cs), [probe](PurchaseProbe.cs) and actual component readers through test doubles. It does not load the mod entry point or exercise Unity rendering. The ordinary check suite passed 379 assertions. The separate neighborhood, labor, production and observation rehearsals also passed. Replaying 480 earlier decisions per model with evidence formatting on and off preserved the choices. There were no new model requests. These results leave the identity of the telecom payee open.

## One shopping decision in the lab

The [buy-or-defer experiment](../../docs/buy-or-defer.md) is limited to the original lab save IDs and city name. Disable autosave for the disposable trial, pause at the starting view, select **312 Ashridge Street → Martin → Todd** and pin him. Check the household before choosing. These manual comparison controls remain locked outside this lab. For a repeatable comparison, exit without saving and restore the original autosave settings in the menu. These conditions apply only to the manual comparison.

- **Unchanged** observes the next eligible request. **Allow next** registers an explicit choice to let the game continue. Neither writes game state.
- **Defer once** sets the pending flag on a single ready route before the buying update. It clears only that flag afterward, checks the result and lets the game decide whether to retry. It does not alter accounts, inventory, prices or spending totals.
- **Cancel** returns to observation before the decision triggers. Unpinning or loading a city discards the decision. Use a fresh load for each comparison.

The lab lines retain the first eligible buying update and the next update, 16 simulation frames later. Each row shows the changes in household cash, target cash, stock and shopping. A question mark means the field was unavailable, for example when no target remained on the second update. Check the release confirmation and both rows before interpreting a delay. If release is unverified, discard the run and reload the original lab. In the first private trial Codex relayed the model answer through the buttons while paused.

## Household decisions

The owner selected **Nemotron Mini 4.2B** for gameplay. It passed two of three final [behavior screens](../../docs/agency-results.md) and tied Qwen3 1.7B on sets passed. Its main weakness was choosing the same action for different personalities in one set. The live model can disagree with the comparison rule and is not a validated predictor of human choices.

Each adult receives a synthetic disposition based on the game’s random value and birth day. Patience, loss sensitivity, social concern and novelty are held stable. Current resources, rent, income, student or worker roles, younger household members, health pressure and the latest personal outcome affect the two motives shown as **Restock** and **Protect**. These are [fictional proxies](../../docs/life-course.md).

- **Allow** leaves the game’s request untouched. **Defer** marks its route pending for a single buying update, clears that change, and lets the game retry. The model cannot set a price, pick a shop, create an order, move money or edit stock.
- **Rule** shows what a simple needs-first rule would have done with the same facts. The rule is never substituted for a missing answer. The model can only act for the adult who supplied the request, using that person's own plan.
- **Requests** counts eligible opportunities and **AI** counts those with a usable answer. Confirm any actual delay using the two displayed frames and a checked release. A request to wait is distinct from a verified delay.
- **Calls** includes new plans after household facts change. Accepted replies can expire before checkout. Tokens count accepted answers and their inputs. A rejected or late reply leaves the game in control.
- After a purchase, allow ten game minutes for the follow-up. A new opportunity requires the previous request to have cleared. The panel continues monitoring future requests without a two-request cutoff. A changed roster, invalid identity, conflicting request or unresolved hold can stop control for safety. Check the status, release, then pin again if appropriate.

Only the local loopback endpoint at `127.0.0.1:11434` receives the numerical facts and synthetic profile. The game sends the health band, whether cash covers rent and prior shopping, and the supply range. Current cash, rent and stock amounts stay in the panel. The prompt can also include the last outcome for that adult. No player credentials, household names, addresses, game IDs or tool commands are sent. An accepted answer must arrive within 20 seconds and precede the buying update. Any change to the prompt inputs or an hour of simulation time invalidates the answer. The game saves ordinary consequences. The model’s decision memory lives only in this session.

## Crossing Paths

The [first month](../../docs/studies/2027-01-02-crossing-paths.md) follows twenty residents through a vote. [Open Doors](../../docs/studies/2027-01-02-open-doors.md) continues their stories on days 31–60. The viewer reads a local recording. Playback makes no model requests, starts no council, moves no money, schedules no trips and writes no game saves. You can let ordinary city traffic run. The camera shows the linked resident’s current avatar, vehicle, building or home exterior. A camera view alone cannot establish that a resident acted out a recorded conversation.

1. Start the game with the mod. Load the original **Civic Observer Lab**, disable autosave, pause and leave the normal selection tool active. Stop other experiments first. Ordinary cities have no access to this mode.
2. For an existing recording, close any open replay and run the [MonthReplay helper](Launcher/MonthReplay.cs) from its prepared folder. It verifies the cast against the live city, updates the session tokens in local playback copies and opens the full timeline. When the recording spans two months, it jumps to the first available scene of month two.
3. Choose **Month 1** or **Month 2** to jump between the two pages of days. A single-month recording keeps the original calendar. Choose a resident to see scenes in which that person speaks or listens. **All residents** restores the ensemble. Unavailable days are dimmed. Select an available day or nearby scene, then choose **Play**.
4. **Full timeline** restores the complete story. **Film cut** opens the edited story. When two cuts are available, use **Film 1** or **Film 2**. **Hide controls** keeps the day, chapter, dialogue and consequence visible. **Ctrl+F8** brings the controls back. Keep construction tools off because native clicks can reach the map underneath.
5. **Find** follows the selected person. **Home** shows their linked residence. **Follow speaker** changes targets with the dialogue. **Release camera** returns control to the player. **Exit replay** closes the recording. Quit without saving and restore autosave.

### Preparing a replay

Keep the [compiled helper](../../docs/studies/2027-01-02-crossing-paths.md#reproduce-the-workflow) and its source recordings in a private folder separate from the live playback directory. Keep each version in its own folder so the first month remains playable on its own. Run `MonthReplay.exe --check` to validate the package without contacting the game.

| File beside the helper | Contents |
| --- | --- |
| `cast.tsv` | Original unedited roster saved under this name |
| `month.tsv` | Full timeline, including both months for a continuation |
| `film.tsv` | First film |
| `film2.tsv` | Optional second film |
| `visits.tsv` | Optional list of eligible cross-building events on days 31–60, keyed to the full timeline |

The [story exporter](../../research/crossing_paths/story.py) can write the visit list from a verified continuation. The helper checks each event against its full-timeline cue and the two linked sites. Opening a recording never issues a visit request. The [separate live experiment](../../docs/native-visit.md) can display a native observation in amber while controls are hidden. A recorded invitation, a trip request and an observed arrival are separate evidence.

### Identity and files

The [read-only export](MonthRoster.cs) looks first for Todd Martin, then for an eligible pair of buildings if his neighborhood cannot provide 20 households. Each adult must belong to the linked household and have a valid lease. The game can render a first name and a separate family label, or a building model name instead of a street address. The site key includes the current building label and X/Z coordinates. `identity-<session>.tsv` records the raw labels and links used by that export. Keep rosters, diagnostics, recordings, commands and captures local and outside the repository.

For a new cast, use `%LOCALAPPDATA%\CivicObserver\CrossingPaths` as the live playback directory. With the lab paused, autosave off and the viewer closed, preserve any earlier roster and cast files elsewhere. Create `export.request` containing only `EXPORT`. The viewer consumes the request once. Check `export.status` and use the 20 slots and session token in the new `roster.tsv` for the [cue reader](MonthStory.cs). Choose **Open timeline** after preparing the recording.

A reload clears all active links. To reuse an earlier cast order manually on the same lab save, place the earlier unedited roster in `cast.tsv`, move the previous `roster.tsv` aside and request a fresh export. The viewer requires a unique matching adult, family size and linked site in each slot. It discards prior entity handles. Only after a successful match, update the session column in the timeline, films and any visit list. If a match fails, inspect the diagnostics before continuing.

The timeline and films use UTF-8 and this exact tab-separated header.

```text
session	day	durationMs	chapter	speaker	listener	line	consequence
```

Keep absolute days 1–60 in chronological order. Day 31 starts the second month. Use one utterance per row, 1,000–60,000 milliseconds, up to 80 characters for the chapter, 240 for the line and 120 for the optional consequence. Preserve the final tab when leaving the consequence empty. Do not embed tabs or newlines in a field. Use slots 1–20, with 0 for a narrator or an absent listener. Each file accepts up to 10,000 cues.

### Local playback commands

For capture, write one line to a temporary file in the same folder and rename it to `command.request`. Begin with the current session token and a space, then one of the following commands. Wait for consumption and a new `command.status` before sending the next one.

| Commands | Effect |
|---|---|
| `OPEN month`, `OPEN film`, `OPEN film2` | Open the recording paused with controls visible |
| `START month`, `START film`, `START film2` | Play from the beginning with controls hidden |
| `PLAY`, `PAUSE`, `PREV`, `NEXT` | Control playback independently of game speed |
| `MONTH 1`, `MONTH 2` | Jump to the first available day of that month on the selected track |
| `SEEK 15000`, `DAY 37`, `CUE 7` | Seek to elapsed milliseconds in the active track, an available day, or the original one-based cue number |
| `PERSON 3`, `PERSON 0` | Follow a participant’s scenes or return to the ensemble |
| `CAMERA 3`, `CAMERA AUTO`, `HOME 3`, `HOME AUTO` | Follow a named slot or the current speaker at their location or home |
| `CAMERA 0`, `SHOW`, `HIDE`, `STATUS`, `END` | Release the camera, show or hide controls, report state, or exit playback |

`position.status` gives the session, playback state, cut, elapsed and total milliseconds, day, original cue number, speaker, selected participant, control visibility and camera description. A completed cut holds the last cue. [Playback checks](MonthStoryChecks.cs) run with the standard mod build.

## Windows shortcut

[Build the launcher](Launcher/build.cmd) with the existing 64-bit Windows .NET Framework C# compiler. Point the current user’s desktop shortcut to `Launcher\CivicObserverLauncher.exe`. It expects the installed Steam game on D: and the project’s portable Ollama v0.40.26 under `Documents\PoliticalEconomy\Inference`. It verifies the executable digest, model digest and owned loopback listener. The model is preloaded locally, with cloud operation disabled, context 2,048 and parallelism one. If the game does not start within ten minutes it closes the model it started. If a server is already using that port, the shortcut refuses to take it over. Close the conflicting instance first. Updating the runtime or model requires verifying the new files and updating the launcher's pinned digests.

## Build and local installation

Run [Build.cmd](Build.cmd) in this directory on the Windows game PC, passing the folder that contains `Cities2.exe`. For example, a Steam library on drive D uses the following command.

```bat
.\Build.cmd "D:\SteamLibrary\steamapps\common\Cities Skylines II"
```

The build uses the Windows .NET Framework C# compiler and the game's own managed references. It runs [the observation checks](Checks.cs) first and compiles only the mod sources into `out\CivicObserver.dll`. The legacy compiler cannot consume the unmanaged constraints on some Unity generic methods directly. [ComponentReads.cs](ComponentReads.cs) resolves the exact public entity overloads, caches the bindings per component type and requests read-only buffers. No community mod or additional runtime is required.

With the game closed, copy only that DLL into `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\CivicObserver\`. Keep a single copy in the game profile. To disable it, close the game and move the DLL outside the Mods folder. Rebuild and repeat checks after game updates.

The neighborhood build passed 229 synthetic checks with compiler warnings treated as errors. Run [Tests/Run.cmd](Tests/Run.cmd) for a separate six-household test of election, allocation, payment, refusal, a move and expiry with scripted responses and in-memory accounts. The [first in-game trial](../../docs/resident-trial.md) covers pinning, a reload, a vehicle transfer, household and firm values, and repeated timings on the earlier build. [Issue 8](https://github.com/ericksoa/political-economy/issues/8) tracks the remaining worker commute test.

## Observation boundaries

| Surface | What to check | What it cannot prove |
|---|---|---|
| Identity | Label, entity index and version within the active city | A permanent ID across reloads |
| Household | Membership, household size, reported income, resources, rent and money when present | An individual paycheck or a rent payment |
| Work | Worker shift, employer, workplace or school and available company statistics | A completed shift or individual wage |
| Movement | Travel purpose, current building, a resident with a matching citizen reference, or that resident’s vehicle | That every passenger is identifiable or an indoor position is visible |
| Time | Game clock and simulation frame for the sample | An exact transaction time between samples |

Read all economic values as raw game fields. A household balance can change through multiple activities. A company’s payroll belongs to the company as a whole. Missing records stay unknown. The absence of a worker record does not establish unemployment.

## Paired in-game test

Use an ordinary personal play session and a separate copy of a city. Leave the original save untouched. Record the game build, active mods, simulation speed and chosen time interval. The initial target is Steam build 26983845, game 1.7.0f1.

1. With the mod absent, choose a working resident, follow a trip and note the home, workplace and clock the game itself shows. Repeat the same interval from the same starting save. Note elapsed wall time and any changes across repeats.
2. With the mod installed, repeat with the observer visible. Compare the household, job and location against the game’s own panels. Record when the resident disappears indoors or a vehicle cannot be matched. A shop visit does not establish a sale.
3. Select a building, vehicle and another resident in turn. Verify that evidence from different residents never merges. Check a student or retiree for absent employment information.
4. Pause, resume, return to the menu and load the same city again. The previous selection must clear. Re-select by visible evidence. If the person cannot be identified reliably, record that limitation.
5. Compare the same in-game interval with and without the panel. Distinguish normal variation in routes or timing from any change in simulation throughput. Do not claim stability from one trip.

Ordinary observation leaves the camera alone. Crossing Paths offers explicit native camera controls. The mod sends no player inputs and writes no game saves. The optional loopback client serves only the opt-in modes described above. For this private trial the owner separately authorized remote computer use and local recording. The recordings, game files and save stay outside this repository. See [the proposed intervention test](../../docs/city-and-scale.md#first-pc-trial-card) and [usage boundaries](../../docs/clearance.md).
