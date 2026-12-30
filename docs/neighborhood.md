# The neighborhood fund

A neighborhood elects a representative, awards a hardship grant and offers paid work to a resident. This is a private, opt-in addition to Cities II. The families and balances come from the loaded game. The election, assessments, job, grant and trust scores come from Civic Observer. The association can move actual household cash. It leaves the city treasury, employers, wages at regular jobs, native hiring, inventory and tax code alone.

## Start or stop

1. Open **Cities II + Nemotron**, load a city and pause. Keep the ordinary selection tool active. Code mods disable achievements.
2. Pin a resident in an occupied building. In Civic Observer Lab, choose 312 Ashridge Street, the Martin family and Todd.
3. Select **Neighborhood**. Review the transfers. **Council only** authorizes the council to collect assessments and disburse up to 60 every three game hours while the session remains active. An individual payer contributes at most 40 per term. Choose [Council and labor market](labor-market.md) to also authorize two firms to pay for contracts. The earlier shopping modes remain available.
4. Watch the election. While paused, the council can decide how to spend money. The amounts are unpaid until the simulation runs. Resume and check the payer and recipient rows for actual changes.
5. Use **Explore homes** to inspect the two buildings. A and B identify the buildings. Each button identifies one enrolled home. Gold represents Relief, green represents Jobs. An asterisk marks a home with a shopping request. An x marks an inactive seat. **Next adult** changes the person displayed. **Latest order** follows household requests. **Budget** returns to the accounts.
6. **Stop** ends the mandate. **Release** also unpins the person. Reloading clears the association. Only normal in-game consequences such as cash transfers can persist through a save. Exiting the game stops the private launcher’s model service. If a failed transfer reports an unverified rollback, reload without saving.

## Neighborhood build in Cities II

We tested on the owner’s Windows 11 RTX 5090 using Nemotron Mini 4.2B through the existing private launcher. In the separate lab city, we pinned Todd Martin at 312 Ashridge Street. The game showed 17 households in the first building. Our bounded sample linked 12 households there and eight in a second building. Together the enrolled homes contained **30 people**. Neither the 20 homes nor the available choices represent the entire city.

**The election.** At 11:07 the city was paused at frame 28,506,946. Layton (A5) defeated Leigh (B2) **18–2**. The Jobs votes came from Yvonne in A2 and Jeremy in B1. All 20 seats voted. The approved budget was 40 for direct aid and 20 for work. Layton chose to rank households by cash after rent per person. B2, the opposing nominee’s household, qualified for aid. Neither the winning candidate nor the recipient was selected by the player.

**The job.** A1 declined. Shannon in A11 accepted, reviewed an anonymous summary of neighborhood needs and advised neighbors to keep a reserve. She remained a student in the game. The worker and household receiving aid were different. Captures 37–40 of the original four-frame-per-second recording `Council` show the first offer, the move to A11 after a refusal, acceptance and the completed report. The panel still showed zero paid. This is a task created by the mod. It did not create a job at a game company.

**The money.** After resumption, frame 28,506,950 showed both lines settled. In the raw `Ledger` recording the panel showed 0 of 60 at 5.502 seconds and 60 of 60 at 5.750 seconds. Those are capture timestamps, not settlement latency.

| Household | Role | Before | After | Change |
| --- | --- | ---: | ---: | ---: |
| Piper · A9 | Grant payer | 4,619 | 4,579 | −40 |
| Norris · B2 | Grant recipient | 902 | 942 | +40 |
| Kingsley · B3 | Wage payer | 2,552 | 2,532 | −20 |
| Quinlan · A11 | Survey worker | 1,879 | 1,899 | +20 |
| **Total** | | **9,952** | **9,952** | **0** |

At 11:09 the panel showed 24 civic calls, 16 shopping calls and 10,937 tokens across accepted inputs and outputs. These counts exclude rejected and discarded work. Repeated game checks left both grants and wages unchanged until the next term.

