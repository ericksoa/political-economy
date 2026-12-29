# Civic Observer on a live city

**28 December 2026 · Windows 11 · RTX 5090 · Cities: Skylines II 1.7.0f1 · Steam build 26983845**

The [resident panel](../mod/CivicObserver/README.md) can keep a selected resident visible while the game's selection changes. We followed a shopper from a vehicle onto the street, saw an occupied workplace and caught a household replenishing goods. The evidence stops short of a complete worker commute or a verified buyer–seller transaction.

## Starting city and method

**Civic Observer Lab** is an independent local save of an existing populated city on Emerald Estuary. The lab starts in September 2026 at 11:07 with 8,200 residents, European theme and Easy mode. It retains the original simulation data and preview under separate save identifiers. Its package SHA-256 is `B63F2E2518E1C1D4BBBA2136F7818852B42A29D1C9BE317396D6609281B2A30D`. The city is a repeatable starting point. The game did not expose a controlled seed for the replays.

The save lists DragonGate, LeisureVenues, MediterraneanHeritage, ModernArchitecture, UrbanPromenades, BridgesAndPorts, ParkAdventures, SanFranciscoSet and DowntownMarketSet as prerequisites. The save lists no enabled mods. The final loader reported no active playset and loaded the local CivicObserver assembly. The game warns that running mods disables achievements.

The owner authorized remote computer use for the trial. Separate temporary controls operated the normal UI and recorded only the game window. The mod itself only read state and drew the panel. The private, silent captures sample four frames per real second, with no generated scenes. The game used a 5120 × 2880 window, downsampled to 1600 × 900 for timing. No live AI, policy intervention, concurrent clients or stream ran in this test. See [usage boundaries](clearance.md) for outstanding questions about other activities. This trial establishes no publisher or platform clearance.

## What the game showed

| Observation | Evidence | Limit |
| --- | --- | --- |
| Worker at home | At 312 Ashridge Street the game listed Rose Rosales, Preston, a household of two, monthly income 2,390 and rent 52. Rose's day job was City Fire House. The panel agreed on the shared values and showed the same building for home and location. | A household's income cannot be assigned to one earner. Both employer figures were unknown for the fire house. |
| Selection and reload | With Rose pinned, selecting Preston kept Rose displayed. Releasing the pin showed Preston and Modern Community College. The strip cleared on reload. We found Rose again by address, name, family and workplace. Two loads showed `#380847.1` and `#381457.3`. | Treat IDs as local to a loaded city, even when a later load happens to reuse a number. |
| Trip | At 11:35 the pinned shopper Johnny Ortega `#429721.1` stayed associated with household `#382508.1`. Vehicle `#321684.1` was visible on frame 239 of the Journey recording. Location and position read Unknown on frames 240–242. On frame 243 the avatar `#299123.1` was on the map. Later the game showed him walking and at 13:42 it said Going home. | The samples bracket a location gap. They do not show the exact transfer instant or uninterrupted trip purpose. Johnny was a student. |
| Work and retirement | Whitney Higgins appeared as Working at the Water Treatment Plant. For Julia Morrison at 13:19 the game named Slee Peas. The panel showed household income 2,030, rent 49 and employer payroll 32,100 and profit 14,209. Yasmine Yates showed Retired in the game and no worker or student record in the panel. | Company figures are raw totals. Their accounting period and an employee's individual wages are unverified. No worker record alone cannot establish retirement. |
| Changing occupation | Andrew Piper `#426745.1` appeared as a night worker at Grind a Rock and later as a high-school student shopping by vehicle. The same person and household IDs were visible in both samples. | These are separate observations. Neither the moment of the change nor its cause was recorded. |

### The Carter household at 16:16

Two consecutive recorded frames in the faster exploratory run caught a simultaneous difference in household money and goods. Devin Carter `#415613.1` was pinned at home. The household had two members. The game displayed no trip for Devin in these samples.

| EveningA frame, zero-based | Capture time | Simulation frame | Household money | Goods | Income | Rent |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 381 | 95.252 s | 28563168 | 3,015 | 0 | 3,250 | 46 |
| 382 | 95.503 s | 28563224 | 2,315 | 700 | 3,250 | 46 |

