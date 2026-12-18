# Block Escape — Development Plan

**Status:** Draft  
**Engine:** Unity 6  
**Language:** C#

## 1. Development Strategy

Prioritize gameplay correctness over presentation.

Separate core gameplay simulation from Unity-specific systems.

Implement one complete playable level before expanding to five levels.

Use verified reference behavior and SPECS.md as the source of truth.

Implement mechanics incrementally, validating each system before introducing dependent systems.

Prefer simple, maintainable architecture over unnecessary abstractions.

## 2. Architecture

### 2.1 Core Gameplay

Plain C# gameplay implementation.

Responsibilities:
- Board representation and spatial occupancy.
- Block state, shape, color, and layers.
- Exit state and compatibility.
- Static boundaries and collision constraints.
- Movement validation and grid snapping.
- Freed-unit progression tracking.
- Lock and shutter conditions.
- Timer state and advancement.
- Consumable effects.
- Booster assignment and effects.
- Win/lose evaluation.
- Level initialization and state restoration.
- Inventory state and consumption.

Core gameplay logic must not depend on Unity-specific presentation systems.

### 2.2 Unity Presentation

Responsibilities:
- Board rendering.
- Block visualization.
- Exit visualization.
- Static boundary visualization.
- Shutter and lock visualization.
- Player input and block dragging.
- Collision-aware movement presentation.
- Grid snapping presentation.
- Movement and exit animations.
- Layer removal animations.
- Timer UI.
- Consumable UI and targeting.
- Booster selection UI.
- Win/lose screens.
- Main menu and level selection.
- Level progression.
- Replay controls.

Presentation must not independently implement gameplay rules.

### 2.3 Level Data

Use Unity-compatible data assets for level configuration.

Levels are ScriptableObject assets in the Unity layer. Each asset converts to a plain C# level definition owned by the core, so the core and its tests never depend on Unity types. The core validates a level definition when it loads it. The board tile layout and block shapes are written as text grid rows, so levels can be edited in the default Inspector; a custom level editor may replace this once the level data shape is stable (M4). Each color is its own asset holding its display color; level assets reference color assets rather than naming them, so a color cannot be mistyped and renaming one does not break levels. On conversion each color asset becomes a plain color id, and the core compares colors by id only.

Responsibilities:
- Board tile layout (which tiles are playable).
- Initial block positions and shapes.
- Block colors and layers.
- Exit positions, orientations, lengths, and colors.
- Static inner boundaries.
- Lock conditions.
- Shutter positions and unlocking thresholds.
- Initial timer duration.
- Other level-specific parameters.

New levels should be addable without modifying core gameplay implementations.

### 2.4 Game Configuration and Inventory

Separate persistent game configuration and inventory from individual level definitions.

Responsibilities:
- Initial consumable quantities.
- Consumable effect parameters.
- Booster effect parameters.
- Available booster types.
- Persistent consumable inventory.
- Persistent booster inventory.
- Booster selection before entering a level.

Inventory must persist across level transitions and retries according to SPECS.md.

### 2.5 Testing

Use Unity Test Framework.

Keep core simulation tests independent of scene rendering.

Test gameplay rules, state transitions, and interactions independently of presentation.

## 3. Implementation Milestones

### M0 — Reference Research and Specification

- [x] Inspect reference gameplay.
- [x] Document board representation.
- [x] Verify free-form dragging behavior.
- [x] Verify collision and obstruction behavior.
- [x] Verify grid snapping on release.
- [x] Verify exit interactions.
- [x] Verify layered block behavior.
- [x] Verify lock conditions.
- [x] Verify shutter behavior.
- [x] Verify timer activation and pausing.
- [x] Verify consumable and booster behavior.
- [x] Verify win/lose conditions.
- [x] Update SPECS.md.

**Deliverable:** Gameplay specification based on observed behavior.

### M1 — Core Simulation

