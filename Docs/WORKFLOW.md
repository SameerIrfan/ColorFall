# COLORFALL — Production Workflow
### From empty folder to a live, ad-supported game on Google Play

**Engine:** Unity 6 LTS · URP · C# · Android (AAB) · **Project folder:** `D:\Colorfall`  
**Companion docs:** `Docs/GDD.md` (design brief) · `Docs/SIMULATION_RULES.md` (created in P2.1) · `Docs/LEVELS.md` (created in P5.1) · `Docs/PROGRESS.md` (running log)

---

> **Status 2026-11-23:** Phases 1–7 are built (see `Docs/PROGRESS.md` for details and deviations). Items still open
> need your accounts or your phone: P0.3–P0.9, P6.7 (Firebase), P6.8 (in-app review, optional), P7.1 (device matrix
> test on your phones), P7.5 (live AdMob IDs), P7.7 (publish the privacy policy + app-ads.txt), and all of Phase 8.
> Gates G1–G4 were checked with automated screenshots on a phone-sized window; please confirm them on your phone.

## 0. How to use this document

- Work through the steps **in order**. Every step has an ID (e.g. `P2.4`), an owner, a task list and a **Done when** line. A step isn't finished until its *Done when* is true.
- Owners:
  - **[YOU]**: needs your accounts, money, identity, signatures, art skills, physical devices or clicks in a GUI I can't drive.
  - **[CLAUDE]**: code, editor scripts, configs, docs, command-line builds and tests that I do in the repo.
  - **[BOTH]**: I prepare, you check, approve or run it.
- Tick the checkbox `- [x]` when a step is done and add a one-line entry to `Docs/PROGRESS.md` (date, step, notes, anything left over).
- **To resume in any new session**, say *"continue the Colorfall workflow"*. I read this file and `PROGRESS.md`, find the first unticked step and carry on.
- **Gates** (🚦) are hard stops: we don't start the next phase until the gate passes on a real Android phone.
- Steps marked **⏳ start early** have long external lead times (account verification, tester recruitment, app review). Start them on day one, alongside the coding.
- Store, ad and policy rules change. Wherever a step says **verify**, check the live Google/Unity page at that point rather than trusting this document.

### Rough timeline (solo developer + Claude, part-time art)

| Phase | What | Estimate |
|---|---|---|
| P0 | Accounts, tools, decisions | 1 week (runs in parallel) |
| P1 | Unity project setup | 2–3 days |
| P2 | Core prototype (5 puzzles) | 2 weeks |
| P3 | Full puzzle framework + level tools | 2–3 weeks |
| P4 | Art & presentation (World 1 vertical slice) | 4–6 weeks |
| P5 | Content: 40 levels, World 2 art, tutorials, menus, economy, audio | 5–7 weeks |
| P6 | Ads (rewarded + interstitial), IAP, analytics | 1–2 weeks |
| P7 | Android optimisation & release build | 1–2 weeks |
| P8 | Play Console, closed testing (14 days), production | 3–4 weeks |
| **Total** | | **≈ 4–6 months** |

---

## 1. Locked decisions (these settle the GDD's internal conflicts)

| # | Topic | Decision | Why |
|---|---|---|---|
| D1 | Engine | **Unity 6 LTS** (newest 6000.x LTS in Unity Hub), URP, C#, uGUI + TextMeshPro, new Input System | Per GDD; best fit for small casual Android games |
| D2 | Project location | `D:\Colorfall` (Unity project root). Docs in `D:\Colorfall\Docs`. The old Unreal project in `E:\UnrealEngineProjects\Colorfall` is not used. | Your instruction |
| D3 | Worlds in MVP | **World 1 – The Glass Garden (L1–20)** and **World 2 – The Brass Workshop (L21–40)**. Crystal Caverns and Floating Isles are post-launch updates. | GDD MVP = 2 worlds / 40 levels |
| D4 | Mechanics placement | Mixing moves into the MVP (World 1 from L12), because the GDD's example L12/L30/L40 and the MVP table both need it. Color filters, crystal pieces, pumps and elevation are post-launch. | Resolves the GDD §3 vs §4/§11 conflict |
| D5 | Components in MVP | **7 placeable:** Straight, Corner, T-Junction, Cross, Splitter, Mixing Chamber, Reservoir. **Fixed (designer-only):** Source, Destination, Blocker/decor. | The GDD lists 7 and says "6"; Cross is cheap, so all 7 stay |
| D6 | Colors in MVP | Sources: **Cyan, Magenta, Yellow**. Mixed: **Green (C+Y), Red (Y+M), Blue (M+C)**. Orange and Purple recipes are post-launch. | GDD: 6 colors; the palette has no Orange |
| D7 | Orientation | **Portrait**, locked | One-handed play; inventory bar at the bottom (GDD §7.3–7.4) |
| D8 | Daily Challenge | Menu button **hidden** in the MVP (feature-flagged) | GDD §11 excludes daily events |
| D9 | Currency | **Coins** (soft) + **Hint tokens** | Simple economy; ads and IAP grant both |
| D10 | Ads | **Google AdMob** via the Google Mobile Ads Unity plugin, **UMP** for consent. Rewarded + Interstitial only, **no banners**. | GDD §10; banners would cover the puzzle |
| D11 | IAP | **Unity IAP** (Google Play Billing). MVP products: Remove Ads, 3 coin packs, Starter Pack. Themes/effects/level packs post-launch. | GDD §10.3 |
| D12 | Analytics & crashes | **Firebase Analytics + Crashlytics** (recommended; see open decision O4) | GDD says "monitor retention"; you can't tune ads blind |
| D13 | Audience | Target age **13+** (not "Designed for Families") | Avoids the Families ad-policy burden; revisit if you want kids |
| D14 | Android | Min API **24** (Android 7.0), Target API = **Play's current requirement** (verify; API 35 since Aug 2025, likely API 36 since Aug 2026), IL2CPP, **ARM64 only**, Vulkan + OpenGLES3, AAB | Play requirements + device reach |
| D15 | Level data | ScriptableObject `LevelDefinition` assets, each with **at least one recorded solution** that is auto-verified by tests | GDD §9.3, §13 |
| D16 | Simulation | Integer quantities, graph-based, single deterministic pass (rules in §3) | GDD §2.5, §9.2-D |
| D17 | Tweening | DOTween (free) | Mature, small |
| D18 | Version control | Git + Git LFS, private GitHub repo | Backup + history |

### Open decisions (I'll ask you at the step that needs each one)

| # | Question | Needed by | My default |
|---|---|---|---|
| O1 | Google Play account type: **Personal** (12 testers × 14 days closed test required) or **Organization** (needs a D-U-N-S number, no tester requirement) | P0.3 | Personal, unless you have a registered business |
| O2 | **Package name** (permanent once uploaded), e.g. `com.yourstudio.colorfall` | P1.3 | `com.<studio>.colorfall` |
| O3 | Studio / developer name shown on Play | P0.3 | Your choice |
| O4 | Include Firebase Analytics + Crashlytics? | P6.7 | Yes |
| O5 | Art sourcing: you model in Blender/Maya, hire a contractor, or kitbash licensed packs | P4.2 | You in Blender, with procedural pipes generated in code |
| O6 | Music: commission, licensed library, or royalty-free (CC0/CC-BY) | P5.7 | Licensed library or CC0 |

---

## 2. Architecture overview (target structure)

