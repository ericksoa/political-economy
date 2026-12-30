# Two firms hire neighborhood residents

**Open Cities II + Nemotron, pause and pin a resident. Select Neighborhood → Council and labor market.** In the lab city, use 312 Ashridge Street, the Martin family, then Todd. Watch the Labor tab while paused. Select a worker to read the offers and counteroffer. Resume to settle and check the two balances. Stop, release the pin or reload to end control. Code mods disable achievements.

This mode authorizes both [the existing neighborhood fund](neighborhood.md) and private contract payments. The council can redistribute up to 60 in household cash every three game hours. Each participating firm can pay up to 120 from its own cash per term. Transfers can persist in ordinary saves. The council-only choice keeps companies outside this market.

## Installed build on the RTX 5090

We used the separate Civic Observer Lab save in Cities II 1.7.0f1 (Steam build 26983845), paused at 11:07 and pinned Todd Martin at 312 Ashridge Street. The neighborhood enrolled 20 households across two buildings, with 30 residents at opening. This experiment added work without directing the ordinary employee roster. Each economic actor received a separate bounded response from local Nemotron Mini 4.2B.

**First term.** Relief won the neighborhood election 18–2. The two companies, Full Skill Grinding (firm A) and Smeltingmore (firm B), offered 32 and 24 respectively. The market gave each firm a spending ceiling of 120. Four workers joined the bargaining group. Both companies matched its minimum of 36. Their posted wages stayed visible for comparison.

- Todd (home A1) preferred B, requested 44 and received an offer of 44. He declined before doing the work. Captures 54–58 of the private four-frame-per-second recording `Compare`, counting from one, show his preference, the request, B considering it, the wage match and refusal. The statement about preferring free time is generated text.
- Jeremy (B1) and Yvonne (A2) chose the one-building task with B when the pay was equal. They filled both available places. Leigh (B2) then faced only A’s two-building offer. Her acceptance does not establish that she would have preferred it.
- All three paid reports predicted weak demand. A forecast is a bounded task output. The game has no newly verified factory response to that prediction. We did not measure the forecasts’ accuracy.

While paused the panel showed three reports due and no wages paid. At frame **28,506,950** it showed the following receipts. Each line used readback from both game accounts immediately around the transfer.

| Worker | Firm cash | Household cash | Wage |
| --- | ---: | ---: | ---: |
| Jeremy | B · 89,151 → 89,115 | 1,348 → 1,384 | 36 |
| Yvonne | B · 89,115 → 89,079 | 2,509 → 2,545 | 36 |
| Leigh | A · 242,312 → 242,276 | 942 → 978 | 36 |

The five accounts totaled **336,262 both before and after**. B paid 72 and A paid 36. The same three assignments valued at the originally posted rates would total 80. The difference of 28 is an arithmetic comparison conditional on keeping assignments fixed. It cannot establish the effect of organizing. Without the group, firms could have filled different places, workers could have declined and individual bargaining could have changed pay.

The separate council receipt shows that A9 paid B2 a hardship grant of 40 just before private payroll. B2’s balance was 902 before aid, 942 after aid and 978 after the wage. The civic survey was a different assignment, worth 20 for A11. These civic transfers do not enter the 108 in employer pay.

The private labor panel showed **24 calls, 3,040 accepted input and output tokens and zero missed replies** through the first round. The market’s token count excludes the shopping and election calls. Opening another tab does not change inference priority.

**Second term.** In the same uninterrupted market, Relief won 17–3 after the platforms rotated. The next election had access to the prior term’s household contract outcomes. The election itself cannot establish how workers would have voted without the extra income. The council’s survey wage and grant moved at 28,540,838. Yvonne’s household paid 20 for the survey, leaving 2,774. The employer later credited it 36, bringing it to 2,810.

All three workers renewed with the same firms. Henry took the fourth place. All four joined the bargaining group. The recorded employer transfers settled at frame 28,541,894.

| Worker | Firm cash | Household cash | Wage |
| --- | ---: | ---: | ---: |
| Yvonne | B · 77,220 → 77,184 | 2,774 → 2,810 | 36 |
| Jeremy | B · 77,184 → 77,148 | 1,422 → 1,458 | 36 |
| Leigh | A · 227,222 → 227,186 | 1,071 → 1,107 | 36 |
| Henry | A · 227,186 → 227,150 | 1,678 → 1,714 | 36 |

Again the two early workers selected the lighter report. With B full, Leigh and Henry had only A available. Model text about better pay is unsupported by the 36-unit receipts. The reports again predicted weak demand. The worker who refused the first offer had not been paid. A switch between firms and a returning worker’s exit were exercised in the scripted rehearsal, not observed in these two terms.

The installed build paid **252 across seven reports**. At 14:32 the labor panel recorded 46 calls, zero missed replies and 5,943 accepted tokens. The council and shopping panel showed 48 civic calls, 111 shopping calls and 46,529 accepted tokens. Combined, that was 205 calls and 52,472 accepted tokens. There were three AI responses for four eligible shopping requests and no model deferrals. These counts come from one session. No per-hour throughput or whole-city claim follows.

