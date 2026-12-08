# EcoBalance — System Architecture (v0.3)

**Owner of this document:** Tan Wei Leong (Tech Lead)
**Status:** v0.3 for Milestone 3, updated 26 Nov 2026 (v0.2 was Milestone 2, v0.1 Milestone 1). It describes what is built and what is planned. Anything planned is marked *(planned)*.

See also: [toolchain.md](toolchain.md) (technology choices), [data-pipeline.md](data-pipeline.md) (asset/data rules) and [deliverables.md](deliverables.md) (M1/M2/M3 targets).

## 1. Tech stack (summary)

| | |
|---|---|
| Engine | Unity **6000.6.0f1** (Unity 6), URP |
| Language | C# |
| Target platform | Android tablet |
| Source control / CI | GitHub + GitHub Actions (GameCI): repo checks + EditMode tests (unit, scene smoke, performance) on PRs into `main` (no nightly run); `v*` tag / manual Android build, APK stored on team Gitea ([CI details](infra/ci.md)) |
| Project management | Jira (SCRUM project) |

## 2. Architecture diagram

Split into three small diagrams so each stays readable on GitHub.

### 2.1 Overview — main blocks

```mermaid
flowchart LR
    DATA["Data assets<br/>Species, Resources"]
    CORE["Simulation core<br/>packages/ecosim"]
    APP["Unity app<br/>apps/mobile/EcoBalance3D"]
    ANIM["Procedural animation<br/>packages/procanim"]
    CI["Tests + CI<br/>GitHub Actions"]

    DATA -- "read by" --> CORE
    CORE -- "populations" --> APP
    APP -- "Tick / Reset" --> CORE
    APP -- "motion state" --> ANIM
    CI -- "tests + APK" --> CORE
    CI -- "builds" --> APP
```

The core never depends on the app (arrows into `packages/ecosim` are calls through its public API; see section 7).
The two packages don't know about each other: the app's `AnimalMotionBridge` is the only link between the AI and the animation.

### 2.2 Simulation loop — every tick

```mermaid
flowchart TB
    BTN["Speed buttons<br/>Play / Pause / Reset, x1-x8"]
    CLK["SimulationClock"]
    ECO["EcosystemSimulator<br/>Formula: regrow, graze, predation, growth<br/>Events: regrow only"]
    POP["PopulationDisplay<br/>on-screen counts"]
    SPN["CreatureSpawner<br/>3D animals"]
    BRN["Animals (AnimalBrain)<br/>eat, catch, starve"]

    BTN --> CLK
    CLK -- "1. Tick()" --> ECO
    CLK -- "2. Refresh()" --> POP
    CLK -- "3. RefreshVisuals()" --> SPN
    ECO -- "populations" --> POP
    ECO -- "populations" --> SPN
    SPN --> BRN
    BRN -. "Events mode: caught / starved -1" .-> ECO
```

The simulator has two modes (`EcosystemSimulator.mode`):

| Mode | How populations change | Used by |
|---|---|---|
| **Formula** (default) | Each `Tick()`: predation = rate × predators × prey; grazers share grass; well-fed species grow, underfed ones starve. Deterministic. | EditMode tests, balancing |
| **Events** | Only from what the 3D animals do: a leopard catch → sheep −1; an animal whose HP reaches 0 → −1; a male and female pair breeding → +1. Rules follow the design research (Simulation Logic): Fullness / Hydration −20 (sheep) / −12 (leopard) per day, look for food / water at 50% or less, 100 HP lost at 20 per day per empty need, +40 graze / +60 drink / +80 catch, hunt at ≤50% with 70% success and a 1-day rest after a miss, breed at ≥70% Fullness every 5 (sheep) / 12 (leopard) days per pair. `Tick()` only regrows grass and water. | HimalayaSimulation (Free and Guided) |

In both modes the numbers live in the simulator and `CreatureSpawner` keeps one model per animal; the animal that was caught or starved is the one removed.

### 2.3 Animal AI — one animal

```mermaid
flowchart TB
    SPN["CreatureSpawner"]
    BRN["Animal brain<br/>picks most urgent goal"]
    ACT["Actions<br/>Wander, Seek, Flee, Hunt, Idle"]
    REG["EcoRegistry<br/>nearest prey / predator<br/>spatial hash grid"]
    PATCH["ResourcePatch<br/>grass, water"]
    BRG["AnimalMotionBridge<br/>action to motion state"]
    PA["ProcAnimator<br/>packages/procanim"]

    SPN -- "spawns + registers" --> REG
    SPN --> BRN
    BRN --> ACT
    ACT -- "Flee / Hunt" --> REG
    ACT -- "Seek" --> PATCH
    BRN --> BRG
    BRG -- "alert / stalk check" --> REG
    BRG -- "SetState, look target" --> PA
```

Solid box `packages/ecosim` = reusable core; everything in `apps/mobile` depends on it, never the reverse (see section 7).

