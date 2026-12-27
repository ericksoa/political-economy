# One city on Twitch, many ways to follow it

**The first question for a viewer is “Did the truck reach my street?”** The host plays Cities: Skylines II on the RTX 5090, follows one resident and explains an economic decision in their own words. Someone watching the shared camera can investigate a different neighborhood beside the picture without moving the camera for everyone else.

The intended experience is a continuing story about the same city. The first exercise is a private read-through with fictional numbers. Nothing goes to Twitch. The next proposed step is local, human-hosted play. A published broadcast, automated direction and a continuous unattended stream are separate decisions.

## The first 90 seconds

Rehearse this with the [food shock worksheet](first-demo.md) and a timer. No game, recording, account, stream key or model is needed. The host reads the cues. A second pass checks the numbers using the table of four outcomes. All shots start as illustrations.

| Time | Shared view and host cue | What the viewer can check beside it |
|---|---|---|
| 0–15 s | City and two districts. “Yesterday all twelve households received food. Today four deliveries to the east will fail.” | Common day 1. Twelve of twelve served. The disruption is an imposed condition. |
| 15–30 s | Follow the route east. “On the fixed budget, eight rations arrive. Four households go without.” | Day 2, fixed policy. City shortfall 4/12, east 4/6, east renters 4/4. |
| 30–45 s | Follow the adult in B-04. “This resident missed a ration. What if the city could move the bus repair money?” | B-04 in the fixed history. A viewer can select B-06 independently. |
| 45–60 s | Explicitly return to the common start, then show the other day 2. “Three emergency rations were ordered. How many arrived?” | Switch to the response history. Keep the delivery count unknown until the corresponding evidence appears. |
| 60–75 s | Return to B-04. “All three arrived for $6. B-04 got one. B-06 still went without.” | Response shortfall 1/12, east 1/6, east renters 1/4. Public cash falls from $12 to $6. Verify the seller receipt. |
| 75–90 s | End at the bus stop. “The remaining $6 is committed. Who pays tomorrow for a repair the city can no longer afford?” | Show both labeled histories. The missed repair is a lost option. A bus breakdown, a vote or an opinion change would need later evidence. |

