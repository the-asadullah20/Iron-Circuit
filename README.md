# Iron Circuit — Handover README

2D side-view fighting game in Unity. Project made with Unity **6000.6.3f1**; it also opens in **6000.6.12f1** (minor update).
The full design brief is in the "Master Production Prompt" (story, 4 bosses, combat, AI, menus, save/load, builds).

## How to open
1. Install Unity 6000.6.x with the **Windows Build Support** and **WebGL Build Support** modules.
2. **Sign in to Unity Hub and activate a license** (the free Personal license is fine). Without one, Unity won't open or build.
3. In Unity Hub, choose Add, then "project from disk", and pick this folder. The first import rebuilds `Library/` and takes a few minutes.

## Project layout
- `Assets/Scripts/`: AI, Combat, Animation, Audio, Dialogue, Effects, Managers, Save, UI
- `Assets/Resources/` and `Assets/StreamingAssets/`: runtime sprites and VFX (code loads from Resources first, then StreamingAssets, then a procedural fallback)
- `Assets/Scenes/`: `MainMenu`, `Dialogue`, `Arena_ScrapRing`, `Arena_Catwalks`, `Arena_FurnaceDeck`, `Arena_OverseersRing`
  (`Arena_OldWorkshop`, `Arena_BroadcastPit` and `SampleScene` are leftovers. They are disabled in Build Settings and not used in Story Mode.)
- `Assets/Editor/BuildGame.cs`: build menu and build automation

## What's done
- 4-boss story campaign: Rourke (Scrap Ring), Calder (Catwalks), Otto Brandt (Furnace Deck), Warden Sable (Overseer's Ring)
- `StageCount = 4` (`CampaignSave`), and Build Settings contain only the 6 scenes in use
- Existing systems: player and P2 controllers, enemy AI with tells, combo/overclock meter, hit-stop, screen shake, VFX, parallax arenas, dialogue, main menu, pause menu, JSON save to disk with a backup copy (`CampaignSave`), procedural audio
- `BuildGame.cs` updated:
  - Menu **Iron Circuit > Build Standalone Windows Game** writes `Build/IronCircuit.exe`
  - Menu **Iron Circuit > Build WebGL Game** writes `Build/WebGL/` (uncompressed so it works on itch.io)
  - Each build writes its result to `Build/build_status_<Target>.txt`
- `build_and_zip.ps1`: one command that builds both targets and creates the two zips (see below)

## What's pending
1. **Builds not produced yet.** On the original PC, Unity had no active license, so neither the Windows nor the WebGL build was made.
   - After you sign in to Unity Hub, run in PowerShell from this folder:
     `powershell -ExecutionPolicy Bypass -File build_and_zip.ps1`
   - It produces `IronCircuit_Windows.zip` (exe, `UnityPlayer.dll`, `_Data`) and `IronCircuit_WebGL_itch.zip` (`index.html` at the top level).
   - If the Unity path differs, edit `$unity` at the top of the script. You can also use the Iron Circuit menu inside the Editor.
2. **itch.io upload:** set the project type to HTML, upload `IronCircuit_WebGL_itch.zip`, and tick "This file will be played in the browser".
3. **Playtest everything** in the Editor and in the builds: MainMenu, Dialogue, all 4 arenas, Story Mode progression, Versus mode, save/load and Continue, settings sliders, pause menu. Check the Console for errors and missing sprites.
4. **Master-prompt items not yet reviewed or polished in this session:**
   - Arena background upgrade (multi-layer parallax, fog, rim lighting), especially a grander final arena
   - Contact shadows under fighters, stage-matched character lighting, ambient effects (embers, rain mist, dust)
   - Animation feel: punch/kick/sword wind-up, impact and recovery; blade trails matching swings; no foot sliding
   - Super moves for Kade and each of the 4 bosses, and confirming the AI actually uses them
   - AI fairness and Easy/Normal/Hard scaling
   - Voice callouts, stage BGM, SFX timed to hit frames
   - Local 2-player on two USB keyboards or gamepads (Input System device pairing per player)
   - Settings: music/SFX/shake sliders, graphics quality, fullscreen, controls page
5. **WebGL notes:** saves go to browser storage (IndexedDB). StreamingAssets file reads don't work in WebGL, so sprites come from Resources or the procedural fallback. Make sure every needed sprite is under `Assets/Resources/`.

## Controls (default)
- P1: WASD to move, J/K/L to attack
- P2: arrow keys to move, numpad to attack
