# Project Midnight | Game and production plan

**Phase 13.5c · City Clock** | 1 January 2027 | Working title | [Development instructions](CODEX.md)

[City sketch](#city-sketch) · [Race routes](#measured-event-book) · [Gameplay](#3-how-the-game-plays) · [Technical design](#4-technical-design) · [Phases](#5-phased-production) · [Tests](#repeatable-verification-matrix) · [Progress](#7-phase-ledger)

Build an offline Unity racing game in one connected, fictional harbour city. The player learns the city by racing through it. A familiar junction might be a tight left on a market circuit, a straight shot to the waterfront during a sprint, or the street visible beneath an elevated expressway on a time trial.

**First complete gameplay loop (P4)** — Drive out of a garage, enter a race, beat a rival, collect a reward, fit an upgrade and drive the same streets again. Quit, disconnect from the network and return to the upgraded car. Prove that loop before committing to the entire city.

## 1. Decisions and boundaries

| Status | Direction |
| --- | --- |
| Agreed | Unity and C#, offline first, one city with many routes, adjustable systems, phased development. Keep future multiplayer possible. |
| Agreed | **$0 project budget.** Use only free tools and services, original work, or assets licensed for the intended use at no cost. This applies through development, testing and distribution. |
| Agreed | Early-2000s underground car culture with modern presentation. Blend Tokyo's layered roads and Hong Kong's harbour, steep hills and dense skyline. |
| Agreed | Work in `D:\Project Midnight`. Keep downloads, new tools, project data, configurable caches and builds on D:. The only C: exception is small incidental system records such as licence data, preferences and logs. |
| Proposed for the first release | Windows x64, keyboard and gamepad, third-person chase camera, free roam, night setting, simcade handling, three fictional cars, three race formats and a short career. |
| Open | Final game and city names, preferred handling, amount of story, final art direction, hardware targets, release channel and final content counts. |

Gameplay numbers below are design targets for testing. Change them when driving tests, storage or player preferences justify it. The [phase ledger](#7-phase-ledger) distinguishes proposed work from verified results.

### What the player should feel

- **The car belongs to me.** Paint, wheels, stance within safe visual limits, exhaust tone and upgrade choices make the starter car worth keeping. The starter can finish the career.
- **I can read the city at speed.** A red tram canopy marks the market turn. A line of white bridge lights leads to the harbour. The same landmarks work during exploration and in races.
- **The driving rewards practice.** A player can brake early for a clean line or trade speed for a controllable slide. The fastest route depends on learning the corners.
- **The city remembers progress.** A crew's garage signs light up when its challenge unlocks. A newly won part appears on the car in the garage and on the street.
- **A short session is worthwhile.** The player can jump to a discovered event, restart quickly, earn a result and quit without relying on a service.

### Scope ladder

| Milestone | Player-facing target |
| --- | --- |
| Handling prototype | One placeholder car, isolated test course, chase camera, reset and telemetry. |
| First race | One city loop in simple geometry, one AI driver, countdown, legal lap, finish, restart. |
| Vertical slice | A small end-to-end sample. One car, two routes, three AI opponents, a lit waterfront block, garage, one performance part, one cosmetic change, rewards and durable saves. |
| Original offline candidate through P7 | One free-roam city, four neighbourhoods, twelve authored events, three car archetypes, up to five AI opponents, career, quick race, time trials, tuning, settings and a tested Windows package. |
| Expansion candidates | Dedicated drift scoring, drag races, more districts and cars, cockpit view, traffic, weather that changes the grip, police, other platforms and multiplayer. Each needs its own decision and budget. |

The first three event formats are sprint, circuit and solo time trial. Drifting as a driving technique can exist well before a judged drift event. Wet streets provide the signature look. Since P9.5 the weather can change, in picture and sound only. Race roads can be closed to ambient traffic in the first release.

## 2. One city, many routes

Use one road network for free driving, event selection, navigation, opponents and race boundaries. A race selects a path and temporary objects on those streets. Fixing a kerb in free roam must also fix it in every race. Keep the full city physically open once it exists. Gate career challenges through results, keeping exploration available.

### City sketch

The current map extends the A–I core in the original sketch below. It has **92.42 km of unique centreline, 63 two-way roads and 35 junctions**. The original flyover D–F and tunnel G–I still skip E and H. Purple lines indicate those connections on the full map. Every other road joins at its two named endpoints. The final surveyed length supersedes the first P8 layout. P9.8a added nine roads and five junctions without moving an older one. The letters A to Z were used up, so new junctions take the digits 1 to 9.

| Area | Junctions | Links added in P8, P9.8a and P9.8b |
| --- | --- | --- |
| Old Quarter | J Old Town, K Tin Street, L Canal Steps, M Paper Mill | JK, KL, LM, MJ, MK, KD, JA, GL |
| Akari Pass | N Quarry Bend, O Akari Pass, P Cloud Peak, Z Tea House | JN, NO, OP, PQ, NA, BZ, ZO, ZP, PC |
| East Harbour | Q North Point, R East Marina, S Ocean Park, T Breakwater, U Beacon Hill | CQ, QR, RS, ST, TU, UQ, RT, RF, IS |
| Airport | V Terminal One, W Cargo Gate, X Hangar West, Y South Runway | LX, XW, WV, SV, XY, YV, YW |
| Chinatown | 1 Dragon Gate, 2 Tortoise Gate, 3 Tiger Gate, 4 Phoenix Gate | M1, 12, 13, 14, 23, 34, 4L |
| Lantern Hills | 5 Lantern Summit | 25, 5N |
| North Crest | 6 Maple Rise, 7 Mirror Lake, 8 Moon Terrace, 9 Crane Saddle | 56, 67, 68, 79, 87, 89, 9O |

In Free drive, press Tab or LB to open the map. Pick a letter or a name using arrows, D-pad or mouse. Enter or A sets the waypoint. Tab or LB cancels. The other roads stay open. The highlighted path uses the current road and heading, then follows legal exits. Distance counts from the car to the chosen junction, so a destination behind the driver may give a longer route until the car turns around. G is Garage Quay. Stop at the workshop to enter. Waypoints last until changing scenes.

#### Original city centre

Working names and kilometre estimates follow. This diagram shows connectivity. Bend streets, vary block sizes and use elevation when building the actual layout.

~~~text
                           NORTH / HILLS

      A Ridge Gate  ---1.2---  B Shrine Bend  ---1.0---  C Lookout
           |                        |                       |
          1.1                      0.9                     1.3
           |                        |                       |
      D Night Market --0.7---  E Neon Cross   ---0.9---  F Glass Mile
           |                        |                       |
          0.8                      0.8                     1.0
           |                        |                       |
      G Garage Quay ---0.9---  H Ferry Pier   ---1.1---  I Container Yard

                           SOUTH / HARBOUR

      D ========= 1.8 km elevated bypass ========= F   (above E)
      G ========= 2.2 km harbour tunnel ========== I   (below H)
~~~

The original sketch estimated 15.7 km. The P5 centreline survey measured **15.213 km on 14 two-way links joining nine major junctions**. D–F passes 16 m above E. G–I passes 16 m below H. Each ramp connects only at its named endpoints. The city remains loaded as one set of roads throughout a race, retry or free drive.

| Area | Identity and landmarks | Driving purpose |
| --- | --- | --- |
| Garage Quay and docks, G–H–I | Ferry clock, crane silhouettes, workshop shutters, sea wall and neon reflected in puddles | Spacious starts, forgiving braking, long sight lines and a home base |
| Night Market, D–E | Covered stalls, stacked signs, bus bays, warm shop light and the tram canopy | Short blocks, late apexes and precision braking |
| Glass Mile and bypass, E–F and D–F | Office towers, overhead gantries, cool white lights and elevated ramps | High-speed merges, slipstream tuning if added, and speed contrast after tight streets |
| Hills, A–B–C | Retaining walls, switchbacks, apartment terraces and a skyline overlook | Elevation, hairpins, downhill braking and controlled slides |

**Road design rules**

1. Establish the city in metres with a consistent lane side, initially left-hand traffic. Measure car width, passing room, turning radius and camera clearance with actual vehicles.
2. Place the garage on a short apron just off G. The centreline remains clear for racing. Add a safe spawn, route preview and recovery pose outside the starting grid.
3. Give drivers advance cues before junctions. At 180 km/h a car covers 50 metres per second. For two seconds of warning, test at least 100 metres of visible approach before braking even begins.
4. Make the legitimate turn clear through road paint, skyline landmarks and sight lines. Add removable chevrons and barriers only while an event is active. Offer high-contrast icons independent of colour.
5. Put overtaking opportunities between narrow segments. Avoid blind crests immediately before hard stops, protruding pavement seams and decorative props that snag cars.
6. Allow lower detail distant scenery to imply a large metropolis. Build and test driveable streets first. No requirement to enter every building.

### Measured event book

Each sequence is ordered. Distances are per traversal, with the start node repeated to close a circuit. A direct pair such as D–F denotes the bypass. The P9.1 distances below are measured per lap or one-way run, including the revised turns at D. Grid lines sit 125 m along the first road. Open routes end 36 m before the final junction centre.

| ID | Event | Format | Junction order | km | Design test |
| --- | --- | --- | --- | ---: | --- |
| R01 | Quay Lights | Circuit ×2 | G–D–E–H–G | 3.241 | First playable. Teach braking and a clean exit onto the seafront. |
| R02 | Last Ferry | Sprint | G–H–E–F–I | 3.248 | Reuse familiar roads in reverse, then branch toward the towers. |
| R03 | Climb to Dawn | Time trial | H–E–B–A | 2.658 | Carry momentum uphill without missing the turn at B. |
| R04 | Lantern Run | Circuit ×2 | D–E–H–I–F–D | 5.318 | First crew challenge. Find the ramp above E on the return. |
| R05 | Deep Water | Sprint | G–I–H–E–D | 4.410 | Brake from tunnel speed for a waterfront turn. |
| R06 | Double Deck | Time trial | D–F–I–G | 4.662 | Use both grade-separated links without false checkpoints. |
| R07 | Red Terrace | Circuit ×2 | D–A–B–E–D | 3.766 | Alternate climbing hairpins and a steep descent. |
| R08 | Closing Time | Sprint | C–B–E–D–G | 3.392 | Second crew challenge. Race from the hills into narrow lanes. |
| R09 | Skyline Split | Time trial | I–F–C–B–A | 3.719 | Test consistent braking over elevation changes. |
| R10 | Over the Signs | Circuit ×2 | F–D–E–B–C–F | 5.587 | Race over E and then through it at street level. |
| R11 | Night Freight | Circuit ×2 | G–I–F–E–H–G | 5.371 | Manage a fast pack into the industrial sector. |
| R12 | Harbour Crown | Circuit ×2 | G–D–A–B–C–F–I–H–G | 7.438 | Finale. Link all four areas in one sustained race. |

**Build history** — The flat P4 loop and sprint were replaced with measured paths on the P5 network. Old personal bests remain in legacy save fields. The new leaderboard uses event IDs and starts empty for an upgraded P4 profile.

Reverse paths, different lap counts and weather variants do not inflate the twelve-event target. An event earns a slot when it asks for a distinct driving decision and passes human and AI tests. Shorten or replace similar routes after playtesting.

#### Outer roads · Quick Race

R13 to R22 came with P8, R23 to R27 with P9.8a and R28 to R31 with P9.8b. They share the free-drive network. Distances are from the Windows player's route logs. The new medal times are provisional.

| ID | Event | Format | Junction order | km | Gold |
| --- | --- | --- | --- | ---: | ---: |
| R13 | Silk Circuit | Circuit | J–K–L–M–J | 5.907 | — |
| R14 | Canal Dash | Sprint | M–K–D–G–L–X | 6.857 | — |
| R15 | Ridge to Ridge | Sprint | A–J–N–O–P–Q | 8.742 | — |
| R16 | Tea House Climb | Time trial | N–A–B–Z–O | 5.090 | 180 s |
| R17 | Above the Clouds | Sprint | O–P–C–B–Z–P | 6.660 | — |
| R18 | Eastbound | Sprint | C–Q–U–T–S–R–F | 9.630 | — |
| R19 | Tide Line | Time trial | Q–R–T | 3.160 | 109 s |
| R20 | Last Departure | Sprint | I–S–V–W–X | 7.035 | — |
| R21 | Runway Lights | Sprint | R–S–V–Y–X | 7.488 | — |
| R22 | Cargo Shift | Time trial | X–W–Y | 2.813 | 99 s |
| R23 | Dragon Parade | Circuit ×2 | 1–2–3–4–1 | 3.108 | — |
| R24 | Lantern Street | Sprint | L–4–1–3–2 | 4.157 | — |
| R25 | Nine Bends | Time trial | 2–5–N | 5.871 | 240 s |
| R26 | Up to the Summit | Sprint | M–1–2–5–N | 7.343 | — |
| R27 | Down to Dragon Gate | Sprint | N–5–2–3–4–L | 9.516 | — |
| R28 | Crest Line | Sprint | 5–6–8–9–O | 4.397 | — |
| R29 | Falling Water | Time trial | 5–6–7–9–O | 4.888 | 179 s |
| R30 | Mirror Moon | Circuit | 6–8–9–7–6 | 5.975 | — |
| R31 | Ribbon of Light | Sprint | N–5–6–8–7–9–O | 7.476 | — |

### Building a route without duplicating a city

- **Road link** — Stable ID, endpoints, directed lane splines, widths, grade, level, speed hints, collision, safe poses and map geometry. Store legal turns at each junction, including ramp restrictions.
- **Route** — Ordered directed links, start grid, timed gates, finish plane, recovery anchors, route map, AI racing line and temporary closures. Explicitly tag the correct level and direction. A return through a previously visited junction has its own sequence index.
- **Event** — Route reference, rule set, laps, allowed cars, opponent profiles, time targets, payouts, unlocks, presentation and assist overrides. A time trial on an existing route changes the event data only.
- **Authoring tool** — Select links in order, preview direction arrows, generate candidate gates, refine manually and simulate the route. Validate reachability, direction, legal turns, closure conflicts, grid fit, overlapping decks, lap closure, respawns and AI continuity. Fail validation with the offending ID and location.
- **Runtime** — Start from a clean free-roam state. Preload the grid, route and recovery areas, apply closures, then begin countdown. On exit or retry, clear transient cars, UI, barriers and subscriptions. Check the road remains open after quitting an event.

## 3. How the game plays

### The first ten minutes

1. Choose controls and a starter paint colour. Hear the engine before the garage door lifts. Show throttle, brake, steering and reset prompts for the active device.
2. Drive a short distance to R01 or start from the map. Keep navigation visible and the introduction skippable. Run the two-lap circuit against approachable drivers.
3. Show finish position, best lap, reward and the next unlock together. Offer a retry even after a loss. Never charge entry or repair fees during onboarding.
4. Return to the garage. Spend the first payout on tyres or keep it for another upgrade. Preview a different paint finish and compare the car's handling on familiar roads.
5. Start R02 from the same waterfront. The first junction reveals the city is shared. Show a lit landmark guiding the driver towards the next district.

### Driving model and controls

- Start with a Rigidbody chassis and a replaceable wheel implementation. Trial Unity WheelCollider behaviour on flat roads, slopes, kerbs and landings. Only budget custom suspension or tyre simulation if measured problems survive tuning.
- Sample inputs each rendered frame and consume a normalized driver command at a fixed simulation step. Start by testing 60 physics steps per second. Record throttle, braking, steering, handbrake, boost and reset separately. Keep the chase camera smooth between simulation ticks.
- Tune normal grip and braking first, then progressive rear slip, handbrake initiation, countersteer recovery and optional assists. Use speed-sensitive keyboard steering, gamepad dead zones and rebinding. Start with automatic gears and a clear reverse behaviour.
- Compare cars with 0–100 km/h time, 100–0 braking distance, slalom response, steady turning radius, downhill recovery and lap time. Repeat at different render caps. Keep the same tune reproducible after a restart.
- Use a collision-aware chase camera with adjustable distance, look-ahead and restrained speed-based field of view. Add rear view, reduced shake and motion blur toggles. Avoid losing sight of the road when leaving a tunnel.
- Add a limited boost only after base handling is fun. Keep recharge and strength configurable. Prevent stacking a reset and boost for a speed exploit.

### Fair racing and AI

- Race states run from staging through countdown, running, finish, results and return. Pause suspends the offline race clock, penalties, opponents and countdown. Restart creates a clean attempt.
- A valid crossing passes the next gate plane in the correct direction within its bounds. Use the previous and current position to detect fast crossings. Track ordered gates, lap index and legal distance along the active route. Rank finishers by finish time and active racers by validated progress.
- Wrong-way feedback includes a recovery option. A reset uses a safe pose on the last valid stretch, checks for oncoming cars, clears unsafe velocity and never advances progress. No stacking start-line triggers, skipping gates or earning a win by driving below a bridge.
- AI uses look-ahead steering, curvature-based target speed, braking previews and local avoidance. Add alternative passing lines, patience and recovery when blocked. The AI supplies commands to the same vehicle controller as the player.
- Tune difficulty with reaction delay, corner speed, consistency and willingness to pass. Keep artificial catch-up disabled initially. Log stuck points and repeated collisions per route. A solo time trial uses the same validation and a local personal best.

### Garage, economy and career

| Proposed car | Character | Design guardrail |
| --- | --- | --- |
| Compact hatch, front drive | Predictable starter, quick direction changes | Viable through the last event with sensible upgrades |
| Sport coupe, rear drive | Strong exits and controllable oversteer | Recoverable on keyboard without expert countersteering |
| Turbo saloon, all-wheel drive | Strong launch, stable at speed, heavier braking | Traction advantage balanced by mass and cost |

Use original body shapes, badges and fictional crews. Separate appearance from physical tune. Start with paint, compatible wheels, underglow and one fitted aero option per body. Expand only when wheel alignment, clipping, material cost and part compatibility pass inspection. Detailed interiors and interchangeable full body kits are later work.

Performance parts target tyres, brakes, engine, suspension and boost. Begin with two levels per relevant category. Show price, compatibility and trade-offs before purchase. Recompute final stats from base configuration plus installed parts every time. Never multiply previously saved upgraded values.

| Career chapter | Proposed unlock rule | Pacing goal |
| --- | --- | --- |
| Quay regular, R01–R04 | R01 completion opens R02 and R03. Earn two qualifying results among R01–R03 to open R04. | Learn the city, afford a useful part, beat the first crew. |
| Hills challenger, R05–R08 | Win R04. Qualify in two of R05–R07 to open R08. | Try a second car or build up the starter. |
| Harbour crown, R09–R12 | Win R08. Qualify in two of R09–R11 to open R12. Win R12 for credits and post-career free roam. | Prove mastery without forcing every time trial. |

A qualifying result is a podium in a pack race or a bronze time in a trial. Derive time thresholds from measured laps. A valid finish pays a base amount, a win adds a bonus, and first-clear rewards apply once. Tune the first part to be affordable after one finish. Offer repeat earnings, no premium currency and no required network connection. Test an average performance path, repeated losses, spending everything on cosmetics and the starter-only path.

### Interface, sound and art

- **Front end** — Continue, new career with overwrite confirmation, quick race, settings, credits and exit. Explain locked events on the map. Use a short route flyover or static preview with length, laps, elevation and reward.
- **Driving** — Keep the road centre clear. Show speed, gear, boost, position, lap or distance, timer, next turn and a rotating minimap with deck-aware route guidance. Provide a fixed-north option and adjustable HUD scale.
- **Art** — Use warm market lighting against cool harbour blues. Reserve the strongest contrast for turn markers, brake lights and the player's car. Mix reflective asphalt with dry patches, drain covers and road markings. Keep bloom controlled and signage original. Review any Japanese and Chinese text for meaning and placement.
- **Sound** — Blend licensed or original engine loops by RPM and load, shifts, tyre slip, surface spray, tunnel reverb, opponents and a garage ambience. Separate music, engines, effects and UI volume. Music should duck for important race cues.
- **Access** — Remappable controls, steering and brake assists, alternate cue shapes, legible text, subtitles for spoken cues, adjustable sound, reduced flashes and reduced camera movement. Validate menu use without a mouse.

### Soundtrack inventory

The player supplied four MP3s in `Music and Audio\` at the project root. Windows reports 192 kbps for all four and about 10 minutes 57 seconds combined. Durations are rounded. The owner approved all four songs for distribution within Project Midnight on 16 December 2026.

| Source file | Duration |
| --- | ---: |
| `Tachometer_in_the_Red.mp3` | 2m 28s |
| `The_Silence_Is_The_Motor.mp3` | 2m 34s |
| `가속의_법칙.mp3` | 2m 57s |
| `高速のライト.mp3` | 2m 58s |

The P7 radio uses all four songs. See [Credits.md](Credits.md) for the original titles and permission record. The mix and order are provisional until a player has compared music, shift sounds and directions during a race.

## 4. Technical design

### Project and scene layout

Use a supported Unity LTS editor with URP as the initial rendering choice. Check the exact patch, package compatibility, licence terms and installation requirements in P1. Pin the tested versions. Keep the Unity project under `Game/` so raw asset libraries, tools, exported builds and caches stay outside Unity's import tree.

~~~text
D:\Project Midnight\
  Plan.md
  CODEX.md
  Game\                       Unity project, created in P1
    Assets\Midnight\
      Runtime\                Driving, world, races, AI, garage, career, UI, saves
      Content\                Tunable definitions, cars, roads, events, prefabs
      Scenes\                 Bootstrap, frontend, garage, city cells, test tracks
      Art\  Audio\  UI\       Optimized assets used in play
      Editor\                 Validators and route authoring tools
      Tests\                  Edit Mode and Play Mode checks
    Assets\ThirdParty\        Reviewed imports kept separate with licence notes
    Packages\                 Package manifest and lockfile
    ProjectSettings\          Versioned editor and player settings
  SourceArt\                  Selected original editable sources, outside Assets
  LocalOnly\                  Downloads, tools, caches, test saves and builds on D:
~~~

Only the two Markdown files belong to P0. Future directory names are proposals. See [CODEX.md](CODEX.md) for the disk budget and working rules.

- **Bootstrap** owns the local profile, settings, scene transitions, input devices, sound and the current game session. Load it once. Explicitly dispose of race-scoped state on exit.
- **Test track** isolates handling from city content. **Garage** reuses the same car definition and fitted parts under consistent lighting. **City** starts as one blockout scene and splits into additive cells if profiling justifies it. Keep one persistent player vehicle across city cell borders.
- **Race overlays** add starting grids, flags, barriers, AI and checkpoint triggers to loaded streets. A race never needs a copy of the entire city. Allow quick race to stage directly at a grid.
- **Streaming** starts with measured load times. Preload connected roads in front of the player, keep a safety ring for turns, pin collision near all active racers and recovery points, and unload with a delay. Test high-speed reversals and tunnelling into an adjoining cell. If a small city fits comfortably, keep collision resident and stream heavy scenery first.

### What stays adjustable

Use ScriptableObjects or equivalent validated data assets for authored defaults. Copy session state into runtime objects. Use stable text IDs for saves and content references. Keep editor tools away from the runtime build.

| Definition | Designer can change | Validation |
| --- | --- | --- |
| Vehicle and assist presets | Mass, torque curve, ratios, braking bias, grip, steer response, boost, camera | Ranges, wheel alignment, turn and stop tests |
| Part and fitment | Slot, compatible bodies, absolute or relative modifiers, cost, appearance | Conflicts, bounds, preview matches fitted result |
| Road network and route | Connectivity, legal turns, deck, gates, closures, grids, recovery poses | Direction, legal continuity, collisions and lap count |
| Event and AI profile | Rules, opponent count, lap count, medals, difficulty and rewards | Grid capacity, reachable targets, ordered thresholds |
| Career and economy | Dependencies, payouts, car availability, part tiers, first-clear rewards | No cycles, missing IDs or progression dead ends |
| Presentation and quality | Render scale, shadows, light density, texture sizes, HUD, sound and camera | Valid fallback, readable markers and stable frame time |

**Adjustability test** — A designer must be able to create a new sprint on existing roads, add a compatible part, change the AI level and adjust the payout without editing core C# or duplicating scenes. New mechanics can still require code.

### Offline persistence and future multiplayer

~~~text
Keyboard / gamepad or AI -> driver commands -> vehicle simulation -> presentation
Race clock + gate crossings -> race rules -> validated result -> career -> local save
City road graph -> route definition -> race overlay, AI line, navigation and minimap
~~~

- Represent a driver by ID and a source of commands. Separate race decisions, simulation and presentation. Keep time, spawning and result ownership behind a local race session. UI observes the session and requests actions.
- Persist schema version, owned cars, installed parts, wallet, unlocks, best times, last safe garage and settings. Keep per-attempt state transient. On reopening, resume safely in the garage. A shutdown during a race must never grant a result.
- Commit a completed event and its payout together using a unique attempt ID. Write a temporary file beside the destination, validate it, replace the previous file and retain a known-good backup. Never show a successful purchase if saving failed. Handle damaged saves, full disks, older schemas and removed content IDs explicitly.
- Offer a local profile with no account, authentication, ads, analytics or online licences required for gameplay. Test the packaged game disconnected, including its first launch. Use a D: test profile during development. Choose an appropriate writable location for other players independently of the developer's paths.
- Future multiplayer would add a network session, lobby, ownership, input exchange, authoritative race rules, prediction, correction, interpolation, disconnect handling and separate competitive progression. Do not assume identical physics across machines. Before committing to online development, prototype two cars on R01 under latency and packet loss. No networking dependency in offline 1.0.

## 5. Phased production

Complete and review one phase at a time. A gate is a testable exit condition. The minimum useful next step is always the earliest unpassed gate. Keep an honest record of automated checks, manual observations and untested assumptions.

### P0 · Project brief and route plan

- Deliver these two project documents. Record the one-city structure, proposed scope, storage rule, technical boundaries and verification plan.
- **Gate** — Both files are readable in the workspace, route lengths and links reconcile, and no setup or game code has begun.

### P1 · D-drive preflight and a blank build

Verify eligibility for Unity Personal and confirm that every required build and export step is available at no cost. Prefer built-in features and free local tools. Replace paid dependencies with free alternatives or original implementations. Flag any conflict with the agreed game scope before changing it.

1. Check free space, RAM, GPU, editor availability, licence access and the paths for downloads, installers, extraction, caches, build output and logs. Follow the D: protocol before any install. Verify that the toolchain fits by estimating peak space, including rollback and extraction.
2. Select the editor patch and minimum Windows build modules. Reuse compatible existing tools where possible. Record actual version and package pins. Set up local version control and exclusions before importing large files. No remote publication.
3. Create the URP project and a minimal boot scene, test menu and empty track. Choose a compatible input solution, test framework and only the packages actually needed. Add a repeatable Windows development build process.
4. Measure a cold start, editor memory, initial import size, generated files and standalone frame times. Verify the chosen D: paths after the first run.

**Gate** — From a closed editor, reopen, compile, run a smoke test, build and launch a Windows player offline. Confirm the active graphics adapter and D: storage locations. If a required tool cannot respect storage constraints, resolve that blocker before installation.

### P2 · Make one car enjoyable

1. Build a straight, measured braking zone, skidpad, slalom, hairpin, slope, kerb and tunnel on the private test course. Add telemetry, reset and a chase camera.
2. Implement keyboard and gamepad command sources, a configurable car and automatic gearbox. Tune grip, suspension, acceleration and braking before adding handbrake and optional assists.
3. Compare one grippy and one more slide-friendly preset with the same car. Capture repeatable runs. Ask the player which feels better before scaling the fleet.

**Gate** — Complete three consecutive laps without physics failures. Brake, reverse, recover a slide, reset upright and drive through the tunnel with an unobstructed view. Run matched scripted straight-line tests at 30, 60 and 120 render caps where available. Investigate differences above 5%. Record unsupported hardware tests as pending.

### P3 · First fair race on shared streets

1. Block out G–D–E–H–G. Build the first reusable road pieces and junctions, then drive every connection both ways. Create R01 with an ordered route, grid and race overlay.
2. Implement one AI rival, countdown, checkpoint validation, standings, finish times, restart, pause, recovery and return to free roam. Include developer views for racing line and next valid gate.
3. Test deliberate missed gates, reverse crossings, repeated finish crossings, resets near the line, delayed starts and aborts. Fix geometry before adding art.

**Gate** — Finish a legal two-lap R01 against one AI, fail to gain progress by cutting the course, restart five times and leave the streets clear after exit. The rival completes ten consecutive clean test runs without permanent stalls.

### P4 · Small playable release for feedback

1. Add E–F and F–I to create R02. Reuse G–H and H–E in the opposite direction. Include map selection, a garage entrance and navigation back home.
2. Field three opponents, add a results screen, one tyre upgrade, a paint option, local saving, a personal best and an event unlock. Include retry, device prompts, sound and minimal settings.
3. Finish **one** representative waterfront block with modular buildings, signs, wet asphalt, believable night lighting and a tested audio mix. Profile its cost while racing.
4. Package a build for a fresh local profile. Walk through first launch, R01, purchase, R02, exit, relaunch and save recovery while offline.

**Gate** — A player can understand the route, finish both formats, see the same changed car after relaunch and receive exactly one payout per completed attempt. Record feedback on handling, clarity, mood and performance. Revisit weak areas before duplicating the art.

### P5 · Full road network and event tools

1. Complete the remaining eight major links, including both separated decks, in simple geometry. Establish the legal turn matrix, overview map, navigation, level-aware recovery and road seam checks.
2. Generate and inspect all twelve proposed routes. Add solo timing, splits and medals. Tune AI passing, cornering, blocked-car recovery and difficulty with the full pack.
3. Test the fastest vehicle envelope, all grids and likely streaming boundaries. Adopt additive loading where measurements demand it. Time the longest lap before committing to the finale.
4. Drive R06 and R10 first when testing overlapping roads. Check that navigation cannot direct players from the middle of the tunnel onto the surface.

**Gate** — All routes are physically driveable and validated. Every pack event runs with its planned opponents, and every trial records a valid time. No false gates across decks, missing road collision, inescapable barriers or unrecoverable AI stalls. Revise the event book to match the measured streets.

### P6 · Cars, progression and replay value

1. Build a shared car rig specification for scale, axle positions, suspension travel, steering pivots, light sockets, exhaust, camera anchors and part slots. Produce the other two fictional car archetypes against it.
2. Expand compatible appearance and performance parts. Implement compare, preview, purchase, equip, revert, persistence and clear errors for incompatible or unaffordable choices.
3. Implement the three chapter rules, crew identities, introduction and ending, clear rewards, repeat payouts, quick race and garage collection. Keep quick race separate from career currency.
4. Run progression simulations and save migration tests. Tune prices and medals from human sessions, with no required grinding to recover from a poor purchase.

**Gate** — Finish a fresh career using the starter. Validate alternate unlock paths, a second owned car, replay after the finale, a failed save during purchase and an old profile. No duplicate unlocks, lost ownership or negative balance.

### P7 · City finish, interface and sound

1. Build from the P4 art sample district by district. Start with visibility and silhouette, then facades, road detail, signs, lighting, props, weather accents, sound zones and distant scenery. Recheck collision and frame cost after each area.
2. Complete map filters, race previews, results, graphics presets, controls, accessibility, onboarding and credits. Polish engine response, transitions and crew presentation. Keep cinematic sequences skippable.
3. Run the complete route set at speed on low and high presets. Test night readability, moving shadows, tunnel exposure, camera clipping, sign legibility and engine mix. Audit all art, fonts, code, music and audio licences.

**Gate** — Each area can be recognised from road level. No critical directions depend on colour alone. All required menus work with the target devices. Every distributed asset has documented rights and attribution. No unfinished substitutes in release-critical views.

### P8 · Outer Roads

Expand the connected city before preparing a release. Preserve the PM3 career, car indices and R01–R12. Keep all streets drivable during this preview. Give players a way to plan a drive, recognise an exit and try the new roads against a clock or opponents. Avoid changing rewards until the expanded career is designed.

**Gate** — Check the complete road surface and every approach, make every new road part of a playable route, drive the old and new routes in Windows, confirm free drive map controls and verify a packaged preview.

### P9 · Architecture and environment

Give each district a recognisable skyline and roadside landmark. Inspect junctions, terrain clearance, night readability and frame times while driving. Preserve the shared streets and separate levels. See the phase ledger for the tested preview.

### P9.1 · Night Market road pilot

Review one district from the driver's seat before rolling out changes to the rest of the city. Rebuild the five-way intersection at D, the two market roads and the three approaches. Keep the shortcut, old quarter connection, all 18 legal turns and all event IDs. Test the actual geometry in both driving modes. See the phase ledger for the current preview.

### Environment phases after the road pilot

Each phase needs a separate request. These are working priorities. The scale of the final game and district access rules remain open.

| Phase | Player-facing work | Check before moving on |
| --- | --- | --- |
| P9.2 | Architecture and materials | Moonlight preview covers the hall and both market streets. See the driving comparisons and checks in the phase ledger. |
| P9.3 | Street detail | Lantern Row adds shop displays, signs, service lanes, seating and utility lines. See the before-and-after viewer in the phase ledger. |
| P9.4 | Night lighting | Lamplight lights the whole city from its own lamps, with car shadows and wet road reflections. See the before-and-after viewer in the phase ledger. |
| P9.5 | Weather | Plum Rain adds five kinds of weather with a setting for each and a reduced version. See the comparison viewer in the phase ledger. |
| P9.6 | District variation | Give each neighbourhood its own Hong Kong or Tokyo character in three stages. See the realism programme. Retain garage access and both split levels. |
| P9.7 | Graphics performance | Measure memory, frame times and transitions on both presets before introducing traffic. |
| P10 | Traffic and activity | Keep Left adds other drivers to free drive, with a setting for how many. See the comparison page in the phase ledger. |
| P11 | Overworld interaction | Extend the P8 map to drive-up race starts, meets, shop discovery and route guidance. Test departure and return on the same streets. After Hours has a Windows preview with 27 start lines, seven meets and five shops. Scramble, P11b, turns two junctions into great city crossings with crowds. Neon Tide, P11c, adds the Cyberpunk District. |
| P12 | Vehicles and customisation | New bodies arrived in P12a of the realism programme. Six Keys adds three cars, sixteen kinds of part and checks for parts that depend on each other. |
| P13 | Events and rivals | High Beam adds three race rules, nine rivals in free drive and twelve speed cameras, with scoring and retry checked. |
| P13.5 | Living Skies | Selectable daylight, sunrise and sunset, an optional moving clock and volumetric lighting. |
| P13.5b | In Bloom | Improve daytime scenery and check performance and road clearance. |
| P13.5c | City Clock | Exact manual driving time and weather with independent automatic modes. |
| P14 | Career and story | Test crew invites, progression, save migration and rewards. Decide whether to gate new road access before implementing it. |
| P15 | Presentation | The interface moves forward as P15a of the realism programme. Assess cinematics against visibility and performance. |
| P16 | Audio, balancing and optimisation | Tune the mix, handling, targets and performance after playtesting. |

### Realism programme · started 22 December 2026

The user asked for a more realistic look. The city, routes, handling and saves stay as they are. This changes how surfaces, light and cars are drawn. It reorders the environment phases above and reuses their numbers. Everything stays original, generated by the project and free.

**What makes the P9.3 picture look artificial**, from the captures in `LocalOnly/QA/20261222-012748-940`:

1. No surface is lit by a lamp. Every material paints its own brightness, so a wall beside a street light is as bright as one in an alley.
2. The road shows painted pink and blue smears that match no sign on the street. Real wet asphalt mirrors what stands above it.
3. Nothing except the cars has a shadow, and that is one dark box.
4. Continuous glowing strips line every ordinary road, under a purple sky with a very large moon.
5. The cars are flat-sided boxes. They are always in the centre of the picture.
6. Districts outside Night Market still use blank towers with drawn-on windows.

| Order | Phase | Work | Accept when |
| --- | --- | --- | --- |
| 1 · preview ready | P9.4 · Real night light | One shared light model. Every street lamp, shop front and large sign lights the road, walls and cars around it. Cars cast shadows from each lamp. Wet asphalt reflects the actual scene. Corner shading, film-style exposure, neutral night sky and headlights that light what is ahead. | Lamp pools, shadows and reflections line up with their sources on High. Low keeps the same lamps without screen effects. Signs, lanes and all five approaches to D stay readable. All 22 routes still finish. 1080p High stays within 16.7 ms. |
| 2 · preview ready | P12a · Car bodies | Redraw all three cars in the language of current production cars. Continuous curved panels, real wheel arches, slim lamps, light bars, flush handles, large wheels with visible brakes and a cabin behind the glass. Keep collision sizes, part indices and handling. | All three cars and every fitted part look right in the garage and at speed. |
| 3 · preview ready | P9.6 · Two cities | Give every district its own character drawn from Hong Kong and Tokyo. Built in three stages, listed below. | Each district is recognisable from a still picture without its name. Each stage passes the same street survey, driving captures and frame-time target. |
| 4 · preview ready | P9.8 · Chinatown and the hill roads | A new district west of Paper Mill that shows Chinatown and its culture, and scenic mountain roads that climb out of its north gate. Built in two stages, listed below. | Chinatown and each scenic section are recognisable from a still picture without their names. New roads meet the road design rules, connect at both ends and carry at least one event each. Existing roads, routes and saves do not change. High stays within 16.7 ms. |
| 5 · preview ready | P15a · Interface | Redesign the title, garage, car and parts screens, city map and racing display as one set. | Every screen works with keyboard and controller. Speed, position and turn cues read at a glance at 180 km/h. HUD size, reduced flashes and high-contrast options still apply. |
| 6 · preview ready | P9.9 · Towers, skyline and trees | Added on 23 December 2026 after the user found the city too repetitive. Windows light up by company and by flat, towers differ in shape and facade, the far skyline has real depth and every tree grows branches and leaves. | Neighbouring towers rarely share a finish. Trees differ along one street. Frame times stay inside the target on both presets. |
| 7 · preview ready | P9.5 · Weather and air | Rain, puddles, tyre spray, mist and light shafts, with a dry option and a reduced-effects setting. | Turn cues stay visible in the heaviest setting. |
| 8 · preview ready | P9.7 · Speed and polish | Motion blur and camera weight. Light for the dark middle of Garage Quay, a loading picture for the pause at the very first start, and room on R01, which is close to its limit on High. Then a final memory and frame-time pass. | Both presets meet their targets on every sampled route. |

#### Direction added after Lamplight · 22 December 2026

The user finds the open city boring and wants more variety influenced by the real Hong Kong and Tokyo, cars influenced by the latest models, and a fancier interface. The table above includes all three.

Real places and cars are references for proportion, density and mood. Do not reproduce a real building, shop, brand, logo, badge, sign or production car. All shapes and names stay original to the project.

**P9.6 · Two cities, by district**

| Stage | District | Drawn from | What the driver sees |
| --- | --- | --- | --- |
| P9.6a · preview ready | Old Quarter, J–M | Hong Kong tenement streets, Tokyo back lanes | Shop-houses with deep balconies, stacked signs reaching over the road, bamboo scaffolding, air conditioners, a tram line with overhead wires, utility poles |
| P9.6a · preview ready | Glass Mile, E–F | Tokyo entertainment and office blocks, Hong Kong's business district | Narrow buildings with a sign for every floor, wall-sized screens, a crossing painted in every direction, covered footbridges between towers |
| P9.6b · preview ready | Ridge Heights, A–B–C | Hong Kong's hillside housing | Very tall, thin apartment towers on slopes, stone walls with tree roots, covered stairways, a view down to the harbour |
| P9.6b · preview ready | Akari Pass, N–O–P–Z | Mountain roads west of Tokyo | Cedar forest, shrine gates, lit vending machines at lay-bys, guard-rail markers, a tea house car park |
| P9.6c · preview ready | South Docks, G–H–I | Hong Kong's container port | Coloured container stacks, gantry cranes, floodlit yards, ferry piers |
| P9.6c · preview ready | Skyway, D–F | Tokyo's elevated expressways | Noise walls, large overhead signs, office windows level with the deck, curves between towers |
| P9.6c · preview ready | East Harbour and Airport, Q–Y | Hong Kong's waterfront estates, Tokyo Bay | Repeating housing blocks in painted colours, a promenade, a floodlit bridge, terminals and aprons |

Night Market keeps its P9.3 design and gains lantern alleys and signs over the road in P9.6a. Parked taxis, minibuses, vending machines and convenience stores can appear in any stage. Moving traffic follows in P10.

**P9.8 · Chinatown and the hill roads**

The user asked for a Chinatown that represents the area and its culture, and for hilly track roads that are very scenic, with freedom over their design. This is the first realism phase that adds roads.

| Stage | Area | Drawn from | What the driver sees |
| --- | --- | --- | --- |
| P9.8a · preview ready | Chinatown, junctions 1–4 | The compass-point gates and temple street of Yokohama, the curved eaves, painted balconies and lantern-hung lanes of San Francisco, the hillside tea houses of Jiufen | Painted ceremonial gates over the road. Lantern strings across every street. Tea houses with stacked curved roofs, roast-meat and herbal medicine shops, market stalls, association halls, walled gardens behind round gates. A temple at the end of the main street with a long paper dragon in front of it |
| P9.8a · preview ready | Nine Bends, 2–5–N | Hairpin climbs near Nikko, forest toll roads above Hakone | A narrower road that climbs through bamboo, cedar and tea terraces to a lantern-lit tea house, with the lights of the whole city below. A ridge road lined with blossom trees leads down to Quarry Bend |
| P9.8b · preview ready | North Crest, junctions 6–9 | High mountain roads, gorges and lake shores | A waterfall bridge, a cliff gallery open on one side, a lake with a floating pavilion and a fast crest road from Lantern Summit to Akari Pass. Maple forest and mist banks |

*Chinatown layout.* Four gates stand at the compass points, each named after its traditional guardian: Dragon in the east, Tortoise in the north, Tiger in the west and Phoenix in the south. Two streets carry most of the life. The street from Dragon Gate to Tiger Gate is the main one, with the temple at its far end. A canal-side road runs from Phoenix Gate back to the Old Quarter.

*Hill road design.* A climb of about 170 m over 4 km, with hairpins no tighter than 44 m in radius and a gradient below 1 in 10. The road is 20 m wide, against 28 m in the city, and widens again before each junction. Reflective chevrons mark the outside of each hairpin. A see-through rail keeps the view open. No blind crest comes before a hairpin. Every bend can be driven in both directions.

*Rules for both.* Existing letters A–Z keep their meaning. New junctions use the digits 1 to 9. Shop names are everyday trades, never a real business. The gates, temple and dragon are original designs. Treat festival and temple details with respect: no comic figures, and no sacred images on the road surface.

P9.8b came out at four junctions and 9.28 km of road. The user asked for it before commenting on Nine Bends, so a comment on either road can still change both.

**P15a · Interface** — One visual system built from night signage, instrument clusters and transit maps. Animated title, a turning car with lit stage in the garage, part changes shown on the car, comparison bars instead of number pairs, a transit-style city map and a compact speed cluster with a rev arc. Any font needs a licence that allows distribution, recorded in Credits.md.

*Look.* The preview is called Night Line. Every panel is an enamel road sign: deep blue, a thin white line inside the edge, rounded corners. The chosen item switches on like a lightbox sign, warm white with dark lettering. Neon belongs to the title alone.

| Colour | Hex | Used for |
| --- | --- | --- |
| Enamel | #0D2052 | Panels. Fully solid with High contrast. |
| Plate | #1C387A | Rows that are not chosen |
| Lightbox | #FFF2D4 | The chosen row and any sign that needs action |
| Amber | #FFC24B | Credits, best times and distances |
| Signal | #FF606C | Rivals, warnings and the top of the rev arc |
| Route | #4AF0D2 | The way to go, matching the gates in the street |

Each of the 12 districts has its own line colour, used on every map and on each event's number plate.

*Lettering.* One original typeface drawn for the game, with rounded single-weight strokes like the older hand-drawn Japanese road signs. No font file is added. Sentence case throughout.

*The line diagram.* A route is shown as a metro line with its junctions as stops. The same diagram appears on the garage board, the event list, the race clock and the city map.

*Screens.* The title lights its name one letter at a time. The garage car stands on a lit turntable, and the camera moves to each part as it is chosen. Six bars compare the car now with the car after a change. The event list has a zoomed map, the climb of the route and tabs for the filters. The city map draws the roads as coloured lines at any size. On the road, an overhead sign shows the next turn, a round sign shows speed, gear, revs and boost, and a round map shows the streets ahead.

*Controls.* Escape or B now steps back one screen at a time, and opens the pause menu on the road instead of leaving the race. The pause menu has its own rows. Every other key and button keeps its job.

*Options.* High contrast is new. HUD size, north up, reduced flashes, steady camera and turn arrows still apply. Steady camera and Reduce flashes both stop the turntable. Reduce flashes also stops signs from flickering on.

Each phase ends with a playable preview, a before-and-after comparison and a ledger entry. Stop there for feedback. The order can change after each review.

### P17 · Optimisation, release candidate and handover

1. Freeze content, fix defects by severity and profile the worst routes. Run the matrix below in a standalone build with a fresh profile and an upgraded one. Test a longer session and repeated event changes.
2. Build a versioned Windows x64 package. Include the entire player output, controls, credits, version, known issues and save guidance. Exclude editor files, source, private test profiles and unused assets.
3. Extract the package to a clean D: folder away from the source and launch without Unity or a network connection. Verify the archive, record its checksum and retain the previous working build within budget.
4. Prepare optional itch.io page material. Public uploading and release require a separate instruction. Record remaining issues and future options.

**Gate** — A clean offline player can start, complete and replay the career. No known blocking crashes, data loss, broken races, unusable controls or progression dead ends. Confirm the tested performance envelope and actual device coverage before claiming release readiness.

### After 1.0

Prioritise feedback and bug fixes. Decide separately whether to add drift events, traffic, extra car parts or multiplayer. A two-player networking experiment may reuse the car and circuit, but its results determine whether production networking is feasible. Keep offline saves playable even if an online service never launches.

## 6. Performance, tests and decisions

### First performance budget

The development machine reports an i5-12500H, RTX 3050 Laptop GPU with 4 GiB reported video memory and integrated Intel graphics. The process reported about 7.6 GiB of available memory capacity. Confirm actual installed RAM and standalone GPU selection in P1. These observations are provisional and do not establish minimum system requirements.

- **Target to test** — 1080p at 60 fps on the dedicated GPU, about 16.7 ms per frame. Also test a 720p or 900p low preset at 30 fps, about 33.3 ms. Evaluate standalone builds, recording median, 95th and 99th percentile frame times, worst stalls and peak memory. Never advertise unmeasured results.
- **Cost controls** — Use modular pieces, shared materials, texture atlases, LODs, instancing and bounded shadow distance. Start with emissive windows, local reflection probes, a limited number of real lights and selective baked lighting. Test a small bake before committing disk space to city-wide lighting.
- **Profile in context** — Benchmark a full starting grid, wet market at night, high-speed tunnel exit, overhead crossing, finish line and garage. Capture CPU, GPU, memory and loading separately. Eliminate repeated spikes and physics stalls before adding detail.
- **Scale down first** — Reduce reflections, shadow quality, decorative density and distant detail. Retain collision, handling, course clarity and save reliability across quality levels.

### Repeatable verification matrix

| Area | Automated or repeatable check | Human acceptance |
| --- | --- | --- |
| Data and routes | Unique IDs, directed links, valid turns, connected grids, deck IDs, closure and recovery checks | Follow the route without knowing the layout |
| Vehicle | Fixed input runs, braking and acceleration deltas, respawn stability | Keyboard and gamepad feel predictable on hairpins and kerbs |
| Race rules | Wrong direction, cut, skipped gate, high speed, ties, lap wrap, pause, DNF and restart | Position and finishing order feel fair |
| AI | Multiple seeds per route, completion rate, stuck duration and recovery count | Overtakes leave room, no obvious teleporting or impossible speed |
| Career | First win, repeats, unlock paths, duplicate result, failed purchase and missing part IDs | Visible trade-offs and a useful starter car |
| Saves | Fresh, older version, interrupted write, corrupt primary, backup restore and simulated failed writes | Clear recovery choices without silent deletion |
| Stability | At least a 30-minute mixed drive and 20 event changes, with memory and frame-time traces | No growing stutter, leaked HUD, duplicate audio or leftover barriers |
| Distribution | Clean extraction, no project-path dependency, first boot offline, quit and relaunch | Another player can start from included instructions |

Use test doubles or a disposable test profile to simulate disk failure. Never fill a real drive for a test. Track actual measurements, repro steps, build ID, device and settings. Mark skipped checks explicitly.

### What to cut if the project grows too large

| Warning sign | First response |
| --- | --- |
| The car feels inconsistent | Stay in P2. Shorten iteration time using the test track and preset comparisons. |
| Building a second block takes too long | Reuse modular facades, reduce street dressing and shorten links before growing the map. |
| Routes feel repetitive | Change direction, braking sequence, elevation or route choice. Retire weak events. |
| Frame stalls or low memory | Profile the worst grid, reduce decorative content, limit active cells and remeasure. |
| Storage falls below budget | Pause large imports and builds. Account for downloads, generated files and rollback before continuing. |
| Cars and parts dominate production | Reduce body kits and bespoke interiors first. Preserve distinct handling and visible upgrades. |
| Full target exceeds available time | Propose a smaller complete release with six events and two cars. Rework progression and retest the finale before adopting that change. |

Do not trade away offline play, a coherent city, enjoyable driving, reliable saves or a finishable career. Estimate remaining effort after P4 using measured time per validated road kilometre, polished block, vehicle and event. Avoid a calendar promise before those costs are known.

## 7. Phase ledger

| Phase | State | Evidence or next decision |
| --- | --- | --- |
| P0 · Planning | Complete | Plan.md and CODEX.md. Checked all 12 route sequences, lengths and shared-road totals against the sketch. Physical driving tests start in later phases. |
| P1 · Setup | Built and tested | Editor import, scene transitions and Windows build passed. A launch with networking disconnected remains open. |
| P2 · Handling | Measurements passed | Acceleration and stopping matched across three caps. Compare Grip and Slide over three laps each and test a physical gamepad. |
| P3 · First race | Automated runs passed | Ten two-lap races with three rivals finished cleanly. Manual driving and pause tests remain open. |
| P4 · Vertical slice | Windows preview | Both events, garage purchases and saves tested. Human feedback, audio mix and disconnected playthrough still pending. |
| P5 · Road network | Windows preview | All 12 events driven in the Windows player. Manual route readability, handling and medal feedback remain open. |
| P6 · Career | Windows preview | Starter completed all twelve events. Car purchases, post-finale replay, migration and recovery passed. Human balance checks remain open. |
| P7 · Presentation | Windows preview | Four districts, sound, menu and navigation implemented. Both presets completed all routes. Physical controller and human audio feedback remain open. |
| P8 · Outer Roads | Windows preview | Eight districts and a city map. All 22 events tested. |
| P9 · Architecture and environment | Windows preview | Eight landmark approaches, terrain, full route and package checks. |
| P9.1 · Five Ways | Windows preview | Night Market roads and intersection, revised turns, checks and saved best times. |
| P9.2 · Moonlight | Windows preview | Market architecture, original surface finishes and moving comparisons with P9.1. |
| P9.3 · Lantern Row | Windows preview | Fitted shopfronts, signs, service alleys, forecourt stalls, seating and overhead lines at Night Market. |
| P9.4 · Lamplight | Windows preview | Shared light model across the city, car shadows, wet road reflections, contact shading and film exposure. First phase of the realism programme. |
| P12a · Coachwork | Windows preview | New bodies, wheels, brakes, cabins and lamps for all three cars, influenced by current production cars. Second phase of the realism programme. |
| P9.6a · Tin Street | Windows preview | New streets for the Old Quarter and Glass Mile, influenced by Hong Kong and Tokyo, plus signs over the road at Night Market. Third phase of the realism programme. |
| P9.8a · Dragon Gate | Windows preview | Chinatown, the Nine Bends hill road, five junctions and five Quick Race events. Fourth phase of the realism programme. |
| P9.8b · North Crest | Windows preview | Seven mountain roads with a waterfall bridge, a cliff gallery, a lake with a floating pavilion and a fast crest road, plus four Quick Race events. |
| P15a · Night Line | Windows preview | One interface for the title, garage, workshop, events, city map, driving display, pause and results. Fifth phase of the realism programme. |
| P9.9 · Living Skyline | Windows preview | Varied towers and lit windows, a deep far skyline, and trees with branches and leaves. Sixth phase of the realism programme. |
| P9.5 · Plum Rain | Windows preview | Dry, wet, rainy, stormy and misty nights with puddles, spray, halos and beams, plus a fix for the crash on closing. Seventh phase of the realism programme. |
| P9.7 · Slipstream | Windows preview | Motion blur, camera weight, lamps over Garage Quay, a loading picture, no freeze at the first start and evenly paced frames. Eighth phase of the realism programme. |
| P9.6b · Stone and Cedar | Windows preview | Ridge Heights as a Hong Kong hillside and Akari Pass as a cedar forest road with a shrine and a tea house. Ninth phase of the realism programme. |
| P9.6c · Salt and Steel | Windows preview | South Docks as a container port, the Skyway between towers, East Harbour with estates, promenade and bay bridge, and the Airport as an island. Tenth phase of the realism programme. |
| P10 · Keep Left | Windows preview | Eight kinds of vehicle in free drive that keep left, give way, pass a blocked lane and leave the roads for races. |
| P11 · After Hours | Windows preview | 27 start lines for all 31 races, seven car meets and five shops out in the city, with guidance to each of them. |
| P11b · Scramble | Windows preview | Neon Cross and Glass Mile are scramble crossings with lights, crowds and displays. |
| P11c · Neon Tide | Windows preview | The Cyberpunk District on the sea: four junctions, seven roads on two levels, holograms, air traffic and three races. |
| P12 · Six Keys | Windows preview | Three new cars, body parts, wheel designs, finishes, liveries and weight, with rules for parts that depend on each other. |
| P13 · High Beam | Windows preview | Nine rivals to challenge in free drive, twelve speed cameras and six races with the rules Knockout, Countdown and Cameras. |
| P13.5 · Living Skies | Windows preview | Time of day, moving sunlight, shadows and volumetric lighting. |
| P13.5b · In Bloom | Windows preview | Daytime scenery on the streets and in the hills. |
| P13.5c · City Clock | Windows preview | Time and weather controls in Settings and Pause. |
| P14–P17 · Further development and release | Proposed | See the sequence in section 5. Clean disconnected verification remains open. |

### P13.5c · City Clock · 1 January 2027

**Play** — [Launch City Clock](<LocalOnly/Builds/MidnightCityClock-20270101-043551-100/Project Midnight/Midnight.exe>) or extract the [Windows ZIP](LocalOnly/Builds/MidnightCityClock-20270101-043551-100.zip) to a writable folder. Press P or Start while driving, then choose Time and weather.

**Package** — In `20270101-103452-808` the player and the extracted copy both passed the Day and Night startup check. The ZIP contains the updated guide, no personal files and 190 files in total. Its checksum matches PreviewHash.txt. In the 180-frame startup sample the 95th percentile was 14.08 ms for the first launch and 41.70 ms after extraction. Direct3D reported unreliable frame timestamps during the second check. These short runs verify startup. Driving performance needs a longer playtest.

**Controls** — Open Settings and select Time of day or Weather, or choose Time and weather from Pause in free drive and races. Drag the 24-hour dial or adjust the hour and minute separately. Select any of the five fixed weather types or Auto. Enter or A applies both choices. Esc or B cancels. The same view previews changes while the car stays paused.

**Compatibility** — The seven time presets and Cycle keep their IDs, with Manual appended. The existing time and weather defaults, 24-minute cycle, city forecast and event weather remain in effect until changed. Automatic time and weather can be restored independently. Only preferences store the manual minute. Career saves and driving physics are untouched. In Bloom remains the recovery preview.

**Tests** — All 230 Edit Mode tests passed in `20270101-102656-018`, including the 1,440 minute positions around the dial, midnight rollover, preferences round trips, out-of-range minutes and loading files without the new field. The daylight check on `P1-20270101-043232-610` passed in `20270101-103213-389`. It verified [the moving clock with heavy rain selected](LocalOnly/QA/20270101-103213-389/ClockInRain.png) and [heavy rain after resuming](LocalOnly/QA/20270101-103213-389/RainOnGrid.png).

**Repeat** — NightMist recorded one 233.77 ms frame on the first run. All 28 views and the rain check passed again in `20270101-103816-884`. NightMist peaked at 9.74 ms on the repeat. The cause of the first spike is unknown. Physical mouse dragging, hardware controls and a clean disconnected PC remain manual checks. D: had 45.93 GiB free. The preview is local.

**Screens** — The Windows development player passed keyboard and controller input checks at both 1280 × 720 and 1920 × 1080 in `20270101-102436-438`. The title test edited the hour, minute and weather then cancelled. In free drive the test applied 17:17 with dry weather and cancelled a rain preview. The race inherited the fixed choices. Restoring both automatic settings recovered the race forecast and resumed the clock after unpausing.

[Settings](LocalOnly/QA/20270101-102436-438/1920x1080/Settings.png) · [Clock](LocalOnly/QA/20270101-102436-438/1920x1080/Clock.png) · [Dry](LocalOnly/QA/20270101-102436-438/1920x1080/DriveClockPad.png) · [Rain](LocalOnly/QA/20270101-102436-438/1920x1080/DriveRain.png) · [Race on automatic](LocalOnly/QA/20270101-102436-438/1920x1080/RaceAuto.png)

### P13.5b · In Bloom · 31 December 2026 – 1 January 2027

**Play** — [Open the Windows player](<LocalOnly/Builds/MidnightInBloom-20270101-041152-571/Project Midnight/Midnight.exe>) or extract the [offline ZIP](LocalOnly/Builds/MidnightInBloom-20270101-041152-571.zip) to a writable folder. Try Day, Dry weather and High graphics on the road from 2 to 5.

**Preview verification** — The Windows player and a fresh ZIP extraction both passed the 180-frame startup check with Day and Night in `20270101-101139-639`. The local ZIP contains 190 files, with no player profiles or debug output. Its SHA-256 matches PreviewHash.txt. D: had 47.17 GiB free. Nothing was published. A manual drive at speed and a disconnected test on a clean PC remain open.

**Scope** — Improve daytime scenery. The first review found bare railings, sharp cedar silhouettes and flat distant hills. Living Skies is the recovery preview. No new races, career, handling or save changes.

**Changes** — Roadside planting follows the widths of the streets. Beds sit behind the rail, with taller trees kept away from the gates and elevated road. The forest has drooping cedar tips, ferns, flowers and rock outcrops. Small branches and wildflowers use the High detail layer. Physical planting stays in place at night. Sunlight brings out the reflected buildings in windows, aggregate and wear in the road, bands of stone, grass and heather. Clouds have a higher wind layer and a lower bank shaded towards the sun. Two ridges catch haze in their valleys.

**Before** — `P1-20261230-124137-994` at 1080p. Weather -Views Daylight in `20261231-082815-127` and Glance in `20261231-083020-973`.

**Cedar clearance** — All 228 Edit Mode tests passed in `20261231-085430-216`, but RoadChecks in `20261231-085410-909` caught seven low intrusions on the road from 2 to 5. Trees in the first row now use the actual distance to the road. For the two lowest tiers, each spray that would reach past the verge is scaled back to leave 0.5 m for bends. The upper canopy, tree positions, driving surfaces and clearance rules are unchanged.

**Retest** — Development build `P1-20270101-040405-251` from `20270101-100240-569` passed the same clearance check. All 80,523,603 scenery samples cleared the roads. The survey tested 342,331 points over 104.281 km of roads, including 18 market turns and 40 rail checks. The editor rerun in `20270101-100515-770` passed 228 of 228 tests with none skipped.

All 40 automated events finished with zero recoveries and the expected rival counts in `20270101-100458-677`. The corrected game also passed Weather -Views Daylight with 28 timed checks and 50 screenshots in `20270101-100937-490`. The race check ran at the same time, so those timings are excluded from the comparison below.

**Review** — Open [In Bloom](LocalOnly/QA/20270101-100937-490/InBloom.html) and drag across the shops, cedars or Lantern Hills. Seven scenes have a matching Living Skies view. The last six show the new scenery without the driving display. Keep the two capture folders together under LocalOnly/QA. The pictures are from the corrected development build. See [morning](LocalOnly/QA/20270101-100937-490/MorningTrees.png) and [midday](LocalOnly/QA/20270101-100937-490/SunlitForest.png) on the road from 2 to 5.

**Timing method** — RTX 3050 Laptop GPU at 1920 × 1080. Each view gets 16 frames to settle after capture and 120 measured frames. Figures below are the mean of the individual view medians, in milliseconds per frame. These measurements use the first In Bloom build `P1-20261231-024049-125`, before the cedar adjustment. A full race can differ.

| Views | Living Skies | In Bloom | In Bloom QA folder |
| --- | ---: | ---: | --- |
| 15 Day views including garage, grid and Low | 6.23 | 6.32 | `20261231-083410-245` |
| Same 15 Day views, second run of In Bloom | 6.23 | 6.59 | `20261231-085230-789` |
| 22 night views on High | 9.13 | 9.34 | `20261231-085025-423` |
| 11 night views on Low | 3.75 | 3.71 | `20261231-085025-423` |

Both daylight runs completed all 28 timed checks, including morning, sunset, mist and the clock, and saved 50 captures each. At DayDocks the first run recorded one peak of 44.10 ms (median 6.12, 95th percentile 7.17). The second run peaked at 6.15 ms there (median 5.98), and 14.43 ms across all 28 views. These runs do not identify the cause of that initial spike.

### P13.5 · Living Skies · 30 December 2026

**Play** — [Open the Windows player](<LocalOnly/Builds/MidnightLivingSkies-20261230-125748-109/Project Midnight/Midnight.exe>) or extract the matching ZIP to a writable folder. Settings → Time of day and Volumetric lighting. Try Golden hour with Dry weather on the road from 5 to 6. To continue an older career, close both copies and copy the original PlayerData folder beside the new executable in a fresh extraction. Keep the old folder.

**Scope** — Day mode, including morning and evening, and volumetric lighting. No career changes. Weather and time are separate. Fixed times stay put in races and free drive. The optional 24-minute cycle uses game time, including in races, and stops during a driving pause. New preferences start in Day. Existing files without a time field keep Night. The clock starts just after dawn each session in Cycle. With Changing weather, the first daytime session starts clear and a night session starts in rain. Races keep their own weather.

**Rendering** — A directional light casts a single shadow map. Shafts sample visibility along the view up to the visible surface, including roads drawn after the depth copy. Auto uses 20 samples on High and 8 on Low. Full and Soft override that budget. Off leaves surface shading, weather and reflections in place and stops the shafts and headlight volumes.

**Review** — Open [Living Skies](LocalOnly/QA/20261230-183642-590/LivingSkies.html) in the QA folder and drag across the maples or the lake to compare lighting. Keep the PNGs beside the page. The images are captures of the Windows development player.

**Checks** — The first Edit Mode run passed 226 of 227. The renderer test still required exactly two passes. It now checks all three and the shadow map configuration. The first Windows run in `20261230-182829-451` showed pale trees against the far hills. The revision brought the tree fade into line with the horizon, revised dawn and dusk, and added scattering below streetlights on High.

| Check | Result | Folder under LocalOnly/QA |
| --- | --- | --- |
| Edit Mode | 227 passed, 0 skipped | `20261230-184925-298` |
| Weather -Views Daylight, 1080p | 28 timed checks, 16 more comparison pictures, including the clock pause and time of day in the garage and at the grid | `20261230-183642-590` |
| Night Glance, 1080p | 22 High and 11 Low fixed views before and after | `20261230-181439-874`, `20261230-185330-862` |
| Screens | Menu navigation and interface passed at 720p and 1080p | `20261230-185531-075` |
| Preview | Day title, test track, night title and successful exit in both the build and its extracted ZIP | `20261230-185725-020` |

**Package** — The phase label on the title was updated after Screens and the launch check now verifies sunlight on both title visits. The ZIP contains 190 files, with no profile, logs or debug symbols. SHA-256 `80F90192FD19BEB6F738438937168DB5509A22E7348D7B941E0FDC62E0B5DD2C`. High Beam remains available. There were 47.81 GiB free on D: after packaging.

**Limits** — Tested on the RTX 3050 Laptop GPU. Shadows fade by 150 m on High and 100 m on Low. The extra mist cones under streetlights use the High depth buffer. Sunlight and headlight beams work on both presets. Full-length human play, other GPUs and a disconnected run are pending. P14 is untouched.

**Frame times** — Development player `P1-20261230-124137-994`, uncapped, 120 frames per view. On High, paired medians with beams off and on were 5.54 and 5.96 ms in the morning, 8.51 and 8.94 ms at golden hour, 8.84 and 9.11 ms at night in mist. The highest p95 in the time and weather set was 10.59 ms in heavy rain. Across night Glance views the mean of the medians went from 8.76 to 8.92 ms on High and 3.45 to 3.68 ms on Low. Single runs on one PC, not a sustained racing benchmark.

**Repeat** — Use `.\Tools\Phase1.ps1 Test`, then `.\Tools\Phase1.ps1 Weather -Views Daylight`. Pass the printed development EXE as `-Player` to Glance and Screens. Package with `.\Tools\Phase1.ps1 Preview`.

### P13 · High Beam · 30 December 2026

**Play** — Open `LocalOnly/Builds/MidnightHighBeam-20261230-111920-301/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive and press Tab: the Rivals list shows who is out and where the speed cameras are. Drive up behind a rival and press Enter, or down on the D-pad. The new races are in Quick race under Special rules. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261230-145040-792/HighBeam.html`. Flash a rival, choose cameras on the map and try the three rules with their real numbers. The page contains its own pictures.

**Request** — The user asked to clear space and start the next phase. The plan names additional race rules and roaming challenges, with verified scoring and retry.

**Rivals** — Nine named drivers, three for each crew, cruise in free drive in cars and builds of their own. Flashing the headlights starts a duel over a new route of 2.2 to 4.3 km. The first car 200 m ahead wins, or the first one home. A loss costs nothing. The map remembers who has been beaten. 840 generated routes were checked for drivability away from the game, and none failed.

**Speed cameras** — Twelve lit frames in free drive measure the car from either side. 110, 140 and 170 km/h earn one, two and three stars.

**Race rules** — Six Quick Race events, which award no career progress.

| Rule | Events | How it is decided |
| --- | --- | --- |
| Knockout | R35 Gate Crashers, R36 Glass Cut | The last car over the line leaves after every lap |
| Countdown | R37 Borrowed Time, R38 Last Boarding Call | Each junction adds seconds. The race ends when the clock is empty |
| Cameras | R39 Say Cheese, R40 Skyway Portrait | The highest sum of speeds at five cameras wins |

T starts any race again from its result screen.

**Implementation** — RaceRules.cs judges every rule from the progress of the cars and uses no scene, so tests can run it. StreetRivals.cs holds the rivals, the cameras and the flash. The rule of an event is the field `rule` in CityEvents.json. Car paint has a shader build of its own, `_CAR_PAINT`, so walls and roads no longer pay for it.

**Corrected during the phase** — When traffic was turned off while a rival was near, the other cars could stay until they were out of sight. This was found by reading the code. Now they leave at once and only the rivals stay, which the Rivals check covers. The first camera frames were hard to see, so they are bolder and lit. The Look check expected Outer roads as the last tab, where Special rules is now.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Rivals -Player 'LocalOnly\Builds\P1-20261230-085017-666\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -Pauses -Player 'LocalOnly\Builds\P1-20261230-110710-532\Midnight.exe'
~~~

**Evidence** — All paths are under `LocalOnly/QA`.

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode tests | 225 of 225 | `20261230-170743-938` |
| Cameras, duels and a second try, wins under all three rules, losses under Knockout and Countdown, long cruise | Passed | `20261230-145040-792` |
| Race starts, meets, shops, guidance and return | Passed | `20261230-150526-091` |
| Traffic | Passed on both presets | `20261230-151336-154` |
| Stock and fitted cars | Passed | `20261230-152058-711` |
| Moments at speed | Passed | `20261230-152356-105` |
| All 40 events, High, own weather | Every event finished. Two of 29 samples missed the target, see below | `20261230-152610-339` |
| All 40 events, High, heavy rain | Every event finished. Five of 29 samples missed the target, see below | `20261230-153309-736` |
| All 40 events, Low, own weather | Passed. 29 samples, p99 at most 13.46 ms | `20261230-154009-580` |
| All 40 events, Low, heavy rain | Passed. 29 samples, p99 at most 13.78 ms | `20261230-154619-512` |
| Interface screens at 720p and 1080p | Passed | `20261230-155234-095` |
| Career journey and reload | Passed | `20261230-155617-000` |
| Road survey, clear roads and races in free play | Passed | `20261230-155952-608` |
| Graphics memory | Passed, slow=0 | `20261230-160615-fetch` |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged at 30, 60 and 120 frames per second | `20261230-171402-trial` |
| Interface and road pictures | First run failed on the order of the tabs, passed after the check was corrected | `20261230-160930-994`, `20261230-171637-493` |
| Package started from its extracted ZIP | Passed | `20261230-171907-021` |

The game checks ran on `P1-20261230-085017-666`. The tests, braking trials, first start, pictures and package used later builds. Between them only code for checks changed, which the package does not contain. The scripted car won the duel with Nori and lost to Rei by 7 m. The duel with Mako was only checked as a loss.

**Frame times on High** — The target is a p99 under 16.6 ms. The largest was 20.91 ms. Seven races in heavy rain were then driven four times in turns with Neon Tide, from `20261230-161432-369` to `20261230-163024-108`. High Beam missed 1 of 52 samples and Neon Tide 3 of 52, and no place missed twice. A new watcher writes down what a slow picture waited for. In four full rounds, `20261230-163803-pauses-normal` to `20261230-165856-pauses-heavy`, the game had finished its work each time and waited for the screen, which skipped one refresh. The usual time is 13.9 ms everywhere. So the paint explains the higher average cost of Six Keys, but not these misses.

**Open point: three short pauses.** This version stood still for 41, 132 and 201 ms once each, twice on the Skyway in R04 and once in R01. Neon Tide and Six Keys had none that long in roughly 230 samples. The recorded surfaces are complete, and the pauses did not come back in 116 watched samples. The cause is unknown. If one is felt in play, run PresetChecks with `-Pauses` and read the lines `MIDNIGHT SLOW`. In those four rounds the first sample of R01 is slow because the watcher itself was starting. That has been corrected.

**First start** — With warm caches, 1 of 1,438 pictures came late, by 54 ms.

**Packaging** — The ZIP holds 190 files in 50.5 MiB. It has no player data, logs or debug files. SHA-256 `BB3F2BD24151334C5FE4B65FD59D7AA913D644333853851D0AAC70E449798BF4`. The package `MidnightHighBeam-20261230-101117-743` was made before the last checks and is superseded.

**Limits and next step** — D: had 48.82 GiB free at the last check, against 53.5 GiB after the cleanup at the start. No downloads, spending, new dependencies or publication. The Six Keys package is the recovery build. Duels and cameras pay no credits, which is a decision for the user. The next phase is P14, Career and story. It waits for the user's word.

**Pending a person** — Whether the rivals are too easy or too hard, whether the flash and the camera frames are comfortable to look at, and whether the clock in the Countdown races is fair. Also a controller, other PCs and screen shapes, and play without a network.

### Storage cleanup · 30 December 2026

At the user's request, 8.0 GiB was freed on D:, which left 53.5 GiB free. The list was checked again just before removal, and nothing outside it was touched.

- 29 development builds of 26 and 27 December that no entry names. They held no saves.
- 2,518 test pictures that no entry or review page uses. The logs and results of those runs stay.
- The unpacked previews Salt and Steel, Keep Left, North Crest and After Hours. Each file was compared with its ZIP first. Where an entry below names one of them, extract its ZIP.

All 27 ZIPs read without damage afterwards. Six Keys and Neon Tide stay unpacked, and so do the development players `P1-20261230-062951-209` and `P1-20261227-184017-790`.

### P12 · Six Keys · 30 December 2026

**Play** — Open `LocalOnly/Builds/MidnightSixKeys-20261230-073716-266/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. In the garage choose My cars or Customise. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder, because an older preview cannot read a save that this one has written.

**Review** — Open `LocalOnly/QA/20261230-120944-253/SixKeys.html`. See all six cars stock and fitted, plan a build with its price and rules, and compare finishes and liveries. The page contains its own pictures.

**Request** — The user asked to start the next phase. The plan names new bodies, and fitting options with handling and compatibility checks.

**Cars** — Three original designs join the first three, which keep their dimensions and handling.

| Car | Kind | Price | 0–100 km/h | 100–0 km/h | R02 race |
| --- | --- | --- | --- | --- | --- |
| Kite RS | Hatch, front drive | Owned | 12.47 s | 67.09 m | 128.68 s |
| Inro E | Electric city car, rear drive | 1,500 | 12.13 s | 66.36 m | 129.13 s |
| Veil S2 | Coupe, rear drive | 2,400 | 11.47 s | 70.32 m | 126.95 s |
| Sumit GT | Saloon, all-wheel drive | 4,200 | 7.35 s | 59.30 m | 124.41 s |
| Tarn X | Electric crossover, all-wheel drive | 5,600 | 7.07 s | 59.57 m | 123.94 s |
| Nacre R | Mid-engined hypercar, all-wheel drive | 9,800 | 5.93 s | 59.86 m | 121.44 s |

The figures are single simulated runs without boost. The electric cars have one gear, a whine instead of an engine note and no exhaust.

**Parts** — Sixteen kinds of part on three shelves, Power, Body and Style. New are a front, side skirts, two kinds of rear aero, eight wheel designs, five finishes, six liveries in nine colours, weight reduction and more colours for paint, wheels and underglow. A splitter and a track wing press the car down with the square of its speed and add drag. Two pairs are checked before payment: the track wing needs the splitter, and race brakes do not fit deep dish wheels. The five shops in the city sell all of it between them.

**Saves** — The file format is PM4. It reads PM1 to PM3. Cars, parts, times, finds and credits carry over. The former street kit becomes the car's own rear aero with the front blade. A build is a 64-bit number with four bits for each kind of part.

**Implementation** — Garage.json holds cars, parts and prices. GarageBook.cs reads it, and holds the shelves and the rules for parts that depend on each other. CarNewcomers.cs draws the three new bodies, CarKits.cs the fronts, skirts and wings, and CarWheel.cs the wheels. `carPaint` and `livery` in CarMaterials.hlsl draw finishes and liveries.

**Corrected during the phase** — Moving past the end of a shelf skipped the first rows of the next one. The glass and tail lamps of the Tarn X ended in ragged edges, and two vents of the Nacre R were misshapen. Pearl paint changed its colour too far. The livery camera stood too low to judge stripes. The menu check added its test keyboard before it told the input system to ignore the window focus, so it failed whenever another window was in front.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Glance -Player 'LocalOnly\Builds\P1-20261230-062951-209\Midnight.exe'
.\Tools\Phase1.ps1 Screens -Player 'LocalOnly\Builds\P1-20261230-062951-209\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -HeavyRain -Player 'LocalOnly\Builds\P1-20261230-062951-209\Midnight.exe'
~~~

**Evidence** — All paths are under `LocalOnly/QA`.

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode tests | 213 of 213 | `20261230-123412-546` |
| Cars, finishes and liveries on the street | Passed on `P1-20261230-060236-388`, which has the same cars and paint | `20261230-120944-253` |
| Interface screens at 720p and 1080p | Passed | `20261230-123007-008` |
| Race starts, meets, shops, guidance and return | Passed | `20261230-123903-879` |
| Traffic | Passed on both presets | `20261230-124710-851` |
| Six stock cars and three fully fitted newcomers | Passed | `20261230-125420-437` |
| Moments at speed | Passed | `20261230-125707-415` |
| All 34 events, High, own weather | Passed. 29 samples, p99 at most 15.61 ms | `20261230-125915-707` |
| All 34 events, High, heavy rain | Every event finished. Four of 29 samples missed the target, see below | `20261230-130530-440` |
| All 34 events, Low, own weather | Passed. 29 samples, p99 at most 14.12 ms | `20261230-131145-733` |
| All 34 events, Low, heavy rain | Passed. 29 samples, p99 at most 6.97 ms | `20261230-131713-460` |
| Career journey and reload | Passed | `20261230-132239-937` |
| Road survey, clear roads and 34 races in free play | Passed, no recoveries | `20261230-132609-262` |
| Graphics memory | Passed, slow=0 | `20261230-133148-fetch` |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged at 30, 60 and 120 frames per second | `20261230-133226-trial` |
| Interface and road pictures | Passed | `20261230-133452-401` |
| Package started from its extracted ZIP | Passed | `20261230-133705-565` |

Unless the table says otherwise, the checks ran on `P1-20261230-062951-209`. The tests ran in the editor. Fleet, the interface and road pictures and the package made their own builds from the same code.

**Heavy rain on High** — The target is a p99 under 16.6 ms. In the full run R01 had 16.97 ms, R13 17.53 ms, R26 20.96 ms and R29 20.78 ms. Three repeats in `20261230-133923-202`, `20261230-134048-107` and `20261230-134208-283` kept R13, R26 and R29 at 14.03 ms or less. **Open point: heavy rain on High.** R01 was driven eight times on this version in the heaviest rain, the last four in turns with Neon Tide. Neon Tide stayed under 14.1 ms in all four (p99). Longer comparisons in P13 found the same kind of late picture on Neon Tide, so the cause below explains the average cost only. Six Keys missed 16.6 ms in three of eight (16.87, 16.97, 20.84) and stayed under 14.1 ms in the others. The cause is measured: with the frame rate free, the graphics chip needs 11.82 ms instead of 11.21 ms at the start of R01, and 11.67 instead of 11.13 at the market. The new finishes and liveries were part of the one shader that draws every wall and road, so everything paid for them. The fix is in the working tree and ships with the next preview; car paint now has a shader build of its own. Evidence: `20261230-075028-costs-790`, `20261230-075149-costs-209` and the runs `20261230-134346-422` to `20261230-134922-222`.

**First start** — With warm caches, 1 of 1,440 pictures came late, by 42 ms.

**Packaging** — The ZIP holds 190 files in 50.4 MiB. It has no player data, logs or debug files. SHA-256 `E647347352F1DAE8AEDA6B0C7B989C80209B144D404D12043B290F4DA3DBC3FC`.

**Limits and next step** — D: had 44.94 GiB free at the last check, against 49 GiB at the start of the phase. No downloads, spending, new dependencies or publication. The Neon Tide package is the recovery build. Rivals still drive the Kite RS. Prices and the strength of the new cars come from calculation and scripted runs, not from play. The user has asked for the next phase, P13.

**Pending a person** — Whether the new cars feel different, whether the wing and splitter can be felt, whether prices are fair, and how the electric whine sounds. Also a controller, other PCs and screen shapes, and play without a network.

### P11c · Neon Tide · 28 December 2026

**Play** — Open `LocalOnly/Builds/MidnightNeonTide-20261227-185642-322/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive, open the map with Tab and set Δ, Floodgate, as the destination. The way leads over a causeway from Phoenix Gate, 4. A cable bridge from Canal Steps, L, is the other way in. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261227-234438-195/NeonTide.html`. Drive a marker around the map and see each street, turn the fourteen tower shapes, and compare the first version of the district with this one. The page contains its own pictures.

**Request** — The user asked for a new Cyberpunk District: an ultra-futuristic, dystopian city in an appropriate place, good-looking and immersive to drive through. After seeing the first version, the user found the buildings too similar to those in other parts of the city and asked for a more futuristic design.

**Design** — The district stands on a sea platform south-west of the city, where nothing was in the way and the skyline can be seen across the water. It has four junctions, seven roads and two levels.

- **Neon Canyon** — A deep street between towers, from Floodgate, Δ, to Reactor Quay, Σ, with skybridges, night stalls, screens and wet asphalt full of colour.
- **Sky deck** — A road 40 m above the sea from Static Heights, Ψ, to Aurora Deck, Λ, through arches of light.
- **Docks, hives and sea road** — Reactor halls with glowing shafts on one side, stacked living capsules on another, and an open road along the water with a great ring over it.
- **Holograms** — A planet, a jellyfish, two koi and an eye turn above the four junctions. Air traffic follows ten lanes, and a needle tower with a beam of light marks the district from far away.
- **Buildings** — 1,439 plots with fourteen tower shapes: twisting, flaring, split, waisted, floating, sail-shaped and others. The walls are honeycomb glass, light walls, hull plates, capsules, circuits and reactor channels instead of rows of windows.

Cyberpunk films and games are the reference for the mood only. Names, shapes, signs and holograms are original.

**In the game** — Three new races: R32 Neon Canyon, R33 Electric Dream and R34 Upper City, a time trial with gold at 196 seconds. A new meet at Aurora Deck. The district has its own haze and sky colour, line colour and traffic share. No asset was downloaded, and there are no locks.

**Implementation** — CyberLayout.cs is the plan: plots, skybridges, air lanes and rings from a fixed seed. CyberForms.cs builds the tower shapes, their bases and crowns. CyberDistrict.cs dresses the houses, CyberRoads.cs builds streets, bridges and junctions, and CyberMaterials.hlsl draws the walls. NeonAir.cs and NeonAir.shader draw holograms and air traffic. The four junctions use Greek capitals as labels. CyberTests.cs holds the new tests.

**Corrected during the phase** — The first towers were boxes with rows of windows, like the rest of the city, so shapes and walls were designed again. A screen on a tower without a flat wall received an impossible position and stopped the game while loading. The walls below the four junctions rose 1.3 m above the road at every exit, which the road survey found. The menu check failed twice while the computer was in use, most likely because its test keys stop when another window is in front. They no longer depend on that.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Outlook -Views HighNeon -Player 'LocalOnly\Builds\P1-20261227-184017-790\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -HeavyRain -Player 'LocalOnly\Builds\P1-20261227-184017-790\Midnight.exe'
.\Tools\Phase1.ps1 RoadChecks -Player 'LocalOnly\Builds\P1-20261227-184017-790\Midnight.exe'
~~~

**Evidence** — All paths are under `LocalOnly/QA`.

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode tests | 169 of 169 on the finished code | `20261228-004756-851` |
| Road survey, clear roads and 34 races in free play | Passed, no recoveries. 78.0 million points of scenery checked | `20261227-233618-610` |
| 73 pictures of the district on High | Passed. With the frame cap off, the slowest view took 9.84 ms in the middle and a p95 of 10.26 ms | `20261227-234438-195` |
| 28 pictures of the district on Low | Passed on an earlier build with the same shapes and walls. The slowest view took 3.86 ms in the middle and a p95 of 3.98 ms | `20261227-231815-984` |
| Interface screens at 720p and 1080p | Passed, 100 pictures. The map holds 39 stops | `20261227-234712-486` |
| Race starts, meets, shops, crossings, guidance and return | Passed | `20261227-235420-028` |
| Traffic: vehicle pictures, streets, drives, blocked lanes, bumps and the way into races | Passed on both presets | `20261228-000218-136` |
| Every race car, stock | Passed | `20261228-000926-215` |
| Moments at speed | Passed | `20261228-001105-205` |
| All 34 events, High, own weather | Passed. 23 samples, p99 at most 14.52 ms | `20261228-001311-657` |
| All 34 events, High, heavy rain | Passed. 23 samples, p99 at most 14.70 ms | `20261228-001906-534` |
| All 34 events, Low, own weather | Every event finished. 22 of 23 samples had a p99 of at most 7.61 ms. R13 missed the target with 65.93 ms, see below | `20261228-002500-690` |
| All 34 events, Low, heavy rain | Passed. 23 samples, p99 at most 8.16 ms | `20261228-003018-449` |
| R32 to R34, six samples each, High, own weather and heavy rain | p99 at most 14.43 and 14.35 ms | `20261228-004323-985` and `20261228-004438-323` |
| R32 to R34, six samples each, Low, own weather and heavy rain | p99 at most 7.39 and 7.46 ms | `20261228-004551-809` and `20261228-004654-046` |
| R13 on Low, three repeats | p99 of 7.26, 7.13 and 7.11 ms | `20261228-004102-209` to `20261228-004241-954` |
| Career journey and reload | Passed | `20261228-003539-965` |
| Interface and road pictures | Passed | `20261228-005408-411` |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged at 30, 60 and 120 frames per second | `20261228-005128-trial` |
| Package started from its extracted ZIP | Passed | `20261228-005631-993` |

The tests ran in the editor. The interface and road pictures and the package made their own builds. The six samples of R32 to R34, the repeats of R13, the braking trials and the first start ran on `P1-20261227-184017-790`. It differs from `P1-20261227-173502-546`, which ran the other checks, only in the measuring points inside the new district. They exist only in development builds.

**Races and district** — The target is a p99 under 16.6 ms. The checks hold High to 72 pictures a second on this laptop. All samples on High and all samples in the new district met the target. One sample did not: R13 in the Old Quarter on Low had a p99 of 65.93 ms and a longest picture of 73 ms. The cause was not found. The computer was in use during that evening, and three repeats took 7.11 to 7.26 ms.

**First start** — With warm caches, 3 of 1,198 pictures came late, and the longest took 50 ms. In P11b it was 5 of 1,197, and 44 ms.

**Packaging** — The ZIP holds 190 files in 50.4 MiB. It has no player data, logs or debug files. SHA-256 `0AE5CA4439802C1E1B2315C5362167D102CCF4DB92812F7AF97E53443001D29A`.

**Limits and next step** — D: had 47.6 GiB free at the last check, against 48.1 GiB at the end of P11b. No downloads, spending, new dependencies or publication. The Scramble package is the recovery build. Nobody walks on the pavements of the district yet, the air traffic is scenery only, and on Low only the needle, its beam and the street lamps can be seen from far away. The next phase in the table is P12, which waits for the user.

**Pending a person** — Whether the district feels like a place of its own, whether the light is comfortable over a long drive, and whether the three races are fun. Also driving feel, a controller, other PCs and screen shapes, and play without a network.

### P11b · Scramble · 27 December 2026

**Play** — Open `LocalOnly/Builds/MidnightScramble-20261227-151602-539/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive, open the map with Tab and set E, Neon Cross, as the destination. Glass Mile, F, is the next junction. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261227-201933-220/Scramble.html`. Play one round of the lights on a plan of either crossing, compare Neon Cross before and after, and see it from the street. The page contains its own pictures.

**Request** — The user finds that the city has very many junctions and asked to make one or two of them more like Shibuya Crossing.

**Design** — Neon Cross and Glass Mile are neighbours in the densest part of the city, so both became scramble crossings. Shibuya is the reference for the idea only. The buildings, displays, names and the bronze fox are original.

- **Crossing** — Each has four striped crossings around the sides and two more over the middle. New pavements follow the racing lines, which did not move.
- **Lights** — One round takes 100 seconds. Each pair of roads gets 13 seconds of green, then all cars stand still and people walk for 50 seconds. The city's traffic obeys the lights. The player is free to drive on.
- **People** — Up to about 400 people wait and walk at Neon Cross and about 330 at Glass Mile on High. Low shows fewer. They differ in clothes, bags and pace, and most open an umbrella in the rain. They stop or step aside for the player and cannot be hit.
- **Corners** — Wall-sized displays, a glass block, a round tower, slim houses full of shop signs, and a garden with a bronze fox, a clock and trees. The paint shop at Neon Cross and the meet at Glass Mile stay behind the garden.
- **Races** — A race closes the roads. The lights blink amber, everybody waits on the pavement, and the cars turn on the same lines as before.

**Implementation** — CrossingLayout.cs is the one table of kerbs, crossings and the clock of the lights. ScrambleCrossing.cs builds the ground, CrossingBuildings.cs the corners. CrowdWalk.cs decides where each person walks, without a scene, so quick tests can run it. CrowdShapes.cs, CityCrowd.cs and Crowd.shader draw them. TrafficRoads.cs and TrafficFlow.cs read the same clock. CrossingCheck.cs exists only in development builds. CrossingTests.cs holds nine new tests. No asset was downloaded, and there are no new junctions, roads or locks.

**Corrected during the phase** — A car behind another waiting car could reserve the next junction first, and the traffic at Night Market stood still. A slow lorry was still on the crossing when people set off, so the lights now leave seven seconds between the two. Posts, planters and low branches of the gardens reached over the edge of the road, and one house touched the Skyway beside it. The road survey found all of these.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Places -Views Cross -Player 'LocalOnly\Builds\P1-20261227-141551-263\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -HeavyRain -Player 'LocalOnly\Builds\P1-20261227-141551-263\Midnight.exe'
.\Tools\Phase1.ps1 RoadChecks -Player 'LocalOnly\Builds\P1-20261227-141551-263\Midnight.exe'
~~~

**Evidence** — All paths are under `LocalOnly/QA`.

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode tests | 165 of 165 on the finished code | `20261227-201602-630` |
| Both crossings, race starts, meets, shops, guidance and return | Passed. The test car drove through both crowds at 75 km/h and touched nobody. The smallest gap was 0.42 m | `20261227-201933-220` |
| Traffic: vehicle pictures, streets, drives, blocked lanes, bumps and the way into races | Passed on both presets | `20261227-202717-730` |
| Every race car, stock | Passed | `20261227-203421-120` |
| Moments at speed | Passed | `20261227-203555-554` |
| All 31 events, High, own weather | Passed. 23 samples, p99 at most 14.51 ms | `20261227-203758-650` |
| All 31 events, High, heavy rain | Passed. 23 samples, p99 at most 14.43 ms | `20261227-204330-653` |
| All 31 events, Low, own weather | Passed. 23 samples, p99 at most 7.61 ms | `20261227-204904-339` |
| All 31 events, Low, heavy rain | Passed. 23 samples, p99 at most 7.49 ms | `20261227-205401-662` |
| Interface screens at 720p and 1080p | Passed, 100 pictures | `20261227-205857-106` |
| Career journey and reload | Passed | `20261227-210224-779` |
| Road survey, clear roads and 31 races in free play | Passed, no recoveries. 72.8 million points of scenery checked | `20261227-210554-230` |
| Interface and road pictures | Passed | `20261227-211337-037` |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged at 30, 60 and 120 frames per second | `20261227-211108-trial` |
| Package started from its extracted ZIP | Passed | `20261227-211552-652` |

The race car check, the interface and road pictures and the package made their own builds from the same code. The tests ran in the editor. All the others ran on `P1-20261227-141551-263`.

**Races and crossings** — The target is a p99 under 16.6 ms, and every race sample met it. The checks hold High to 72 pictures a second on this laptop. With the frame cap off, the two crossings took 8.1 to 10.6 ms on High in the middle of the range, and 11.0 ms at worst, in the rain. Low took 3.0 to 3.1 ms, and 4.9 ms at worst.

**One slow run** — An earlier complete check of this phase, `20261227-193050-691`, missed the target in heavy rain on High at two places far from the crossings. R18 near the estates had a p99 of 19.18 ms and R21 at the runway 17.99 ms. The cause was not found. The same races took 14.18 and 14.17 ms in the final check.

**First start** — With warm caches, 5 of 1,197 pictures came late, and the longest took 44 ms. In P11 it was 2 of 1,200, and 50 ms.

**Packaging** — The ZIP holds 190 files in 50.3 MiB. It has no player data, logs or debug files. SHA-256 `D2E79E6D5179D30FD4FD90419D5BBB8A2F2B903E80B8CF686F021FE02177A380`.

**Limits and next step** — D: had 48.1 GiB free at the last check, against 52.7 GiB at the start of this work. Development builds take 1.4 GiB of it and evidence 2.4 GiB. No downloads, spending, new dependencies or publication. The After Hours package is the recovery build. People look simple from close up, they walk only at these two crossings, and the Skyway hides the upper floors at Neon Cross. The next phase in the table is P12, which waits for the user.

**Pending a person** — Whether the crossings feel like a great city crossing, whether the wait at the lights is too long, and whether driving through a crowd that steps aside feels right. Also driving feel, a controller, other PCs and screen shapes, and play without a network.

### P11 · After Hours · 27 December 2026

**Play** — Open `LocalOnly/Builds/MidnightAfterHours-20261227-114659-415/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive and go to Ferry Pier, where the first crew is parked. Tab opens the city map, and Q and E switch between stops, races, and meets and shops. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261227-165146-481/AfterHours.html`. Pick a race, a meet or a shop on the map and see the way there and how the place looks. The page contains its own pictures.

**Request** — The user asked to start the next phase. The phase table describes it as drive-up race starts, meets, shop discovery and route guidance, with a test of departure and return on the same streets.

**Design** — Everything that happens in the garage menus today gets a place in the city. One table, CityPlaces.cs, holds all of them, and the map, the round map, the signs and the streets read it.

| Place | Where | What the driver does |
| --- | --- | --- |
| Race start | On the start line of each race. Races that share a road share a start | Stop between the lit posts, pick a race and press Enter |
| Meet | Seven squares: Ferry Pier, Lookout, Glass Mile, Akari Pass, Terminal One, Dragon Gate and Moon Terrace | Pull up beside the parked cars and take one of the crew's races |
| Shop | Five squares: Container Yard, Neon Cross, Hangar West, Quarry Bend and Breakwater | Drive in and stop. Each shop fits its own kinds of part |

- **Return** — A race that began on the street ends on the street, at the spot where the driver accepted it. Races from the garage still return to the garage.
- **Career** — An open career race pays when it starts from the street, exactly as it does from the board. A locked one can be driven as a quick race and says so. No new locks, prices or rewards.
- **Discovery** — Meets and shops are unknown until the driver comes near. The round map shows a question mark, and the city map gives a hint. The save keeps them as records, so its format stays PM3.
- **Guidance** — The city map gains lists for races, meets and shops. A route can end at a point on a road or on a square, and arrows on the road show the way out of a junction.
- **Limits** — Parked cars, start posts and arrows belong to free drive. A race hides them. Only the meet nearest to the driver is drawn. Shops are part of the city and stand behind the 84 m circle that the road survey keeps clear.

**Implementation** — CityPlaces.cs holds the table of places. CityStops.cs decides what happens when the player stops at one, keeps the finds and brings the driver back after a race. StreetPlaces.cs builds the start lines, meets, shops and arrows. CityRoads.cs can now plan a route whose last turn is a legal one. The garage stage serves as the inside of every shop, with the same prices and the same save operation. PlacesCheck.cs exists only in development builds, and PlaceTests.cs holds six new tests. No shader changed and no asset was downloaded. A web search found no company with the names of the shops.

**Corrected during the phase** — The route to a start line could end with a turn the driver cannot make. A place that was found less than 20 seconds after another save was not stored until later. The arrows were hidden from an approaching driver, so they now begin 44 m before the junction and follow the line of the traffic round it. The arrows to Moon Terrace stopped a little before the meet and now reach it.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Places -Player 'LocalOnly\Builds\P1-20261227-104942-161\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -Player 'LocalOnly\Builds\P1-20261227-104942-161\Midnight.exe'
.\Tools\Phase1.ps1 RoadChecks -Player 'LocalOnly\Builds\P1-20261227-104942-161\Midnight.exe'
~~~

**Evidence** — All paths are under `LocalOnly/QA`.

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode tests | 156 of 156 on the finished code | `20261227-165003-236` |
| Places: departure and return, 27 starts, 12 meets and shops, guidance and speed | Passed. The car came back to the same spot and direction in both runs, with 0.00 m of difference | `20261227-165146-481` |
| Traffic: vehicle pictures, streets, drives, blocked lanes, bumps and the way into races | Passed on both presets | `20261227-165818-626` |
| Every race car, stock | Passed | `20261227-170521-418` |
| Moments at speed | Passed | `20261227-170700-479` |
| All 31 events, High, own weather | Passed. 23 samples, p99 at most 14.40 ms | `20261227-170905-097` |
| All 31 events, High, heavy rain | Passed. 23 samples, p99 at most 14.38 ms | `20261227-171439-676` |
| All 31 events, Low, own weather | Passed. 23 samples, p99 at most 7.49 ms | `20261227-172014-063` |
| All 31 events, Low, heavy rain | Passed. 23 samples, p99 at most 7.47 ms | `20261227-172508-550` |
| Interface screens at 720p and 1080p | Passed, 100 pictures | `20261227-173004-180` |
| Career journey and reload | Passed | `20261227-173328-644` |
| Road survey, clear roads and 31 races in free play | Passed, no recoveries. 72.6 million points of scenery checked | `20261227-173656-776` |
| Interface and road pictures | Passed | `20261227-174436-280` |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged at 30, 60 and 120 frames per second | `20261227-174208-trial` |
| Package started from its extracted ZIP | Passed | `20261227-174649-516` |

The race car check, the interface and road pictures and the package made their own builds from the same code. The tests ran in the editor. All the others ran on `P1-20261227-104942-161`.

**Races and places** — The target is a p99 under 16.6 ms, and every race sample met it. The checks hold High to 72 pictures a second on this laptop. With the frame cap off, the twelve meets and shops took 6.5 to 9.1 ms on High and 2.3 to 3.6 ms on Low in the middle of the range.

**First start** — With warm caches, 2 of 1,200 pictures came late, and the longest took 50 ms.

**Packaging** — The ZIP holds 190 files in 50.3 MiB. It has no player data, logs or debug files. SHA-256 `13A4664C2B4B189AF51853F7CB11437C39274D971B5E068FD267F6AE1552FCA3`.

**Limits and next step** — D: had 52.8 GiB free at the last check, against 58 GiB at the start of this phase. Development builds take 0.8 GiB of it and evidence 0.9 GiB. The rest was not traced. No downloads, spending, new dependencies or publication. The North Crest package is the recovery build. Meets have parked cars and no people. Only the map, the signs and the arrows guide the driver, so there is no spoken guidance. The next phase in the table is P12, which waits for the user.

**Pending a person** — Whether it is easy to stop in the right place, whether the arrows help or distract, and whether the meets feel alive. Also driving feel, a controller, other PCs and screen shapes, and play without a network.

### P9.8b · North Crest · 26 and 27 December 2026

**Play** — Open `LocalOnly/Builds/MidnightNorthCrest-20261226-202322-180/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive, open the map with Tab and pick Maple Rise. For a race, open Quick Race and go to the end of the list. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261226-203935-073/NorthCrest.html`. Pull the scroll to drive the mountain roads, pick a race to see it on the map and change the weather at the falls. The page contains its own pictures.

**Request** — The user asked to start North Crest right after Keep Left and to make the area very aesthetic. The user has not commented on Nine Bends yet, so the bends here follow the rules of that road.

**The roads** — Seven new roads, 9.28 km in total, join Lantern Summit to Akari Pass through four new junctions. The city now has 92.42 km of streets, 63 roads and 35 junctions.

| Road | km | What the driver sees |
| --- | ---: | --- |
| 5–6, Lantern Summit to Maple Rise | 0.90 | A forest of red and gold maples with stone lanterns and falling leaves |
| 6–7, Maple Rise to Mirror Lake | 2.03 | The edge of the gorge, a red bridge of 128 m in front of the falls, and the way down to the lake |
| 7–9, Mirror Lake to Crane Saddle | 1.25 | The lake shore and a gallery in the cliff, open on one side for 212 m |
| 8–7, Moon Terrace to Mirror Lake | 1.41 | Hairpins of at least 44 m radius down to the water |
| 6–8, Maple Rise to Moon Terrace | 1.50 | A fast road along the crest through silver grass, with the lights of the whole city below |
| 8–9, Moon Terrace to Crane Saddle | 1.32 | Long bends on the ridge with a view on both sides |
| 9–O, Crane Saddle to Akari Pass | 0.87 | Tall cedars |

**The sights** — The falls drop 70 m in five strands into a pool, and the hillside in front of them is shaped like a bowl so that drivers see them from the road. A zigzag walkway leads to a pavilion that floats on the lake. From the shore the moon stands behind it and draws a path of light on the water. Moon Terrace has a round gate that frames the moon. Two stone cranes stand at Crane Saddle. Each junction has a painting in road paint that glows a little: a maple leaf, rings on water, the phases of the moon and a paper crane. Banks of mist drift over the lake. In the mountains the sky is darker and shows more stars, because the street light is far away. All of it is an original design.

**Races** — Four Quick Race events, R28 to R31. Existing races, medal times, career and saves are unchanged. The test driver finished R29 in 174.67 s, so its gold time of 179 s is a starting point for a human driver. A little traffic uses the new roads in free drive.

**Implementation** — NorthLand.cs shapes the mountains, the gorge, the bowl and the lake. NorthCrest.cs builds the roads, rails, planting, the bridge and the gallery. NorthWaters.cs builds the lake, the falls, the shore, the terraces and the woods. CrestArt.cs holds the paintings. NorthWater.hlsl draws water, falls and valley mist, and NightLight.hlsl the mountain sky. Falling leaves and mist sheets are part of CityWeather.cs and NightAir.shader. Both surface lists were recorded again. No asset was downloaded.

**A stricter road survey** — The road check used to look for scenery in the way only at the harbour and the airport. It now looks at everything that is drawn anywhere in the city, and measures from the nearest point of the road, so that it also works on a climb. Branches may reach over a road from 3.3 m up, which is above the camera, and leaves may brush the last 1.8 m beside the edge. The five-way market keeps its own test. The survey of the finished build looked at 72 million points.

**Corrected during the phase** — Some pixels on the falls were broken and shone white, because the front and the back of the water shared their corners and cancelled out. Moonlight reached the mountains only on dry nights and now also shines on wet streets. The older forest of Akari Pass had planted cedars on the cliff and in the pool. Trees blocked the view of the falls from the road. Two older landmarks stood in the way of the new roads: the relay tower at Akari Pass and Lantern Hall at Lantern Summit. A test found the tower, a search for the same fault found the hall, and each has a new place beside its junction. The survey then showed maple branches that hung as low as 3.1 m over the lanes, so these maples now fork higher. One part of the traffic check failed now and then: its driver raced at a standing car without steering, and in about one of 200 runs the car wandered into the kerb rail before it got there. The traffic itself was right. The test driver now holds the lane, and 200 of 200 repeats reached the car.

**Graphics memory** — A comparison with the Keep Left build, in turns, showed city views that took up to twice as long, although nothing of North Crest was in the picture. The cause was a full graphics card. Two test games that stopped responding during Keep Left still held 1.85 GB of its 4 GB, and the new mountains needed 300 MiB more. When the card is full while the city goes up, Windows puts one stretch of the scenery into the memory of the computer, where the card reads it about six times slower. Which stretch depends on the order of building, so the slow place moved from build to build and also explains the slow places of Keep Left. Two things follow. Every corner of the scenery now takes 20 to 28 bytes instead of 24 to 36, and most index lists are half as long, so the game needs about 1,100 MiB of graphics memory again, the same as before North Crest. And the new development flag `-midnightFetch` reads all scenery in the order it was built and counts the slow groups. With a second game open beside it, the slow stretch began at group 23 instead of 64 of 107. With room on the card, none was slow, and three places in High took 10.3, 10.2 and 9.7 ms: the tea-house village, the start of R01 and its market. Before, the village had taken up to 18.7 ms and the start up to 17.7 ms. Reserving memory before the building was tried and did not help, so it is not in the game. The last comparison in turns, with room on the card, is in `20261227-023000-memory`. The 28 views that both builds share averaged 6.40 and 6.46 ms on Keep Left and 6.45 and 6.54 ms on North Crest.

**A test that listened to the mouse** — The menu check presses arrow keys. When a hand moved the real mouse over the window at that moment, the highlight jumped to the row below it and the check failed, twice this evening. While a check presses keys, the menus now ignore the mouse. The published game is unchanged in this.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Outlook -Views 'North' -Player 'LocalOnly\Builds\P1-20261226-193155-411\Midnight.exe'
.\Tools\Phase1.ps1 Weather -Views '(Falls|Lake|Maples)$' -Player 'LocalOnly\Builds\P1-20261226-193155-411\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -Player 'LocalOnly\Builds\P1-20261226-193155-411\Midnight.exe'
.\Tools\Phase1.ps1 RoadChecks -Player 'LocalOnly\Builds\P1-20261226-193155-411\Midnight.exe'
~~~

**Evidence** — All paths are under `LocalOnly/QA`.

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode tests | 150 of 150 on the finished code | `20261227-013208-796` |
| Traffic: vehicle pictures, streets, drives, blocked lanes, bumps and the way into races | Passed on both presets, 64 pictures | `20261227-013402-063` |
| Every race car, stock | Passed | `20261227-014120-409` |
| Moments at speed | Passed | `20261227-014305-008` |
| All 31 events, High, own weather | Passed, no recoveries. 23 samples, p99 at most 14.44 ms | `20261227-014510-764` |
| All 31 events, High, heavy rain | Passed, no recoveries. 23 samples, p99 at most 14.34 ms | `20261227-015045-346` |
| All 31 events, Low, own weather | Passed, no recoveries. 23 samples, p99 at most 7.63 ms | `20261227-015619-564` |
| All 31 events, Low, heavy rain | Passed, no recoveries. 23 samples, p99 at most 7.48 ms | `20261227-020116-635` |
| Interface screens at 720p and 1080p | Passed | `20261227-020614-584` |
| Career journey and reload | Passed | `20261227-020929-738` |
| Road survey, clear roads and 31 races in free play | Passed, no recoveries. 72.4 million points of scenery checked | `20261227-021302-627` |
| Interface and road pictures | Passed | `20261227-022048-925` |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged at 30, 60 and 120 frames per second | `20261227-021818-trial` |

All of these except the tests, the interface pictures and the package ran on `P1-20261226-193155-411`, built from the finished code.

**Races** — The target is a p99 under 16.6 ms. All 31 events finished on both presets, in their own weather and in heavy rain, without a recovery. For the first time every sample met the target on High as well, with 14.44 ms as the highest. Low stayed at 7.63 ms or less. The checks hold High to 72 pictures a second on this laptop, whose screen runs at 60 Hz.

**First start** — With an empty shader cache, 15 of 1,189 pictures came late, and the longest took 34 ms.

**Pictures** — The page shows pictures of `P1-20261226-142931-743`, which has the same streets and scenery but not the smaller vertex format. The same views of the finished code are in `20261227-022634-219` and look the same.

**Packaging** — The ZIP holds 190 files in 50.3 MiB and matches its folder. It has no player data, logs or debug files. SHA-256 `B3DAEB3D10C10C1820419322C2E6D9E9353E7FEDDE9A14637356E2CD21342727`.

**Limits and next step** — D: had 50.1 GiB free at the last check, after 59.1 GiB at the end of P10. Most of the difference is development builds and evidence from this phase. No downloads, spending, new asset or publication. The Keep Left package is the recovery build. While preparing offline checks, the .NET tools created a development certificate in the user's Windows account. The game does not use it. The two hung test games are still listed by Windows and go away with the next restart. The planned map is now complete, so the next phase is for the user to choose.

**Pending a person** — A drive of all seven roads in both directions: whether the bends feel right, whether the views come at the right moment, and whether the gold time of R29 is fair. Also controller, other PCs and screen shapes, and play without a network.

### P10 · Keep Left · 26 December 2026

**Play** — Open `LocalOnly/Builds/MidnightKeepLeft-20261226-123308-113/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive and leave the garage. Settings has a new row, Traffic, with Normal, Busy, Light and Off. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261226-174733-422/KeepLeft.html`. Drag across a street to compare it empty and busy, look at each vehicle, and leave a car on a small road to see how the others get past. The page contains its own pictures.

**Request** — On 25 December the user asked to start moving traffic. On 26 December the user asked to finish it and then start North Crest.

**On the road** — Eight kinds of vehicle drive around the player: taxi, saloon, compact, people carrier, van, minibus, lorry and double-decker. Each district has its own mix. The most at one time is 54 on Busy, 34 on Normal and 16 on Light, or 36, 22 and 11 on the Low preset. All of them are original designs with invented operators.

**How they drive** — Everybody keeps left. Open junctions work as roundabouts, where a car that joins the inner circle gives way. At Neon Market cars cross one by one. Drivers keep a gap, slow down for bends, brake for the player and move aside for a car that comes towards them on the wrong side. A car left in a lane makes the first driver wait for space in the next lane and then pass. After a bump a vehicle slides with its real weight, waits a moment and drives on.

**Races** — Traffic belongs to free drive only. The streets are cleared for the garage, the grid, the race and its result, and fill again on the first step back in free drive. Routes, medal times, rivals and saves are unchanged.

**Implementation** — TrafficRoads.cs draws lanes and turns for every street and junction. TrafficFlow.cs decides where each vehicle drives and knows nothing about scenes, so quick tests can run it. TrafficCar.cs gives each one a body with weight. TrafficShapes.cs builds the vehicles and a light version for the distance. TrafficLights.cs draws lamps, light on the road and shadows in one call. CityTraffic.cs joins them to the game. NightTraffic.shader and a traffic finish in CarMaterials.hlsl are new, and both surface lists were recorded again. TrafficCheck.cs exists only in development builds. No asset was downloaded.

**Corrected during the phase** — A driver that steered round the player at the mouth of the Skyway could touch the car in the next lane. Drivers now return only into a free gap and wait before a junction. A driver in the kerb lane swerved for a player who only passed close by. A van could reach a saloon that was still pulling in. Three lines in the check itself were wrong and reported faults that did not exist.

**A slower screen** — The laptop screen was set to 60 Hz during these checks, against 144 Hz before. At 60 Hz every picture waits 16.7 ms for the screen, which hides the real time. The race check now turns that wait off on screens below 72 Hz and says so in its log. The race times below are therefore free-running and cannot be compared one to one with P9.6c.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Traffic -Player 'LocalOnly\Builds\P1-20261226-114716-280\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -Player 'LocalOnly\Builds\P1-20261226-114716-280\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -HeavyRain -Player 'LocalOnly\Builds\P1-20261226-114716-280\Midnight.exe'
.\Tools\Phase1.ps1 RoadChecks -Player 'LocalOnly\Builds\P1-20261226-114716-280\Midnight.exe'
~~~

**Evidence** — All paths are under `LocalOnly/QA`.

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode tests | 141 of 141 on the finished code | `20261226-174527-731` |
| Traffic: vehicle pictures, streets, drives, blocked lanes, bumps and the way into races | Passed on both presets, 64 pictures | `20261226-174733-422` |
| Every race car, stock | Passed | `20261226-175506-639` |
| Moments at speed | Passed | `20261226-175641-666` |
| All 27 events, High, own weather | Passed, no recoveries. 20 samples, p99 at most 16.22 ms apart from 4 slow, see below | `20261226-175900-708` |
| All 27 events, High, heavy rain | Passed, no recoveries. 20 samples, p99 at most 16.32 ms apart from 1 slow, see below | `20261226-180346-310` |
| All 27 events, Low, own weather | Passed, no recoveries. 20 samples, p99 at most 8.01 ms | `20261226-180833-667` |
| All 27 events, Low, heavy rain | Passed, no recoveries. 20 samples, p99 at most 6.71 ms | `20261226-181249-936` |
| Interface screens at 720p and 1080p | Passed | `20261226-181654-245` |
| Career journey and reload | Passed | `20261226-181949-916` |
| Road survey, clear roads and 27 races in free play | Passed, no recoveries. 7.8 million points of scenery checked | `20261226-182308-337` |
| Interface and road pictures | Passed | `20261226-182939-940` |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged at 30, 60 and 120 frames per second | `20261226-182721-trial` |

All of these except the tests, the interface pictures and the package ran on `P1-20261226-114716-280`, built from the finished code.


**Races** — The target is a p99 under 16.6 ms. All 27 events finished on both presets in both kinds of weather without a recovery. Low stayed far below the target, at 8.01 ms or less. High missed it at four places in its own weather, with 19.62 ms as the highest, and at one in heavy rain. A repeat at a steady 72 pictures a second, in `20261226-183556-166`, missed it at two places, both on R01 by the market. That run counts as incomplete in its own log only because the event list had already grown for the next phase.

**A warm laptop** — Traffic is not on the road in a race, so the earlier build was measured again beside this one, in turns, in `20261226-184600-heat`. In the second pass the 28 views averaged 10.48 ms on Salt and Steel and 10.45 ms on Keep Left. The slowest view, the start grid, took 17.84 and 17.78 ms. So the slowdown since P9.6c does not come from traffic. At first heat looked like the cause, since the graphics chip stood at 88 °C. P9.8b found a better explanation: two test games that had stopped responding still held 1.85 GB of graphics memory during both measurements.

**What traffic costs** — Standing at the same spot with the frame cap off, without and with traffic on Normal, in milliseconds.

| View | Empty | With traffic |
| --- | --- | --- |
| High, Neon Market | 9.87 | 10.24 |
| High, Garage Quay | 13.05 | 13.65 |
| High, Neon Market in rain | 10.60 | 11.09 |
| Low, Neon Market | 5.24 | 5.60 |
| Low, Garage Quay | 4.22 | 4.65 |

**Many drives without a picture** — The same driving code also ran outside the game, where a drive takes seconds. All 112 lanes of the city, 126.7 km in total, passed without a touch. So did 192 cases of a blocked lane and 24 of a parked player. When the player raced through at far more than the limit, 1 of 10 drives ended in a bump ahead of the player.

**Packaging** — The ZIP holds 190 files in 50.2 MiB and matches its folder. It has no player data, logs or debug files. SHA-256 `EEDB4BC90B9FFE79C5873D30A3838DD4C10089630A888E8B36327C936871FE70`.

**Limits and next step** — D: had 59.1 GiB free at the last check. No downloads, spending, new dependencies or publication. The Salt and Steel package is the recovery build. The original music folder now also holds Last_Exit_to_Summer and Midnight_Light, added by the user. They are untouched and the game does not play them yet. Two development players that stopped responding are still listed by Windows and hold ten files of old test builds. They go away with the next restart. Next is P9.8b North Crest, which the user has asked for.

**Pending a person** — How the traffic feels to drive through, whether Normal is the right amount, how engines and horns sound, plus controller, other PCs and screen shapes, and play without a network.

### Storage cleanup · 26 December 2026

At the user's request, 12.5 GB was freed on D:, which left 61.4 GB free. The user approved the list first. It is kept in `LocalOnly/Temp/space/CleanUpList.txt`.

- 58 older development builds went. These remain: `P1-20261222-125923-974` for Dragon Gate, `P1-20261222-144015-602` for Night Line, `P1-20261222-192130-968` for Living Skyline, `P1-20261222-190528-457` as evidence for the crash on closing, `P1-20261223-145805-356` for Plum Rain, `P1-20261225-062553-053` and `P1-20261225-063123-928` for Stone and Cedar, and `P1-20261225-092807-185` for Salt and Steel. Older entries name players that no longer exist.
- 3,028 test pictures went that no page or note uses. Every log, result and comparison page stayed.
- Five unpacked previews went after a file-by-file comparison with their ZIPs: Living Skyline, Night Line, Plum Rain, Slipstream, and Stone and Cedar. Extract the ZIP to play one of them.
- Scratch pictures and caches of finished phases went from `LocalOnly/Temp`.
- Afterwards all 21 ZIPs, 18 comparison pages, the Git history and the original music were checked and intact.

### Storage cleanup · 22 December 2026

At the user's request, 12.53 GiB was freed on D:, which left 84.6 GiB free. The cleanup removed 79 development builds, 15 unpacked previews and the two Unity installers in `LocalOnly/Downloads`.

- Every packaged preview keeps its ZIP. All 15 were compared with their folders file by file before removal. Where an older entry below names an unpacked preview, extract its ZIP.
- Two development players remain, `P1-20261222-144015-602` for Night Line and `P1-20261222-125923-974` for Dragon Gate. Older entries name players that no longer exist. Use one of these two with `-Player`.
- Setup-Phase1.cmd needs a fresh download of the installers only if Unity has to be installed again.
- Test evidence in `LocalOnly/QA`, the Unity installation and the `Library` cache were kept. All 90 Edit Mode tests passed afterwards in `20261222-210752-680`.

### P9.6c · Salt and Steel · 25 December 2026

**Play** — Open `LocalOnly/Builds/MidnightSaltAndSteel-20261225-151450-568/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive and open the city map with Tab. Set H for the port, F for the Skyway, S then T for the bay, and V then Y for the airport. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261225-203843-311/SaltAndSteel.html`. Pick a place and drag across the picture to compare before and now. A small demo explains the check that keeps roads clear. The page contains its own pictures.

**Request** — On 25 December the user asked to start P9.6c, the last of the district rebuilds.

**South Docks, G–H–I** — Drawn from Hong Kong's container port. Godowns, box depots, a lorry park and a fuel station stand beside the road. Behind them lie container stacks under rubber-tyred gantries, ship cranes, two container ships and floodlight masts. The ferry hall at H has a clock tower and piers with ferries.

**Skyway, D–F** — Drawn from Tokyo's elevated expressways. Towers now stand close on both sides, with office windows level with the deck. Noise walls, sign gates in green, arrow boards on the bends and emergency phone boxes line the road.

**East Harbour, Q–U** — Drawn from Hong Kong's waterfront estates and Tokyo Bay. Estates in painted colours repeat along R–F, I–S and part of R–S, each with shops, a ball court or a bus station at its foot. More blocks stand on cut slopes above the hill roads. A promenade with palms, a marina, a cable bridge with two pylons, a breakwater, a lighthouse and a new observation wheel follow the water.

**Airport, V–W–X–Y** — The roads now cross an island instead of open water. It has a runway with lights, two aprons with parked aircraft, a glass terminal nearly 1.5 km long beside W–V, car parks, nine cargo sheds, hangars, a fuel farm, a control tower and an old airliner on show at Y. The six airline names are invented. Halcyon and Meridian turned out to be the names of real airlines, so aircraft and ships no longer carry them.

**Check for clear roads** — RoadChecks now tests the new scenery point by point against the space above every road and junction, 13.6 m to each side and up to 5.4 m high. It names the road and the place and fails if anything reaches in. The final build passed with 7.8 million points.

**Unchanged** — Road lines, widths, collision walls, routes, medal times and saves. The new scenery has no collision and stands behind the existing rails.

**Implementation** — Shoreline.cs runs the four builders in steps and holds shared parts such as fences, lamps, masts, palms and shelters. SouthDocks.cs, Skyway.cs, EastHarbour.cs and Airport.cs build one district each. ShoreCheck.cs holds the check for clear roads and exists only in development builds. DistrictLayout plans the towers beside the Skyway and more godowns at the docks. The old towers and airport blocks in OuterDistrict.cs are gone. No shader changed, so the recorded surface lists still apply. No asset was downloaded. PresetChecks measures six new places: R04-Docks, R04-Skyway, R18-Bridge, R18-Estates, R20-Terminal and R21-Runway.

**Corrected during the phase** — The new check found a runway floodlight standing in the road from X to Y, tree crowns hanging into R–F and I–S, and a quay wall inside the ferry tunnel. Its first version stopped after 40 lines and so hid the floodlight. It now prints one line for each place. Aircraft and terminal glass first came out flat and grey, the airport fences shimmered in the distance and a taxi sign had no X, because that letter was missing from the sign sheet. Hill blocks showed bare black bases.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Outlook -Views 'Docks|Sky|East|Air' -Player 'LocalOnly\Builds\P1-20261225-092807-185\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -Player 'LocalOnly\Builds\P1-20261225-092807-185\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -HeavyRain -Player 'LocalOnly\Builds\P1-20261225-092807-185\Midnight.exe'
.\Tools\Phase1.ps1 RoadChecks -Player 'LocalOnly\Builds\P1-20261225-092807-185\Midnight.exe'
~~~

**Evidence** — All paths are under `LocalOnly/QA`.

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode tests | 124 of 124 on the finished code | `20261225-152707-846` |
| Pictures of the four districts | 77 on High and 17 on Low | `20261225-203843-311` |
| All 27 events, High, own weather | Passed, no recoveries. 20 samples, p99 at most 14.28 ms | `20261225-204122-260` |
| All 27 events, High, heavy rain | Passed, no recoveries. 20 samples, p99 at most 13.95 ms | `20261225-204609-333` |
| All 27 events, Low, own weather | Passed, no recoveries. 20 samples, p99 at most 6.97 ms | `20261225-205057-559` |
| All 27 events, Low, heavy rain | Passed, no recoveries. 20 samples, p99 at most 6.96 ms | `20261225-205513-115` |
| Interface screens at 720p and 1080p | Passed | `20261225-205929-403` |
| Career journey and reload | Passed | `20261225-210218-914` |
| Road survey, clear roads and 27 races in free play | Passed, no recoveries. 7.8 million points of scenery checked | `20261225-210529-928` |
| Interface and road pictures | Passed | `20261225-211152-710` |
| First start into the garage and a first race in heavy rain, High | Passed. 2 of 1,440 frames took longer than 25 ms, the slowest 35 ms | `20261225-210935-trial` |
| Release package, start-up test | Passed | `20261225-211440-720` |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged at 30, 60 and 120 frames per second | `20261225-210935-trial` |

All of these except the tests, the interface pictures and the package ran on `P1-20261225-092807-185`, built from the finished code.


**Races** — The target is a p99 under 16.6 ms. All 80 samples met it on the first run, so nothing had to be repeated. The highest p99 was 14.28 ms on High, at 72 frames per second, and 6.97 ms on Low, at 144. The six new places are part of these numbers. Peak memory was 944 MiB on High and 892 MiB on Low, against 922 and 865 MiB in P9.6b.

**Interrupted run** — The desktop app closed during the first picture run of the final build. No project file was lost. The pictures were taken again from the start and every later check ran once, on the same build.

**Frame times** — Standing still on High with the frame cap off, before and now, in milliseconds. The two sets were not taken in turns, so a difference of a few tenths may be heat.

| View | Before | Now | Now, p95 |
| --- | --- | --- | --- |
| South Docks, average of 14 views | 5.52 | 5.97 | |
| Slowest there, Ferry Pier looking north | 7.27 | 7.51 | 7.64 |
| Skyway, average of 10 views | 6.53 | 6.95 | |
| Slowest there, Glass Mile below the deck | 8.81 | 8.59 | 8.82 |
| East Harbour, average of 27 views | 5.57 | 5.81 | |
| Slowest there, R to F | 6.83 | 7.84 | 8.05 |
| Airport, average of 22 views | 5.13 | 5.34 | |
| Slowest there, V to W at the terminal | 5.82 | 6.39 | 6.58 |

**Size** — The harbour, the airport and the towers beside the Skyway add about 3.5 million corner points and 1.1 seconds of building time behind the loading picture. Most of them are estates and hill planting. Started in turns, twice each, the game was ready after 17.9 seconds on average, against 16.4 for the P9.6b build and one reading of 14.2 in P9.7. Keep an eye on this in the next phases.

**Packaging** — The ZIP holds 190 files in 50.1 MiB and matches its folder. It has no player data, logs or debug files. SHA-256 `7FAFFA3B6287A037372971C6F2E46A743B7396FB9821DFCC69726174F1B1FB5B`.

**Limits and next step** — D: had 49.3 GiB free at the last check, against 54 GiB at the start of this phase. No downloads, spending, new dependencies or publication. Nothing is committed. The Stone and Cedar package is the recovery build. Every district now has its own character. Next is P9.8b North Crest after a drive on Nine Bends, or P10 with moving traffic.

**Names to review** — Halcyon and Meridian still stand on some office towers, where an earlier phase put them, and on the Skyway sign gates. Meridian is also on one board in East Harbour. There they name a building or a direction and not an airline. They are common words that several real companies use, so they should be replaced before any public release.

**Pending a person** — Whether the drive through the four districts feels right at speed, plus controller, sound, other PCs and screen shapes, and play without a network.

### P9.6b · Stone and Cedar · 25 December 2026

**Play** — Open `LocalOnly/Builds/MidnightStoneAndCedar-20261225-070959-173/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive, open the city map with Tab and set A, B or C for Ridge Heights or O for Akari Pass. From O, turn back for the view over the city, then go down to Z for the tea house. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261225-121813-056/StoneAndCedar.html`. Pick a place and drag across the picture to compare before and now. A small demo shows how far trees become simpler. The page contains its own pictures.

**Request** — On 25 December the user chose Ridge Heights as the next phase.

**Ridge Heights** — Drawn from Hong Kong's hillside housing. Slim towers of 34 to 50 floors stand on shop floors and parking decks above A–B and B–C. Old stone walls hold the slope between them, with buttresses, drain holes and fig trees whose roots hang down the blocks. Covered stairs with an escalator climb the hill. On the other side of the road, terraces with benches look over the lower city. A covered footbridge on each road joins a stairway to a terrace. Far towers in front of the terraces stay low, so the view is open.

**Akari Pass** — Drawn from the mountain roads west of Tokyo. Nine roads, J–N, N–O, O–P, P–Q, N–A, B–Z, Z–O, Z–P and P–C, now run through cedar forest, maples, broadleaf woods and a windy crest with pines and tall grass. A mossy wall holds the uphill side. A steel guard rail with coloured markers follows the drop. Concrete beams hold the steepest cuttings. There are lay-bys with lit drinks machines, orange mirrors on the bends, two red gates over the road, a shrine at O and a tea house with a car park at Z.

**Mountains** — The land beside each pass rises on one side and falls on the other. Forest covers the hills up to 820 m from the roads, and only Ridge Heights climbs them. The hills in front of the lookouts at O and P are lower, so the city is in view, and a test keeps it that way.

**Parked cars** — Every parked car and taxi in the city has a shaped body, round wheels, window pillars and number plates in place of boxes.

**Unchanged** — Road lines, widths, collision walls, routes, medal times and saves. The guard rail stands in front of the same invisible wall that stopped the car before.

**Implementation** — RidgeHeights.cs builds the towers, walls, stairs, terraces and bridges. AkariPass.cs builds the roads, forest, lay-bys, shrine and tea house. DistrictLayout plans the plots of A–B–C with four new styles. CityLandscape shapes the slopes in Passes, Harbour and Lookouts. NearestRoad now covers every road through a grid of 64 m squares. No shader changed, so the recorded surface lists still apply. No asset was downloaded. PresetChecks has a new `-Routes` option that drives only the events whose IDs match, and three new samples: R12-Ridge, R17-Forest and R17-Maples.

**Corrected during the phase** — Fir trees stood on the Lookout junction, because the tree planter knew only the western roads. The first mountains behind the passes were bare and carried city towers on their tops, and one of them hid the city from the lookout at O. Cedar trunks were too thick and too red. A few lone blocks seemed to float on the slope below C, which is now a wood with a lamp-lit path. The first round wheels cost too many corner points and were made simpler. The test for the harbour side failed twice until the terraces were wide enough. The title screen still carried the last phase name, found in the final picture check.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Outlook -Views 'HighRidge|HighAkari' -Player 'LocalOnly\Builds\P1-20261225-063123-928\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -Player 'LocalOnly\Builds\P1-20261225-063123-928\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -OnlyPreset High -HeavyRain -Player 'LocalOnly\Builds\P1-20261225-063123-928\Midnight.exe'
.\Tools\Phase1.ps1 RoadChecks -Player 'LocalOnly\Builds\P1-20261225-063123-928\Midnight.exe'
~~~

**Evidence** — All paths are under `LocalOnly/QA`.

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode tests | 122 of 122 on the finished code | `20261225-131153-724` |
| Pictures of both districts | 58 on High and 15 on Low. Those that changed most were reviewed in sheets | `20261225-121813-056`, `20261225-121326-785` |
| All 27 events, High, own weather | Passed, no recoveries. One slow sample, see below | `20261225-122612-351` |
| All 27 events, High, heavy rain | Passed, no recoveries | `20261225-123649-935` |
| All 27 events, Low, own weather | Passed, no recoveries | `20261225-124114-702` |
| All 27 events, Low, heavy rain | Passed, no recoveries. Two slow samples, see below | `20261225-124518-351` |
| Interface screens at 720p and 1080p | Passed | `20261225-124934-516` |
| Career journey and reload | Passed | `20261225-125228-486` |
| Road survey and 27 races in free play | Passed, no recoveries | `20261225-125548-603` |
| Interface and road pictures | Passed | `20261225-130711-298` |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged at 30, 60 and 120 frames per second | `20261225-131153-724` |

The races ran on `P1-20261225-062553-053` (High, own weather) and `P1-20261225-063123-928` (the rest). The only later change to the game is the phase name on the title screen.

**Races** — The target is a p99 under 16.6 ms. On High every other sample was 14.28 ms or less, at 72 frames per second. On Low every other sample was 13.90 ms or less, and most were near 7 ms. Peak memory was 922 MiB on High and 865 MiB on Low, against 914 and 850 MiB before.

**Slow samples** — Three samples missed the target once and passed when repeated.

| Sample | First run, p99 | Repeats, p99 | Reading |
| --- | --- | --- | --- |
| R12 in Ridge Heights, High | 69.50 ms | 13.90 ms in 5 repeats, 13.92 ms in heavy rain | Windows reset the display clock of the game window in the same sample. The cause is not proven |
| R17 at the maples, Low, heavy rain | 18.69 ms | 7.17, 7.22 and 10.00 ms | A large desktop app started at that second |
| R18 on the coast, Low, heavy rain | 44.81 ms | 7.17, 7.22 and 8.05 ms | The same app start. R18 does not pass through either district |

**Frame times** — Standing still on High with the frame cap off, before and now, in milliseconds. The two sets were not taken in turns, so a difference of a few tenths may be heat.

| View | Before | Now | Now, p95 |
| --- | --- | --- | --- |
| Ridge Heights, average of 19 views | 5.44 | 6.64 | |
| Slowest in Ridge Heights, E to B | 6.45 | 8.08 | 8.23 |
| Akari Pass, average of 22 views | 5.21 | 6.26 | |
| Slowest in Akari Pass, O to Z | 5.97 | 7.65 | 8.10 |

**Packaging** — The ZIP holds 190 files in 50.1 MiB and matches its folder. It has no player data, logs or debug files. SHA-256 `9276a8b0d0c276677e1d77636d230ea694522cd3bae50e6d18f624d5b493c45a`.

**Limits and next step** — D: had 53.5 GiB free at the last check, against 56 GiB at the start of this phase. No downloads, spending, new dependencies or publication. Nothing is committed. The Slipstream package is the recovery build. Next is P9.8b North Crest after a drive on Nine Bends, or P9.6c with South Docks, Skyway, East Harbour and the Airport.

**Pending a person** — Whether the drive through both districts feels right at speed, plus controller, sound, other PCs and screen shapes, and play without a network.

### P9.7 · Slipstream · 25 December 2026

**Play** — Open `LocalOnly/Builds/MidnightSlipstream-20261224-232729-316/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Quick race and R18 Eastbound for speed, then Free drive for Garage Quay. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261225-035510-689/Slipstream.html`. Drag across each picture to compare motion blur on and off, and Garage Quay before and after. Two small demos explain the streaks and the first start.

**Speed** — On High the street streaks with the real movement of the camera while all four cars stay sharp. Settings has Motion blur with Full, Soft and Off. The camera falls back under power, closes in under braking, leans slightly into bends and sees up to 7.5 degrees wider at speed. Steady camera turns all of that off.

**Light and loading** — Nine lamps hang over the middle of Garage Quay, eight in a ring and one in the centre. The city is now built in small steps behind a loading picture that shows a tram line filling up. Meanwhile the graphics card prepares every surface from a recorded list. In the first-start check the longest frame fell from 13.4 s without the list to 0.03 s with it.

**Room on R01** — Half-size contact shading, fewer samples for faint reflections and the long lamp list only within 42 m save 0.76 ms on average (8.15 against 8.91 ms, six views, three alternating rounds against the P9.5 build). Motion blur costs 0.3 to 0.7 ms at speed.

**Frame pace** — A High picture takes 7 to 10 ms, which falls between two refreshes of a 144 Hz screen. Frames then arrived 7 to 17 ms apart, and p99 passed 16.6 ms on several routes with this build and with the P9.5 build on the same day. High now waits for every second refresh on a fast screen, a steady 72 pictures a second at 144 Hz. The setting Frame pace offers Fastest for the old behaviour. Low and 60 Hz screens do not change.

| Check | Result |
| --- | --- |
| Edit Mode tests | 120 of 120, `20261225-052434-089` |
| All 27 races on High | No recoveries. p99 at most 13.94 ms on all 11 samples, `20261225-045621-332` |
| All 27 races on High, heavy rain | No recoveries. 10 of 11 samples at most 13.93 ms, one at 20.78 ms, `20261225-050056-148` |
| All 27 races on Low, own weather and heavy rain | No recoveries. p99 at most 6.98 ms, `20261225-050512-773` and `20261225-050910-847` |
| Peak memory in those races | 889 MiB High, 850 MiB Low |
| 0–100 km/h and braking | 12.4667 s and 67.09 m, unchanged, `20261225-052434-089` |
| Screens, career, roads, Look, packaged start | Passed |

**Known** — Five repeats of R01 in heavy rain on High gave p99 13.90, 13.90, 20.84, 13.95 and 20.83 ms in the first sample. Each run drops one or two frames about ten frames into that first sample, on Low as well, shortly after the check saves its first picture. The Market sample stayed at 13.95 ms in all five. The cause was not proven.

**Tried and dropped** — Working out the car headings before the lamp loop was 0.3 ms slower. Queuing only one frame raised p99 to 24 ms and more.

**Limits and next step** — D: had 55 GiB free at the last check, against about 59 GiB at the first build of this phase. No downloads, spending, new dependencies or publication. Nothing is committed. The Plum Rain package is the recovery build. Next is P9.8b North Crest after a drive on Nine Bends, or P9.6b Ridge Heights and Akari Pass.

**Pending a person** — How the motion blur, camera weight and 72 pictures a second feel in the hand, plus controller, sound, other PCs and screen shapes, and play without a network.

### P9.5 · Plum Rain · 23 December 2026

**Play** — Open `LocalOnly/Builds/MidnightPlumRain-20261223-154551-506/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. In Settings choose Weather, then Heavy rain. Choose Free drive and go from D to E. Set Weather back to Changing to give every event its own weather. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261223-210238-945/PlumRain.html`. Pick a place and a kind of weather for each side, then drag across the picture. A small demo shows why a wet road shines. The page contains its own pictures.

**Request** — On 23 December the user chose weather as the next phase.

**Five kinds of weather** — Dry, Wet streets, Rain, Heavy rain and Mist. Wet streets is the look the city has had since Lamplight, and a test keeps its numbers. With the setting on Changing, each of the 27 events has its own weather and free drive passes slowly from one kind to the next. Any other choice keeps that weather everywhere.

**On the road** — Water fills the dents in the asphalt and gathers in puddles. Lamps and signs reflect as long colours, and each drop leaves a ring. Dry roads are matt and lighter. The Ferry Tunnel, the road under the flyover and the garage bay stay dry.

**In the air** — Up to 15,000 drops fall around the camera and catch the light of the lamps they pass. Damp air gives each lamp a halo and makes headlight beams visible. Distant towers fade, and their tops stand in low cloud. Rain thins out where the player looks down the road.

**On the cars** — Rear wheels throw spray that grows with speed and with the water on the road. Beads stand on flat panels and run down the sides. A car dries slowly under cover.

**Options** — Weather and Weather effects are new rows in Settings. Reduced shows less rain, spray and glow and clears the air. It is a comfort setting and saves no time, because the mirror in the road costs the most. Low is the setting for speed. Reduce flashes also shows fewer rings, dims the drops and keeps the mist still. The event list and the start panel name the weather of each race. Older preference files still load. Weather changes the picture and the sound only. Grip, braking, medal times and saves never read it.

**Sound** — The code makes one rain loop at start-up. It follows the Effects volume and drops to about a third in the tunnel. A test checks that it is even and has no click where it repeats. No person has heard it yet.

**Implementation** — `CityWeather` holds each kind of weather as plain numbers and moves between them. It finds the roofs, draws the drops, halos, spray and beams with `NightAir.shader`, and hands the wetness and the haze to every surface through `NightWeather.hlsl`. No image, sound or other asset was downloaded.

**Lamps at the edge of a square** — The city sorts its lamps into squares of 20 m, and each square has room for 12 lamps on High and 8 on Low. In crowded streets a lamp could stop at the edge of a square. Wet asphalt showed that as a line across the road. The shine of such a lamp now fades before the edge. The light of every lamp without a place is added up at 25 points in the square and put back, so no light is lost.

**Closing fault** — The crash noted under P9.9 came back in three of four short check runs, and its cause was found. All six crash reports stop at the same step. When the game closes, Unity 6000.3.30f1 saves a cache of ready-made graphics settings after it has freed the shaders in that cache, so it reads memory that is gone. The game had already saved everything, so no progress was lost. The game now leaves through `Farewell`, which ends the process once Unity has finished with every script and before that step. After that the game was closed by the X of its window seven times, three of them with the final build. The packaged game was closed the same way twice. It always ended with exit code 0 and left no crash report. Unity's own window settings are still saved. The cache is no longer written, so the races below were measured without one. The graphics driver keeps its own cache, and that is enough. From the second start on, no picture in the first 20 seconds took longer than 35 ms, with or without a cache from Unity.

**Corrected during the phase** — The first puddles left white patches on the pavements that looked like snow. The first spray was a row of round balls and became torn mist drawn out behind the wheels. The first version of the lamp fix left a dotted pattern on the road, and the second a dark band across it on Low. A new test then showed that light stored only at the corners of a square was too weak halfway along its edges, which led to the 25 points. In mist, the glow of a street lamp ended in a straight line above the lamp. It now fades out before that line. In rain, reflections on Lantern Street had small black holes. The search for a mirror image got stuck behind columns there. It now carries on past them. The holes on Lantern Street fell from 0.31 to 0.02 per cent of the road.

**Speed** — Standing still at three places, High took 6.8 to 8.1 ms for a picture on dry streets, 8.1 to 9.3 ms on wet streets, 9.7 to 10.4 ms in heavy rain and 9.0 to 9.8 ms in mist. Low took 2.8 to 3.4 ms on dry streets and 3.6 to 4.1 ms in heavy rain. Low now draws the depth of the scene first, as High has since P9.9, so hidden walls and leaves are never shaded. Nine Low views fell from 5.15 to 3.29 ms on average and show the same picture. High pays for the weather even when it does not rain. In paired Outlook runs on wet streets the 22 High views went from 7.08 to 7.57 ms on average since P9.9, and the 6 Low views from 3.33 to 2.61 ms. Two rounds of the same player differed by up to 1 ms in a single view, so only the averages count.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 Weather -Player 'LocalOnly\Builds\P1-20261223-145805-356\Midnight.exe'
.\Tools\Phase1.ps1 Screens -Player 'LocalOnly\Builds\P1-20261223-145805-356\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261223-145805-356\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -HeavyRain -Player 'LocalOnly\Builds\P1-20261223-145805-356\Midnight.exe'
.\Tools\Phase1.ps1 CareerChecks -Player 'LocalOnly\Builds\P1-20261223-145805-356\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — All 105 editor tests passed in `20261223-205558-063`. Weather, Look, Tour, Outlook, Screens and Handling passed, with handling unchanged at 12.47 s and 67.09 m. All 27 races finished without a recovery in four sets. High `20261223-210456-728` and Low `20261223-210903-204` used each event's own weather. High `20261223-211620-124` and Low `20261223-212028-059` used heavy rain everywhere. Finish times and places were the same as in P9.9 in every set. The journey, save recovery, restore and reload checks passed in `20261223-212703-320`. RoadChecks drove every event with all its rivals to the finish in `20261223-213246-769`, also without a recovery. The turn signs could be read in every picture of heavy rain and mist. These checks ran on development players made from the same game code. The packaged game itself had only start-up and closing checks.

**Frame times** — R01 is the tightest race. In the High set with each event's own weather its p99 was 20.83 ms, over the 16.6 ms limit, because two of its 180 pictures took about that long. The race was then run by itself in turns with the P9.9 player. Four more runs gave 13.91 to 16.30 ms, against 13.90 to 14.74 ms for P9.9, and heavy rain gave 13.91 ms. Single pictures of about 20 ms turned up in both players, in three of eight samples with P9.9 and in two of eight with this build. R01 keeps the limit most of the time and has little room left, so P9.7 should win some back. A first thing to try there: for surfaces more than about 60 m away, High could read the shorter lamp list that Low uses. It is already stored beside the full one. Every other High sample had a p99 of 13.93 ms or less in its own weather, and every High sample stayed at or below 13.96 ms in heavy rain. The price shows on a 144 Hz screen. Five of eleven High samples mostly ran at 72 pictures a second in their own weather and seven in heavy rain, where P9.9 had one. In Low races most pictures took 6.95 ms, which is all that screen can show. The slowest Low p99 was 9.96 ms in R21 with its own weather and 6.99 ms in heavy rain. The longest single Low picture took 13.89 ms. Peak memory was 1,074 MiB on High and 862 MiB on Low, both in heavy rain.

**Package** — The ZIP is 50.04 MiB with SHA-256 `8F988C31EAB55B04E57E15707D6E5E76258A1FF635B0F68D38018C995257192E`. All 190 files match the extracted folder. It holds no saves, logs, fonts or separate music files.

**Limits and next step** — D: had 78 GiB free at the last check. No downloads, spending, new dependencies or publication. The Living Skyline package remains available. The very first start of this build paused once for 13.5 seconds while the driver prepared the shaders. Expect a pause like that on every new PC. P9.7 is the place to hide it behind a loading picture. No person has listened to the rain, played with a controller or read the signs at 180 km/h in this build. Other PCs, other screen shapes and play without a network are also untested. Puddles have fixed places and never grow or drain by themselves. Small flecks remain in the mirrored road where the picture holds nothing to show, for example beside the hill village. The wide junction at Garage Quay, where free drive begins, is still dark in the middle. It was just as dark before this phase, and P9.7 should light it. Wipers are not drawn, and rivals do not slow down for rain, because weather never touches the driving. P9.6b, P9.6c, P9.8b and P9.7 wait for the user's choice.

### P9.9 · Living Skyline · 23 December 2026

**Play** — Open `LocalOnly/Builds/MidnightLivingSkyline-20261222-200823-061/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive. The skyline is widest from Garage Quay looking north. Set E and then F for the office towers and street trees, and 5 then N for the cherry and maple trees. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261223-020809-385/LivingSkyline.html`. Pick a view and drag across it to compare Night Line with Living Skyline. A small demo shows why random windows looked wrong and what replaced them. The page contains its own pictures.

**Request** — The user said on 23 December that the city looked too repetitive and asked for a more natural, more realistic feel, with pictures of the South Docks skyline and Glass Mile. Both showed the same three causes. Every window was lit by its own coin toss at one brightness, distant towers were wide slabs with one dot pattern, and trees were smooth balls at equal spacing.

**Windows** — Offices light up by company. A tenant takes a run of bays over one or more floors, so lit areas form blocks, bands and dark gaps. Each has its own lamp colour and brightness, with ceilings, blinds and desks behind the glass. Homes light up by flat, with curtains, dimmer bedrooms and small bathroom windows. Dark glass reflects a city instead of turning flat black.

**Towers** — Roadside and distant towers now differ in height, plan, setbacks, crowns, balconies, facade material and roof plant. They stand on street level with shopfronts at the foot. Each building draws one of 512 finishes from its seed, so neighbours rarely match. A test checks that 400 seeds give more than 150 different finishes.

**Far skyline** — 2,314 towers gather around several centres and thin out towards the hills, in place of rows of slabs. They fade into haze with distance and small streets with lamps run between them.

**Trees** — Every tree has a trunk, limbs, shoots and sprays of leaves, grown from its own seed. There are street trees, evergreens, figs, young trees, cherries, maples, bamboo and conifers. Bushes and hedges use the same leaves. Spacing, size, lean and species vary along each street.

**Implementation** — `CityTowers` plans and builds the towers. `TowerMaterials.hlsl` works out walls and windows from the bay and floor numbers stored in the mesh, which keeps each tower light. `Foliage` draws eight leaf sprays at start-up and grows the trees. `FarCity` in NightDistrict.cs places the skyline. No image, model or other asset was downloaded.

**Corrected during the phase** — In the first pictures the far city was too dim, reflections were blotchy and bark was too pale. Lit squares of ground around the towers had hard edges from the air and became small winding streets. Shopfronts were too white and even. Small bushes looked like hollow rings and gained leaves in the middle. A new test found the bamboo spray almost empty, and it now has twice the leaves.

**Speed** — The new scenery first cost too much on High. Race R13 reached a p99 of 20.96 ms against the 16.6 ms limit. High already drew the depth of the scene once for contact shading, and it now reuses that so hidden walls and leaves are never shaded. Reflections on glass stop at 440 m instead of 620 m. R13 fell to 14.07 ms.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 Outlook -Player 'LocalOnly\Builds\P1-20261222-192130-968\Midnight.exe'
.\Tools\Phase1.ps1 Tour -Player 'LocalOnly\Builds\P1-20261222-192130-968\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261222-192130-968\Midnight.exe'
.\Tools\Phase1.ps1 CareerChecks -Player 'LocalOnly\Builds\P1-20261222-192130-968\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — All 92 editor tests passed in `20261223-011435-591`, and again in `20261223-021507-348` after a test was renamed. Look, Tour, Outlook, Screens and Handling passed, with handling unchanged at 12.47 s and 67.09 m. Every race in the High set `20261223-011000-653` and the Low set `20261223-012606-990` finished cleanly. The journey, save recovery, restore and reload checks passed in `20261223-020513-327`. Pictures from the Tour before and after the depth change were compared, and nothing was missing. These checks ran on development players made from the same game code. The packaged game itself had only start-up checks.

**Frame times** — In High races the slowest p99 was 16.22 ms in R01, close to the limit, and every other race stayed at or below 14.32 ms. In Low races the slowest p99 was 6.97 ms, with one single frame of 13.90 ms in R18. Peak memory was 965 MiB on High and 830 MiB on Low. In paired Outlook runs the depth change saved 0.2 to 3.8 ms on High views. Low did not change by more than 0.2 ms.

**Package** — The ZIP is 49.99 MiB with SHA-256 `4C7AE275362AB8AFA9F9EB106121B74BDBB8136765C581A212B743E70D39627A`. All 190 files match the extracted folder. It holds no saves, logs, fonts or separate music files.

**Open fault** — Two check runs of player `P1-20261222-190528-457` crashed while closing, in `20261223-011750-421` (Screens at 1920×1080) and `20261223-012317-909` (Journey). Both had passed and saved everything first. Both crash dumps show Unity's graphics shutdown using memory that was already freed in `D3D12Core.dll`. The fault did not return in 28 later runs with the same renderer setting: the Low races and 11 repeats of Screens on that player, four runs that repeated both failed checks on the next player, and 12 starts of the final build. Swapping in a large shader cache did not bring it back. The cause was unknown at the time and nothing was changed to fix it. It was found and fixed in P9.5. The depth setting was not to blame.

**Limits and next step** — D: had 79 GiB free at the last check. No downloads, spending, new dependencies or publication. The Night Line package remains available. No person has yet judged the new city at racing speed. A physical controller, audio, other window shapes, other hardware and play with networking disconnected remain unverified. The next choices are P9.8b, the North Crest mountain roads, P9.6b for Ridge Heights and Akari Pass, or P9.5 weather. Wait for the user's choice.

### P15a · Night Line · 22 December 2026

**Play** — Open `LocalOnly/Builds/MidnightNightLine-20261222-144503-710/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Start leads to the garage. Try Customise, then Quick race, and press Escape on the road for the new pause menu. High contrast and the display size are in Settings. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261222-204451-059/NightLine.html`. Pick a screen and drag across it to compare Dragon Gate with Night Line. The page also shows the display options and turns any words into a road sign in the game's lettering. It contains its own pictures.

**One set of signs** — Panels are enamel road signs. The chosen row lights up like a lightbox. A route is a metro line with its junctions as stops, and each of the 12 districts has one line colour on every map and event plate. The lettering is an original typeface kept as strokes in the code.

**Menus** — The title lights its name one letter at a time. In the garage the car stands on a turntable, and the camera moves to the chosen part. Six bars compare the car now with the car after a change. The event list shows the route, its stops and its climb. The city map lists all 31 junctions by name.

**On the road** — A road sign at the top shows the next turn and its distance. The dial holds speed, gear, revs and boost. The places panel shows the gap to each rival in metres. The race clock shows progress along the route. A round map shows the streets ahead.

**Controls and options** — Escape or B goes back one screen, and opens the pause menu on the road. It used to leave the race for the title. Prompts change between keyboard and controller as they are used. High contrast is new. Older preferences still load.

**Implementation** — `Sign` collects every mark on a screen into one mesh and `NightSign.shader` draws it in one pass, so shapes and letters stay sharp at any size. `SignFont` holds the typeface. `GarageStage` runs the turntable and cameras, `EventBoard` the event list and `ScreenCheck` the pictures. Races, routes, saves and car handling were not changed. The turntable lets go of the tyres only while the car is on show.

**Corrected during the phase** — The first pictures had no interface apart from map lines, although the check had passed. It counted marks instead of looking at the picture. It now fails when a screen shows no lettering. A second round came out almost black because the colours were converted twice. The new tests found one symbol with no letter shape. The Handling lab had shown yellow glass and lights on the car since P12a. It now uses the city's material for those parts.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 Screens -Player 'LocalOnly\Builds\P1-20261222-144015-602\Midnight.exe'
.\Tools\Phase1.ps1 Handling
.\Tools\Phase1.ps1 CareerChecks -Player 'LocalOnly\Builds\P1-20261222-144015-602\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261222-144015-602\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — IDs refer to `LocalOnly/QA`. The final code is development player `P1-20261222-144015-602`. The races and the screen pictures were made on earlier builds of the same day. After the races only the Handling lab's car material, its test picture and the pause menu checks changed.

- `20261222-194406-071` · Screens passed with a blank interface. This result is invalid.
- `20261222-194940-896` · Screens failed because the colours were too dark.
- `20261222-195902-074` · All screens photographed at 1280×720 and 1920×1080 with keyboard and controller labels, the small and large display, high contrast and no turn arrows.
- `20261222-195812-039` · One of 90 tests failed on the missing symbol. The symbol was added.
- `20261222-200531-964` and `20261222-200928-114` · All 27 Quick Race events completed on Low and on High with every gate passed and zero test-driver recoveries.
- `20261222-203633-277` · All 90 Edit Mode tests passed. Six are new. They check that every word can be drawn, that letters fit, that older preferences load, that map lines follow the roads, that turn arrows agree with the written cue and that the rev arc fills through each gear. The handling trials gave 12.4667 s and 67.09 m at 30, 60 and 120 frames per second, the same as on 15 December.
- `20261222-204004-449` · Look passed on the final code. Simulated keyboard and controller input covers the title, settings, garage, events and city map, the restart, free drive and city map rows of the pause menu, and each step back.
- `20261222-204152-292` · Twelve career races, purchases, save recovery and reload passed on the final code.

**Frame times** — RTX 3050 Laptop GPU, Direct3D 12, vertical sync at 144 Hz, racing display on screen. Low ran at 1280×720 with 75% internal resolution and High at 1920×1080. Milliseconds, slowest value among the eleven samples.

| Race samples | Median | p95 | p99 | Maximum |
| --- | ---: | ---: | ---: | ---: |
| Low, Dragon Gate | 6.95 | 6.95 | 6.95 | 6.96 |
| Low, Night Line | 6.95 | 6.95 | 6.95 | 6.95 |
| High, Dragon Gate | 13.89 | 13.90 | 13.93 | 20.83 |
| High, Night Line | 13.89 | 14.00 | 14.06 | 20.84 |

R01 and R13 each had one High frame of about 20.8 ms. Every p99 was inside the 16.7 ms target. No sample had a garbage collection. Vertical sync hides small differences, so the cost of the interface alone was not measured. Low peaked at 796 MiB of process working memory and High at 902 MiB. Temperature was not recorded.

**Packaging** — `20261222-204451-059` · The release build and a fresh ZIP extraction both launched, ran the test track and returned to the title. The title screen of an earlier package of this phase was also photographed from its own extraction. The 49.95 MiB ZIP excludes fonts, loose MP3s, game profiles, logs and debugging symbols. All 190 archived files matched a fresh extraction and the build folder by SHA-256. ZIP SHA-256 `5C45D040FB5F6045B0BFDFC12DC8793EA8EAD4B2799A23968B1A2AECCE9C2FF5`.

**Limits and next step** — D: had 70 GiB free at the last check. No downloads, spending, new dependencies or publication. The Dragon Gate package remains available. No person has yet driven with the new display, so reading it at 180 km/h needs the user's judgement. A physical controller, audio, other window shapes, other hardware and play with networking disconnected remain unverified. The next choices are P9.8b, the North Crest mountain roads, after the user has driven Nine Bends, P9.6b for Ridge Heights and Akari Pass, or P9.5 weather. Wait for the user's choice.

### P9.8a · Dragon Gate · 22 December 2026

**Play** — Open `LocalOnly/Builds/MidnightDragonGate-20261222-131327-450/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive, open the city map and pick 1 for Chinatown or 5 for Lantern Summit. For the climb on its own, open Quick race, set the filter to Outer roads and choose R25 Nine Bends. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261222-182448-610/DragonGate.html`. The map shows the new roads and seventeen stops. Pick a dot or step through the route to see each picture and its frame time. The gallery shows the five new kinds of building. The page contains its own pictures.

**Chinatown** — Seven roads and four junctions west of Paper Mill. A painted ceremonial gate with a guardian's name stands at each of the four sides. Lanterns hang across the streets on cables. The plots mix tea houses with curved tile roofs, association halls with open galleries, painted shops, market stalls and walled moon gardens with older city blocks. Lantern Street leads from Dragon Gate to Tiger Gate, where a temple hall, two pavilions and a paper festival dragon face the junction. The road barriers carry a painted band and a red cap.

**Nine Bends** — A 4.2 km road climbs 172 m from Tortoise Gate to Lantern Summit. It narrows from 28 m to 20 m and has a yellow centre line, arrow boards on tight bends and a numbered board at each of the nine. It passes bamboo, cedar with stone lanterns, tea terraces and a tea-house village. A seven-storey lantern tower and a viewing deck stand at the summit. The lights seen from there come from the positions of the real street lamps and buildings. A 1.8 km ridge road runs down to Quarry Bend between blossom trees, open grass and maples.

**Events** — R23 to R27 are Quick Race events. They pay no career credits. The older 22 events, their records and the garage save are unchanged.

**Implementation** — Junction labels now include the digits 1 to 5. `HillRoads` builds the hill roads, retaining walls, planting, terraces, viewing deck and distant lights. `Chinatown` builds the gates, plots, lantern cables, temple and tower. `DistrictLayout` plans the plots, so the city is the same on every start. `CityMaterials.hlsl` has seven new finishes: coloured leaves, needles, dry stone, painted beams, glazed tiles, gilded lettering and dragon scales take codes 46, 47, 49 and 52 to 55. Shader kind 26 draws the distant lights as one mesh. The sign sheet holds 208 characters. No font is shipped.

**Corrected during the phase** — The city map has an odd number of junctions now, so pressing right and then left returned to a different place. Left and right now keep the row. Two rounds of pictures also led to new stone courtyards in place of a lit blue disc, lamps in the village, guardian names on the gates only, finer stonework and denser foliage.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 Tour -Player 'LocalOnly\Builds\P1-20261222-125923-974\Midnight.exe'
.\Tools\Phase1.ps1 CareerChecks -Player 'LocalOnly\Builds\P1-20261222-125923-974\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261222-125923-974\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — IDs refer to `LocalOnly/QA`. The final code is development player `P1-20261222-125923-974`.

- `20261222-175430-690` · A build that failed to compile.
- `20261222-175637-787` · A test run that never ended, caused by a loop in the plot planner beside a gate. It was stopped and the loop corrected.
- `20261222-180826-590` and `20261222-181714-876` · The first two Tours. Their pictures led to the visual corrections above.
- `20261222-182448-610` · Tour on the final scenery. These are the pictures and still-view times used in the review page. Only the map controls and race samples changed after it.
- `20261222-182912-742` and `20261222-184324-986` · Look failed on the city map step. The summary script missed the first failure. Races run on those two builds are not used here.
- `20261222-185902-059` · Look passed on the final code, including the map, controls, street and landmark views.
- `20261222-191235-964` · All 84 Edit Mode tests passed. Three are new. They check that the gates stand clear of the road and buildings, that lanterns hang above every car and clear of signs, and that the hill roads stay narrow and smooth.
- `20261222-190141-259` and `20261222-190536-703` · All 27 Quick Race events completed on Low and on High with every gate passed and zero test-driver recoveries. Each survey checked 266,878 points across 83.137 km.
- `20261222-190943-113` · Twelve career races, purchases, save recovery and reload passed on the final code.

**Frame times** — RTX 3050 Laptop GPU, Direct3D 12, 1920×1080 window, frame cap off, 120 frames per view with the car stationary. Milliseconds.

| View | Median | p95 | Maximum |
| --- | ---: | ---: | ---: |
| High · Tea-house village, looking down | 12.53 | 12.73 | 12.84 |
| High · Azure Dragon Gate | 12.25 | 12.56 | 12.69 |
| High · Lantern Street, looking back | 11.95 | 12.17 | 12.29 |
| High · Lantern Street | 10.59 | 11.23 | 20.73 |
| High · Bamboo, looking down | 10.00 | 10.13 | 10.34 |
| High · Cedar bend | 8.72 | 8.84 | 9.04 |
| High · Tea terraces | 5.80 | 5.97 | 6.05 |
| Low · Azure Dragon Gate | 4.33 | 4.49 | 4.57 |
| Low · Lantern Street | 4.22 | 4.36 | 4.50 |

Older streets were measured on the same cameras as in P9.6a. The tram line went from 9.98 to 11.10 ms, the back lane from 9.32 to 10.37 and Night Market from 10.84 to 11.70. Neon Cross went from 12.30 to 11.29 and its crossing from 11.22 to 10.65. The cause of these differences was not isolated.

The race samples ran with vertical sync at 144 Hz, Low at 1280×720 with 75% internal resolution and High at 1920×1080. The two new samples are on Lantern Street and in the tea-house village, with the three rivals behind the player's car. Low peaked at 846 MiB of process working memory and High at 608 MiB. The highest value in any run of the final player was 883 MiB, in the career races.

| Race sample | Median | p95 | p99 | Maximum |
| --- | ---: | ---: | ---: | ---: |
| R24 Lantern Street, Low | 6.95 | 6.95 | 6.95 | 6.95 |
| R26 Village, Low | 6.95 | 6.95 | 6.95 | 6.95 |
| Other nine, Low | 6.95 | 6.95 | 6.95 | 6.96 |
| R24 Lantern Street, High | 13.89 | 13.89 | 13.90 | 13.90 |
| R26 Village, High | 13.89 | 13.89 | 13.90 | 13.90 |
| Other nine, High | 13.89 | 13.90 | 13.93 | 20.83 |

The last row of each preset shows the slowest value among its samples. R01 and R18 each had one High frame of 20.83 ms. Every p99 was inside the 16.7 ms target. Temperature was not recorded.

**Packaging** — `20261222-191317-058` · The release build and a fresh ZIP extraction both launched, ran 180 test track frames and returned to the title. The driving tests used the development build. All 190 archived files matched the extraction by SHA-256, including the guide, credits and notices. The 49.93 MiB ZIP excludes fonts, loose MP3s, game profiles, logs and debugging symbols. SHA-256 `362942500D3E3C69B3E08FEB6ED1A35D752060798CF2D45AE8B847816B60703E`.

**Limits and next step** — D: had 74 GiB free at the last check. No downloads, spending, new dependencies or publication. The Tin Street package remains available. The test driver finished R25 in 234 s, so its 240 s gold time is a starting point for a human driver. The districts are scenery with no pedestrians or moving traffic. The Chinese wording has not been checked by a native reader, and signs look different on a PC without the three Windows fonts, which has not been tested. Human review of the bends at racing speed, physical controls, audio, play with networking disconnected and other hardware remain unverified. The next stage of this area is P9.8b, North Crest. Its route should be settled after the user has driven Nine Bends. P15a, the interface, is ready to start without that feedback. Wait for the user's choice.

### P9.6a · Tin Street · 22 December 2026

**Play** — Open `LocalOnly/Builds/MidnightTinStreet-20261222-051418-926/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive, then K on the city map for the Old Quarter or E for Glass Mile. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261222-111210-825/TinStreet.html`. Drag the divider to compare the old and new streets in twelve views, eleven on High and one on Low. The gallery shows fifteen kinds of plot and four junction and market views. The page contains its own pictures.

**Old Quarter** — Tin Street has balconied tenements over arcades, large older blocks, shop-houses, bamboo scaffolding and signs that reach over the road. A tram line runs from Old Town through Tin Street to Canal Steps, with rails, overhead wires, two stops and turning loops. The lanes around Paper Mill have timber houses, slim buildings with a sign for each floor, apartment blocks, corner shops, coin car parks and power lines.

**Glass Mile** — Neon Cross is ringed by narrow tenant buildings and wall-sized screens and has a crossing painted in every direction. Small shops fill the space below the flyover beside the road from Neon Cross. The office stretch has towers with lit lobbies, street trees and covered footbridges. Night Market gains signs over the road to G and E and lit alleys.

**Implementation** — `DistrictLayout` plans 2,456 plots and 262 road signs from fixed seeds, so the city is the same on every start. `OldQuarter`, `GlassMile` and `DistrictStreets` build the pieces, and `CityMaterials.hlsl` draws them. Keep the finish numbers in `OldQuarter.cs` in step with it. `CitySigns` draws 153 characters once at start-up from fonts installed with Windows and stores them on one sheet. No font is shipped. Development builds stop if a building reaches past its plot. Lower edges of road signs stay at least 7.4 m above the road and footbridges at least 7 m. New street lamps go through `Lamps`, which now holds 13,845 lights. Six wide junctions have lamps hung on wires. Road geometry, collisions, handling, routes, career and the save format are unchanged.

**Reproduce** — Close the editor and run these from the project root. Tour photographs both districts on fixed cameras and measures each view.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 Tour -Player 'LocalOnly\Builds\P1-20261222-045946-702\Midnight.exe'
.\Tools\Phase1.ps1 CareerChecks -Player 'LocalOnly\Builds\P1-20261222-045946-702\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261222-045946-702\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — IDs refer to `LocalOnly/QA`.

- `20261222-095520-915` · The old streets on the Coachwork code. These are the “before” pictures and times.
- `20261222-102617-528` · A build that failed to compile. It left a lock file with no program holding it, which was removed.
- `20261222-101430-934` · A Tour run that stopped responding and was closed. Timings taken while it was still open are not used.
- `20261222-103121-653` and `20261222-103503-332` · The new layout tests found pavements inside the rail on one bend, signs too close to a junction and signs below 7.4 m. Corrected.
- `20261222-104429-184` · Development player `P1-20261222-044446-211`. Look, Glance `20261222-104632-889`, Fleet `20261222-104813-891` and both race rounds passed. Fleet results match the P12a run to every printed digit. The first Low race had one frame of 97.24 ms.
- `20261222-105926-056` · Development player `P1-20261222-045946-702`, the final code. It frees loading memory before the title appears and records the slowest frame and memory clean-ups. Look passed.
- `20261222-111107-911` · All 81 Edit Mode tests passed. Eight are new. They check that rows are filled, styles are mixed, plots clear roads, junctions, landmarks and each other, signs and footbridges clear vehicles, each character has one place on the sheet and the layout repeats.
- `20261222-110132-803`, `20261222-110441-893` and `20261222-110751-030` · All 22 Quick Race events completed twice on Low and once on High with every gate passed and zero test-driver recoveries.
- `20261222-111210-825` · Tour on the final code. Fifteen kinds of plot, twenty-five street views and five junction and market views on High, six on Low.
- `20261222-111651-268` · Twelve career races, purchases, save recovery and reload passed on the final code.

**Frame times** — RTX 3050 Laptop GPU, Direct3D 12, 1920×1080 window, frame cap off, 120 frames per view with the car stationary. Milliseconds.

| View | Old median | New median | New p95 | New maximum |
| --- | ---: | ---: | ---: | ---: |
| High · Into Neon Cross | 9.81 | 12.30 | 12.71 | 13.14 |
| High · Tin Street from D | 9.12 | 11.50 | 12.78 | 13.10 |
| High · Neon Cross to Ferry Pier | 7.68 | 10.82 | 12.00 | 13.06 |
| High · Tram line | 8.62 | 9.98 | 10.20 | 10.30 |
| High · Office mile | 8.00 | 9.62 | 10.81 | 11.18 |
| High · Back lane | 8.22 | 9.32 | 10.35 | 11.28 |
| Low · Tin Street from D | 3.16 | 4.03 | 4.40 | 4.54 |

The race samples ran with vertical sync at 144 Hz, Low at 1280×720 with 75% internal resolution and High at 1920×1080. Low peaked at 793 MiB of process working memory and High at 877 MiB. Low is the second of the two rounds.

| Race sample | Median | p95 | p99 | Maximum |
| --- | ---: | ---: | ---: | ---: |
| R01 Low | 6.94 | 7.11 | 7.17 | 7.17 |
| R01-Market Low | 6.95 | 7.09 | 7.16 | 7.17 |
| R06 Low | 6.94 | 7.12 | 7.17 | 7.19 |
| R10 Low | 6.94 | 7.14 | 7.18 | 7.51 |
| R10-Market Low | 6.95 | 7.07 | 7.17 | 7.18 |
| R13 Low | 6.94 | 7.08 | 7.22 | 7.22 |
| R16 Low | 6.94 | 7.09 | 9.45 | 11.59 |
| R18 Low | 6.95 | 7.11 | 7.28 | 7.81 |
| R21 Low | 6.95 | 7.07 | 7.25 | 7.63 |
| R01 High | 13.86 | 14.04 | 20.87 | 23.38 |
| R01-Market High | 13.77 | 13.97 | 14.05 | 14.06 |
| R06 High | 6.96 | 13.96 | 14.05 | 14.06 |
| R10 High | 13.74 | 14.01 | 14.08 | 14.11 |
| R10-Market High | 13.81 | 14.04 | 14.13 | 14.14 |
| R13 High | 13.88 | 14.02 | 14.10 | 20.89 |
| R16 High | 6.96 | 13.97 | 14.14 | 20.91 |
| R18 High | 7.03 | 13.99 | 14.08 | 14.11 |
| R21 High | 6.96 | 13.96 | 14.04 | 14.05 |

Every High median was 13.88 ms or less and every p95 14.04 ms or less, inside the 16.7 ms target. Three High samples, R01, R13 and R16, had isolated frames above it, up to 23.38 ms on R01. The 97 ms frame did not return in two further Low rounds, where the slowest frame was 11.59 ms. Its cause was not proven. Temperature was not recorded.

**Packaging** — `20261222-111408-368` · The release build and a fresh ZIP extraction both launched, ran 180 test track frames and returned to the title. The driving tests used the development build. All 190 archived files matched the extraction by SHA-256, including the guide, credits and 20 notices. The 49.89 MiB ZIP excludes fonts, loose MP3s, game profiles, logs and debugging symbols. SHA-256 `0A2EDBB99CEE86C6005657757E57FD6694023E0A2070C1FCA2BD997E2DB96134`.

**Limits and next step** — D: had about 78 GiB free at the start and 73 GiB at the last check. No downloads, spending, new dependencies or publication. The Coachwork package remains available. The new streets cost 1 to 3 ms per frame on High, so later districts have less room. Trams and parked vehicles do not move, and there are no pedestrians. Parked vehicles have simple shapes. Signs look different on a PC without the three Windows fonts, which has not been tested. Chinese and Japanese wording has not been checked by a native reader. Human review of the look, sign clutter at racing speed, physical controls, audio, play with networking disconnected and other hardware remain unverified. The programme continues with P15a, the interface, or P9.6b, Ridge Heights and Akari Pass. Wait for feedback before starting either.

### P12a · Coachwork · 22 December 2026

**Play** — Open `LocalOnly/Builds/MidnightCoachwork-20261221-220836-378/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. My cars shows all three bodies. Customise shows the fitted parts. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261222-035610-028/Coachwork.html`. Drag the divider to compare the old and new cars in eight views, seven on High and one on Low. The gallery below shows each car from the front, side and rear, with standard and fitted parts. The page contains its own pictures.

**Cars** — All three bodies are new. The Kite RS is a compact hatch with a front light bar, dark lamp panel and black arch trims. The Veil S2 is a low two-door coupe with slim running lights above separate headlamps, bonnet vents and side intakes. The Sumit GT is a fastback four-door with a full-width light bar and vents behind the front wheels. Each has its own wheels, brake discs and calipers, flush handles, a rear plate and rear light bar. On High the windows show seats, a dashboard and a driver on the right-hand side. The seat is empty in the garage. Tail lamps brighten under braking. Current production cars informed the general style. The shapes are original and carry no real badge, name or number.

**Implementation** — `CarShape` builds a body from smooth curves, cuts the wheel arches and lays glass, lamps and panel gaps on the surface. `CarDesigns` holds the three designs, `CarWheel` the tyres, alloys and brakes, and `CarMeshes` prepares them on background threads and shares them between cars. `CarMaterials.hlsl` draws the fittings and what the paint and windows reflect. Keep the `Coat` list in `CarShape.cs` in step with it. The visible body sits 6.2 cm lower than the physics body so that the tyres fill the arches. Collision shapes, wheel positions, tuning, part numbers, prices and the save format are unchanged.

**Reproduce** — Close the editor and run these from the project root.

~~~powershell
.\Tools\Phase1.ps1 Prepare
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 Glance -Player 'LocalOnly\Builds\P1-20261221-215439-280\Midnight.exe'
.\Tools\Phase1.ps1 Fleet
.\Tools\Phase1.ps1 CareerChecks -Player 'LocalOnly\Builds\P1-20261221-215439-280\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261221-215439-280\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — IDs refer to `LocalOnly/QA`.

- `20261222-024808-265` and `20261222-032002-596` · The old cars on the Lamplight development player. These are the “before” pictures and times.
- `20261222-032301-343` · The first Prepare failed to compile one of the new tests. Corrected, then `20261222-032416-607` passed.
- `20261222-032513-212`, `20261222-032959-508`, `20261222-033621-048` and `20261222-035007-499` · Four picture rounds. They corrected missing tyres, broken panel gaps, flat bright paint, glowing number plates, pink tail lamps, tall wheel-arch gaps and large white patches on the side windows.
- `20261222-035426-930` · Development player `P1-20261221-215439-280`, used for every check below except Fleet. Look passed menus, map, virtual controls, music, landmark approaches at 99.2–99.3 km/h and all five approaches to D at 91.3–91.6 km/h.
- `20261222-035610-028` · Sixteen views on High and seven on Low, plus the car gallery.
- `20261222-035709-131` · All 73 Edit Mode tests passed. Fifteen are new. They check overall size, left and right symmetry, outward-facing surfaces and tyres, lamps and glass, wheel clearance in the arches and mesh size.
- `20261222-035740-842` · Fleet results match the P9 run `20261216-191053-953` to every printed digit for 0–100 km/h, stopping distance, two-minute peak speed and the passing test. This check builds its own development player, `P1-20261221-215751-894`, from the same code.
- `20261222-035857-164` · Twelve career races, purchases, save recovery and reload passed.
- `20261222-040139-689` and `20261222-040445-805` · All 22 Quick Race events completed on Low and on High with every gate passed and zero test-driver recoveries.

**Frame times** — RTX 3050 Laptop GPU, Direct3D 12, 1920×1080 window, frame cap off, 120 frames per view with the car stationary. Milliseconds.

| View | Old cars median | New cars median | New cars p95 | New cars maximum |
| --- | ---: | ---: | ---: | ---: |
| High · R01 grid, three rivals | 12.03 | 12.12 | 12.51 | 12.80 |
| High · Garage | 8.45 | 8.87 | 9.18 | 9.35 |
| High · Parked car | 9.36 | 9.49 | 9.90 | 10.16 |
| High · D–G market street | 10.90 | 11.00 | 11.43 | 11.78 |
| High · E junction | 10.02 | 10.15 | 10.52 | 10.77 |
| Low · R01 grid, three rivals | 3.58 | 3.73 | 3.89 | 8.91 |
| Low · Parked car | 3.12 | 3.26 | 3.35 | 3.41 |

The race samples ran with vertical sync at 144 Hz, Low at 1280×720 with 75% internal resolution and High at 1920×1080. Low took 183.75 s and peaked at 957 MiB of process working memory. High took 189.56 s and peaked at 997 MiB.

| Race sample | Median | p95 | p99 | Maximum |
| --- | ---: | ---: | ---: | ---: |
| R01 Low | 6.95 | 6.95 | 6.98 | 13.90 |
| R01-Market Low | 6.95 | 6.95 | 6.95 | 6.95 |
| R06 Low | 6.95 | 6.95 | 6.96 | 6.96 |
| R10 Low | 6.95 | 6.95 | 6.96 | 13.90 |
| R10-Market Low | 6.95 | 6.95 | 6.95 | 6.95 |
| R13 Low | 6.95 | 6.95 | 6.96 | 6.97 |
| R16 Low | 6.95 | 6.95 | 6.98 | 7.03 |
| R18 Low | 6.95 | 6.95 | 6.95 | 6.95 |
| R21 Low | 6.95 | 6.95 | 6.95 | 6.96 |
| R01 High | 13.85 | 14.08 | 14.22 | 14.34 |
| R01-Market High | 7.17 | 14.11 | 14.26 | 14.39 |
| R06 High | 6.94 | 14.04 | 14.14 | 14.20 |
| R10 High | 7.01 | 14.04 | 14.19 | 14.33 |
| R10-Market High | 7.20 | 14.02 | 14.18 | 14.21 |
| R13 High | 7.22 | 14.04 | 14.20 | 19.30 |
| R16 High | 6.94 | 7.21 | 14.13 | 14.16 |
| R18 High | 6.99 | 14.09 | 14.22 | 14.38 |
| R21 High | 6.94 | 7.16 | 14.16 | 14.24 |

Every High median was 13.85 ms or less and every p95 14.11 ms or less, inside the 16.7 ms target. One sampled race had a frame over it, R13 at 19.30 ms. The cause is not known. Temperature was not recorded in this run.

**Packaging** — `20261222-040822-910` · The release build and a fresh ZIP extraction both launched, ran 180 test track frames and returned to the title. The driving tests used the development build. All 190 archived files matched the extraction by SHA-256, including the guide, credits and 20 notices. The 49.83 MiB ZIP excludes loose MP3s, game profiles, logs and debugging symbols. SHA-256 `AED5859982E9C76143B8E7D8F3A1209F080852EF2410BD8C2457346983BC27A8`.

**Limits and next step** — D: had about 79 GiB free at the start and 75.8 GiB at the last check. No downloads, spending, new dependencies or publication. The Lamplight package remains available. Every rival still drives the Kite RS. Panel gaps break into dashes at a distance. Reflections of shop fronts in the paint are generated and do not mirror the exact street. Low leaves out the car interior. Tyres passing into the arches on hard landings have not been reviewed. Human review of the look, visibility at speed, physical controls, audio, play with networking disconnected and other hardware remain unverified. The realism programme continues with P9.6a, which rebuilds the Old Quarter and Glass Mile. Wait for feedback before starting it.

### P9.4 · Lamplight · 22 December 2026

**Play** — Open `LocalOnly/Builds/MidnightLamplight-20261221-205918-128/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. Choose Free drive in Garage Quay and head for D. Settings switches between High and Low. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261222-024808-265/Lamplight.html`. Drag the divider to compare Lantern Row with Lamplight in 19 views. Sixteen use High and three use Low. Both sides use the same cameras, 1080p window and frame-timing method. The page contains its own pictures. The full-size originals are in this folder and in `20261222-021809-491`.

**Light** — `CityLamps` records every street lamp, ceiling light, shop front and large sign while the city is generated: 7,888 lights in total. It sorts them into 20 m squares and keeps the twelve strongest per square. The shader reads the list for its own square, eight lamps on Low and twelve on High, so there is no lighting work per frame on the CPU. Every surface shares one diffuse and highlight model in `NightLight.hlsl`. Cars cast a soft shadow from each nearby lamp. Dipped headlights light the road, walls and reflectors ahead. Night Market's junction has five new 15 m lighting masts, one behind each kerb corner, because the street lamps stop at the crossings.

**Road and picture** — `WetRoad.hlsl` replaces the painted pink and blue smears. On High the wet road traces reflections through the rendered frame. Roads draw last for this reason (queue 2501). Reflections of objects outside the frame fall back to the sky. High also adds contact shading, a depth pass and bloom. Both presets use ACES film response, HDR colour grading and a light vignette. The purple sky, very large moon and continuous neon edge strips are gone. White edge lines, coloured reflectors and hooded lamps every 12 strips take their place.

**Implementation** — `MidnightURP.asset` now has two renderers. `Forward.asset` serves Low and `ForwardHigh.asset` adds contact shading for High. Prepare creates the second one. Edit it through `PhaseOneBuild.PrepareHighRenderer`. New lights must be registered before `Lamps.Bake()` in `QuayStreets`. The road graph, collisions, handling, gates, race routes, career and save format are unchanged.

**Reproduce** — Close the editor and run these from the project root. Glance builds a development player unless `-Player` names one.

~~~powershell
.\Tools\Phase1.ps1 Prepare
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 Glance -Player 'LocalOnly\Builds\P1-20261221-204559-109\Midnight.exe'
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261221-204559-109\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — IDs refer to `LocalOnly/QA`.

- `20261222-021809-491` · The P9.3 code with the new Glance check, taken before any visual change. These are the “before” pictures and times.
- `20261222-022838-837`, `20261222-023158-921` and `20261222-023644-543` · Three tuning rounds. They corrected weak lamp pools, neon and tail lamps burning out to white, square grain in the asphalt, sparkling lamp reflections, flickering distant windows and unlit retaining walls.
- `20261222-024045-110` passed the Look check, but review found the middle of the D junction nearly black from the A, E and F approaches. The yellow box and far kerbs had disappeared. Added the five corner masts and discarded that build. Its Low race run (`20261222-024410-384`) was stopped before completion and is not evidence.
- `20261222-024516-636` · Development player `P1-20261221-204559-109` passed menu, map, virtual controls, all four music outputs, 15 street cameras and 8 landmark approaches at 99.2–99.3 km/h. All 5 approaches to D kept wheel contact and camera clearance at 91.3–91.6 km/h. Reviewed the captures of all five approaches for lane markings, crossings, the yellow box and signs.
- `20261222-024808-265` · Same player. Sixteen views on High and seven on Low for the comparison viewer. The lamp map has 405×353 squares. 25,651 contain light and 3,662 use all twelve places.
- `20261222-024859-086` · All 58 Edit Mode tests passed. Four are new. They check the lamp sorting against a separately written calculation, lamps beyond the map edge, both shader passes and the two renderer settings.
- `20261222-024925-780` and `20261222-025401-198` · Same player. All 22 Quick Race events completed on Low and on High with every gate passed, zero test-driver recoveries and no career payouts.
- `20261222-025232-575` · The first High run closed after three clean races with a normal shutdown, no error in its log and no crash in the Windows event log. A closed window would look the same, but the cause is not confirmed. Not counted. Its R01 sample reached 17.44 ms. The repeat above completed on the same player.

**Frame times** — RTX 3050 Laptop GPU, Direct3D 12, 1920×1080 window. Glance turns the frame cap off and takes 120 frames per view with the car stationary. Milliseconds.

| View | Lantern Row median | Lamplight median | Lamplight p95 | Lamplight maximum |
| --- | ---: | ---: | ---: | ---: |
| High · R01 grid, three rivals | 2.42 | 12.03 | 13.94 | 14.26 |
| High · D–G market street | 2.70 | 10.90 | 11.69 | 11.95 |
| High · E junction | 2.03 | 10.02 | 10.45 | 11.38 |
| High · D junction | 2.05 | 9.35 | 9.76 | 10.49 |
| High · Parked car | 2.27 | 9.36 | 9.81 | 10.14 |
| High · Ferry Tunnel | 1.57 | 7.05 | 7.70 | 8.23 |
| High · Akari Pass | 1.59 | 6.34 | 6.79 | 7.12 |
| Low · R01 grid, three rivals | 1.53 | 3.58 | 4.15 | 11.62 |
| Low · D–G market street | 1.53 | 3.92 | 4.06 | 5.08 |
| Low · D junction | 1.19 | 3.16 | 3.60 | 6.03 |

Across all 16 High views the highest median was 12.03 ms and the highest p95 13.94 ms. Across 7 Low views they were 3.92 ms and 4.15 ms. The Low rows here use a 1080p window.

The race samples below ran with vertical sync at the display refresh rate of 144 Hz. Low used 1280×720 at 75% internal resolution and High 1920×1080 at 100%. Low took 184.98 s and peaked at 910 MiB of process working memory. High took 190.32 s and peaked at 938 MiB.

| Race sample | Median | p95 | p99 | Maximum |
| --- | ---: | ---: | ---: | ---: |
| R01 Low | 6.94 | 7.10 | 13.72 | 15.22 |
| R01-Market Low | 6.95 | 7.03 | 7.08 | 8.99 |
| R06 Low | 6.94 | 7.08 | 7.15 | 7.15 |
| R10 Low | 6.95 | 7.08 | 7.51 | 13.41 |
| R10-Market Low | 6.94 | 7.10 | 7.23 | 8.14 |
| R13 Low | 6.95 | 7.11 | 9.60 | 11.28 |
| R16 Low | 6.95 | 7.05 | 7.24 | 7.98 |
| R18 Low | 6.95 | 7.05 | 9.00 | 11.74 |
| R21 Low | 6.94 | 7.08 | 8.35 | 29.79 |
| R01 High | 13.84 | 14.03 | 14.13 | 14.22 |
| R01-Market High | 13.64 | 13.99 | 14.33 | 19.07 |
| R06 High | 6.95 | 13.98 | 14.17 | 14.18 |
| R10 High | 13.39 | 14.08 | 19.82 | 27.43 |
| R10-Market High | 13.78 | 14.02 | 14.08 | 14.11 |
| R13 High | 11.18 | 14.11 | 14.30 | 16.84 |
| R16 High | 6.95 | 7.08 | 14.01 | 14.20 |
| R18 High | 6.96 | 13.98 | 14.14 | 15.01 |
| R21 High | 6.95 | 7.06 | 7.19 | 13.86 |

High costs far more than Lantern Row. Every High median was 13.84 ms or less and every p95 14.11 ms or less, inside the 16.7 ms target. Single frames went over it in 3 of 9 samples: R01-Market (19.07 ms), R10 (27.43 ms), R13 (16.84 ms). The R10 p99 was 19.82 ms. The cause of these frames is not known. A frame that takes longer than 6.94 ms misses a 144 Hz refresh, so the busiest High scenes run at about 72 frames per second on this display where Lantern Row held 144. During this run the graphics card reached 87 °C and reported a thermal clock limit in 62 of its 90 samples under load (`GraphicsCard.csv`). The races run at 32 times normal speed between samples, which heats the computer more than ordinary play. A long session at normal speed has not been measured.

**Packaging** — `20261222-025907-107` · The release build and a fresh ZIP extraction both launched, ran 180 test track frames and returned to the title. The driving tests used the development build. All 190 archived files matched the extraction by SHA-256, including the guide, credits and 20 notices. The 49.81 MiB ZIP excludes loose MP3s, game profiles, logs and debugging symbols. SHA-256 `477F01FE5E5F0590412A2873B4B4F184181A3CA4AA325F80CD0F6544E8CC947E`. An earlier attempt (`20261222-025735-564`) built and launched but made no ZIP, because `Phase1.ps1` relied on a Windows compression library that a new PowerShell window does not load. The script now loads it.

**Limits and next step** — D: had about 80 GiB free at the start and 77.55 GiB at the last check. No downloads, spending, new dependencies or publication. The Lantern Row package remains available. Reflections only show what is on screen, so they fade near the edges of the picture. Small speckles can appear where a thin pole is reflected. Lamp light passes through buildings because only cars cast lamp shadows. Cars still have flat, boxy panels, and districts outside Night Market still have simple towers. Human review of the look, visibility at speed, physical controls, audio, play with networking disconnected and other hardware remain unverified. The realism programme continues with P12a car bodies. Wait for feedback before starting it.

### P9.3 · Lantern Row · 22 December 2026

**Play** — Open `LocalOnly/Builds/MidnightLanternRow-20261221-193632-615/Project Midnight/Midnight.exe` or extract the matching ZIP into a writable folder. In Garage Quay choose Free drive and head straight from G towards D. Turn towards E for the tea houses and take the return road from E for the view of the hall. Try R01 and R10 for two different entries at speed. High shows additional fittings. To continue an earlier save, close the game and copy the old PlayerData folder beside the new executable in a fresh extraction. Keep the original folder.

**Review** — Open `LocalOnly/QA/20261222-012748-940/LanternRow.html`. Select a view, drag the divider or use the slider and Before / After buttons. The 20 views include 16 comparisons with Moonlight, one geometry detail comparison and three new close-ups. The hall, shop and street inspections use development-only cameras. The route views use the chase camera. Expect small differences in the timing, vehicle positions and HUD. The Low / High view holds camera and output size fixed while toggling street detail. The race comparisons use the full preset settings. Keep these four folders together under `LocalOnly/QA` for the local links.

| Captures | Moonlight | Lantern Row |
| --- | --- | --- |
| Driving and inspection | `20261218-143729-915` | `20261222-012748-940` |
| R01 and R10 | `20261218-143950-613` | `20261222-013011-771` |

**Street detail** — The 63 market sites now have shop fittings, two-sided neon emblems, cloth signs, local prints, menu boards, lit vending machines, counters, display racks, bicycles and plants. Four striped food stalls and two banners frame the East Hall doors. Nine groups of seating and plants follow the junction kerbs. The two roads have 42 service lanes, 51 poles and 47 cable spans. Utility boxes, extra wires, stools, individual products, bicycle spokes and smaller fittings use the High switch. All additions are original project art generated locally.

**Implementation** — `MarketPassage` projects both side walls, including sign and canopy depth, onto a common axis to find the usable strip between neighbours. It skips narrow gaps and fits seating to the corner arc. `MarketServices`, `MarketFittings` and `MarketForecourt` feed the existing market material. New surface codes 16–19 in `MarketMaterials.hlsl` draw posters, vending displays, emblems and menus. The building, service, seating and cable meshes total 844,956 vertices across 62 batches including High detail, plus the separate hall. Development and editor builds check the generated fixtures against their envelopes. These are scenery meshes without new colliders. The road graph, controls, vehicle handling, gates, race routes, career and save format remain unchanged. The service lanes are behind the rails. Shops and stalls have no interactions.

**Reproduce** — Close the editor and run these commands from the project root. Substitute the executable printed by Look if rebuilding. Tests use disposable profiles and the existing D: paths.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261221-192759-785\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — IDs refer to `LocalOnly/QA`.

- `20261222-011430-345` caught a planned alley only 8 mm from the Koharu frontage on D–E. Included the front projections in the wall calculation, reserved 0.25 m on each side and omitted narrow gaps. `20261222-011633-643` passed all 53 tests.
- `20261222-012030-248` and `20261222-012138-892` passed the first full street and camera checks. A lamp blocked the stall inspection view. Moved that camera, varied repeated posters and added low planting and seats to the wide corners.
- `20261222-012613-695` caught two proposed seats too close together. Switched to one unit on the short arc. `20261222-012717-206` passed all 54 editor tests. The minimum sampled road offsets were 5.22 m for the alley footprints, 2.02 m for the seating areas and 1.94 m for the main cable paths in plan view.
- `20261222-012748-940` · Development player `P1-20261221-192759-785` passed menu, map, virtual controls, all four music outputs, 15 street cameras and eight landmark approaches. All five approaches to D maintained wheel contact and camera clearance at 91.3–91.6 km/h. The additional run through the shops measured 97.4 km/h. Reviewed the actual game captures including the seating and revised stall camera.
- `20261222-013011-771` · All 22 Quick Race events on both Low and High completed with all gates and zero test-driver recoveries or career payouts. Each preset checked all 18 legal market turns, 40 rail locations and 229,498 city probes across 70.260 km. The viewer passed scripted checks for all 20 selectors and 17 sliders. The 36 unique images decoded at the expected resolutions.

**Frame times** — RTX 3050 Laptop GPU, Direct3D 12 and Sport pace. Low used 1280×720 at 75% internal resolution. High used 1920×1080 at 100%. Each setting ran nine 180-frame real-time samples during otherwise accelerated driving. R01 and R10 have three rivals each. Low took 183.97 s and peaked at 860 MiB of process working memory. High took 184.43 s and peaked at 905 MiB. The table shows milliseconds. See the two logs for the other windows.

| Market approach | Median | p95 | p99 | Maximum | Moonlight p95 |
| --- | ---: | ---: | ---: | ---: | ---: |
| R01 Low | 6.95 | 7.11 | 7.16 | 7.65 | 6.95 |
| R01 High | 6.94 | 7.12 | 7.24 | 7.34 | 6.95 |
| R10 Low | 6.94 | 7.12 | 7.19 | 7.24 | 6.95 |
| R10 High | 6.95 | 7.08 | 7.17 | 7.23 | 6.95 |

The 659.69 ms R10 Low stall in the first P9.2 sample was absent from its repeat and from these P9.3 samples. The cause is still unknown. These short measurements do not describe extended play or other hardware.

**Packaging** — `20261222-013621-094` · The release build and a fresh ZIP extraction both launched, ran 180 test track frames and returned to the title. The full driving tests used a development build. All 190 archived files matched the extraction by SHA-256, including the guide, credits and 20 notices. The 58.12 MiB ZIP excludes loose MP3s, game profiles, logs and debugging symbols. SHA-256 `BFAB1BD12B10B5C5BDBF17A0ACC80C17CD7C75953DB0BACC8DB5E61EF22C23E4`.

**Limits and next step** — D: had 81.27 GiB free at the start and 79.73 GiB at the last check. The existing Unity GI cache on C: contained no files. No downloads, spending, new dependencies or publication. The earlier Moonlight build remains available. The city remains stylised. Traffic, pedestrians and interactive shops are absent. Physical controls, human handling and audio review, play with networking disconnected and other hardware remain unverified. The proposed P9.4 pass covers lighting, shadows and wet road reflections. Keep lane markings, signs and racing gates readable from all five approaches.

### P9.2 · Moonlight · 18 December 2026

**Play** — Open `LocalOnly/Builds/MidnightMoonlight-20261218-084631-703/Project Midnight/Midnight.exe`. A matching ZIP sits beside its folder. In Garage Quay choose Free drive and go straight from G toward D. At the five-way junction turn toward E for the market bend, then take E–D for the view of the hall. In Quick race try R01 from the quay and R10 from the flyover. Each extraction starts with a separate PlayerData directory. To carry progress forward, close the game first and copy the previous PlayerData into a fresh extraction. Keep the old copy.

**Review** — Open `LocalOnly/QA/20261218-143729-915/Moonlight.html`. Drag across the image or use the slider and Before / After buttons. The ten paired free-drive shots compare the same streets with Five Ways. Four additional pairs show R01 and R10 on both presets. Time, vehicle position and HUD text may differ slightly. Shops is a moving chase view. Hall, Hana and Tea use fixed development cameras for close inspection. The viewer needs the two P9.1 folders `20261217-133503-242` and `20261217-132217-246`, and both P9.2 folders `20261218-143729-915` and `20261218-143950-613`. These captures stay outside the playable archive.

**Market buildings** — Eight corner sites and 55 plots along D–G and D–E replace the earlier rows. The five building types are apartments, brick workshops, timber tea houses, hotels and station buildings. Roofline, setbacks, bay widths, windows and signs vary with the site. Shop doors are 2.18 m tall and upper floors are spaced 3.1 m apart. The covered market hall occupies the original MoonGate landmark plot. Its curved roof, paired columns, lanterns and rooftop disc mark the junction from the road.

**Implementation** — `MarketLayout` supplies stable site dimensions and seeds. `MarketBuildings`, `MarketShops` and `MarketHall` create non-colliding scenery. The rows, corners and cable lights use 36 mesh batches with 528,904 vertices including optional details, plus the separate hall. Per-quad colours, finish codes and window IDs feed surface 24 in `HarbourNight.shader` and `MarketMaterials.hlsl`. The latter draws tile, brick, timber, shutters, metal, paper, glass and lit paving. Interior layers shift with the viewing angle. The same shop remains open or shuttered on both settings. High adds hardware, air conditioners and extra surface grain.

**Scope** — These buildings are scenery. The interiors are visual effects and the doors do not open. Other districts retain their previous architecture. Repeated modules and the stylised vehicle bodies remain visible. The roads, rail colliders, shortcuts, event IDs, career, best-time keys and PM3 save schema are unchanged. The ride through the market still uses the 9.1 road layout. Traffic, pedestrians and enterable services are outside this phase.

**Reproduce** — From the D: checkout with the editor closed, run the commands below. Replace the development path with the one printed by Look for a fresh run. PresetChecks runs both settings by default. Add `-OnlyPreset Low` or `-OnlyPreset High` to repeat one. The Night command still runs both.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261218-083747-438\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Development evidence** — All IDs below are under `LocalOnly/QA`.

- `20261218-141846-240` caught overlap on the bend and an encroachment near the flyover. Narrowed the affected frontages and stopped the north row before the elevated road. `20261218-142215-132` passed the revised layout checks. The nearest sampled building envelope was 3.16 m from the road edge or curved kerb.
- `20261218-142941-160` and `20261218-143104-316` passed the first full editor and visual runs. Review showed repetitive displays and a fixed shutter position. Varied the interiors and shutter placement, wrapped the windows around exposed corners, added a hall entrance, separated the paving surfaces and removed the D3D11 shader warning.
- `20261218-143635-147` passed 51 of 51 Edit Mode tests with no skips. `20261218-143729-915` built `P1-20261218-083747-438` and passed menu, map, virtual controls, all four recordings, 15 street cameras and eight landmark approaches. All five D approaches maintained four contacts and camera clearance at 91.3–91.6 km/h. The additional G–D pass recorded 97.3 km/h. Reviewed the rendered chase and architecture views.
- `20261218-143950-613` · The development player on Low and High completed all 22 Quick Race events per preset with every gate passed, no test-driver recoveries and no career payouts. Each survey checked 229,498 points across 70.260 km, including 54,085 market probes for the 18 turns and 40 rail checks. The comparison viewer passed scripted control checks for 18 views and 14 slider pairs. All 32 linked images decoded with the expected dimensions.
- `20261218-144824-182` · The first Low sample on the R10 market approach had a 659.69 ms stall. Repeated all 22 races on Low using the same player and `-OnlyPreset Low`. All 22 passed again with zero recoveries in 185.07 s at a peak of 800 MiB. The maximum in the repeat R10 market window was 6.95 ms. The initial hitch remains unexplained. Recheck frame pacing during extended driving.

**Performance** — RTX 3050 Laptop GPU, Direct3D 12. Low used 1280×720 at 75% internal resolution. High used 1920×1080 at 100%. The nine measurement windows per run use 180 real-time frames each with accelerated driving in between. The first run on Low took 186.71 s and peaked at 740 MiB. High took 192.72 s and peaked at 843 MiB. These are sampled frame times in milliseconds from one machine.

| Market approach | Median | p95 | p99 | Maximum |
| --- | ---: | ---: | ---: | ---: |
| R01 Low | 6.95 | 6.95 | 6.95 | 6.95 |
| R01 High | 6.95 | 6.95 | 6.95 | 6.95 |
| R10 Low | 6.95 | 6.95 | 388.88 | 659.69 |
| R10 High | 6.95 | 6.95 | 6.96 | 7.00 |
| R10 Low repeat | 6.95 | 6.95 | 6.95 | 6.95 |

**Packaging** — `20261218-144611-309` · Both the non-development player and a fresh extraction launched, loaded the test track, drew 180 measured frames and returned to the title. The 58.11 MiB ZIP matched all 190 extracted files by SHA-256, including the guide, credits and 20 notice documents. No raw MP3s, logs, debugging symbols or saves were in the archive. ZIP SHA-256 `A44019994AF3549E964A0AADDC0C458147E52EAFA6552E240C205E8263A7E1D9`.

**Storage and follow-up** — D: had 81.83 GiB free at the start and 80.9 GiB at the last check. The existing GI cache directory on C: contained zero files. No additional downloads, cost or publishing. The D3D12 log reports the same optional info queue query failure as P9.1. The visual and driving checks completed. A human handling and audio review, physical controller test, fully disconnected run and performance on other hardware remain open. P9.3 is proposed for shop fittings, utility lines, signs and service alleys. Preserve the five sight lines, the existing road boundaries and access to both elevated routes.

### P9.1 · Five Ways · 17 December 2026

**Windows preview** — Play `LocalOnly/Builds/MidnightFiveWays-20261217-073702-639/Project Midnight/Midnight.exe`. The matching ZIP includes [the updated guide](Tools/HowToPlay.txt). In Garage Quay choose Free drive. Drive straight ahead towards D or use Tab / LB to mark Night Market. Approach D from E to see the Moon Market sign. In Quick race try R01 for the right turn from the garage and R10 for the sharper return from the flyover.

**Review** — Open `LocalOnly/QA/20261217-133503-242/FiveWays.html` for three before-and-after views, all five entries to the junction and two close views of the lane markings. The sliders use the original Phase 9 frames in `LocalOnly/QA/20261217-104210-764`. The in-game clock, HUD and car position can vary slightly between captures. Keep these local QA folders together. No comparison images ship with the game.

**What changed** — This is a road pilot in Night Market. The 25 other intersections still have their earlier geometry. At D the former 100 m radius asphalt disc is replaced by five street openings and tangent kerb arcs. D–E and D–G narrow from 28 m to 18 m between rails with four roughly 3.6 m lanes and space for gutters and markings. The approaches from A, F and K join the same section. A 120 m taper connects each arm to the old width. The street graph remains 70.260 km with all 47 roads, both split levels and all 22 events. Amber markers are static and the rail collision remains continuous at crossings. No traffic or pedestrians yet.

**Systems** — `MarketRoad` defines the widths, corner fillets and 30 m target racing radius. `MarketBlock` and `MarketSquare` share the street meshes and guardrails between free drive and races. `HarbourNight.shader` adds repair seams, worn paint, filtered hatching, road grain and rail openings. `CityEvents` samples the width profile along each course. The pack moves closer together in the market. The grid, checkpoints, racing gates, reset positions, temporary closures, finish stripes and navigation use the new geometry. D now registers arrival within 32 m along a connected street. The garage, route IDs, awards, campaign and PM3 format are unchanged.

**Times and saves** — The seven events that traverse a turn at D use a separate `-M1` personal best key. That includes the mild bend on R12. Records from the prior line remain in the save. R05 finishes on the straight and R06 starts on it. Neither needs a different key. To bring progress forward, close the game, preserve the old folder and copy its PlayerData folder into a fresh extraction beside Midnight.exe. The new preview starts separately by default.

| Event | P9.1 metres per lap or sprint | Turn |
| --- | ---: | --- |
| R01 | 3240.6 | G–D–E |
| R04 | 5317.9 | F–D–E |
| R07 | 3766.3 | E–D–A |
| R08 | 3391.7 | E–D–G |
| R10 | 5587.4 | F–D–E |
| R12 | 7437.7 | G–D–A |
| R14 | 6857.2 | K–D–G |

**Reproduce** — Close the editor and use PowerShell at the project root. Use the development executable from Night for RoadChecks and the one from Look for CareerChecks. The runner sets working directories and uses separate test profiles.

~~~powershell
.\Tools\Phase1.ps1 Night
.\Tools\Phase1.ps1 RoadChecks -Player 'LocalOnly\Builds\P1-20261217-072319-665\Midnight.exe'
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 CareerChecks -Player 'LocalOnly\Builds\P1-20261217-073528-437\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — Under `LocalOnly/QA` on D:.

- `20261217-131520-209` · The first editor test assumed 16 legal turns. The existing rules allow 18, excluding U-turns and only A–D–F and its reverse. The corrected test explicitly covers both E–D–F and F–D–E. `20261217-131721-491` then passed 48/48.
- `20261217-131749-641` · Development player `P1-20261217-071758-251` passed the first five approach checks. The view from E showed a blank back on the sign and thin hatch lines flickered out in distant views. Added the district name on the reverse face and filtered the hatching in the shader. Set back the two shops near the north road and replaced the glowing base of the gate with steps.
- `20261217-131922-115` · RoadChecks used the first development player on the same drive surfaces. All 22 Quick Race events and all assigned rivals reached the finish with zero recoveries. This run took 178.49 s and peaked at 641 MiB.
- `20261217-132217-246` · Performance build `P1-20261217-072319-665`. All 48 Edit Mode tests, startup, menu, map, controls, radio, 15 street and eight landmark captures passed. Five additional moving views at 91.6 km/h checked four-wheel contact and camera clearance. The smallest sampled separation from an outside driving line to a curved kerb was 3.52 m, measured from the car centre. The physics survey checked all 18 turns, 40 rail positions and 229,498 road points per preset. Low and High each ran all 22 races with no test driver recoveries or career payouts.
- `20261217-133142-818` and `20261217-133219-033` · After the performance build, corrected the winding on the two arrowheads and removed the straight-ahead stem on the ramp. Assigned the landscape shader result through a single return path. All 48 editor tests and the extra close-up camera checks passed in `P1-20261217-073230-754`. The images showed the side arrows pointing inwards. Corrected the two lane assignments for incoming traffic.
- `20261217-133503-242` · Repeated the visual checks in `P1-20261217-073528-437`. The five moving checks passed at 90.4–93.4 km/h. Reviewed the two corrected lane views. The late changes affected visuals and test capture only. No collision mesh, course or physics change. Checked all 10 gallery selectors and three slider pairs in script.
- `20261217-133422-254` · CareerChecks on `P1-20261217-073230-754` completed all twelve events with the starter, then replayed R01, bought and tested both other cars and checked recovery on both split levels. Reload and backup repair passed. The disposable PM3 profile contained the six new career best keys. The High Quick Race save also included R14-M1.

**Performance** — RTX 3050 Laptop GPU, Direct3D 12, 60 Hz physics and Sport pace. Low ran at 1280×720 with 75% internal resolution, High at 1920×1080 with 100%. Each row is a 180-frame normal-speed sample with accelerated driving between windows. R01 and R10 each have three opponents. The Market samples start on the approach to the first turn. Low took 182.94 s and peaked at 818 MiB. High took 184.57 s and peaked at 816 MiB. The maximum over the nine 180-frame samples was 14.56 ms on Low and 14.00 ms on High. These short samples do not establish a minimum frame rate.

| Route | Low median ms | Low p95 ms | High median ms | High p95 ms |
| --- | ---: | ---: | ---: | ---: |
| R01 | 6.95 | 6.95 | 6.94 | 6.98 |
| R01-Market | 6.95 | 6.95 | 6.94 | 6.98 |
| R06 | 6.95 | 6.95 | 6.94 | 7.11 |
| R10 | 6.94 | 7.06 | 6.94 | 7.10 |
| R10-Market | 6.95 | 7.04 | 6.95 | 7.12 |
| R13 | 6.95 | 7.07 | 6.95 | 7.12 |
| R16 | 6.94 | 7.14 | 6.94 | 7.10 |
| R18 | 6.95 | 7.14 | 6.95 | 7.10 |
| R21 | 6.95 | 7.09 | 6.95 | 7.06 |

**Packaging** — `20261217-133642-974` · The non-development player and an extraction of its ZIP both passed startup, test track and return. All 190 archived files matched the extraction by SHA-256, including the guide, credits and 20 licence and notice documents. ZIP size 58.09 MiB. SHA-256 `7BECCB4C0A82B8577116CFE6C11525F6340C439A1279951C8513FF19FCE3E60C`. The full driving tests used development players.

**Storage and limitations** — D: had 81.47 GiB free before this phase and 80.3 GiB after verification. No tools or assets downloaded, no cost, no upload. The existing Unity GI cache folder on C: contained no files when checked. The earlier D3D11 landscape warning was absent from the final development and release build logs. In-game tests used D3D12. Keep P9 Afterglow as a rollback copy. Physical controller checks, handling feedback, audio and a disconnected playthrough remain open. The next proposed phase is P9.2 architecture and materials at Night Market.

### P9 · Afterglow · 17 December 2026

**Play** — Run `LocalOnly/Builds/MidnightAfterglow-20261217-045049-901/Project Midnight/Midnight.exe` or extract the matching ZIP to a writable folder. From Garage Quay select Free drive. Press Tab or LB to set a waypoint. Try H for the clock, S for the wheel and V for Terminal One. The [player guide](Tools/HowToPlay.txt) lists the test approaches. Leave the P8 extraction and its PlayerData intact when transferring a save.

**Visual review** — On the development machine open `LocalOnly/QA/20261217-104210-764/Afterglow.html`. Eight approaches and ten comparison scenes use the local Unity screenshots. Keep `20261217-081238-388` beside that directory for the Phase 8 views. The gallery stays outside the game package and Git.

| District | Landmark | Approach | Capture |
| --- | --- | --- | --- |
| Ridge Heights | Five-storey shrine | Ridge Gate to Shrine Bend | Shrine.png |
| Night Market | Moon Market gate | Neon Cross to Night Market | MoonGate.png |
| Glass Mile | Prism towers and elevated walkway | Neon Cross to Glass Mile | Prism.png |
| South Docks | Ferry Pier clock | Garage Quay to Ferry Pier | TideClock.png |
| Old Quarter | Vista cinema | Paper Mill to Tin Street | Cinema.png |
| Akari Pass | Broadcast tower | Tea House to Akari Pass | Relay.png |
| East Harbour | Ocean Park wheel | East Marina to Ocean Park | Wheel.png |
| Airport | Terminal One and control tower | Cargo Gate to Terminal One | Terminal.png |

**Scope** — The same 70.260 km street graph, 26 junctions, 22 events and PM3 saves remain in use. Scenery is decorative and static. The eight attractions have no interiors or interactions. Architectural details include arcades, striped awnings, original sign artwork, rooftop trim, stepped roofs, glass panels, hangars and the elevated road structure. The free drive arrival notice now sits above the map. The camera looks slightly higher in Free drive. Race camera and collision geometry are unchanged.

**Implementation** — `CityLandscape` holds the landmark plots and shapes the ground around road and junction samples. `CityRelief` builds the terrain in chunks, adds walkways and bridge supports, and uses the installed Universal Render Pipeline for bloom and edge smoothing on High. Reduce flashes lowers the bloom intensity. `CityLandmarks`, `CityArcade` and `CityJunctions` build meshes in batches. `HarbourNight.shader` handles glass, window lighting, water, sky, road paint and wet surface highlights. All are stylised approximations. No light baking, new packages or third-party art.

**Reproduce** — With Unity 6000.3.30f1 closed, run these commands from the project root. Substitute the development build path from Look on a new run.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
.\Tools\Phase1.ps1 PresetChecks -Player 'LocalOnly\Builds\P1-20261217-044220-589\Midnight.exe'
.\Tools\Phase1.ps1 Preview
~~~

**Test evidence** — Paths below are under `LocalOnly/QA`.

- `20261217-103120-480` and `20261217-103556-087` · Initial clearance and camera review. The first approach captures showed a panel covering part of the skyline, a cropped wheel and wide, unmarked junctions. Moved the notice and wheel, adjusted free drive framing and added paint, kerbs and street furniture.
- `20261217-104048-954` · The test XML passed but the log check rejected an HLSL compiler error. Renamed the reserved identifier used for the circular lane markings.
- `20261217-104148-529` · All 44 Edit Mode tests and the log check passed. The minimum gap across 113,680 terrain probes was 1.40 m. Checks include landmark footprint clearance from all streets and the 26 junction discs.
- `20261217-104210-764` · Development build `P1-20261217-044220-589` passed menu, map, virtual keyboard and controller, radio, 15 street camera checks and eight landmark approaches. For each approach the test settled the wheels, set a forward velocity of 30 m/s and checked contact and camera distance while coasting at 99.2–99.3 km/h. All 18 gallery selectors and the ten Phase 8 image switches were checked in script.
- `20261217-104427-403` · PresetChecks drove all 22 Quick Race routes per preset with no test driver recovery or career payout. Each pass also checked 175,323 points on the drivable surfaces. Low used a 1280×720 window with 75% internal scale. High used 1920×1080 at full scale. Low ran for 180.19 s with a peak working set of 826 MiB. High ran for 180.43 s with a peak working set of 819 MiB. Frame times below cover 180 normal-speed frames on each sampled route, with accelerated driving between samples, 60 Hz physics, Sport pace and Direct3D 12 on the RTX 3050 Laptop GPU.

| Event | Low median ms | Low p95 ms | High median ms | High p95 ms |
| --- | ---: | ---: | ---: | ---: |
| R01 | 6.94 | 7.15 | 6.95 | 6.95 |
| R06 | 6.95 | 7.13 | 6.95 | 6.95 |
| R10 | 6.95 | 7.10 | 6.95 | 10.40 |
| R13 | 6.95 | 7.04 | 6.94 | 7.12 |
| R16 | 6.95 | 7.03 | 6.94 | 7.09 |
| R18 | 6.94 | 7.04 | 6.95 | 7.10 |
| R21 | 6.94 | 7.01 | 6.94 | 7.11 |

Peak working sets rose by 122 MiB on Low and 116 MiB on High compared with P8. High p95 on Over the Signs (R10) increased from 7.13 to 10.40 ms. Every sampled High frame was below 16.7 ms. These short test windows do not guarantee 60 fps throughout the game.

**Package** — `20261217-105036-852` · Both the non-development build and the extracted player completed startup, test scene and return. The archive measures 58.08 MiB. All 190 entries matched their extracted copies by SHA-256. The guide, credits and 20 licence and notice documents are included. Archive SHA-256 `60FCE48BAFCE98886E934E14DD9552EBA3443D0A7B27B8F4A503EDA678276725`. The driving and image tests above ran in the development build.

**Storage** — D: began at 83.14 GiB free and ended at 81.61 GiB. No downloads or paid services. Unity referenced an existing GI cache directory on C: which contained no files when checked. All source files, screenshots, evidence and packages stay on D:. Nothing was published.

**Open** — Test with a physical controller, assess night readability, audio and race balance with a person, and verify a disconnected playthrough. Tall structures extend above the camera when driving close. P10 traffic and street activity is the proposed next step.

### P8 · Outer Roads · 17 December 2026

**Play** — Start `LocalOnly/Builds/MidnightOuterRoads-20261217-022333-436/Project Midnight/Midnight.exe` or extract the matching ZIP to a writable drive. Enter opens Garage Quay. Pick Free drive and press Tab or LB to choose a destination. From the garage select T for a 5.02 km drive to Breakwater. Press M in the main menu for Quick race, then cycle to Outer roads or press Up from R01 to reach R22. See [HowToPlay.txt](Tools/HowToPlay.txt) for controls and save transfer. Keep the P7 build and the original save as a rollback point.

**Decisions** — Continued the world expansion discussed after P7. The former release phase is now proposed for P17. P8 adds 33 two-way links and 17 junctions to one connected map. It keeps all roads open for evaluation. A hybrid progression rule was discussed, but no specific gates were selected. R13–R22 are Quick Race events with personal bests. The original twelve career events, payouts and PM3 layout are unchanged. Street-side event entry, shops, traffic and a longer career remain future proposals.

**Implementation** — `CityRoads` measures the bounds of all the streets, including the canal exit past the garage. The road meshes, signs, event closures, race editor, minimap and free drive map use those shared links. `CityChart` reuses a base chart and a working copy regardless of event count. `StreetPlan` uses the current street, travel direction and legal turns. `OuterDistrict` adds four starter sets of roadside details. Terrain, bridges and buildings need the P9 art pass. The title backdrop builds the original core only. The driving scene loads the full network.

**How to reproduce** — Close the project in Unity 6000.3.30f1. Run these PowerShell commands at the project root. Use the path printed by Look for a new build.

~~~powershell
.\Tools\Phase1.ps1 Test
.\Tools\Phase1.ps1 Look
$player = 'LocalOnly\Builds\P1-20261217-021248-224\Midnight.exe'
.\Tools\Phase1.ps1 RoadChecks -Player $player
.\Tools\Phase1.ps1 PresetChecks -Player $player
.\Tools\Phase1.ps1 Preview
~~~

**Evidence** — Directories under `LocalOnly/QA`.

- `20261217-080016-193` and `20261217-080542-116` · The first road layout measured 70.831 km. The 41 original and initial expansion tests passed, but a new test found both exits from Paper Mill too sharp on approach from Tin Street. Moving M 270 m east fixed this. The earlier layout was never packaged.
- `20261217-081210-406` · 42 of 42 Edit Mode tests passed. Coverage includes the 94 incoming directions to 26 destinations, correct overpass and tunnel routing, added road clearance, event coverage, marks, profiles and all simulated driver lines.
- `20261217-081238-388` · Development build `P1-20261217-021248-224`. Menu navigation, simulated keyboard and gamepad controls, changing and cancelling a destination, the radio and 15 camera and wheel-contact checks passed. See `CityMap.png`, `OuterRaces.png`, `JK.png`, `NO.png`, `ST.png` and `XW.png`.
- `20261217-081419-094` · 175,323 surface probes, 22 driver finishes and 48 rival finishes without driver or rival recovery. This hidden Windows check used a disposable save, took 175.31 s and peaked at 539 MiB.
- `20261217-081714-806` · Low at 1280×720 (75% internal scale) and High at 1920×1080 (full scale). All 22 routes on each preset completed with zero player recoveries and no career payout. These runs use 60 Hz physics with accelerated driving between 180-frame real-time samples on the RTX 3050 Laptop GPU using Direct3D 12. The samples describe those windows only. Low ran for 179.78 s with a peak working set of 704 MiB. High ran for 178.72 s with a peak working set of 703 MiB.

| Event | Low median ms | Low p95 ms | High median ms | High p95 ms |
| --- | ---: | ---: | ---: | ---: |
| R01 | 6.94 | 6.95 | 6.94 | 7.05 |
| R06 | 6.95 | 6.95 | 6.95 | 7.10 |
| R10 | 6.95 | 6.95 | 6.95 | 7.13 |
| R13 | 6.95 | 6.95 | 6.94 | 7.19 |
| R16 | 6.95 | 6.95 | 6.95 | 7.12 |
| R18 | 6.95 | 6.95 | 6.94 | 7.07 |
| R21 | 6.95 | 7.12 | 6.96 | 7.09 |

**Package** — `20261217-082319-643` · The non-development player and the separately extracted executable passed the launch, test scene and return check. The archive is 55.99 MiB. SHA-256 `B27A09945776CFC20C099F35B28A037F8173A5E22F4CC5FEBEB15029C39F6C1A`. All 190 entries matched the extracted files. The build contains the guide, credits and 20 licence and notice files. No raw MP3s, player profiles, debug symbols or QA logs were found. Automated driving checks used the development player.

**Storage and open checks** — D: started at 83.47 GiB free and finished at 82.43 GiB. No new tools or downloads, paid services or uploads. Still pending are a physical controller, human navigation, handling, time trial balance, audio and a fully disconnected playthrough. The next proposed phase is P9 architecture and environmental detail.

### P7 · Harbour Nights · 16 December 2026

**Play** — Open `LocalOnly/Builds/MidnightNights-20261216-161208-445/Project Midnight/Midnight.exe` or extract the matching ZIP on a writable drive first. Enter starts or continues in Garage Quay. M opens Quick race. Tab or the right shoulder cycles the filters. N skips songs. From Settings choose a graphics preset, adjust the mix, switch navigation modes or change the driving keys. See [HowToPlay.txt](Tools/HowToPlay.txt) and [Credits.md](Credits.md).

**City** — Look for lanterns and warm stalls in Night Market, terraced roofs and gates in Ridge Heights, blue light strips and tall offices on Glass Mile, and cranes, water and a cable-stayed span at South Docks. The skyway and ferry tunnel have separate visual and audio cues. The new detail batches share the existing street network. Scenery is decorative. The roads, walls and garage remain the collision boundaries. Wet reflections, headlights and contact shadows use a custom shader. They are stylised approximations.

**Interface** — The live title scene shows the saved car. New career defaults to keeping the current profile and needs explicit confirmation to overwrite it. Options live in `PlayerData/preferences.json` separately from PM3 progress. Low runs at 75% internal resolution and removes secondary street detail and rival contact shadows. High uses the full render scale. Driving options include a steady camera, reduced flashes, turn symbols, a selectable HUD size, north-up or rotating map, steering and braking help, keyboard rebinding and a pad button swap. The map shows text, node letters and direction arrows. Race previews include cumulative distance and the elevation range. Rival names and liveries change by crew.

**Audio and provenance** — The owner authorised all four songs for distribution with the game. [Credits.md](Credits.md) records the sources and display names. The runner checks SHA-256 against the approved originals and prepares four local streaming copies under Resources. The player starts with The Silence Is The Motor and rotates the other three by event. These placements are provisional. The mix has separate engine, effects, music and UI levels plus the saved garage master setting. The audio check detected playback on all four stereo streams and verified that the music level dipped for an important cue. It does not assess how the mix sounds to a person. The packaged Notices directory contains 20 package licence and acknowledgement files matched to the package lock. No new external assets or tools were downloaded.

**Verification** — Use Unity 6000.3.30f1 and `Tools/Phase1.ps1` on D: with the editor closed. Each evidence directory below is under `LocalOnly/QA`.

- `Night` · `20261216-215659-936` · 39 Edit Mode tests passed. Development build `P1-20261216-155751-118` completed all twelve quick races on both presets, with a fresh test profile for each. The controller did not use player assists. An early screen capture showed that rotating the GUI clipping rectangle let the chart extend past its panel. Replaced it with a fixed crop sampled at up to 30 Hz. Shifted the atlas down to clear the elevation label and removed the duplicate timer.
- `Look` · `20261216-220201-140` · Development build `P1-20261216-160226-182`. The virtual keyboard and pad reached settings, bindings, the career map, filtered lists, both garage previews and the race grid. Pause, resume and the remapped garage action passed. Captures cover the opening screen, options, help, credits, reset confirmation, garage, map, time trials and start. Wheel contact and chase distance checks passed at seven street-level viewpoints including the raised and lower decks.
- `PresetChecks -Player "LocalOnly\Builds\P1-20261216-160226-182\Midnight.exe"` · `20261216-220411-055` · Both presets passed the 54,582-probe surface survey and all twelve routes with the final HUD. Each run used Sport pace, accelerated time between samples and a 60 Hz physics step. No driver recovery or career payout occurred. The sampling windows each cover 180 frames at normal speed on an RTX 3050 Laptop GPU using Direct3D 12. The figures describe these windows only.
- `Look` · `20261216-221003-075` · The 1080p skyway view exposed a gap below distant buildings. Extended the hill foundations to the basin, added a floor below the deepest road and placed midrise blocks with at least 108 m of horizontal clearance from road samples. Repeated the menu, radio, input and street-level checks including the skyway after this visual change. The route runs and frame timings in the table below precede this scenery adjustment.
- `Preview` · `20261216-221158-931` · The non-development player and its extracted copy both passed the title, test track and return sequence. The ZIP is 55.98 MiB with SHA-256 `4E19D5787791FB7BEC95DC3F7A4FE5DD49C049F5C520B082D388FA9E1689DDFA`. All 190 entries matched their extracted files by SHA-256. It contains the game, instructions, credits and notices. The songs are embedded in the Unity player data. The archive check found no personal profiles, original MP3 files, development symbols or QA logs.

| Preset and window | Route | Median ms | p95 ms | p99 ms | Worst ms |
| --- | --- | ---: | ---: | ---: | ---: |
| Low 1280×720 | R01 | 6.94 | 7.07 | 7.15 | 7.32 |
| Low 1280×720 | R06 | 6.94 | 7.05 | 7.11 | 7.17 |
| Low 1280×720 | R10 | 6.95 | 7.06 | 7.15 | 7.21 |
| High 1920×1080 | R01 | 6.94 | 7.04 | 7.18 | 11.58 |
| High 1920×1080 | R06 | 6.95 | 7.06 | 7.15 | 7.33 |
| High 1920×1080 | R10 | 6.94 | 7.09 | 7.22 | 7.93 |

**Storage** — D: started at 85.45 GiB free and ended at 83.57 GiB. The two final preset processes peaked at 599 and 646 MiB respectively. Keep the P6 MidnightCareer package as the previous playable version.

**Open** — Verify accessibility and navigation with a physical controller, listen to the soundtrack and engine balance, and assess readability and handling during a human playthrough. A clean-machine disconnected test and release optimisation moved to the later release phases. No external upload was made.

### P6 · Harbour Crown · 16 December 2026

**Play** — Open `LocalOnly/Builds/MidnightCareer-20261216-131234-408/Project Midnight/Midnight.exe`. Press Enter for Garage Quay, Enter for Career, then Enter for Quay Lights. Select Relaxed with the left arrow before the last Enter for an easier grid. M opens Quick race. Use G to leave a preview and keep the saved setup. See [HowToPlay.txt](Tools/HowToPlay.txt) for controls and older saves.

**Campaign** — Pier Nine, Scarlet Ridge and Crown Transit each offer three qualifiers. Finish Quay Lights to open the rest of Pier Nine. Earn a podium or medal on two different qualifiers per chapter, then win R04, R08 and R12 in turn. The last win opens the ending. Racing, shopping and free drive remain available. Each career finish pays 600–900 CR. A first qualifying result adds 300 CR, or 650 CR for the first crew win. Quick race saves personal bests only.

**Cars and tuning** — The Kite RS hatch, Veil S2 coupe and Sumit GT saloon share the wheel, suspension, body and camera rig. Each has its own axle positions, drivetrain, grip and engine tone. Preview tyres, brakes, engine, springs, boost, paint, wheels, sill lighting and body-specific aero. Prices, compatibility, dimensions and crew names are in [Garage.json](Game/Assets/Midnight/Content/Resources/Garage.json). Race prizes, medal times and rival pace are in [CityEvents.json](Game/Assets/Midnight/Content/Resources/CityEvents.json). The three cars and eleven part slots have stable indices. Keep the first twelve routes in ID order. Append extra quick races after R12.

**Save format** — PM3 records purchased and fitted parts separately per car. Purchases are final. Stock and owned parts can be refitted free. PM1 and PM2 retain available times, wallet, finishes, paint, tyre ownership and volume. Legacy saves lack finishing positions, so race again to earn qualifying marks. Start a fresh extraction and copy over a backup of PlayerData before launching to carry progress forward. Leave the originals beside the older build.

**Verification** — Run these commands separately from the project root with the editor closed. Each uses its own QA folder under `LocalOnly/QA`. The driving checks use isolated profiles and a fixed physics step of 1/60 s. The simulated driver runs at accelerated speed outside frame sampling.

- `.\Tools\Phase1.ps1 City` · `20261216-190151-836` · Windows development build `P1-20261216-130243-562`. All twelve routes and 27 rival entries finished at Sport pace without recovery. The road survey passed 54,582 probes. The separate stock career passed on Relaxed.
- `.\Tools\Phase1.ps1 Playtest` · `20261216-190757-949` · `P1-20261216-130850-362`. All 32 Edit Mode tests passed, including both legacy formats, interrupted purchase, every part, free refitting, duplicate rewards, skipping trials and alternate qualification. The second stock career earned 15,450 CR and won Harbour Crown. Replaying R01 added only 900 CR. Both additional cars finished Double Deck without changing career money. Verified boost and recharge, deck recovery, car swaps, relaunch and backup fallback. Reviewed the garage, route list, results and workshop captures. Adjusted camera framing and projected the underglow onto the road.
- `.\Tools\Phase1.ps1 Fleet` · `20261216-191053-953` · `P1-20261216-131113-321`. Each stock car started behind all three rivals and finished first at Relaxed pace on R02. Straight-line results below are single simulated runs with no boost. The peak is the highest speed observed over 120 seconds.
- `.\Tools\Phase1.ps1 Preview` · `20261216-191222-760` · Built the 44.60 MiB local non-development ZIP (168 files) and launched both the original and extracted Windows players through the menu, test track and return. The archive excludes user profiles, QA logs and development symbols.

| Stock car | Drive | 0–100 km/h | Braking from 100 km/h | Observed peak | R02 from back |
| --- | --- | ---: | ---: | ---: | ---: |
| Kite RS | FWD | 12.47 s | 67.09 m | 185.4 km/h | 128.68 s |
| Veil S2 | RWD | 11.47 s | 70.32 m | 194.4 km/h | 126.95 s |
| Sumit GT | AWD | 7.35 s | 59.30 m | 194.4 km/h | 124.41 s |

**Performance** — RTX 3050 Laptop GPU, Direct3D 12, 1280×720, default settings, one player plus three rivals. Over 360 normal-speed frames per event in the second development run, median / p95 / p99 frame times were 6.95 / 7.11 / 7.26 ms on R01 and 6.95 / 7.08 / 7.15 ms on R02. The scripted career process ran for 148.76 s with a 587 MiB peak working set. Full-route frame capture and 1080p testing remain open.

**Storage and recovery** — D: had 86.14 GiB free before P6 and 84.68 GiB after packaging. Previous builds remain in place. Keep MidnightCity as the P5 fallback. No new tools, music or external assets were added.

**Open** — The low-poly bodies, scenery and synthetic audio are prototypes. Play with a keyboard and a physical controller, check readability, compare cars and collect human results before finalising prices, handling, rival pace and medals. A disconnected Windows playthrough is still pending. P7 covers presentation, input and audio.

### P5 · Midnight City · 15 December 2026

**Play** — Extract the entire ZIP on a writable drive. Run Midnight.exe and press M or select City events. Up and Down select one of twelve quick races. Left and Right change opponent pace. Enter starts the event. R resets to the last gate, F leaves the event and G opens Garage Quay. F3 toggles the guide. From the main menu, Enter still opens the garage and H opens the proving ground. See [HowToPlay.txt](Tools/HowToPlay.txt).

**Changes** — The nine junctions share one set of two-way roads, including the two separated links. The physical mesh, minimap, overview, turn cues, checkpoints and AI use the same paths. Free drive follows the current road toward its next legal junction, then chooses a shortest legal route to G. Saving a quick-race record changes no credits or unlocks. Garage races R01 and R02 remain the paid events. Legacy PM1 records keep their wallet, paid finishes, upgrade, paint and volume when converted to PM2. Keep a separate backup of P4 saves. The extracted P5 package starts with its own PlayerData directory when first saved.

**Authoring** — In Unity use Midnight > City > Route editor. Pick an example, give the draft a unique ID and name, clear the path and click the junction letters in travel order. Close a circuit with its start letter. Choose laps, rivals or the solo gold target. Check the preview arrows and simulate the lines before appending. This writes a new quick race to [CityEvents.json](Game/Assets/Midnight/Content/Resources/CityEvents.json). Preserve the first two garage entries. Pace multipliers and payouts live in the same file. Recheck the map and run the City suite after changes.

**Windows evidence** — Development player `P1-20261215-064157-837`, logs and screenshots in `LocalOnly/QA/20261215-124123-538`. From the project root, run `.\Tools\Phase1.ps1 City` with the editor closed. Passed all 24 Edit Mode tests and 54,582 downward collision probes on the roads, lanes and routes. The physics run drove R06 and R10 first, then the other events. One automated starter car completed 83.325 km of scheduled race distance. All 27 rival entries finished without resets. The simulation used accelerated time, fixed 60 Hz physics and Sport difficulty. Times below are simulated seconds, with splits taken at junction exits. R12 took 4 min 40.54 s on its first lap.

| Event | Rivals | Driver finish (s) | First circuit lap (s) | Splits | Driver peak (km/h) |
| --- | ---: | ---: | ---: | ---: | ---: |
| R01 | 3 | 247.57 | 127.55 | 8 | 146.7 |
| R02 | 3 | 128.15 | — | 3 | 129.0 |
| R03 | 0 | 106.00 | — | 2 | 144.4 |
| R04 | 3 | 381.60 | 193.78 | 10 | 148.8 |
| R05 | 3 | 155.47 | — | 3 | 147.3 |
| R06 | 0 | 146.13 | — | 2 | 149.2 |
| R07 | 3 | 311.29 | 158.77 | 8 | 121.0 |
| R08 | 3 | 128.86 | — | 3 | 147.3 |
| R09 | 0 | 149.29 | — | 3 | 139.4 |
| R10 | 3 | 424.17 | 215.94 | 10 | 148.8 |
| R11 | 3 | 378.36 | 191.65 | 10 | 147.3 |
| R12 | 3 | 553.57 | 280.54 | 16 | 147.3 |

**Garage and recovery** — The isolated profile completed Quay Lights and Last Ferry, changed paint and volume, bought tyres, retained both records and had 1,200 CR after both payments. Five aborts, duplicate payment protection, relaunch and damaged-primary recovery passed. A reset on either crossing kept the car within 1 m of its original deck with four tyres grounded. Checked the map, garage, flyover and tunnel screenshots. On the RTX 3050 Laptop at 1280 × 720, two 360-frame samples at normal simulation speed gave median / p95 / p99 times of 6.95 / 7.05 / 7.12 ms and 6.94 / 7.18 / 7.26 ms. These cover the opening straights only. The player used 587 MiB peak working set in the 67.56 second garage run. The accelerated 12-event run took 108.14 seconds.

**Tuning** — The first checks exposed a duplicated ramp point and an overly tight entry at F. Adjusted the approach and placed the grid before the first bend. R03, R06 and R09 have provisional gold targets of 110, 151 and 154 seconds from the first measured driving pass. Silver and bronze allow 10% and 25% more time. Compare with human runs before finalizing these values. The evidence covers the current starter car. Additional vehicles in P6 need their own maximum-speed, overtaking and braking checks.

**Package** — `LocalOnly/Builds/MidnightCity-20261215-064552-928.zip` (44.6 MiB). The Preview action built a non-development Windows x64 player, extracted the ZIP and ran the Bootstrap / TestTrack / Bootstrap smoke sequence on the packaged executable. Full event driving used the corresponding development player. See `LocalOnly/QA/20261215-124543-332` for the SHA-256 and logs. No saves, music, debug symbols or test logs in the ZIP. All new project files stayed on D: with 86.37 GiB free at the first test and 85.30 GiB after packaging. No new tools or downloads.

**Open** — Test the editor window interactively, manually drive both directions, try a physical gamepad, verify play with networking disconnected and evaluate difficult starts, pause, audio and blocked rivals. Art and sound are prototypes. The supplied music remains outside the package. The city stays loaded as one unit. Review streaming again with production assets. P4 was the fallback for this build. See the P6 entry for subsequent work.

### P1–P4 Windows checks · 15 December 2026

- **P1** — Unity Personal 6000.3.30f1 imported the project, produced the URP scenes and lockfile, ran 19/19 Edit Mode tests and built Windows x64 Mono on D:. The player loaded Bootstrap, TestTrack and Bootstrap again. No new tool downloads. Project Library measured 1.70 GiB.
- **P2** — The initial 227 m trial ended before the car could stop. Repeated on a separate 540 m pad with the same tune. Observed 30.1, 60.0 and 119.7 FPS. All three runs recorded 12.4667 seconds to 100 km/h and 67.0899 m to stop under full braking. Keep this as a tuning baseline. The handling and rival evidence is in `LocalOnly/QA/20261215-005437-443` for build `P1-20261214-185405-176`.
- **P3** — The accelerated player check kept physics at 60 Hz. All three opponents finished ten circuits and two sprints with zero resets and event objects cleared between attempts. These were repeated runs with the same lanes and an idle player.
- **P4** — Development build `P1-20261215-023606-320`, evidence in `LocalOnly/QA/20261215-083437-837`. Disposable profile, five aborts, a two-lap finish in 245.06 s (256 gates), 700 CR, one 600 CR tyre purchase, Rose paint and high volume. The sprint finished in 134.59 s (144 gates), leaving 1,000 CR. Duplicate payouts rejected. A second launch read both records and the upgraded car. In a second disposable directory the player recovered a damaged primary from the backup and saved again. Hidden-window screenshots were invalid. Repeated visibly and checked the adjusted chase camera and garage.
- **Frame times** — RTX 3050 Laptop, D3D12, URP at 1280 × 720 with three opponents. For each route the player sampled 360 frames at normal speed near the start, then accelerated the remainder of the test. Quay Lights p50/p95/p99 measured 6.94/7.10/7.20 ms and Last Ferry 6.94/7.11/7.17 ms. Unity switched to CPU timestamps. These samples do not cover full laps.
- **Reproduce** — In a fresh PowerShell at the project root, run `.\Tools\Phase1.ps1 Playtest` for scene preparation, editor tests, a development build, smoke checks, both races and reload. Run `.\Tools\Phase1.ps1 PlayerChecks -Player 'path to development Midnight.exe'` for the cap comparison, career and 12 rival runs. Keep the window visible. Use `.\Tools\Phase1.ps1 Preview` after preparation for the non-development build, ZIP, extraction and launch check. ZIPs exclude test profiles, debug information and supplied tracks.
- **Package** — Harbour-20261215-024640-024.zip (44.6 MiB) passed the extracted scene smoke check. SHA-256 and logs in LocalOnly/QA/20261215-084630-552. Session disk readings on D: went from 88.24 to 85.02 GiB free. Development playthrough took 65.63 s and peaked at 574 MiB working set.
- **Open** — Human handling and gamepad feedback, pause and recovery drills, audio mix, disconnected launch and playthrough. Several scenery meshes are visual only. Review the waterfront before expanding the city. The P5 entry above supersedes this earlier checkpoint.

### P1 work log · 14 December 2026

- **Preflight** — D: started at 98.45 GiB free. The official editor release metadata lists a 4,207,776,656-byte download and 8,409,078,187 bytes installed. Even allowing a second download copy, extraction, the proposed cache budget and 15 GiB reserve, the setup fits on D:. C: started near 3.26 GiB free.
- **Hardware** — i5-12500H, RTX 3050 Laptop GPU and Intel UHD detected. The .NET process reports a 7.63 GiB memory budget. Installed RAM and actual GPU used by Unity still need confirmation.
- **Toolchain** — User confirmed Personal eligibility. Selected [Unity 6.3 LTS](https://unity.com/releases/unity-6/support) patch `6000.3.30f1`, revision `2fdaaa454674`, Windows x64 Mono development player. No IL2CPP or additional platform modules. [Unity Personal activates through Hub](https://docs.unity.com/en-us/engine/6000.3/manual/get-started/install-and-upgrade/licenses-and-activation/license-activation-methods).
- **Source** — Reused the existing local Git checkout. Added root exclusions and `Game` project sources with stable Unity metadata. Requested URP 17.3.0, Input System 1.17.0 and Test Framework 1.4.6. The lockfile and generated scene assets must come from a successful Unity import and preparation run. Review and keep those files after generation.
- **Setup scene** — The preparation command creates a URP renderer, materials, Bootstrap and TestTrack scenes. Both use a 200 m straight with cyan and pink edge markers. Enter, gamepad south or the button switches views. Escape or gamepad east returns, then exits. No driving systems in P1.
- **Checked outside Unity** — Source preflight passed, 11 unique asset and folder GUIDs, valid JSON, Roslyn syntax parse of three C# files, ignore rules, invalid editor and player rejection, D: temporary and cache environment restoration. None of these exercises Unity APIs.
- **Downloads** — Verified Unity Technologies SF Authenticode signatures on both installers in `LocalOnly\Downloads`. Hub 3.22.6 SHA-256 is `2BD8B7086C0BC986F033A31B55BC5D1F5452D10CAB66B5F41C98AB5D84CABFA2`. The editor matched Unity's release metadata including the MD5 digest `1dbe3b1a29edc96eb4433c9eee7a9889`. Removed temporary segments and duplicate downloads. Approximately 90.26 GiB free on D: after cleanup.
- **Initial installer issue, resolved by user setup** — Windows returned “Illegal System DLL Relocation” on both installer launches from the agent environment. No installation or activation verified. The local setup launcher's menu and exit path passed. Its interactive installation paths remain untested. No package resolution, Unity compilation, player, benchmark or offline test result yet.

### P4 · Harbour District prototype

- Starting point is Phase 2 commit `dd13050`. The combined patch includes P3 and P4. Keep the earlier Unity gates pending until tested. With Unity closed, run `.\Tools\Phase1.ps1 Race` in PowerShell at the checkout root. The launcher prepares scenes, runs 19 Edit Mode cases, builds and runs a scene smoke test. Launch the printed Midnight.exe for a manual run. The smoke test alone does not drive a car.
- At the main menu use Enter for Garage or H for Handling. Select using arrows and Enter, gamepad D-pad and south, or mouse. Finish R01 to open R02 and earn 600 to 900 credits. Change paint, buy sport tyres once for 600 credits, and adjust sound in the garage. A finish posts one payment per attempt. Record both personal bests before relaunching. Garage changes and finished attempts persist. Unfinished races do not.
- R02 reuses the first 1.7 km in reverse from G to H to E, turns east through Glass Mile, then heads south to the yard. Both routes field three physical rivals. Race controls below still apply. F enters free drive, G returns home. Stop at the yellow garage marker to enter the bay. Tab switches handling only in the lab.
- In this checkout the development profile is `LocalOnly/QA/PlayerData/garage.pm` with a .bak sibling after a replacement. Outside the development Builds hierarchy it is beside the player in PlayerData. If saving fails, the prior state stays in memory. Retry before leaving results. A damaged primary falls back to a valid backup. Both damaged files disable saving. Protect any existing profile before testing a clean user.
- Isolated tests exercise both courses, three AI lanes, payouts, tyres, personal records, customisation, failed writes and backup recovery. They use a mathematical steering simulation and a memory-backed file store. See the Windows test record above for the separate in-engine results and outstanding manual checks. The waterfront shader, geometric shopfronts and synthetic engine and cue tones are prototypes. No outside assets or supplied music are bundled.
- Optional long test `.\Tools\Phase1.ps1 RaceSoak` runs ten circuits and two sprints with all rivals. It requires 12 clean group finishes with no AI recoveries. Review QuayCheck.log and the manual offline playthrough separately.

### P3 · Quay Lights

- Keep the P1 and P2 playtest gates open. With Unity closed, run `.\Tools\Phase1.ps1 Race` from the project root. This prepares the setup scenes, runs Edit Mode tests, builds the development player and smoke-tests scene transitions. The runner prints the path to Midnight.exe. The old P1 folder prefix remains for compatibility. Open the player manually to drive.
- Choose the first race in the garage. H or gamepad west from the menu opens the handling lab. Use the same driving controls in both modes. During R01, use P or Start to pause, R or north to recover, T or west to restart, F or Select for free driving and Escape or east for the menu. F3 toggles the racing line and progress readout.
- Two laps of a clockwise 3.2 km blockout link Garage Quay, Night Market, Neon Cross and Ferry Pier. Timing planes are 25 m apart. The physical streets and junctions remain when leaving the event. This is a flat first layout with side spurs. P4 adds rewards and saving. Traffic and finished city art remain outside this prototype. The player result is final when the player finishes. An unfinished rival is marked DNF.
- Six C# tests cover continuity, timing, missed gates, wrong direction, recovery, standings and ten simple steering simulations. They cannot validate tyre forces. Run `.\Tools\Phase1.ps1 RaceSoak` separately to build and check ten two-lap WheelCollider runs. The test uses an idle player and three rivals with distinct lane offsets. It allows up to 4,000 seconds for the extended P4 runs. Look for twelve clean group finishes, no recoveries and the pass marker in QuayCheck.log.
- In a manual run verify the grid holds through the countdown. Pause mid-turn and confirm the clock stops. Check cut and reverse attempts, reset just before the line, restart five times, finish both laps and switch to free driving. Reverse the loop and verify that no race lights, invisible barriers or rival cars remain. Test a new race after returning to the menu. Record results and issues before accepting P3.

### P2 handling prototype · 14 December 2026

- The project targets the installed editor’s bundled Input System 1.20.1, Test Framework 1.6.0 and URP 17.3.0. Enable the built-in vehicles module for WheelCollider. The P1 smoke route remains separate from interactive driving.
- With the project closed, run `.\Tools\Phase1.ps1 Handling` from the repository root in PowerShell. This performs the P1 prepare, tests, Windows build and smoke steps before the P2 trials. The build still uses the P1 folder prefix. Review the newest LocalOnly QA logs and Handling.csv for zero-to-100 km/h seconds, braking metres and observed fps. Investigate differences over 5%. Caps missed by over 10% remain unverified. Do a separate disconnected launch.
- Launch the resulting Midnight.exe. H or gamepad west opens the handling lab. WASD or arrows steer and use the pedals. On a gamepad use left stick and triggers. Hold brake at rest for reverse. Space or south applies the handbrake. R or north resets. Tab or west switches Grip and Slide and resets. Escape or east returns to the menu.
- Drive clockwise between the coloured stripes. Start on the west straight, turn right at the north end, pass through the eastern tunnel, then turn right again. For the auxiliary apron leave through the blue line gap after the tunnel. Turn left for the skidpad, then north for the ramp and kerb or south for the slalom.
- For both presets complete three consecutive laps, check reverse, trigger a controlled slide, recover, check camera clearance in the tunnel and verify upright reset. Record best times, steering feedback, actual gamepad coverage and outstanding faults. Keep P2 open until these results are available.

### Reproduce P1

Open [Setup-Phase1.cmd](Setup-Phase1.cmd) from Explorer in the project root. Select 1 for Hub, 2 for Editor, then 3 for Hub sign-in and Personal activation. Skip steps already completed. Verify each destination shown by the launcher before accepting the installer. Cancel if the installer requires C: for tools. The launcher requests `LocalOnly\Tools\Unity Hub` and `LocalOnly\Tools\Unity\6000.3.30f1`. Skip optional modules, sample projects and automatic editor downloads. If needed, locate the installed Unity.exe in Hub. Use `LocalOnly\Downloads` for Hub downloads and `LocalOnly\Tools\Unity` for editor installations. Check those preferences before subsequent downloads.

After installation and activation, close the project before running batch commands. Use a fresh PowerShell window from the project root.

~~~powershell
.\Tools\Phase1.ps1 Check
.\Tools\Phase1.ps1 Verify
.\Tools\Phase1.ps1 Open
~~~

The default editor path is `D:\Project Midnight\LocalOnly\Tools\Unity\6000.3.30f1\Editor\Unity.exe`. Pass `-Editor` with a verified D: path if different. Check runs source checks only. Verify launches separate editor processes to prepare, reopen and run the Edit Mode suite, then build. It launches the new player for a 180-frame smoke test. Open is for manual inspection. Individual stages are available as Prepare, Test, Build and Smoke. Smoke requires `-Player` with the full path to the generated Midnight.exe.

Collect logs, XML, timings and path records in `LocalOnly\QA` and builds in `LocalOnly\Builds`. TEMP, TMP, UPM, Asset Store and Bee are scoped to the runner's child processes. Verify actual disk use and configure GI cache before any light bake. Review active GPU, memory, Library size, frame times and visible scene output. For final P1 acceptance, launch the player from the full build folder while disconnected, open the track, return and quit. The smoke test does not change network settings or prove disconnection.

