# Project Midnight | Game and production plan

**Phase 9.3 · Lantern Row** | 22 December 2026 | Working title | [Development instructions](CODEX.md)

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
| Expansion candidates | Dedicated drift scoring, drag races, more districts and cars, cockpit view, traffic, active weather, police, other platforms and multiplayer. Each needs its own decision and budget. |

The first three event formats are sprint, circuit and solo time trial. Drifting as a driving technique can exist well before a judged drift event. Fixed wet streets provide the signature look without committing to weather simulation. Race roads can be closed to ambient traffic in the first release.

## 2. One city, many routes

Use one road network for free driving, event selection, navigation, opponents and race boundaries. A race selects a path and temporary objects on those streets. Fixing a kerb in free roam must also fix it in every race. Keep the full city physically open once it exists. Gate career challenges through results, keeping exploration available.

### City sketch

The current map extends the A–I core in the original sketch below. It has **70.260 km of unique centreline, 47 two-way roads and 26 junctions**. The original flyover D–F and tunnel G–I still skip E and H. Purple lines indicate those connections on the full map. Every other road joins at its two named endpoints. The final surveyed length supersedes the first P8 layout.

| Area | Junctions | Links added in P8 |
| --- | --- | --- |
| Old Quarter | J Old Town, K Tin Street, L Canal Steps, M Paper Mill | JK, KL, LM, MJ, MK, KD, JA, GL |
| Akari Pass | N Quarry Bend, O Akari Pass, P Cloud Peak, Z Tea House | JN, NO, OP, PQ, NA, BZ, ZO, ZP, PC |
| East Harbour | Q North Point, R East Marina, S Ocean Park, T Breakwater, U Beacon Hill | CQ, QR, RS, ST, TU, UQ, RT, RF, IS |
| Airport | V Terminal One, W Cargo Gate, X Hangar West, Y South Runway | LX, XW, WV, SV, XY, YV, YW |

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

These P8 events share the free-drive network. Distances are from the Windows player's route logs. The new medal times are provisional.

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
| P9.4 | Night lighting | Tune street lights, shadows and wet surface reflections. Check turn cues at speed. |
| P9.5 | Weather | Add rain, puddles and atmospheric depth with adjustable settings and a clear alternative. |
| P9.6 | District variation | Extend the tested road and art treatment in stages with individual plans for the other neighbourhoods. Retain garage access and both split levels. |
| P9.7 | Graphics performance | Measure memory, frame times and transitions on both presets before introducing traffic. |
| P10 | Traffic and activity | Add adjustable ambient drivers and junction behaviour. Check crossings, blocked lanes and race transitions. |
| P11 | Overworld interaction | Extend the P8 map to drive-up race starts, meets, shop discovery and route guidance. Test departure and return on the same streets. |
| P12 | Vehicles and customisation | Improve body geometry and fitting options with handling and compatibility checks. |
| P13 | Events and rivals | Prototype additional race rules and roaming challenges, verify scoring and retry behaviour. |
| P14 | Career and story | Test crew invites, progression, save migration and rewards. Decide whether to gate new road access before implementing it. |
| P15 | Presentation | Assess weather, lighting and cinematics against visibility and performance. |
| P16 | Audio, balancing and optimisation | Tune the mix, handling, targets and performance after playtesting. |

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
| P9.4 · Night lighting | Proposed next | Tune light falloff, shadows and wet street reflections. Check the racing cues on both presets. |
| P9.5–9.7 · Environment | Proposed | Add weather, extend the treatment district by district and profile the city. |
| P10 · Traffic and activity | Proposed | Test ambient drivers and interactions with races. |
| P11–P17 · Further development and release | Proposed | See the sequence in section 5. Clean disconnected verification remains open. |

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

