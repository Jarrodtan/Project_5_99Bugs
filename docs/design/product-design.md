# EcoBalance: Product Design Document

> Covers: team and roles · title · problem · target users · core user journey · MVP · product features · technical approach · high-level architecture.
> **Content owners:** Teo Shu Min (PM), Nomitha (Design Lead). Sections marked *TODO* need the design team's input.

## 1. Team and roles

| Member | Degree | Role / champion |
|---|---|---|
| Teo Shu Min | UXGD | Project Manager |
| Nomitha D/O Velmurugan | UXGD | Design Lead |
| Tan Wei Leong | RTIS | Tech Lead, Graphics/Rendering Champion |
| Sng Swe Yong Dillon | IMGD | UI Champion, Programmer |
| Reginald Lew Yee Ren | IMGD | Physics/Math Champion, Programmer |
| Chia Li Juan | IMGD | AI Champion, Programmer |
| Lim Zhi Jie | IMGD | Programmer |
| Lim Yan De | IMGD | Programmer |
| Yusuf Bin Abdul Rahman Bahajjaj | IMGD | Programmer |

### Who owns what (rule: code = logic, Unity = look)

| Tech (RTIS / IMGD) works in C# | Design (UXGD) works in Unity and data files, no code |
|---|---|
| Simulation rules: animal AI, needs, hunting, pregnancy, grass, weather effects | Scenes: menus, HUD layout, cards, camera buttons, mascot placement |
| Story engine: event director, missions, endings rules, save / load | UI prefabs in `Resources/UI/`: look, size, position, colours, fonts, sprites (keep object names) |
| Hooking buttons, filling text and numbers into the UI by object name | `UiStyle` (tab positions, name tags, terrain panel colours), `LowPolyStyle` (world colours) |
| Tools: Regenerate UI Prefabs, NavMesh pre-bake, CI builds, tests, performance | Wording: `Resources/Guided/StoryText.json`; events and choices: `Events.json` |
| Data-made visuals: graphs, list rows, confetti, river mesh, terrain brush | Balance numbers: `Resources/Config/GameTuning`, animal prefab stats (with Tech) |
| Reviewing that new UI is a prefab or scene object, not built in code | Art: icons, illustrations, low-poly models, audio clips (drop-in replacements, same names) |

Hand-off: Design changes a prefab / scene / JSON and tests in Play; Tech is only needed when something new must *happen* (new button action, new rule, new kind of data). See "What Design can change without code" in section 12.

## 2. Title

**EcoBalance** (working title during concept: *EcoLab 3D*)

## 3. Problem

Food chains and population balance are usually taught as static diagrams. Learners rarely get to change an ecosystem and watch the consequences play out over time, so the cause-and-effect links (predator ↔ prey ↔ resources) stay abstract.

## 4. Target users

**Children aged 7–9** (changed from 6–9 for M3, 17 Nov 2026) being introduced to ecosystems and food chains, who take the role of a **young ecosystem researcher** on an **Android tablet**.

- **Intended experience:** curiosity → experimentation → discovery → understanding.
- **Design priorities:** simple touch interactions, visible cause-and-effect, and safe experimentation with easy retry.

User research was focused on understanding how children aged 7–9 engage with ecosystem simulations and interactive learning experiences. Research included reviewing comparable ecosystem simulation products and exploring how they communicate cause-and-effect, ecosystem relationships, and visual feedback. These findings informed the simulation’s interaction design, contextual questions, and learning experience.

## 5. Core user journey

```
Launch → Ecosystem introduction → Configure starting ecosystem → Predict → Run simulation
       → Observe animals, resources and numbers → Pause / speed up / reset → Compare with prediction → Adjust and run again
```

1. **Configure** the starting amounts of vegetation, herbivores and carnivores (F01).
2. **Run and control** the simulation: start, pause, reset (F02), and speed up (F06).
3. **Observe** herbivores eating vegetation and predators eating herbivores (F03).
4. **Observe resources** being depleted by grazing and slowly regrowing (F04).
5. **Review** population and resource changes over time (F05), then adjust and repeat.

## 6. MVP for Milestone 1

The smallest useful experience the team promises to demonstrate: **a user configures a small grass → blue sheep → snow leopard ecosystem, runs it, controls it, and sees populations and grass change in response to each other.**

## 7. Product features (M1 Feature Plan)

