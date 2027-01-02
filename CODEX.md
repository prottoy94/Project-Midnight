# Project Midnight | Development instructions

Read this file and the [phase ledger in Plan.md](Plan.md#7-phase-ledger) before starting a task. Follow the user's latest scope. Keep these instructions current when a project decision changes. Record the active phase and test evidence in Plan.md so there is one progress record.

**Project root** — `D:\Project Midnight`

**Budget rule** — $0 across all phases. Use only free tools, plugins, assets, audio and services. Verify licence eligibility, attribution and distribution terms before adoption. Exclude paid upgrades, trials that expire, and services that can charge for overages. If a free option falls short, seek a free alternative or build the feature locally.

**Storage rule** — All project downloads, new tools, installations, assets, working files, configurable caches and outputs belong on D:. On 14 December 2026 the user allowed only small incidental system records such as licences, settings and logs on C:. No installers, new apps, SDKs, asset packs, large logs or staging there.

**Delivery rule** — Work phase by phase. Planning does not authorize installation, coding, project generation or publishing.

**Game direction** — One original harbour city with selectable time of day, many routes on shared streets, a complete offline game first and optional multiplayer later.

Daylight.cs advances the solar clock and drives the directional light. Daylight.hlsl uses its single URP shadow map for surfaces and for scattering along the view. Keep sky and distant light sprites out of the map and cut-outs consistent across colour, depth and shadow passes. Run Weather -Views Daylight for the time and lighting comparison.

DriveConditions.cs is shared by Settings and Pause. Time and weather can each be automatic or fixed. The manual time uses minutes since midnight in preferences. Preserve the existing preset IDs and keep previews separate from the saved choices and the ongoing weather transition. Screens exercises the controls in both menus.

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
| `Music and Audio\` | User-supplied music originals, listed in Plan.md | Preserve the four originals. Their owner approved inclusion in the game on 16 December 2026. See Credits.md. |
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

**For the next session** — Read the P13, P12, P11c, P11b and P11 ledgers, the P9.8b ledger, the P10 ledger, the realism programme and the direction added after Lamplight in Plan.md. The current Windows preview is `LocalOnly/Builds/MidnightHighBeam-20261230-111920-301/Project Midnight/Midnight.exe` and its matching ZIP. The Six Keys package is the previous working preview. Older previews are kept as ZIPs. Enter opens the garage. Choose Free drive then Tab or LB for the city map. M opens Quick race. The Outer roads filter shows R13–R40 and Special rules shows R35–R40.

Use Unity 6000.3.30f1 on D: through `Tools/Phase1.ps1`. The runner verifies the original music before launching Unity. Test runs Edit Mode checks. Look builds and runs the scene, input, music, map and landmark checks. Screens photographs every interface screen at 1280 by 720 and 1920 by 1080 and fails if one comes out blank. Glance captures fixed views on both presets and measures them with the frame cap off. Run it before and after a visual change. Tour does the same along the Old Quarter, Glass Mile, Chinatown and the hill roads and photographs one plot of every kind. Outlook does the same for towers, the far skyline and street trees. Give any of them `-Player` to reuse a development build. Compare frame times only between runs taken alternately on the same day. A warm graphics chip slows every view by about a tenth. If a run refuses to start because the project is open, check for a running Unity editor or a leftover `Game/Temp/UnityLockfile` from a failed build. Close any development player that stopped responding before measuring frame times. Pass the resulting development executable with `-Player` to RoadChecks for all drivers and PresetChecks for Low and High. Night includes the tests, Look and both presets. For a single repeat add `-OnlyPreset Low` or `-OnlyPreset High` to PresetChecks. City checks the career, save recovery and rivals. CareerChecks uses an existing development player for the career and save checks alone. Fleet checks stock cars. Preview packages and launches an extracted Windows player with the credits and package notices.

The city's own traffic lives in five parts. TrafficRoads.cs draws lanes and turns from CityRoads, so a new road gets traffic without further work. TrafficFlow.cs decides where each vehicle drives. It uses no scene and no physics, so quick tests can run it. TrafficCar.cs moves the bodies, TrafficShapes.cs builds them and TrafficLights.cs draws lamps and shadows in one call. CityTraffic.cs joins them to the game. Traffic belongs to free drive only: every way into a race calls `Close`, and the first step back in free drive fills the streets. Older checks run without traffic. The Traffic action photographs the vehicles, blocks lanes, bumps cars and starts races out of traffic. Give each new district a row in `shares` of TrafficFlow.cs.

Race starts, meets and shops live in three parts. CityPlaces.cs is the one table of places, which the map, the signs and the streets read. A new race gets its start line from its first road without further work. CityStops.cs handles stopping, finds, race starts and the return to the street. StreetPlaces.cs builds what stands there and lays the arrows. All of it belongs to free drive, and a race hides it. Shops sell garage parts at garage prices through the garage's own save operation. The Places action drives a race from the street and back, visits every place and measures it. Its `-Views` are Return, Starts, Stops, Way, Pace and Cross.

Neon Cross and Glass Mile are scramble crossings. CrossingLayout.cs is the one table of their kerbs, striped crossings and the clock of the lights. The ground, the buildings, the traffic and the crowd all read it, so change a time or a kerb only there. CrowdWalk.cs decides where people walk and uses no scene. CityCrowd.cs draws them in free drive and keeps them on the pavement during a race. Nobody can be hit. New things on a corner must stay out of the road, also above it, and RoadChecks finds what does not. The Cross view of the Places action photographs both crossings, measures them with the frame cap off and drives through the crowd.

The Cyberpunk District stands on the sea south-west of the city. CyberLayout.cs is its plan and uses no scene, so change plots, skybridges and air lanes only there. CyberForms.cs holds the fourteen tower shapes, CyberDistrict.cs the dressing and CyberRoads.cs the streets. CyberMaterials.hlsl draws the walls by style number. Keep plain rows of windows out of it, because the user asked for buildings unlike the rest of the city. NeonAir draws holograms and air traffic. The walls below a junction must stay under the road where a road leaves. Outlook views that contain Neon photograph the district.

RaceRules.cs judges every race rule from the progress of the cars and uses no scene. An event names its rule in the field `rule` of CityEvents.json. StreetRivals.cs is the one table of rivals and speed cameras. Saves name them by `duel-` and `cam-` and their Id, so keep the Ids. A duel draws its route from the roads, so a new road joins in without further work. Rivals stay on the road when traffic is off. A race hides the cameras of free drive and shows its own. The Rivals action checks all of it, and its `-Views` are Lists, Cameras, Duels, Rules and Cruise. Add `-Pauses` to PresetChecks to learn what a slow picture waited for: read the lines `MIDNIGHT SLOW`. Car paint has a shader build of its own, `_CAR_PAINT`. Keep costly surface effects out of the build that draws walls and roads.

Garage.json is the one table of cars, parts and prices. Append cars, kinds of part and options at the end, because PM4 saves store their positions: up to sixteen kinds with up to sixteen options each, four bits apiece in one 64-bit build. All sixteen kinds are taken, so another kind needs a wider build and a new save version. GarageBook.cs holds the shelves, the option names for a car and `Blocked`, the rules for parts that depend on each other. Use `With`, `Level` and `Fits` instead of bit arithmetic. CarNewcomers.cs and CarKits.cs draw the newer bodies and the bolted parts, and `livery` and `carPaint` in CarMaterials.hlsl draw the paint. Downforce belongs to the splitter and the track wing only, so a stock car keeps 12.4667 s and 67.09 m.

Keep the PM3 and PM4 car and part indices and race IDs stable. Only the first twelve routes award career progress. Append Quick Race routes in Midnight > City > Route editor. Junction labels use every letter A–Z, the digits 1–9 and the Greek capitals Δ, Λ, Σ and Ψ. A further junction takes another Greek capital that looks like no Latin letter. Add it to SignFont.cs first. Every ID stays one character, because a road ID is its two junction labels side by side. Keep the original routes and street levels connected. Preserve `PlayerData/preferences.json` alongside the garage save.

The interface lives in Sign.cs, SignFont.cs and NightSign.shader. Screens call Sign between Begin and End and place marks on a 1280 by 720 sheet. Take colours from Sign and give each district the line colour in Sign.Lines. Add a letter to the table in SignFont.cs before using a new symbol. The interface draws after the picture is encoded for the screen, so its colours stay in sRGB. GarageStage.cs holds the camera view for each part. Escape and B step back one screen, and open the pause menu on the road.

CityTowers.cs plans and builds every tower that is not part of a rebuilt street, and TowerMaterials.hlsl draws its walls and windows from the bay and floor numbers in the mesh. Set `Skin` per building so neighbours differ. FarCity in NightDistrict.cs places the skyline and keeps clear of roads and districts. Foliage.cs draws the leaf sheet at start-up and grows each tree from a species, a size and a seed. Add a species there and never go back to solid leaf shapes.

Both presets draw depth first and reuse it (`depthPrimingMode` Forced in Forward.asset and ForwardHigh.asset, set by PrepareHighRenderer and checked by LightTests). New opaque shaders need a DepthOnly pass that cuts the same holes and moves the same vertices, or their surfaces vanish. Close the game only through `Farewell.Leave`. Unity's own shutdown can crash while it rewrites its pipeline cache, as the P9.5 ledger explains. Check whether that is still so after any Unity update.

CityWeather.cs holds the five kinds of weather as numbers and draws rain, halos, spray and beams with NightAir.shader. NightWeather.hlsl gives every surface its wetness and haze. Weather is picture and sound only, so never let grip, medal times or saves read it. Keep the numbers of Wet streets, because every earlier picture shows them. Add a new roof to `CityWeather.Roofs`. The Look, Screens, Glance, Tour and Outlook checks hold the weather on Wet streets. Weather photographs all five kinds, and `-Views` takes only the names that match. The development flag `-midnightFirst` lists every slow frame in the first 20 seconds after starting the game. PresetChecks drives each event in its own weather, or in the heaviest rain with `-HeavyRain`.

SpeedBlur.cs and NightSpeed.shader draw motion blur on High from the depth image and the movement of the camera. Curtain.cs draws the loading picture and prepares surfaces from `NightHigh.graphicsstate` and `NightLow.graphicsstate`. PresetChecks keeps the pace of a 144 Hz screen by itself when the screen runs below 72 Hz. Record both again after a change to a shader, a renderer or its features: run a development player with `-midnightTrace`, then with `-midnightTraceLow` as well, and copy the results into Content/Resources. QuayStreets builds the city in steps, so keep new building work inside its iterators and never use the streets before `Step` returns true. Before you compare speed, run a development player with `-midnightFetch`. It must report `slow=0`. If not, the graphics card is full: look for old `Midnight.exe` processes with `nvidia-smi`, because a test game that hangs keeps its graphics memory until the next restart. `Surface.Pack` stores the scenery in a small vertex format: a new vertex attribute needs a place there, and any change to the format needs new graphics states. The Speed action photographs moments at speed with and without blur. The development flag `-midnightCosts` freezes R01 and shows what each part of the picture costs. High waits for whole refreshes through `NightOptions.Beat`, so measure cost with the frame cap off and pace with it on.

The preview keeps every road open. D uses the five-way junction and variable widths, and the hill and mountain roads narrow to 20 m, or 24 m on the crest roads 68 and 89. Use MarketRoad and Course.Line.HalfWidth for its street and race geometry. Use EventSpec.RecordKey for personal bests and leave older PM3 records in place. District locks, additional shops and career changes remain undecided. The next phase is for the user to choose from section 5 of Plan.md, after a drive of North Crest. DistrictLayout plans the plots and road signs of the Old Quarter, Glass Mile, Chinatown and Ridge Heights from fixed seeds. OldQuarter, GlassMile, Chinatown and DistrictStreets build them. HillRoads builds roads 25 and 5N with their walls, planting and viewing deck. RidgeHeights builds the towers, root-covered walls, stairs, terraces and bridges of A, B and C, and `Roofline` keeps far towers out of the view from the terraces. NorthLand shapes the mountains, gorge and lake of North Crest, NorthCrest builds its roads, rails, bridge and gallery, NorthWaters the lake, falls, shores and woods, and CrestArt the paintings on its junctions. `LakeLevel` in NorthLand sets the water. NorthWater.hlsl draws the water and the valley mist, and `mountains()` in NightLight.hlsl darkens the sky up there. Call `Bare` before planting near the gorge, so that nothing grows on a cliff or in front of the falls. AkariPass builds the roads, forest, lay-bys, shrine and tea house of N, O, P and Z. `PassScene` picks the planting for each stretch and `Rests` lists the lay-bys. CityLandscape shapes the slopes in Passes and keeps the hills in front of the lookouts low in Lookouts. The guard rail on the passes is only a picture. An invisible wall at 14 m stops the car, so keep both together. Shoreline.cs builds South Docks, Skyway, East Harbour and the Airport in steps, with one file for each district and shared parts such as fences, lamps, masts and palms. `Island` in Airport.cs is the outline of the airport and `RunwayStart`, `RunwayWay` and `RunwayLength` place the runway. ShoreCheck.cs tests everything that is drawn without a collider, anywhere in the city, against the space above every road when a development player runs RoadChecks. Fix each place it names. Use wires between posts for long fences, because thin upright bars shimmer. The title screen shows the phase name, set in NightMenu.cs. Change it with the preview name in Phase1.ps1 and the first lines of HowToPlay.txt. Keep the finish numbers in OldQuarter.cs, Chinatown.cs, HillRoads.cs, NorthWaters.cs and CrestArt.cs in sync with CityMaterials.hlsl. A leaf or needle cut must also stay in CutRails. Keep guardian names on the gates and bend numbers on the hill boards, out of the shop signs. CitySigns draws the lettering at start-up from fonts installed with Windows. Do not ship a font without a licence that allows it. Keep signs at least 7.4 m above the road and the plot check active. Check that an invented shop or tower name is not a real company. Real places and cars are references for proportion, density and mood only. Keep car dimensions, part indices and handling. CarDesigns holds the body curves and CarShape turns them into meshes on background threads. Keep the Coat list in CarShape.cs in sync with CarMaterials.hlsl. Register every new lamp through `Lamps.Street` or `Lamps.Glow` before `Lamps.Bake()`. Keep surfaces on the shared model in NightLight.hlsl and leave roads in queue 2501 so they can reflect the finished street. Any cut-out drawn in the Night pass must also be cut in the Depth pass. Keep turn cues and the five approaches to D readable. Keep service alleys behind the rail. MarketPassage derives gaps and service lines from MarketLayout and places seating along the corner arcs. MarketFittings, MarketServices and MarketForecourt use the market mesh batches and High detail switch. Keep the development bounds checks active. Defer traffic until after the P9.1–9.7 environment work. Review `LocalOnly/QA/20261222-012748-940/LanternRow.html` for the P9.3 camera and race comparisons. The viewer depends on the four folders listed in the phase ledger. MarketBuildings, MarketShops and MarketHall share a material. Keep the finish codes and MarketMaterials.hlsl in sync. Architecture inspection cameras belong only in development and editor builds. Keep clear of the landmark sites defined in CityLandscape. Preserve both decks at E and H. Compare the city against `LocalOnly/QA/20261222-024808-265/Lamplight.html` and the cars against `LocalOnly/QA/20261222-035610-028/Coachwork.html` and the streets against `LocalOnly/QA/20261222-111210-825/TinStreet.html` and Chinatown and the hill roads against `LocalOnly/QA/20261222-182448-610/DragonGate.html` after a visual change. Read the exit code of every Look run, because a failure on the map step was missed once. The slowest still view is 12.5 ms on High, so measure each new district. Compare Ridge Heights and Akari Pass against `LocalOnly/QA/20261225-121813-056/StoneAndCedar.html`. Compare the port, Skyway, bay and airport against `LocalOnly/QA/20261225-203843-311/SaltAndSteel.html`. Wait for a request before starting P9.8b or P10. Physical controls, audio, human balance and disconnected play still need review. Publishing requires separate authorisation.
