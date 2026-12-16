# Block Escape — Development Plan

**Status:** Draft  
**Engine:** Unity 6  
**Language:** C#

## 1. Development Strategy

Prioritize gameplay correctness over presentation.

Separate core gameplay simulation from Unity-specific systems.

Implement one complete playable level before expanding to five levels.

Use verified reference behavior as source of truth.

## 2. Architecture

### 2.1 Core Gameplay

Plain C# gameplay implementation.

Responsibilities:
- Board representation.
- Block state.
- Exit state.
- Movement validation.
- Continuous movement resolution.
- Collision and obstruction handling.
- Timer state.
- Win/lose evaluation.
- Restart state restoration.

### 2.2 Unity Presentation

Responsibilities:
- Board rendering.
- Block visualization.
- Exit visualization.
- Player input.
- Movement animations.
- Timer UI.
- Win/lose screens.
- Level progression.
- Replay controls.

Presentation must not independently implement gameplay rules.

### 2.3 Level Data

Use Unity-compatible data assets for level configuration.

Responsibilities:
- Board dimensions.
- Initial block positions.
- Block properties.
- Exit positions and properties.
- Locks and other verified mechanics.
- Initial timer duration.
- Other level-specific parameters.

### 2.4 Testing

Use Unity Test Framework.

Keep core simulation tests independent of scene rendering.

## 3. Implementation Milestones

### M0 — Reference Research

- [ ] Inspect reference gameplay.
- [ ] Document board representation.
- [ ] Verify movement directions.
- [ ] Verify continuous movement termination.
- [ ] Verify collision behavior.
- [ ] Verify exit interactions.
- [ ] Verify timer behavior.
- [ ] Verify win/lose conditions.
- [ ] Investigate observed advanced mechanics.
- [ ] Update SPEC.md.

**Deliverable:** Verified gameplay specification.

### M1 — Core Simulation

- [ ] Define board representation.
- [ ] Define block model.
- [ ] Define exit model.
- [ ] Implement movement validation.
- [ ] Implement continuous movement resolution.
- [ ] Implement obstruction handling.
- [ ] Implement exit interactions.
- [ ] Implement timer state.
- [ ] Implement win/lose evaluation.
- [ ] Implement complete state reset.
- [ ] Write automated tests.

**Deliverable:** Testable C# gameplay simulation.

### M2 — Minimal Playable Prototype

- [ ] Create Unity project structure.
- [ ] Create board visualization.
- [ ] Render blocks and exits.
- [ ] Implement player input.
- [ ] Connect input to core simulation.
- [ ] Animate resolved movement.
- [ ] Display timer.
- [ ] Implement win/lose UI.
- [ ] Implement restart.

**Deliverable:** One complete playable level.

### M3 — Gameplay Expansion

- [ ] Implement verified lock mechanics.
- [ ] Implement verified special mechanics.
- [ ] Validate timer interactions.
- [ ] Validate edge cases.
- [ ] Test interactions between gameplay systems.

**Deliverable:** Complete verified gameplay feature set.

### M4 — Five-Level Content

- [ ] Design level 1.
- [ ] Design level 2.
- [ ] Design level 3.
- [ ] Design level 4.
- [ ] Design level 5.
- [ ] Validate level solvability.
- [ ] Verify increasing difficulty.
- [ ] Implement level progression.
- [ ] Implement replay.

**Deliverable:** Five playable levels.

### M5 — Validation and Release

- [ ] Run automated tests.
- [ ] Playtest all five levels.
- [ ] Fix gameplay defects.
- [ ] Verify timer and terminal states.
- [ ] Verify restart behavior.
- [ ] Verify public build.
- [ ] Publish repository.
- [ ] Write README.
- [ ] Write AI-LOG.md.
- [ ] Optionally record one-minute gameplay video.

**Deliverable:** Submission-ready project.

## 4. Testing Strategy

### Unit Tests

- Valid movement.
- Invalid movement.
- Continuous movement termination.
- Board boundaries.
- Block obstruction.
- Exit compatibility.
- Timer expiration.
- Win/lose transitions.
- State restoration.

### Integration Tests

- Movement and exit interaction.
- Multiple blocks and obstruction.
- Timer and game state.
- Restart after partial completion.
- Level loading and initialization.

### Manual Playtesting

Test all five levels.

Check:
- Solvability.
- Unexpected deadlocks.
- Input responsiveness.
- Timer fairness.
- Difficulty progression.
- Visual clarity.

## 5. Documentation

Maintain:

| File | Purpose |
|---|---|
| SPEC.md | Verified requirements and gameplay rules |
| PLAN.md | Milestones and implementation progress |
| AI-LOG.md | AI usage, 5–15 lines |
| README.md | Assignment's four required answers |

Update SPEC when verified rules change.

Update PLAN when implementation progress changes.

Keep assumptions and verified observations distinguishable.

## 6. Scope Control

Do not prioritize puzzle generators, automated solvers, difficulty analyzers, advanced tooling, or unnecessary abstractions.

Core playable requirements take priority.

## 7. Definition of Done

- Five playable levels.
- Verified core gameplay rules.
- Timer-based win/lose loop.
- Replay functionality.
- Increasing level difficulty.
- Data-driven level configuration.
- Automated core tests.
- Public playable build.
- Public source repository.
- Complete README and AI log.