**The effect on other residents.** The worker’s household had no self-advice. B2 received the reserve recommendation with +1 trust. A2 and B1 received it with −1. Todd also received the advice but allowed a pharmaceutical purchase at frame 28,513,222. The pharmacy gained 1,123 and Todd’s household lost 1,123. The shopping accumulator increased by 1,122. No delay was applied. The difference of one remains unexplained. The earlier [building-only run](building-society.md) had a different order at that frame. These comparisons do not isolate the effects of advice, the short-term consumption estimate or the model’s preferences.

**Model limits.** A9 voted Relief while its model text described low relief priority and high jobs priority. Generated explanations can be inconsistent or end mid-sentence. The code uses only validated choices. It never interprets a reason as an instruction or assumes it describes a verified motive.

### A new representative and a second contract

During the second term the same session elected Leigh under Relief, 17–3. The candidacies rotate between platforms by design. Ian in the Yardley household B6 accepted the first survey offer and delivered a reserve recommendation. The grant went to Todd and Debbie’s home. Both lines cleared at frame 28,540,790.

| Line | Payer | Before → after | Recipient | Before → after |
| --- | --- | ---: | --- | ---: |
| Grant | Piper · A9 | 4,799 → 4,759 | Martin · A1 | 1,827 → 1,867 |
| Wage | Carter · A2 | 2,757 → 2,737 | Yardley · B6 | 2,740 → 2,760 |

The second budget spent 60. The session spent **120 across four checked transfers** with zero net change across the accounts involved in each line. These are mod-directed redistributions. Other game activity can change household balances between terms. Yvonne represented A2 in the first term. Devin took over in the second, with −1 trust in each candidate’s household. Leigh’s household entered the second election with +2 toward Layton’s. Its session net was still +40 from the first term. Neither observation proves that trust caused a choice.

At 14:25, frame 28,543,038, the panel reported 47 civic calls, 102 shopping calls, 43,811 tokens counted in accepted responses and their inputs, and no missed civic replies. Four eligible shopping decisions had four current model answers. All four allowed the order. The [previous building experiment](building-society.md) recorded nine deferrals. Both sets were uniform, and they used different shopping conditions. A genuine measure of behavioral diversity needs matched exposures and repeated sessions. Both live elections favored Relief. A synthetic test covered the Jobs mandate.

The private offline review `Fund.html` keeps the two runs separate. The film `Council.mp4` shows the installed build’s first vote, report, grant and wage. The offline comparison also includes the second terms. No recordings or game files are in Git.

## Rules and assumptions

**Membership.** Begin at the pinned household’s road. Follow at most two road connections, capped at 64 edges and 256 unique nearby building links. Use horizontal distance up to 300 game units and check a household lease at the destination. Choose the closest qualifying second building. Include the pin first, then take eligible homes in game buffer order. The mode needs six households across the two properties. Each contributes up to 12 households. The overall cap is 64 adults. Nearby road segments are a sampling rule. They do not establish that real residents know each other.

**Elections.** Each three-hour term lasts 32,768 simulation frames. One adult per household represents it, rotating in roster order. The most socially oriented delegate in each building stands as a candidate. Building A fields Relief in the first round and Jobs in the next. This alternation is a design choice. Neither ideology nor party membership is inferred from occupation. The local model sees each delegate’s own circumstances, two trust values, the home’s net prior civic transfers and the competing programs. A majority of all seats must cast valid votes. The higher tally wins. Ties, insufficient turnout and missing leaders leave the budget unspent. A failed reply cannot count as a vote.

| Winning program | Hardship grant | Survey wage | Maximum total |
| --- | ---: | ---: | ---: |
| Relief | 40 | 20 | 60 |
| Jobs | 20 | 40 | 60 |

**Aid.** The elected delegate makes a separate model decision. The cash criterion ranks households by money left after rent per person. The supplies criterion ranks homes with positive estimated or current use by the fraction of a day remaining. Lowest wins. The representative cannot receive the grant. These are relative rankings. The fund does not establish that the recipient lives in poverty.