The private offline replay `Market.html` links each payment to its panel capture. `LaborMarket.mp4` shows the installed build’s first term. The earlier `Labor.mp4` is labeled as a pilot in the replay. The films, recordings, binaries and saves remain outside Git.

## Scope of the work

Cities II supplies the companies, their money, headcounts, reported payroll and profit, residents, leases, households and shopping. Civic Observer adds a contract for a short forecast, a bargaining group and a wage ledger. The firm pays the worker’s household from its actual game balance. No money comes from an external endowment.

We found public interfaces for the game’s worker record, employee buffers, job seekers, work providers and wage calculations. We did not identify a public hire or resign operation that coordinates both sides of regular employment. The mod therefore leaves ordinary contracts, worker records, commuting, payroll statistics, benefits and tax logic unchanged. Contract pay is an additional cash flow. A resident can leave this market without losing a regular job. The reports are experimental judgments about demand. The simulation does not infer hours worked or change factory production from them.

## Rules

1. **Find two firms.** Start from current employers of enrolled adults. If needed, consider tenants of nearby buildings in the same bounded road search as the council. Check each employer’s company, work provider, statistics, resource buffer, lease, reverse renter link, identity and brand. Require at least 2,000 cash at entry. Within a source group prefer positive payroll, then cash, with distinct brands preferred for the second firm among comparable candidates. This is a selected sample.
2. **Set a budget.** Keep 1,000 cash untouched at each firm. Authorize five percent of cash above that floor rounded down, up to 120 per term. Hire at most twice per firm. Firm A can offer 32 or 40 for a report covering both buildings. Firm B can offer 24 or 32 for a report on building A. Either can pause hiring. Profit, reported payroll, staffing and counts of prior paid forecasts are inputs. The offered rates, job definitions and floor are hypotheses.
3. **Invite workers.** After council deliberation, invite up to four adults from distinct households. Exclude the current neighborhood surveyor’s household and households already in checkout. Invite the last paid workers first, rotating priority. Fill remaining places from alternating buildings with the current household delegate. An invitation confers no wage. Earlier acceptances can remove later options. This is sequential hiring with limited information.
4. **Organize.** Each invitee chooses joint bargaining or independent access to offers. With two or more members, no member can take less than 36. Employers with lower offers can match that rate for members or keep their original rate for independent workers. A group member can lose access to a low offer. There are no dues or strike benefits.
5. **Negotiate.** With two offers a worker first compares the extra work with the additional pay, then decides whether to proceed with the preferred offer. With one, the worker can take it or decline. They can settle at the quoted wage or request eight more, capped at 48. A firm with room in its budget can raise the wage or stand. A counter beyond available funds leaves the original offer standing. The worker must accept the final terms or walk away. Acceptance without a completed report earns nothing.
6. **Work and settle.** Each report estimates strong or weak demand from aggregate counts of homes with low resources and homes unable to cover rent plus prior shopping. The smaller report uses only the first building’s counts. Completing a report commits budget. Settlement is separate. Check the worker, household, lease, role and company again. Pay at most once through a verified cash debit and matching credit before the ordinary buying probes. Protect the firm’s cash floor and guard integer limits.
7. **Next term.** Each firm receives counts of strong and weak forecasts from its paid reports. Returning workers can renew, switch or leave. The next delegate’s election prompt includes a bounded account of prior paid work, refusals, unavailable offers and organizing in that household. Civic assessments stay separate from labor pay. Memory lasts for this session. A reload does not restore these relationships.

The same private Nemotron Mini service answers the bounded questions for workers and firms. A single inference slot is shared with the council and shopping. Workers receive qualitative budget, supply and time pressures derived from synthetic traits, responsibilities, health and current roles. Individual names, game IDs and free-form model rationales do not enter later labor prompts. An invalid or late response cannot authorize a contract. A lost participant can invalidate an open round because earlier decisions may have depended on the membership count. Pending work can expire before payment. If rollback cannot be verified, reload without saving.

## Recorded comparison with the earlier build

The preliminary filmed run used the same city, two firms, 20 households and 30 residents as the installed run. On this build the model saw choices labeled long and short. These meant workload. The model sometimes treated them as differences in job tenure. The film `Labor.mp4` follows the first of the two terms below. Keep this footage separate from the revised comparison.

