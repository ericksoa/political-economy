# Civic Observer

A private resident experiment for Cities: Skylines II. The source is original and references the installed game. Observation is the default. A separate one-shot choice can temporarily hold a single shopping request in Civic Observer Lab.

## Using the panel

Start the game with local code mods enabled. The game warns that mods disable achievements. Choose **Load Game → Civic Observer Lab** on the test PC. This is a separate 8,200-resident copy. Look for **Civic Observer** near the upper right. It starts as a narrow strip. Pause and select the apartment building at **312 Ashridge Street** to the right of the roundabout, then **Rosales → Rose**. An active resident avatar can also resolve to the citizen behind it. A selected vehicle alone does not identify a passenger.

- **Pin** keeps the selected citizen in view while you inspect something else. **Release** returns to the game's current selection. Neither action controls the camera.
- Drag the title to move the panel. **Hide** collapses the details and **Show** restores them.
- Use the normal selection tool. A click on the overlay can also select a map object underneath. Check the native selection after release, especially if the strip collapses. Keep construction and demolition tools inactive while using the panel.
- The resident and movement rows sample at roughly half-second intervals during game UI updates. They show a recent location, purpose, household or work change separately from a money change. Brief events may be missed. The position is that of the available actor, vehicle or building.
- A city transition or invalid resident clears tracking. A name lookup can fall back to the game entity index and version. **Unknown** means the field was unavailable. **Unavailable** indicates the reader could not safely complete the sample. The mod has no file logger or permanent resident storage.

## Reading household purchases

Pin one household member and let time advance. The bottom section checks the selected household and its roster immediately around `ResourceBuyerSystem` on the game’s 16-frame schedule for 1.7.0f1. It inspects the linked counterparty’s resource buffer when available. **Paired checks** counts comparisons, including uneventful ones. No purchase count is inferred. The lower timestamp belongs to the retained observation. The upper rows continue to update.

- **Record on** names the entity carrying the purchase record. Another member can be shopping. A record on the household alone leaves the individual unknown. The online flag only indicates the presence of the game marker.
- **Seller** comes from a purchase record. **Possible seller** comes from the destination on a request. Cash and stock at a possible destination are provisional. A request does not establish a sale.
- **Item / amount** reports the game’s resource and raw amount. Household resources and the shopping total are different measures. Read the household debit and seller credit directly from their own rows. A question mark indicates a missing reading.
- **Cash matches / request only** means equal and opposite net cash changes around a request, without a direct purchase record. The last line shows the shopping increment minus the debit, then the stock reduction minus the recorded amount. A zero cash residual cannot resolve a quantity discrepancy.
- **Record, cash and stock agree** requires a single observed purchase record, stable identities, a household debit matched by a seller credit and the daily shopping increment, a seller stock reduction matching the specified amount and a positive household resource change. Even this is an agreement of net changes within one update. It cannot exclude hidden offsetting transactions.
- **Unresolved** preserves discrepancies such as simultaneous records, a day change, missing balances or an unexplained cash difference. **Unlinked household change** means a resource or shopping increase without a record linking it to a seller.

Changing the selected person while unpinned, changing households or reloading clears the result. See the [transaction evidence](../../docs/transaction-attribution.md) for what the original footage establishes and how to interpret a fresh run.

## One shopping decision in the lab

The [buy-or-defer experiment](../../docs/buy-or-defer.md) is limited to the original lab save IDs and city name. Disable autosave for the disposable trial, pause at the starting view, select **312 Ashridge Street → Martin → Todd** and pin him. Check the household before choosing. The controls remain locked outside this lab. **Do not save the trial.** After exiting to the menu, restore the original autosave settings.

- **Unchanged** observes the next eligible request. **Allow next** registers an explicit choice to let the game continue. Neither writes game state.
- **Defer once** sets the pending flag on a single ready route before the buying update. It clears only that flag afterward, checks the result and lets the game decide whether to retry. It does not alter accounts, inventory, prices or spending totals.
- **Cancel** returns to observation before the decision triggers. Unpinning or loading a city discards the decision. Use a fresh load for each comparison.

The lab lines retain the first eligible buying update and the next update, 16 simulation frames later. Each row shows the changes in household cash, target cash, stock and shopping. A question mark means the field was unavailable, for example when no target remained on the second update. Check the release confirmation and both rows before interpreting a delay. If release is unverified, discard the run and reload the original lab. In the first private trial Codex relayed the model answer through the buttons while paused.

## Household autonomy prototype

**Current status.** The [model comparison](../../docs/agency-results.md) yielded no eligible model. The compiled prototype leaves the automatic control disabled. The prior one-shot version remains installed on the game PC. The following describes the code path awaiting live validation.

