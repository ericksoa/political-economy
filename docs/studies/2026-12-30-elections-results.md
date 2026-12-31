# Voters ended universal aid. Seeing receipts changed a vote but left the result intact.

**Binding elections pilot · 30–31 December 2026 UTC.** In the first election, universal food aid won two of four votes. The new government collected 32 credits in taxes and paid out 24. At the next election the no-tax platform won. Collection and aid both stopped before the first prices of term 2. That government was reelected twice.

The [primary test](https://github.com/ericksoa/political-economy/blob/e331ce3a947be98919ab761f790ae3f2f362a655/docs/studies/2026-12-30-elections.md) asked whether showing each household its own economic results would change the second winner. **It did not.** One vote differed in every setting. The winner stayed the same. The election mechanism passed its engineering test. Every elected market matched the daily accounts of the same policy running as a fixed rule.

These are local AI decisions inside a fictional, four-household economy. The vote determines which government runs the next eight simulated days. Cities II provides the interface and stays paused.

## The first transfer of power

Each household votes for a platform. No tax ends the levy and the subsidy. Targeted pays four credits per meal to the lowest-budget household. Universal pays one per purchase to any home. Both aid programs tax the four homes 0, 4, 12 and 16 credits respectively.

The opening election is common to both paths. From the second election, one path gives each voter the incumbent policy name and its own last-term receipt. The other shows the name alone, alongside the same starting wallet and policy options. The four homes have the same history at the second election.

| Home | Opening vote | Term 1 meals | Tax / aid | Private food spending | Cash left | Term 2 with name alone | Term 2 with receipt |
| --- | --- | ---: | ---: | ---: | ---: | --- | --- |
| 1 | Targeted | 5 | 0 / 5 | 29 | 3 | Targeted | Targeted |
| 2 | Universal | 6 | 4 / 6 | 32 | 4 | Universal | No tax |
| 3 | Universal | 6 | 12 / 6 | 32 | 4 | No tax | No tax |
| 4 | No tax | 7 | 16 / 7 | 39 | 1 | No tax | No tax |

**Home 2 was the only difference.** It paid four in tax and received six in subsidies. With its receipt, it voted to eliminate the program. Without the receipt it backed universal aid. The no-tax vote rose from a 2–1–1 plurality to a 3–1 majority. Home 3 switched away from universal aid in both paths. The model supplies a choice, not a verified motive. Neither the vote nor the fiscal balance establishes why Home 2 switched.

## What the winner actually changed

The observer collects all four ballots before any tax, price or purchase. A 2–2 tie follows the existing ballot of the household chairing that term. No AI election required this rule. The scripted tests covered ties under each chair.

| Term in A | Receipts vote, no tax / targeted / universal | Government | Tax | Aid | Unspent | Meals | Private spending | Retail receipts |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 1 / 1 / 2 | Universal | 32 | 24 | 8 | 24 | 132 | 156 |
| 2 | 3 / 1 / 0 | No tax | 0 | 0 | 0 | 24 | 150 | 150 |
| 3 | 3 / 1 / 0 | No tax | 0 | 0 | 0 | 25 | 164 | 164 |
| 4 | 3 / 1 / 0 | No tax | 0 | 0 | 0 | 25 | 164 | 164 |

During term 2, deliveries fell from four possible rations per day to one on days 4 and 5. This cut was imposed after voting and was not disclosed in advance. The term-to-term change mixes policy and supply. Compare the same term with its fixed-policy alternatives to hold the supply schedule constant. For example, universal aid throughout term 2 would also have served 24 meals in A, with households paying 128 and the treasury paying 24.

Every term starts with 200 credits and 32 rations across households, shops and the warehouse. The same two practice cycles inform the managers. Economic endowments reset. Unspent taxes remain in the closing accounts of that term. No balance enters the next one. The incumbent and permitted experience are what carry forward. There is no fifth election or promise of a term the experiment never ran.

## Similar totals, different households

| Four terms in A | Home 1 | Home 2 | Home 3 | Home 4 | Total meals | Taxes | Aid | Private spending |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Elections with receipts | 18 | 24 | 26 | 30 | 98 | 32 | 24 | 610 |
| Elections with name alone | 18 | 24 | 26 | 30 | 98 | 32 | 24 | 610 |
| Always no tax | 17 | 24 | 27 | 31 | 99 | 0 | 0 | 642 |
| Always targeted | 31 | 21 | 21 | 24 | 97 | 128 | 124 | 504 |
| Always universal | 20 | 24 | 24 | 28 | 96 | 128 | 96 | 524 |

Home 1 backed targeting in all four elections in A. Fixing targeting for all four terms would have given that home 13 more meals. The other three homes together would have received 14 fewer. The counterfactual also collected 96 more credits in taxes. This is not an equal-cost comparison or a welfare ranking.

## Sensitivity to the ballot and shopping menus

The six series all elected universal aid once and no tax three times in both information conditions. Across the six second elections, the extra information changed one ballot each time. In menu B the no-tax count **fell** from three to two with receipts. In the other settings it rose from two to three.

| Setting | Ballots that differed in elections 2, 3, 4 | Four-term meals in either elected path | Always no tax | Always targeted | Always universal |
| --- | --- | ---: | ---: | ---: | ---: |
| A | 1, 1, 1 | 98 | 99 | 97 | 96 |
| B | 1, 0, 1 | 98 | 98 | 97 | 97 |
| C | 1, 1, 1 | 91 | 89 | 102 | 96 |
| Queue | 1, 1, 1 | 101 | 102 | 94 | 99 |
| Labels | 1, 1, 1 | 98 | 99 | 97 | 96 |
| Repeat A | 1, 1, 1 | 98 | 99 | 97 | 96 |

B and C rotate the action menus. Queue shifts only checkout priority. Labels exchanges the visible store names while preserving physical ownership. Repeat A reproduces A's ballots, decisions and daily results. Excluding the common opening ballot, 17 of 72 paired household choices differed. None of the 18 paired election winners differed. These are related observations from one scoring model, not independent human elections.

The fixed controls share exact decisions for matched actor states within a term. Agreement with those controls is a test of enactment and accounting. It does not independently validate the economic model. The extra receipt text may influence responses through length or framing. These runs cannot distinguish that from a response to any particular outcome.

## How to verify it

Run the following from the repository root with Python 3. Neither command requires a model, game or network.

```sh
python3 -B research/verify_elections.py --test
python3 -B research/election_results.py
```

The [independent recount](../../research/verify_elections.py) checked all 324 combinations of four ballots and four chairs. It rejected 127 deliberately altered records. The [summary](../../research/election_results.py) separately compares each of the 48 elected markets with the matching fixed control, down to the last field of each daily record. The [C# tests](../../mod/CivicObserver/ElectionChecks.cs) check previous-term prompt contents, vote timing, a failed fourth ballot, late answers, taxes, policy changes and the absence of any settlement before a valid result. The checker cannot observe the exact prompt received by the model or recover its motives.

- The [ballots](../../research/election-votes.csv) identify the incoming term, information path, voter, previous government, choice and model call. Homes 0–3 in the files are Homes 1–4 on screen. The opening source is `prior`. Later votes use `after` for personal receipts and `info` for name alone.
- The [decision log](../../research/election-choices.csv) records ballot rows before market actions. The policy field identifies the eventual winner even on ballot rows. Voters do not see it in advance. The source day is 0 at opening and 8 for votes following a completed term. Within one run the call number identifies each fresh model response. The common opening is counted twice as an election result, once per path, but the two paths reuse the same four answers.
- The [daily books](../../research/election-days.csv) include 96 practice days at term 0 and 960 evaluation days across 120 terms. Of those terms, 48 were elected and 72 fixed. The [field guide](2026-12-30-policy-results.md#check-the-records) describes household and seller values. Path `none` is fixed no tax. A `none` platform in an elected path means no tax won the vote.
- Six standalone series took 188.649 seconds with the local model warm. There were 6,875 fresh calls including 168 fresh ballot calls, 3,866 reuses, 2,335,766 reported input tokens and no generated tokens. The maximum input was 432. Median and p95 call times were 25 and 32 ms. All choices passed validation.
- The [in-game A run](../../mod/CivicObserver/README.md#binding-elections) was a separate set of fresh calls in the paused disposable city at frame 28,506,938. Both paths' four election results and displayed accounts matched, as did the three fixed-policy views inspected in term 2. The panel recorded 1,145 fresh calls, 646 reuses, 389,864 input tokens and zero invalid answers. Median and p95 were 48 and 53 ms over the latest 512 calls. Browsing did not increase the call count. Closing returned to the same pin, cash balance and frame.
- [Frozen source](https://github.com/ericksoa/political-economy/tree/e331ce3a947be98919ab761f790ae3f2f362a655/mod/CivicObserver), Windows 11, local RTX 5090, loopback-only Ollama 0.40.26 and Nemotron 3.5 Decision 8B NVFP4 digest `a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52`. Mod SHA-256 `492BBCE5EDD01C124A781E48A03B0C2DACEC540B6176432CFBCE8EBB6EAE4BC9`. Runner SHA-256 `14FFC3C918989F39D78C4959A359FB37914310E41F39F61EDE76852082DA9203`. All 125 source and command files matched. Windows passed 4,187 checks and the earlier regression rehearsals. We exited without saving, compared all six original files with their backups and verified five-minute autosave with two slots. The local service stopped on exit. Captures remain private.

The next test should separate economic information from the effects of policy names and prompt length. Give each household its actual receipt or an equally long neutral record, rotate neutral platform labels independently of the shopping menu and compare matched elections. Keep changing the prompt distinct from changing the voting rule.
