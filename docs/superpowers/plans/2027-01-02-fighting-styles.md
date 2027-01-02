# Fighting Styles and Improved Bodies Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** every boxer stands, guards, idles and steps in their own style, on bodies that bend well, in Fight, Training and the menu.

**Architecture:** plain C# in `Scripts/Core` turns skill, energy and guard into pose numbers and decides the footwork (tested without Unity). `OpponentView` blends those numbers into the punch pose it has today, so a punch still lands exactly as now. `BoxerBody` gains optional helper joints and keeps the arms out of the body.

**Tech Stack:** Unity 6000.7.1f1, C#, NUnit edit-mode tests, Blender 5.3 (model repair only).

**Spec:** `docs/superpowers/specs/2027-01-02-fighting-styles-design.md`. Sample code to take tuned values from: `Designs/movement-sample/*.cs.txt` (throwaway: copy values, not structure) and `Designs/improved-bodies/`.

## Global Constraints

- A punch in a lesson lands at the same place (within 1 mm) and time as before.
- Hands and feet never jump, slide or bend the wrong way.
- No memory allocated per frame.
- Skill and energy are 0 to 1; outside values are limited. New boxers: skill 0.5, energy 0.5, Basic.
- To block, every boxer lifts both gloves to the face, as now.
- Quick moves go up to 1.5 times walking speed. Ring limits and `RingBounds.Closest` stay.
- A body without helper joints must still work (Add a Boxer).
- `Scripts/Core` has no Unity references.
- Not in this stage: new punches, dodges, hit reactions, falls. The sample's new punch and dodge motion is therefore not included.

## Review Focus

1. The headset cannot read mesh points while playing: body measurements must be stored when the scene is built.
2. The player steps in very close to a Long or High guard: the glove must not go through the player's view.
3. Knocked down, or up again, from a crouched or side-on guard: no snap.
4. A punch that is stopped half way: hand and stance go back smoothly.
5. A boxer pinned on the ropes or in a corner during a quick step or pivot stays inside the ring.

## Commands

Tests (the project must be closed in Unity):
`& 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe' -batchmode -projectPath 'C:\Projects\SlipTrainer' -runTests -testPlatform EditMode -testResults <scratch>\results.xml -logFile <scratch>\unity.log`
Pass = `result="Passed"` and `failed="0"` in `results.xml`.

Scene: same program with `-batchmode -quit -executeMethod SlipTrainer.ProjectBuilder.SetUp`.

---

### Task 1: Record how punches land today

**Files:** Create `Assets/Tests/LandingTests.cs`, `Assets/Tests/landings.txt`

**Interfaces:** Produces `LandingTests.Stage(out OpponentView view)`: opens the game scene and runs the view's `Awake`.

- [x] Write `PunchesLandWhereTheyDid`: for all six boxers and five punches, in a lesson and in sparring (feet `(0,0,2.5)`, face `(0,1.6,1.2)`), call `ShowPunch(punch, 1f)` and compare `Points.Left` or `Points.Right` with the file, within 0.001 m. If the file is missing, write it and mark the test inconclusive.
- [x] Run on the unchanged game to make the file, run again: PASS. Commit.

### Task 2: Bodies that bend well

**Files:** Create `Tools/repair_body.py`, `Tools/repair_glove.py`, `Assets/Tests/BoxerBodyTests.cs`. Modify `Assets/Models/{Amateur,Brawler,Coach,Hammer,Outboxer,Pro,Glove}.glb`, `BoxerBody.cs`, `BoxerBuilder.cs`, `ProjectBuilder.cs`, `ProjectSettings/QualitySettings.asset`. Delete `Assets/Meshes/Glove.asset` (made again by the builder).

**Interfaces:** Produces on `BoxerBody`: `GlovePose.Shrug` (degrees), `Vector3 RestHead`, `Vector3 RestChest`, `void Measure()` (editor only; stores `wide`, `front`, `back`, 12 levels each), `(float depth, float angle) ArmCheck(bool left)`.

- [x] Tests, each for every boxer: `ArmsStayOutOfTheBody` (glove targets swept over the guard area: depth at most 0.01 m, elbow at least 47.5 degrees), `ArmsDoNotJump` (a target moving 1 cm moves the glove at most 4 cm), `MeasurementsAreStored` (no zero level between hips and chest), `NothingIsAllocated` (`Apply` after a first call). Run: FAIL.
- [x] Copy the repaired models and the arm rules from `BoxerBody.sample.cs`, with stored measurements in place of reading the mesh in play. Push a glove that is too near the shoulder to `shoulder + normalize(d + forward * (1 - |d|/closest) * closest) * closest`, which has no jump at the edge.
- [x] Set 4 joints per skin point for Low, Medium and High, in the asset and in `SmoothEdges`.
- [x] Rebuild the scene. All tests pass, `PunchesLandWhereTheyDid` included. Commit.

### Task 3: Style numbers

