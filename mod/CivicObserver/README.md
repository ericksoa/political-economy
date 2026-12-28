# Civic Observer

A private resident observation experiment for Cities: Skylines II. The source is original and references the installed game. The objective is to inspect one manually selected citizen without changing the simulation.

## Using the panel

Start the game normally with local code mods enabled, then load a disposable city. Look for **Civic Observer** near the upper right. It starts as a narrow strip. Select a citizen through the game's own interface. An active resident avatar can also resolve to the citizen behind it. A selected vehicle alone does not identify a passenger.

- **Pin** keeps the selected citizen in view while you inspect something else. **Release** returns to the game's current selection. Neither action controls the camera.
- Drag the title to move the panel. **Hide** collapses the details and **Show** restores them.
- The panel samples at roughly half-second intervals during game UI updates. It shows a recent location, purpose, household or work change separately from a money change. Brief events may be missed. The position is that of the available actor, vehicle or building.
- A city transition or invalid resident clears tracking. A name lookup can fall back to the game entity index and version. **Unknown** means the field was unavailable. **Unavailable** indicates the reader could not safely complete the sample. The mod has no file logger, storage or network connection.

## Build and local installation

Run [Build.cmd](Build.cmd) in this directory on the Windows game PC, passing the folder that contains `Cities2.exe`. For example, a Steam library on drive D uses the following command.

```bat
.\Build.cmd "D:\SteamLibrary\steamapps\common\Cities Skylines II"
```

The build uses the Windows .NET Framework C# compiler and the game's own managed references. It runs [the observation checks](Checks.cs) first and compiles only the mod sources into `out\CivicObserver.dll`. The legacy compiler cannot consume the unmanaged constraints on some Unity generic methods directly. [ComponentReads.cs](ComponentReads.cs) resolves the exact public entity overloads, caches the bindings per component type and requests read-only buffers. No community mod or additional runtime is required.

With the game closed, copy only that DLL into `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\CivicObserver\`. Keep a single copy in the game profile. To disable it, close the game and move the DLL outside the Mods folder. Rebuild and repeat checks after game updates.

The first Windows build completed with warnings treated as errors. All 26 checks passed on synthetic samples. Inspection of the installed build confirmed the mod entry point, game system, Unity panel and matching public component signatures. That evidence does not establish that the game has loaded the mod, rendered the panel, or associated a moving resident with the right household. [Issue 8](https://github.com/ericksoa/political-economy/issues/8) tracks that test.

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

The owner operates the game. No camera automation, input injection, external services, resident exports, game binaries, saves or publication are part of this experiment. See [the resident trial](../../docs/city-and-scale.md#first-pc-trial-card) and [the game's usage boundaries](../../docs/clearance.md).