| ID | Feature | What the user can do | Priority | Owner |
|---|---|---|---|---|
| F01 | Configure Starting Ecosystem | Choose starting amounts of vegetation, herbivores and carnivores | MUST | Shu Min |
| F02 | Run and Control Simulation | Start, pause and reset the simulation | MUST | Wei Leong |
| F03 | Observe Basic Ecosystem Behaviour | Watch herbivores eat vegetation and predators eat herbivores | MUST | Li Juan |
| F04 | Observe Resource Changes | Watch vegetation decrease when eaten and recover over time | MUST | Yan De |
| F05 | View Ecosystem Changes Over Time | See current herbivore, carnivore and vegetation levels as they change | SHOULD | Nomitha |
| F06 | Adjust Simulation Speed | Speed up the simulation to see long-term change | SHOULD | Reginald |
| F07 | Interact with Representative Animals | Learn about animals' needs through contextual dialogue | SHOULD | Nomitha |
| F08 | Discover Organism Information | Read "Did You Know?" facts about organisms | COULD | Shu Min |
| F09 | Inspect Individual Organisms | Select an animal to see hunger, thirst, health and behaviour | COULD | Nomitha |
| F10 | Ecosystem Introduction | Follow a short narrative introduction before experimenting | COULD | Shu Min |

Each MUST feature has a Jira epic/story. See [deliverables.md](../deliverables.md) for the technical deliverables (T01–T07) that support them.

## 8. Technical approach

- **Engine:** Unity 6 + URP. **Language:** C#. **Target:** Android tablet ([toolchain.md](../toolchain.md)).
- **Data-driven EcoSim:** species, resources and relationships are ScriptableObject assets, so new species need no new code.
- **Population simulation** is separate from the visual agents. The numbers drive the populations, and 3D agents represent them.
- **Animal AI:** goal/utility-based decisions (needs → goals → actions) executed by agents on the NavMesh.
- **Quality:** unit tests (Unity Test Framework) and CI on every PR, with an Android build per merge.

## 9. High-level architecture

Data assets → **Simulation layer** (SimulationClock, EcosystemSimulator, AnimalBrain) → **Interface layer** (data/query providers) → **Presentation layer** (population display, spawner, selection, inspector).
Full diagram and component owners: [architecture.md](../architecture.md).

## 10. UI/UX

Wireframes, user flows and mockups: [ui-ux/](ui-ux/). The 16 M2 wireframes (menus, simulation HUD, prediction loop, Field Journal) are in [ui-ux/wireframes/](ui-ux/wireframes/). *TODO (Design): add the M1 mockup.*

## 11. Milestone 2 (status 7 Nov)

*Added by Tech for review by Design (Shu Min). Source: the M2 research document "EcoBalance — Ecosystem Research & Simulation Reference" and the wireframes.*

M2 turns the M1 sandbox into two modes, chosen after Home → Choose an ecosystem → Guided or free:

- **Free Exploration:** set the starting Blue Sheep and Snow Leopards (default 10 / 2, max 50 each), run, observe, and discover investigations in the Field Journal.
- **Guided Exploration:** follow Miloy (Blue Sheep, 20 sheep / 2 leopards) or Snowy (Snow Leopard, 25 / 3) through 4 seasonal chapters of 24 days (Summer → Autumn → Winter → Spring, 96 days). Events pause the game and offer three choices (help one side, the other, or let nature take its course) that add short buffs or debuffs. The story ends on Day 96, or early if the focal animal dies, with one of 5 endings (Thriving Highlands, Fragile Balance, Predator-Free Highlands, Disappearing Herd, Ecosystem Collapse), kept in an Ending Gallery.