- [x] Define board representation as a set of playable tiles, with per-tile spatial occupancy.
- [x] Define block model: single-layer, colored, occupying a set of cells (M1 levels use rectangular blocks).
- [x] Define exit model: an opening along a straight run of board-edge tile sides.
- [x] Define the board boundary as the edges between playable and non-playable tiles (M1 levels use rectangular boards).
- [x] Implement block movement validation.
- [x] Implement collision and obstruction handling.
- [x] Implement grid snapping.
- [x] Implement exit compatibility and removal.
- [x] Implement timer state and advancement.
- [x] Implement win/lose evaluation.
- [x] Implement level initialization and state reset.
- [x] Write automated tests.

**Deliverable:** Testable C# gameplay simulation supporting fundamental puzzle mechanics.

### M2 — Minimal Playable Prototype

- [x] Create Unity project structure.
- [x] Create board visualization.
- [x] Render blocks, exits, and boundaries.
- [x] Implement block selection and dragging.
- [x] Connect dragging to core movement validation.
- [x] Implement collision-aware movement presentation.
- [x] Implement grid snapping on release.
- [x] Polish drag feel: keep the grab offset, ease the view toward the core position (turns and release snaps slide instead of popping), highlight the picked-up block and corresponding exit.
- [x] Animate block removal through exits.
- [x] Implement timer UI.
- [x] Implement first-move timer activation.
- [x] Implement win/lose UI.
- [x] Implement restart.

**Deliverable:** One complete playable level using fundamental gameplay mechanics.

### M3 — Gameplay Systems Expansion

#### 3.1 Advanced Board Mechanics

M1 covers only the fundamental mechanics. Each advanced mechanic below is added completely in one step: its level-data fields, core rules, presentation, and tests.

- [x] Implement non-rectangular blocks: exit passage for shaped blocks, rendering, and dragging.
- [x] Implement static inner boundaries: level data and rendering (core collision already treats them as non-playable tiles).
  - An inner wall is a `#` tile the board closes in; it is drawn as a solid raised piece, while a `#` reaching the outside is a notch in the outline. An exit may open onto an inner wall: a leaving block's own faces are cut at its exit's edge (no shared sprite masks), so its way out over the board past the wall hides nothing else.
- [x] Implement layered block state and layer removal.
  - A level block may name an inner color. The layer leaves like a block (`Exiting`, exit animation); when it is out, `CompleteExit` turns the block into a single-layer block of the inner color in place instead of removing it. Drawn as the outer layer with the inner color in the middle of its top; only the layer slides out.
- [x] Implement freed-unit progression tracking.
  - `Puzzle.FreedUnits` counts one unit each time `CompleteExit` runs: a block removed or an outer layer peeled, once its exit animation ends. Core only: locks and shutters will show what they still need.
- [x] Implement locked blocks and exits.
  - A block or exit in the level data may name the freed units it needs (`RequiredUnits`, 0 = not locked). The core gates them through `CanMove` and `CanExitThrough`, and `Puzzle.UnitsToUnlock` says how many units are still missing. A locked block or exit is drawn under a gray cover showing that number, which fades into the piece's own color once it opens (`LockCover`). Test level `LocksTest`.
- [x] Implement shutters and hidden board regions.
  - A level may list shutters: a text grid of covered tiles at an origin, and the freed units it opens at. While closed (`Puzzle.UnitsToOpen` above 0), its tiles are not open ground for blocks and the blocks under it cannot move (`Puzzle.IsHidden`). Drawn as drifting fog with that number over the tiles, hiding their blocks, which clears once open. Test level `ShuttersTest`.
- [x] Connect locks and shutters to freed-unit progression.
  - Done as part of the two items above: `UnitsToUnlock` and `UnitsToOpen` are read off `FreedUnits` on every query, and the lock covers and fog read them every frame, so nothing caches an opened state.
- [x] Test interactions between progression-dependent systems.
  - `ProgressionInteractionTests`: one unit opening a shutter and locks together, a chain where each unit freed opens the way to the next until the level is won, a revealed block waiting for its locked exit, a shutter or exit opening while a block is held against it, a peeled layer opening what it counts, restart resetting all of it, and a lock that only a block hidden behind it could open, rejected.

#### 3.2 Consumables (deferred)