```
D:\Colorfall
├─ Docs\                      GDD, WORKFLOW, SIMULATION_RULES, LEVELS, PROGRESS, CREDITS, store-listing\
├─ Assets\
│  ├─ _Colorfall\
│  │  ├─ Scripts\
│  │  │  ├─ Core\            asmdef Colorfall.Core   (pure C#, no UnityEngine): grid, pieces, ports, flow sim, mixing, scoring, hints
│  │  │  ├─ Game\            asmdef Colorfall.Game   MonoBehaviours: BoardView, PieceView, InputController, LiquidAnimator, LevelController
│  │  │  ├─ Services\        asmdef Colorfall.Services: Save, Audio, Economy, Ads (IAdService), Store (IStoreService), Analytics, Consent
│  │  │  ├─ UI\              asmdef Colorfall.UI: screens, popups, HUD
│  │  │  └─ Editor\          asmdef Colorfall.Editor: level editor window, validators, build scripts, project setup menu
│  │  ├─ Data\               Levels\W1\, Levels\W2\, Worlds\, Colors\, Recipes\, Pieces\, Config\ (AdsConfig, EconomyConfig)
│  │  ├─ Art\                Models\, Materials\, Shaders\, Textures\, VFX\, UI\
│  │  ├─ Audio\              Music\, SFX\, Mixer
│  │  ├─ Prefabs\            Pieces\, Environments\, UI\
│  │  └─ Scenes\             Boot.unity, Menu.unity, Game.unity
│  ├─ Plugins\               third-party SDKs (Google Mobile Ads, Firebase, DOTween)
│  └─ Tests\                 EditMode\ (Core logic + every level), PlayMode\ (smoke tests)
├─ Packages\ · ProjectSettings\
└─ Builds\                   (git-ignored) AAB/APK output
```

**Principles**
1. **Logic/visual separation.** `Colorfall.Core` decides outcomes. The game layer only *animates* a `SimulationResult`, so visuals can never change a puzzle's result (GDD §9.2-D).
2. **Services behind interfaces.** Gameplay calls `IAdService.ShowRewarded(Placement.Hint, ...)`, never the AdMob SDK directly. Editor/dev builds use `FakeAdService`.
3. **Data-driven levels.** No per-level code. A level is a `LevelDefinition` asset.
4. **Scenes:** `Boot` (consent → SDK init → load save) → `Menu` (world/level select, store, settings) → `Game` (one scene; the level and world environment prefab load from data).
5. **No singletons sprinkled everywhere:** one `App` bootstrap object holds service instances, created in `Boot` and marked `DontDestroyOnLoad`.

---

## 3. Simulation rules (authoritative draft, finalised and approved in P2.1)

**Grid & ports**
- Grid cells hold at most one piece. Directions: `N=1, E=2, S=4, W=8`. Rotation = 90° clockwise = cyclic bit-shift of the mask.
- Every piece exposes **ports** per side: **Passive** (two-way pipe opening), **In** (accepts only), **Out** (emits only).

| Piece | Ports (rotation 0) | Behaviour |
|---|---|---|
| Source | Out: N | Emits its color, quantity `Q` (default **120**, divisible by 2, 3, 4, 5, 6, 8) |
| Destination | In: S (designer-rotatable) | Needs color + quantity `R`, fill threshold (default 100%) |
| Straight | Passive: N, S | |
| Corner | Passive: N, E | |
| T-Junction | Passive: N, E, W | Passive: splits *and* merges |
| Cross | Passive: N, E, S, W | Passive 4-way: splits/merges |
| Splitter | In: S · Out: E, W | Directional 50/50, blocks backflow |
| Mixing Chamber | In: E, W · Out: N | Applies a recipe |
| Reservoir | In: E, S, W · Out: N | Capacity `C`. Fills, then releases |
| Blocker | none | Obstacle/decor |

**Connections**
- Two facing ports connect if the pair is Passive–Passive, Out→Passive, Passive→In or Out→In. Out–Out and In–In never connect (shown red).
- **Every Out or Passive opening without a valid connection is an open end: liquid reaching it spills (waste).** Unused In ports are harmless.