The session requires a single paused opt-in in the lab. A synthetic disposition is derived from each adult’s in-game random value and birth day. Each has separate patience, loss sensitivity, social concern and novelty scores. Resource pressure, income, rent, student and worker records, younger household members, health and the most recent outcome affect two current motives. These are fictional proxies. See the [life-course note](../../docs/life-course.md).

When supplies are low, the client can send the numeric facts and synthetic description asynchronously to Ollama at `127.0.0.1:11434`. The client disables proxies and redirects, bounds the response and accepts a short reason with only allow or defer. No name, game ID, address, model tool or command is sent. An empty model selection prevents a request. The server must be independently started for any future approved trial.

An answer must arrive within 20 seconds and be observed before the buying update. It expires after one game hour or a material change in circumstances. Only an adult’s own answer can apply to that adult’s request. The game retains control without a usable answer. A roster change or reload ends the session. The prototype tracks the original and retry updates separately. A second opportunity requires that the prior request has disappeared and the ten-minute follow-up has passed. At that follow-up, the counterparty’s net balance may include unrelated flows. No more than two opportunities are permitted.

## Build and local installation

Run [Build.cmd](Build.cmd) in this directory on the Windows game PC, passing the folder that contains `Cities2.exe`. For example, a Steam library on drive D uses the following command.

```bat
.\Build.cmd "D:\SteamLibrary\steamapps\common\Cities Skylines II"
```

The build uses the Windows .NET Framework C# compiler and the game's own managed references. It runs [the observation checks](Checks.cs) first and compiles only the mod sources into `out\CivicObserver.dll`. The legacy compiler cannot consume the unmanaged constraints on some Unity generic methods directly. [ComponentReads.cs](ComponentReads.cs) resolves the exact public entity overloads, caches the bindings per component type and requests read-only buffers. No community mod or additional runtime is required.

With the game closed, copy only that DLL into `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\CivicObserver\`. Keep a single copy in the game profile. To disable it, close the game and move the DLL outside the Mods folder. Rebuild and repeat checks after game updates.

The household prototype build passed 109 synthetic checks with compiler warnings treated as errors. The [first in-game trial](../../docs/resident-trial.md) covers pinning, a reload, a vehicle transfer, household and firm values, and repeated timings on the earlier build. [Issue 8](https://github.com/ericksoa/political-economy/issues/8) tracks the remaining worker commute test.

## Observation boundaries

| Surface | What to check | What it cannot prove |
|---|---|---|
| Identity | Label, entity index and version within the active city | A permanent ID across reloads |
| Household | Membership, household size, reported income, resources, rent and money when present | An individual paycheck or a rent payment |
| Work | Worker shift, employer, workplace or school and available company statistics | A completed shift or individual wage |
| Movement | Travel purpose, current building, a resident with a matching citizen reference, or that resident’s vehicle | That every passenger is identifiable or an indoor position is visible |
| Time | Game clock and simulation frame for the sample | An exact transaction time between samples |

Read all economic values as raw game fields. A household balance can change through multiple activities. A company’s payroll belongs to the company as a whole. Missing records stay unknown. The absence of a worker record does not establish unemployment.

## Paired in-game test

Use an ordinary personal play session and a separate copy of a city. Leave the original save untouched. Record the game build, active mods, simulation speed and chosen time interval. The initial target is Steam build 26983845, game 1.7.0f1.

1. With the mod absent, choose a working resident, follow a trip and note the home, workplace and clock the game itself shows. Repeat the same interval from the same starting save. Note elapsed wall time and any changes across repeats.
2. With the mod installed, repeat with the observer visible. Compare the household, job and location against the game’s own panels. Record when the resident disappears indoors or a vehicle cannot be matched. A shop visit does not establish a sale.
3. Select a building, vehicle and another resident in turn. Verify that evidence from different residents never merges. Check a student or retiree for absent employment information.
4. Pause, resume, return to the menu and load the same city again. The previous selection must clear. Re-select by visible evidence. If the person cannot be identified reliably, record that limitation.
5. Compare the same in-game interval with and without the panel. Distinguish normal variation in routes or timing from any change in simulation throughput. Do not claim stability from one trip.

The mod does not send player inputs, move the camera or write saves. The optional loopback client is limited to the household session described above. For this private trial the owner separately authorized remote computer use and local recording. The recordings, game files and save stay outside this repository. See [the proposed intervention test](../../docs/city-and-scale.md#first-pc-trial-card) and [usage boundaries](../../docs/clearance.md).
