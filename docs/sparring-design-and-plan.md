# Sparring: design and build plan (waiting for approval, 2026-12-31)

**Why:** go from "learn the escape" to a real bout, using the player's own body: their height, reach, footwork and punches.

---

# Part 1: The design

## What the player gets

**Menu:** the lesson and the four speed levels stay exactly as they are. Two things are added: **Sparring** (pick Coach, Amateur or Pro; all open from the start) and **Your body**.

**Your body**
- Height 120-220 cm (starts at 175) and arm length 40-90 cm, shoulder to fist (starts at 36% of the height). Changed with - and + buttons, 1 cm each, and saved.
- In VR, **Measure me**: stand straight, arms out to the sides, pull a trigger. The result is shown and can be corrected. If the headset cannot tell where the floor is, the button is hidden.
- Used in sparring only. The lesson and levels keep fitting themselves to anyone, standing or sitting.
- Height changes the view and where the opponent aims. Arm length sets how close the opponent thinks they must keep you, and the reach of keyboard punches. In VR, your real arms decide what you can hit.

**Moving**
- VR: real steps, or the left stick in any direction. The right stick turns the view 30 degrees at a time.
- Keyboard: WASD. The view always faces the opponent.
- The ropes stop both boxers, and they cannot walk through each other.

**Punching**
- VR: real punches. A slow touch does nothing. Damage grows with the speed of the hand, measured apart from walking and stick movement.
- Keyboard: J jab, K cross, U left hook, I right hook, O uppercut. Hold Shift to go to the body. Hold Space to guard.
- Each punch can land once. If it meets a glove first, it is blocked.

**Health, stamina and strength**
- Both boxers have 100 health and 100 stamina.
- Harder punches cost more stamina, and so does moving with the stick or keys. Resting brings it back.
- A tired punch keeps as little as 40% of its power.
- Head hits do the most damage. Body hits do less, but take stamina.

**The bout**
- Three 2-minute rounds with a 20-second rest. Between rounds: full stamina and +15 health.
- At zero health a boxer goes down for a 10 count. Get up by pulling the triggers (VR) or pressing Space: 10 times after the first knockdown, 15 after the second. You come back with 40 health. The third knockdown in a bout ends it.
- In VR the player is never moved to the floor. The view darkens instead.
- No knockout: points decide. The round goes 10-9 to whoever did more damage, minus 1 for each time a boxer was knocked down. A draw is possible.
- The result shows the winner, how, the score by round, punches landed and thrown, and the fastest punch (VR).

**The three opponents**

| | Coach | Amateur | Pro |
|---|---|---|---|
| Time to see a punch coming | 1.0 s | 0.7 s | 0.5 s |
| Rest between attacks | 2.0-3.5 s | 1.0-2.2 s | 0.7-1.8 s |
| Punches in a row | 1 | 1-3 | 1-4 |
| Damage | 5 | 7 | 11 |
| Blocks or avoids your punch | 25% | 40% | 60% |
| Punches back after avoiding | 0% | 20% | 60% |
| Walking speed | 0.6 m/s | 1.1 m/s | 0.9 m/s |
| Gets up at the count of | 8 | 7 | 6 |

## Left out for now
- Opponents punching to the body, clinches, fouls, sound, online play, upgrade points, new boxers.
- Playing sitting down in sparring. The lesson and levels still allow it.

## Safety
The first VR bout of each session shows: "You will punch and step for real. Keep clear space around you and your headset boundary on." It must be accepted.

## Ways of building it
1. **Separate sparring mode beside the trainer (picked).** The trainer cannot be broken by it, and both share the boxers, ring and gloves.
2. Turn the drill itself into sparring. Less code, but a drill is one punch at a time from a fixed place, so nearly all of it would change.
3. Use Unity's physics for the punches. Fast fists can pass through a head between frames, and results vary. We compare the glove's whole path in each frame instead.

## Not certain until it is tried on the headset
Punch speeds (1.5 and 6 m/s), smoothness, and whether stick movement is comfortable. The first numbers are estimates and are kept in one place each.

---

# Part 2: The build

**Architecture:** the rules are plain C# in `Scripts/Core` (no Unity, fully unit tested). `SparGame` runs them, and views show the result. `TrainerGame` only gains the ability to step aside.

**Tools:** Unity 6000.7.1f1, Built-in pipeline, Input System, OpenXR. No new packages and no Higgsfield credits.

