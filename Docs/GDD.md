# COLORFALL
## The Art of Flow
### Game Design Document (GDD)

**Document Version:** 1.0  
**Platform:** Android (Google Play Store)  
**Genre:** Casual 3D Puzzle  
**Business Model:** Free-to-play with optional advertisements and in-app purchases  
**Engine:** Unity  
**Camera:** Fixed Isometric 3D  
**Target Audience:** Casual puzzle players  
**Session Duration:** 2–5 minutes per level

> Note: where this GDD and `WORKFLOW.md` §1 "Locked decisions" disagree, **WORKFLOW.md wins** (it resolves the GDD's internal conflicts for the MVP).

---

# 1. Game Overview

## 1.1 High Concept

Colorfall is a stylized 3D puzzle game in which players construct pathways for magical colored liquids using modular glass pipes, channels and mechanical components.

Players must connect liquid sources to designated destinations, combine colors, manipulate flow mechanisms and solve increasingly challenging environmental puzzles.

The world consists of miniature porcelain structures, transparent glass machinery, brass components and beautiful botanical environments.

The central gameplay experience revolves around planning, constructing and observing.

Players arrange their pipe network, initiate the liquid flow and watch their solution come to life.

Every completed puzzle restores color to the environment, transforming previously pale and lifeless miniature worlds into vibrant, living dioramas.

## 1.2 Core Design Philosophy

Colorfall should deliver three experiences:

1. **Think:** Players study the environment and plan their pipe arrangements.
2. **Build:** Players construct the correct liquid pathways.
3. **Discover:** Players activate the system and watch their creation transform the environment.

The game should be easy to understand but increasingly challenging to master.

## 1.3 Unique Selling Points

- A distinctive miniature porcelain-and-glass visual identity.
- Interactive pipe construction rather than conventional liquid sorting.
- Color mixing as an essential puzzle mechanic.
- Stylized animated liquid flow.
- Beautiful environmental transformations after completing levels.
- Short, accessible puzzle sessions.
- A progressive introduction of new mechanical components.

---

# 2. Core Gameplay

## 2.1 Main Gameplay Loop

Every level follows this sequence:

1. The player enters a miniature environment.
2. The game displays the available liquid sources and target destinations.
3. The player inspects the existing pipe network and available pipe pieces.
4. The player drags and rotates pipe components.
5. The player connects sources to destinations.
6. The player presses PLAY.
7. Liquid begins flowing through the constructed network.
8. The game evaluates whether the destinations received the correct quantities and colors.
9. The player earns stars and rewards.
10. The environment transforms as the level is completed.

The player can reset the simulation and change the pipe arrangement without penalty.

## 2.2 Main Gameplay Objective

The primary objective is to deliver the correct liquid colors to the correct destinations.

Each destination has:

- A required color.
- A required liquid quantity.
- An acceptable fill threshold.

Example:

| Destination | Required Color | Required Quantity |
|---|---|---:|
| Flower A | Green | 100% |
| Flower B | Cyan | 100% |
| Fountain | Yellow | 100% |

A level is completed when all mandatory destinations satisfy their objectives.

## 2.3 Pipe Construction System

The playing area uses a modular grid.

Players drag pipe components from an inventory onto designated grid positions.

Each pipe component has connection points.

Components snap to the grid and rotate in 90-degree increments.

### Pipe Types

| Component | Function |
|---|---|
| Straight Pipe | Connects two opposite directions |
| Corner Pipe | Connects two perpendicular directions |
| T-Junction | Connects three directions |
| Cross Junction | Connects four directions |
| Splitter | Divides liquid between two routes |
| Reservoir | Temporarily stores liquid |
| Mixing Chamber | Combines different colors |

Pipe pieces must connect correctly to neighboring components.

Disconnected pipes do not transport liquid.

Some levels will have pre-installed components that players cannot move.

Other levels will provide a limited inventory of pieces.

## 2.4 Pipe Rotation

Players tap a placed pipe to rotate it.

Rotation occurs in 90-degree increments.

For example:

- Straight pipe: horizontal or vertical.
- Corner pipe: four possible orientations.
- T-junction: four possible orientations.
- Splitter: four possible orientations.

A visual indicator displays valid connection points.

When two compatible connection points meet, the game displays a subtle connection animation.

## 2.5 Liquid Flow System

The game uses stylized liquid movement with simplified physics.

It does not require a full real-time fluid simulation.

Instead, the system calculates the route of the liquid through connected components and animates liquid segments along the resulting paths.

Liquid characteristics:

- Smooth movement through transparent pipes.
- Visible liquid levels.
- Small bubbles and particles.
- Color blending animations.
- Animated filling of reservoirs and destinations.
- Different flow speeds depending on the component.

The simulation must be deterministic: the same pipe configuration must always produce the same result.

## 2.6 Color Mixing System

Color mixing is one of Colorfall's defining mechanics.

The initial game uses a controlled set of color recipes.

| Input 1 | Input 2 | Output |
|---|---|---|
| Cyan | Yellow | Green |
| Yellow | Magenta | Red |
| Magenta | Cyan | Blue |
| Red | Yellow | Orange |
| Blue | Red | Purple |

Mixing takes place inside dedicated Mixing Chambers.

The initial version uses fixed recipes rather than unrestricted RGB blending.

This ensures predictable puzzle outcomes.

A Mixing Chamber requires compatible input quantities and produces a predefined output color.

If incompatible liquids enter a chamber, the game displays an error and the chamber does not produce the required output.

## 2.7 Splitter System

A Splitter divides an incoming stream between two connected routes.

The default splitter divides the available liquid equally.

For example:

100 units of Cyan enter a splitter.

- Route A receives 50 units.
- Route B receives 50 units.

Later levels can introduce adjustable splitters.

## 2.8 Reservoir System

Reservoirs temporarily store liquid.

They are useful when:

- A player needs to collect liquid before releasing it.
- Multiple sources must be combined.
- A route must be activated in stages.
- A destination requires a specific quantity.

Reservoirs have limited capacities.

## 2.9 Win and Failure Conditions

### Victory

A level is completed when:

- All mandatory destinations receive their required colors.
- All required fill thresholds are reached.
- No mandatory objective remains incomplete.

### Failure

A simulation can fail when:

- Liquid reaches an incompatible destination.
- A critical amount of liquid is wasted.
- A mixing operation produces an incorrect output.
- A mandatory destination cannot receive sufficient liquid.

Failure should not punish experimentation excessively.

Players can reset and rebuild the network immediately.

---

# 3. Puzzle Progression and Difficulty

## 3.1 Level Structure

Levels are organized into themed worlds.

Each world introduces a new visual environment and additional gameplay mechanics.

The initial release should contain approximately 40–50 levels.

## 3.2 World 1: The Glass Garden

**Theme:** A miniature botanical garden constructed from porcelain and glass.

Introduced mechanics:

- Straight pipes.
- Corner pipes.
- Basic pipe rotation.
- Liquid sources.
- Destinations.
- Simple routing.

The first levels should be extremely easy.

The objective is to teach players how pipe connections work without lengthy tutorials.

## 3.3 World 2: The Brass Workshop

**Theme:** A mechanical workshop with brass machinery, copper structures and transparent glass channels.

Introduced mechanics:

- T-junctions.
- Splitters.
- Reservoirs.
- Multiple destinations.
- Limited pipe inventories.

Players begin solving puzzles with multiple possible routes.

## 3.4 World 3: Crystal Caverns

**Theme:** A miniature underground environment filled with translucent crystals and glowing liquid channels.

Introduced mechanics:

- Color mixing.
- Mixing Chambers.
- Color filters.
- Special crystal components.
- Multi-stage liquid routing.

## 3.5 World 4: The Floating Isles

**Theme:** Floating miniature islands connected through elaborate glass pipe systems.

Introduced mechanics:

- Vertical connections.
- Elevation changes.
- Pumps.
- Advanced splitters.
- Complex multi-source puzzles.

This world can be introduced in a later content update.

---

# 4. Example Level Designs

## Level 1: First Flow

**Difficulty:** Tutorial

Objective: Connect a Cyan source to a Cyan flower.

Available components:
- Two straight pipes.
- One corner pipe.

The player learns:
- Dragging pipes.
- Rotating pipes.
- Connecting components.
- Starting the simulation.

The flower blooms when the liquid arrives.

## Level 5: Two Destinations

Objective: Deliver Cyan liquid to two different destinations.

Available components:
- Straight pipes.
- Corner pipes.
- One splitter.

The player learns how to divide a liquid stream.

## Level 12: The Green Garden

Objective: Produce Green liquid and deliver it to a flower.

Available components:
- Cyan source.
- Yellow source.
- Mixing Chamber.
- Glass pipes.

The player must connect both sources to the mixing chamber and route its output to the destination.

## Level 20: Reservoir Challenge

Objective: Store liquid and release it into two separate destinations.

The player learns how reservoirs work and must plan the route before activating the system.

## Level 30: The Crystal Fountain

Objective: Create two different colors from three sources and deliver them to their respective destinations.

This introduces more complicated mixing and routing.

## Level 40: The Great Restoration

A multi-stage puzzle combining:

- Multiple sources.
- Splitters.
- Mixing Chambers.
- Reservoirs.
- Several destinations.

Completing the level restores a large miniature garden.

---

# 5. Star and Reward System

Every level awards between one and three stars.

### One Star
Complete the level.

### Two Stars
Complete the level within the recommended number of pipe placements or moves.

### Three Stars
Complete the level without wasting liquid and within the recommended move limit.

Stars are used to unlock new worlds and progression rewards.

Players should never be forced to watch an advertisement to earn the basic completion reward.

---

# 6. Art Direction

## 6.1 Visual Identity

**Art Style Name: Luminous Ceramic**

Colorfall should look like a handcrafted miniature world.

The visual style combines:

- Porcelain architecture.
- Transparent glass pipes.
- Glossy colored liquids.
- Brass and copper machinery.
- Miniature botanical environments.
- Soft atmospheric lighting.

The world should feel premium, tactile and carefully handcrafted.

Avoid generic low-poly mobile game aesthetics.

## 6.2 Materials

### Porcelain

Used for:
- Buildings.
- Platforms.
- Flower containers.
- Architectural structures.

Appearance:
- Smooth surface.
- Slightly imperfect handmade edges.
- Soft reflections.
- Off-white and cream colors.

### Glass

Used for:
- Pipes.
- Reservoirs.
- Mixing chambers.
- Liquid containers.

Appearance:
- Transparent surfaces.
- Subtle refraction.
- Tinted edges.
- Visible internal liquid.

### Brass and Copper

Used for:
- Pipe connections.
- Valves.
- Mechanical handles.
- Decorative details.

Appearance:
- Warm metallic reflections.
- Slightly aged surface.
- Carefully controlled metallic highlights.

## 6.3 Color Palette

Primary colors:

- Cyan: #27DDE0
- Magenta: #E84DAB
- Yellow: #F3D64E
- Green: #79D58B
- Red: #E66B62
- Blue: #638DE8
- Violet: #A68AE9

Environment colors:

- Porcelain White: #F0EDE5
- Warm Cream: #E6DCC9
- Muted Blue: #B9D4DE
- Soft Lavender: #C9C1D9
- Brass: #B68A50

Colors must remain distinguishable for players with color-vision deficiencies. Use symbols, patterns and labels as secondary identifiers.

## 6.4 Camera

The game uses a fixed isometric camera.

Characteristics:

- Three-quarter viewing angle.
- Orthographic projection as the initial default.
- Entire puzzle visible on screen.
- Minimal camera movement.
- Smooth transitions between levels.

The camera must prioritize readability over cinematic effects.

On smaller screens, the level should automatically scale to fit.

## 6.5 Lighting

Use soft global illumination where practical.

The visual atmosphere should feature:

- Warm environmental lighting.
- Soft shadows.
- Controlled reflections.
- Gentle bloom.
- Subtle ambient occlusion.

Avoid excessive post-processing that reduces clarity or mobile performance.

---

# 7. User Interface and User Experience

## 7.1 Main Menu

The main menu contains:

- Play.
- World Selection.
- Settings.
- Daily Challenge.
- Store.

The background displays a miniature glass-and-porcelain environment with animated colored liquid flowing through pipes.

## 7.2 Level Selection

Levels are displayed as miniature circular nodes along a winding path.

Each node displays:

- Level number.
- Completion status.
- Earned stars.
- Locked or unlocked state.

Worlds are visually separated.

## 7.3 In-Game Interface

The gameplay screen contains:

**Top Section**
- Back button.
- Level number.
- Pause button.

**Main Section**
- Isometric puzzle environment.
- Liquid sources.
- Pipe construction grid.
- Target destinations.

**Bottom Section**
- Pipe inventory.
- Rotate instruction.
- Reset button.
- Play button.
- Hint button.

The interface should be unobtrusive and must not cover important parts of the puzzle.

## 7.4 Player Controls

| Interaction | Action |
|---|---|
| Drag | Place a pipe |
| Tap | Select a pipe |
| Tap selected pipe | Rotate |
| Long press | Pick up or reposition |
| Play | Start simulation |
| Reset | Restart simulation |
| Hint | Reveal a useful next step |

All controls should support comfortable one-handed mobile interaction wherever practical.

## 7.5 Simulation Interface

During simulation:

- Pipe placement is temporarily disabled.
- Liquid flow becomes animated.
- The player can observe the system.
- Successful destinations glow.
- Incorrect destinations display visual feedback.

When the simulation finishes, players can retry or continue.

---

# 8. Audio Design

Audio is an important part of the game's satisfaction.

### Environment Audio

- Gentle ambient music.
- Subtle outdoor sounds.
- Soft mechanical ambience.

### Interaction Audio

- Glass pipe placement.
- Ceramic clicks.
- Brass valve movement.
- Pipe connection confirmation.

### Liquid Audio

- Soft liquid pouring.
- Gentle bubbling.
- Color mixing sounds.
- Reservoir filling.

### Completion Audio

A distinctive musical and environmental sound accompanies the restoration of each level.

Audio should remain relaxing rather than overly energetic.

---

# 9. Technical Architecture

## 9.1 Engine

Unity is the recommended engine.

Initial target:
- Unity 6 LTS or the latest suitable supported LTS release.
- URP (Universal Render Pipeline).
- Android.
- C#.

Use URP for performance and control over mobile lighting and rendering.

## 9.2 Core Systems

The project should be divided into independent systems.

### A. Level Manager

Responsibilities:
- Load levels.
- Track objectives.
- Track completion.
- Manage progression.
- Award stars.
- Handle level transitions.

### B. Grid System

Responsibilities:
- Maintain the puzzle grid.
- Handle snapping.
- Validate placements.
- Track occupied cells.
- Support rotations.

### C. Pipe System

Each pipe is a configurable component.

Properties:
- Component type.
- Rotation.
- Input connection points.
- Output connection points.
- Supported liquid types.
- Capacity.

Use a connection-mask system to identify valid directions.

For example:

- North = 1
- East = 2
- South = 4
- West = 8

A straight horizontal pipe has East and West connections.

A corner pipe has two perpendicular connections.

### D. Flow Simulation System

The simulation should be graph-based rather than relying on full fluid physics.

Each component is a node.

Connections represent edges.

When the player presses Play:

1. Read the current pipe arrangement.
2. Construct the connection graph.
3. Validate connections.
4. Calculate liquid routes.
5. Distribute available quantities.
6. Process mixing operations.
7. Evaluate destination requirements.
8. Generate a sequence of liquid animation events.
9. Play the simulation.

The visual liquid animation should be separated from the puzzle logic.

This ensures that visual effects cannot change puzzle outcomes.

### E. Color Mixing System

A centralized recipe database manages valid mixing operations.

Each recipe defines:
- Input colors.
- Input quantities.
- Output color.
- Output quantity.
- Mixing duration.

Use ScriptableObjects to configure recipes.

### F. Save System

Save:
- Unlocked levels.
- Completed levels.
- Best star rating.
- Player currency.
- Settings.
- Daily challenge progress.

Use local persistent storage initially.

Design the system so cloud saving can be introduced later.

### G. UI Manager

Handles:
- Main menu.
- Level selection.
- Gameplay HUD.
- Pause menu.
- Victory screen.
- Failure screen.
- Store.
- Settings.

### H. Audio Manager

Handles:
- Music.
- Sound effects.
- Volume controls.
- Audio transitions.

## 9.3 Level Data Architecture

Levels should be data-driven.

Use ScriptableObjects or JSON-based level definitions.

Each level definition should contain:

- Grid dimensions.
- Initial pipe positions.
- Available pipe inventory.
- Liquid source definitions.
- Destination requirements.
- Mixing recipes.
- Move limits.
- Star thresholds.
- Visual environment reference.

This makes it possible to create many levels without writing custom gameplay code for each one.

## 9.4 Performance Strategy

Target:
- Stable 60 FPS on capable devices.
- A scalable 30 FPS fallback.
- Minimal loading times.
- Low memory usage.

Optimization priorities:

- Object pooling for particles.
- Shared materials.
- GPU instancing where suitable.
- Lightweight shaders.
- Limited transparent overdraw.
- Simplified glass materials.
- Efficient liquid animations.
- Level-based asset loading.

Avoid expensive real-time refraction and unrestricted fluid simulation.

---

# 10. Monetization Strategy

Colorfall will be free to download.

Advertisements should be optional or appear at carefully selected transitions.

## 10.1 Rewarded Advertisements

Recommended placements:

**Hint Advertisement**

Players can watch an advertisement to receive a hint.

**Bonus Reward Advertisement**

Players can watch an advertisement to receive additional coins after completing a level.

**Extra Hint Advertisement**

Players can watch an advertisement to receive an additional hint.

Rewarded advertisements should never be required to complete a level.

## 10.2 Interstitial Advertisements

Display interstitial ads:
- After a group of completed levels.
- At suitable transitions between gameplay sessions.

Suggested initial frequency:
- One interstitial after approximately four completed levels.
- Never display an interstitial during active gameplay.
- Avoid showing one immediately after a rewarded advertisement.
- Apply frequency limits and monitor player retention.

## 10.3 In-App Purchases

Potential purchases:

| Item | Monetization |
|---|---|
| Remove Ads | One-time purchase |
| Premium Themes | One-time purchase |
| Coin Packs | Optional purchase |
| Special Visual Effects | Optional purchase |
| Premium Level Packs | Optional purchase |

Do not sell gameplay advantages that make puzzles easier by default.

## 10.4 Advertising SDK

Recommended initial integration:
- Google AdMob.
- Rewarded ads.
- Interstitial ads.
- Consent management where required.

Configure test advertisements during development.

Implement advertising through a centralized Ads Manager so gameplay code does not depend directly on the advertising SDK.

---

# 11. MVP Scope

The first release should focus on a polished core experience rather than a large quantity of unfinished features.

## Initial Release

| Feature | Scope |
|---|---|
| Platform | Android |
| Game mode | Single-player |
| Worlds | 2 |
| Levels | 40 |
| Pipe components | 6 |
| Liquid colors | 6 |
| Mixing system | Basic recipes |
| Camera | Fixed isometric |
| Graphics | Luminous Ceramic |
| Star system | 3 stars |
| Save system | Local |
| Ads | AdMob |
| Audio | Music and SFX |
| Tutorials | Interactive |

## Features to Exclude From MVP

- Multiplayer.
- Online leaderboards.
- User-generated levels.
- Complex fluid simulation.
- Procedural level generation.
- Advanced cloud progression.
- Daily events.
- Competitive modes.

These can be considered after the core game is validated.

---

# 12. Production Roadmap

## Phase 1: Core Prototype

Build:
- Isometric camera.
- Grid placement.
- Pipe rotation.
- Pipe connections.
- Basic liquid sources.
- Destination detection.
- Play and reset.

**Deliverable:** A playable prototype with 5 test puzzles.

## Phase 2: Puzzle Systems

Build:
- Splitters.
- Mixing Chambers.
- Reservoirs.
- Color recipes.
- Quantity management.
- Star calculations.
- Level configuration system.

**Deliverable:** A complete reusable puzzle framework.

## Phase 3: Art and Presentation

Build:
- Porcelain environment assets.
- Glass pipes.
- Liquid shaders.
- Brass components.
- Particles.
- Lighting.
- Environmental animations.

**Deliverable:** One visually polished playable world.

## Phase 4: Content Production

Build:
- 40 levels.
- 2 environments.
- Tutorials.
- Level progression.
- Rewards.
- Menus.

**Deliverable:** Full MVP content.

## Phase 5: Monetization and Release

Build:
- AdMob integration.
- Rewarded advertisements.
- Interstitial advertisements.
- Store interface.
- Settings.
- Android optimization.
- Google Play release preparation.

**Deliverable:** Release candidate.

---

# 13. Quality Standards

Before release, verify:

- Every level has at least one valid solution.
- All intended pipe connections work.
- Color mixing is deterministic.
- Liquid quantities are calculated correctly.
- Players can reset without losing progression.
- No level can become permanently blocked.
- The interface works on different screen sizes.
- Performance remains stable on target Android devices.
- Ads never interrupt active puzzle simulation.
- Progress is saved correctly.
- Accessibility options are available for color identification.

Every level should be tested automatically using the same simulation logic used during gameplay.

---

# 14. Future Expansion

After launch, Colorfall can expand through content updates.

Potential additions:

**New Worlds**
- Frozen Observatory.
- The Sunken Laboratory.
- The Celestial Factory.
- The Amber Desert.

**New Mechanics**
- Timed gates.
- Pressure systems.
- Moving pipes.
- Directional pumps.
- Color-sensitive switches.
- Multi-stage reservoirs.

**Additional Modes**
- Daily Puzzle.
- Challenge Mode.
- Limited-Move Mode.
- Endless Flow Experiments.

These additions should be introduced only after the initial gameplay loop demonstrates good player retention.

---

# 15. Final Product Vision

Colorfall should not feel like another generic pipe puzzle.

It should feel like interacting with a beautiful miniature machine.

The player should enjoy three things equally:

1. Solving the puzzle.
2. Watching the colored liquid flow through the glass machinery.
3. Seeing the environment transform after a successful solution.

The signature moment of Colorfall is the moment when the final drop reaches its destination and an entire miniature world comes alive.

**COLORFALL — Connect the flow. Create the color. Restore the world.**
