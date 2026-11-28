# Colorfall — Simulation Rules (authoritative)

These rules are implemented in `Assets/_Colorfall/Scripts/Core/FlowSolver.cs` and pinned down by
`Assets/_Colorfall/Tests/EditMode/FlowRulesTests.cs`. **Changing a rule means updating this file and the tests first.**
The same solver runs in the game, in the Unity tests, in the level importer and in the command-line harness
(`Tools/CoreHarness`), so a level that validates here plays identically on a phone.

## 1. Grid, directions, rotation

- Cells are integer `(x, y)`, `(0,0)` is the south-west corner; **North = +y** (away from the camera).
- Directions `N=0, E=1, S=2, W=3`; masks `N=1, E=2, S=4, W=8`.
- Rotation is clockwise in quarter turns: a port facing N at rotation 0 faces E at rotation 1.
- A cell is **Empty** (buildable porcelain tile), **Rock** (obstacle) or **Void** (no tile). Only Empty cells without a
  fixed piece accept player pieces.

## 2. Pieces and ports (rotation 0)

| Piece | Code | N | E | S | W | Notes |
|---|---|---|---|---|---|---|
| Source | `S#` | Out | – | – | – | Emits its colour and amount (default 120) |
| Destination | `D#` | – | – | In | – | Needs a colour + amount; optional fill threshold |
| Straight | `I` | P | – | P | – | P = passive (two-way) |
| Corner | `L` | P | P | – | – | |
| T-Junction | `T` | P | P | – | P | Splits or merges |
| Cross | `X` | P | P | P | P | |
| Splitter | `Y` | – | Out | In | Out | Directional 50/50, blocks backflow |
| Mixing Chamber | `M` | Out | In | – | In | Applies a recipe |
| Reservoir | `R` | Out | In | In | In | Passes up to its capacity |

Symmetry: Straight has 2 distinct rotations, Cross 1, all others 4.

## 3. Connections

Two facing ports form a **link** when the pair is Passive–Passive, Out→Passive, Passive→In or Out→In.
Out–Out and In–In never connect (shown as red markers in build mode).

Every **Out or Passive opening without a link is an open end**: liquid that reaches it **spills** (counts as waste).
Unused In ports are harmless.

## 4. Solving (deterministic, single pass)

1. Build all links. Forced links (involving an In or Out port) have one allowed direction; passive links allow both.
2. **Reachability:** breadth-first search from every Source along allowed directions (sources in cell order).
3. **Orientation of passive links:** liquid crosses a two-way link from end A to end B only if A is fed by a source and
   B can still drain to an outlet (destination or open end), **both without using that link**. If exactly one
   direction qualifies, that is the flow direction. If both or neither qualify, fall back to BFS distance (lower →
   higher; equal distance = stagnant, carries nothing). This is what makes streams of different lengths merge correctly.
4. **Topological processing** (Kahn's algorithm, ties broken by BFS distance then cell index). Anything left over is a
   **Loop** failure.
5. At each node: sum the inflows. Different colours meeting anywhere except a Mixing Chamber → **Contaminated**.
   Output goes to every outgoing link and open end in **equal integer shares**; the remainder goes one unit at a time in
   N → E → S → W order. Open-end shares are waste.
6. A node with inflow but no outlet (dead end, e.g. a pipe pushing into a Splitter's output) wastes its liquid.
7. **Mixing Chamber:** needs liquid on both In ports. If the colours form a recipe, output = `2 × min(a, b)` of the
   result colour and the excess is vented as waste. One input only → **MixerMissingInput**. No recipe →
   **MixerIncompatible**.
   - Primary recipes: Cyan + Yellow = Green, Yellow + Magenta = Red, Magenta + Cyan = Blue (order doesn't matter).
   - Secondary recipes (introduced in World 3, valid everywhere): Red + Yellow = **Orange**, Blue + Red = **Violet**.
     A mixed colour can feed another chamber, so Orange and Violet can be brewed in two stages.
   - No other pair mixes (for example Orange + Cyan, Green + Red) → **MixerIncompatible**.
8. **Reservoir:** inputs must share one colour; passes `min(total, capacity)` (level `reservoir:` value, default 120),
   the overflow is waste. Visually it fills first, then its valve opens.
9. **Destination:** the wrong colour → **WrongColor**. Satisfied when `received ≥ amount × threshold%` (default 100%).
   Anything above the amount overflows as waste.

## 5. Outcome, moves, stars

- **Win** = every mandatory destination satisfied, no failure flags, and total waste ≤ the level's `waste:` percentage
  of everything emitted (default 50%; above that → **ExcessiveWaste**).
- **Moves:** placing from the tray, rotating, repositioning or returning a piece = 1 move each. Pressing Play/Rebuild is
  free and keeps the pieces. *Restart level* clears the player's pieces and sets moves to 0. Hints don't add moves.
- **Par** = the level's `par:` or, by default, the best recorded solution's minimal moves (1 per piece + rotation taps
  from rotation 0) plus `max(2, ⌈best/4⌉)`.
- **Stars:** 1★ = win · 2★ = win within par · 3★ = win within par **and nothing spilled** (waste = 0).

## 6. Animation timeline (cosmetic only)

`TimelineBuilder` turns the solved result into timed events (arm fills, hub fills, mixing swirl, reservoir release,
spills, errors, satisfied destinations). It cannot change the outcome.

## 7. Hints

The hint picks the recorded solution closest to the current board and fixes the first differing cell along the flow
(place, rotate or remove). The validator checks that repeatedly applying hints from an empty board always wins.

## 8. Level file format (`.cflevel`)

```
id: w1_05                     unique id
name: Two Destinations        display name
world: 1                      1 = Glass Garden, 2 = Brass Workshop, 3 = Crystal Caverns, 4 = Floating Isles
number: 5                     1..125 within the world
intro: A Splitter shares…     optional tip banner (data-driven tutorial)
tutorial: guided              optional: first_flow / guided = animated pointer that follows the solution
par: auto                     or a number
waste: 50                     max % of emitted liquid that may spill
reservoir: 120                reservoir capacity for this level
inventory: Y=1 L=2 I=3        pieces in the tray; '*' = unlimited
S1: cyan 120 N                source: colour, amount, direction of its outlet
D1: cyan 60 S [80%] [optional] destination: colour, amount, direction of its inlet
grid:                         first row = northernmost; 2-character tokens
D1 .. .. D2                   '..' tile, '##' rock, '__' void, S#/D# legend, lowercase = locked pipe (e.g. i1, l3)
.. .. .. ..
.. S1 .. ..
solution:                     one or more recorded solutions, same size as the grid
D1 .. .. D2                   uppercase code + rotation, e.g. I0, L3, Y0, M2
L0 Y0 I1 L3
.. S1 .. ..
```

Every level must pass `LevelValidator`: recorded solutions win with 3★, the empty board doesn't win, the inventory covers
every solution, par ≥ the best solution, results are deterministic, restart restores the initial state, and hints solve
the level. Run it with `dotnet run --project Tools/CoreHarness -- validate` or the Unity Test Runner.