**How the parts communicate**
- **App flow (M2):** `ScreenFlow` wires the menu screens by button name: `HomeScreen` → `EcosystemSelectionScreen` → `ModeSelectionScreen` → **Guided** (straight into `HimalayaSimulation`, 10 Blue Sheep / 2 Snow Leopards) or **Free** (`ConfigurationScreen`, which loads `HimalayaSimulation` additively behind the menu with time paused). In Free the player sets starting numbers with `SpeciesCounter` (default 10 / 2 from the live conservation status, max 50 each since 5 Nov; 100 + 100 jammed the NavMesh on tablets); **Start** stores them in `EcosystemSimulator.StartingPopulationOverrides`, resets the ecosystem and resumes time. When a run starts, `SimHud` loads Shu Min's HUD on top: `UI` in Free, `GuidedExploration` in Guided (same panels plus her intro, event and feedback cards). Both show one dark day pill (day, season, weather, °C) and the live Everest weather top-left; the old season pill hides. Guided ends on Shu Min's `EndingScreen`; her `EndingGallery` opens on top of the run or the ending (`Guided/GuidedScreens`). The settings button on every screen opens a volume slider (all sound, saved in `PlayerPrefs`). The Field Journal opens over the paused run; Back asks before leaving. (The project skips scene reload on Play, so `ScreenFlow` also wires the scene that is already open.)
- **Tick loop:** `SimulationClock` ticks `EcosystemSimulator` (every `secondsPerTick`, or once per game day when a `ClockService` is set); the simulator's `Ticked` event then refreshes `PopulationDisplay` and `CreatureSpawner` once, whoever ticked (single sim clock, Dillon). Play / Pause / Reset / speed (x1-x8) are on the clock, driven by `SimulationSpeedController` buttons. Reset calls `ResetEcosystem()` (starting populations).
- **Agents:** `CreatureSpawner` keeps the number of 3D animals in line with the population (one model per animal, rounded like the label) and registers each one in `EcoRegistry`. Herds and leopard territories spawn in their real habitat heights, away from the map edge, each herd on one river bank. In HimalayaSimulation each animal runs `AnimalBrain` (utility AI): flee > hunt > eat / drink > mate > wander, driven by Fullness, Hydration and HP. `AnimalPerception` decides what an animal can see (vision cone + line-of-sight raycast; sheep see 300°, always sense a leopard within 10 m, a stalking leopard only within 9 m). Leopards stalk, then sprint, and give up after a short chase; sheep that see one warn their herd and remember the spot (`DangerMemory`). Pathfinding is Unity's NavMesh (A*); in Events mode it reports `RecordPredation` / `RecordEat` / `RecordStarvation` to the simulator. Each animal's `GoalOrientedAnimalBrain` scores its goals by need urgency and runs behaviour-tree actions: Seek finds the nearest `ResourcePatch`, Flee and Hunt ask `EcoRegistry` for the nearest predator / prey (from the Eats relationships).
- **Animation:** `AnimalBrain` adds an `AnimalMotionBridge`, which adds a `ProcAnimator` (our procedural animation, `packages/procanim`) and turns the brain's action into a motion state each frame (walk, run, flee, stalk, eat, drink, alert, die). `ProcAnimator` measures speed and turning from how the NavMeshAgent moved the animal, finds the legs, head and tail in the static mesh, and animates a pivot child plus the mesh's vertices. Settings per species: `Resources/Motion/<species asset name>`.
- **Spatial grid:** `EcoRegistry` answers nearest-prey/predator/food queries from an 8 m spatial hash grid once a species has 32+ animals (rebuilt once per frame, searched ring by ring); smaller groups use a plain scan. Measured: 500 animals 0.87 ms per frame (`PerformanceTests`). Press **G** in Play mode (Editor/dev builds) for the debug view.
- **Data in:** the simulator and AI read `SpeciesDefinition` / `ResourceDefinition` assets. Prey comes from `SpeciesDefinition.GetSpeciesTargets(RelationshipType.Eats)`.
- **Data out:** population counts live in `EcosystemSimulator.populations` (a dictionary keyed by species asset). The UI reads them directly for M1. From M2 the UI reads through `ISimulationDataProvider`, so it never depends on simulation internals.
- **Selection → inspection:** `ObjectSelector` publishes the selected object on the shared `SelectionContext` asset, and `InspectorPanel` listens to it and shows `IInspectable` stats.

## 3. Components and owners

Owners follow the M1 Technical Deliverable plan. *Primary* owners are listed first.