**Employment.** Offer a short paid survey assignment to an adult delegate in a different household from the beneficiary, the payers and the representative. Start with the lowest after-rent cash per person. Try up to three households. An accepted offer needs a second valid reply. The worker reviews aggregate pressure and advises saving cash or replenishing supplies. The mod pays a wage from another household’s game account only for a completed report with a valid transfer. The advice reaches the other households after payment. An offer, an acceptance, a report and a wage are four distinct events. The job is a modeled neighborhood contract, with no change to a citizen’s ordinary employer or commute.

**Funding.** The budget is spending authority. Funds stay in household accounts until each payment. The grant assessment goes to the eligible non-beneficiary with the largest surplus. The wage assessment uses a second eligible home. The protected balance is 100 plus nonnegative rent plus prior-day shopping. This is a fictional liquidity rule. There is no assessment when a line cannot be funded. Never issue a refund for money that was not collected.

The game thread rechecks the pin, leases, involved rosters and account limits before settlement. Each line is attempted at most once before the ordinary purchase probes. Read both cash balances, recheck, debit, verify, credit and verify both accounts. On an unexpected result, try to restore only values attributable to that operation and halt further interventions. A paid grant remains paid if a separate wage line is unavailable. The panel keeps each line’s evidence for the term and each home’s cumulative net during the session. Simultaneous save or process failure in the middle of two writes has no crash-recovery guarantee.

**Relationships.** Trust is directed, starts at zero and stays between −5 and +5 for this opt-in. Homes with the same revealed vote gain one point toward each other. Opposite positions cost one. Abstentions have no effect. A verified payment adds two points from recipient to payer and one from recipient to representative. There is no self-trust credit. At the next election, the model sees the household’s trust in the candidates. Shopping prompts include the surveyor’s recommendation and the shopper’s trust in that household. These are hypotheses about social behavior. They are not observed friendships.

**Shopping.** The [building run](building-society.md) revealed that the daily-use field could abruptly read zero just before checkout. In this mode only, a previous positive reading can inform the motive for at most 1,820 simulation frames, about ten game minutes. The panel shows the raw reading and marks an estimate separately. The prompt discloses the gap. A changed or late plan leaves the game in control. The single-household and building modes keep the prior rule.

## First field run

On the RTX 5090 we loaded the separate Civic Observer Lab city, paused, pinned Todd Martin at 312 Ashridge Street and started Neighborhood. Two residences, #376160.1 and #376097.1, contributed 12 and eight enrolled households respectively, 30 people in total. The starting resident’s own building had more tenants than the 12 enrolled. Building IDs are specific to this run.

**First term.** All 20 households voted for Relief. Layton from A5 won. The cash criterion selected the household of Leigh from B2, the opposing nominee. A nomination is assigned by the model rules. The candidate can support either program. The household labeled A9 had 4,619 and B2 had 902 while paused. At simulation frame 28,506,950 the checked readings were **4,579 and 942**. The same 5,521 remained across the two accounts. Three delegates declined the survey contract. The wage line remained unspent. At 11:12 B2’s balance read 969. The earlier assessment accounts for 40 of the increase from 902. The extra 27 is unexplained.

**Second term.** The platforms rotated between buildings. Leigh won 19–1 under Relief. A9 paid 40 again, going from 4,880 to 4,840, and the Martin household A1 went from 1,736 to 1,776 at frame 28,540,678. Three more survey offers were declined. At 14:15 the council had paid 80 across both terms. The panel showed 48 civic calls, 67 shopping calls and 30,045 tokens in accepted replies and their prompts. Shopping proceeded during this experiment, with three allows recorded by this point. Todd’s plastics request showed a debit of 1,213 on the initial update, a matching target credit and a shopping increase of 1,212. Jean’s media request showed a debit of 780 and no matching target credit. Keep those shopping discrepancies separate from the fully paired association transfers.

**Relationships.** B2’s trust in A5 at the second election was +2, consistent with a shared first vote and prior grant from the representative. B2’s own trust score remained zero. B2 voted Jobs in the second term. Its generated reason mentioned immediate relief. Treat the submitted choice and explanatory text as separate observations. The recording does not establish whether trust changed this vote.