## Rules for every task
- Build and test in the test copy. Copy to `C:\Projects\SlipTrainer` only at the end of a stage, when all tests pass. The project has no git, so there are no commit steps.
- Never copy the test-only folders `Assets/Check` and `Assets/Tour`.
- All 41 existing tests keep passing. The existing play-through still gives lesson 10/10 and Beginner 19/20 (one deliberate miss).
- Write the test first and see it fail. Randomness comes from a `System.Random` passed in.
- Keep to about 13 ms per frame on the headset: no memory allocated per frame in `SparGame`, `HitTest` or `OpponentBrain`.

## Files

| File | Job |
|---|---|
| `Core/BodyProfile.cs` | Height, arm length, limits, measuring |
| `Core/Fighter.cs` | One boxer's health, stamina and strength |
| `Core/PunchReader.cs` | Turns hand speed into separate punches |
| `Core/SparStyle.cs` | The opponent table above |
| `Core/OpponentBrain.cs` | Decides steps, punches and blocks |
| `Core/SparMatch.cs` | Rounds, counts, scoring |
| `Game/HitTest.cs` | Does a moving glove touch a head, body or glove? |
| `Game/SparGame.cs` | Runs a bout |
| `Game/PlayerBoxer.cs` | Keyboard player: moving, guard and punches |
| `Game/SparHud.cs` | Body screen, opponent choice, bars, count, result |
| Changed | `TrainerGame`, `TrainerHud`, `OpponentView`, `BoxerBody`, `PlayerView`, `VrRig`, `VrPanel`, `Trainer.uss`, `ProjectBuilder`, `VrBuilder`, `SlipTrainer.Tests.asmdef` (also refers to Game) |

## Stage A: your body and moving

### Task 1: Body profile
**Produces:** `readonly struct BodyProfile { float Height; float ArmLength; float EyeHeight; }` in metres, `BodyProfile(float height, float armLength)`, `static BodyProfile Default`, `static float UsualArm(float height)`, `static BodyProfile Measure(float eyeHeight, float handSpan)`.
- Eye height = 0.936 x height. Usual arm = 0.36 x height. Measured arm = hand span / 2 - 0.115 x height. The constructor clamps to the limits; values that are not numbers become the default.
- [ ] Tests in `BodyProfileTests`: `DefaultIs175WithUsualArm` (1.75, 0.63); `MeasureReadsHeightAndArm` (eyes 1.638, span 1.66 gives 1.75 and 0.629, within 0.005); `LimitsAreKept` (3.0/2.0 gives 2.2/0.9; 0/0 gives 1.2/0.4); `NotANumberBecomesDefault`.
- [ ] Build it, run the tests.
- [ ] `SparHud` body screen with - and + buttons, saved in PlayerPrefs `SlipTrainer.Height` and `SlipTrainer.Arm`. Changing height moves the arm length with it until the arm has been set by hand.
- [ ] VR **Measure me** in `VrRig`: ask for floor tracking (`XRInputSubsystem.TrySetTrackingOriginMode(Floor)`), read the head's height and the distance between the hands. Hide the button when floor tracking is refused.
- [ ] Check: simulated headset at 1.638 m with hands 1.66 m apart shows 175 cm and 63 cm, and the values survive a restart.

### Task 2: An opponent who can stand and face anywhere
**Produces:** `OpponentView.Place(Vector3 feet, float heading)`, `OpponentView.AimAt(Vector3 head)`, `OpponentView.Reach`, `Vector3 GloveCentre(bool left)`, `Vector3 HeadCentre`, `Vector3 ChestCentre`, `ShowFall(float amount)`.
- `BoxerBody` works in a fixed direction. Pose it with its parent at zero, then turn and move the parent. Its arm and leg maths stays unchanged.
- `Follow` and everything the lesson uses keep today's result.
- [ ] Before changing anything, record both glove positions for all 5 punches at progress 0, 0.35, 0.7 and 1 in lesson mode.
- [ ] After the change the recorded positions match within 1 mm. At headings 0, 90 and 200 the glove reaches a head at eye heights 1.4, 1.6 and 1.9 m within 3 cm.
- [ ] Photos: guard, cross and fall, for all three boxers, turned 0 and 90 degrees. Feet on the canvas, no broken arms.

