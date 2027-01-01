# Can a courier save the last meal?

**1 January 2027 UTC · Last mile pilot.** In [71 live negotiations](../../research/transfer-calls.csv), Nemotron 3.5 Decision 8B played the two shopkeepers and a courier. Every seller asked three credits. Every receiving shop countered at one. Every seller accepted and every courier took the job for two. The meal reached the shop **exactly at the ten-minute deadline** in every case.

Across all 288 markets from the [warehouse study](2027-01-01-allocation-results.md), the extra trip raised meals served from **1,563 to 1,634 of 1,728**. That recovered every meal stranded at a shop. The other 94 never left the warehouse and were outside this contract.

The bargaining left no time to spare. **On a known eight-minute route, the shop still countered even though buying directly could get dinner there on time.** A [separate follow-up](#would-showing-arrival-times-change-the-offer) found that the way the clock appeared in the question mattered.

The original offers, responses and job decisions were fresh model calls on one local RTX 5090. We used the same model for every role with separate inputs. Prices, accounting and travel follow [preregistered simulation rules](2027-01-01-transfer.md). The game was closed. These 71 markets reuse two directions and the same underlying deal. They measure repeated presentations of the same bargain and cannot establish human behavior.

## Follow family S2

In the original warehouse run, requests 151 and 277 both ordered four. North got four and sold three. South got two and turned away its third family, S2. North's extra meal would be worth nothing after closing. Market 97 offered a way to sell it.

| Stage in episode 63 | Call | Decision | Client time |
| --- | ---: | --- | ---: |
| North quotes | 249 | Ask three for the spare meal | 27 ms |
| South responds | 250 | Offer one instead | 26 ms |
| North responds | 251 | Accept one | 25 ms |
| Courier chooses | 252 | Take the job for two | 24 ms |

The model took 102 milliseconds of measured service in total. The simulation charges four **market minutes** for bargaining, regardless of inference speed. At pickup South paid one to North and two to the courier. The trip took six more minutes. The customer was still there.

| At closing | No trade | Fixed direct purchase | Negotiated purchase | Same negotiation with four minutes of unexpected delay |
| --- | ---: | ---: | ---: | ---: |
| Arrival minute | — | 7 | 10 | 14 |
| North cash | 15 | 17 | 16 | 16 |
| South cash | 14 | 15 | 16 | 11 |
| Courier cash | 0 | 2 | 2 | 2 |
| Meals sold | 5 | 6 | 6 | 5 |
| S2 cash after payday | 10 | 3 | 3 | 10 |
| S2 loan payment | 0 | 10 | 10 | 0 |
| S2 wellbeing points | 2 | 12 | 12 | 2 |
| Bank closing cash | 72 | 74 | 74 | 72 |
| Location of unsold meal | North | — | — | South |

On time, South had 14, spent three and received five. S2 started with four, borrowed eight, paid five, earned six and repaid ten. Late, South still owned the meal and owed the courier the agreed pay. S2 took no loan. The courier and North kept the money. The rules make South bear the entire delivery risk.

## How much did the extra trip change?

The first-come distribution and the buyer rule stayed fixed. We revisited both priority orders for each of the 144 recorded shop pairs. In 217 replays there was no spare shop unit paired with an empty shelf. Those cases stayed in every total with no negotiation. Of the 71 eligible deals, **56 fed S2 and 15 fed N2**. All 71 increased cash for both shops and the courier. The primary prediction held on this grid.

| Branch across 288 markets | Extra dinners | Extra cash at sending shops | Change at receiving shops | Courier pay | Travel minutes | Total shop profit |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| No transfer | 0 | 0 | 0 | 0 | 0 | 4,547 |
| Fixed price two, direct | 71 | +142 | +71 | 142 | 426 | 4,760 |
| Fixed price one after counter | 71 | +71 | +142 | 142 | 426 | 4,760 |
| Fixed direct, delayed | 0 | +142 | −284 | 142 | 710 | 4,405 |
| Live decisions | 71 | +71 | +142 | 142 | 426 | 4,760 |
| Live decisions, delayed | 0 | +71 | −213 | 142 | 710 | 4,405 |

The fixed direct agreement bought three minutes of slack. Bargaining shifted one credit per meal from the seller to the receiving shop. It made no additional food available relative to the direct agreement. The warehouse study’s even allocation had also served 1,634 meals on equal demand. It left the shops with 4,902 profit, exactly 142 more than the courier solution. That amount became worker pay in this experiment. The scenarios assign different jobs and costs, so this comparison alone cannot rank social welfare.

With the original queues, total claims rose from 15,630 to 16,340 credits and collections from 15,054 to 15,764. Write-offs stayed at 576. Reversing the queues put a one-credit household last. The same deliveries fed 71 additional families relative to the reversed baseline but raised write-offs from 411 to 482. The last buyer could not repay in full even on the cheaper loan. Every branch closed with zero outstanding claims.

We also checked the funding constraint in a scripted case. Reserving ten of South’s fourteen credits still allowed the fixed four-credit bill. Reserving eleven blocked the job before dispatch. The future retail payment could not finance pickup. There was no such reserve in the live calls.

## The deadline the shops missed

We separately asked each actor what to do at each possible stage. We varied the route, pay, effort and presentation. These answers describe conditional choices, including responses to quotes that a seller might never make.

At a wage of two and effort of one, both shops knew the trip would take eight minutes. All 72 opening questions produced an asking price of three. **All 72 replies to that price countered at one.** All eight corresponding counteroffer replies accepted, and all eight job decisions accepted. A direct deal could have arrived at minute nine. A counteroffer dispatched at four arrives at twelve. The extra delay loses the sale and costs the receiving shop three credits. Passing would protect its cash but leave the family hungry.

| Forecast trip | Time of direct / countered arrival | On-time sales across recombined presentations | Late purchases | No dispatch |
| --- | --- | ---: | ---: | ---: |
| 6 minutes | 7 / 10 | 41,472 | 0 | 0 |
| 8 minutes | 9 / 12 | 0 | 41,472 | 0 |
| 11 minutes | 12 / 15 | 0 | 27,000 | 14,472 |

Each row is an exact recombination of recorded answers, using 20,736 menu assignments per direction. It weights North and South equally. The same few model responses supply many combinations. Each count represents a possible presentation. At six minutes the table contains 576 direct deals that broke even for the receiver. None occurred in the 71 live negotiations. This distinction matters when judging how often a deal benefited everyone.

### Would the courier take the work?

The worker was paid on departure. Each credit was worth one point and effort reduced points without moving cash. These were separate job questions across directions, trip lengths and four presentations per combination. We saw no job choice change from moving or relabeling the options.

| Pay | Effort | Accepted / 24 |
| ---: | ---: | ---: |
| 1 | 1 | 0 |
| 1 | 3 | 0 |
| 2 | 1 | 24 |
| 2 | 3 | 0 |
| 4 | 1 | 24 |
| 4 | 3 | 24 |

The courier accepted all 72 positive-net offers, rejected all 48 negative ones and declined all 24 ties. This was a single job with rest as the alternative. There was no competition for labor or estimate of a real reservation wage.

The shops were more sensitive to presentation. Varying only visible order changed at least one action in 20 of 108 seller groups, 71 of 216 receiving-shop groups and one of 72 final seller groups. Varying only the letters changed 15, 69 and one group respectively. No groups were incomplete. All 468 exact repeats and all 284 live calls matched the corresponding conditional choices and score vectors.

## Would showing arrival times change the offer?

We froze a [separate exploratory comparison](https://github.com/ericksoa/political-economy/commit/3c1b189d107a4f7a2d515521601411fb4c092253) after seeing the eight-minute failure. We asked only the receiving shop. The economics stayed fixed across displays. First the buyer saw departure minutes one and four, then the corresponding arrival minutes nine and twelve, then arrivals plus cash changes. We balanced the order of those conditions. All 144 fresh departure controls matched the earlier prompts, answers and scores.

| Seller’s quote | Information shown | Buy directly | Counter | Pass |
| ---: | --- | ---: | ---: | ---: |
| 3 | Departures | 0 | 72 | 0 |
| 3 | Arrivals | 40 | 3 | 29 |
| 3 | Arrivals and cash changes | 0 | 0 | 72 |
| 2 | Departures | 2 | 69 | 1 |
| 2 | Arrivals | 67 | 0 | 5 |
| 2 | Arrivals and cash changes | 50 | 0 | 22 |

At the three-credit quote, explicit arrival times reduced counters by **69 of 72**. A direct purchase and passing both leave the shop’s cash unchanged. Only a purchase can feed the customer. With cash changes visible, the shop passed every time. With arrivals alone, it chose direct purchase in five of 36 presentations when North was selling and 35 of 36 when South was selling. The roles were otherwise financially symmetric. This large difference limits how far we can generalize.

Two credits was a hypothetical lower quote. Buying directly now earns one. Adding the cash figures reduced direct buys from 67 to 50. Of the 67, 21 switched to passing, while four earlier passes became purchases. Showing the arithmetic did not guarantee a profit-maximizing answer.

The [432 follow-up records](../../research/transfer-clock.csv) contain choices only. We did not post new sales or count meals from this test. The prompts varied words and numbers together. We cannot infer a motive, or that these responses would persist in another city. See the [follow-up design](2027-01-01-transfer-clock.md) and run `python3 -B research/transfer_clock.py` to reproduce it.

## Measured work

The two studies made **3,416 local model calls**. All returned valid choices, with no timeouts, missing replies, invalid actions or retries. The reported usage was 1,096,915 input tokens and zero generated tokens. The scorer returned bounded choices and scores. Service time includes the request and response. A decision time of 26 milliseconds does not imply a 26-millisecond delivery.

| Purpose | Calls | Input tokens | Total service seconds | Median / p95 ms |
| --- | ---: | ---: | ---: | ---: |
| Live negotiation | 284 | 84,703 | 7.297 | 26 / 27 |
| Conditional questions | 2,232 | 720,744 | 57.623 | 26 / 27 |
| Exact repeats | 468 | 145,452 | 11.943 | 26 / 27 |
| Receiving-shop follow-up | 432 | 146,016 | 11.408 | 26 / 27 |

The four calls in a live negotiation took a median of 102 ms and p95 of 104 ms in summed service time. Launch and warm-up took 9.589 seconds for the original run and 5.857 seconds for the follow-up. The sequential batch took 7.464 seconds, probes and repeats 71.301 seconds and the separate follow-up 11.713 seconds. Both local service sessions ended after scoring.

| SHA-256 | Original | Exploratory follow-up |
| --- | --- | --- |
| Client executable | `13d175305793f1f8674a7e696f30a7336fc9e6e64ef403405f8c5c79c9905725` | `3c7501ffab3d4bc7b3eb11a6f6be4608a0656e7910c85386098ba3db10839856` |
| Original replies | `41cf6931bd351edcc41b9cfecda99e5f4a34b113d3b46756112693261ff94ff1` | `f4e1447d452f042ded221bed8935606b48c3a6310054463af10140bf780e9d51` |

## Reproduce the result

The [protocol and study code](https://github.com/ericksoa/political-economy/commit/4d38f4881fa96ededb8d020766ce13d7bcfaaf29) were frozen before scoring. The [study plan](2027-01-01-transfer.md) gives the full rules and launch instructions. The replay needs Python 3 and no game, model, network or external packages.

```sh
python3 -B research/transfer.py
python3 -B research/transfer_design.py --test
python3 -B research/transfer_design.py
python3 -B research/transfer_results.py --episode 63
python3 -B research/transfer_results.py --check research/transfer-markets.csv
```

- The [calls](../../research/transfer-calls.csv) use one-based request numbers. A positive `episode` is a live negotiation. Zero identifies conditional questions, with `repeat` marking exact repeats. The `slot` tracks the input before branching, so gaps are expected. The [schedule](../../research/transfer_design.py) reconstructs the visible text and the order of the legal actions. The letters assigned to those actions are in `mapping`. The digits in `menu` give their zero-based display order. Scores are in submitted letter order. The client takes the highest score, with no calibrated interpretation.
- The [market table](../../research/transfer-markets.csv) has seven paths per first-come market. Link each row to the [prior orders](../../research/allocation-markets.csv) using the North and South call numbers and priority. The `family` field identifies the potential recipient of a spare shop unit. It stays blank as a dash in ineligible markets, even when other families went hungry. Dispatch and arrival of −1 mean no trip. The row's `pay` and the ledger's `courier` are two views of one payment. Only the live row charges the episode's service time. The linked actions in the delay and reversal paths are reused.
- The [independent checker](../../research/verify_transfer.py) derives cash, stock, time, claims and family outcomes from the original market. Before scoring we checked 10,368 scripted replays, rejected 68 damaged settlement records and 32 damaged call logs, and tested a timeout at each decision stage. We reproduced the schedule, both CSVs and the analysis byte for byte from the frozen code and original replies. This verifies accounting and provenance within the simulation. It cannot validate travel times, real wages or human preferences.

## Next experiment

Who should pay the last credit that makes an on-time sale profitable? Hold the eight-minute ride, two-credit wage and five-credit retail price fixed. Compare an ordinary three-credit quote with a one-credit discount funded by the seller and a one-credit municipal payment to the receiver only after a verified on-time sale. Both interventions can leave the receiving shop one credit ahead. Only one charges the public budget. Include the shops’ freedom to refuse, a finite treasury, late arrivals and a check with the shop names exchanged. Count dinners delivered, seller and buyer margins, courier earnings and public spending. Test the full negotiation before treating any isolated choice as a sale.
