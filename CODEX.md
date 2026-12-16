# Project Midnight | Development instructions

Read this file and the [phase ledger in Plan.md](Plan.md#7-phase-ledger) before starting a task. Follow the user's latest scope. Keep these instructions current when a project decision changes. Record the active phase and test evidence in Plan.md so there is one progress record.

**Project root** — `D:\Project Midnight`

**Budget rule** — $0 across all phases. Use only free tools, plugins, assets, audio and services. Verify licence eligibility, attribution and distribution terms before adoption. Exclude paid upgrades, trials that expire, and services that can charge for overages. If a free option falls short, seek a free alternative or build the feature locally.

**Storage rule** — All project downloads, new tools, installations, assets, working files, configurable caches and outputs belong on D:. On 14 December 2026 the user allowed only small incidental system records such as licences, settings and logs on C:. No installers, new apps, SDKs, asset packs, large logs or staging there.

**Delivery rule** — Work phase by phase. Planning does not authorize installation, coding, project generation or publishing.

**Game direction** — One original night-time harbour city, many routes on shared streets, a complete offline game first and optional multiplayer later.

## 1. Working agreement

1. Check the current directory and inspect existing work, applicable instructions, the phase ledger and version-control status if present. Preserve local edits and existing project settings.
2. Identify the requested phase, its smallest useful deliverable and its exit test. Check only dependencies needed for that work. If a later feature is requested, identify prerequisites and keep the work within the requested scope.
3. Keep the game runnable at checkpoints. Prefer one playable path from input to result over several disconnected systems. Make a change, test it and record evidence. Do not mix unrelated refactors or speculative packages into a phase.
4. Separate agreed requirements, proposed defaults and measurements. Windows, URP, controls, car counts, routes and performance figures remain planning choices until confirmed or tested.
5. At a phase boundary, report what changed, how to run it, what passed, what could not be tested, storage remaining and the next decision. Stop at the requested boundary unless the user has asked to continue across phases.
6. Never present a design, code review, editor run or scripted simulation as proof that a packaged game works. Mark missing manual tests as pending. Use actual play feedback for handling, difficulty and readability.
7. Keep the work local. Do not publish builds, push to a remote or upload assets without the user's direction. Never commit secrets, account data, personal saves or editor credentials.

## 2. D: storage protocol

At planning time D: had approximately **98.5 GiB free**. Measure it again before each substantial operation. Use `Tools\Phase1.ps1` for project launches so its child processes inherit D: working paths. It does not redirect independent Hub launches, Windows-managed package installations or all driver caches. Keep GI baking off until the editor's GI cache is confirmed on D:.

### Directory conventions

All entries below are relative to `D:\Project Midnight`. Create them only when needed. Keep big non-project files outside `Game\Assets`. Quote paths containing spaces.

| Location | Purpose | Tracking |
| --- | --- | --- |
| `Game\` | Unity project and its project-local generated data | Track source, content, metadata, package pins and settings |
| `SourceArt\` | Authored editable originals and necessary source files | Select deliberately, include provenance and a backup plan |
| `Music and Audio\` | User-supplied music originals, listed in Plan.md | Preserve filenames and originals. Verify rights before sharing or distributing. |
| `LocalOnly\Downloads\` | Installers, archives and downloaded source packs | Exclude from version control |
| `LocalOnly\Tools\` | New tools, Unity editors and required modules | Exclude |
| `LocalOnly\Temp\` | Per-process temporary and extraction space | Exclude |
| `LocalOnly\Cache\` | Separate UPM, Asset Store, GI, SDK and other caches | Exclude |
| `LocalOnly\Builds\` | Development, candidate and packaged builds | Exclude |
| `LocalOnly\QA\` | Logs, profiler captures, test results, isolated saves and extraction tests | Exclude |
| `LocalOnly\Backups\` | Limited rollback copies before risky migrations | Exclude and protect from cleanup |

If a tool needs a short install path or shared tools directory, use a verified writable D: location outside the imported Unity tree. Respect filesystem access limits. A same-drive rollback copy does not protect against drive failure.

### Before fetching, installing, importing or building

- [ ] Recheck D: free space. Estimate peak use from the download, extracted copy, installed data, generated imports, caches, build staging and prior version retained for rollback. Count simultaneous copies. Account for existing allocations only once.
- [ ] Keep a proposed **15 GiB free reserve on D:** after peak usage. This is a planning guardrail that can be revised with measurements. C: is never overflow space. If space is tight, reduce the operation, use smaller assets or defer optional modules.
- [ ] Verify source, compatibility, licence and destination. Use the smallest supported toolchain. Download explicitly to D: and check the output path before extraction. Do not use the default Downloads folder or a tool's silent default install path.
- [ ] Use per-process `TEMP` and `TMP` on D: for this project's child processes where supported. Verify tool-specific staging as well. Existing running processes may keep previous settings. Avoid changing global Windows paths, moving user profiles or creating system-wide redirects.
- [ ] Check the installer itself, updater, optional components, IDE workloads, SDKs, caches and logs. If a tool requires a C: download, installation, staging directory or large cache, stop that operation and seek a D:-compatible path. Report any unavoidable system writes before proceeding. Never imply Windows or third-party software is guaranteed to make zero system writes.
- [ ] After the operation, verify the actual destination and free-space change. Record unexpected writes and pause further downloads if a tool ignored its settings. Do not delete existing programs, personal files or unrelated caches to free space.

### Unity-specific checks for P1

1. Check the Hub executable installation separately from the editor. Verify both **Installs location** and **Downloads location** before acquiring an editor or module. Inspect Hub updates and companion tooling too. [Unity Hub settings](https://docs.unity.com/en-us/hub/settings)
2. Configure Package Manager's global cache under `LocalOnly\Cache\UPM` with the supported preference or `UPM_CACHE_ROOT`. Verify the path as seen by the editor before package resolution. [Unity global cache configuration](https://docs.unity3d.com/6000.0/Documentation/Manual/upm-config-cache.html)
3. Handle Asset Store package downloads separately under `LocalOnly\Cache\AssetStore`. Check the selected version's preference or `ASSETSTORE_CACHE_PATH` before downloading any pack. [Unity asset package cache configuration](https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/package-manager-caches/upm-config-cache-as)
4. Confirm the selected editor's GI cache location, logs, build staging, shader caches and external package tools before use. Point configurable paths to D:. Do a small controlled import and inspect storage before opening a large sample or baking lights.
5. Keep the root of the editor project at `D:\Project Midnight\Game`. Put playtest saves, screenshots, reports and packaged build output on D:. Use an injectable test profile path. Never ship a hard-coded developer drive or username in the game.
6. Record the working editor patch, packages, build target, effective paths and storage measurements in the P1 ledger entry. Documentation links are starting points. Verify them against the chosen editor version.

### Initial space allocation for planning

| Use | Proposed working allowance |
| --- | ---: |
| Editor, modules and new tools | 20 GiB |
| Download and extraction overlap | 10 GiB |
| Authored content, repository and imports kept as source | 12 GiB |
| Unity Library, generated files, lighting and package caches | 20 GiB |
| Builds, QA and rollback | 10 GiB |
| **Total proposed peak use** | **72 GiB** |

At the P0 snapshot this leaves about 26.5 GiB, including the reserve. These are allowances, not measured installer sizes. Reforecast after P1 and P4. Avoid large demonstration projects, duplicate high-resolution packs and unneeded platform modules. Inspect size growth by folder before proposing cleanup. Confirm ownership, recoverability and scope before removing anything.

## 3. Unity project conventions

- Use a single project rooted at `Game\`. Preserve Unity `.meta` files and stable GUIDs. Move assets with their metadata. Prefer visible metadata and text serialization for authored scenes and prefabs.
- When version control begins, place exclusions at the repository root before staging. Include Plan.md, CODEX.md, `Game/Assets` with metadata, `Game/Packages/manifest.json`, `Game/Packages/packages-lock.json` and `Game/ProjectSettings`. Preserve any intentional embedded packages.
- Exclude `LocalOnly/`, `Game/Library/`, `Game/Temp/`, `Game/Logs/`, `Game/obj/`, `Game/UserSettings/`, generated IDE files, captures and player outputs. Check staged changes before committing. Decide on large-file handling before adding large binaries.
- Keep project-owned code and content beneath `Game/Assets/Midnight`. Separate runtime, editor tooling and tests. Keep vendor imports isolated. Introduce assembly boundaries when they solve a dependency or test problem.
- Use metres, seconds and consistent physical units internally. Display km/h by default. Sample controls independently of physics. Keep physics in the fixed step and visual smoothing in presentation.
- Prefer small components with clear ownership. Avoid global mutable state, per-frame scene searches and per-frame allocations in driving, AI and HUD loops. Profile before heavy optimisation.
- Give tunable values unit labels, defaults and sensible ranges. Validate data before play. Keep authored defaults separate from current race state and player saves. Use durable IDs independent of filenames and display labels.
- Track source, author, licence, attribution, permitted redistribution and modifications for third-party assets. Keep original car shapes, city layout, crew names, signage and branding. References guide the mood. Never import ripped models, maps, interfaces or soundtracks.

## 4. Gameplay boundaries to protect

Use the supplied soundtrack first. The user permits creating or downloading supplemental music and sound effects when needed. Follow the D: storage rules and use original or suitably licensed audio. Keep edits and converted files separate from the originals. Document the source and permission for game distribution before including a track in a shared build.

| System | Rule to preserve |
| --- | --- |
| City | One physical street network. Navigation, AI and races use shared links. Routes store ordered references. Keep level and direction explicit at overpasses. |
| Driving | Human and AI drivers provide the same command shape. A vehicle must work without an input device, HUD or network connection. |
| Racing | The session owns the clock, gate order, standings and result. Finish once per attempt. Remove race-only objects on every exit path. |
| Progression | The garage changes validated parts and currency in one save operation. Quick race cannot grant career money. Use backups, schema versions and migration tests. |
| Offline play | Boot, complete the career, save and resume disconnected. No required account, analytics, cloud persistence, remote content fetch or multiplayer SDK. |
| Future multiplayer | Separate command sources, IDs, simulation, results and visual effects. Keep network work out of the offline phases. Never promise multiplayer will require no redesign. |

## 5. Evidence and handoff

For each change, run the smallest relevant check first and then the phase gate. Keep actual commands or reproducible editor steps in the ledger once the tooling exists. Save bulky test artifacts under `LocalOnly\QA\`.

- **Data and rules** — Test invalid definitions, race order, wrong-way crossings, stacked roads, duplicate payouts, unlocks and save migration in Edit Mode where appropriate.
- **Live game** — Test steering, lap timing, AI, reset, scene transitions, abort, retry, save and return in Play Mode. Drive every changed route and check affected shared streets.
- **Player builds** — Verify the requested milestone in a standalone build. Test without the editor or internet where required. Use a disposable profile when deliberately breaking a save.
- **Performance** — Record build ID, GPU, resolution, preset, route, pack size, frame-time percentiles, memory, disk use and test duration. Compare like with like.
- **Failures** — Capture expected versus observed behaviour and steps to reproduce. Correct the fault and rerun the failing check. Keep unresolved issues visible.

Use this compact format when updating the matching phase in Plan.md.

~~~text
Date / phase / build
Scope and decisions
Files or systems changed
How to reproduce or play
Checks passed / failed / untested
D: free before and after / unexpected storage use
Known issues and recovery point
Next step or player decision
~~~

**For the next session** — Read the P6 evidence in Plan.md. The current Windows package and extracted player are in `LocalOnly/Builds/MidnightCareer-20261216-131234-408` and the matching ZIP. The P5 MidnightCity preview is retained. Use Enter for Garage Quay and Career, M for Quick race and H for the handling lab.

Use Unity 6000.3.30f1 on D: with `Tools/Phase1.ps1`. City checks the campaign, save recovery and all routes with rivals. Fleet measures the three stock cars. Preview builds, packages, extracts and launches a fresh local Windows player. Keep `R01` through `R12` in order and preserve the car and part indices used by PM3 saves. Use Midnight > City > Route editor to append quick races. Human handling, balance, controller, sound and disconnected playthrough checks remain open. Start P7 when requested.