- [ ] Implement consumable inventory.
- [ ] Implement Freeze Time.
- [ ] Implement Eliminate Block targeting.
- [ ] Implement Eliminate Color targeting.
- [ ] Implement inventory consumption.
- [ ] Implement persistent inventory across levels and retries.

#### 3.3 Boosters (deferred)

- [ ] Implement pre-level booster selection.
- [ ] Implement random booster assignment.
- [ ] Prevent different boosters from sharing a recipient block.
- [ ] Implement Add Time effect.
- [ ] Implement Destroy Nearby Block effect.
- [ ] Implement booster consumption.
- [ ] Implement persistent booster inventory.
- [ ] Validate progression updates caused by booster effects.

#### 3.4 System Integration

- [x] Validate timer behavior during animations.
  - Gameplay animations are view-only, and `LevelController` passes every frame's time to `Puzzle.Advance`, so the timer runs through exit and layer animations, release snaps and lock or fog fades. It stops only once every block is removed or leaving for good, so a layer sliding out can still lose. Tests in `GameStateTests` and `LayeredBlockTests`; checked in Play mode.
- [x] Validate menu timer pausing.
  - No in-level menu (SPECS §3.15): only check that the result panel and leaving for the menu never leave a timer running.
  - Result panel part holds: it opens only in a terminal state, where `Puzzle.Advance` no longer moves the timer. Leaving for the menu drops the attempt: `LevelController.Stop` clears the `Puzzle`, so nothing advances, and the next start is a new `Puzzle` with a full, unstarted timer (checked in Play mode).
- [ ] Validate consumable and booster interactions.
- [x] Validate terminal-state restrictions.
  - Won or lost: no block can be picked up and the timer holds; a block dragged at timeout is dropped and snapped; an exit animation already playing may finish and free its unit, which still opens locks and shutters, but nothing can be picked up and the level stays lost (also for a block left behind by a peeled layer). Tests in `GameStateTests`, `LayeredBlockTests`, `ProgressionInteractionTests`, `DragInputTests`.