**Solve pass (deterministic, one shot)**
1. Build a graph from connections; forced directions come from In/Out ports.
2. Multi-source BFS from all Sources along allowed directions gives every reached node a distance. Passive edges point from lower to higher distance. Passive edges between equal distances are *stagnant* and carry nothing.
3. Topological processing (Kahn's algorithm; ties broken by cell index, so it is fully deterministic). A cycle → fail **Loop**.
4. At each node: sum inflows. Different colors meeting in anything other than a Mixing Chamber → fail **Contaminated**. Outflow goes to all outgoing edges and open ends in equal integer shares, with the remainder going one unit at a time in N→E→S→W order. Open-end shares = waste.
5. A node with inflow but no outflow (dead end, not a Destination/Reservoir) → its liquid is waste (*blocked*).
6. **Mixing Chamber:** needs both inputs. If the colors match a recipe: output = `2 × min(a, b)` of the result color, and the excess is vented as waste. One input missing → **MixerMissingInput**. No matching recipe → **MixerIncompatible**.
7. **Reservoir:** inputs must share one color. Passes `min(total, C)` downstream; the overflow above `C` is waste. (Animation: it fills completely, then the valve opens.)
8. **Destination:** wrong color → **WrongColor**. Satisfied when `received ≥ R × threshold`. Anything above `R` overflows as waste.

**Outcome**
- **Win** = every mandatory destination satisfied, no fail flags, and total waste ≤ the level's `maxWastePercent` (default 50%, above that → **ExcessiveWaste**).
- **Stars:** 1★ = win · 2★ = win and moves ≤ par · 3★ = win, moves ≤ par **and waste = 0**.
- **Moves:** place from inventory, rotate, reposition or return to inventory = 1 move each. *Reset* (back to build mode after a run) is free and keeps pieces and moves. *Restart level* (in Pause) clears the player's pieces and sets moves to 0.
- The solver outputs a `SimulationResult`: per-edge flow (color, qty, direction), per-node state, fail reasons, waste, stars, plus a **timeline** of animation events (edge fill start/end, node fill, mixer swirl, reservoir release, destination fill, spill). The timeline is derived from topological depth × per-component speed and is purely cosmetic.

---

## 4. Monetization & rewards design (what the player gets for watching a video)

### Rewarded video placements (always optional, never required to finish a level)

| Placement ID | Where it appears | Reward | Limits |
|---|---|---|---|
| `rewarded_hint` | Hint button when the player has **0 hint tokens** → popup "Use 40 coins" / **"Watch video: free hint"** | 1 hint, applied immediately | Max 3 per level |
| `rewarded_extra_hint` | After a hint was used in this level, the Hint popup offers **"Watch video: extra hint"** | 1 more hint (reveals the next solution step) | Max 3 per level |
| `rewarded_double_coins` | Victory screen: **"Watch video: ×2 coins"** | Doubles that level's coin reward (minimum +10) | Once per victory screen |
| `rewarded_free_coins` | Store: **"Free coins: watch video"** | +25 coins | 5 per day (local-date reset) |

Rules: a reward is granted **only** in the SDK's *user-earned-reward* callback (not on "closed"), on the main thread, then saved immediately. If no ad is loaded, the button shows a disabled "Video not available" state, so the game never hangs waiting for an ad.

### Interstitial placement `interstitial_level_break`
Shown only at the Victory → next level / back to map transition, and only if **all** of these hold:
- the player has completed ≥ 4 levels since the last interstitial, **and**
- lifetime levels completed ≥ 6 (new players never see one early), **and**
- ≥ 180 s since the last interstitial **and** ≥ 90 s since the last rewarded video, **and**
- the simulation is not running, no popup is open, and the player hasn't bought **Remove Ads**.

All thresholds live in `AdsConfig` (ScriptableObject) so they can be tuned (and later remote-configured).

### Economy (starting values in `EconomyConfig`)
| Item | Value |
|---|---|
| New player | 100 coins, 3 hint tokens |
| First completion | +10 coins, +5 per star beyond the first (3★ first clear = +20) |
| Replay that earns new stars | +5 per newly earned star |
| Hint cost | 40 coins (or 1 token) |
| World 2 unlock | Level 20 completed **and** ≥ 30★ (of 60) |

**Hint behaviour:** the solution (from the level's recorded solutions) that best matches the board is chosen. The first differing cell along that solution's flow path (starting at the sources) gets a glowing **ghost piece** with the correct rotation, and a wrongly placed piece in that cell is highlighted.

### In-app products (Google Play, IDs must match code)
| Product ID | Type | Suggested price | Content |
|---|---|---|---|
| `remove_ads` | Non-consumable | $2.99 | Removes interstitials (rewarded videos stay available as opt-in) |
| `starter_pack` | Non-consumable | $4.99 | Remove Ads + 1,000 coins + 10 hints |
| `coins_small` | Consumable | $0.99 | 500 coins |
| `coins_medium` | Consumable | $2.99 | 1,800 coins |
| `coins_large` | Consumable | $6.99 | 5,000 coins |

---

## PHASE 0 — Accounts, tools & decisions

- [x] **P0.1 Install tools** [YOU]
  - Unity Hub → install the **newest Unity 6 LTS** (6000.x "LTS" label) with modules: **Android Build Support → OpenJDK + Android SDK & NDK Tools**, Documentation, *Windows Build Support (IL2CPP)* (optional, for fast PC test builds).
  - IDE: **Visual Studio 2022 Community** with the "Game development with Unity" workload, *or* JetBrains Rider.
  - **Git for Windows** + **Git LFS** (`git lfs install`).
  - Optional: Android Studio (handy for the SDK Manager, Logcat and APK Analyzer).
  - **Done when:** Unity Hub shows Unity 6 LTS with Android support; `git --version` and `git lfs version` work.

- [x] **P0.2 Tell me the Unity editor path** [YOU → CLAUDE]
  - Typically `C:\Program Files\Unity\Hub\Editor\6000.x.yfz\Editor\Unity.exe`. I'll use it to run tests and builds in batch mode.
  - **Done when:** the path is recorded in `Docs/PROGRESS.md`.

- [ ] **P0.3 Google Play Console developer account** [YOU] ⏳ start early
  - play.google.com/console → choose **Personal** or **Organization** (O1) → pay the one-time **US$25** fee → complete **identity verification** (government ID; organisations also need a D-U-N-S number) → verify the contact email and phone.
  - Personal accounts created after 13 Nov 2023 must run a **closed test with ≥ 12 opted-in testers for 14 continuous days** before production access (verify the current numbers).
  - **Done when:** the Console dashboard is accessible and verification shows complete.

- [ ] **P0.4 Payments profile (merchant)** [YOU]
  - Play Console → *Setup → Payments profile*: create/link a payments profile and fill in tax info. Required to sell IAP.
  - **Done when:** the merchant account is active.

- [ ] **P0.5 AdMob account** [YOU] ⏳ start early
  - admob.google.com → sign in with the same Google account → enter payment and tax info. Ad units come later (P8.6). Never click your own live ads.
  - **Done when:** the AdMob dashboard opens and account approval is complete.

- [ ] **P0.6 Developer website** [YOU, CLAUDE drafts content]
  - Needed for the **privacy policy URL** and **app-ads.txt**, which must sit at the **root of the domain** listed as your developer website on Play.
  - Easiest: a GitHub Pages *user site* (`<username>.github.io`) or your own domain. Google Sites can't host `app-ads.txt` at the root.
  - **Done when:** a site loads at a stable URL that you control.

- [ ] **P0.7 Recruit closed testers** [YOU] ⏳ start early (personal accounts)
  - Collect **15–20** Gmail addresses (aim above 12, since some testers drop out): friends, family, puzzle communities. They must stay opted in for 14 days.
  - **Done when:** ≥ 15 committed testers are in a list (kept outside the repo).

- [ ] **P0.8 Test devices** [YOU]
  - At minimum: **1 low-end** (2–3 GB RAM, Android 8–10), **1 mid-range**, **1 recent flagship**. Turn on Developer options + USB debugging on each.
  - **Done when:** each device appears under `adb devices` (or in Unity's *Run Device* list).

- [ ] **P0.9 Answer open decisions O1–O3** [YOU]
  - **Done when:** the answers are recorded in `Docs/PROGRESS.md`.

---

## PHASE 1 — Unity project setup

- [x] **P1.1 Create the Unity project in `D:\Colorfall`** [YOU]
  - Unity Hub → *New project* → editor: Unity 6 LTS → template **Universal 3D** (URP) → Project name **`Colorfall`**, Location **`D:\`** → untick "Connect to Unity Cloud" only if you don't want it (it's needed later for Unity IAP, so leaving it on is fine).
  - If Hub refuses because `D:\Colorfall` already exists, move `D:\Colorfall\Docs` out temporarily, create the project, then move `Docs` back in.
  - **Done when:** the project opens in the editor and `D:\Colorfall\Assets`, `Packages`, `ProjectSettings` and `Docs` all exist.

- [x] **P1.2 Version control** [CLAUDE, YOU create the remote]
  - `git init`, Unity `.gitignore` (Library, Temp, Obj, Logs, UserSettings, Builds, *.keystore), `.gitattributes` with LFS for `*.fbx *.blend *.png *.psd *.tga *.exr *.wav *.ogg *.mp3 *.ttf *.otf *.mp4`, plus Unity YAML merge settings.
  - Editor: *Project Settings → Editor → Asset Serialization: Force Text*, *Version Control: Visible Meta Files*.
  - You create a **private** GitHub repo; I add the remote and push.
  - **Done when:** the first commit is pushed and LFS tracks binaries.

- [x] **P1.3 Project-setup editor script** [CLAUDE] → run by [YOU]
  - I write `Colorfall ▸ Setup ▸ Apply Project Settings`, which sets: company/product name, **package name (O2)**, version 0.1.0 / code 1, Min API 24, Target API "Automatic (highest installed)", **IL2CPP**, **ARM64 only**, Graphics APIs **Vulkan, OpenGLES3**, **Portrait** only, Application Entry Point **GameActivity**, Optimized Frame Pacing on, Active Input Handling = **Input System Package**, Managed Stripping = Medium, Incremental GC on, color space **Linear**.
  - Switch the build target to Android: *File → Build Profiles → Android → Switch Platform*.
  - **Done when:** the menu item runs cleanly and the Player Settings show those values.

- [x] **P1.4 URP mobile configuration** [CLAUDE + YOU check]
  - Three quality tiers (Low/Medium/High) → each with its own URP asset: forward rendering, **MSAA 4× (High) / 2× (Med) / off (Low)**, HDR on (Med/High, needed for bloom), main-light shadows 1 cascade, distance ~15–20 m, soft on High only, additional lights off/per-object, SSAO **off** (bake AO into textures instead), render scale 1.0/0.85/0.75.
  - Global Volume: Tonemapping (Neutral), Bloom (low intensity, High/Med only), subtle Vignette, Color Adjustments.
  - Remove the template's sample assets/scenes.
  - **Done when:** tiers exist and switching quality swaps the URP asset.

- [x] **P1.5 Packages** [CLAUDE]
  - Install: Input System, Unity Test Framework, Shader Graph (comes with URP), TextMeshPro essentials (Unity 6 bundles TMP in uGUI), **DOTween** (Asset Store, free → run its setup).
  - Ads, IAP and Firebase are added in P6 (keeps early builds simple).
  - **Done when:** the project compiles with zero errors and warnings from our own code.

- [x] **P1.6 Folder structure, assembly definitions, scenes** [CLAUDE]
  - Create the tree from §2, the asmdefs (`Colorfall.Core` with *No Engine References*), the `Boot`, `Menu` and `Game` scenes added to the build profile (Boot first), the `App` bootstrap, and `CLAUDE.md` with project conventions (naming, namespaces, test rules, "Core never references UnityEngine").
  - **Done when:** each scene loads the next with placeholder UI, in the editor.

- [x] **P1.7 First device build ("hello phone")** [BOTH]
  - I add `Colorfall ▸ Build ▸ Android Dev APK` (and a batch-mode entry point). You plug in a phone and *Build And Run*.
  - **Done when:** the placeholder app launches on your phone in portrait and holds 60 fps (`Application.targetFrameRate = 60`).

---

## PHASE 2 — Core prototype (GDD Phase 1) · grey-box

- [x] **P2.1 Write `Docs/SIMULATION_RULES.md`** [CLAUDE → YOU approve]
  - Expands §3 with worked examples and diagrams for every piece, fail reason and edge case (loops, dead ends, head-on collisions, remainders).
  - **Done when:** you approve it. From then on it's the single source of truth; changing a rule means updating this doc + tests first.

- [x] **P2.2 Core data model** [CLAUDE]
  - `Direction`, `PortMask` (rotate, opposite, contains), `PortKind {Passive, In, Out}`, `PieceType`, `PieceDef` (ports per side at rotation 0, capacity, flow speed), `CellCoord`, `GridModel` (size, blocked cells, buildable cells), `PlacedPiece` (type, rotation, locked flag), `BoardState` (placements, inventory counts, move counter) with `Place / Rotate / Move / Remove / Restart` operations returning success or a reason.
  - **Done when:** EditMode tests cover rotation of every piece type, placement validation, inventory accounting and move counting (≥ 40 tests, all green).

- [x] **P2.3 Flow simulator v1** [CLAUDE]
  - `FlowSolver.Solve(LevelModel, BoardState) → SimulationResult` for Source, Destination, Straight, Corner, T, Cross; open-end spills; contamination; dead ends; BFS orientation; Kahn ordering; loop detection; stars.
  - Determinism test: solve each fixture 100× and compare result hashes.
  - **Done when:** all rule examples from `SIMULATION_RULES.md` exist as unit tests and pass.

- [x] **P2.4 Level definition v1** [CLAUDE]
  - `LevelDefinition : ScriptableObject` with id, world, display name, grid size, blocked cells, fixed pieces (sources, destinations, locked pipes), inventory (type → count, or unlimited), destination requirements, available recipes, par moves, maxWastePercent, environment prefab, tutorial reference and **recorded solutions** (list of placements).
  - **Done when:** a level asset converts into a Core `LevelModel` and solves in a test.

- [x] **P2.5 Board view & isometric camera** [CLAUDE]
  - `BoardView` spawns grid tiles and grey-box piece prefabs (simple cylinders/boxes with port nubs) from data.
  - Camera: **orthographic**, rotation ≈ (35°, 45°, 0) (adjusted so the portrait grid reads well), **auto-fit**: computes board bounds, the screen aspect, the device **safe area** and the top/bottom HUD heights, then sets `orthographicSize` and position so the whole puzzle is visible on any screen from 16:9 up to 21:9 and on tablets.
  - **Done when:** 3×3 to 7×9 boards fit fully on 16:9, 19.5:9, 20:9 and 4:3 Game-view presets.

- [x] **P2.6 Input & construction** [CLAUDE]
  - Input System with touch + mouse: **drag** from the inventory bar → ghost piece snaps to the nearest valid cell (green/red tint) → release places it; **tap** selects; **tap selected** rotates 90° (animated); **long-press** picks up a placed piece to reposition it; dragging back to the inventory or off the board returns it. Locked pieces show a small lock badge and can't be moved.
  - Touch slop and long-press thresholds in a config; one-handed reach (inventory and buttons in the bottom 35% of the screen).
  - **Done when:** all GDD §7.4 interactions work on a phone and each counts moves correctly.

- [x] **P2.7 Connection feedback** [CLAUDE]
  - Port nubs: neutral when open, glowing when connected (small pulse on the connect event), red when incompatible (Out–Out etc.). A live "preview" pass runs the connection graph on every board change (no flow), so feedback is instant.
  - **Done when:** connecting two pieces visibly pulses, and a misaligned piece shows open ends.

- [x] **P2.8 Play / Reset loop with placeholder liquid** [CLAUDE]
  - HUD (placeholder): Back, level number, Pause, inventory bar, Reset, **Play**, Hint (disabled).
  - Play: lock input → solve → `LiquidAnimator v0` plays the timeline by scaling colored cylinders inside each pipe segment → destinations fill → result popup (win with stars / fail with reason highlighted on the board). Reset returns to build mode.
  - **Done when:** a full build → play → win/fail → reset loop works in the editor and on a phone.

- [x] **P2.9 Five prototype puzzles + device playtest** [BOTH]
  - I author 5 levels (L1-style tutorial, corners, locked pieces, leak lesson, T-merge) with recorded solutions.
  - You play them on the phone and have 2–3 other people play **without explanation**. Note where they get confused.
  - 🚦 **Gate G1 — Fun check:** is building then watching the flow satisfying with grey boxes? Are the controls obvious? Fix the issues before P3.
  - **Done when:** G1 passes and the findings are logged in `PROGRESS.md`.

---

## PHASE 3 — Puzzle systems (GDD Phase 2)

- [x] **P3.1 Directional pieces: Splitter** [CLAUDE] — In/Out port logic, 50/50 split, backflow blocking, arrow decal on the grey-box. Tests. **Done when:** splitter rule examples pass.
- [x] **P3.2 Colors & mixing** [CLAUDE]
  - `ColorDef` SO (id, display name, hex from the GDD palette, **symbol** for color-blind support: Cyan ●, Magenta ▲, Yellow ■, Green ◆, Red ★, Blue ⬟, pattern texture id), `RecipeDef` SO (inputs, output, ratio, mix duration), `RecipeDatabase`.
  - Mixing Chamber logic: recipe lookup (order-agnostic), `2×min` output, excess vent, MissingInput/Incompatible errors.
  - **Done when:** all 3 MVP recipes plus every error path are unit-tested.
- [x] **P3.3 Reservoir** [CLAUDE] — capacity, overflow waste, single-color rule, staged-release animation event. **Done when:** tests pass.
- [x] **P3.4 Quantities, thresholds, waste & fail reasons** [CLAUDE] — integer remainder rule, destination thresholds, overflow, `maxWastePercent`, the full `FailReason` enum with the board cell(s) to highlight. **Done when:** every fail reason has a test and a visual highlight in-game.
- [x] **P3.5 Moves, par & stars** [CLAUDE] — the counter in the HUD ("Moves 7 / Par 9"), star evaluation, best-result tracking. **Done when:** star outcomes match the rules on test boards.
- [x] **P3.6 Animation timeline generator** [CLAUDE] — converts `SimulationResult` into ordered, timed events (per-component speeds; mixer and reservoir pauses; spills). Pure data, unit-tested for ordering. **Done when:** the timeline drives `LiquidAnimator` with no logic in the view.
- [x] **P3.7 Level editor tooling** [CLAUDE]
  - `Colorfall ▸ Level Editor` window: pick a level asset, paint the grid size and blocked cells, place sources/destinations/locked pieces, set inventory and requirements, **"Play-test"** (loads it in the Game scene), **"Record solution"** (saves the current board as a solution), **"Validate"** (runs every check below and reports in the window).
  - **Done when:** you can build a new level from scratch in < 10 minutes without touching code.
- [x] **P3.8 Automated level validation** [CLAUDE]
  - A parameterised EditMode test runs **for every `LevelDefinition`**: each recorded solution wins with **3★** under the gameplay solver; the empty board does not win; inventory covers every solution; `par ≥ minimal moves of the best solution`; locked/fixed pieces don't overlap; restarting returns to the initial state (no level can be permanently blocked); determinism hash stable.
  - Optional bounded **brute-force solver** (time-boxed per level) to find shorter or unintended solutions and warn about trivial ones.
  - Batch-mode command: `Unity.exe -batchmode -projectPath D:\Colorfall -runTests -testPlatform EditMode -testResults Builds\tests.xml`.
  - **Done when:** the suite runs from the command line and fails loudly on a deliberately broken level.
- [x] **P3.9 Save system & progression** [CLAUDE]
  - `SaveData` (schema version, per-level best stars/moves/completed, unlocked worlds, coins, hint tokens, purchased non-consumables, ad counters with dates, settings, tutorial flags). JSON in `Application.persistentDataPath`, **atomic write** (temp file + replace + backup), versioned migrations, `ISaveStorage` interface ready for cloud saves later.
  - `ProgressionService`: unlock the next level on completion, star totals, world unlock rule (§4 Economy).
  - **Done when:** tests cover save/load/migration/corrupt-file recovery, and progress survives killing the app on a phone.
- [x] **P3.10 Ten grey-box levels covering every mechanic + gate** [BOTH]
  - 🚦 **Gate G2 — Framework complete:** all 7 pieces, 3 recipes, stars and save work; the validation suite is green.

---

## PHASE 4 — Art & presentation (GDD Phase 3) · World 1 vertical slice

- [x] **P4.1 Visual target** [YOU, CLAUDE assists]
  - Moodboard (porcelain miniatures, lab glassware, brass instruments, botanical dioramas) and **one paint-over/beauty-shot mock-up** of a W1 level in the portrait framing. Lock: palette swatches (GDD §6.3), material references and lighting mood.
  - **Done when:** you approve the target image, which every later art decision is checked against.

- [x] **P4.2 Asset list & budgets** [CLAUDE writes, YOU source/model (O5)]
  - `Docs/ART_LIST.md`: every asset with its tri budget and texture size.
  - Budgets: pipe piece ≤ 1.5k tris (with brass collars), source/destination ≤ 3k, whole environment ≤ 60k tris visible, ≤ 4 texture atlases per world at 1024–2048 (**ASTC 6×6**), ≤ 120 draw calls on screen (SRP Batcher compatible shaders).
  - **Pipes, collars and glass tubes are generated procedurally by an editor script** (tube meshes from per-piece paths with bevelled brass rings), so all 7 pieces stay consistent and cheap. That leaves the hand-made work for the environment props (greenhouse arches, porcelain planters, flowers with bloom states, benches, fountain, workbench/gears for W2).
  - Model in **Blender/Maya** → export FBX (Y-up, scale 1, applied transforms) → import presets set by me.
  - **Done when:** the list is approved and the import presets work.

- [x] **P4.3 Shaders (Shader Graph, URP, mobile-safe)** [CLAUDE]
  - **Porcelain:** lit, soft wrap lighting (fake subsurface), cream albedo, vertex-color/baked AO, subtle rim.
  - **Glass:** transparent, fresnel-tinted edges, baked reflection probe/matcap highlight, **no real refraction or grab pass**, front faces only, sorted carefully to limit overdraw.
  - **Liquid:** an inner tube mesh per pipe segment with `_Fill` (0–1 along the path UV), scrolling noise for flow, a bright meniscus at the fill front, color from a MaterialPropertyBlock (no material duplicates).
  - **Brass/Copper:** lit metallic with a baked tarnish mask.
  - **Restoration (global):** every environment material reads a global `_RestoreAmount` and a radial mask (`_RestoreCenter`, `_RestoreRadius`) to blend from desaturated "pale" to full color.
  - **Done when:** the shaders compile for Vulkan and GLES3 and render correctly on the low-end phone.

- [x] **P4.4 Liquid animation system v1** [CLAUDE]
  - Each piece prefab carries authored **flow paths** per port pair. `LiquidAnimator` plays timeline events: segment fills, junction splits, color hand-off at mixers (swirl), reservoir fill → valve → drain, destination fill meshes, spill streams at open ends.
  - Pooled particles: bubbles, droplets, splash. Different flow speeds per component (GDD §2.5).
  - **Done when:** a complex W1 level plays smoothly at 60 fps on the mid-range phone.

- [x] **P4.5 Lighting** [BOTH]
  - Bake the environment (GPU lightmapper, soft warm key + cool sky fill), light probes for dynamic pieces, one baked reflection probe per environment, one realtime directional light only for piece shadows (or blob shadows on Low).
  - **Done when:** the scene matches the visual target within the performance budget.

- [x] **P4.6 Juice & feedback** [CLAUDE]
  - Placement "clink" squash, rotation spring, connection sparkle, Play button anticipation, destination glow on success, red pulse + shake on failure, flower bloom animations (scale/blend-shape), petal confetti, light haptics (toggleable).
  - **Done when:** every player action has a visible and audible response (audio hooks stubbed until P5.7).

- [x] **P4.7 Restoration sequence (the signature moment)** [CLAUDE]
  - On win: last drop arrives → destinations glow in sequence → a color wave spreads from each destination (`_RestoreRadius` animated) → plants bloom, water features run, small idle animations wake → gentle camera push-in → victory panel slides up.
  - Pale state on level start, restored state is remembered for the level-select diorama.
  - **Done when:** the sequence lasts ≤ 4 s, can be tapped to skip, and you're happy with it.

- [x] **P4.8 Accessibility: color identification** [CLAUDE]
  - Symbols on sources, destinations and mixer outputs (always on), an optional **pattern overlay** on liquids, a color name label on long-press of a destination, and a Settings toggle "Color-blind symbols on liquids".
  - Verify with deuteranopia/protanopia/tritanopia simulation (a URP renderer feature in dev builds).
  - **Done when:** every level is solvable from screenshots under all three simulations.

- [x] **P4.9 Performance pass (low-end phone)** [BOTH]
  - Profile with the Unity Profiler + Frame Debugger over USB, and check overdraw with the URP debug view.
  - Targets: **60 fps** on mid/high, **stable 30 fps** on low (auto-select the quality tier from a short benchmark and the device's memory on first launch), < 400 MB memory, level load < 1.5 s.
  - 🚦 **Gate G3 — Vertical slice:** 5 polished W1 levels look like the target image and hit the performance targets on all 3 devices.

---

## PHASE 5 — Content production (GDD Phase 4)

- [x] **P5.1 Level plan `Docs/LEVELS.md`** [CLAUDE → YOU approve]
  - One row per level: id, name, new idea, grid size, sources (color, qty), destinations (color, qty), inventory, par, recipes, tutorial, notes. Rule of thumb: **introduce → practise → twist** for every new mechanic, and a breather level after every hard one.
  - Starting outline:

| # | Name | Focus |
|---|---|---|
| 1 | First Flow | Drag, rotate, Play (tutorial) |
| 2 | Bend in the Path | Corners & rotation |
| 3 | Fixed Stones | Locked pieces & obstacles |
| 4 | Garden Detour | Open ends spill (waste & 3★) |
| 5 | Two Destinations | **Splitter** |
| 6 | Twin Pots | Splitter direction |
| 7 | Gathering Streams | **T-Junction** merge |
| 8 | Fork in the Glass | T + Splitter together |
| 9 | Three Ways | **Cross** splits three ways |
| 10 | Three Blossoms | Cross + capping leaks |
| 11 | Spilled Glass | Zero-waste challenge |
| 12 | The Green Garden | **Mixing** C + Y → Green |
| 13 | Spring Greens | Mix + pure color together |
| 14 | Rose Bed | Y + M → Red |
| 15 | Bluebells | M + C → Blue |
| 16 | Balanced Mix | Equal quantities via splitters |
| 17 | Color Wheel | Two recipes in one level |
| 18 | Limited Glass | **Limited inventory** |
| 19 | Garden Maze | Big routing review |
| 20 | Reservoir Challenge | **Reservoir** intro · World 1 finale |
| 21 | The Brass Tank | Reservoir capacity |
| 22 | Pooling | Reservoir merges same-color sources |
| 23 | Measured Pour | Exact quantities & overflow |
| 24 | Gear Train | Locked pieces + limited inventory |
| 25 | Copper Lines | Splitter chains (120→60→30) |
| 26 | Workbench | Mixing + reservoir |
| 27 | Tight Quarters | Small grid, many constraints |
| 28 | Two Machines | Two independent networks |
| 29 | The Long Pipe | Few corners, long route |
| 30 | The Crystal Fountain | Two colors from three sources |
| 31 | Recipe Book | Choose the right recipes |
| 32 | Assembly Line | Mix → store → split |
| 33 | Shared Supply | One source feeds two mixers |
| 34 | Clockwork | Symmetry puzzle |
| 35 | Overflow Room | Strict waste limit |
| 36 | Copper Garden | Five destinations |
| 37 | The Foundry | Large grid, tight inventory |
| 38 | Night Shift | Mixed output → reservoir → split |
| 39 | Master Craftsman | Everything, pre-finale |
| 40 | The Great Restoration | Multi-stage finale · restores everything |

  - **Done when:** you approve the plan.

- [x] **P5.2 Build levels in batches of 5** [CLAUDE authors data, YOU playtest]
  - Per batch: author in the Level Editor → record solution(s) → Validate → play on the phone → tune par/inventory → commit. Check the difficulty curve after each batch (median solve time, retries).
  - **Done when:** all 40 levels pass the validation suite and you've played every one on a phone.

- [x] **P5.3 World 2 art — The Brass Workshop** [YOU/CLAUDE per P4 pipeline]
  - Environment props, a brass/copper-heavy palette variant, workshop lighting bake, restoration states.
  - **Done when:** W2 levels meet the G3 visual and performance bar.

- [x] **P5.4 Interactive tutorials** [CLAUDE]
  - `TutorialStep` SO sequences: animated ghost hand (drag/tap/play), input restricted to the highlighted target, one-line captions (no text walls). Used in L1, L2, L5 (splitter card), L7 (T), L9 (cross), L12 (mixing card + recipe chart), L18 (limited inventory), L20 (reservoir). A "New piece!" card appears the first time each piece shows up. All skippable; flags saved.
  - **Done when:** a first-time tester gets through L1–L12 without any verbal help.

- [x] **P5.5 Menus & screens (uGUI, safe-area aware)** [CLAUDE, YOU review]
  - **Boot/splash** (logo, consent, loading) → **Main Menu** (animated diorama with liquid flowing; Play, Worlds, Store, Settings; Daily Challenge hidden per D8) → **World select** → **Level map** (winding path, circular nodes with number, stars, lock state) → **Game HUD** (GDD §7.3) → **Pause** (Resume, Restart level, Settings, Map) → **Victory** (stars, moves vs par, coins, **×2 coins video**, Next) → **Failure** (reason + highlighted cells, Retry, Hint offer) → **Hint popup** (token / coins / video) → **Store** → **Settings** (music, SFX, haptics, color-blind symbols, **Privacy options** (UMP), **Restore purchases**, credits, privacy policy link, version).
  - Android **Back** button: closes the top popup → Pause → back to the map → quit confirmation on the main menu.
  - **Done when:** every screen works at 16:9–21:9 and on a tablet with notches/cutouts respected.

- [x] **P5.6 Economy & rewards implementation** [CLAUDE]
  - `EconomyService` (coins, hint tokens, transactions logged for analytics), `HintService` (§4 behaviour), level rewards, `EconomyConfig` values from §4. Ad and IAP hooks call `FakeAdService`/`FakeStoreService` for now.
  - **Done when:** every coin/hint source and sink is unit-tested and saved.

- [x] **P5.7 Audio** [BOTH, licences per O6]
  - Music: menu theme + W1 + W2 loops (calm, acoustic/glassy), restoration stinger per world.
  - SFX list (~30): glass place, ceramic click, rotate, brass valve, connect chime, Play, pour, bubbling, mixing swirl, reservoir fill/drain, splash/spill, destination fill, success, failure (soft), star 1/2/3, coins, UI tap/back, popup.
  - `AudioService` with an AudioMixer (Music/SFX/UI groups), ducking snapshot during the restoration stinger, crossfades between scenes, volume settings saved, pooled AudioSources, Vorbis compression (music streamed).
  - Record every asset's source and licence in `Docs/CREDITS.md`.
  - **Done when:** every interaction from P4.6 makes a sound and the licences are documented.

- [x] **P5.8 Full playthrough QA** [BOTH]
  - 🚦 **Gate G4 — Content complete:** all 40 levels, 2 worlds, tutorials, menus, economy and audio work end-to-end on a phone with fake ads. A fresh tester can reach L20 without help.

---

## PHASE 6 — Monetization (ads with rewards, IAP, analytics)

- [x] **P6.1 Ads abstraction** [CLAUDE]
  - `IAdService`: `Initialize()`, `IsRewardedReady(placement)`, `ShowRewarded(placement, onRewarded, onClosed, onFailed)`, `TryShowInterstitial(context)`, and an `AdsAvailabilityChanged` event. `Placement` enum = the IDs in §4. `AdsConfig` SO: per-placement ad-unit IDs for **Test** and **Live**, frequency rules, a `UseTestAds` flag forced on in Development builds. `FakeAdService` simulates load delays, failures and rewards in the editor.
  - Gameplay code only talks to `IAdService` (GDD §10.4).
  - **Done when:** every placement works end-to-end with the fake service, including failure paths.

- [x] **P6.2 Install the Google Mobile Ads Unity plugin** [CLAUDE, YOU approve the download]
  - Latest release of Google's official `googleads-mobile-unity` (GitHub releases or OpenUPM). It includes the **External Dependency Manager (EDM4U)** and the **User Messaging Platform (UMP)**.
  - Enable custom Gradle templates if EDM asks (*Player Settings → Publishing Settings → Custom Main Gradle Template / Gradle Properties Template*), then run *Assets → External Dependency Manager → Android Resolver → Force Resolve*.
  - *Assets → Google Mobile Ads → Settings*: Android App ID = Google's **test App ID** `ca-app-pub-3940256099942544~3347511713` for now.
  - **Done when:** an Android build compiles and launches with the SDK initialised (check logcat).

- [x] **P6.3 Consent (UMP) flow in Boot** [CLAUDE]
  - Boot: `ConsentInformation.Update(params)` → `ConsentForm.LoadAndShowConsentFormIfRequired` → only if `CanRequestAds()` → `MobileAds.Initialize`. Settings has a **Privacy options** button (`ShowPrivacyOptionsForm`) when required.
  - Test with `DebugGeography = EEA` and your test device hash.
  - **Done when:** the consent form appears under EEA debug, ads load only after consent, and the privacy options form can be reopened.

- [x] **P6.4 `AdMobAdService`** [CLAUDE]
  - Rewarded: load at start, **reload after every show/failure** with exponential backoff (2 s → 64 s), grant only in the earned-reward callback, marshal callbacks to the main thread, pause audio and set `Time.timeScale = 0` while the ad is open, resume on close.
  - Interstitial: preload; `TryShowInterstitial` enforces every rule in §4 (including Remove Ads).
  - Use Google's **test ad unit IDs** during development: Rewarded `ca-app-pub-3940256099942544/5224354917`, Interstitial `ca-app-pub-3940256099942544/1033173712`.
  - Handle no-network (buttons show "Video not available"), app backgrounding mid-ad, and double taps (re-entrancy guard).
  - **Done when:** on a phone, all 4 rewarded placements grant exactly the right reward, interstitials obey every frequency rule, and nothing ever shows during a simulation.

- [x] **P6.5 In-app purchases** [CLAUDE, YOU set up the Unity Cloud project link]
  - Install **Unity IAP** (`com.unity.purchasing`, latest; Google Play Billing), link the project to Unity Cloud (*Project Settings → Services*), initialise Unity Gaming Services, then build the catalogue from §4.
  - `IStoreService` with `UnityIapStoreService` and `FakeStoreService`. Grant on purchase confirmation, persist non-consumables, **Restore purchases** button (Google restores automatically on init; the button forces a refresh), Remove Ads immediately disables interstitials.
  - Local receipt validation (Unity's obfuscated Google Play public key).
  - **Done when:** purchases work with the fake store in the editor. Real purchase tests come after products exist in the Play Console (P8.5).

- [x] **P6.6 Store screen** [CLAUDE] — the product cards (localised prices from the store), Free Coins video tile with its daily counter, Remove Ads badge once owned, purchase-pending/failure states. **Done when:** it works with both fake and real services.

- [ ] **P6.7 Analytics & crash reporting (O4)** [CLAUDE, YOU create the Firebase project]
  - You: console.firebase.google.com → new project → add an Android app with the **package name** → download `google-services.json` → put it in `Assets/`.
  - Me: import Firebase **Analytics** + **Crashlytics** Unity SDK, consent-gated collection (Consent Mode v2 tied to the UMP result), and an `IAnalyticsService` with these events: `level_start`, `level_complete {level, stars, moves, seconds, attempts}`, `level_fail {reason}`, `hint_used {source}`, `ad_rewarded_offer/shown/earned {placement}`, `ad_interstitial_shown`, `iap_purchase {product}`, `tutorial_step`, `world_unlocked`.
  - **Done when:** events appear in Firebase DebugView from a phone, and a test crash shows up in Crashlytics.

- [ ] **P6.8 In-app review prompt** [CLAUDE] (optional, recommended)
  - Google Play In-App Review plugin: ask once after the player 3★s a level ≥ L8 and has had no failures in the last 2 levels; never after an ad.
  - **Done when:** the flow triggers on internal-test builds.

- [x] 🚦 **Gate G5 — Monetization verified:** consent, all rewarded placements, interstitial rules, IAP (fake) and analytics all work on a phone with **test ads**.

---

## PHASE 7 — Android optimisation & release build

- [ ] **P7.1 Device matrix test** [YOU, CLAUDE fixes]
  - On all 3 phones (plus a tablet or emulator): cold start time (< 5 s to the menu), fps per tier, memory, thermal behaviour over a 20-minute session, battery drain, all aspect ratios, a notch/cutout, Android **Back** behaviour, app pause/resume mid-simulation and mid-ad, airplane mode (ads gracefully unavailable), low storage.
  - **Done when:** no blocking issues remain open.

- [x] **P7.2 Size & stripping** [CLAUDE]
  - Textures ASTC, audio Vorbis/streamed music, mesh compression, remove unused assets, managed stripping Medium + `link.xml` for the Ads/IAP/Firebase reflection paths. Target **AAB < 150 MB** (the Play base-module limit is 200 MB; use Play Asset Delivery only if we exceed it).
  - Confirm **16 KB page-size compatibility** (required by Play for apps targeting Android 15+): recent Unity 6 LTS patches and current SDK versions comply; verify in the Play Console's App bundle explorer after upload.
  - **Done when:** the release AAB meets the size target.

- [x] **P7.3 App icon & splash** [YOU design, CLAUDE wires]
  - **Adaptive icon** (foreground + background layers, 432×432 px each, important content inside the central 66% safe zone) + legacy icon; Play Store icon **512×512 PNG** (32-bit, no transparency issues).
  - Splash: a Unity 6 custom splash/logo with the brand color background (the "Made with Unity" splash is optional on Unity 6).
  - **Done when:** the icon looks right on 3 launcher shapes (circle, squircle, rounded square).

- [x] **P7.4 Signing** [YOU, with my guidance] ⚠️ critical
  - *Player Settings → Publishing Settings → Keystore Manager → Create new*: `D:\ColorfallKeys\colorfall-upload.keystore` (**outside the repo**), alias `colorfall-upload`, strong passwords, validity 25+ years.
  - **Back up the keystore and passwords in 2 separate places** (e.g. a password manager + an offline drive). With Play App Signing, a lost *upload* key can be reset via Google support, but it's slow.
  - You type the passwords into Unity yourself. They never go into the repo, the chat or scripts (my build script reads them from environment variables you set locally).
  - **Done when:** a signed release AAB builds.

- [ ] **P7.5 Switch to live ad IDs (release builds only)** [BOTH]
  - Done after the ad units exist (P8.6): I set the Live IDs in `AdsConfig`. Release builds use Live, Development builds always use Test. Your phones are registered as **AdMob test devices** so you never generate invalid traffic.
  - **Done when:** a release build on a registered test device shows the "Test Ad" label, and the build log confirms the Live IDs.

- [x] **P7.6 Release build script** [CLAUDE]
  - `Colorfall ▸ Build ▸ Android Release AAB` (+ batch mode): IL2CPP Release, script debugging off, Development off, **versionCode auto-increment**, versionName from `Docs/PROGRESS.md`, **debug symbols "Public"** zip generated (uploaded to Play for native crash reports), and it runs the full EditMode test suite first (blocks the build on failure).
  - **Done when:** one command produces `Builds\Colorfall-<version>.aab` + `symbols.zip`.

- [ ] **P7.7 Legal pages** [CLAUDE drafts, YOU publish & approve]
  - **Privacy policy** covering AdMob (advertising ID, IP-derived approximate location, device info), Firebase Analytics/Crashlytics, Google Play Billing, local save data, children (not directed at under-13s), contact email, and a data-deletion request method. Publish it on the P0.6 site.
  - **app-ads.txt** at the site root with your AdMob line (`google.com, pub-XXXXXXXXXXXXXXXX, DIRECT, f08c47fec0942fa0`, the exact line copied from AdMob).
  - **Done when:** both URLs load publicly over HTTPS.

- [ ] 🚦 **Gate G6 — Release candidate:** the signed AAB passes the full test suite, the G1–G5 checks still hold, and the §5 quality checklist is fully ticked.

---

## PHASE 8 — Google Play Console & launch

- [ ] **P8.1 Check the name** [YOU]
  - Search Play and trademark databases for "Colorfall". If it's taken or close, use a distinct store title such as **"Colorfall: The Art of Flow"** (26 chars; the title limit is 30).

- [ ] **P8.2 Create the app** [YOU]
  - Play Console → *Create app*: name, default language English (US), **Game**, **Free** (permanent), accept the declarations.

- [ ] **P8.3 "Set up your app" tasks** [YOU, CLAUDE drafts every answer in `Docs/store-listing/console-answers.md`]
  - **Privacy policy** URL (P7.7).
  - **App access:** all functionality available without login.
  - **Ads:** *Yes, my app contains ads*.
  - **Content rating:** IARC questionnaire (puzzle, no violence, ads, IAP, no user interaction/sharing) → expected *Everyone / PEGI 3*.
  - **Target audience & content:** **13–15, 16–17, 18+** (D13). Answer honestly whether it could unintentionally appeal to children. If Google decides it does, we switch to Families-compliant ad settings (child-directed tags, G-rated max ad content).
  - **Data safety:** declare data collected/shared by AdMob (device or other IDs, approximate location, app interactions, diagnostics), Firebase (app interactions, diagnostics, device IDs), purchase history (Billing). Encrypted in transit: yes. Deletion: by request (as in the privacy policy). Cross-check each SDK's official "Data safety" guidance page.
  - **Advertising ID:** *Yes*, used for advertising and analytics (the AdMob plugin adds the `AD_ID` permission).
  - Government apps / financial features / health / news: *No*.
  - **Done when:** every dashboard task shows a green tick.

- [ ] **P8.4 Store listing** [BOTH]
  - Me: short description (≤ 80 chars), full description (≤ 4,000), release notes, keyword-natural copy, all in `Docs/store-listing/`.
  - You: **app icon 512×512**, **feature graphic 1024×500**, **phone screenshots** (4–8, portrait 9:16, ≥ 1080 px; captured from the game with a capture mode I add that hides debug UI), **7" and 10" tablet screenshots** (for tablet visibility), optional YouTube promo video (30 s of the restoration moment).
  - Category: **Puzzle**. Tags: puzzle, casual, relaxing. Contact email + website.
  - **Done when:** the listing is saved with no errors.

- [ ] **P8.5 Internal testing track + IAP products** [BOTH]
  - Upload the first release AAB to **Internal testing** (accept **Play App Signing**), add yourself and the core testers, install via the opt-in link.
  - Then *Monetize → Products → In-app products*: create the 5 IDs from §4 with prices, and activate them. Add your accounts under *Setup → License testing*.
  - Test real purchases with license-test cards, plus restore, cancel and pending payment.
  - Read the **Pre-launch report** (crashes, accessibility, screenshots on Google's devices) and fix the issues.
  - **Done when:** purchases and restore work on the internal build and the pre-launch report has no crashes.

- [ ] **P8.6 AdMob app & ad units** [YOU, CLAUDE lists exact settings]
  - AdMob → *Apps → Add app → Android*. If it's not on Play yet, choose "not published" and link the store listing after launch.
  - Create ad units: `Rewarded_Hint`, `Rewarded_ExtraHint`, `Rewarded_DoubleCoins`, `Rewarded_FreeCoins` (rewarded; reward settings: amount 1 / type "reward", since the game decides the real reward), `Interstitial_LevelBreak` (interstitial). Send me the App ID and unit IDs (they aren't secret) → P7.5.
  - *Privacy & messaging*: create and publish the **GDPR** message and the **US state regulations** message for this app.
  - Add your phones as **test devices**. Set up app-ads.txt (P7.7) so AdMob can verify it.
  - **Done when:** the IDs are in `AdsConfig` (Live) and a release build on a test device shows test-labelled ads from the live units.

- [ ] **P8.7 Closed testing (personal accounts: ≥ 12 testers × 14 days)** [YOU, CLAUDE ships fixes]
  - Create a **Closed testing** track, add the tester list (P0.7), share the opt-in link and keep testers engaged (ask them to play a few levels on several days and send feedback).
  - Ship at least one update during the test, based on feedback and Crashlytics.
  - After 14 days with ≥ 12 opted in: *Dashboard → Apply for production* and answer the questionnaire about your testing (I draft the answers).
  - **Done when:** production access is granted.

- [ ] **P8.8 Production release** [YOU press the buttons, CLAUDE prepares]
  - *Production → Create release* → upload the final AAB + symbols → release notes → countries (start broad, or soft-launch in a few markets first if you prefer) → **staged rollout 20%** → send for review (typically from a few days up to ~7 days for new apps).
  - After approval: link the app in AdMob to the Play listing; check app-ads.txt status in AdMob (it can take 24 h+); expect "limited ad serving" for a short period on new apps.
  - Raise the rollout to 50% → 100% when Android vitals look healthy for ~48 h each.
  - **Done when:** 100% rollout, live ads serving, IAP working in production.

- [ ] **P8.9 Launch monitoring (first 30 days)** [BOTH]
  - Daily: Android vitals (keep user-perceived **crash rate < 1.09%** and **ANR rate < 0.47%**, Play's bad-behaviour thresholds; aim for far below), Crashlytics, reviews (reply to every review in week 1).
  - Weekly: D1/D7 retention, level funnel (where players quit → fix difficulty spikes), rewarded-ad opt-in rate per placement, interstitial impact on retention, ARPDAU.
  - **Done when:** the 30-day review is written to `PROGRESS.md` with the next-update priorities.

---

## PHASE 9 — Post-launch updates (only after retention is validated, per GDD §14)

Each update follows the same pipeline: `LEVELS.md` plan → levels + validation → art → internal test → staged rollout, and **versionCode +1** every time.

1. **v1.1 — Polish:** fix the funnel drop-off levels, tune ad frequency (optionally via Firebase Remote Config), more languages (Unity Localization).
2. **v1.2 — World 3 Crystal Caverns:** color filters, crystal components, Orange/Purple recipes (add an Orange palette entry).
3. **v1.3 — Daily Puzzle** (turn on the D8 flag) + cloud save (`ISaveStorage` → Play Games Services Saved Games).
4. **v1.4 — World 4 Floating Isles:** elevation, pumps, adjustable splitters.
5. Premium themes / visual effects / level packs as IAP.

---

## 5. Quality checklist (GDD §13, verified at Gate G6)

| Requirement | How it's verified | Step |
|---|---|---|
| Every level has ≥ 1 valid solution | Validation suite: recorded solutions win with 3★ | P3.8 |
| All intended pipe connections work | Port/connection unit tests for every piece × rotation | P2.2, P2.3 |
| Color mixing is deterministic | Recipe tests + 100× determinism hash test | P3.2 |
| Liquid quantities are correct | Quantity, remainder and overflow tests | P3.4 |
| Reset never loses progression | Save tests + manual kill-app test | P3.9 |
| No level can be permanently blocked | Restart-to-initial-state test for every level | P3.8 |
| UI works on all screen sizes | Aspect-ratio matrix + tablet | P5.5, P7.1 |
| Stable performance on target devices | Device matrix, fps/memory targets | P4.9, P7.1 |
| Ads never interrupt a simulation | Interstitial guard + manual test | P6.4 |
| Progress saves correctly | Atomic save, corruption recovery | P3.9 |
| Color-identification accessibility | Symbols, patterns, color-blind simulation pass | P4.8 |
| Rewards granted only after a completed video | Earned-reward callback test on device | P6.4 |
| Consent before personalised ads (EEA/UK/US states) | UMP debug-geography test | P6.3 |

## 6. Things only you can do (and I will never do for you)
Paying fees, identity verification, accepting agreements and terms, creating Google/AdMob/Firebase/Unity accounts, entering payment or tax details, creating and typing keystore passwords, pressing *Publish / Send for review / Roll out*, and real-money purchase tests. I'll prepare everything around these and tell you exactly what to click.
