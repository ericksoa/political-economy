# Did smaller loans help families eat without borrowing again?

**31 December 2026 UTC · Household debt pilot v1.** In the main market, the four families bought **17 meals either way**. Lending just the shortfall gave Home 3 one more meal and Home 4 one fewer. Under the smaller loans one household borrowed in consecutive terms. With fixed eight-credit advances none did. Neither prediction held in the main comparison.

The result changes with the setting. Across the five distinct settings, lending just the shortfall produced 110 meals versus 98. The number of homes borrowing in consecutive terms rose from eight to 13 out of 20 setting-household pairs. Some repeat borrowers repaid everything that came due. Others lost work and defaulted. Three observed terms cannot establish a persistent poverty trap.

[Study design](2026-12-31-debt.md) · [Household receipts](../../research/debt-days.csv) · [Jobs and repayments](../../research/debt-workers.csv) · [Matched offers](../../research/debt-probes.csv) · [Reproduce the comparison](#how-to-verify-it) · [In-game guide](../../mod/CivicObserver/README.md#household-debt)

## How a tie moved a meal between families

In setting A under **Eight**, the bank lent eight credits whenever a household chose a financed purchase. **Gap** lent the price less any discount and cash on hand. Both added one credit to be repaid next term. On day three of term 2, South charged six. Home 1 had two and Home 4 had four. The bank began those two transactions with 24.

| After both purchases | Eight | Gap |
| --- | ---: | ---: |
| Home 1 borrowed | 8 | 4 |
| Home 4 borrowed | 8 | 2 |
| Home 4 cash left | 6 | 0 |
| Bank cash left | 8 | 18 |

Under Eight, Home 4 could still pay four for North's last unit on day six. Under Gap, that family had no cash and could not borrow twice in the same term. Home 2 borrowed three and bought at North. Home 3 borrowed six for a meal at South. The same number of meals went to different people.

| A, terms 2–4 | Home 1 | Home 2 | Home 3 | Home 4 | Total |
| --- | ---: | ---: | ---: | ---: | ---: |
| Eight | 2 | 3 | 7 | 5 | 17 |
| Gap | 2 | 3 | 8 | 4 | 17 |

Home 3’s next warehouse wage was 16. Seven went to the bank. It bought a meal for eight and later borrowed seven to buy another. In the final term it had no job or cash. The bank wrote off seven in principal and one in fees. Under Eight this household never borrowed during the comparison.

## When the bank could lend one but not eight

In C, North's business loan left just two credits in the shared bank. Home 2 earned 16 at the warehouse, repaid nine from a prior loan and had seven left. On day two of term 2 South had a ration for eight.

- **Gap** lent one. Home 2 bought immediately, owed two and repaid both from its next wage. It kept warehouse work in the next two terms. It borrowed six, repaid seven, then borrowed seven. Its last claim of eight was still outstanding when observation ended.
- **Eight** could not fund the advance. Home 2 bought a cheaper ration on day six. It had no paid work in the next two terms. It borrowed eight in term 3, paid back one in term 4 and had eight written off, including the fee.

Home 2 ate once in term 2 under both contracts. Across all three terms it bought six meals under Gap and two under Eight. Later employment and trading also differed. The records do not isolate how much of that gain came from the initial one-credit loan.

## Did smaller advances reduce repeat borrowing?

**No in this pilot.** Count a home once if it borrowed in terms 2 and 3 or terms 3 and 4 after the new rules began. The difference between Gap and Eight was positive in four settings and zero in Queue. The change in meals was positive in only two. The main result was zero, so the [primary prediction](2026-12-31-debt.md#primary-comparison) failed.

| Setting | Meals, Eight | Meals, Gap | Difference | Borrowers, Eight → Gap | Consecutive borrowers, Eight → Gap |
| --- | ---: | ---: | ---: | ---: | ---: |
| A | 17 | 17 | 0 | 3 → 4 | 0 → 1 |
| B | 25 | 24 | −1 | 4 → 4 | 3 → 4 |
| C | 22 | 30 | +8 | 4 → 4 | 2 → 4 |
| Queue | 17 | 22 | +5 | 4 → 4 | 3 → 3 |
| Labels | 17 | 17 | 0 | 3 → 4 | 0 → 1 |
| Repeat A | 17 | 17 | 0 | 3 → 4 | 0 → 1 |

The same four homes participate throughout. B and C rotate answer order. Queue changes checkout priority. Labels swaps the shopping action names. The five settings are sensitivity checks on a small simulated economy. They do not represent 20 independent families sampled from a city. Repeat A checks reproducibility and is excluded from sums.

The timing matters. Everyone kept the same first checkout in term 2, totaling 12 meals over the five settings. On days 2–8, Eight served 31 and Gap 34. In terms 3 and 4, Eight served 55 and Gap 64. Once prices, wages and stock changed, households faced different offers.

## Where the money went

The business loan and timing were held fixed at [Banking Late](2026-12-31-banking.md). New rules began after the shop's financing decision. All 45 path-by-setting openings plus Repeat A matched the earlier record through day one. After that, every store choice, wage negotiation, ballot and eligible household offer was scored afresh. The loan description changed from the earlier study even under Eight.

The following counts cover only new household loans issued from term 2 day 2 onward. Original debts, including any loan on day one, kept their existing terms. The lender recovers principal before fees. Loans from term 4 do not reach their next opening during observation.

| Five settings | Eight | Gap |
| --- | ---: | ---: |
| New loans | 30 | 39 |
| Principal advanced | 240 | 202 |
| Fees charged | 30 | 39 |
| Loans reaching collection | 19 | 26 |
| Principal reaching collection | 152 | 121 |
| Cash recovered including fees | 108 | 87 |
| Loans with a write-off | 9 | 10 |
| Principal written off | 54 | 50 |
| Fees written off | 9 | 10 |
| Outstanding principal | 88 | 81 |
| Outstanding claims including fees | 99 | 94 |

Eight's 270 credits in claims reconcile to 108 recovered, 63 written off and 99 open. Gap's 241 reconcile to 87 recovered, 60 written off and 94 open. Measured per matured loan, write-offs were less frequent under Gap (10/26 versus 9/19). Measured per credit of matured principal, the lost share was higher (50/121 or 41.3% versus 54/152 or 35.5%). The study does not show a uniform reduction in lender risk.

## Fees, repayment protection and no new borrowing

Each row changes only the listed lending rules. The shortfall uses the selected shop's price after any discount and the buyer's own cash. In the protected paths, the bank collects from cash above eight after wages and before tax. A shortfall is written off and bars borrowing that term. Default is therefore a consequence of the collection rule as well as the household's resources. Off stops new lending at the switch while honoring previous loans.

| Path | Advance | Fee | Protected | Meals | Paid terms | Wages | Spending | Draws | Consecutive borrowers |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 8 | Eight | 1 | 0 | 98 | 30 | 608 | 726 | 30 | 8 |
| Gap | Shortfall | 1 | 0 | 110 | 34 | 696 | 808 | 39 | 13 |
| 8F | Eight | 0 | 0 | 98 | 30 | 608 | 724 | 28 | 7 |
| GF | Shortfall | 0 | 0 | 112 | 34 | 696 | 820 | 39 | 12 |
| 8P | Eight | 1 | 8 | 97 | 30 | 608 | 720 | 28 | 6 |
| GP | Shortfall | 1 | 8 | 110 | 34 | 696 | 808 | 38 | 12 |
| 8B | Eight | 0 | 8 | 98 | 30 | 608 | 724 | 28 | 7 |
| GB | Shortfall | 0 | 8 | 112 | 34 | 696 | 820 | 39 | 12 |
| Off | None | — | — | 81 | 31 | 640 | 606 | 0 | 0 |

Meals, wages and spending cover the 24 days in terms 2–4. A paid term means one home held a paid job for one term. Of 60 possible paid household terms over the five settings, 30 under Eight and 26 under Gap went without work. Draws and repeat counts use the 23 days after the switch. Removing the fee increased the total meals under Gap by two. Protecting eight at collection under Gap changed no setting's meal total. The small differences do not establish which contract works best for a larger population.

## What prevented a purchase?

Every home-day appears once below, after accounting for the rotating order of shoppers. Empty shelves and stock sold out before lending are grouped together. A household barred by debt is counted only when food remained. A turn with insufficient bank funds means the family otherwise qualified but the bank could not finance any remaining shop. Off counts all otherwise eligible turns as lending disabled before checking bank cash. Its zero bank-shortage count follows from that classification. Different paths have different histories, so these are descriptive counts.

| 460 household turns per path | Eight | Gap | Off |
| --- | ---: | ---: | ---: |
| Purchased without a new loan | 56 | 59 | 69 |
| Bought on a new loan | 30 | 39 | 0 |
| No food remaining | 197 | 147 | 46 |
| Earlier debt or default with food available | 143 | 205 | 28 |
| Insufficient bank cash with food available | 34 | 10 | 0 |
| New lending switched off | 0 | 0 | 317 |

The smaller advance left fewer turns constrained by bank cash, but more with existing debt or a prior write-off. These turns can overlap within a home across days. They cannot be translated directly into a number of lost meals.

## A warning about the loan description

**The model accepted all 269 funded offers** after the switch across the eight lending paths and five distinct settings. This is the strongest limitation on interpreting the results. Availability and arithmetic can change who buys even when all the model's borrowing decisions go the same way. We tested how much the observed acceptance depended on the new message.

### Prespecified matched offers

After trading ended, we isolated the first funded Eight opportunity for each home in each term and setting, excluding Repeat A. The 30 observed histories support 420 separate decisions, with no cash settlement. The bank had at least eight available in every case. The one-credit opportunity in C was therefore outside this sample.

- The first Eight replay matched the original choice in 30 of 30 histories. Exact repeats for both Eight and Gap matched throughout.
- Switching the amount changed no actions in any of the four matched fee and protection combinations. There was a smaller principal available at one or more stores in 20 of 30 histories. Removing the fee changed one store choice per matched comparison. Protection changed none.
- The planned paraphrase changed one store choice for each of Eight and Gap. Rotating the menu changed five choices for Eight and six for Gap. All but one were store switches. One Gap answer changed from borrowing to waiting.

### Exploratory comparison with the older Banking message

We added this test **after** seeing the universal acceptance result. We recorded the [addendum and original data](https://github.com/ericksoa/political-economy/blob/5294b816658de403494f6f08b8a674670b681e59/docs/studies/2026-12-31-debt-wording.md) before scoring the extra questions. [The diagnostic](../../mod/CivicObserver/Tests/DebtWording.cs) reconstructed the original Banking shop question and checked the same loan terms, stock, menu labels and order on all 30 Eight histories. Each history was scored with the current description, the prior description and the current description again.

| Same 30 offers | Accepted | Waited |
| --- | ---: | ---: |
| Current Eight | 30 | 0 |
| Prior Banking | 11 | 19 |
| Current Eight repeated | 30 | 0 |

The 30 source offers produced 28 distinct Banking prompts. The prior description changed 19 answers from borrowing to waiting and two to a different store. These are changes to the complete explanation of the loan and household situation. The test does not identify a decisive word or estimate what the market would have done under the earlier prompt. The order of the three messages was fixed. See the [additional scores](../../research/debt-wording.csv) and [checker](../../research/debt_wording.py).

## Next comparison

Hold the economic facts and available actions constant. Compare descriptions that separately change the display of cash left after borrowing, the fee and repayment, and the consequences of waiting. Use new histories and vary which message appears first. Re-run the market under each complete description with the same rules. Require evidence that the model reacts to economically different offers before interpreting repeated borrowing as a stable preference.

## How to verify it

The [frozen protocol](https://github.com/ericksoa/political-economy/blob/02c0f68bc6cad6fca92feb9f6701f2ce810d617e/docs/studies/2026-12-31-debt.md), [market code](../../mod/CivicObserver/DebtStudy.cs), [matched offers](../../mod/CivicObserver/Tests/Debt.cs), [ledger](../../mod/CivicObserver/FoodLedger.cs) and independent checks were committed together before scoring. Run the following from the repository root. Python 3 and the saved fictional records are sufficient.

```sh
python3 -B research/verify_debt.py --test
python3 -B research/debt_results.py --detail
python3 -B research/debt_probes.py --test --detail
python3 -B research/debt_wording.py --test
```

- The [independent replay](../../research/verify_debt.py) reconstructs [market decisions](../../research/debt-choices.csv), [contracts](../../research/debt-contracts.csv), [refill receipts](../../research/debt-openings.csv), [warehouse production](../../research/debt-flows.csv), [inventory](../../research/debt-lots.csv), [business loans](../../research/debt-bridges.csv), [wage negotiations](../../research/debt-talks.csv), [store staffing](../../research/debt-firms.csv), [household employment](../../research/debt-workers.csv) and [votes](../../research/debt-votes.csv). It checks all 376 credits and every ration at each close.
- The [comparison](../../research/debt_results.py) matches each draw to its own next opening by run, home, path and term. Principal is recovered before fees. Read [daily receipts](../../research/debt-days.csv) from `h0` for Home 1 through `h3` for Home 4. The ten fields are first choice, retry, seller, spending, meal, closing wallet, subsidy, loan decision, principal advanced and debt outstanding. A dash in the loan field means no offer. A wait records an actual refusal.
- The [matched-offer checker](../../research/debt_probes.py) reconstructs eligible histories and the live menu from the settlements. It decodes the physical shop behind each label in the [separate probe records](../../research/debt-probes.csv). The model never sees later outcomes. None of these calls settles a meal or loan.

## Execution record

- Windows 11, RTX 5090, local cloud-disabled Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4. Model digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 183 checked C# and command files matched. The first scripted rehearsal failed its coverage check. Changing the fixture to preserve inventory and defer borrowing until the new rules applied exercised both draws and collections before the freeze. Windows passed 5,387 scripted checks and the neighborhood rehearsal. Installed DLL SHA-256 `9D158267BE294B2F12BE975ACE9396BD9AB124328FC720D6ADDA2C0FB503C394`. Standalone runner SHA-256 `B3025BD64B1494D13A767EE585BD50BBC5975D9964A13AFD97604F1931FC2D7F`.
- Six series plus the original 420 matched decisions took 366.446 seconds after model load. Market decisions used 12,265 fresh calls, 4,816 shared replies and 4,489,807 input tokens, with median and p95 service times of 31 and 32 ms. The original probes used 133,684 input tokens with median and p95 of 24 and 25 ms. Both recorded zero generated tokens.
- The separate wording diagnostic used 90 calls, 28,608 input tokens and zero generated tokens over 3.253 seconds, median 30 ms and p95 49 ms. Its executable SHA-256 was `7BC9540582B5977D1A5E84B1C61D7BA17A96A39BFB14B9C3B6F25F51963CE998`. It ran after the main in-game decisions had finished, with no access to game accounts.
- The replay checked 1,824 market days including 96 practice days, 6,912 evaluated household days, 4,968 turns after the policy switch and 216 business loan records. It rejected 377 altered market datasets, 42 damaged original probe sets and 14 damaged wording comparisons. Repeat A matched across all eleven market files excluding timing and run identifiers.
- A fresh [paused lab execution](../../mod/CivicObserver/README.md#household-debt) matched A across 36 term and path views. It used 2,006 fresh calls, 808 shared replies and 737,797 input tokens with zero generated tokens, missing usage counts or invalid answers. Median and p95 service times were 51 and 53 ms for the last 512 calls, excluding queue time. Browsing did not increase the count.
- All study transactions ran in the mod’s fictional accounts. The game remained paused at frame 28,506,954. The pinned household’s native cash was 2,684 before and after. We exited without saving, restored five-minute autosave with two slots, verified all six original save files and confirmed the game and service stopped. Captures and saves remain private.
