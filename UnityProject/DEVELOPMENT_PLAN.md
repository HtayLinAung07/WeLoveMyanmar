# Eldoria Development Plan

## Environment

- Unity Editor: 6000.6.8f1
- Project language: C#
- Target build: Windows standalone
- Art direction: procedural low-poly assets, with no external asset dependency

## Phase 1 — Playable prototype (complete)

- Generate the Unity project, stable entry scene, procedural materials, and reusable prefabs.
- Build a compact explorable Bagan-inspired plain with Myanmar timber houses, the Ayeyarwady, a winding laterite village lane, sparse dry-zone trees, brick pagodas and stupas, collectibles, a guide, and hostile plain raiders.
- Implement third-person movement, camera controls, jump/run stamina, basic combat, health, experience, inventory, quests, NPC interaction, and a day/night cycle.
- Add local registration/login, character customization, per-account progress saves, HUD, minimap, world map, journal, inventory, pause, and settings screens.
- Produce the Windows build at `Builds/Windows/Eldoria_Bagan.exe`.
- Verify local account registration/sign-in, character spawn, third-person movement, NPC dialogue and quest acceptance, map waypoint guidance, inventory, and save/return/reload in Unity Play Mode.
- Launch the standalone Windows player and verify its title screen renders. Full standalone gameplay was not separately replay-tested.
- Firebase email verification and password reset are implemented but remain unconfigured until a Firebase project Web API key and project ID are supplied in the ignored local config file.

## Phase 2 — Stabilize and polish

- Play-test a full quest loop from accepting a request through collecting items and returning to the guide.
- Tune movement, camera sensitivity, combat feedback, lighting, and UI sizing across common display resolutions.
- Add clearer interaction prompts, audio feedback, and accessibility options.
- Keep saves versioned and provide a safe migration path when the save schema changes.

## Phase 3 — Expand the world

- Add additional settlements, landmarks, quest chains, enemy types, equipment, and environmental variation.
- Profile terrain and vegetation generation; add quality settings and save/load performance checks.
- Replace selected procedural placeholder art with original or properly licensed assets where useful.

## Phase 4 — Release preparation

- Add automated build checks and a clean player-data onboarding flow.
- Review authentication and save security for the intended distribution model. The current account system is local and offline; an online release would need a trusted backend.
- Test packaged builds on clean Windows installations and document supported hardware and known limitations.

## Current milestone

Phase 1 is implemented, with the procedural environment refreshed to a Bagan sunset scene in Myanmar: winding village road, open foreground pagoda, stilted teak home, stalls, fields, mountains, temple skyline, drifting balloons, and selectable Day/Night/Cycle/Sunset lighting. The Unity entry scene keeps its existing asset path so current project setup and saved player data continue to work. Firebase's cloud authentication branch is awaiting project configuration; local authentication and local save/load work. Phases 2–4 are planned work; this prototype is a single-player offline game, not a live-service or multiplayer product.