| Component | Key scripts / assets | Deliverable | Owner(s) | M1 status |
|---|---|---|---|---|
| Ecosystem Simulation Core | `packages/ecosim`: `EcosystemSimulator`, `EcoRegistry`; app: `SimulationClock` | T03 | Wei Leong, Reginald | Done: Formula + Events modes (eat / catch / starve), registry, Play/Pause/Reset/speed; tested |
| Relationship System | `Relationship`, `SpeciesDefinition.relationships` | T01 | Zhi Jie | Done (Eats / Needs / Affects), with tests |
| Entity Data System | `SpeciesDefinition`, `ResourceDefinition`, Need/Goal/ActionDefinition, species assets | T02 | Li Juan, Yusuf | Done: data-only species incl. needs/goals, audio, 3D model |
| Species authoring tool | `Editor/AnimalCreator` | T02 | Li Juan | Create + edit species from an Editor window |
| Simulation Data Display (UI) | `PopulationDisplay`, `UI/PopulationCounter`, `UI/ResourceLevels`, `UI/EventFeed`, `SimulationData/*` providers | T04 | Yan De, Dillon | Species and resource counts, resource levels and an event feed on screen, with tests; provider adapter planned M2 |
| Configuration flow | `UI/Configuration` (`MainMenu`, `ConfigurationScreen`, `SpeciesCounter`), HomeScreen + ConfigurationScreen scenes | F01 | Reginald, Shu Min | Set starting populations, then Start |
| Agent AI Controller | `GoalOrientedAnimalBrain` + behaviour tree (`Behaviourtreecore/*`), `ResourcePatch` | T07 | Yusuf, Zhi Jie, Reginald | Done: needs → goals; Wander, Seek grass, Flee, Hunt; goal-selection tests |
| Visualisation (population → agents) | `CreatureSpawner`, Blue Sheep and Snow Leopard 3D models | T03/T04 | Wei Leong, Li Juan | Agents spawn by population and register in `EcoRegistry` |
| Procedural animation (M2) | `packages/procanim`: `ProcAnimator`, `MotionStateMachine`, `SpringFloat`, `LegLayout`, `Appendage`, `BodyDeformer`; app: `AnimalMotionBridge`, `Resources/Motion/*` | SCRUM-267 (TI-10) | Wei Leong | Done: our own animation instead of Unity's Animator; 13 motions incl. legs/head/tail found in the static meshes, child-friendly death; data-driven; 36 tests, 0.085 ms per frame for 500 animals |
| Spatial grid (M2) | `packages/ecosim/Runtime/EcoRegistry.cs`; debug view `DevTools/SpatialGridView` | SCRUM-264–266 (TI-16) | Wei Leong | Done: 8 m hash grid with ring search; same answers as a full scan (500-animal test); 20 vs 500 animals benchmark in the perf history |
| Selection & Inspection | `Selection/*`, `Inspection/*`, `InspectorPanel` | F09 | Yan De | Tap-to-select + inspector panel framework |
| Audio | `Audio/AudioManager`, `Audio/AnimalAudio`, `Terrain/RiverAudioTracker`, BGM + species SFX | — | Li Juan | Done: BGM/ambience, sheep and leopard sounds, river sound that follows the camera, pop on the animal card; Sound Settings with Music / Voice / Sound Effects sliders (`Audio/AudioPrefs`, `ScreenFlow`). M3: `Audio/UIClickSound` gives every button the same click, mascot button its own SFX (from the audio prof); spatial audio distance fixed for the bigger map; mascot voice clips in `Resources/MascotVoice` (`UI/Mascot.Speak`); 29 Nov: `Audio/AmbientAudio` plays day / night / rain ambience (`Audio/SFX/Ambience`), rain follows `WeatherVisualController` |
| Population history (M2) | `packages/ecosim/Runtime/History`: `PopulationHistory`, `PopulationHistoryRecorder` | T05 / F05 | Wei Leong | Done: per-day species and resource values, read by the graph and the case detector; tested |
| Investigation cases (M2, Free Exploration) | `packages/ecosim/Runtime/Cases`: `InvestigationCase`, `CaseEvaluator`, `CaseJournal`, `CaseDetector`; case assets in `Assets/EcoBalance/Resources/Cases` | F07 / Field Journal | Wei Leong (engine), Dillon (UI), design (case content) | Engine done and tested; journal UI done (see Field Journal row) |
| Balance model (M2) | `packages/ecosim/Runtime/Balance`: `BalanceModel`, `BalanceParameters` | T03 | Wei Leong | Headless agent model of design's simulation spec; proves cases are reachable; tested |
| Dev overlay (M2) | `Assets/EcoBalance/Scripts/DevTools/SimDebugOverlay` | — | Wei Leong | Editor and development builds only: day, populations, case status |
| Headless soak test (M2/M3) | `Assets/EcoBalance/Scripts/DevTools/HeadlessSoakRunner`, `EcoBalanceCIBuild.BuildLinuxHeadless`, `tools/vm/soak.sh` | — | Wei Leong | Linux headless build from CI, run weekly on the team VM for 2,000 simulated days; report + history on Gitea ([details](infra/ci.md)) |
| Himalaya terrain (M2) | `Scripts/Terrain`: `HimalayaWorldBuilder`, `HimalayaTerrainBuilder`, `HimalayaSplatPainter`, `HimalayaTreePlacer`, `HimalayaSightings` | — | Yusuf (generator), Li Juan (terrain data, `TerrainConfig`) | Done: real Everest-area heightmap, textures, trees, GBIF sightings |
| Live data (M2) | `IslandPlatform/WeatherManager`, `TerrainConfig` (Wikidata), bundled terrain tiles + OpenStreetMap water in `Resources/HimalayaData` (works offline; weather shows "offline"). live weather from Open-Meteo, no API key needed (M3; was OpenWeatherMap) | — | Li Juan | Done: live Everest temperature + condition (valley temperature derived), terrain counts |
| Utility AI + reproduction (M2) | `EcoSim/AnimalBrain` (utility scoring: flee, hunt, eat, drink, mate, roam) | T07 | Zhi Jie, Reginald | Done: per-animal hunger/thirst, pair mating; tuning by Wei Leong (spec timings, senses for the big map, fear beats hunger) |
| Integration build (M2) | branch `M2-Integration` | — | Wei Leong | Merges everyone's work into one playable build; merged into `main` at the milestone |
| Realistic world (M2) | `Terrain/HimalayaConfig` (Khumbu valleys box), `HimalayaRiver`, `WaterMeshBuilder`, `HimalayaResourcePlacer` (meadows), `GrassTuftMesh`, shaders `GrassWind`, `WaterFlow`; `CreatureSpawner` habitats | SCRUM-286 | Wei Leong | Done: real Khumbu heights (tree line 4,800 m in game, real about 4,200 m; snow line 5,200 m; rock on slopes over 30°), main river from the north mountain edge to the south edge (NavMesh-blocked except fords every 30 m; NavMesh area `Ford`, used only by fleeing or hunting animals via `EcoSim/FordAccess`; animals in the water swim and the card says Swimming), up to 5 glacier streams with fords, meadows kept off the water, 5 sheep herds + solitary leopard territories by habitat height |
| Crowded runs (M2) | `EcoSim/AgentUnstick` (path budget 1000/frame, nudges stuck animals, moves animals off tiny ledges), `AnimalBrain` (straight-line flee, no re-path while a path is pending, roaming stays on its own bank), `CreatureSpawner` (no spawns on ledges), `EcoSim/FreezeProbe` + `Editor/FreezeProbeRunner` (headless check) | SCRUM-321 | Wei Leong | Done 5 Nov: with 100 + 100 some animals froze (path queue overloaded). Headless probe `Unity.exe -batchmode -projectPath … -executeMethod FreezeProbeRunner.Run -freezeProbe -logFile probe.log`: 192/200 → 199/200 moving; at the new Free max 50 + 50: 100/100 moving, 53 fps. Animals no longer pause between walks. |
| Research numbers + health (M2) | `EcoSim/AnimalBrain` (Fullness, Hydration, HP, breeding), `EcoSim/AnimalData` (live status → starting numbers) | SCRUM-296 | Wei Leong | Done: values from the design research (see section 2.2, Events mode) |
| Perception (M2) | `EcoSim/AnimalPerception` | T07 | Reginald (Wei Leong: 300° prey vision, stalker and close-sense rules) | Done: vision cone + raycast line of sight, gizmo lines in the Scene view |
| Hunting, herd alarm, danger memory (M2) | `EcoSim/AnimalBrain` (stalk / sprint), `EcoSim/DangerMemory` | T07 | Yusuf (Wei Leong: research hunt rules, merge) | Done: stalk then sprint, give up and rest, herd alarm calls, sheep avoid places they saw a leopard |
| Guided Exploration (M2) | `Guided/GuidedChallenge`, `Guided/GuidedEffects` | SCRUM-297 | Wei Leong (design and screens: Shu Min) | Done: 4 seasonal chapters × 24 days (96 days), events BS/SL from `Resources/Guided/Events.json` (replaced M2 events GE01–GE08) with pausing 3-choice popups and timed buffs/debuffs, early collapse, 5 endings, Ending Gallery; uses Shu Min's `GuidedExploration` (intro, event, feedback cards), `EndingScreen` and `EndingGallery` scenes (`Guided/GuidedScreens`), code-built popups as fallback |
| Contextual Questions (M2) | `UI/ContextualQuestions` (Shu Min's `ContextualPanel` in `UI.unity`) | SCRUM-46 | Wei Leong (questions: Shu Min, Nomitha) | Done 4 Nov: Free mode, CQ01–CQ05 from the research doc, once per run, queued one at a time; pick a prediction → feedback → the first real outcome (A/B/C) is shown next to the prediction with a reflection; never right/wrong |
| Mascot Guidance (M2) | `UI/Mascot` (Shu Min's `MascotPanel` / `IntroMascotPanel`) | — | Wei Leong (design, dialogue, placement: Shu Min) | Done 4 Nov: FE-M01–14 and GE-M01–07 from the research doc; intro with Next / Skip / Got It, Help button, 45 s hints with a shared cooldown, animal reactions (birth, stalking, catch, escape) with Watch replace the top banner in Free; lines on Mode Selection and Configuration; never over another popup; voice-over in M3 |
| Action menu / FAB (prototype) | `UI/ActionMenu/*` | — | Yan De | Not in `HimalayaSimulation` for M2 (Yan De's 4 Nov version, PR #61, emptied the world when merged): the design doesn't let children add animals during a run, and Season / Weather / Hazard do nothing yet. `ScreenFlow` hides a `FAB` if one is added back |
| Menu flow + simulation HUD (M2) | `UI/Configuration/ScreenFlow`, `UI/SimHud`; scenes HomeScreen, EcosystemSelection, ModeSelection, FieldJournal, `UI` | SCRUM-298 | Wei Leong (screens + HUD design: Shu Min) | Done: buttons wired by name; the HUD shows live day, populations, vegetation / water with trends, animal inspection (Fullness, Hydration, Health, action, Did You Know); Field Journal over the paused run |
| Field Journal (M2) | `UI/FieldJournal`: `FieldJournalScreen`, `FieldJournalData`, `PopulationGraph`, `CaseDiscoveryToast`; scene `FieldJournalScene`; `FieldJournalTests` | SCRUM-277 | Dillon | Done: investigations and observations from the case engine, live population graph, case discovery popup during the run; opens over the paused simulation |
| Hunting camouflage (M2) | `EcoSim/TerrainCover` (used by `AnimalPerception`) | T07 | Yusuf | Done: a leopard on rocky or snowy ground is harder for sheep to spot |
| Terrain editor (M2) | `Terrain/TerrainEditTool` | — | Yusuf | In every build since 3 Nov (was Editor / development only): players sculpt and repaint the terrain, add or remove grass, and and draw or remove streams (drag a line: flowing water with drinking spots, animals swim across; Remove Stream also takes the map's glacier streams, the main river always stays) (3 Nov) while playing; Edit Terrain sits under the HUD's top-right buttons. Known: pink terrain can appear after edits (Yusuf) |
| Tooltips, action menu, camera (M2) | `UI/Tooltip/*`, `UI/ActionMenu/*`, `Camera/*`, `Terrain/HimalayaBuildProfile` | — | Yan De | Done: tooltip system, FAB action menu preview, flat-grass build profile (PR #51) |
| IslandPlatform HUD (M2, test scene) | `SpawnedPopulationSync` (`SpeedControlBar` and `IslandPlatformHud` removed in holiday clean-up, no scene used them) | — | Yan De | Done: speed bar, animal info and population sync for the IslandPlatform test scene (PR #54) |
| Weather & seasons (M2) | `EcoSim/SeasonWeather` | T06 | Wei Leong (system), Li Juan (live weather) | Done: 4 seasons of 5 days (1 real minute per day at 1x since 3 Nov; animal timings, breeding and grass regrowth scale with `ClockConfig.dayLengthSeconds`); river refill follows glacier melt (warm = full, freezing = low); heat raises thirst, cold raises hunger; Guided always starts in summer |
| "Watch!" moments + camera (M2) | `EcoSim/DramaDirector`, `HeartPop`, `Camera/TerrainCameraController` | — | Wei Leong (built), Yan De (camera owner: buttons, touch testing) | Done: banners for hunts / catches / mating / births with a one-tap follow; orbit camera (drag to spin / tilt, two fingers to move, pinch to zoom) kept over the terrain and lifted over hills, third-person follow, POV |
| Metrics export (CSV) | `SimulationData/DataLogging`, logged from `SimulationClock` each tick | T05 (optional) | Li Juan | Done: one row per tick (tick, Blue Sheep, Snow Leopards, trees), saved when the run ends (Editor: `EcoBalance3D/DataLogging/`, outside Assets so Unity does not import them; device: app data folder). M3: past runs shown in the Field Journal "My Runs" tab with 1–3 stars. Tree column not counted yet (trees are scenery) |
| CI / build / test pipeline | `.github/workflows/unity-ci.yml`, `tools/ci/repo-checks.py`, `packages/*/Tests/Editor/*`, `Assets/EcoBalance/Tests/Editor/*` | #4, #5 | Wei Leong | Done: repo checks + unit / smoke / performance tests on PRs into `main` (perf history per PR); tag/manual Android APK to Gitea ([details](infra/ci.md)) |
| UI/UX design | Figma / `docs/design/ui-ux`, `Assets/Scenes/UI.unity` | — | Nomitha, Shu Min (Design) | 16 M2 wireframes in `docs/design/ui-ux/wireframes`; menu screens and the simulation HUD built in Unity by Shu Min and wired up |

## 3b. M3 additions (Nov 2026)

| Component | Key scripts | Owner(s) | Status |
|---|---|---|---|
| Player actions (Guided) | `Guided/GuidedFire.cs` (grass fire: 3 water sprays put it out, spreads, burnt grass regrows slowly via `BurntPatch`), `Guided/GuidedPlant.cs` (tap a brown patch to plant grass, 3 helps per chapter) | Wei Leong | Done |
| Weather look | `Terrain/WeatherVisualController.cs` (fog, sun brightness, grass dries to straw in a heatwave, blends over 4 s), `Clock/DayNightLighting.cs` (sun x weather) | Li Juan (particles), Wei Leong (look) | Done |
| Water + river | `Terrain/HimalayaResourcePlacer.cs` (drinking spots spread along the whole river, cap 160), `Terrain/HimalayaRiver.cs` (river 4-12 m, streams 3-6 m) | Wei Leong | Done: fixes animals dying of thirst downstream |
| Demo hotkeys | `SimulationHotkeys.cs` 1-5 (Reginald); B fire, P plant, Y weather, 7/8/9 camera views, G grid, ` overlay | Reginald, Wei Leong | Done |
| Mascot timing | `UI/Mascot.cs`: waits for the family picker (and the loading card, if it is turned back on); season news waits for the welcome | Wei Leong | Done |
| Recorded voice-over | UXGD clips (`Audio/VoiceOver_M3`, Nomitha) copied into `Resources/MascotVoice` under the line's FNV hash (`manifest.csv`); 9 lines + the family picker use the recorded wording, the rest stay Kokoro AI placeholders (OK'd for M3) | Nomitha (VO), Wei Leong (wiring) | Done 26 Nov |
| Named family | `Guided/Family/*`: the blue sheep is now **Miloy** (was Milo, renamed to avoid a trademark clash) | Zhi Jie, Wei Leong | Done 26 Nov |
| UXGD trees | `Terrain/HimalayaTreePlacer.cs` places Nomitha's Pine Tree / Dead Tree prefabs as objects (ESA WorldCover tree cover, below the 4,800 m tree line, off slopes > 35°, 10 m from water, 5 m from meadows); 600 on PC, 300 on tablet; no shadows, layer Ignore Raycast; trunks are small Not Walkable NavMesh volumes, so animals walk around them | Nomitha (models), Wei Leong (placement) | Done 26 Nov |
| Faster, offline load | 16 Terrarium tiles for the M3 box bundled in `Resources/HimalayaData`; NavMesh baked coarser (voxel 0.25, tile 128; was 1.7 s of the 2.1 s load); **pre-baked NavMesh** (`Terrain/PrebakedNavMesh.cs`, `Resources/PrebakedNavMesh.asset`, Git LFS): the editor saves the walk map of each map setup (Guided Miloy, Guided Snowy, Free Exploration) under a key made from the map's inputs, devices load it instead of baking (~0.7 s on PC, several seconds on the tablet) and bake as before if no key matches; tree cap by build target (`HimalayaTreePlacer.MobileBuild`) so the editor (Android target) bakes the tablet's 300 trees. `UI/LoadingOverlay` is now only an invisible tap-blocker while the map builds (the visible card was removed in Dec); `[Himalaya] Load ms` log per step (PC after: terrain 0.2-0.4 s, paint 0.1 s, river + grass 0.06 s, trees 0.02 s) | Wei Leong | Done 26 Nov |
| Sound Settings | `Audio/AudioPrefs.cs` + `ScreenFlow.OpenVolume`: Music / Voice / Sound Effects sliders, saved, scaling the audio team's own mix | Wei Leong (UI look: Shu Min) | Done 26 Nov |
| Mobile smoothness | `UI/MobileFrameRate.cs` asks for 60 FPS on phones / tablets (Android ran at its 30 FPS default); HDR off in `Settings/Mobile_RPAsset` (PC asset unchanged) | Wei Leong | Done 26 Nov |
| Wildlife checklist (Free) | `UI/WildlifeChecklist.cs`: "Spot these animals!" 8 behaviours (eat, drink, flee, hunt, mate, hungry, thirsty); ticks when an animal within 90 m is on screen, or the tapped / followed one at any zoom, and only while it is really eating, drinking or mating (`AnimalBrain.IsHeadDown`, `IsMating`); HUD card style | Yan De (SCRUM-391), Wei Leong (integration fixes) | Done 26 Nov |
| Honest action labels | `UI/SimHud.cs`, `EcoSim/AnimalInfoUI.cs`: "Going to drink / eat" while walking, "Drinking / Grazing" only at the water or grass, "With a partner" while mating (a sheep used to show "drinking from the stream" on dry ground) | Wei Leong | Done 26 Nov |
| Event library missions (Guided) | `Guided/GuidedMissions.cs`: Shu Min's Blue Sheep / Snow Leopard event library, M3 subset: BS01 Miloy's First Summer, BS02 A Season of Plenty (decision + planting), BS03-F A Predator's Home, SL01 Snowy's First Summer. The child finds and taps animals, grass and water, or plants grass, instead of only picking a button; a small tracker lists the finds. Summer events (Days 2–4), skipped if Summer ends first; M demo key starts the next one | Shu Min (design), Wei Leong | Done 28 Nov |
| Daily missions + achievements | `Guided/GuidedAchievements.cs` (rules + saved unlocks), `Guided/GuidedDailyMissions.cs` (tracker card, Missions 1–3 are family decisions on Shu Min's event card, badge card; Mission 3 "Keep the Balance" asks how the family's needs affect other species, no right / wrong answer, 29 Nov): Day 1 Resource Explorer, Day 2 Survival Guardian, Day 3 Ecosystem Guardian; unlocks kept across runs, Retry and Restart | Dillon (SCRUM-377), Wei Leong (merge) | Done 28 Nov |
| Endings + Retry | `Guided/GuidedEndings.cs` (5 endings END01–END05 with the research doc's text, shared by the ending screen and gallery), `Guided/EndingCelebration.cs` (illustration, count-up stats, confetti, or gentle snow if the ending is sad or the focal animal died), Retry / Restart Story; animated population graphs | Dillon (SCRUM-376), Wei Leong (merge) | Done 28 Nov |
| Card rules | Mission start, finds, completion and badge cards are read, not voiced, and show no mascot (Shu Min's VO script has none); side UI (mission tracker, live weather) hides the frame a card opens, so nothing overlaps it; card text shrinks until it fits its box | Wei Leong (design: Shu Min) | Done 28 Nov |

## 3c. Holiday additions (Dec 2026)

| Component | Key scripts / assets | Status |
|---|---|---|
| 96-day story | `Guided/GuidedChapters.cs`: 4 seasons x 24 days; old M2 events GE01-GE08 removed; all 4 chapters use Shu Min's chapter card with the research doc's intro and goal text per story (Miloy / Snowy) | Done |
| Event Director | `Guided/GuidedChallenge.cs`, `Resources/Guided/Events.json`: 3 slots per season (scheduled, conditional, flexible), fallback events, mascot announces events; designers edit the JSON | Done |
| New effects | `Guided/GuidedEffects.cs`: detection range, herd cohesion, protected grass (`GuidedProtection`), effects on chosen family members | Done |
| Look | Day/night fades, readable nights, low-poly flat terrain (`Terrain/LowPolyStyle` asset), softer grass rings that follow the ground, none on water | Done |
| Bigger world | `HimalayaConfig.asset` 71 km map (2x area), navmesh rebaked; Guided starting animals follow the design doc (Miloy 20 / 2, Snowy 25 / 3) | Done |
| Stats card | `Guided/GuidedStatsCard.cs`: top right, Guided only; pill (icon, name, food / water / health) opens to bars, action and active effects; hidden while Animal Information is open; Ecosystem Overview's arrow opens / closes it | Done |
| Editable UI | Rule: **code = logic, Unity = look**. `UI/UiPrefab.cs` + `Resources/UI/*.prefab`: stats card, mission tracker + complete card, daily tracker + card, chapter card, drama banner, status pill, case toast, round tab, weather pill (`WeatherPill`), Leave box (`LeaveBox`), sound settings (`VolumeBox`), continue-story box (`ResumeBox`), Edit Terrain button + panel (`TerrainEditPanel`). Field Journal case / run rows (`JournalRow`). Ending pictures: `Resources/UI/Endings/END01-END05.png` (code-drawn placeholder only while a file is missing). Confetti / snow and Field Journal graph colours, line width, dots in `UiStyle`. Camera buttons live in both HUD scenes (Guided and Free). `UI/UiStyle.cs` (`Resources/UI/UiStyle.asset`): name tags, ring, tab / weather positions, terrain panel colours. A prefab is never restyled by code at runtime (the code look is baked in only when the prefab is generated), so Design edits stick. Menu EcoBalance > Content > Regenerate UI Prefabs makes missing ones; scripts fill words from StoryText and find parts by name. Old M2 grey animal card, code-built camera bar and Free camera buttons removed; `AnimalInfoUI` now only remembers the tapped animal | Done |
| Pregnancy + birthdays | `EcoSim/AnimalBrain.cs` (research doc, Simulation Logic > M3 Reproduction): mating makes the female pregnant; birth after ~40 days (sheep) / 23-27 days (leopard) only if she survives, 1 baby; her next cycle ~91 / 183-274 days after mating. Animal Information shows "expecting a baby in N days" and "Born on Day N". Saved by `GuidedSave`. The demo mating key still gives an instant baby | Done |
| Less clutter: weather pill | `UI/SimHud.cs` `CollapsibleWeather`: the live Everest box is a pill (prefab `Resources/UI/WeatherPill`, text from `WeatherManager.LiveText`) behind a round Weather tab; the daily mission tracker moves to sit just under it (`SimHud.PlaceUnderWeather`). The daily mission tracker also collapses to the mission name (tap for the steps, closes after 8 s, opens by itself when a step is ticked). A pregnant animal that is tapped shows a pink badge above her (`ExpectingMark`, `Resources/UI/Icons/Expecting.png`) | Done |
| Editor | `Editor/PlayFromHome.cs`: Play always starts at HomeScreen (untick EcoBalance > Start Play Mode from Home Screen to play the open scene) | Done |

## 4. Data stores

| Store | What | Where |
|---|---|---|
| ScriptableObject assets | Species, resources, relationships, system configs | `Assets/EcoBalance/ScriptableObjects/`, `Assets/EcoBalance/Data/` |
| Runtime state | Populations and resource amounts (in memory, per play session) | `EcosystemSimulator.populations`, `ResourceDefinition.currentAmount` |
| Scenes / prefabs | Level layout and agent prefabs | `Assets/Scenes/`, `Assets/EcoBalance/Prefabs/` |
| Population history | Per-day species and resource values (in memory, newest 1,000 days) | `PopulationHistoryRecorder.History` |
| Field Journal progress | Unlocked investigation case ids | Device `PlayerPrefs` (`EcoBalance.CaseJournal`) |
| Guided Ending Gallery | Endings found (bit mask) | Device `PlayerPrefs` (`EcoBalance.GuidedEndings`) |
| Guided achievements | Unlocked badges (bit mask), kept across runs | Device `PlayerPrefs` (`EcoBalance.GuidedAchievements`) |
| Guided save | One Save & Exit slot (JSON) | Device `PlayerPrefs` (`EcoBalance.GuidedSave`) |
| Exported metrics (T05) | Population per tick as CSV | `Run_<date>.csv` + `Runs_Summary.csv` (Editor: `EcoBalance3D/DataLogging/`, gitignored; device: `Application.persistentDataPath/DataLogging`) |
| Sound Settings | Music, Voice, Sound Effects, 0–1 each | Device `PlayerPrefs` (`EcoBalance.Volume.Music` / `.Voice` / `.Sounds`; old `EcoBalance.Volume` is the start value) |

There is no server or database. EcoBalance is a single offline mobile app.

## 5. External systems

| System | Used for |
|---|---|
| GitHub + GitHub Actions (GameCI Docker images) | Source control, PRs, automated tests and Android builds |
| Unity Licensing (serial activation in CI) | Activating the Unity editor on CI runners |
| Jira | Backlog, epics per feature/deliverable, individual task tracking |
| Team VM soak test | Runs the Linux headless build weekly (`tools/vm/soak.sh`); reports to Gitea packages |
| Self-hosted Gitea (team VM) | **Git LFS store** for binary assets, private, over HTTPS behind a reverse proxy. Code and branches stay on GitHub; CI pulls LFS files with a read-only token stored as a CI secret. See [infra/gitea-incident.md](infra/gitea-incident.md) |

## 6. Layers (detail)

### Simulation layer (core logic, no visuals)
- **Entity Data System:** species/resource properties are configurable ScriptableObject data, not hardcoded.
- **Relationship System:** defines what each entity eats/needs/affects, configurable per entity.
- **Individual Agent System:** per-organism needs (hunger, thirst) in `AnimalNeedsState`, driving `GoalOrientedAnimalBrain`; shown in tap-to-inspect from M2.
- **Animal AI / Behaviour System:** per-agent decisions (seek food, flee, hunt) driven by agent state.
- **Plants/Resources System:** resource consumption, depletion and regeneration over time.
- **Ecosystem Simulation Core:** a tick-based engine connecting all of the above over time.

### Data / interface layer
- **Simulation Data Tracking** *(planned)*: records population/resource history each tick and feeds the UI graphs/timeline.
- **Simulation Data Provider:** a read-only `ISimulationDataProvider` (string species/resource ids) for Displays 1–2, with a mock for UI-first work.
- **Simulation Event Provider:** an `ISimulationEventProvider` stub for the Display 3 behaviour feed.
- **Contextual Trigger System** *(planned)*: detects meaningful simulation changes and fires events for the UI.
- **Simulation Time Control:** play/pause/reset + speed x1-x8 on `SimulationClock` (F02/F06).

### Presentation layer
- **Visualisation/Feedback:** translates simulation and AI state into visible feedback (population → agents, AI state → procedural animation via `AnimalMotionBridge` → `ProcAnimator`, vegetation depletion).
- **UI** (Design-owned): inspector panel, population graphs/timeline, contextual learning prompts.
- **Selection System:** generic click/tap picking (`ObjectSelector` + `ISelectable`), published on a shared `SelectionContext` asset.
- **Selection Highlight:** `SelectionHighlighter` + `ISelectionHighlightVisual` (ground ring) driven by `SelectionHighlightConfig`.
- **Inspection Data Interface:** read-only `IInspectable` / `StatEntry` via `ISimulationQuery` and an `InspectionConfig` schema catalog.
- **Inspector Panel:** type-agnostic `InspectorPanel` + `StatRowView`, styled by `InspectionUiConfig`.
- **Overlay Positioning:** `IOverlayPositioner` (Screen Space + World Space) driven by `InspectionUiConfig.overlayMode`.
- **Island Platform:** `IslandManager` owns the active island instance (spawn at `worldAnchor`, `centerOffset` pivot fix, swap with fade + ecosystem reset). Per-island data lives on `IslandDefinition` assets; platform knobs on `IslandPlatformConfig`. Implements `IOrbitTarget` for the camera.
- **Orbit Camera:** `OrbitCameraController` + `CameraConfig` (InputActionReferences, clamps, damping); pivots via `IOrbitTarget` only. 
- **Screen flow and HUD (M2, 7 Nov):** `ScreenFlow` wires the menu buttons by name; `SimHud` drives Shu Min's HUD scene (`UI` in Free, `GuidedExploration` in Guided) by object name. Back works before Start in both modes: Free's setup screen gets a code-built Back button (`ConfigurationScreen.AddBackButton`, same art as the other screens), and Guided's intro card sits over a plain dimmer (`GuidedChallenge.IntroBlocker`) so only the card, its mascot, Settings and Back can be tapped until Start. Canvas sort orders: Edit Terrain 50, Leave box 85 (above the Guided cards at 80), Field Journal overlay 90.
- **HUD helpers:** animal pictures are loaded from `Resources/AnimalIcons` (`SimHud.AnimalIcon`) into the overview cards, the inspection portrait and the Guided intro cards; the live-weather box re-sizes to its text (`FitBehindText`); HUD text auto-shrinks but never below 22 px (tablet readability); the old season pill (`DramaDirector`) stays hidden while the HUD is loading and on menu screens.

## 7. Repository and module structure

```
Project_5_99Bugs/
├── apps/
│   └── mobile/
│       └── EcoBalance3D/                  # Unity app (assembly: Assembly-CSharp)
│           ├── Assets/
│           │   ├── Scenes/                # HomeScreen → EcosystemSelection → ModeSelection → Guided / Free (ConfigurationScreen) → HimalayaSimulation + UI (Free HUD) / GuidedExploration (Guided HUD) → EndingScreen, EndingGallery; FieldJournalScene; IslandPlatform, AnimalSelectionScene, MeetAnimalScene (old / test scenes, not built)
│           │   └── EcoBalance/
│           │       ├── Art & Design/      # UXGD art: UI sprites, icons, fonts, models (UI/Generated = panel image saved by Regenerate UI Prefabs)
│           │       ├── Audio/             # BGM + SFX
│           │       ├── Data/              # app assets: AI needs/goals/actions, islands, camera, UI config, Terrain/HimalayaTerrain.asset
│           │       ├── Materials/         # terrain, water, animal materials
│           │       ├── Prefabs/           # creatures, islands
│           │       ├── Shaders/           # custom shaders
│           │       ├── Resources/Cases/   # investigation case assets (Field Journal)
│           │       ├── Resources/UI/      # designer-editable UI prefabs + UiStyle.asset (holiday)
│           │       ├── Resources/Guided/  # Events.json (designer-editable Guided events)
│           │       ├── Resources/Motion/  # motion profiles per species (BlueSheep, SnowLeopard, Default)
│           │       ├── ScriptableObjects/ # Species (BlueSheep, SnowLeopard), Resources (Grass, Water)
│           │       ├── Scripts/
│           │       │   ├── Audio/             # AudioManager
│           │       │   ├── Behaviourtreecore/ # behaviour tree + action executors (Wander, Seek, Flee, Hunt)
│           │       │   ├── Camera/            # orbit camera
│           │       │   ├── Clock/             # game clock, day / night lighting (DayNightLighting)
│           │       │   ├── Creatures/         # CreatureSpawner
│           │       │   ├── EcoSim/            # SimulationClock, speed controller, AnimalBrain, AnimalPerception, DangerMemory, SeasonWeather, AnimalMotionBridge
│           │       │   ├── Guided/            # GuidedChallenge (events, Update loop, endings), GuidedChapters, GuidedSave, GuidedEffects (buffs / debuffs), GuidedFire, GuidedPlant, GuidedMissions (event library), GuidedDailyMissions + GuidedAchievements, GuidedEndings + EndingCelebration, GuidedScreens (Shu Min's ending + gallery scenes), Family/
│           │       │   ├── Terrain/           # Himalaya world: terrain, river + glacier streams, meadows, TerrainEditTool (dev), LowPolyStyle + LowPolyLook (flat colours)
│           │       │   ├── DevTools/          # SimDebugOverlay + SpatialGridView (Editor/dev builds), HeadlessSoakRunner (-soakDays)
│           │       │   ├── Editor/            # BuildScript, EcoBalanceCIBuild, AnimalCreator window, UiPrefabMaker (Regenerate UI Prefabs), PlayFromHome
│           │       │   ├── Inspection/        # IInspectable, inspector data
│           │       │   ├── IslandPlatform/    # IslandManager, island swap
│           │       │   ├── ResourcePatches/   # ResourcePatch, ResourcePatchSpawner (was Scripts/Resources: a folder named Resources is special in Unity)
│           │       │   ├── Selection/         # tap-to-select
│           │       │   ├── SimulationData/    # ISimulationDataProvider (UI read interface)
│           │       │   └── UI/                # ScreenFlow (menu flow), SimHud (HUD), Configuration, Tooltip, ActionMenu, PopulationCounter, ResourceLevels, EventFeed, InspectorPanel
│           │       └── Tests/             # app EditMode tests
│           ├── Packages/manifest.json     # loads com.99bugs.ecosim and com.99bugs.procanim from packages/
│           └── ProjectSettings/
├── packages/
│   ├── ecosim/                            # Unity package com.99bugs.ecosim
│       ├── package.json
│       ├── Runtime/                       # assembly: EcoSim (no app dependency)
│       │   ├── EcosystemSimulator.cs      # tick: regrow, graze, predation, growth
│       │   ├── SpeciesDefinition.cs  Relationship.cs
│       │   ├── EcoRegistry.cs  EcoEntity.cs   # nearest food / prey / predator
│       │   ├── IEcosystemReset.cs         # implemented by the app (island swap)
│       │   ├── Definitions/               # Resource, Need, Goal, Action definitions
│       │   ├── History/                   # PopulationHistory + recorder (per-day values)
│       │   ├── Cases/                     # investigation cases, evaluator, journal, detector
│       │   └── Balance/                   # headless balance model + parameters
│       └── Tests/Editor/                  # assembly: EcoSim.Tests.Editor (simulator, relationships, registry, history, cases, balance, performance)
│   └── procanim/                          # Unity package com.99bugs.procanim (our procedural animation)
│       ├── Runtime/                       # assembly: EcoProcAnim (no app or EcoSim dependency)
│       │   ├── ProcAnimator.cs            # component: pose from speed/turning + state
│       │   ├── MotionStateMachine.cs  MotionProfile.cs  MotionPose.cs  SpringFloat.cs
│       │   └── LegLayout.cs  Appendage.cs  BodyDeformer.cs   # legs/head/tail found in static meshes
│       └── Tests/Editor/                  # assembly: EcoProcAnim.Tests.Editor
├── docs/                                  # proposal, design, architecture, deliverables
├── tests/                                 # test plans, manual checklists
├── tools/                                 # unity.sh / unity.bat; ci/repo-checks.py; vm/soak.sh (VM soak test)
└── .github/workflows/unity-ci.yml         # CI: repo checks, tests, Android build (docs/infra/ci.md)
```

| Module | Assembly | May depend on | Must not depend on |
|---|---|---|---|
| `packages/ecosim/Runtime` | `EcoSim` | UnityEngine only | Any app code |
| `packages/ecosim/Tests/Editor` | `EcoSim.Tests.Editor` | `EcoSim`, NUnit | App code |
| `packages/procanim/Runtime` | `EcoProcAnim` | UnityEngine only | App code, `EcoSim` |
| `packages/procanim/Tests/Editor` | `EcoProcAnim.Tests.Editor` | `EcoProcAnim`, NUnit | App code |
| `apps/mobile/EcoBalance3D/Assets` | `Assembly-CSharp` (+ `-Editor`) | `EcoSim`, `EcoProcAnim` (auto-referenced) | — |

**Why this split:** the simulation core (species/resource data, relationships, `EcosystemSimulator`,
`EcoRegistry`, AI data types) is the part we most want to keep correct and reusable, so it is a separate
Unity package with its own assembly and tests. The compiler now enforces the one-way dependency
(the core cannot see UI or scene code). When the core needs something from the app it defines an
interface that the app implements (`IEcosystemReset`, used by the island swap). App-specific behaviour
stays in the app because it depends on scenes, TextMeshPro, NavMesh and teammates' systems.

## 8. Design principles

- **Data-driven:** new organisms, resources or relationships are added as data assets, without new simulation code. This has been validated conceptually on two domains (Himalayan blue sheep/snow leopard, and a tree/paper resource cycle).
- **Layered, one-way dependencies:** the simulation never references UI; this is enforced by the `EcoSim` package assembly (section 7). The UI reads simulation state (through interfaces from M2).
- **Testable core:** the simulation logic runs in EditMode tests without a scene, and CI runs those tests on every PR.
- **Engine vs content vs UI (M2):** investigation cases are data assets written by design; the engine (`CaseDetector`) evaluates them against `PopulationHistory`; the UI only listens to `CaseUnlocked`. Each side changes without touching the others.

---
*Diagram and component/owner tables drafted with AI assistance: Claude Code (Claude Opus 5.5, claude-opus-5-5). Reviewed by Tan Wei Leong. Section 6 (Layers) written by the team.*
