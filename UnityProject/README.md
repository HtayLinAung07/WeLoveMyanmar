# Eldoria: Bagan

A small, single-player 3D RPG prototype built with Unity 6 and C#. Its procedural environment is now a Bagan-inspired sunset plain in Myanmar: a winding laterite village road, open walk-in brick pagoda, distant temple skyline and layered mountain ridge, a dozen drifting festival balloons, raised teak stilt house, market stalls, rice plots, tamarind shade, sugar palms, and the Ayeyarwady river. These are low-poly interpretations created in code rather than scans of specific monuments.

## Run it

- Open this folder in Unity **6000.6.8f1**.
- Open `Assets/Scenes/Willowmere.unity` and press Play, or run `Builds/Windows/Eldoria_Bagan.exe` after a Windows build. The scene asset keeps its original filename for compatibility; the generated world is Bagan.
- The title screen lets you enter immediately as a guest, or optionally create a local account or sign in.

## Controls

| Input | Action |
| --- | --- |
| W / A / S / D | Move |
| Mouse | Orbit the third-person camera |
| Mouse wheel | Zoom the camera |
| Left Shift | Run (uses stamina) |
| Space | Jump |
| C | Sit at a nearby available seat, or sit on the ground if none is nearby |
| V | Stand up and leave the seat |
| B | Play the stair-climb animation |
| E | Greet a nearby person, talk, or collect an item |
| R | Ride Route A at a bus shelter or open bus (costs 5 coins) |
| Left mouse button | Melee strike |
| I | Inventory |
| M | World map |
| J | Quest journal |
| Escape | Pause menu |

### Route A shuttle

- Visit any of the three shelters (Nyaung U, Old Bagan, or New Bagan) and press **R** to read the live timetable; the world keeps running while you wait.
- Press **C** by a shelter bench to sit there. Press **C** away from seats to sit on the ground. **V** stands up; boarding the shuttle seats the traveler inside automatically.
- When the bus opens its doors, press **R** to pay the **5 coin** fare and board. You can also use E to open the ticket screen and confirm there.
- Choose either reachable stop with the mouse or up/down arrows, then press **Enter** or **Confirm ride to ...**. The onboard panel and world map show your destination, distance, and estimated arrival.
- Use **Change Destination** or **Cancel Destination** while travelling; neither action charges another fare. The bus only lets you exit while stopped with its doors open.
- The ticket and active route are saved together. Returning to the title or restarting during a trip resumes the paid ride without charging again.

## Prototype features

- Local registration and login with username/email validation and salted PBKDF2-HMAC-SHA256 password hashes. Passwords are not saved in plaintext. When `Assets/Resources/FirebaseAuthConfig.json` is configured, Firebase handles email/password sign-in, email verification, and password reset.
- Per-profile character and progress saves, including a persistent guest profile stored on the current device, inventory, level/XP, health, stamina, cash and coin balances, transaction history, completed missions, owned/rented vehicle records, world position, and day/night time.
- A 680 m procedural Bagan plain beside a broad river, with golden-hour sunset lighting, a winding laterite village lane, a pagoda visible from the starting area, a raised timber stilt house, market stalls, rice plots, roadside fencing, layered mountains, distant temple silhouettes, and a larger drifting hot-air balloon group.
- A walk-in Bagan Buddha sanctuary with an open brick arch, warm-lit interior, vaulted details, golden seated Buddha, prayer mat, and a short bowing prayer interaction. Settings offer Day, Night, Cycle, and Sunset.
- Third-person movement, running, jumping, mouse camera, the imported Mixamo Ch31 human character, a Humanoid Avatar and Animator Controller, selectable skin/clothing tints, greeting and melee gestures, basic combat, NPC quest dialogue, item collection, shops, parcel delivery, doors and furnished interiors, minimap, clickable waypoint map, GPS route guidance, pause/settings screens, day/night lighting, and procedural wind ambience.
- A detailed shuttle that follows the Bagan laterite main road between its three Route A stops, with arrival estimates, automatic doors, driver and passengers, procedural engine/brake/door sounds, one-time 5 coin tickets, destination selection and free changes, onboard HUD/map routing, safe-stop exits, and resumable paid journeys. The vehicle garage with bicycle/motorcycle/car purchase and rental remains available.
- Automatic saves every 15 seconds and on focus loss, pause, application exit, and logout. Save writes use a temporary file and a recoverable backup.
- The current Windows standalone build is written to `Builds/Windows/Eldoria_Bagan.exe`.

## Project layout

- `Assets/Scripts/Core` — account records, local authentication, save files, and game bootstrap.
- `Assets/Scripts/Player` — Mixamo character setup, movement, animation, and camera controller (with a procedural fallback).
- `Assets/Art/Mixamo` — Mixamo source FBXs and generated Humanoid Animator Controller.
- `Assets/Scripts/World` — procedural world, pickups, enemies, materials, and day/night lighting.
- `Assets/Scripts/UI` — title, account, character setup, HUD, map, journal, inventory, and settings screens.
- `Assets/Scripts/World/WorldTransport.cs` — doors, bus routes, ambient pedestrians, vehicles, and procedural ambience.
- `Assets/Editor/ProjectSetup.cs` — scene, prefab/material generation, and Windows build commands.
- `.vscode` and `Scripts` — VS Code workspace settings, Unity attach configuration, tasks, and launch helpers.
- `Assets/Scenes/Willowmere.unity` — the playable entry scene.
- `Assets/Resources/Prefabs` and `Assets/Materials` — reusable procedural prefabs and materials.

## Local data and scope

In the Unity Editor, account records and saves are kept under this project’s `UserData/Eldoria` folder. In a Windows build, they are kept under `Application.persistentDataPath/Eldoria`. Firebase Auth requires a project Web API key and project ID in the local config file described in [RUN_GAME.md](RUN_GAME.md); without that file the game remains in local-only mode. Game progress is stored per account on this computer, not in Firebase, so it is not synchronized across devices. The player and NPCs use the supplied Mixamo Ch31 humanoid. The Animator Controller uses `Walking` for ordinary movement, start/stop clips for transitions, `Fast Run` for sprinting, and the supplied jumping and sitting clips for their matching actions. Press B to play the stair-climb animation. The player source applies brighter, distinct skin, clothing, hair, trouser, and shoe colors and adds a subtle breathing and weight-shift idle. The shuttle now follows the main-road centerline, and its road collider keeps walking characters on the visible road surface. The Bagan world art, straight-line GPS guidance, simple vehicle physics, small town footprint, and fast passenger bus trip remain prototype-scale systems.

See [RUN_GAME.md](RUN_GAME.md) for play, Unity, VS Code, and Firebase setup instructions.