**Smallest test, [#16](https://github.com/ericksoa/political-economy/issues/16).** Cover the last two rows and read until the order is placed. Can the listener distinguish an order from delivery? Then reveal the outcome, ask who remained unserved and reverse the queue. The answer changes from B-06 to B-01 even though the city total stays the same. Pass only if the listener can explain both histories, the $6 tradeoff and which claims remain unknown. Record confusing moments and rerun the read-through. This tests comprehension. In-game control needs independent evidence.

## What counts as evidence on air?

- **Illustration** means the numbers are stipulated. A street scene from a different save can illustrate a neighborhood but cannot establish B-04's identity. The host should say when a game scene illustrates a paper result.
- **Replay** identifies the original run, policy, simulated day and capture point. Show one history at a time or compare explicitly labeled prior observations. Do not imply two simultaneous games.
- **Live game observation** covers only what is visible or otherwise verified in the current game. A live presenter can discuss a fictional result. A witnessed shop visit alone cannot establish that a sale settled.
- **Unknown or corrected** leaves a gap visible. For a mistaken report, identify the original claim, the corrected result and when evidence arrived. Do not silently rewrite what the audience heard.

At each handoff, a viewer should be able to tell which branch, simulated time, event and source the host is discussing. A possible verbal cue is “East district, relief branch, day two, order placed.” Before showing the outcome ask what evidence supports each number. This test can be performed manually while choices about the eventual web implementation remain open.

## One shared camera, independent exploration

The [proposed observatory](observatory.md) would place the Twitch player beside indicators, an event timeline and a household explorer. The host might stay with B-04 while one viewer reads B-06's history and another examines rent burden across both districts. Returning to the broadcast should recover the host's confirmed point. A viewer cannot request a new game camera, decision, private model call or change to the experiment by clicking a resident. An off-screen resident may have a history with no available video.

Twitch's [embed requirements](https://dev.twitch.tv/docs/embed/) call for SSL, verification of the embedding domain with the applicable `parent` setting, approved player elements and an unobscured player. Its [video guide](https://dev.twitch.tv/docs/embed/video-and-clips/) specifies a minimum 400 × 300 pixels for video. For an iframe, include each embedding domain as required. Put information alongside or below the picture. If the screen cannot fit the player or playback is blocked, the authorized viewer should still be able to read the clearly labeled history. Never put the broadcaster's key in the page.

### Keep video and figures together

The [Twitch player reference](https://dev.twitch.tv/docs/embed/video-and-clips/) documents live latency statistics, but current-time lookup and seeking are for video on demand. A single fixed delay cannot identify the same frame for every live viewer. Test the following outcomes independently of the eventual method.

| Failure to rehearse | Expected experience |
|---|---|
| The host just announced delivery. Viewer A is 5 seconds behind and B is 25 seconds behind. | Before each viewer reaches the delivery cue, the accompanying story still says “ordered” or explicitly “alignment unknown.” Never show the result early merely because the experiment has moved ahead. |
| The game pauses but the host keeps talking. A viewer separately pauses playback. | The game clock stays fixed. The paused viewer should not inherit the latest city figures. Reconfirm the story point when playback resumes, including jumps back to live. |
| A viewer switches branches while the host stays in the fixed case. | The selected branch remains visibly distinct. For an intentional comparison, disclose which events may reveal later outcomes. Never join two day-two records by clock alone. |
| Data arrive late or the camera disappears. | Keep the last confirmed point with its age and source, or mark it unavailable. Separate a verified payment from a missing receipt. Do not invent a replacement view. |
| The stream ends, restarts or a replay is unavailable. | Show “offline” with the last verified city time and a permitted recap. On return, identify the new session and first confirmed point. Preserve the gap and count the same event only once. |

If alignment cannot be established, disclose it and stop advancing the associated figures. A private trial can use two readers with offset copies of the running order. That tests the rule for handling uncertainty. It cannot establish actual Twitch latency.

## How to earn a continuity claim

| Stage | Exercise and evidence |
|---|---|
| **Private desktop trial** · [#8](https://github.com/ericksoa/political-economy/issues/8) and [#21](https://github.com/ericksoa/political-economy/issues/21) | After approval, the owner plays and narrates locally. Repeat the same save, route, settings and game interval with and without local capture in at least three matched pairs. Alternate order. Compare frame times including p95, simulated minutes per wall minute, CPU/GPU load, video memory, dropped capture frames and audio drift. Set tolerances before the trial. Record whether the game changed course between repeats. |
| **Private recovery drill** | Rehearse an interruption in the middle of a delivery, a lost picture, a stale timeline, a restart in the wrong branch and a fake notification. Check the first correct moment after recovery. Fail for leaked private content, repeated payment, an unlabeled gap or a plausible but incorrect branch. |
| **Connected test only after separate approval** | [Twitch Inspector](https://inspector.twitch.tv/) can help diagnose bandwidth. The [broadcast guide](https://dev.twitch.tv/docs/video-broadcast/) describes a test that disables live viewing. It still sends material to Twitch and does not test two actual viewers. A real viewing test needs an explicit release decision and applicable rights. Measure dropped frames, delay at different viewers, playback stalls, time to a correct picture and time to matching data separately. |
| **Sustained coverage** · [#22](https://github.com/ericksoa/political-economy/issues/22) | Prove a short hosted episode first, then a longer hosted session, a planned handoff, an unexpected outage and a session rollover. Verify the current platform session limit before scheduling. Rehearse a stop well before that limit and a fresh opening cue. Measure available minutes divided by scheduled minutes, longest gap and minutes of correctly matched data. Count time without a host or moderation plan explicitly. |

**Which limit applies?** A [2022 developer-forum reply](https://discuss.dev.twitch.com/t/37157/2) reported a cutoff near 48 hours and a [2021 discussion](https://discuss.dev.twitch.com/t/30275/7) reported a 90-second reconnect window with protection enabled. Neither number was verified as a current Twitch limit. Confirm the applicable [broadcast duration](https://help.twitch.tv/s/article/broadcasting-guidelines?language=en_US), [disconnect behavior](https://help.twitch.tv/s/article/Disconnect-Protection?language=en_US) and [archive availability](https://help.twitch.tv/s/article/video-on-demand?language=en_US) independently before an approved connected trial. For the private drill, simulate a brief interruption and a complete session expiry regardless of those values.

**Continuity test.** In a hypothetical one-hour slot with a two-minute outage and three additional minutes of stale data, viewers had 58/60 minutes of picture (96.7%) but only 55/60 minutes of aligned evidence (91.7%). The game could have continued through all 60 minutes. Retain separate measurements across session boundaries.

Continuous coverage is a target. A city can have a continuous history through a broadcast break. Report separately how long the game ran, how long viewers had a picture and how long that picture had verified accompanying evidence. Do not assume a replay is available or that automatic recovery lasts indefinitely.

## What remains outside the first broadcast

The [rights and privacy review](clearance.md) comes before any new use. Keep the host's original commentary, voluntary camera choices and factual corrections central. Later options include a human-reviewed news brief, coverage of a verified fictional election, moderated suggestions for a future episode and automated direction. Each needs its own decision and evidence. In particular, automatic input into a Steam game raises a separate question from displaying someone's play.

Audience requests cannot become live policy changes or resident actions. Compare no viewers, a busy audience, rapid household switching and simulated chat requests under the [observer test](first-demo.md#does-the-observation-itself-change-the-result). Check for unexpected agent calls, changed decision opportunities and missed deadlines. Even a person playing can be influenced by chat. If the host changes a gameplay choice in response to viewers, disclose that intervention and exclude the segment from claims about an unchanged experiment.
