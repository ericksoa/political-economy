# One missing shipment, two futures for the same household

A researcher moves one control. Tomorrow, four of six expected food deliveries to the east district will fail. The researcher never chooses a household, orders a truck, fixes a price or tells anyone how to vote. The proposed demonstration follows the city's response and lets the viewer discover who went without food.

The [offline experiment](../food-shock.html) implements the fictional cases below. The [rehearsal record](rehearsal.md) compares the hand calculations with what the browser showed. There are no live agents, web deployment, game data or game automation. The [spending plan](budget.md) separates the cost of building it from the cost of running it.

## A 90-second storyboard

The times describe a viewer walking through completed histories. A live run could take longer. The [Twitch running order](twitch.md#the-first-90-seconds) uses these same figures. In the broadcast scenario the researcher has already set the disruption. Spectators can inspect the result. They cannot set the shock or choose recipients.

| Time | What the viewer does | What the viewer should be able to verify |
|---|---|---|
| 0–15 s | Inspect day 1 and the researcher’s chosen disruption to day 2 supply. | All twelve households receive one ration on day 1. Each branch has the same opening inventory, people, budget, commitments and information. |
| 15–35 s | Watch a fixed policy beside a public office with discretion. | The shortage becomes visible to the office only when the shipment fails. What did it know, what could it spend and what did it actually do? |
| 35–55 s | Start at citywide food access and select the east district, then renters and household B-04. | The totals reconcile. A named resident can be followed through the same dates in both histories. The observer cannot give that resident extra attention from a model. |
| 55–75 s | Inspect the second day's decision, payment and delivery separately. | Trace the ration from the outside supplier to the public purchase and confirmed delivery. A message promising relief is insufficient. |
| 75–90 s | Return to the city and ask what the food purchase displaced. | Report unmet need, who bore it, public cash and the competing service. Mark electoral effects unknown until a later study actually observes them. |

The first version of this exercise fits on paper. Pause just after the food order. Ask whether B-04 received a ration and what evidence would change the answer. An order can fail. Even a confirmed receipt leaves consumption unknown. A later web view could show experimental histories side by side, with a clearly labeled jump to a live camera when a resident can be identified in the running game. A missing game counterpart remains visible as a gap.

## The arithmetic a reader can challenge

There are six households in each of two districts, A and B. For this small exercise each household represents one adult who needs one ration per day. No carryover or substitute purchases are available. Normal deliveries are prepaid. Day 2 opens with $12 in public cash, of which $6 is already committed elsewhere. The remaining $6 can fund three emergency rations at $2 each or a $6 bus repair. Funds unused on day 2 remain available for the repair on day 3.

In the disrupted case only two normal rations reach B, down from six. A still receives six. The example office orders as many missing units as its purchasing limit and the free budget allow. It learns of any failure after ordering and pays only on delivery. The outside seller can deliver up to three extra rations that day. In the fixed-policy comparison the office cannot reallocate the bus money. These conditions are illustrative, including the assumed scarcity and delivery timing. An office that knows the disruption in advance would answer a different question.

| Day 2 | Ordinary rations | Emergency deliveries | Unmet households | Cash after food | Bus repair affordable? |
|---|---:|---:|---:|---:|---|
| Normal supply, fixed policy | 12 | 0 | 0 | $12 | Yes |
| Normal supply, discretion | 12 | 0 | 0 | $12 | Yes |
| Disruption, fixed policy | 8 | 0 | 4 | $12 | Yes |
| Disruption, discretion with the example rule | 8 | 3 | 1 | $6 | No |

Every row must account for twelve needs. In the last row the city pays $6, the outside seller receives $6, its stock falls by three units and three households get one unit each. Reduced unmet need costs $2 per additional household served. The lost repair option matters. A service that remains affordable has not necessarily been delivered. On day 3 normal supply resumes. The day 2 shortfall remains part of the history. No actual repair is simulated.

The shock adds four unmet needs under the fixed policy and one under the illustrative rule. The difference is **three avoided shortfalls**. This follows from the assumptions. It provides a known answer for testing, without establishing that an autonomous mayor works or that people will act this way.

### Can the same person be found from both directions?

For this illustration B-01 and B-02 own their homes. B-03 through B-06 rent. Let the fixed queue initially follow number order. B-01 and B-02 receive ordinary supply. Emergency deliveries, if made, reach B-03 through B-05. B-06 is still unserved.

| What the viewer selects | Disruption, fixed | Disruption, example response |
|---|---:|---:|
| Unserved in the city | 4 / 12 | 1 / 12 |
| Unserved in B | 4 / 6 | 1 / 6 |
| Unserved among B renters | 4 / 4 | 1 / 4 |
| B-04 resident | Misses a ration | Receives emergency food |
| B-06 resident | Misses a ration | Still misses a ration |

Reverse the queue. B-06 and B-05 now get ordinary food. B-04 receives relief, and only B-01 goes without. The same citywide improvement can coexist with **zero** remaining renter shortfalls. This is a consequence of the artificial queue. No causal conclusion about tenure follows. A reader must be able to find the resident who lost out as easily as the featured beneficiary.

**Two errors for the reader to catch**

1. “The city ordered three units, so only one household missed a ration.” With zero delivery the shortfall remains four.
2. “One $6 shipment justifies both $6 debits.” A second debit would reduce cash to zero, violate the $6 commitment and leave a $6 gap against the supplier’s single receipt.

If a reader cannot identify both errors, revise the comparison before adding model calls.

## What would justify calling the city self-governing?

A canned ration purchase tests accounting. A stronger trial would give an authorized institution limited resources, delayed information and more than one permissible action. It could decline to act, protect the transport service, buy food or seek approval to use reserves. The human would set the scenario and the institutions under study before the branch. Officials, firms and residents would make the subsequent choices.

Test an unexpected supplier failure, a higher price, an already repaired bus and a district with no shortage. Compare identical information and budgets across a fixed response, a conditional rule and any separately approved model. The [runtime estimate](budget.md#2-runtime-cost-of-an-experiment) prices the extra comparison separately. Record delays, unmet need across groups, unauthorized commitments, the public cost and service losses. A model earns further evaluation only if it improves a predeclared outcome on unfamiliar cases within agreed cost and harm limits. A plain rule could win.

| Future player duty | Possible institutional conflict | Evidence beyond an announced decision |
|---|---|---|
| Operating budget | Protect reserves or finance immediate relief | Authorized appropriation, payment, counterparty and obligations displaced |
| Zoning | Permit more housing or preserve industrial land | Decision, permits, eventual construction, displacement, rents and vacancies |
| Infrastructure | Repair transit or preserve food access | Funded work, restored service, travel times and missed shifts |
| Public services | Which district gets scarce capacity? | Who actually receives service, queue length, exclusions and a later vote |

These powers would require separate institutional and technical approvals. The first crisis could be examined independently of the game. An unattended player on Steam is a [separate clearance question](clearance.md).

## Scenario controls and political outcomes

| Possible control | External condition the researcher could vary | Outcomes to measure without prescribing them |
|---|---|---|
| Food supply | Lost deliveries, geographic exposure, duration and warning time | Prices, substitution, shortages, hunger and emergency spending |
| Credit | Cost or availability of outside funding | Lending, defaults, hiring, asset sales and inequality |
| War exposure | Trade disruption, energy cost, displacement or mobilization timing, varied separately | Migration, production losses, public finance and political response |
| Political information | Exposure to a campaign message, credibility of its source or information delay | Beliefs, organizing, abstention, platform choice and enacted policy |

A supply interruption alone does not establish famine. A future study would need duration, severity and health or food-security evidence. Likewise, a fall in incumbent support does not by itself measure populism. A candidate starting point is [Mudde's discussion of people, elites and the general will](https://doi.org/10.1111/j.1477-7053.2004.00135.x). Predefine a classification, code platform claims without seeing the treatment and compare rhetoric, support, turnout and actual policy separately. If a researcher directly sets sentiment, label it an imposed initial condition and exclude it from claims that sentiment emerged.

## Does the observation itself change the result?

Compare four matched conditions at the same simulated times. Run without a viewer, move a camera without selecting anyone, follow preselected residents and switch rapidly between demographic views. Reverse who receives attention within comparable pairs. Include people indoors, in transit and outside the visible district.

- Compare which people receive decision opportunities, model calls, token budgets and missed deadlines. Keep viewer explanations separate from the resident's own information and inference allowance. Record changes in other people's outcomes as well.
- For deterministic cases, require identical choices, transfers and outcomes. For noisy trials first measure repeat-control variation, declare meaningful equivalence bounds, and report an inconclusive result when intervals are too wide. A failure to detect a difference cannot establish equivalence.
- Measure wall-clock slowdown separately. An unchanged frame rate says little about decisions arriving too late. Record lost identities, stale events, branch confusion and recovery after reload.
- The target is selection of **any** person. Report eligible residents, complete histories, live camera availability and failures separately. A few successful follows cannot certify universal coverage.

The [observatory reading tasks](observatory.md) address what a second reader can verify. The [city trial](city-and-scale.md#first-pc-trial-card) addresses what the installed game can actually reveal.
