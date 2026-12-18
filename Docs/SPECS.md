# Block Escape — Game Specification

**Status:** Draft — gameplay rules established; implementation pending  
**Engine:** Unity 6  
**Language:** C#  
**Reference:** Block Out! Color Sort Puzzle — Grand Games

---

## 1. Objective

Recreate the core playable experience of the reference game, including fundamental puzzle mechanics, timer-based gameplay, level progression, and win/lose conditions.

The implementation must be independently developed. Original game assets and source code must not be reused.

The goal is to deliver five increasingly difficult, playable levels inspired by observed reference gameplay. Exact replication of every original level or unobserved mechanic is not required.

## 2. Scope

### 2.1 Required features

- Interactive puzzle gameplay.
- Free-form block dragging with collision constraints.
- Grid-based block positioning and snapping.
- Correct collision and obstruction behavior.
- Multiple exit configurations.
- Color-matching exit interactions.
- Two-layer blocks.
- Locked blocks and exits.
- Shutters and hidden board regions.
- Static inner boundaries.
- Timer-based gameplay.
- Three consumable types (deferred).
- Two pre-level booster types (deferred).
- Persistent consumable and booster inventories (deferred).
- Win and lose conditions.
- Five increasingly difficult levels.
- Replay functionality.
- Main menu and level selection (§3.15).
- Data-driven level definitions.
- Public playable build.
- Public source repository.

### 2.2 Scope policy

Implement verified reference mechanics and use observed gameplay as the design baseline.

Exact replication of the original game's complete content is unnecessary. Five levels should demonstrate the established mechanics and progressively increase puzzle complexity.

Unverified mechanics are not required.

## 3. Gameplay Rules

### 3.1 Board

- Board consists of discrete spatial tiles.
- Blocks occupy spatial positions on the board.
- Blocks may have non-rectangular shapes.
- Board boundaries constrain block movement.
- Board configuration is defined through level data.
- The board's outer outline may be non-rectangular.
- Board may contain static inner boundaries that occupy tiles.
- Inner boundaries cannot be interacted with or moved.
- Inner boundaries obstruct block movement like other solid objects.

### 3.2 Blocks

- Blocks have identifiable properties, including color.
- Blocks occupy board positions.
- Blocks may have different shapes and dimensions.
- Most blocks are rectangular, but non-rectangular shapes are supported.
- Blocks interact with other blocks, boundaries, and exits according to gameplay rules.
- Blocks cannot rotate.
- A block's body is slightly smaller than the tiles it occupies (about 90% per tile side), leaving a little wiggle room while dragging. It still occupies and snaps to whole tiles.
- A dragged block's body collides with walls at the tile edge and with other blocks' bodies, so blocks pushed together touch. A gap between two blocks therefore has twice the wiggle room of a gap between walls. Design choice: what is drawn is what collides.

### 3.3 Movement

**Movement model: Free-form dragging with collision constraints and grid snapping on release.**

- Player selects and drags a block.
- Only one block can be dragged at a time.
- Block follows dragging input without being restricted to discrete grid movement.
- Movement is constrained by collisions and physical obstruction.
- Blocks cannot overlap other solid objects.
- Blocks can slide along other objects when dragging direction permits it.
- Each axis moves toward the drag position on its own, whether or not the drag is moving: a block blocked on one axis slides on the other at full speed (no friction), and turns toward the drag position at the first opening it reaches. It stops only when neither axis can move closer.
- The block follows the drag position along that path at a limited speed (tuned in Unity), so it visibly slides around corners instead of jumping to the end of its path in one frame. Where both axes are free it heads along the straight line to the drag position. Design choice.
- When a block could move on both axes from where it starts, it takes the axis closer to the drag direction first. Mid-slide, it still turns at the first opening.
- Movement can occur in any direction.
- Blocks cannot rotate.
- When dragging ends, block snaps to its nearest valid grid position.
- Collision constraints ensure a valid snapping position is available.
- Invalid movement must not corrupt game state.

### 3.4 Exits

- Exits define valid block destinations.
- Exit compatibility requires matching block and exit colors.
- Multiple exits of the same color may exist in one level.
- Exits may have different orientations and lengths.
- An exit is represented as a one-dimensional opening along the board boundary.
- Exit orientation determines the available direction through which blocks can leave the puzzle.
- A block can enter an exit by overlapping it slightly.
- Contact with any part of an exit can initiate the exit interaction, provided the block can physically pass through.
- Partial obstruction prevents a block from exiting when its shape cannot pass through the available opening.
- Successful exit interaction triggers an exit animation.
- Exit animation cannot be interrupted.
- The block disappears after completing the exit animation.
- Its occupied space becomes available after removal.