### Task 3: Steps in all directions
**Produces:** `static class Ring { const float Edge = 2.6f; const float Closest = 0.55f; static (float x, float z) Keep(float x, float z, float otherX, float otherZ); }` in Core; `VrRig.Steer()`; `PlayerBoxer.Move()`.
- Player speed 1.6 m/s (keyboard), 1.3 m/s (stick), dead zone 0.2, in the direction the player is looking. Moving diagonally is not faster.
- Real steps that leave the ring slide the rig back, so the view stays inside the ropes.
- The menu, pause and results screens open in front of the player wherever they are. Leaving sparring puts the player back in the starting place.
- [ ] Tests in `RingTests`: `StopsAtRopes`, `CornerStopsBothWays`, `BoxersCannotOverlap`, `SamePlaceStillSeparates` (both at one point gives a gap of 0.55 with no invalid numbers), `CorneredPlayerStaysInside`.
- [ ] Simulated run: stick in 8 directions, turning 30 degrees, and pausing at the ropes with the menu readable.

**Stage A is done when** you can enter your body, start sparring and walk around an opponent who faces you.

## Stage B: hitting

### Task 4: Health, stamina and strength
**Produces:** `enum HitZone { Head, Body, Glove }`; `sealed class Fighter { float Health; float Stamina; float Strength; bool Down; float Throw(float power); void Moved(float metres); float Take(HitZone zone, float damage); void Tick(float seconds); void GetUp(); void Rest(); }`.
- `power` is 0-1. A throw costs 4 + 6 x power stamina, and returns the power left after tiredness. Strength = 0.4 + 0.6 x stamina / 100, taken before the cost.
- `Take` returns the health really lost. Head x1, body x0.7 and -8 stamina, glove x0.2. Moving costs 3 stamina per metre. Recovery is 9 per second, starting 0.6 s after the last throw.
- [ ] Tests in `FighterTests`: `FreshPunchKeepsAllPower`, `EmptyStaminaKeeps40Percent`, `HeadBodyAndGloveDamage` (10 gives 10, 7 and 2), `HealthStopsAtZero`, `NoRecoveryRightAfterPunch`, `GetUpGives40`, `RestGivesFullStaminaAnd15HealthUpTo100`, `NothingHurtsABoxerWhoIsDown`.

### Task 5: Reading real punches
**Produces:** `struct PunchReader { bool Update(float speed, float awaySpeed, float seconds); bool Live; float Peak; float Power; void Landed(); }`; one for each hand. `Update` returns true on the frame a punch starts.
- A punch starts when speed is over 1.5 m/s and the hand moves away from the head. It ends below 0.7 m/s, or after 0.6 s. `Landed` ends it, and a new one needs the speed to drop below 0.7 first.
- Power = (peak - 1.5) / 4.5, limited to 0-1. Hand and head speeds are both taken in the tracking space, so the stick adds nothing.
- One frame's jump over 15 m/s is lost tracking and is ignored.
- [ ] Tests in `PunchReaderTests`: `SlowTouchIsNoPunch`, `FastPunchStartsOnce`, `PullingBackIsNoPunch`, `LandsOnlyOnce`, `PowerFollowsPeak` (6 m/s gives 1, 3.75 gives 0.5), `TrackingJumpIgnored`, `LongFrameDoesNotCrash`.

### Task 6: Contact
**Produces:** `static class HitTest { static bool Sweep(Vector3 gloveFrom, Vector3 gloveTo, Vector3 targetFrom, Vector3 targetTo, float radius, out float when); static HitZone? First(...); }`. It finds the closest approach of two points moving in straight lines during a frame.
- Radii: glove 0.09, head 0.12, blocking glove 0.10; body is a 0.17 capsule from hips to chest. The earliest contact wins; at the same moment, the glove wins.
- [ ] Tests in `HitTestTests`: `FastGloveCannotSkipHead` (passes 1 m in one frame), `NearMissMisses`, `GloveInFrontBlocks`, `TargetMovingAwayIsMissed`, `NobodyMovingInsideRangeTouches`.

### Task 7: Your punches in the game
- VR: `PunchReader` and `HitTest` for each hand, called from `SparGame`. Damage = 2 + 8 x power left after tiredness.
- Keyboard: `PlayerBoxer` shows the player's gloves and moves the punching one to the target in 0.18 s (jab), 0.24 (cross), 0.28 (hooks) or 0.30 (uppercut), then back in 0.25. It stops at the player's arm length. Power: jab 0.35, cross 0.7, hooks 0.75, uppercut 0.8. No new punch until the hand is back.
- Feedback: the opponent's head or body jolts, the controller buzzes by power, and a short word shows ("Clean", "Body", "Blocked").
- [ ] Simulated run: a 5 m/s jab lands once and takes health; at 1 m/s nothing; from 2 m away nothing; into the glove "Blocked"; all five keyboard punches, head and body.

