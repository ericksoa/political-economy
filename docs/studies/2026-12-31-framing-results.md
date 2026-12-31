# Would the same family take the same loan?

**31 December 2026 UTC · Loan framing pilot v1.** On 25 fresh offers, the local model borrowed **4 times with the Classic description and 25 times with Current**. The advance, fee, stock, buyer and available actions were the same in each pair. All 21 changes went from waiting to borrowing. In four cases the selected store stayed the same.

Only Classic passed the [prespecified pilot screen](2026-12-31-framing.md#cost-versus-presentation). It responded to higher fees in five cases and to rotating the menu in three. Current accepted all 25 offers at every tested fee. This is evidence about how a model responds to descriptions of choices. It cannot establish how human borrowers would respond. We have kept the existing defaults.

[Matched choices](../../research/framing-probes.csv) · [Market receipts](../../research/framing-days.csv) · [How to verify it](#how-to-verify-it) · [In-game guide](../../mod/CivicObserver/README.md#loan-framing)

## The first offer to Home 1

In setting A on the second day of term 2, Home 1 had five credits, no job, no debt and one missed meal. North had one ration at eight. South had none left. The bank could lend eight against a claim of nine next term. This was the first funded offer after the wording changed, and all six markets had reached the same point.

| What happened to Home 1 | Classic | Current |
| --- | --- | --- |
| Day 2 response | Wait | Borrow and buy at North |
| Wallet after checkout | 5 | 5 |
| Amount due next term | 0 | 9 |
| Term 3 repayment | 0 | 5 |
| Term 3 write-off | 0 | 4 |
| Term 4 job | North, paid 24 | No paid work |
| Meals across terms 2–4 | 4 | 2 |
| Final debt due | 0 | 9 |

With Current, the bank wrote off three in principal and one in fees. The write-off blocked new credit for term 3. Home 1 borrowed again in term 4 and bought a second meal. Under Classic it kept its five credits through term 3, then spent 26 after getting a job and ended with three. Later offers of work and prices diverged. We cannot attribute the job difference to this one purchase.

Follow `h0` in the [daily ledger](../../research/framing-days.csv) and home zero in [employment and collection records](../../research/framing-workers.csv). In separate isolated tests of this same first offer, the structured description produced a wait. Rotating its menu was enough to produce a purchase.

## What moved the answers?

The [previous diagnostic](2026-12-31-debt-wording.md) reused examples after seeing their answers. This time the four opening wallets held 5, 11, 17 and 23 credits. We took the first eligible Current offer per household and term after the switch. Of 29 offers, two repeated prior states and two repeated another candidate. The remaining 25 were distinct on the specified visible financial and shopping facts. They came from A, B, C, Queue and Labels in counts of 3, 7, 6, 5 and 4. This sample is conditional on being offered a loan under Current.

The primary Current minus Classic difference was **+84 percentage points**. Dropping each represented setting in turn left a range of +77.8 to +90.0 points. That is a sensitivity check on this particular sample. The same homes and market histories recur.

### Four groups of changes

The [original test](2026-12-31-framing.md#which-parts-of-the-description-matter) tried every combination of four edits. Each row below flips one group in the same 25 cases against eight different backgrounds. A gain is a change from waiting to buying on credit. A loss is the reverse. These are 200 comparisons on 25 cases per row.

| Switch toward Current | Gains | Losses | Average change | Change starting at Classic | Change ending at Current |
| --- | ---: | ---: | ---: | ---: | ---: |
| Show cash left after purchase | 21 | 2 | +9.5 pp | 0 pp | +12 pp |
| Attach borrowing terms to store actions | 162 | 1 | +80.5 pp | +36 pp | +100 pp |
| Explain waiting and future eligibility | 22 | 5 | +8.5 pp | −4 pp | +12 pp |
| Change remaining context and repayment language | 7 | 22 | −7.5 pp | −16 pp | 0 pp |

All changes are percentage points. The store-action group also changed purchase and stock wording. It increased take-up by nine decisions on the Classic background and by all 25 on the otherwise Current background. The groups interact, so the four averages cannot be added to estimate the total gap.

A supplemental calculation in [the screen report](../../research/framing_screen.py) attributes the 21 extra draws by averaging each edit's contribution over all 24 possible orders of adding the four groups. The store-action group accounted for 19.08 additional draws on average, with a range of 9 to 25. Showing cash left contributed 2.08, the wait and eligibility change 1.75, and the remaining context −1.92. These are fractional contributions from the calculation, rounded for display.

### Smaller edits

At fee one, stating the fee separately in Classic **reduced** draws from four to one. Omitting the separate amount in Current left 25 draws. Restoring only the old wait action also left 25. Removing “Budget for later days” from Classic increased draws from four to five. The presence of the fee number alone cannot explain the main result.

### Exploratory follow-up on the store actions

We chose the strongest contrast **after** reading the first results. The [addendum](https://github.com/ericksoa/political-economy/blob/cd73f8fb8209f861fcb9fffc17b5bd34a6883074/docs/studies/2026-12-31-framing-terms.md) was recorded before running the new forms. It reused the same 25 cases and changed three parts of the action description independently. The context, cash-left calculation, waiting language, menu and economic terms stayed fixed within each pair.

The most consequential edit changed **where and how the advance was described**. On one background the common sentence “Choosing a store borrows 8 and buys the meal.” appeared before the actions. All 25 cases produced a wait. We removed that sentence and began each store action with “borrows 8 and” before stating the purchase. All 25 chose to borrow. The total due was still presented above the actions.

| Edit at fee one | Wait to loan | Loan to wait | Store switch | Net change over 100 comparisons |
| --- | ---: | ---: | ---: | ---: |
| State the advance on each store action | 71 | 0 | 0 | +71 pp |
| Move total due to each action and name the fee | 2 | 1 | 2 | +1 pp |
| Shorten the purchase and stock description | 29 | 0 | 1 | +29 pp |

Each edit was tested against four backgrounds. The effect of the advance wording was +25, +25, +11 and +10 draws out of 25. Where the advance was already on each action, shortening the purchase text did not change borrowing. This comparison changes placement and phrasing together. It does not identify the model's internal reason or isolate a single token.

The [follow-up records](../../research/framing-terms.csv) reproduced all 250 overlapping choices from the original diagnostic across fees and menu conditions. One new combination, form 4, passed the same behavioral screen on these reused cases. It retained the advance and total due in the shared description but shortened the purchase and stock text. Only two histories stopped borrowing as fees rose, compared with one rotation flip. It is a lead for replication.

## Did decisions respond to actual cost?

In the isolated comparisons the buyer gets eight now and owes eight, nine or twelve at the next opening. Only the standard one-credit fee applied in the markets. A higher nominal fee need not be collected in full. The [screen](2026-12-31-framing.md#cost-versus-presentation) tests choice behavior under these terms. It is not a measure of financial competence.

| Message | Fee 0 draws | Fee 1 draws | Fee 4 draws | Monotone drops | Higher-fee reversals | Menu flips | Passed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Classic | 8 | 4 | 3 | 5 | 0 | 3 | Yes |
| Current | 25 | 25 | 25 | 0 | 0 | 0 | No |
| No cash left shown | 24 | 22 | 21 | 3 | 0 | 4 | No |
| Bundled terms | 0 | 0 | 0 | 0 | 0 | 0 | No |
| Brief wait language | 25 | 22 | 22 | 3 | 0 | 3 | No |
| Fields | 18 | 12 | 9 | 9 | 0 | 11 | No |

Each count is out of 25. A monotone drop means a buyer moved from borrowing to waiting as fees rose without switching back. A higher-fee reversal means a wait at a lower fee became borrowing at a higher one. Menu flips count changes in whether to borrow, excluding switches between stores. The 525 exact repeats across the original 21 descriptions reproduced every action. The Current replay matched all 25 source actions.

Fields produced more changes in the expected direction than Classic, but moving the options changed borrowing even more often. Current's mean score assigned to borrowing declined from 0.937 to 0.880 from the lowest to the highest fee, yet no chosen action changed. Those scores are not calibrated probabilities of human choices. Only Classic passed among the 21 original descriptions. Even that result depends on a difference of two histories between the fee and order tests.

## What happened when loans actually settled?

The six markets held loan terms fixed at eight now and nine due. All six matched through their first eligible offer after the switch within each setting. The same starting decision changed from waiting under Classic to borrowing under Current in all five settings. After that first decision, cash, stock, work and later loan opportunities could diverge.

| Meals across terms 2–4 | Classic | Current | Omit cash left | Bundled terms | Brief wait | Fields |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 24 | 18 | 18 | 18 | 18 | 16 |
| B | 24 | 26 | 28 | 22 | 26 | 27 |
| C | 30 | 32 | 32 | 27 | 32 | 31 |
| Queue | 16 | 22 | 17 | 13 | 18 | 14 |
| Labels | 17 | 26 | 26 | 15 | 26 | 22 |
| Repeat A | 24 | 18 | 18 | 18 | 18 | 16 |

In A, households using Current bought two more meals in term 2, one fewer in term 3 and seven fewer in term 4. Families bought six fewer overall. They bought more meals with Current in the other four settings. B and C rotate the original menu. Queue moves household priority and Labels exchanges store action names. The direction of the difference in purchases depended on the setting.

| Five distinct settings | Classic | Current | Omit cash left | Bundled terms | Brief wait | Fields |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Funded offers | 148 | 29 | 29 | 215 | 31 | 138 |
| Loans drawn | 14 | 29 | 27 | 0 | 27 | 20 |
| Consecutive borrowers | 0 | 7 | 6 | 0 | 6 | 5 |
| Loans reaching collection | 10 | 20 | 20 | 0 | 20 | 13 |
| Defaults | 5 | 8 | 9 | 0 | 9 | 6 |
| Principal advanced | 112 | 232 | 216 | 0 | 216 | 160 |
| Cash collected | 56 | 124 | 118 | 0 | 118 | 80 |
| Principal written off | 29 | 48 | 53 | 0 | 53 | 31 |
| Fees written off | 5 | 8 | 9 | 0 | 9 | 6 |
| Outstanding claims | 36 | 81 | 63 | 0 | 63 | 63 |
| Paid household terms | 33 | 35 | 35 | 31 | 34 | 32 |
| Wages | 672 | 712 | 696 | 632 | 680 | 648 |
| Spending | 780 | 888 | 860 | 676 | 846 | 780 |
| Meals | 111 | 124 | 121 | 95 | 120 | 110 |

The household loan rows begin on term 2 day 2. Waiting allows another offer. Borrowing immediately buys a meal and ends further borrowing that term. That is why 29 loans on 29 Current offers and 14 loans on 148 Classic offers are **not matched acceptance rates**. Consecutive borrowing counts each home once per setting if it drew in successive terms. Defaults include a shortfall on principal or the fee. Loans issued in term 4 remain open.

Work, wages, spending and meals cover the full 24 days, including the common checkout before the switch. No warehouse failed and all elections retained the no-tax policy. Repeat A matched the original A records except for run identifiers and timing. These are linked trajectories in a small fictional market, with no human calibration.

## Next comparison

Test Classic and the exploratory short purchase form on new histories with matched costs and randomized menu order. Split the common borrowing sentence and the action prefix into independent changes, always retaining an accurate statement of the contract. Separate repetition of the amount from the use of the word “borrows.” Include a clear case where two stores offer the same ration at different prices and measure whether the cheaper option survives a menu swap. Keep the same questions for a held-out replication before considering a default change.

## How to verify it

The [design and code](https://github.com/ericksoa/political-economy/commit/0fdfc992646904a89c8c028a0752446b3551e063) were frozen before inference. These commands replay only the published fictional records. Run them from the repository root with Python 3.

```sh
python3 -B research/verify_framing.py --test
python3 -B research/framing_results.py --detail
python3 -B research/framing_probes.py --test --detail
python3 -B research/framing_screen.py --test
python3 -B research/framing_terms.py --test
```

- The [independent replay](../../research/verify_framing.py) reconstructs the [choices](../../research/framing-choices.csv), [votes](../../research/framing-votes.csv), [employment negotiations](../../research/framing-talks.csv), [wages and loan collections](../../research/framing-workers.csv), [store accounts](../../research/framing-firms.csv), [supplier agreements](../../research/framing-contracts.csv), [opening orders](../../research/framing-openings.csv), [production](../../research/framing-flows.csv), [inventory lots](../../research/framing-lots.csv) and [business loans](../../research/framing-bridges.csv). It checks each day's 376 credits and the 32 original rations plus output less consumption.
- The [market comparison](../../research/framing_results.py) joins each loan to the following opening and separates the first offer from later market feedback. In the [daily receipts](../../research/framing-days.csv) columns `h0` through `h3` identify Homes 1–4. Each value lists first choice, retry, seller, private spending, meal, wallet, subsidy, loan answer, principal advanced and debt due. A dash for the loan means there was no offer. A wait is an explicit refusal.
- The [matched comparison](../../research/framing_probes.py) reconstructs the first offer per Current home and term, checks the [previous sample](../../research/debt-probes.csv), verifies the order and score of each [diagnostic reply](../../research/framing-probes.csv), then translates store labels back to their physical meaning. The [screen](../../research/framing_screen.py) applies the original decision criteria. Its additional attribution calculation is descriptive. No isolated reply can settle a purchase.
- The [question builder](../../mod/CivicObserver/FramingStudy.cs) checks exact text and menu parity with both previous methods on funded live offers. [Run Framing in Civic Observer](../../mod/CivicObserver/README.md#loan-framing) to repeat A. The [standalone runner](../../mod/CivicObserver/Tests/Framing.cs) produces all six series, followed by the isolated fee comparisons. The [extra diagnostic](../../mod/CivicObserver/Tests/FramingTerms.cs) and [its checker](../../research/framing_terms.py) are separate from the original run.

## Execution record

- Windows 11, RTX 5090, local cloud-disabled Ollama 0.40.26, Nemotron 3.5 Decision 8B NVFP4. Model digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. All 190 checked C# and command files matched. Windows passed 5,498 scripted checks and the neighborhood rehearsal. Installed DLL SHA-256 `9D0005FA414CCA79E10DA8BCE5BB01DC0481FDEB7927821225F59C7188AA1495`. Standalone runner SHA-256 `B490FC49E877FBEBED4695921C0C222931DBC3DD11D0C6CC2331E6D09B337246`.
- Six series plus 2,625 isolated calls took 335.507 seconds after model load. Trading used 9,427 fresh calls, 2,990 shared replies and 3,396,095 input tokens. Median and p95 service times were 31 and 32 ms. Isolated calls used 820,785 input tokens with median and p95 of 24 and 27 ms. No generated tokens, invalid replies or expirations were recorded.
- The replay checked 1,248 market days including 96 practice days, 4,608 evaluated household days and 3,312 turns after the switch. It rejected 338 altered market datasets and 43 damaged diagnostic sets. All earlier market regression checks passed.
- The [supplemental study](2026-12-31-framing-terms.md) used 1,000 separate calls after the in-game market finished, with 318,160 input tokens, zero generated tokens and 34.248 seconds elapsed. Median and p95 were 28 and 49 ms. The checker rejected 31 altered datasets. Diagnostic executable SHA-256 `B31C4FBC710CE43094476B2DB127DD8AEEF94652B813504A32026F039926F7B1`.
- The paused lab reproduced setting A. All 24 term and path views matched the checked records. Browsing left the count unchanged at 1,568 completed calls and 500 shared replies. Model usage was 566,882 input tokens with zero generated tokens, missing usage counts or invalid replies. Median and p95 were 51 and 53 ms over the last 512 calls, excluding queue time.
- The fictional market made no native transfers. The game stayed paused at frame 28,506,950. The pinned household held 2,684 in native cash before and after. We exited without saving, restored five-minute autosave with two slots, verified all six original save files and confirmed game and model service shutdown. Game captures and saves remain private.
