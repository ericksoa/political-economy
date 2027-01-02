# From a recorded choice to one live action

[Crossing Paths](studies/2027-01-02-crossing-paths.md) keeps two kinds of evidence. A recorded exchange shows what two model participants agreed to do and how their fictional accounts settled. A separate lab command can ask Cities II for a trip or move four credits between two live household accounts. The story does not need either command to play. Neither action updates the archived simulation.

Use the original disposable **Civic Observer Lab** only. Keep autosave off, leave other experiments stopped, and exit without saving. Restore the previous autosave setting after the session. A suppressed trip, a failed route or an unreadable balance is an outcome worth preserving. Never retry a payment based on missing evidence.

## Choose a scene on Windows

The [second-month results](studies/2027-01-02-open-doors.md) describe the tested setup. The optional [Live Actions picker](../mod/CivicObserver/Launcher/LiveActions.cs) can make the requests below for you. Build it from the mod directory with the same compiler as the viewer.

```bat
csc /nologo /langversion:5 /warnaserror+ /out:LiveActions.exe MonthStory.cs VisitPlan.cs Launcher\LiveActions.cs
LiveActions.exe --test
```

Open the complete recording in the paused lab with autosave off and stop playback. Run the picker, type `LIST`, and enter an eligible event number to preview it. Check the named participants, type of action and location. Only the exact confirmation printed by the picker can submit it. Leave the story paused. Resume the city for a trip. Keep it paused for a cash transfer. Run with `--list` to check eligibility without selecting an action. Exit without saving and restore autosave.

## Prepare a private run

1. Verify the continuation, including its account snapshots, before producing the full recorded timeline and the optional `visits.tsv` with the [story exporter](../research/crossing_paths/story.py). Keep the source records, names, recordings and generated files private.
2. Follow the [viewer instructions](../mod/CivicObserver/README.md#crossing-paths) to bind the cast and recordings. Use the session token issued by this particular game load. Rebinding requires a unique match for every cast member.
3. Pause both the city and **Full timeline**. The lab action reader requires this full timeline. Any camera may be used. Camera selection has no authority to start an action.
4. Write one UTF-8 line to a temporary file in `%LOCALAPPDATA%\CivicObserver\CrossingPaths` and rename it to `visit.request` when complete. Supply the current session token followed by a space and one command. Wait for the request to disappear and for the matching result in `visit.status` before sending another. Avoid replacing a pending request.

The tab-separated manifest uses this header.

```text
session	event	day	host	guest	cue
```

An event identifies the accepted exchange in the recorded story. Cue is the one-based row in the full timeline, excluding its header. The two slots must be different adults, in different households and different buildings. `host` identifies the destination and `guest` identifies the person traveling or paying. For project invitations, the host initiated the offer. For outbound gifts, the guest initiated it. The [matcher](../mod/CivicObserver/VisitPlan.cs) checks the day, direction, chapter, kind of outcome, wording and linked names. A message alone is not a settlement cue. Use only the original audited files. These local checks do not authenticate a rewritten recording.

| Command after the session token | Result |
| --- | --- |
| `LIST` | Produces `visit-options.tsv` with the current eligibility, identities and matching cue per event. No writes to city accounts or trips. |
| `WATCH EVENT` | Observe the matching guest and building without submitting a request. Useful as a baseline. |
| `GO EVENT` | Queue one leisure trip for a project invitation or a voluntary dinner offer. Requires both residents at their respective homes and available. This is a reenactment to the host’s building. |
| `CANCEL` | Remove only the still-unconsumed single matching entry at the submission frame, before the simulation advances. This does not rearm the event. |
| `GIFT EVENT` | Transfer exactly four credits between the linked native household accounts for a matching accepted cash gift. No route is requested. |
| `END` | Clear the result or close a control observation. It cannot undo a payment or recall a trip already taken by the game. |

Use the viewer’s separate `command.request` to select `CUE ROW` and, if useful, `CAMERA GUEST` and `HIDE`. Both the story and the city should still be paused when requesting an action. For a trip, resume only the city after the command succeeds. Keep the story on the same cue while observing. A changed roster, timeline, lab gate or game load stops observation. Stopping observation does not withdraw a request already submitted.

## What counts as evidence?

The [bridge](../mod/CivicObserver/VisitBridge.cs) rejects an occupied queue or an already traveling guest. For an eligible trip it adds a single public `TripNeeded` entry with the host building as target and reads it back. The engine remains responsible for accepting or dropping the request, pathfinding, spawning, transport and arrival. The mod does not move a transform, assign a location or set a successful path.

The [evidence checks](../mod/CivicObserver/VisitEvidence.cs) distinguish the queue disappearing from observed departure. To credit an arrival to the run, require target linkage, a visible linked traveler with at least two units of observed displacement, departure, and subsequent presence at the host building without a recorded diversion or route failure. Check the trace for transitions and sampling gaps. A host at the same building is a separate observation. It says nothing about the room they entered or whether the residents spoke, shared dinner or worked together. A visit linked to dinner does not transfer native food. The household resource balance is an aggregate with [no verified meal conversion](transaction-attribution.md).

Cash gifts use [paired account readback](../mod/CivicObserver/BalancedTransfer.cs). The donor must retain at least 100 plus nonnegative rent and the previous shopping amount. The bridge requires two unambiguous accounts without an active purchase, confirms the exact debit and credit, and will not resubmit the same event in that loaded world. A transfer is mod-initiated. No native AI decision or independently generated transaction is implied. The mapping from a four-credit story gift to four game cash units is an experimental convention.

Check the private `visit-*.tsv` or `gift-*.tsv` alongside the on-screen status. The [synthetic tests](../mod/CivicObserver/VisitChecks.cs) exercise malformed requests, role order, missing targets, absent movement, control observations, diversions and the distinction between arrival and co-presence. They cannot establish that a particular game build will execute the requested journey.
