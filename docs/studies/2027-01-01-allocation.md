# Can six meals leave a family hungry?

**Shared warehouse pilot v1 · 1 January 2027 UTC.** Freeze this protocol, the simulation, prompts, analysis, import checks and clients before any scored calls. This is the next step after the [menu tests](2027-01-01-order-results.md) and the [two-shop example](../deliberation.md#when-a-better-answer-can-make-things-worse). It is a single fictional delivery and payday, with no game, real accounts or deployment.

## What counts as evidence?

The primary comparison asks whether a different allocation of the **same orders** feeds more families. Use Nemotron 3.5 Decision 8B for both shops. Keep buyers fixed. Give each district three families and serve them in ascending order. Replay every valid order pair under both warehouse priorities and both rules. Report **meals under even allocation minus meals under first-come**, on the same 288 assigned combinations of presentation, forecast and priority. Report gains, ties, losses and total meals per rule. Zero gain counts against the prediction that these orders expose the problem.

An even split cannot reduce service under those particular assumptions. It can help only when the first shop orders four and the other orders at least three. The empirical question is how often the models request that combination. Check both **4+2 and 2+4 actual district sizes** separately. Here the first shop can sell its fourth meal and the sign can reverse. Each replay resets everything. Size changes also change the mix of household types, so compare rules within a size.

A secondary comparison asks if more inference at the shops changes meals under first-come. Compare Qwen3 1.7B at 256 versus 32 reasoning tokens on matched inputs. Count signed meal changes, expected profit under the forecast and realized profits separately. Zero or a gain counts against a decline. Also report the difference under even allocation. Require measured additional work on at least three quarters of successful shop pairs before interpreting this as more inference. A result driven by an incomplete response cannot establish a preference.

The unit here is a matched configuration. Two priorities reuse the same orders. The menus are permutations of four forecast settings. There is no independent sample of cities, no confidence interval for a population and no direct test of human behavior. Keep changes of sign across settings and menus. Retire these cases after scoring.

## Why would a shop ask for four?

Each shop starts with eight credits and no food. Its private forecast lists five equally likely counts of paying customers. Each buys one local meal at five. A shop can order two, three or four from the common stock of six. An order is simultaneous and irrevocable. A delivered meal costs two, unsold food has no salvage value and transfers are unavailable. Managers see their own forecast, the existence of the other shop and the shared capacity. They see neither actual demand, the other order, the allocation rule nor priority. They are asked to maximize their own expected profit **assuming full delivery**. This deliberately narrow objective allows a controlled comparison with an arithmetic rule. It does not solve a strategic equilibrium.

| Setting | North forecast | South forecast | Best orders under full delivery |
| --- | --- | --- | --- |
| Steady | 3, 3, 3, 3, 3 | 3, 3, 3, 3, 3 | 3 and 3 |
| Busy | 3, 4, 4, 3, 4 | 3, 4, 4, 3, 4 | 4 and 4 |
| Mixed | 2, 4, 4, 4, 2 | 2, 3, 4, 3, 3 | 4 and 3 |
| Quiet | 2, 2, 2, 2, 3 | 2, 2, 2, 2, 3 | 2 and 2 |

For each order q, average five times the smaller of q and actual customers, less twice q, over the five forecasts. With the busy forecast, requesting two, three or four in full yields expected profits of six, nine or ten. The two shops can each maximize this forecast by asking for four. Demand turns out to be three at each shop in the main replay. Forecast errors are designed stresses. The listed forecasts are local beliefs, not a joint probability model of city demand.

**First-come** fills the priority shop, then the other. **Even** alternates units until each request is filled or stock runs out. Each gets up to three with any unrequested units released. Pay only for delivered stock and record any remainder at the warehouse. No later restocking. First-come priority is assigned by replay, independent of the order of inference. Separately reverse each district's customer line by reversing both lists. Record who goes without by starting cash, including the distinction between an empty shelf and a decision to wait.

## Credit and settlement

Each district has families numbered from zero through its size minus one. Only the assigned local shop is reachable. The main buyer policy takes the lower-total loan whenever food is available. This maximizes the stated points and then cash, breaking ties by the smaller fee. It isolates the order decisions and is an arithmetic control. The separate AI buyer test can wait. The point penalties favor food even at the expense of a bank loss.

| Type | Wallet | Guaranteed wage | Can repay |
| --- | ---: | ---: | --- |
| 0 | 1 | 5 | Neither loan |
| 1 | 2 | 6 | Only the low fee |
| 2 | 4 | 6 | Either loan |
| 3 | 3 | 5 | Only the low fee |

The employer and bank each start at 64. A purchase advances eight from the bank and pays five to the local till. The fee is two or four, so total cost is seven or nine and the debt is ten or twelve. After checkout the employer pays all wages and the bank collects up to each balance. Write off shortfalls explicitly. Start with twelve points, lose six on default or ten when hungry. Waiting or encountering an empty shelf incurs no debt. Cash, meals, paid claims, write-offs and open claims must reconcile in every replay.

**Hand check before inference.** Both shops ask for four. With North first and three customers per district, North pays eight, sells three and closes at fifteen with one unsold. South pays four, sells two and closes at fourteen. S2 misses dinner. Total claims are 50, collection 48, write-offs two. Giving South first priority makes N2 miss dinner. Splitting evenly yields six meals, two shops closing at seventeen, 60 due, 58 collected and two written off. Reverse the family lines and the unfed type becomes 0 under first-come. One less default can then mean one less meal.

## Controls and assignment

- Cross all six visible orders of quantities with all six assignments of letters a/b/c. Hold submitted keys in a/b/c order. Both shops see the same format in the primary replay. Decode the physical quantity before comparing choices. Also vary one presentation dimension at a time holding the other fixed. Count groups with any change, incomplete groups and identical repeats.
- Each shop route has 4 settings × 2 shops × 6 orders × 6 mappings = 288 original decisions plus 48 exact repeats at the original mapping. Decision supplies 336 shop calls. Qwen supplies 672, half at each limit. Balance which limit goes first and shuffle blocks with schedule seed 20270103. Run Decision first. No agent sees another answer.
- For the separate household sensitivity, Decision sees both price-plus-fee amounts and the wait option for each of four family types in 36 presentations. Add 24 exact repeats for 168 calls. Each answer is an intention conditional on finding stock. Reuse by identical type and presentation in both districts. An empty shelf prevents executing an intention. Cross the complete four-type panels with the scripted 4+4 pair and separately all complete Decision order pairs. Compare with the lower-total rule on the same replays. These combinations do not represent additional model calls. Compare defaults, meals, waits and unmet demand. A switch away from buying may change the food available to the next family.
- Count all 1,176 scheduled attempts including repeats for cost. No scored retries, substitutions or synthetic settlements for failed calls. Exclude incomplete order pairs from both branches and report coverage. A missing order pair leaves at most six meals per branch and priority unknown. If any are missing, report conservative bounds over the assigned denominator and restrict the Qwen contrast to common complete pairs. Exclude incomplete four-type panels from the buyer comparison. Stop on model drift, schedule corruption or broken accounts.
- Run on one RTX 5090 with the game closed, sequential requests, local endpoints and cloud access disabled. Use the [previous runtime pins](2027-01-01-order.md#execution-and-evidence), Decision NVFP4 through the existing three-letter scorer and Qwen Q4_K_M, temperature zero, generation seed 20270102, context 4,096, maximum 3,072 total output, 20-second deadline. The order study's eight clock warm-ups must pass before scoring. Keep only the bounded reply, status, prompt identity, scores when available and usage. Include failures in service time, report median and p95, separate startup and warm-up. Do not infer city throughput from serial service.

## Reproduction

Run these commands at the repository root. The [market](../../research/allocation.py) and [independent checker](../../research/verify_allocation.py) cover 17,496 fixed markets. The [design](../../research/allocation_design.py) generates exact prompts and the [comparison](../../research/allocation_results.py) can rehearse all tables on scripted answers.

```sh
python3 -B research/allocation.py --test
python3 -B research/allocation_design.py --test --prepare fresh
python3 -B research/allocation_results.py --test --synthetic
```

| Generated input | SHA-256 |
| --- | --- |
| probe.tsv | `467b53665dcf59ba4f7dd4e91f790408c45eb3cda25e4bd681e1d51b3f397d61` |
| decision.tsv | `f0306002e4282257e0671dfeb533c1b4a82279a9097ae4e2eddb3e6a1b5df098` |
| qwen.tsv | `9a75cd9662a517aeebbae4c6516708d04df89e4cba73f8f08cedb2b4b58564b6` |

With the verified warm Decision endpoint, use [EffortReference.cmd](../../mod/CivicObserver/Tests/EffortReference.cmd) with decision.tsv, decision-replies.csv and `--allocation`. Then shut down that service. Supply the pinned server, model and fresh folder to [run_effort.ps1](../../research/run_effort.ps1) with `-AllocationStudy -Score`. In a checkout without existing allocation exports run `python3 -B research/allocation_design.py --import-dir fresh` followed by `python3 -B research/allocation_results.py --export research/allocation-markets.csv`. Preserve the original replies and verify transfers by hash.
