# Nemotron Mini during ordinary play

Use **Cities II + Nemotron** on the Windows desktop. Choose **Play** if prompted, load a city and pause. Pick a resident with a household, click **Pin**, then **Start Nemotron for this household**. Wait for **NEMOTRON** in the panel header and resume play. Stop or unpin to end the session. The game can save normally. Reloading clears the plans and requires a new opt-in. Code mods disable achievements.

The shortcut starts portable Ollama on Windows loopback, checks the configured model and launches Steam app 949230. Closing the game stops the service it started. It adds no Windows startup entry. The game no longer needs a person to relay the model’s decision from the Mac. See the [operating guide](../mod/CivicObserver/README.md) and [launcher](../mod/CivicObserver/Launcher/CivicObserverLauncher.cs).

## Who decides what?

Nemotron can allow the next eligible purchase to proceed on schedule or delay it by a single buying update. Each adult has a different synthetic profile and a separate plan. Only the request holder’s current answer can apply. A response must precede the buying update and still match the model inputs. The game remains responsible for placing an order, choosing a destination and settling money and inventory. It can proceed without an answer.

The resident, roster, household and route are checked before changing the pending flag on the request. The mod checks the release after the update. The next check is 16 simulation frames later. The observer then waits for the request to clear and records a follow-up after ten game minutes. Other activity during this observation window belongs to the game. The panel retains the most recent request, and each adult keeps their latest experience in memory for the loaded city. There is no cap of two purchases. An identity or roster change can interrupt control. Recheck the household before starting again.

The owner chose Nemotron Mini for live use. It tied Qwen3 1.7B on the [last fictional screen](agency-results.md) at two sets passed out of three. Nemotron failed to distinguish the contrasting dispositions in one set. A simple rule that picked the larger of the two supplied motives passed all three. Live integration does not establish human realism or justify deploying the model for a whole population.

## Direct in-game evidence

On the 5090, the same Windows process ran Cities II 1.7.0f1, Steam build 26983845, throughout the recorded household session. We opened the private copy on Emerald Estuary, pinned Todd Martin at 312 Ashridge Street and started Nemotron once. Debbie Martin also received a plan. At 11:07 each initially chose allow. The game was then running continuously, with no operator choosing a purchase or typing an answer. The model received no names, street addresses or entity IDs. The local recorder captured only the game window.

### First purchase

| Simulation frame | Evidence |
| ---: | --- |
| 28,513,144 | Todd’s latest answer was **defer**. His reason was “I want to protect my cash cushion.” The same-snapshot needs-first rule said allow. The call took 197 ms. |
| 28,513,222 | The game associated a convenience food request for 93 with Todd and the business labeled `26<9`. Household cash, target cash, target stock and shopping each changed by zero in the held update. The mod cleared and verified its pending flag. |
| 28,513,238 | The same request fields were present. The household paid 1,258 and the target received 1,258. Its stock declined by 16. Household shopping increased by 1,257. |
| 28,515,062 | The first follow-up at least ten game minutes after the retry showed cash of 1,499 and a resource reading of 1,246. The target’s net cash increase since the initial snapshot was 831. Other flows can occur during the interval. |

The upper household view refreshed after the immediate result, showing 2,683 → 1,425 cash and 0 → 1,257 resources. The game’s native panels later showed monthly resource cost 1,257, Todd shopping with `26<9` as his destination, and that business stocking convenience food. The one-unit discrepancy remains unexplained. A net stock change of 16 cannot establish that 93 were delivered. This observation shows a delay and a matched cash movement. It cannot establish savings, a unit price or a welfare improvement.

In the original, unedited four-frame-per-second recording `Live`, zero-based frame 268 at 67.012 seconds shows the advance choice. Frame 270 at 67.509 seconds first shows both payment rows together. The follow-up appears at frame 341, 85.261 seconds. The simulation frame stamps establish the separation between updates. The timestamp on the model answer indicates when it was accepted by the game.

### Two adults, one budget

The same pin and process remained active as Todd returned home. The model stopped issuing calls while supplies were plentiful. Ollama unloaded the model after its idle period and loaded it again when supplies ran low. No user action was needed. In the panel the request count still read one, including when the plans below changed.

| In-game time | Cash | Todd | Debbie | Needs-first rule |
| --- | ---: | --- | --- | --- |
| 21:46 | 2,350 | Allow | Allow | Allow |
| 22:58 | 2,409 | Defer | Allow | Allow |
| 23:14 | 2,483 | Defer | Defer | Allow |

In the `Evening` recording, frame 310 at 77.501 seconds first shows the differing choices. At frame 377, 94.250 seconds, both adults favor deferral. Their traits, prior experiences and inputs differed. This sequence cannot isolate a trait effect. Debbie’s explanation remained the same as her action changed. At the split, both daily use and supply were zero. The current scoring formula assigns no scarcity points when daily use is zero. A drop in the displayed restocking motive thus need not reflect a reduction in real need. These are proposed instructions for a future order, not additional purchases.

## Installation checks

The launcher verified the portable Ollama executable and the local model digest, bound to 127.0.0.1 and opened Steam. Launching the shortcut again while running left the existing game and listener in place. Exiting the first game closed the owned service and GPU worker while leaving Steam open. The same shortcut launched the revised session. During play, the Ollama running-model API reported 2,556,973,546 bytes of GPU allocation for Nemotron Mini with a 2,048-token context. One GPU snapshot showed 14,272 MiB used across the whole PC. This is a sample, not a peak or a frame-time benchmark.

The Windows build passed 119 synthetic checks with warnings treated as errors. The installed mod SHA-256 was `E024E40B60FF5DBAB037018A72FB7721D5AEADEDF625A58AF78E8D03341AE1C7`. The shortcut target SHA-256 was `C83606519986DFA6384854EE0B9209BA0DF25AD66ABE53A9BF840BB71D424E73`. Media, save files and compiled binaries remain private and outside Git.

## Failure and fix

A first build sent exact health scores. A change from 71 to 72 invalidated an earlier reply while another was pending. The game processed a 1,297 petrochemical debit with no usable model answer. This is a game fallback. It is excluded from counts of model-controlled requests.

The deployed build sends the same health boundary already used by the restocking score, below 40 versus at least 40. It still checks all inputs the model saw. A change across that boundary invalidates a response. The fictional benchmark used exact health and remains a separate result. The panel reported 63 calls in the first build before the first payment, and 16 in the revised build. These are two observations on different runs, not a controlled cost experiment. Token counts on the panel cover accepted responses, not every attempted call.
