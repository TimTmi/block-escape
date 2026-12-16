# Block Escape — Game Specification

**Status:** Draft — gameplay verification ongoing  
**Engine:** Unity 6  
**Language:** C#  
**Reference:** Block Out! Color Sort Puzzle — Grand Games

## 1. Objective

Recreate the core playable experience of the reference game, including fundamental puzzle mechanics, timer-based gameplay, level progression, and win/lose conditions.

The implementation must be independently developed. Original game assets and source code must not be reused.

## 2. Scope

### 2.1 Required features

- Interactive puzzle gameplay.
- Continuous block movement.
- Correct collision and obstruction behavior.
- Exit interactions.
- Timer-based gameplay.
- Win and lose conditions.
- Five increasingly difficult levels.
- Replay functionality.
- Data-driven level definitions.
- Public playable build.
- Public source repository.

### 2.2 Scope policy

Only implement mechanics whose behavior has been verified in the reference game.

Observed advanced mechanics are not automatically requirements. Their behavior must be investigated before implementation.

## 3. Gameplay Rules

### 3.1 Board

- Board consists of discrete spatial positions.
- Blocks occupy positions on the board.
- Board boundaries constrain block movement.
- Board configuration is defined through level data.

### 3.2 Blocks

- Blocks have identifiable properties, including color where applicable.
- Blocks occupy board positions.
- Blocks interact with other blocks and board elements according to verified rules.

### 3.3 Movement

**Confirmed movement model: Continuous sliding until obstruction.**

- Player initiates movement in a direction.
- Block continues moving in that direction.
- Movement terminates when an obstruction or other verified stopping condition is encountered.
- Invalid movement must not corrupt game state.

Still requires verification:
- Whether movement is restricted to four cardinal directions.
- Whether blocks stop adjacent to other blocks.
- Whether exits count as obstructions or destinations.
- Whether blocks can leave the board through exits.
- Whether movement can be interrupted.
- Whether input is accepted during movement animation.

### 3.4 Exits

- Exits define valid block destinations.
- Exit compatibility follows verified reference rules.
- Locked exits cannot be used until their unlocking conditions are satisfied.

Still requires verification:
- Color matching.
- Exit capacity.
- Exit unlocking conditions.
- Behavior after a block enters an exit.

### 3.5 Locks

Observed:
- Locked blocks.
- Locked exits.

Implement only after verifying:
- Unlocking conditions.
- Whether locks depend on other blocks or exits.
- Whether unlocking is permanent.
- Whether locked blocks can move.

### 3.6 Timer

**Confirmed: Timer is part of core gameplay.**

Requirements:
- Track remaining time.
- Display remaining time to player.
- Trigger timeout behavior when time expires.
- Integrate timeout with game state transitions.
- Restore initial timer value on restart.

Still requires verification:
- Initial duration.
- Whether timer differs by level.
- Whether timer pauses during menus or animations.
- Whether any gameplay action modifies remaining time.
- Whether time can be extended through verified mechanics.

### 3.7 Consumables and modifiers

Observed mechanics:

| Mechanic | Category |
|---|---|
| Freeze time | Consumable |
| Eliminate block/color | Consumable |
| Add time | Modifier |
| Destroy one block | Modifier |

These remain outside confirmed implementation scope until their activation rules, availability, targeting, and effects are verified.

### 3.8 Win condition

Player wins when all required puzzle objectives are completed.

Exact completion conditions must match the reference.

### 3.9 Lose condition

Player loses when a verified failure condition is reached.

Timer expiration is part of the core gameplay and must be handled.

Other possible failure conditions remain TBD.

### 3.10 Replay

Restart restores the complete initial level state:
- Block positions.
- Block properties.
- Exit states.
- Lock states.
- Remaining time.
- Consumable availability, if implemented.
- Other level-specific state.

## 4. Level Design

Five playable levels are required.

| Level | Difficulty | Design objective |
|---|---|---|
| 1 | Very easy | Introduce basic movement and objectives |
| 2 | Easy | Reinforce fundamental rules |
| 3 | Medium | Introduce additional constraints |
| 4 | Hard | Combine multiple constraints |
| 5 | Very hard | Require mastery of core mechanics |

Difficulty must increase through meaningful puzzle complexity.

Possible difficulty dimensions:
- Number of blocks.
- Board dimensions.
- Block arrangement.
- Number and placement of exits.
- Obstructions.
- Interaction dependencies.
- Available time.

These are design options, not mandatory mechanics.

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

Unity handles presentation, input, and scene lifecycle.

### 5.3 Data-driven levels

Level definitions must be separate from gameplay logic.

New levels should be addable without modifying core rule implementations.

### 5.4 Deterministic simulation

Given identical initial state and identical valid actions, gameplay simulation should produce identical results.

Timer behavior must have explicitly controlled time advancement.

### 5.5 State integrity

- Invalid actions must not corrupt state.
- State transitions must be consistent.
- Restart must restore initial state.
- Terminal states must prevent inappropriate gameplay actions.

### 5.6 Testing

Test core gameplay independently of presentation.

Required test areas:
- Movement validation.
- Continuous movement termination.
- Collision and obstruction.
- Exit compatibility.
- Lock conditions.
- Timer expiration.
- Win/lose conditions.
- Restart restoration.

## 6. Acceptance Criteria

- [ ] Unity 6 project builds successfully.
- [ ] Five playable levels.
- [ ] Increasing difficulty from level 1 to level 5.
- [ ] Continuous movement matches verified reference behavior.
- [ ] Collision and obstruction work correctly.
- [ ] Exit interactions match verified rules.
- [ ] Timer functions correctly.
- [ ] Win condition works.
- [ ] Lose condition works.
- [ ] Replay restores complete initial state.
- [ ] Level data is separated from gameplay code.
- [ ] Public build works.
- [ ] Public repository is available.
- [ ] README answers all four assignment questions.
- [ ] AI log contains 5–15 lines.

## 7. Out of Scope

Unless required by verified reference behavior:
- Monetization.
- Advertisements.
- Online services.
- User accounts.
- Original proprietary assets.
- Unverified advanced mechanics.
- Puzzle generation.
- Sophisticated automated solvers.
- Unnecessary visual polish.

## 8. Open Questions

Unverified gameplay behavior must be resolved through reference inspection before finalizing the specification.

Do not substitute assumptions for observed rules.
