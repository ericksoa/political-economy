# Decision 8B in a live neighborhood

**30 December 2026 UTC · Experimental, opt-in.** The [matched offline test](studies/2026-12-30-decision-results.md) qualified the scoring adapter for one disposable-city trial. It met a narrow pay-versus-order criterion. It failed other behavioral checks, including effort and bargaining. Neither the trial nor the test estimates real human choice probabilities.

## Running it

1. On the configured Windows PC, **Cities II + Decision 8B** preloads the local decision model. **Cities II + Nemotron** remains the original Mini shortcut. Close the game before switching launchers. Both check the local runtime, own their loopback service and stop the process tree on game exit. Neither runs at Windows startup.
2. Load a disposable copy of a city. Pause, select an adult, use **Pin → Neighborhood**. In Civic Observer Lab we used 312 Ashridge Street → Martin → Todd.
3. Click **Model / Nemotron Mini (change)** once to select **Experimental / Decision 8B scores**. Choose the council, labor or production mode only after reviewing the payments. The launcher warms a model. It does not give it control. The mod still defaults to Mini. Starting the other model may cause a slow reload because the server permits one resident model.
4. Confirm **Decision 8B** in the header. Inspect the election and household scores while paused. The clock must advance to settle. Click the header badge to inspect timing, then **Back** to return. Use **Stop** or **Release** to end the session. A reload needs a fresh opt-in. Do not rely on model scores for high-stakes decisions.
5. **Known issue.** One native telecom debit had no matching target credit in this trial. Keep this mode experimental, use a disposable city, avoid saving test runs, and keep settlement claims limited to checked receipts. A counterparty mismatch is grounds to stop, preserve the readings and investigate.

