# Colorfall — project conventions

Unity **6000.3.29f1** (Unity 6.3 LTS) · URP · C# · Android. Editor: `D:\Unity\6000.3.29f1\Editor\Unity.exe`.
The plan to follow is `Docs/WORKFLOW.md`; progress is logged in `Docs/PROGRESS.md`. Game rules: `Docs/SIMULATION_RULES.md`.

## Layout
- `Assets/_Colorfall/Scripts/Core` — pure C# puzzle logic (asmdef `Colorfall.Core`, **no UnityEngine**). Grid, pieces,
  flow solver, timeline, hints, level parser/validator.
- `Assets/_Colorfall/Scripts/Game` — runtime (asmdef `Colorfall.Game`): `App/` bootstrap + tween engine, `Services/`
  (save, economy, audio, ads, store, analytics), `Visual/` (procedural meshes, materials, dioramas), `Gameplay/`
  (board, input, liquid animation, game controller, tutorial), `UI/` (code-built uGUI).
- `Assets/_Colorfall/Scripts/Editor` — project setup, `.cflevel` importer, build commands, import rules.
- `Assets/_Colorfall/Tests/EditMode` — NUnit tests; they also run outside Unity through `Tools/CoreHarness`.
- `Assets/_Colorfall/Resources/Levels/W1..W4/*.cflevel` — 500 levels, 125 per world (split from `Tools/levels/levels_w*.txt` by `split.py`).
  Levels 1–20 of Worlds 1–3 are handcrafted (`levels_w1..3.txt`); the rest are generated (`levels_w*_gen.txt`) by
  `Tools/CoreHarness/LevelGen.cs` and only kept when the solver/validator accept them.
- `Assets/GooglePlayGames` — official Play Games plugin (v2.3.0, vendor code, don't edit). Setup steps: `Docs/store-listing/play-games.md`.
- All art and audio is generated: `Tools/art/make_ui.py`, `Tools/art/make_icon.py`, `Tools/audio/make_audio.py`;
  3D meshes are built at runtime in `Visual/MeshKit.cs`, `PieceBuilder.cs`, `EnvironmentBuilder.cs`.

## Rules
- Core never references UnityEngine. Visuals never decide outcomes; they only play a `SimResult`/`FlowTimeline`.
- Gameplay code talks to `IAdService` / `IStoreService` / `IAnalyticsService` / `GamesHub` (Play Games), never to an SDK directly.
- Rewards from videos are granted only in the earned-reward callback. No ad ever shows during a simulation.
- Changing a flow rule: update `Docs/SIMULATION_RULES.md` and `FlowRulesTests.cs` first.
- New/changed levels: edit `Tools/levels/levels_w*.txt` (handcrafted) or regenerate a `_gen` bundle, run `python Tools/levels/split.py`, then validate.
  Never hand-edit `levels_w*_gen.txt`; change the generator spec and regenerate.
- One visual language ("Luminous Ceramic"): colours only from `Visual/Palette.cs`, UI only through `UI/UIKit.cs`.

## Commands
```
dotnet run --project Tools/CoreHarness                 # all rule + level tests (fast, no Unity)
dotnet run --project Tools/CoreHarness -- validate     # level report (best moves, par, issues)
dotnet run --project Tools/CoreHarness -- generate 1 21 105 101 Tools/levels/levels_w1_gen.txt   # world first count seed out
#   (worlds: 1 21 105 101 · 2 21 105 202 · 3 21 105 303 · 4 1 125 404)
python Tools/levels/split.py && python Tools/levels/make_levels_doc.py
Unity.exe -batchmode -projectPath D:/Colorfall/ColorFall -buildTarget Android -executeMethod Colorfall.EditorTools.ProjectSetup.ApplyBatch
Unity.exe -batchmode -projectPath D:/Colorfall/ColorFall -buildTarget Android -executeMethod Colorfall.EditorTools.BuildTools.AndroidDevApk
Unity.exe -batchmode -projectPath D:/Colorfall/ColorFall -buildTarget Android -executeMethod Colorfall.EditorTools.BuildTools.AndroidReleaseAab
Tools/capture.sh <outdir> "menu;map;level:12:solve"    # Windows build + automated screenshots
```
Release signing reads `CF_KEYSTORE`, `CF_KEYSTORE_PASS`, `CF_KEY_ALIAS`, `CF_KEY_PASS` from the environment. Never commit keys.
