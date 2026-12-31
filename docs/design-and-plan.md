# Slip Trainer: design and build plan (approved 2026-12-31)

**Why:** learn to recognise a punch and choose the right escape. Each punch is the question; the dodge is the answer.
**Out of scope for now:** punching back, combinations, sound, realistic characters, webcam control.

## Rules
Opponent is right-handed; player sees them in first person.

| Punch | Escape | Key |
|---|---|---|
| Jab | Slip right | Right arrow |
| Cross | Slip left | Left arrow |
| Left / right hook | Roll under | Down arrow |
| Uppercut | Lean back | Up arrow |

- Learn: slow, named, shows the escape, waits; a wrong key explains and lets you retry. Each punch twice.
- Practice: 20 shuffled punches (4 of each), no hints. First key counts.
- Reaction windows: Beginner 1.5 s, Amateur 1.0, Pro 0.7, Champion 0.45. 16/20 unlocks the next.
- Results: score, average reaction time on clean dodges, most missed punch.

## Approaches
1. Keyboard (picked): reliable, trains recognition and timing.
2. Webcam: trains the body too; bigger build, depends on camera and lighting.
3. Keyboard now with a planned webcam swap.

## Build
1. `Scripts/Core`: rules, timing and scoring in plain C# (`PunchBook`, `Levels`, `Drill`, `DrillResult`), covered by edit-mode tests.
2. `Scripts/Game`: `OpponentView`, `PlayerView`, `TrainerGame`, `TrainerHud`.
3. `Editor/ProjectBuilder`: creates the scene and materials, and makes the Windows build.
4. Check: tests, then screenshots from the running game.

Risky cases to test: key before the punch starts, two keys in one punch, key after impact, a long frame, replaying an easier level (must not re-lock harder ones).