Money decreased by 700 while the raw resource count increased by 700. The panel samples roughly twice per real second. The two pictures span 56 simulation frames. They cannot determine the buyer, channel, unit price, seller, payment recipient or transaction time. The prior-day shopping field already read 700 before this change. It provides no confirmation of a new sale.

Devin was an evening worker. A later check at 19:32 still showed him at home. Seeing a shift assignment alone does not tell us when someone travels.

The [transaction follow-up](transaction-attribution.md) compares the native household cost with six changes in the original recording and identifies what evidence is missing on the seller side.

## Repeated timing

For each run load the same lab save, leave the camera at the starting roundabout, select Rose and run at the first speed setting. Start timing on the first visible **11:16** frame and stop on the first **11:21** frame. Both are readings of the native game clock. Subtract the recorder's elapsed milliseconds at those frames. Count frames from zero. The original four-way comparison starts one second before the matched interval. Each quadrant comes from a different run.

| Run | Start → stop frame | Start → stop ms | Real seconds |
| --- | ---: | ---: | ---: |
| Control A, mod absent | 17 → 161 | 4,258 → 40,250 | 35.992 |
| Control B, mod absent | 124 → 266 | 31,000 → 66,503 | 35.503 |
| Observer A, Rose pinned | 128 → 269 | 32,003 → 67,261 | 35.258 |
| Observer B, Rose pinned | 157 → 298 | 39,261 → 74,506 | 35.245 |
| Building ID revision | 169 → 310 | 42,262 → 77,512 | 35.250 |
| Final installed build | 234 → 376 | 58,513 → 94,001 | 35.488 |

The controls differed by 0.489 s, and the first two observer runs differed by 0.013 s. The final run was 0.015 s shorter than Control B, well inside the 0.25 s capture interval. Control A included an autosave. These are recorder timestamps, with much less precision in identifying the exact instant the clock changed. We saw no obvious slowdown. Two controls, fixed run order and this short interval cannot establish a speedup, equivalence, route determinism or sustained performance. The exploratory trips at faster game speed were excluded.

## Build and recovery

| Windows build | Synthetic checks | SHA-256 of the local DLL |
| --- | ---: | --- |
| Initial, used for the first trip | 26 | `5BB1A8DE2539E1E2D2AC1D3383B58775E70FC845D525C4BF60BC0F7E8CAFEDB9` |
| Building ID and gap wording | 31 | `4A5DF1BB0C50686CFEBD4B812420DDEFCD7165C1C7B37FCED9D31A094EFDA031` |
| Shorter employer labels, width check and separate balance wording | 32 | `AAE09322940F97C3A2B25620CC13464C0CBFFAD0E04379EF37E9BAEC1B6F1433` |

Long site labels now show the entity ID first. The panel distinguishes a missing location from reacquisition and separates a balance update from a change of household, workplace, school, location or purpose. The first two builds could show “No change observed yet” above a real balance change. On the final build the panel showed a household balance change of +74 alongside the more precise status. Pin and release were repeated on this build. The shorter employer label exposed the complete reference for Julia. A separate test also revealed that a click through the panel could select scenery. Use the normal selection tool while observing. The gap wording has synthetic coverage. The parking sequence was recorded on the first build.

The test autosave rotated out one original autosave. We moved the trial autosave aside and restored the original from the backup made before the test. SHA-256 comparisons against the backup covered both original autosaves and their companion IDs. The lab package remained unchanged. After leaving the city without saving, we restored autosave and verified that the game settings still showed five minutes and two slots after exit. The game captures, recovery files and local mod binary remain private and outside Git.

## What remains open

[Issue 8](https://github.com/ericksoa/political-economy/issues/8) still needs one identifiable employee at home, in transit in a vehicle and at the workplace, with an equivalent game-only comparison. Keep the actual trip separate from evidence about different people at home and work. A future settlement test must identify the counterpart and reconcile both sides of the event. Observation alone cannot show whether a simulated agent caused anything.
