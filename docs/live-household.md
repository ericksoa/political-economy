# Nemotron Mini during ordinary play

Use **Cities II + Nemotron** on the Windows desktop. Choose **Play** if prompted, load a city and pause. Pick a resident with a household, click **Pin**, then **Start household**. Wait for **NEMOTRON** in the panel header and resume play. Stop or unpin to end the session. The game can save normally. Reloading clears the plans and requires a new opt-in. Code mods disable achievements.

The shortcut starts portable Ollama on Windows loopback, checks the configured model and launches Steam app 949230. Closing the game stops the service it started. It adds no Windows startup entry. The game no longer needs a person to relay the model’s decision from the Mac. See the [operating guide](../mod/CivicObserver/README.md) and [launcher](../mod/CivicObserver/Launcher/CivicObserverLauncher.cs).

## Who decides what?

Nemotron can allow the next eligible purchase to proceed on schedule or delay it by a single buying update. Each adult has a different synthetic profile and a separate plan. Only the request holder’s current answer can apply. A response must precede the buying update and still match the model inputs. The game remains responsible for placing an order, choosing a destination and settling money and inventory. It can proceed without an answer.

The resident, roster, household and route are checked before changing the pending flag on the request. The mod checks the release after the update. The next check is 16 simulation frames later. The observer then waits for the request to clear and records a follow-up after ten game minutes. Other activity during this observation window belongs to the game. The panel retains the most recent request, and each adult keeps their latest experience in memory for the loaded city. There is no cap of two purchases. An identity or roster change can interrupt control. Recheck the household before starting again.

The owner chose Nemotron Mini for live use. It tied Qwen3 1.7B on the [last fictional screen](agency-results.md) at two sets passed out of three. Nemotron failed to distinguish the contrasting dispositions in one set. A simple rule that picked the larger of the two supplied motives passed all three. Live integration does not establish human realism or justify deploying the model for a whole population.

For the newer building mode and installed version, see [the residents’ association](building-society.md).

## Household build

We verified the revised shortcut and mod in a new load of the copied city. The live prompt uses the same bands as the observer’s budget and supply checks. It distinguishes cash below rent, cash covering rent alone, and cash covering both rent and the last day’s shopping. Supplies are empty, low or above one tenth of daily use. Health uses the same threshold of 40 as the urgency score. The model still receives income, daily use, prior shopping, role, household composition, individual traits and the adult’s last experience. The local code checks every prompt input before applying the answer. When identical facts trigger a periodic refresh, the existing answer can remain available until its own deadline.

The first request in this load concerned **textiles**. The panel showed six calls and 1,647 accepted tokens across both adults by the time Todd made the request. His accepted response took 205 ms. The model chose defer while the needs-first rule would have allowed the order.

| Frame | Reading in the installed version |
| ---: | --- |
| 28,513,152 | Todd’s advance answer was available. He cited protecting his cash cushion. |
| 28,513,222 | Household cash, target cash, target stock and household shopping were unchanged. The temporary hold was cleared and checked. |
| 28,513,238 | Cash fell from 2,684 to 1,441, and Pernu Apparel gained 1,243. Its stock fell by 17. Shopping increased by 1,242. |
| 28,515,062 | Household cash was 1,515 and resources were 1,231. The target’s net change from the starting balance was +2,087, including subsequent activity. |

The native household panel reported monthly resource cost 1,242. The native destination also named Pernu Apparel. This was a fresh live decision, distinct from the earlier [manually relayed decision](buy-or-defer.md) involving the same business. The game left a one-unit discrepancy between the cash and shopping changes. Neither the requested amount of 99 nor net stock movement tells us the units delivered.

In the private recording `Installed`, the accepted answer is visible on zero-based frame 267 at 66.755 s. The payment rows appear on frame 270 at 67.513 s, the upper account refreshes on frame 272, and the follow-up appears on frame 341 at 85.250 s. The first request used six model calls compared with sixteen in the previous build. This was a comparison of separate sessions with different purchases.

