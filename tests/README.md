# tests/

Unity only compiles test code inside the project, so the automated tests live in:

- **Simulation core (package):** `packages/ecosim/Tests/Editor/` (simulator, relationships, registry and spatial grid, population history, investigation cases, balance model, performance)
- **Procedural animation (package):** `packages/procanim/Tests/Editor/`
- **App:** `apps/mobile/EcoBalance3D/Assets/EcoBalance/Tests/Editor/` (species assets, goal-oriented AI, population counter, resource levels, event feed, inspector tabs, stat list, scene smoke tests, tooltip placement, Field Journal, the six doc discoveries OG01–OG03 / PP01–PP03, Guided endings, and play-through tests that tap through the real screens: Guided story for Miloy and Snowy, the Observations graphs, and the journal during a live run. Shared taps for those are in `PlayTestSteps.cs`, e.g. tapping **Look** when the mascot announces an event)

How to run them:
- **Editor:** open **Window → General → Test Runner → EditMode → Run All**.
- **CI:** they run on every pull request into `main` and every `v*` tag (`.github/workflows/unity-ci.yml`, see `docs/infra/ci.md`).

This folder holds test plans, testbed measurement definitions and manual test checklists.

---
*Drafted with AI assistance: Claude Code (Claude Opus 5.5, claude-opus-5-5). Reviewed and edited by Tan Wei Leong.*