The private film `Neighborhood.mp4` covers the **first term of the first build**. It shows the declined work and grant. The subsequent build changed how preferences were described. Its results are separate.

## Why we revised the prompts

Six fictional profiles run on the same local model initially returned six Relief votes and twelve declines. Changing both the order and wording of the platforms produced six Jobs votes in one revision. Some other phrasings produced votes opposite to the motives we expected. Those development results prompted a clearer description of economic priorities. They demonstrate sensitivity to the prompt. They do not isolate an order effect.

The installed variant gives each delegate two descriptions of how important competing concerns feel. The hardship score averages loss sensitivity and social concern, adds 12 for dependents and 15 for cash below rent, then adds four times trust in that candidate. The paid-work score averages novelty and patience, adds 12 for a worker and four times trust in the other candidate. For offers, the income motive uses a third of the sum of novelty and social concern, half the offered wage and 22 for a thin budget. The time motive uses half of patience, 22 for work, 15 for study, 12 for dependents and 20 for reported health below 40. Integer division rounds down. The wording distinguishes scores below 42, 42–64 and 65 or above. The model still selects among the permitted options. No score directly casts a ballot or accepts work.

Run [Tests/Behavior.cmd](../mod/CivicObserver/Tests/Behavior.cmd) with the private loopback model running at the menu. For each [fixture](../mod/CivicObserver/Tests/Behavior.cs), read the original vote and responses to wages 20 and 40, then the revised vote in two description orders and the two revised wage responses. No game state is used.

| Profile | Revised vote, both program orders | At 20 | At 40 |
| ---: | --- | --- | --- |
| 1 | Relief | Accept | Accept |
| 2 | Relief | Accept | Decline |
| 3 | Jobs | Accept | Accept |
| 4 | Jobs | Accept | Accept |
| 5 | Relief | Decline | Accept |
| 6 | Relief | Decline | Decline |

The wage response in profile 2 runs counter to a simple monotonic labor-supply model. These six cases informed prompt design. The two presentation orders swap program descriptions only. There was no independent validation against observed human choices. Future work should randomize wording and option order independently on held-out households and compare the model with deterministic scores and a wage threshold.


## Build and verification

Build with [Build.cmd](../mod/CivicObserver/Build.cmd) and the installed game’s managed assemblies. The tested game was Cities II 1.7.0f1, Steam build 26983845. The neighborhood build passed 231 synthetic checks, including split budgets, stale replies, case-specific model output, duplicate votes, membership conflicts, reserve floors and recovery from failed or partial account writes. The separate [rehearsal](../mod/CivicObserver/Tests/Run.cmd) executes the same neighborhood implementation with fake accounts and scripted answers. It covers both mandates, a completed job, rotation, an absent representative, a move, declined work and expiry. It verifies that settlement cannot run twice. [Tests/Behavior.cmd](../mod/CivicObserver/Tests/Behavior.cmd) exercises the local model separately. The six-profile results repeated after a model service restart.

Civic Observer and the private launcher ran on the 5090. The live tests used the separate lab city with autosave temporarily off. We observed the stop and cancel controls, ended play without saving, restored five-minute autosave with two slots, and verified the two original saves, the lab copy and all three companion files against their backups. The game and owned inference processes exited. The tests did not exercise saving during a transaction, injected live write failures or payment through a new game patch. Source and build output matched the installed version.

- Neighborhood build DLL SHA-256 `D6AF75D41E78F93AEEA0DE34783770E44CF3096D39E7396B371F1080C4855EA9`
- Pilot DLL SHA-256 `398BD6FC6DFF64F47AA43E9D8A6F442927F9FCD25F7E26A7EF2F33872E23BE99`

See [the rules](../mod/CivicObserver/NeighborhoodRules.cs), [live implementation](../mod/CivicObserver/Neighborhood.cs), [transfer guard](../mod/CivicObserver/BalancedTransfer.cs) and [prompt assumptions](../mod/CivicObserver/CivicPriorities.cs).
