# Which instructions changed the market?

**31 December 2026 UTC · Reliability pilot v1.** Freeze this protocol, decision prompts, case grid and executable implementation before inspecting new outcomes. In the [wholesale comparison](2026-12-31-wholesale-results.md), two prompt corrections together moved the main bargaining path from two to 38 meals. Those endpoints and the first observed disagreement are development evidence. The new crossings, response interventions and synthetic diagnostic cases have not yet been scored.

## Primary question

Does the seller correction alone recover more meals than the buyer correction alone? Compare **Seller minus Buyer** in total meals bought by all four original homes during terms 2–4. A positive difference supports this prediction in A. Zero or negative counts against it. Require a positive difference in each of A, B, C, Queue and Labels before calling the direction consistent. Repeat A is a check, not a sixth independent setting. Do not select a winning prompt or tune it to the results.

Use the [original rules](2026-12-31-wholesale.md) for the ordinary input bill of eight and the Talk menu throughout. Keep the two practice markets, four eight-day terms, manual processing, one seller and two shops. All paths share the first term's replies. Each later branch makes fresh calls. The first four households remain in the accounting even when a job disappears or a business closes. No external cash or donated supply after opening. No intervention affects a native game account.

## Two descriptions and their interaction

| Path | Buyer at bid | Seller at quotation and counteroffer | Applied seller response |
| --- | --- | --- | --- |
| Pilot | Original | Original | Live |
| Buyer | Revised | Original | Live |
| Seller | Original | Revised | Live |
| Both | Revised | Revised | Live |
| Old− / Old+ | Original | Original | Decline / match eligible term 2 counters |
| New− / New+ | Revised | Revised | Decline / match eligible term 2 counters |

The original buyer prompt said there was no minimum order. The revised one explains the automatic refill up to two units after payroll and its cash cost. The revised seller description distinguishes input quantities from costs in credits. The [amendment](2026-12-31-wholesale-amendment.md) documents the two changes. Neither correction changes actual costs or deliveries. The original buyer prompt deliberately reproduces an inaccurate description. This factor tests disclosure as well as wording.

For each setting compare Pilot with the archived first Talk path and Both with amended Talk. Check choices, contracts, wages, ballots, purchases, lots and cash, excluding timing, call renumbering and path labels. Compare the complete A repeat. Trace the first different decoded action at the initial negotiation and where it enters hiring, inventory, sales, consumer prices, household wages, meals, spending and debt. If anchors drift, report the drift. Do not attribute the entire historical reversal to this experiment.

Compute buyer effects at each seller description (Buyer − Pilot and Both − Seller), seller effects at each buyer description (Seller − Pilot and Both − Buyer) and the interaction **Both − Buyer − Seller + Pilot**. A nonzero interaction means the meal difference for a change depends on the other description. These are total differences within the simulated system. They include the later market feedback.

## Hold the seller's first response rule fixed

In term 2 only, collect a real proposal for every counteroffer. In the four intervention paths record the proposal before applying the designated decline or match rule. Never create an offer, change an outright acceptance or fill in a missing answer. The quote, the two buyer replies, all other actions and every later response remain live. This intervention can affect both shops at once. Compare the offer, bids and raw responses with the matching live path before interpreting a difference. Record absent counters, rules that did not change an answer, and upstream disagreements separately.

Compare Old+ minus Old− and New+ minus New− on immediate contracts, fulfilled deliveries and term 2 meals, then on total meals over terms 2–4. Compare both intervention paths with their own unrestricted anchor and check whether unchanged proposals lead to identical receipts. Compare New− with Old− and New+ with Old+ to measure the remaining difference under the same response rule. The rule expires after the first negotiation. It can initiate a persistent difference without accounting for all later decisions.

## Matched behavioral diagnostic

After all live markets close, score a separate set of fresh synthetic states using the same model and decision functions. These questions never settle a contract. An actor sees only its own state. The [runner](../../mod/CivicObserver/Tests/Reliability.cs) fixes twelve profiles, indexed 0–11. Shop is index modulo two, cash is 38 plus seven times index, stock is (three times index plus one) modulo five, prior sales are seven plus (five times index modulo eleven), and prior revenue equals sales times 4, 6 or 8 cycling by index. This designed grid is small and does not sample people.

For each profile ask for three buyer bids at prices 3, 5 and 7. Separately ask for a seller quote and a seller response to a counter one below each of the same three prices, at input bills of 8 and 32. This makes **132 states**. The seven full blocks use the revised base, menu rotated left, changed labels, an equivalent paraphrase, the original pilot description, then two exact repeats. An eighth block exchanges shop names for the 108 decisions that name one. Keep the question key fixed when relabeling. These 1,032 calls use no model fitting or market outcome data.

- Report action changes against base and score changes after mapping labels back to their original meanings. Separate each role. Compare price 3 versus 7 on buyer bids and seller responses. Compare input bill 8 versus 32 on quotes and seller responses. Record directions, not just counts. A buyer facing a higher price can counter or walk away. A seller facing a higher counter may be more willing to match. A higher production cost need not matter equally when inventory is already held.
- For each economic pair report whether its change fraction exceeds **each** of rotation, renamed labels, paraphrase and both exact repeats for that role. Ties do not qualify. Also show shop-name sensitivity and the original prompt contrast separately. This is a descriptive screen for this model, not a statistical test or proof of rationality. Fixed order does not eliminate drift. The state pairs share profiles. Scores are model outputs, not calibrated human choice probabilities.
- Market-level B and C rotate menus throughout the economy. Queue changes priority. Labels exchanges retail shopping names. None of those settings alone isolates an individual response. Do not extrapolate these results to citywide capacity or human behavior.

## Verification and stopping rule

Run the six series in the order A, B, C, Queue, Labels, Repeat A on the pinned local Decision 8B service. Stop on invalid, missing or expired responses or a failed audit. Preserve failed attempts and date amendments before any retry. Rebuild ledgers independently and reject altered answers, outcomes, scores and payments. Check the distinction between accepted rates, quantities requested, actual deliveries and retail purchases. Include opening refills in deliveries, and mark transaction prices undefined for periods with no sales. Count each call ID once per series and report diagnostics separately.

Run A separately in the paused lab. Inspect the eight paths and four terms, both proposed and applied decisions, total requests before and after browsing and the pinned household's native balance. Exit without saving, restore settings and confirm save hashes and model shutdown. Publish the code and fictional observations. Keep game files and recordings private.
