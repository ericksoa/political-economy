# Crossing Paths · The Last Bus Home

**A thirty-day ensemble experiment · 2 January 2027 UTC.** Two neighbors spent an evening together rather than taking paid shifts. On their next outing neither could afford supper. Later one asked for help and was turned down. A day later four credits arrived. Three days after that, four credits went back the other way.

Those are separate events in a continuing account. The first gift is not a loan and creates no obligation to repay. The return payment is a new decision. We can verify the sequence without knowing whether gratitude caused it.

The [month viewer](../../mod/CivicObserver/README.md#crossing-paths) lets a player follow one resident, choose a day, inspect exchanges and see where the resident is in Cities II. A separate film cut follows overlapping lives across two apartment buildings. Both play recorded events. The camera cannot ask the models for a more interesting answer.

## The vote

On day three the twenty residents voted **19–1 to keep the night bus**. We ran the rest of the month twice. In the second run, the city implemented the rejected meal fund. This was an explicit override of the same vote. The interventions started after the same 174 recorded model calls, 190 story events and 99 ledger entries.

| Over 30 days | Elected bus | Meal fund override |
| --- | ---: | ---: |
| Public credits spent | 336 | 336 |
| Dinners eaten, out of 600 | 571 | 480 |
| Dinners missed | 29 | 120 |
| Missed because the price was unaffordable | 23 | 108 |
| Paid shifts | 414 | 361 |
| Wages | 4,737 | 4,195 |
| Travel expenses | 298 | 1,418 |
| Unpaid bills at the end | 4 | 620 |
| Household cash at the end | 210 | 46 |
| Transfers of food to a neighbor | 9 | 20 |
| Four-credit gifts | 3 | 2 |
| Accepted invitations to work on a personal project together | 8 | 3 |
| Guests at the closing courtyard supper | 10 | 8 |
| Day-30 advisory vote for the bus | 18 | 2 |

The **91-dinner difference** conceals changes in both directions. Of the 600 matched person-days, dinner was eaten in both versions on 465, only with the bus on 106, only with the meal fund on 15 and in neither on 14. Sixteen people ate more dinners with the bus, three tied and one did better with meal aid. One resident worked 22 shifts and ate 24 dinners with the bus, against one shift and seven dinners with the meal fund.

Fourteen people were assigned a commute and six could walk. **Commuters accounted for 90 of the 91 additional dinners.** This is a strong reason to test the travel assumptions. The bus costs the city twelve credits per day regardless of ridership. Each commuter pays one instead of six. The alternative can discount up to three meals per day by four credits each. Those assumptions let a busy bus provide more private savings per public credit. We did not model bus capacity, fuel or the provider’s costs. Equal city spending alone cannot make this a fair estimate of actual transport or welfare policy.

A nonbinding review on day 30 favored the implemented program 18–2 in each branch. The model saw the current policy and its circumstances when voting. A preference for the stated status quo could also produce this pattern. No inference about actual voter behavior follows.

## Did they interact?

All twenty people share two fixed-weight models. Each has a distinct state, personal project, conversation history with individual neighbors, last message, financial obligations and record of favors. They send language to one another before acting. Each receives only their own context and selected information about the current interaction.

1. A rotating schedule gives five residents a turn to initiate a conversation each day. The decision model chooses among three contacts in a ring with cross-building links. It chooses a topic or proposal. Some pairs also have scheduled evening check-ins.
2. The language model writes a message from that sender’s perspective. The other resident gets the actual message and a menu of feasible actions. A reply can change who works, eats, gives money or spends time with someone else.
3. Accepted gifts use the [existing food ledger](../../mod/CivicObserver/FoodLedger.cs). Commitments to a shared project displace both shifts. A text promising help cannot create a payment. A refusal due to insufficient funds is labeled separately from a chosen refusal.
4. Each person’s next day starts with the resulting cash, food, missed dinners, outstanding bills, work streak, social ties and recent messages. On the last night, people free from work choose whether to attend the courtyard supper. Guests can buy another attendee a plate.

In the elected branch, **356 delivered messages** connected 18 distinct pairs, 14 of them more than once. The contact network formed four groups of size 13, 3, 2 and 2. Eight pairs accepted an exchange or invitation. Nine pairs transferred food or money, including the final supper. There were two chains of material help involving three different people on different days. One person received a meal on day 13 and gave four credits to a different neighbor on day 16. The transfers are evidence of a link. They do not establish why the second person gave.

### Did the words affect choices?

For selected decisions with an incoming message, we also asked the decision model the same question with only the latest message withheld. Those extra answers never entered the ledger. In the elected run **15 of 181 choices changed**, including 14 of 125 answers to feasible requests. In both early meetings of the walking and sketching pair the model accepted with the message and declined without it. The binding ballots tested in that run did not change.

The masked question retains the proposed action and the effects of previous conversations. This measures sensitivity to one piece of text. It cannot isolate all effects of language over the month or show that these agents communicate like humans. Wording and information order remain possible explanations.

## What is in the game?

| Evidence | Source and limits |
| --- | --- |
| People and homes | A paused lab export matched 20 adults to 20 distinct households in two buildings with 30 residents in total. Ten had a student label, six a worker record and four no recorded worker component. We treated the last group’s job status as unknown. |
| Film images | Cities II rendered the city, pedestrians, vehicles and camera views. Civic Observer drew the day, chapter, dialogue and consequence inside the game. The real-time camera follows the loaded city. It cannot establish that an avatar acted out the conversation or traveled in response to a story choice. |
| Fictional lives | The private story accounts use original preferences, projects, contact opportunities, shift offers, commutes, rent, food and public policy. Only one person per household is an agent. No real game jobs, household balances, bus routes or saves are written by this experiment. |
| Time | Thirty linked economic days run in the [scenario](../../research/crossing_paths/month.py). The game clock is independent. A replay can outlive a game process because the recording is local. Each new game load must verify the identities again. |
| Film edit | *The Last Bus Home* uses 25 delivered messages verbatim and ten original narrator cues. The editor selected threads after the simulation. The alternate policy appears only in narration. The full replay contains 1,160 cues including a nightly report for every participant. Recordings and source conversations remain private. |

## Economic rules and accounting

Balances are fictional credits. Opening cash is 13 plus the observed nonnegative household cash divided by 140, rounded down with the increment capped at 25. The city starts with 336, and a composite local business starts with 10,000 credits and 680 portions. We model one possible dinner per agent per day. The business combines the employer, store, landlord and transport provider. This simplification leaves separate business profits and costs unresolved.

The first two days share the existing one-credit ride. A tied vote would retain the bus. The chosen program starts on day three and lasts 28 days. The meal program sorts households by missed meals, then cash, then a rotating order. Discounts go to eligible buyers, and the two-credit copayment can still be unaffordable. Both programs spent the full budget in this pair.

Late shifts pay 10–13, with travel charges collected after wages. A committed meeting takes precedence. Six consecutive shifts force a rest. Rent comes due every seven days at 12–19 credits using household size and slot. Each agent also gets one deterministic repair bill of eleven. Bills carry forward, with six credits protected from collection. Dinner costs six. A shared portion is eaten before a new purchase, and unspent money carries forward. There is no modeled eviction, job loss, starvation outcome or replenishment of the initial stock.

The Python coordinator projects each receipt in order. Before closing each day the standalone [C# book](../../mod/CivicObserver/Tests/MonthBook.cs) runs the original ledger with the added transfers, bills and bus payments. It must independently confirm the balances and pantry counts after **every** posting, and the full journal must balance. The elected run had 2,134 postings and checks. The other had 1,927. Each branch closed with the original total cash and the initial number of portions accounted for.

The [independent verifier](../../research/crossing_paths/verify_month.py) reconstructs the model requests and directed conversations, checks replies, replays household and public accounts, compares the opening and rejects mismatches. The two final recordings reproduced byte for byte with inference off. Eighteen deliberately corrupted cases per branch and one altered shared opening were rejected.

## Inference and limitations

We used the existing local RTX 5090 and cloud-disabled portable Ollama 0.40.26. [The model client](../../research/crossing_paths/models.py) checks the local model digests and accepts only permitted answers. We observed GPU placement of both models. The in-game viewer makes no model calls.

| Model | Job | Distinct requests | Input tokens | Generated tokens |
| --- | --- | ---: | ---: | ---: |
| Nemotron 3.5 Decision 8B | Select a bounded action | 3,227 | 963,716 | 0 |
| Qwen3 8B | Compose a message | 704 | 230,066 | 16,058 |

Counting the common opening once gives 3,931 requests and 348.828 seconds of measured request time. That includes comparison questions and retries. It excludes the preliminary pilot, setup, recording, ledger processing and editing. The public code pins the model digests. These counts describe two simulated months with the same people. They cannot be used as a citywide throughput figure.

**Development record.** The first live export expected a street address where the engine sometimes supplied a building model label. The revised exporter checks household membership and leases and includes site coordinates. A direct interactive stream to the Windows ledger stalled, so we moved to finite daily batches and compared all intermediate states. We also ran a separate twelve-day rehearsal with a smaller dialogue model. Its lines sometimes confused who was speaking or who owned a project. We changed the dialogue model, prompts and social rules before starting the final pair. No pilot outcomes enter the two final months.

The final dialogue still sometimes conflicts with the decision or invents details. We preserve the actual utterance and use receipts for economic claims. The target was 8–20 words. The acceptance filter permits 2–32 words and at most 175 characters. Four attempts in the elected month failed formatting checks. In the alternate month, five overlong replies stopped day 24. We added a shorter-output request for extra attempts only in that branch from day 24. One such request was used. Its 23-word reply passed the original hard filter. The first 23 days remained unchanged. This amendment and all earlier rejected replies are preserved in the local run records.

This is an exploratory paired story, chosen after earlier research on verification and meal subsidies. The model weights are shared, the number of opportunities to socialize is fixed, and policy labels are visible. Conversations diverge after the vote. We cannot attribute the entire difference to fares alone. The experiment does not measure a real city’s response to a transit cut.

## Reproduce the workflow

The [viewer guide](../../mod/CivicObserver/README.md#crossing-paths) covers loading the disposable lab, exporting a roster, camera controls and a safe release. Each new load must match the cast by resident name, household size and exact site before linking new entity handles. The application does not transfer identities across unrelated cities.

Build the standalone ledger and optional Windows replay helper from the mod source directory with the Windows Framework C# compiler. The current helper includes the [Open Doors](2027-01-02-open-doors.md) visit-list reader and still opens the original thirty-day recording. The game mod itself uses the separate [build command](../../mod/CivicObserver/Build.cmd).

```bat
csc /nologo /langversion:5 /out:MonthBook.exe FoodLedger.cs Tests\MonthBook.cs
MonthBook.exe --test
csc /nologo /langversion:5 /out:MonthReplay.exe MonthStory.cs VisitPlan.cs Launcher\MonthReplay.cs
```

Keep all output in a private working directory outside the repository. Run these commands using the [scenario directory](../../research/crossing_paths/month.py) on the Python path or replace the script names with full paths. Supply the actual location of the ledger executable. The original run used a local wrapper that passed each batch to that executable on Windows. Use a loopback-only Ollama instance with the two pinned models, adding `--port` if necessary. Save the original roster next to the tape and do not reuse an old tape with edited inputs.

```sh
python3 -B month.py --book ./MonthBook.exe --roster roster.tsv --tape tape.jsonl --out month.json
python3 -B branch.py month.json tape.jsonl opposite.jsonl
python3 -B month.py --book ./MonthBook.exe --roster roster.tsv --tape opposite.jsonl --out opposite.json --opposite
python3 -B verify_month.py --month month.json --tape tape.jsonl --roster roster.tsv --compare-month opposite.json --compare-tape opposite.jsonl --test
python3 -B story.py --month month.json --tape tape.jsonl --roster roster.tsv --out month.tsv
```

[Branch preparation](../../research/crossing_paths/branch.py) copies the recorded opening through the vote. Add `--offline` to either simulation command to require recorded replies for every input and write the replay to a different output name. [Story export](../../research/crossing_paths/story.py) verifies the month before writing the full timeline. A separate editorial selection can use the same cue format for the shorter film. The original person-level inputs, model tapes, recordings, game files and full transaction histories are private. Public readers can inspect the method and run their own compatible experiment. Exact replay of this cast requires the private evidence.

## Next question

Would the same residents still miss more dinners without the bus if the ride home cost less? Hold the opening and the fare shown to the voters fixed, vary the actual alternative fare after the vote, then vary the framing of the follow-up ballot independently. Separate the cost of commuting from which program is described as current. Track meals, time together, bills and the people who lose under each rule. Repeat on other rosters before generalizing.