**First term.** Full Skill Grinding (#458708.1) reported 35 staff and payroll 67,500. Smeltingmore (#458700.1) reported 30 and 57,300. They posted 32 and 24. Four of four applicants joined the group and both firms matched the minimum of 36. Todd selected A, asked for 44, received a matching quote and declined. His stated reason was a preference for free time. No contract was booked for him. Jeremy and Yvonne each chose A at 36. With A’s two places filled, Leigh took B at 36. The model predicted weak demand in all three reports. No accuracy test was conducted.

| Worker | Company balance | Household balance | Pay |
| --- | ---: | ---: | ---: |
| Jeremy · B1 | A · 242,312 → 242,276 | 1,348 → 1,384 | 36 |
| Yvonne · A2 | A · 242,276 → 242,240 | 2,509 → 2,545 | 36 |
| Leigh · B2 | B · 89,151 → 89,115 | 942 → 978 | 36 |

At frame 28,506,950 the two companies and three receiving households held **336,262 in total** before and after the wage transfers. B2 had already received 40 in aid from A9, going from 902 to 942. The civic survey paid another worker 20. Neither of those civic transfers is included in the 108 of employer pay. The market panel showed 21 model calls, 2,668 tokens in accepted prompts and answers, and zero missed replies. The election gave Relief 17 votes and Jobs three.

**Second term.** A12 stopped after a roster change. The election closed at 16–3 with one abstention. The three paid workers returned. Henry joined them. All four organized. Both firms posted the same rates as before and met the group minimum again. The market paid the following lines at frame 28,541,990.

| Worker | Company balance | Household balance | Pay |
| --- | ---: | ---: | ---: |
| Yvonne · A2 | A · 226,934 → 226,898 | 2,774 → 2,810 | 36 |
| Jeremy · B1 | A · 226,898 → 226,862 | 1,492 → 1,528 | 36 |
| Leigh · B2 | B · 77,236 → 77,200 | 1,070 → 1,106 | 36 |
| Henry · A3 | B · 77,200 → 77,164 | 2,338 → 2,374 | 36 |

The two terms paid 252 across seven completed reports. The market recorded 41 calls and 5,311 accepted tokens with no missed replies. The council and shopping counters were separate. Their 42,895 accepted tokens, 46 civic calls and 100 shopping calls at 14:34 bring the combined tally to 48,206 accepted tokens across 187 calls. Native company headcount and payroll changed between terms. Our ledger cannot identify the causes of those changes.

## Sensitivity to presentation

A model explanation mentioned income predictability from a longer contract. Both tasks end after one report. Run [Tests/Workload.cmd](../mod/CivicObserver/Tests/Workload.cmd) from the Windows project while the launcher’s local model is available and the game is at its menu. It uses six fictional profiles, independent of the game. These cases were used in development. They have no standing as evidence of human preferences.

- At equal pay of 36 the original long/short wording produced six choices of the larger report. Renaming the jobs by coverage still produced six choices of the first-listed offer. Reversing their presentation flipped all six. The original live choice counts are therefore vulnerable to presentation bias.
- The installed version asks about the extra workload and pay before asking whether to proceed. A trial combining that comparison with the option to leave conflated rejecting extra work with rejecting all work. The two-stage comparison keeps those decisions distinct.
- With the one-building report held at 36, all six profiles ranked it ahead of the two-building report at 32 or 36. When the larger report paid 40, four of six preferred it and five of six did on a repeat after restarting the service. Some model explanations described unequal offers as equal. A ranking alone never moves money.

The comparison now has an explicit one-building reference point. Anchoring, order and role effects remain possible. The model saw financial pressure and fictional personal traits. We have not calibrated its outside options, effort costs, overtime pay, organizing incentives or forecast quality to real data.

## Verification and limits

The Windows game build is 1.7.0f1, Steam 26983845. The mod uses the existing local launcher on the owner’s RTX 5090 and Windows 11 desktop. The installed DLL SHA-256 is `73BB09E2CC2B64439DF616BA5BC4AD9FD9517D9BC7D1B02132F2D2201CD6433D`. The earlier two-term build had SHA-256 `E65811BE80BE6CD7546306A5C0CA18198537722EF90BF4A096930E1F05D64255`. Recordings and saves are private local artifacts.

- [Build.cmd](../mod/CivicObserver/Build.cmd) compiled the mod against the game assemblies with warnings treated as errors and ran 249 checks.
- [Tests/Labor.cmd](../mod/CivicObserver/Tests/Labor.cmd) drove scripted decisions through the same labor market and payment code with simulated accounts. It exercised matching and refusing the group minimum, accepting and declining, switching employers, renewal, withdrawal during bargaining, a missing forecast, expired replies, duplicate settlement, a depleted account and an unavailable participant. [Tests/Run.cmd](../mod/CivicObserver/Tests/Run.cmd) also passed the existing council rehearsal.
- Live verification used the separate lab copy. Autosave was temporarily off. The rehearsal stopped while paused before payroll. The subsequent game runs tested live decisions and settlement. We restored five-minute autosave with two slots, exited without saving and compared all three saves and their companion files to backups. No test overwrote a saved city or injected a live accounting failure.
- The source of the cash movements is the mod’s [contract book](../mod/CivicObserver/LaborBook.cs) and [transfer check](../mod/CivicObserver/BalancedTransfer.cs). Their receipts are measurements made by the mod itself, without an independent audit of game internals. The actions do not update the game’s historical payroll statistic. No claim is made about save compatibility during a crash, economic welfare or full-city performance.

## Next experiment

Replay a fixed set of held-out firm and household snapshots under matched conditions. Vary the minimum, worker order and offer presentation independently. Include a fixed baseline that prefers the smaller workload at equal pay. Count eligible invitations, membership, withheld offers, actual choices, counteroffers, departures, completed reports, unfilled places and paid wages. Track the opportunity cost of waiting and the distribution of income across homes. Score forecasts against subsequent demand defined before testing. A pilot split or an explanation alone cannot validate these mechanisms.