Exit interaction rules (implementation reading of the rules above):

- Verified against the reference: a block enters an exit when it is dragged into the opening (during the drag, not on release): its body pokes slightly past the board edge. The drag ends and the exit animation starts. A block resting flush against an exit without being pushed in does not exit.
- A block passes when its body fits the opening with the same wiggle room as any gap (§3.2), and its whole shape can slide straight out: every board tile its cells pass over is free, and every cell crosses the board edge within the opening. A block wider than the opening, or with any part blocked on the way out, is stopped like a wall.
- Verified against the reference (QOL): a block pushed against the board edge towards a matching exit, less than half a tile beside a spot it can leave from (its nearest tile lies along the exit's tiles and its way out is clear), snaps onto that spot and exits. Only while pushed in: a block resting there does not exit.
- An exit of another color acts as a wall.
- During the exit animation the block still occupies its tiles and cannot be picked up.
- Design choice, not observed in the reference: a block leaves through one exit; adjacent exits of the same color do not combine into a wider opening. A level that needs a wider opening uses one longer exit.

Exit capacity should follow the chosen level design. No additional capacity mechanics are required.

### 3.5 Layered Blocks

**Two-layer blocks with distinct outer and inner colors.**

- A layered block has an outer color and an inner color.
- The outer layer determines initial exit compatibility.
- Sending the block through an exit matching its outer color removes the outer layer.
- The block remains in its current position after removing the outer layer.
- The remaining block becomes a normal block with its inner color.
- Player must select the resulting block again to continue moving it.
- Removing an outer layer counts as one freed unit for progression requirements.
- Layer removal does not remove the remaining block from the board.
- Blocks have at most two layers.

Layer removal rules (implementation reading of the rules above):

- The outer layer enters an exit exactly like a block (§3.4): the drag ends and the layer plays the exit animation, sliding out through the exit, while the inner block stays flush against it. Until the layer is out, the block cannot be picked up and the timer keeps running.
- Once the layer is out, the block is a normal block of the inner color on the same tiles; an exit of the old outer color now acts as a wall for it.
- The inner and outer colors must differ, and each must have an exit (level validation).

### 3.6 Locks

**Locks use freed-unit count as their unlocking condition.**

Observed locked objects:

- Locked blocks.
- Locked exits.

Rules:

- Locked objects require a specified number of freed units before becoming available.
- Locked blocks cannot move.
- Locked blocks do not expose their underlying color.
- Locked blocks are visually covered by a protective layer.
- Locked exits cannot be used.
- Unlocking is permanent within the current level.
- Removing a layer from a layered block contributes one freed unit.
- Removing a complete block contributes one freed unit.
- No other unlocking conditions are required.

Lock rules (implementation reading of the rules above):

- A lock's number is the freed-unit count (§3.11) it opens at; the count only grows, so an opened lock stays open. A lock of 0 means not locked.
- A locked block stays parked: it covers its tiles and obstructs other blocks like any parked block. Picking it up does nothing and does not start the timer.
- A locked exit acts as a wall for every block, including the snap of a block pushed beside it (§3.4).
- Each lock shows how many more units it needs. A locked block or exit is drawn under a gray cover that hides its colors, a block's inner layer included. Once it opens, the cover fades out, so the piece turns from gray to its own color.
- Level validation: a lock cannot be negative; every locked block must be able to unlock: taken in order of their locks, each block's lock cannot exceed the units freed by the blocks that unlock before it; an exit's lock must be below the level's total units, or nothing is left to leave through it. This is not a solvability check.

### 3.7 Shutters

**Shutters conceal board regions and reveal them after progression requirements are met.**

- Shutters cover areas containing hidden blocks.
- Covered regions cannot be interacted with.
- Covered regions obstruct block movement like other solid objects until the shutter opens.
- Hidden blocks cannot be interacted with while their region remains covered.
- Shutters open after a specified number of freed units.
- Opening a shutter permanently reveals its covered region for the remainder of the level.
- Revealed blocks and board areas become interactive.
- Multiple shutters may exist in one level.
- Shutters use freed-unit progression requirements.

Shutter positions and unlocking thresholds must be configurable through level data.

Shutter rules (implementation reading of the rules above):

- A shutter covers a set of playable tiles and opens at a freed-unit count (§3.11), at least 1; the count only grows, so an opened shutter stays open.
- While closed, its tiles obstruct blocks like walls, including a block's way out through an exit. The blocks under it cannot be picked up (picking one up does nothing and does not start the timer) and are not drawn; a press on the shutter picks up nothing, not even the block whose front it covers.
- A closed shutter is drawn as dense fog over its tiles, slowly drifting, showing how many more units it needs. Once it opens, the fog clears, revealing the tiles and blocks under it. Fog is a presentation choice for the shutter's cover, not observed.
- A block under a shutter may also be locked (§3.6): it moves once both have opened.
- Level validation: a shutter covers only playable tiles and no other shutter's; a block lies wholly under one shutter or under none; a shutter opens below the level's total units; the lock check of §3.6 takes a hidden block's lock as at least its shutter's. This is not a solvability check.

### 3.8 Timer

**Timer is part of core gameplay.**

Requirements:

- Track remaining time.
- Display remaining time to the player.
- Timer starts when the player makes the first move.
- Timer does not run before the first move.
- Timer pauses while menus are open. There is no in-level menu (§3.15): the result panel opens only in a terminal state, where the timer has already stopped, and leaving for the menu ends the attempt, so in practice nothing pauses the timer.
- Timer continues during gameplay animations, including exit animations.
- Trigger timeout behavior when time expires.
- Integrate timeout with game state transitions.
- Restore initial timer value on level restart.

Observed duration ranges:

- Normal levels: approximately 1–2 minutes.
- Hard levels: approximately 2–3 minutes.

Exact duration must be configurable through level data.

Timer rules (implementation reading of the rules above):

- Verified against the reference: the first move is picking up a block. The timer starts then, even if the block does not move. A pick-up that is refused (no block, or a block that cannot move) does not start it.
- Design choice, not observed in the reference: once no block is left in play (every block is exiting or removed), the timer stops. The level is won when the last exit animation finishes, so it cannot be lost during that animation.

### 3.9 Consumables (deferred)

**Three consumable types are required.**

| Consumable | Effect | Activation |
|---|---|---|
| Freeze Time | Freezes timer for 30 seconds | Manual activation |
| Eliminate Block | Removes a selected block | Player taps target block |
| Eliminate Color | Removes a block of selected color | Player taps a block of desired color |

Rules:

- Consumables can be activated at any time during a level.
- Consumables can be used repeatedly while inventory remains available.
- Initial inventory is three of each consumable type.
- Consumable inventory persists across levels.
- Used consumables are not restored after losing or restarting a level.
- Freeze Time pauses the timer for 30 seconds.
- Eliminate Block removes the selected block.
- Eliminate Color removes the selected block corresponding to the tapped color.
- Consumable effects must update progression requirements where applicable.

### 3.10 Boosters (deferred)

**Two booster types are required. Boosters are selected before entering a level and assigned to blocks at level start.**

| Booster | Effect |
|---|---|
| Add Time | Adds 10 seconds when the boosted block is freed |
| Destroy Nearby Block | Destroys the block closest to the boosted block when the boosted block is freed |

Rules:

- Boosters are selected before entering a level.
- Each booster type can be selected at most once per level.
- Both booster types can be selected for the same level.
- Each selected booster is assigned to one randomly selected block.
- Different booster types cannot share the same recipient block.
- Each block can receive at most one booster.
- Players cannot see booster assignments before entering the level.
- Booster assignments and effects are revealed at the start of the level.
- A booster is consumed when used.
- Booster inventory persists across levels.
- Boosters are consumed regardless of whether the player wins, loses, or retries the level.
- Boosters are distinct from manually activated consumables.

### 3.11 Progression Counter

**Freed units track progression requirements.**

A freed unit is registered when:

- A normal block is successfully removed.
- An outer layer of a layered block is successfully removed.

Freed units contribute to:

- Locked block unlocking.
- Locked exit unlocking.
- Shutter opening.

Progression counter must update consistently across all relevant gameplay events.

A remaining block after layer removal is still part of the puzzle and must eventually be removed to satisfy the win condition.

Counting rule (implementation reading of the rules above): a unit is freed when the block or layer is out, at the end of its exit animation, not when it enters the exit. A layered block frees two units in total: its outer layer, then the remaining block.

### 3.12 Win Condition

Player wins when all remaining blocks have been removed from the board.

- Normal blocks must be successfully removed.
- Layered blocks must have both layers removed and their remaining block successfully exited.
- Removing an outer layer alone does not complete the level.

### 3.13 Lose Condition

Player loses when the timer expires.

- Timeout triggers the lose state.
- Gameplay actions must be restricted after entering a terminal state.
- Restart allows the player to attempt the level again.

No additional lose conditions are required.

Terminal state rules (implementation reading of the rules above):

- A block being dragged when time runs out is dropped where it is, snapped to the nearest tile like a release, and the drag ends.
- In a terminal state no block can be picked up and the timer no longer changes. An exit animation already playing when the level is lost may still finish; the block is removed, and the level stays lost.

### 3.14 Replay and Restart

Restart restores the initial level state:

- Block positions.
- Block properties and colors.
- Layered block states.
- Exit states.
- Lock states.
- Shutter states.
- Hidden board regions.
- Remaining time.
- Timer activation state.
- Level-specific gameplay state.

Inventory behavior:

- Consumable and booster inventories persist across levels.
- Used consumables are not restored by restarting.
- Used boosters are not restored by restarting.
- Selected boosters are consumed according to their usage rules.
- Unused inventory remains available.

### 3.15 Menus and Level Flow

Menu flow is an implementation choice for this recreation, not observed.

- **Main menu:** the game opens on it; it leads to level selection.
- **Level selection:** one entry per level, in level order. A locked level is shown but cannot be started.
- **Unlocking:** level 1 is always unlocked. Winning a level unlocks the next one. Unlocks last for the current launch only: nothing is saved, so every launch starts with only level 1 unlocked.
- **In a level:** no pause menu. A corner shows two buttons: Restart (§3.14) and Levels (back to level selection; the attempt is dropped).
- **Result panel** (win or lose): Restart, Level selection, and Next level. Next level appears only when a next level exists and is unlocked, whether by the win just now or by an earlier win in this launch (so it can appear after a loss too).
- The level order comes from data, so adding a level stays a data-only change (§5.3).

## 4. Level Design

Five playable levels are required.

| Level | Difficulty | New concept | Design objective | How the level uses it | Time |
|---|---|---|---|---|---|
| 1 | Very easy | Normal blocks and exits | Introduce basic movement and objectives | A block stands in the way out of another, so order matters; one block slides around a corner to its exit. | 130 s |
| 2 | Easy | Locked exits (with the progression counter) | Reinforce fundamental rules | Four blue blocks sit at their own exit, locked until both red blocks are out, and in the red blocks' way: they must make room, past an inner wall. | 120 s |
| 3 | Medium | Locked blocks | Introduce additional constraints | A locked block covers another color's exit; once the first unit opens it, it is in the way and must step aside, since its own exit opens last. A second locked block waits for the rest. | 110 s |
| 4 | Hard | Layered blocks | Combine multiple constraints | Only one exit is open at the start, so the first units come from peeling layers; each peel changes a block's color in place, and locked exits open one color at a time. | 100 s |
| 5 | Very hard | Shutters | Require mastery of core mechanics | Fog hides a corner holding a layered block and two locked ones, and covers half of an exit, so the first blocks must leave one row at a time past others; it combines locks and layers. | 90 s |

The level assets are `Assets/Data/Levels/Level01`–`Level05`. Each was solved by hand in Play mode. Time limits shrink as the levels get harder: less time is one of the difficulty dimensions below. Design choice: the reference gives hard levels more time (§3.8).

Each level introduces exactly one new concept, and later levels may reuse the concepts of earlier ones. Non-rectangular blocks and static inner boundaries are layout features, not concepts: any level may use them.

Difficulty must increase through meaningful puzzle complexity.

Possible difficulty dimensions:

- Number of blocks.
- Board dimensions.
- Block shapes and arrangements.
- Number, orientation, and placement of exits.
- Static inner boundaries.
- Obstructions.
- Layered blocks.
- Locked blocks and exits.
- Shutters and hidden regions.
- Interaction dependencies.
- Available time.

These are design options, not mandatory mechanics for every level.

Level progression should introduce mechanics progressively rather than introducing every mechanic simultaneously.

## 5. Technical Requirements

### 5.1 Engine

Unity 6 with C#.

### 5.2 Architecture

Separate gameplay rules from Unity presentation.

Core gameplay logic should be testable without depending on:

- MonoBehaviour lifecycle.
- GameObjects.
- Transforms.
- Rendering.
- Input devices.
- Animation playback.

Unity handles presentation, input, physics integration where appropriate, and scene lifecycle.

Core gameplay simulation owns authoritative game state and rule validation.

### 5.3 Data-driven Levels

Level definitions must be separate from gameplay logic.

Level data should define:

- Board dimensions and configuration.
- Block positions and shapes.
- Block colors and layers.
- Exit positions, orientations, lengths, and colors.
- Static inner boundaries.
- Lock conditions.
- Shutter positions and unlocking thresholds.
- Initial timer duration.
- Other level-specific parameters.

New levels should be addable without modifying core rule implementations.

### 5.4 Deterministic Simulation

Given identical initial state and identical valid actions, gameplay simulation should produce identical results.

- Timer behavior must have explicitly controlled time advancement.
- Random booster assignment must use a controlled random source if deterministic reproduction is required.
- Gameplay state transitions must not depend on rendering frame rate.
- Collision and snapping results must be reproducible for equivalent inputs.

### 5.5 State Integrity

- Invalid actions must not corrupt state.
- State transitions must be consistent.
- Restart must restore the appropriate initial level state.
- Terminal states must prevent inappropriate gameplay actions.
- Blocks must not occupy overlapping invalid positions.
- Exit interactions must respect collision and obstruction rules.
- Progression counters must update consistently when blocks or layers are freed.
- Locked objects and shutters must respond correctly to progression changes.
- Inventory consumption must be consistent across level transitions and retries.

### 5.6 Testing

Test core gameplay independently of presentation.

Required test areas:

- Block selection and movement validation.
- Free-form dragging constraints.
- Collision and obstruction.
- Grid snapping.
- Non-rectangular block movement.
- Exit compatibility.
- Exit obstruction and removal.
- Exit animation completion.
- Layer removal and color transition.
- Freed-unit progression counting.
- Lock conditions.
- Shutter unlocking and revelation.
- Timer activation.
- Timer pausing in menus (no in-level menu, §3.15: nothing to test beyond the core pause flag).
- Level unlocking (§3.15).
- Timer advancement during animations.
- Timer expiration.
- Freeze Time effect.
- Eliminate Block effect.
- Eliminate Color effect.
- Booster assignment and consumption.
- Add Time effect.
- Destroy Nearby Block effect.
- Win/lose conditions.
- Restart restoration.
- Persistent inventory behavior.
- Deterministic simulation.

## 6. Acceptance Criteria

- [ ] Unity 6 project builds successfully.
- [ ] Five playable levels.
- [ ] Increasing difficulty from level 1 to level 5.
- [ ] Free-form block dragging.
- [ ] Collision-aware movement.
- [ ] Grid snapping on release.
- [ ] Non-rotating blocks.
- [ ] Support for non-rectangular blocks.
- [ ] Static inner boundaries work correctly.
- [ ] Exit interactions match defined rules.
- [ ] Multiple exits with different orientations and lengths are supported.
- [ ] Color matching works correctly.
- [ ] Layered blocks work correctly.
- [ ] Layer removal contributes to progression requirements.
- [ ] Locked blocks and exits unlock correctly.
- [ ] Shutters reveal hidden areas correctly.
- [ ] Timer starts on first move.
- [ ] Timer pauses in menus (no in-level menu, §3.15).
- [ ] Main menu, level selection and level unlocking work as in §3.15.
- [ ] Timer continues during animations.
- [ ] Timer functions correctly.
- [ ] Freeze Time consumable works for 30 seconds.
- [ ] Eliminate Block consumable works.
- [ ] Eliminate Color consumable works.
- [ ] Add Time booster adds 10 seconds.
- [ ] Destroy Nearby Block booster works.
- [ ] Boosters are assigned and consumed correctly.
- [ ] Consumable and booster inventories persist across levels.
- [ ] Win condition works.
- [ ] Lose condition works.
- [ ] Replay restores initial level state according to inventory rules.
- [ ] Level data is separated from gameplay code.
- [ ] Core gameplay logic is independently testable.
- [ ] Public build works.
- [ ] Public repository is available.
- [ ] README answers all four assignment questions.
- [ ] AI log contains 5–15 lines.

## 7. Out of Scope

- Monetization.
- Advertisements.
- Online services.
- User accounts.
- Original proprietary assets.
- Unobserved advanced mechanics.
- Puzzle generation.
- Sophisticated automated solvers.
- Additional consumable types.
- Additional booster types.
- Additional lose conditions.
- Unnecessary visual polish.
- Saving progress between launches (§3.15).
- Pause menu (§3.15).

## 8. Design Constraints

The implementation does not need to reproduce every detail of the original game.

The five levels should be designed around verified mechanics and observed gameplay patterns.

The following values must be configurable through level data:

- Board dimensions.
- Block configurations.
- Exit configurations.
- Lock thresholds.
- Shutter thresholds.
- Initial timer duration.

Inventory quantities and consumable/booster effects should be configurable through game configuration rather than hardcoded into individual levels.

The implementation should prioritize correct gameplay, reliable state transitions, deterministic core logic, and maintainable level configuration over visual fidelity.

---

**Document status:** Draft — gameplay rules established; implementation pending.