**Stage B is done when** you can hit, tire yourself out and knock down an opponent who only stands in guard.

## Stage C: the opponent fights back

### Task 8: Opponent styles and thinking
**Produces:** `sealed class SparStyle` with the table's values and `static SparStyle For(Boxer boxer)`; `enum BrainAction { Move, Punch, Block, Slip }`; `sealed class OpponentBrain(SparStyle style, System.Random random)` with `BrainOrder Tick(in BrainView view, float seconds)`. `BrainView` holds distance, own and player reach, both stamina values, own distance to the ropes and whether the player is punching. `BrainOrder` holds action, punch, and forward and side speed.
- Keeps just outside the player's reach (reach + 0.15 m), circles, steps in to attack, then steps out. Circles away from the ropes when within 0.4 m of them.
- Under 25 stamina: no attacks until back at 45.
- Each player punch gets one chance to be blocked or avoided, never a new try each frame.
- [ ] Tests in `OpponentBrainTests`, each over 200 seeded runs: `ClosesWhenFar`, `BacksOffWhenTooClose`, `NeverPunchesOutOfReach`, `CombinationLengthsStayInStyle`, `TiredOpponentRests`, `ReactsOncePerPunch` (share within 8 points of the table), `LeavesTheRopes`, `CoachNeverCounters`.

### Task 9: Their punches can miss
- `ShowPunch` keeps its movement. The aim follows the player's head until 60% of the punch and is then fixed, so a late slip works.
- Contact uses `HitTest`: the player's gloves block in VR. On the keyboard, holding Space blocks every punch to the head, and guarding stops stamina recovery.
- The keyboard dodges keep their arrow keys and real distances (`PlayerView`), so the same test decides.
- [ ] Simulated run, for each of the 5 punches and 3 opponents: standing still is hit; the correct dodge is not; gloves held in front of the face block; stepping back out of range is not hit.

**Stage C is done when** an endless bout with all three opponents plays properly.

## Stage D: the full bout

### Task 10: Rounds, counts and points
**Produces:** `enum SparPhase { Ready, Fighting, Count, Rest, Over }`; `sealed class SparMatch` with `Phase`, `Round`, `Clock`, `Count`, `PressesLeft`, `Tick(float)`, `Hit(bool byPlayer, float damage)`, `KnockDown(bool player)`, `PressToRise()`, `Winner` (player, opponent or draw), `Ending` (knockout or points) and `Cards`.
- The round clock stops during a count.
- [ ] Tests in `SparMatchTests`: `ThreeRoundsThenPoints`, `MoreDamageWins10To9`, `KnockdownCostsAPoint`, `EqualDamageIs10All`, `ClockStopsInCount`, `RiseAfter10Then15Presses`, `CountOf10Ends`, `ThirdKnockdownEnds`, `HitsOutsideFightingIgnored`, `BothDownTogetherPlayerRisesOrLoses` (only the first to fall is counted; the other hit is ignored), `LongFrameDoesNotSkipARound`.

### Task 11: Screens
- `SparHud`: health and stamina for both, round, clock and points; the count with presses left; rest; result with **Again**, **Other opponent** and **Menu**. In VR the panel stays above the opponent and turns to the player.
- Pause stops everything, and punches made in pause do nothing. Losing headset tracking for over 1 s pauses the bout.
- Safety message, as in the design.
- [ ] Look at every screen on the desktop and in the simulated headset. No text covered by the lights, and every button reachable by pointer and keyboard.

### Task 12: Full check and delivery
- [ ] All unit tests. The old play-through. A new simulated play-through: one bout won by knockout, one lost by knockout, one to points, with a pause and a restart.
- [ ] Average frame time and memory per frame in the Windows build.
- [ ] Copy to the project, then build Windows and the headset app. Confirm both files are new.
- [ ] With the headset: punch speeds, reach, comfort, smoothness.

## What is most likely to go wrong for a player
1. Waving the hands counts as punching: covered in Task 5 (`SlowTouchIsNoPunch`, `PullingBackIsNoPunch`).
2. One punch counts many times: Task 5 (`LandsOnlyOnce`).
3. Fast punches pass through the head: Task 6 (`FastGloveCannotSkipHead`).
4. Stuck in a corner with the opponent on top: Tasks 3 and 8 (`CorneredPlayerStaysInside`, `LeavesTheRopes`).
5. Taking the headset off in a bout and coming back beaten: Task 11 (pauses when tracking is lost).