**Files:** Create `Scripts/Core/FightStyle.cs`, `Scripts/Core/IdleMotion.cs`, `Assets/Tests/FightStyleTests.cs`. Modify `BoxerCard.cs`, `SparStyle.cs`, the six files in `Assets/Boxers`.

**Interfaces:** Produces
- `enum GuardStyle { Basic, High, PeekABoo, Philly, Long }`
- `FightStyle(float skill, float energy, GuardStyle guard)`: `Skill`, `Energy`, `Guard`, `Turn`, `Knee`, `Pitch`, `Chin`, `ShrugLeft`, `ShrugRight`, `Flare`, `FrontToe`, `BackToe`, `BackHeel`, `Drift`; `Spot FrontFoot`, `BackFoot`, `LeftHand`, `RightHand` (hands measured from the head); `float Sink(float stamina)`. `readonly struct Spot { float X, Y, Z }`.
- `IdleMotion(FightStyle style, int seed)`: `void Tick(float seconds)`; `Hop`, `Rock`, `Sway`, `Nod`, `Breath`, `Twitch`, `LookDown`, `LookAside`, `Spot LeftDrift`, `RightDrift`.
- `BoxerCard.skill`, `energy`, `guard`, `FightStyle Look`; `SparStyle.Skill`.

- [x] Tests: limits; defaults; `Sink(50) == 0`, `Sink(0)` is 0.12 at skill 0 and 0.03 at skill 1; hand drift over 60 s at most 0.07 m for skill 0 and under 0.01 m for skill 1, and always smaller with more skill; Philly turn 50, Basic pro turn 36; each of the six boxers has the table's values; `Tick` allocates nothing.
- [x] Implement with the spec's table and the sample's tuned values. Commit.

### Task 4: Show the style

**Files:** Create `Scripts/Game/Feet.cs` (`Foot` and `Weight`, moved out of `OpponentView`, with the foot spots passed in). Modify `OpponentView.cs`, `SparGame.cs`. Test `Assets/Tests/StyleViewTests.cs`.

**Interfaces:** Produces `OpponentView.Stamina { set; }` (100 in lessons).

- [x] Tests, each for every boxer: `PunchesLandWhereTheyDid` still passes; `GuardToPunchAndBackIsSmooth` (guard, punch, stopped at 0.5, guard at 120 fps: chest, head and hands move no more per frame than 0.12 m); `GettingUpIsSmooth` (fall and rise, same limit); `BlockCoversTheFace` (both gloves within 0.3 m of the head); `FeetStayInLessons`; `GlovesKeepOutOfThePlayersFace` (player at `RingBounds.Closest`: guard gloves at least 0.15 m from the face); `NothingIsAllocated`.
- [x] Blend from the style's stance to today's punch stance with `windup * weight`, so the landing pose is today's. Guard hands are measured from the head of the pose. Blocks are measured from the head too.
- [x] Commit.

### Task 5: Footwork

**Files:** Modify `OpponentBrain.cs`, `SparGame.cs`, `OpponentView.cs`. Test `OpponentBrainTests.cs`.

**Interfaces:** Produces `enum Footwork { Walk, QuickStep, Pivot, AngleStep, CutOff, Stumble }`, `BrainOrder.Feet`, `BrainView.PlayerSide` (metres per second along the boxer's side direction).

| Move | Rule |
|---|---|
| Circle | Side above 0 is away from the player's right hand. Chance of it: `0.5 + 0.25 * skill` |
| Quick step | Skill 0.6 up, while resting: in for 0.22 s, out for 0.26 s, at 1.5 x speed |
| Pivot | Skill 0.6 up: 0.4 s, sideways 0.28 m at most, front foot stays |
| Angle step | Skill 0.6 up, after a combo of 2 or more: 0.3 s sideways and a little back at 1.5 x |
| Cut off | Skill 0.6 up and gap below 0: when the player moves sideways faster than 0.3 m/s, go the same way |
| Ropes | Turns out at `0.21 + 0.6 * skill` m from the rope |
| Stumble | Skill below 0.3, 1 in 4 sudden changes of direction, then not for 6 s: 0.5 s without punching or defending |

- [x] Tests: only skilled boxers quick-step, pivot or angle-step; only The Hammer cuts off; only beginners stumble, and never punch or defend in it; pro circles away from the right hand more often than a beginner; speed never above 1.5 x; every boxer stays in the ring for 200 bouts of 30 s; all old brain tests pass.
- [x] Implement, connect, run all tests. Commit.

### Task 6: Check and hand over

**Files:** Create `Assets/Editor/BoxerPictures.cs` (`SlipTrainer.BoxerPictures.Take`, menu item, writes `Build/Pictures`). Modify `docs/how-to-add-a-boxer.md`, `docs/boxer-model-rules.md`, the spec's status line.

- [x] Pictures of all six boxers from the front and side, and each in guard, block and punches. Look at every one.
- [x] Run all tests and the Windows build; play a short bout with every boxer in Unity (`BoutTests`). Starting the built game is left to the player.
- [x] Commit and push. The headset check is the player's.