| ID | Feature | M2 status |
|---|---|---|
| F01 | Configure starting ecosystem | Done (Free mode, research limits) |
| F02 / F06 | Run, control, speed | Done (Shu Min's HUD) |
| F03 / F04 | Observe behaviour and resources | Done: realistic Khumbu world, grazing, drinking, hunting (stalk and sprint), herd alarm, breeding, research numbers with health |
| F05 | Changes over time | Done: overview with trends + live population graph in the Field Journal |
| F07 | Contextual questions | Done (Free): an opening prediction (CQ00) half a day into every run, then CQ01–05 when their situation happens (once each, one at a time) |
| F08 | Did You Know | Facts on the inspection panel; full DY01–DY10 set: to do |
| F09 | Inspect individual organisms | Done (inspection panel: Fullness, Hydration, Health, action) |
| Guided | Events and endings | Done (GE01–GE08, 5 endings, gallery) |
| Field Journal | Investigations OG01–03, PP01–03 | Done (Dillon): investigations, observations graph, discovery popup; research wording for OG/PP still to match |

**Navigation and readability (7 Nov):** Back works before Start in both modes (Free setup screen, Guided intro card) and asks before leaving a running game; the Guided intro pauses and dims the run until Start. All text is at least 22 px on the 1920×1200 tablet.

Simulation rules follow the research document (Simulation Logic tab); see [architecture.md](../architecture.md) section 2.2 for the values used.

## 12. Holiday update (Dec 2026)

*Added by Tech for review by Design (Shu Min). Full component list: [architecture.md](../architecture.md) section 3c.*

- **Guided story:** 96 days, one chapter per season (24 days each). Events come from Shu Min's event library through 3 slots per season; the mascot announces each one.
- **World:** twice the map area; starting animals as in the design doc (Miloy 20 sheep / 2 leopards, Snowy 25 / 3); low-poly flat colours; grass rings only where animals can eat.
- **Miloy / Snowy stats card (Guided):** top right. Closed: animal, name, food, water, health. Tap to open: bars, what the animal is doing, active effects ("Gets thirsty faster: 3 days left"). Hidden while a card or Animal Information is open.

### What Design can change without code

| What | Where (Unity) | Notes |
|---|---|---|
| Game tuning: event pacing, banners, mission tap size / skip time, planting (helps per chapter, amount), fire (day, spread, sprays), decision effect sizes (25% slower etc.), family age scale, HUD warning levels, journal limits, thought bubbles | `Resources/Config/GameTuning` (select it, edit in the Inspector; works during Play) | Animal stats stay on the animal prefabs (AnimalBrain). |
| Text with live numbers ("Day {0}", "{0} is eating grass") | `Resources/Guided/StoryText.json` | Keep the `{0}`, `{1}` markers: the game puts the numbers / names there. |
| Left round tabs (weather, mission): button look, picture, position, size, seconds open | `Resources/UI/HudIconTab` prefab, `Resources/UI/Icons/Weather.png` / `Mission.png`, `Resources/UI/UiStyle` (Left round tabs) | Same round button as the camera buttons; the panel opens to its right. |
| All player-facing text: mascot lines (FE-M / GE-M ids), chapters, missions and badges, decision cards and choices, contextual questions, Field Journal (facts, labels, notes), endings and gallery, wildlife checklist, planting, fire, family picker | `Resources/Guided/StoryText.json` (key / text) | Missing key or bad JSON falls back to the doc text. A changed line plays without its recorded voice clip. |
| Stats card, mission tracker, mission complete, daily tracker + card, chapter card, Watch banner, status pill, case toast, weather pill, Leave box, sound settings, continue-story box, Edit Terrain button + panel | `Assets/EcoBalance/Resources/UI/*.prefab` | Move, resize, recolour, swap sprites and fonts. **Keep object names** (e.g. `Name`, `FullnessFill`): the game finds parts by name |
| Name tags, ground ring, weather tab position, Edit Terrain panel colours and scale | `Resources/UI/UiStyle.asset` | Colours, sizes, positions in the Inspector |
| Ending pictures | `Resources/UI/Endings/END01.png` ... `END05.png` (END01 Thriving, END02 Fragile, END03 Predator-Free, END04 Disappearing Herd, END05 Collapse) | Missing file = the code-drawn placeholder. Locked endings show the picture darkened with "?" |
| Confetti and snow (amount, colours, size, speed, seconds); Field Journal graph (line colours, thickness, dots, grid, label size) | `Resources/UI/UiStyle.asset` (Confetti, Field Journal graph) | The shapes come from the game's numbers; the look is here |
| Field Journal list rows (Investigations, My Runs) | `Resources/UI/JournalRow.prefab` | Keep names `Title`, `Sub`, `Pill`, `PillText`. Row / pill state colours: the FieldJournalScreen object's Inspector |
| Terrain and water colours | `Resources/LowPolyStyle.asset` (if missing: right-click > Create > LowPolyStyle in Resources) | Flat colour per layer, snow in Winter |
| Stats card icons (heart = Health, meat = Snowy's food) | `Resources/UI/Icons/Heart.png`, `Meat.png` | Placeholders drawn by Tech: replace the PNGs, same names. Leaf and drop are Shu Min's (Icons Assets) |
| Guided events | `Resources/Guided/Events.json` | Text, choices, effects, days |
| Scene UI (event cards, mascot, endings, gallery, menus, camera buttons in both HUD scenes) | The scenes themselves | Already Shu Min's UI |

To reset a prefab to the default look, delete it and run EcoBalance > Content > Regenerate UI Prefabs.

### EcoBalance menu (Unity top bar)

| Menu | What it does | Who |
|---|---|---|
| Start Play Mode from Home Screen | Play always starts at HomeScreen; untick to play the open scene | All |
| Content > Species Creator... | Window to set up a new animal species | Tech / Design |
| Content > Regenerate UI Prefabs | Makes any missing UI prefab in `Resources/UI` (never overwrites an edited one). Open GuidedExplorationHUD first for Shu Min's look | Tech |
| Data > Player Text (StoryText.json) | All on-screen wording | Design |
| Data > Story Events (Events.json) | Guided events, choices, effects, days | Design |
| Data > Game Balance (GameTuning) | Balance numbers, edit in the Inspector | Design / Tech |
| Data > UI Layout and Colours (UiStyle) | Tab positions, name tags, confetti, journal graph, terrain panel colours | Design |
| Data > Validate Story Data | Checks the JSON files for mistakes before Play | Design |
| Build > Android APK (Release) | Submission build | Tech |
| Build > Android APK (Development, test keys on) | Tablet test build: test keys N / M / 5, profiler | Tech |

---
*Compiled from the team's concept draft, M1 Feature Plan and milestone workbook. Formatted with AI assistance (Claude Code, Claude Opus 5.5) by Tan Wei Leong.*