### A new order the next morning

The pinned resident remained Todd Martin `#351756.1` in household `#383474.1` as the city advanced from September into October. There was no reload, new opt-in or operator choice between the two purchases. The model went idle with adequate supplies. When resources fell again, new plans were requested automatically. At 20:30 the earlier experience was still associated with Todd. His new response took 2,176 ms including the model reload.

At **04:20** the game generated a new request for pharmaceuticals, amount 57, naming Pharmacy `#380435.1`. Nemotron had given Todd a defer instruction, accepted at frame 28,690,452 in 234 ms. The needs-first comparison said allow. The model’s explanation was “I want to protect my cash cushion and prioritize my spending.”

| Frame | Household cash change | Target cash change | Target stock change | Shopping change |
| ---: | ---: | ---: | ---: | ---: |
| 28,694,998 | 0 | 0 | 0 | 0 |
| 28,695,014 | −1,267 | +1,267 | −12 | +1,267 |

The pending flag was cleared and verified. Cash went from 2,973 to 1,706. The ten-minute follow-up at frame 28,696,838 showed 1,706 in cash and 1,244 in resources. The pharmacy’s cumulative change was +5,513, illustrating why we measure credits during the buying update separately. The native household panel reported a monthly resource cost of 1,267. The destination panel showed the pharmacy and its pharmaceutical inventory.

The `Next` recording shows the first row on frame 99 at 24.757 s, the second on frame 100 at 25.004 s and the follow-up on frame 171 at 42.755 s. By the second payment the panel showed **two requests, two accepted model decisions, 40 calls, zero rejected replies and 11,368 tokens**. Those calls include new plans for both adults, not just the two replies used at checkout. The video clock and the simulation clock measure different intervals. Both payments were delayed one buying update. Neither result establishes a savings or welfare benefit.

### Saving and reset checks

We disabled autosave temporarily during extended observation to preserve the existing autosave slots. We then restored five minutes and two slots. A fresh load cleared the pin and old decisions. With autosave enabled, the ordinary Nemotron button remained available, both adults got new answers, and **Release** ended control. **Stop** was also tested separately. An overlay click can select an object underneath, so use the normal selection tool.

Live validation used the separate city copy. We did not overwrite another city, create a new save or test serialization by saving over the live session. The game controls save content. After exit, both original saves and the city copy, including their three companion files, still matched their backups. The shortcut closed the model service and its GPU worker. All one-time recording tasks and remote capture helpers were removed.

## Earlier direct integration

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

The household build passed **123 checks** with warnings treated as errors. The installed DLL SHA-256 is `795508A149ACBA680C17F682971E08B0F5B080D94B0194976CD0B6B88074E9A9`. The earlier 119-check build had SHA-256 `E024E40B60FF5DBAB037018A72FB7721D5AEADEDF625A58AF78E8D03341AE1C7`. The shortcut target SHA-256 is `C83606519986DFA6384854EE0B9209BA0DF25AD66ABE53A9BF840BB71D424E73`. Media, save files and compiled binaries remain private and outside Git.

## Failure and fix

A first build sent exact health scores. A change from 71 to 72 invalidated an earlier reply while another was pending. The game processed a 1,297 petrochemical debit with no usable model answer. This is a game fallback. It is excluded from counts of model-controlled requests.

The 119-check build sent the health boundary already used by the restocking score. The panel reported 63 calls in the first build before the first payment, and 16 in the revised build. At 04:20 in the same uninterrupted session, a separate pharmaceutical request was detected without a valid answer. Cities II handled the debit of 1,268. That second request establishes continuity of monitoring. It is not a second AI action. We did not capture enough information to attribute the missed deadline to any specific input.

The final build also groups live budget and supply observations to avoid requesting a new decision for every small fluctuation. The fictional benchmark used exact values and remains a separate result. Panel token counts cover accepted responses and their inputs. They exclude rejected and discarded calls.
