# Did getting the bank’s money back help families eat?

**31 December 2026 UTC · Banking pilot v1.** With the same five loans, collecting just after North's savings returned recovered **54 of 54 credits in principal**, plus five fees. Collecting just before release recovered eight credits and no fees. The bank lost less principal on North’s loan in every setting. Household purchases fell in three settings, rose in one and held steady in one.

A separate rule protected the bank’s ability to make one eight-credit household advance when considering a business loan. It prevented lending to the store in just one setting. The warehouse absorbed the unpaid bill. Households received 11 loan offers over the next seven days and declined all 11.

[Design frozen before scoring](https://github.com/ericksoa/political-economy/blob/47931f40ca6e691658da0bb693e19b844e931a48/docs/studies/2026-12-31-banking.md) · [Bank settlements](../../research/banking-bridges.csv) · [Daily receipts](../../research/banking-days.csv) · [Repeat the analysis](#how-to-verify-it) · [In-game guide](../../mod/CivicObserver/README.md#banking-rules-and-creditor-rights)

## What four credits meant to one household

In the main setting, A, North accepted the same nine-credit bridge loan under both collection rules. North knew whether its savings would be available to repay. The first choice that differed came **before** the bank collected. On day six of term 2, North posted a price of six under Early and four under Late. Four was exactly what Home 4 had left.

- **Early.** Home 4 declined credit that day and ended the term with four credits, two meals and no debt. It earned another 16 at the warehouse the following term and bought two meals. In the last term, South hired it for 24 and it bought four more.
- **Late.** Home 4 spent its last four on the cheaper ration and borrowed eight to buy another on day eight. It ended the term with four meals and a debt of nine. The next warehouse wage of 16 left seven after repayment. Rations cost eight. The household declined eight loan offers. In the final term it had no job. It bought no meals in either later term.

Home 4 gained two meals initially and finished with **four instead of eight** over the three terms. Follow `h3` in [run 1](../../research/banking-days.csv) alongside [jobs and repayments](../../research/banking-workers.csv). These are verified choices in a simulated market. We cannot tell why the model chose a different price or how a person would have behaved.

## What the bank could collect

The four paths share a warehouse, two shops, a bank and four households. After first-day checkout in term 2, a 48-credit storage assessment reverses the earlier assurance of no bill. The warehouse collects above eight from North. In all paths, households get their ordinary first-day credit window before the bank considers financing the shortfall. When accepted, the bank pays the warehouse directly and claims principal plus one.

**Early** collects from the day-eight till before savings return. **Late** collects after they return. **Floor** applies the lending floor to Early. **Both** applies it to Late. The ledger uses `dual` for Both. The floor applies only to the business loan decision. Households may spend the protected funds. Neither policy adds cash or inventory.

| Setting | Principal lent without floor | Early cash recovered | Late cash recovered | Change in principal lost | First changed North choice during term 2 |
| --- | ---: | ---: | ---: | ---: | --- |
| A | 9 | 2 | 10 | −7 | Day 6 price, 6 → 4 |
| B | 2 | 1 | 3 | −1 | None |
| C | 17 | 3 | 18 | −14 | Day 6 price, 8 → 6 |
| Queue | 17 | 0 | 18 | −17 | Day 4 order, regular → none |
| Labels | 9 | 2 | 10 | −7 | Day 6 price, 8 → 6 |

In A, the [primary endpoint](2026-12-31-banking.md#questions-and-comparisons) was **−7**. Under Early, North had two in the till and 83 held back. Releasing the 83 first would have covered the full claim of ten even with every Early trading decision fixed. In the actual Late run North had six in the till and 83 released. The bank collected ten and North closed with 79. The improvement in repayment did not require the model to change its trading.

The same calculation on each Early history gave the same recovery as the corresponding Late run. Floor versus Both also matched the fixed-trading calculation, including the zero claim in C. This arithmetic is specific to the savings available in these histories. The calculations do not simulate the effect of lending the recovered money again.

## What the reserve protected in C

The bank had 19 after first-day household lending. North needed 17. Lending would have left **two**. The floor required at least eight. The bank withheld the entire offer under Floor and Both. North had no choice to refuse in those paths. A loan was offered and accepted under Early and Late. The floor was slack everywhere else.

| Setting C | Early | Floor | Late | Both |
| --- | ---: | ---: | ---: | ---: |
| Principal advanced | 17 | 0 | 17 | 0 |
| Bank principal loss | 14 | 0 | 0 | 0 |
| Warehouse loss | 0 | 17 | 0 | 17 |
| North deliveries, days 2–8 | 3 | 0 | 4 | 0 |
| Household offers, days 2–8 | 0 | 11 | 0 | 11 |
| Household loans accepted, days 2–8 | 0 | 0 | 0 | 0 |
| Meals, days 2–8 | 2 | 2 | 3 | 2 |
| Household loans, terms 3–4 | 2 | 6 | 3 | 6 |
| Meals, terms 3–4 | 17 | 24 | 11 | 24 |

The two floor paths produced identical outcomes in C. The warehouse wrote off 17 and suspended deliveries. No bank claim remained to collect. This is a shift in who bears the loss. It differs from the fully repaid loan under Late. Comparing Floor with Early, the extra seven meals came entirely in the next two terms. Under Both versus Late, households bought one fewer meal during the seven days after the shock, then 13 more over the next two terms.

In C, Home 2 earned 16, repaid nine and kept seven. Under Floor it declined six loan offers on days 3–8. Under Late it bought a ration for six from North on day six. The floor affected supply as well as credit. The four homes could not be treated as independent borrowers with the same food available to them in each path.

## Household purchases and work

All four homes remain in every total. The following 24 days include the first checkout before the bill. The interaction measures how the effect of adding the floor differs between collection rules. Compute (Both − Late) − (Floor − Early).

| Setting | Early meals | Floor meals | Late meals | Both meals | Late − Early | Meal interaction | Principal loss interaction |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 28 | 28 | 16 | 16 | −12 | 0 | 0 |
| B | 20 | 20 | 26 | 26 | +6 | 0 | 0 |
| C | 21 | 28 | 16 | 28 | −5 | +5 | +14 |
| Queue | 19 | 19 | 19 | 19 | 0 | 0 | 0 |
| Labels | 27 | 27 | 18 | 18 | −9 | 0 | 0 |
| Repeat A | 28 | 28 | 16 | 16 | −12 | 0 | 0 |

A, B and C vary option order. Queue changes household priority. Labels changes shopping action names. In B, the recorded choices stayed the same through term 2. The first subsequent difference was staffing. North chose one position under Late and zero under Early in term 3. The results depend on the market history and the presentation of choices.

| Sums across five settings, terms 2–4 | Early | Floor | Late | Both |
| --- | ---: | ---: | ---: | ---: |
| Business loans accepted | 5 | 4 | 5 | 4 |
| Principal advanced | 54 | 37 | 54 | 37 |
| Principal lost | 46 | 32 | 0 | 0 |
| Business loan fees received | 0 | 0 | 5 | 4 |
| Business loan fees unpaid | 5 | 4 | 0 | 0 |
| Warehouse loss on storage | 0 | 17 | 0 | 17 |
| Paid household terms | 38 | 39 | 32 | 35 |
| Wages | 808 | 840 | 656 | 736 |
| Household spending | 854 | 902 | 712 | 800 |
| Meals | 115 | 122 | 95 | 107 |
| Household loans taken | 19 | 23 | 21 | 24 |
| Household write-offs including fees | 49 | 49 | 54 | 46 |
| Closing household debt | 45 | 63 | 63 | 81 |
| Warehouse production | 192 | 192 | 160 | 168 |

North accepted every offer it received. All elections retained the no-tax policy and no warehouse failed. Higher business-loan recovery did not guarantee more bank cash at the end. In Labels, the bank finished with 20 under Early and 13 under Late. These selected settings use one local model. The floor changed only C. The sums describe the recorded histories and cannot establish an optimal reserve, forecast actual bank failures or validate behavior against people.

## Next comparison

Some homes with seven credits left declined an eight-credit loan for food priced at eight. Compare the existing advance with a loan for just the missing amount. Vary the fee separately. Keep the bank's funding and the supplier contract fixed. Track accepted loans, later repayments and defaults, and which other families can still borrow. Test alternative wording before treating a refusal as a stable preference.

## How to verify it

The [protocol](2026-12-31-banking.md), [implementation](../../mod/CivicObserver/BankingStudy.cs), [loan prompts](../../mod/CivicObserver/CreditStudy.cs) and [ledger](../../mod/CivicObserver/FoodLedger.cs) were frozen together in [`47931f4`](https://github.com/ericksoa/political-economy/commit/47931f40ca6e691658da0bb693e19b844e931a48). Use Python 3 from the repository root. Replaying the public fictional records requires neither the model nor the game.

```sh
python3 -B research/verify_banking.py --test
python3 -B research/banking_results.py --detail
python3 -B research/banking_access.py --test --detail
```

- [Independent replay](../../research/verify_banking.py) reconstructs [decisions](../../research/banking-choices.csv), [contracts](../../research/banking-contracts.csv), [opening orders](../../research/banking-openings.csv), [wage negotiations](../../research/banking-talks.csv), [jobs](../../research/banking-workers.csv), [retail payroll](../../research/banking-firms.csv), [warehouse output](../../research/banking-flows.csv), [inventory lots](../../research/banking-lots.csv) and [ballots](../../research/banking-votes.csv). Daily checks conserve 376 cash credits and reconcile rations against production and consumption.
- [Policy comparisons](../../research/banking_results.py) separate principal and fee, fixed-history collections and actual decisions. In the [settlement records](../../research/banking-bridges.csv), `day8_cash` is the till before both actions. Add `unlocked` and subtract `repaid` to get `closing`. In the prior study savings were released at the next opening. Early reproduced that study's Offer records after adjusting the reporting boundary, timing and identifiers. All 24 term-2 openings matched Offer through first checkout, with signed contracts. The fresh duplicate A matched the eleven market files excluding run and timing.
- [Household access](../../research/banking_access.py) checks each turn against [remaining food and bank cash](../../research/banking-days.csv). It distinguishes a refusal, a shortage of bank cash, existing debt or default and no remaining food. The same person can face a shortage on several days. Counts of these turns do not measure lost purchases.

## Execution record

- Windows 11, RTX 5090, local cloud-disabled Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4. Model digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 178 checked C# and command files matched. Windows passed 5,054 scripted checks and the neighborhood rehearsal. Installed DLL SHA-256 `C30CC68ED036781C3E0C3ECD58059A1BDB73EC1F31E33FF2AA7919001A9FCC3F`. Standalone runner SHA-256 `DC42A06C50F5C2A07B2BDD5F11B6DD3C46B5BC13FEF36EB1B1ADA12AF0E424BA`.
- Six series took 196.805 seconds after model load. They used 6,981 fresh calls, 1,806 shared replies, 2,468,446 input tokens and zero generated tokens. Median and p95 service times were 27 and 32 ms. No failed or expired calls interrupted the series.
- The replay checked 864 market days including 96 practice days, 3,072 evaluated household days, 192 retailer openings and 96 bridge records. It rejected 330 altered datasets. The earlier credit, liquidity and market checks also passed.
- The fresh [paused lab run](../../mod/CivicObserver/README.md#banking-rules-and-creditor-rights) used C because that was the prespecified reserve test. All 16 views matched the standalone records. The panel reported 1,164 fresh calls, 300 shared replies, 410,174 input tokens, zero generated tokens and no invalid answers or missing usage. Median and p95 service times for the last 512 calls were 51 and 53 ms, excluding queue time. Browsing added no calls.
- The native city remained paused at frame 28,506,958. The pinned household's cash stayed at 2,684. All banking activity took place in the separate fictional market. We exited without saving, restored five-minute autosaves and two slots, verified the six original save files and confirmed shutdown of the game and model service. Captures remain private.