- [ ] Validate restart and inventory persistence.
  - Restart part done: a new `Puzzle` restores blocks, layers, locks, shutters, freed units and the timer (restart tests in each mechanic's test class), and `LevelController.Restart` was checked in Play mode after a loss mid exit animation and mid drag (fresh views, result panel hidden, timer full and not started). Inventory part waits for M3.2/M3.3.
- [ ] Test interactions between all gameplay systems.

**Deliverable:** Complete gameplay feature set defined in SPECS.md.

### M4 — Five-Level Content

- [ ] Optionally build a custom Inspector level editor (tile, block and exit painting, live validation) on the existing level asset format.
- [x] Design level 1.
- [x] Design level 2.
- [x] Design level 3.
- [x] Design level 4.
- [x] Design level 5.
- [x] Configure level-specific timer durations.
- [x] Configure locks and shutter thresholds.
- [x] Introduce mechanics progressively.
- [x] Validate level solvability.
  - Each level solved by hand in Play mode (no solver tool).
- [x] Verify increasing difficulty.
- [x] Implement level progression.
  - Level order from data: an ordered level list asset, so a new level is a new level asset added to the list, no code.
  - Session unlocks (SPECS §3.15): level 1 unlocked, a win unlocks the next level, kept in memory only and reset every launch.
  - `LevelList` (`Assets/Data/Levels/Levels.asset`), `LevelUnlocks` (tests in `LevelUnlocksTests`, `LevelListTests`), `GameFlow` records the win.
- [x] Build the main menu.
- [x] Build the level selection screen (locked levels shown, not startable).
  - One button per list entry, made at start from a template, so it follows the list.
- [x] Add the in-level corner buttons: Restart and Levels (back to level selection; no pause menu).
  - In the top bar, which the board is fitted below, so a press on them never reaches a block.
- [x] Extend the result panel: Restart, Level selection, and Next level (only when a next level exists and is unlocked).
- [x] Implement replay.
  - Replay = starting a level again from its initial state: Restart (corner or result panel) or picking any unlocked level, won ones included, in level selection. All go through `LevelController.Restart` (new `Puzzle` from the asset).

**Deliverable:** Five playable levels with increasing difficulty.

### M5 — Validation and Release

- [ ] Run automated tests.
- [ ] Playtest all five levels.
- [ ] Fix gameplay defects.
- [ ] Verify movement and collision behavior.
- [ ] Verify exit and progression behavior.
- [ ] Verify timer and terminal states.
- [ ] Verify consumable and booster behavior.
- [ ] Verify inventory persistence.
- [ ] Verify restart behavior.
- [ ] Verify public build.
- [ ] Publish repository.
- [ ] Write README.
- [ ] Finalize AI-LOG.md.
- [ ] Optionally record one-minute gameplay video.

**Deliverable:** Submission-ready project.

## 4. Testing Strategy

### 4.1 Unit Tests

**Board and Movement**
- Valid movement.
- Invalid movement.
- Collision constraints.
- Sliding along obstacles.
- Board boundaries.
- Grid snapping.
- Non-rectangular block occupancy.

**Blocks and Exits**
- Exit compatibility.
- Exit obstruction.
- Successful block removal.
- Layer removal.
- Inner-color transition.
- Exit animation completion and state transition.

**Progression**
- Freed-unit counting.
- Layer removal progression.
- Locked block unlocking.
- Locked exit unlocking.
- Shutter unlocking.
- Multiple progression thresholds.
- Level unlocking across a launch (SPECS §3.15).

**Timer**
- First-move activation.
- Timer advancement.
- Menu pausing (core pause flag only; no in-level menu, SPECS §3.15).
- Timer advancement during animations.
- Timer expiration.
- Freeze Time effect.
- Add Time booster effect.

**Consumables and Boosters**
- Consumable inventory consumption.
- Eliminate Block targeting.
- Eliminate Color targeting.
- Booster assignment.
- Booster recipient uniqueness.
- Destroy Nearby Block target selection.
- Booster consumption.
- Persistent inventory behavior.

**Game State**
- Win/lose transitions.
- Terminal-state restrictions.
- Restart restoration.
- Deterministic simulation.

### 4.2 Integration Tests

- Movement and exit interaction.
- Layer removal and progression.
- Multiple blocks and obstruction.
- Locks and progression counter.
- Shutters and hidden blocks.
- Timer and game state.
- Consumables and progression.
- Boosters and progression.
- Restart after partial completion.
- Level loading and initialization.
- Inventory persistence across levels.
- Booster consumption after losing or restarting.

### 4.3 Manual Playtesting

Test all five levels.

Check:
- Solvability.
- Unexpected deadlocks.
- Input responsiveness.
- Collision behavior.
- Grid snapping.
- Timer fairness.
- Consumable usability.
- Booster behavior.
- Difficulty progression.
- Visual clarity.

## 5. Documentation

Maintain:

| File | Purpose |
|---|---|
| Docs/SPECS.md | Gameplay requirements and verified rules |
| Docs/PLAN.md | Development milestones and implementation progress |
| Docs/AI-LOG-FULL.md | Working AI usage log, one row per AI task |
| Docs/AI-LOG.md | AI usage, 5–15 lines, shrunk from the working log at M5 |
| README.md | Assignment's four required answers |

Update SPECS.md when gameplay requirements or verified rules change.

Update PLAN.md when implementation progress or development strategy changes.

Keep assumptions and verified observations distinguishable.

## 6. Scope Control

Do not prioritize:
- Puzzle generators.
- Automated solvers.
- Difficulty analyzers.
- Advanced development tooling.
- Unnecessary abstractions.
- Unnecessary visual polish.
- Mechanics outside SPECS.md.

Core playable requirements take priority.

Implement only the two defined booster types and three defined consumable types.

## 7. Definition of Done

- Five playable levels.
- Core gameplay mechanics implemented.
- Timer-based win/lose loop.
- Consumables and boosters functional.
- Persistent inventory behavior.
- Replay functionality.
- Increasing level difficulty.
- Data-driven level configuration.
- Automated core tests.
- Public playable build.
- Public source repository.
- Complete README and AI log.