For a new local setup, use the [mod and launcher instructions](../mod/CivicObserver/README.md). The second launcher requires the official Ollama model `nemotron-3.5-decision:8b` installed alongside `nemotron-mini:latest` in the same private model directory. Build [build-decision.cmd](../mod/CivicObserver/Launcher/build-decision.cmd) for the second executable. Use local Ollama 0.40.26 at 127.0.0.1:11434, cloud disabled, context 2,048, one inference slot. The launcher verifies the binary and model digests and must receive a valid answer on a tiny independent choice before launching the game. The [Ollama registry](https://ollama.com/library/nemotron-3.5-decision:8b) supplies the model separately. No model weights or private runtime files are distributed here.

## How it works

[DecisionClient](../mod/CivicObserver/DecisionClient.cs) sends one snapshot and a named choice question to the [System One endpoint](https://docs.ollama.com/capabilities/decision). The question key is the task. Its criteria use the same action labels as [LocalModel](../mod/CivicObserver/LocalModel.cs). The client removes requests for prose. It rejects wrong model names, absent or extra answer keys, invalid choices, incomplete or nonfinite probabilities, sums outside 0.0002 of one, choices below the maximum score and invalid confidence. It caps response size and uses a 20-second deadline. It returns scores, selection, available confidence and usage. There is no generated reason, no random sampling in gameplay and no model fallback. Mini remains available for text and the existing comparisons.

Scoring has no game handles. The existing session checks, role and membership validation, freshness checks and settlement code decide when a response can be used. A missing shopping answer returns the request to the game. Other decisions keep their own failure rules. Completed model calls can include unused plans. The timing view reports frame samples and completed requests independently of which person is displayed. It records up to 4,096 recent running frames at one speed and 512 recent calls, with no household details. Frame samples are Unity unscaled deltas observed on consecutive frames. Call times exclude the queue.

## What the game showed

The existing 8,200-resident lab save and hardware are documented in [the capital pilot](production.md#boundaries-and-reproducibility). Code and data associations were checked before use. The offline [shadow replay](../mod/CivicObserver/Tests/Shadow.cs) covered 480 retained decisions per model over five tasks, replayed choices with evidence formatting on and off and left balances unchanged. Timing, cancellation, invalid replies and the scripted checkout regression passed. The Windows build passed 349 checks. No game seed was available.

With the clock paused at 11:07, frame 28,506,948, 20 households in two buildings represented 30 residents. Relief won 13–7. Supply priority scored 0.672 against 0.328 for cash. This is the representative’s scored selection, not a confidence interval. Leigh accepted the survey with a reported choice score of 0.998. Her restocking recommendation scored 0.681. The grant and civic wage were approved but unpaid.

| Checked line at 28,506,950 | Payer cash | Recipient cash |
| --- | ---: | ---: |
| Supply-based grant | A9 · 4,619 → 4,579 | A1 · 2,684 → 2,724 |
| Survey wage | B3 · 2,552 → 2,532 | B2 · 902 → 922 |

Both sides of both transfers were checked. The four accounts summed to **10,757** before and after. Both companies paused hiring. The labor panel showed six replies, one group member, zero completed reports and no private wages. The firms showed zero sales and dividends. With no project earnings, there was no live investment question. By contrast, in the [earlier Mini session](production.md) the initial vote was 17–3, four applicants organized, three reports were paid and one firm invested. Different conditions, game events and model calls prevent a causal comparison.

At 11:19 Todd’s plan favored allowing the next order. The actual instruction was available at 28,513,121, before the request, taking 62 ms. It scored allow 0.996 and defer 0.004. It left the route untouched. At 28,513,222 the game recorded a debit of 600 and a shopping increment of 600. The telecom target displayed as Fabius #416367.1 showed no cash or stock change. The ten-minute reading still showed zero target net. No matching credit was identified. We stopped the active trial on reviewing that discrepancy and did not treat it as verified seller settlement or continue to a second term. No council or private wage mismatch was observed. A comparable [unmatched telecom target](building-society.md) was already recorded under Mini. That observation does not resolve the missing link here.

**[Unchanged replication](studies/2026-12-30-receipt-results.md).** With both models off, Todd again had a 600 telecom debit. The target in that load was Otford, with an outside marker and no money entry. In the other load Henry’s target was Fabius, with the same combination of an outside marker and missing money entry. Both examples show why the previous zero display is inconclusive. The pilot’s original recipient remains unknown.

## Performance observations

| Session | Sample | Seconds per game hour | Frame p50 / p95 | Call p50 / p95 |
| --- | --- | ---: | ---: | ---: |
| Pinned observation after reload, no calls | 661 frames, speed 1 | 424.55 | 78 / 79 ms | — |
| Decision, speed 1 | 601 frames, 45 calls | 424.57 | 78 / 79 ms | 48 / 55 ms |
| Decision, fastest setting (internal 4) | 1,350 frames, 74 cumulative calls | 105.73 | 77 / 79 ms | 51 / 63 ms |

At the last timing snapshot the 74 completed calls used 27,646 reported input tokens and zero generated tokens with no invalid replies. The call counter includes paused planning. It cannot attribute all input tokens to a single applied purchase. We cannot estimate a representative monetary cost per applied action. The 51 ms live median versus 24 ms overall warm offline median includes game activity and a different task mix. One concurrent system sample showed 19,731 MiB GPU memory in use, 8,179,154,943 bytes on the model and a 6,669,950,976-byte game working set. These are snapshots, not peaks.

The [historical game-only controls](resident-trial.md#repeated-timing) took 35.992 and 35.503 seconds for five game minutes at normal speed. Those imply 431.9 and 426.0 seconds per game hour over that short interval. The current estimated rates and prior timestamped clips have different methods. No controlled frame-time equivalence or proof of camera invariance follows. The pin survived a camera change. Reloading cleared the pin and score history. Repinning the same resident for observation made zero calls.

### Separate exploratory startup and plan-reuse checks

[Tests/Reuse.cmd](../mod/CivicObserver/Tests/Reuse.cmd) uses a fixed synthetic shopping case for startup. We checked that each service began with no model loaded. The chronological order was Mini, Decision, Decision, Mini, Mini, Decision. Mini took 1,885, 1,899 and 1,898 ms (median 1,898, nearest-rank p95 1,899). Decision took 3,146, 3,117 and 3,124 ms (median 3,124, p95 3,146). Three starts are insufficient for reliable tail estimates. The first ever Decision probe just after installation took 18,938 ms. These measurements leave the OS file cache intact.

A separate 20-actor trace compared nine fresh shopping questions each with actor-local plan reuse under the real freshness test. Changing supplies, household budget, advice and expiring a plan required new calls. Small moves inside unchanged bands permitted reuse. The test alternated which path ran first by actor. All 180 choices and allow scores matched exactly. The reused path made 100 calls, versus 180 fresh, with 38,248 versus 68,437 tokens and 2.808 versus 4.896 summed request seconds. These constructed states deliberately include repeats. They do not predict a citywide cache hit rate. No new cross-actor cache or batching was enabled.

The original Mini launcher SHA-256 remained `C83606519986DFA6384854EE0B9209BA0DF25AD66ABE53A9BF840BB71D424E73`. Decision launcher `9355299894B83AE4A2D5EE331EBAF54872240F502A1F2C8905EFA4DD0D8B7F6C`. Installed mod `EC7507BF6FC36B562DACE978DC727ECD47396E47253F1FBA0F3B3FF57CB32009`. Reuse output `b856f1bdd4255fd5f3d837b4c1c4308ce55dfcdfd405a5ad54d856451d9c157a`. Both launchers stop their owned service on exit. Test runs were discarded, autosave restored and all six save files verified. The raw data and video remain local.
