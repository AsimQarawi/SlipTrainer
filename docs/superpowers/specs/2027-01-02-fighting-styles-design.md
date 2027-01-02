# Fighting styles: design (waiting for approval, 2027-01-02)

**Why:** all six boxers share one stance, guard, bounce and way of stepping, so a beginner and a pro look the same. You should be able to tell them apart before the first punch.

Sample: `Designs/fighting-styles-sample-2.mp4` (throwaway code, made with our own boxers). The first sample was too subtle, so beginner and pro were pushed further apart.

This is stage 1 of the movement list. Punches and combos, hits and knockouts, and close fighting come later and build on it.

## Goals

- Stance, idle, guard and footwork that differ by skill and by boxer.
- Every new boxer gets a style from three settings, with no new animation work.
- Works in Fight, Training and the menu, on Windows and the headset.

**Must not happen**
- A punch in a lesson lands at a different time or place than now.
- A boxer's hands or feet jump, slide or bend the wrong way.
- The headset gets slower: no memory allocated per frame.

## Three new settings on each boxer

| Setting | Meaning |
|---|---|
| **Skill** (0 to 1) | 0 is a beginner, 1 is a pro. Values between are a mix. |
| **Energy** (0 to 1) | 0 is calm and flat-footed, 1 is always bouncing. |
| **Guard** | Basic, High, Peek-a-boo, Philly shell or Long |

Speed, damage and defence stay separate settings. A new boxer starts at skill 0.5, energy 0.5, Basic guard.

### The six boxers

| Boxer | Skill | Energy | Guard | How they come across |
|---|---|---|---|---|
| Coach | 0.6 | 0.1 | Basic | Calm and correct, slow on purpose |
| Amateur | 0.03 | 0.9 | Basic | Nervous, bounces too much, hands drift |
| Brawler | 0.35 | 0.4 | High | Square and heavy-footed |
| Outboxer | 0.75 | 0.7 | Long | Tall, light, keeps you away |
| Pro | 1.0 | 0.5 | Philly shell | Relaxed, side-on, waits for you |
| The Hammer | 0.9 | 0.6 | Peek-a-boo | Low, compact, head always moving |

## What changes with skill

| | Beginner (0) | Pro (1) |
|---|---|---|
| Body angle | Square to you | About 36 degrees side-on, 50 in the Philly shell |
| Feet | Close together | Wide and long, back heel up |
| Knees and chin | Legs straight, leaning back, chin up | Knees well bent (12 cm lower), chin tucked |
| Shoulders | Up by the ears, elbows out | Low and loose, with small twitches |
| Hands | 13 cm too low and wide, drift up to 7 cm. The back hand sometimes drops further. | In place, drift under 1 cm |
| Head | No dodging. Looks around, and down at their feet. | Moves up to 9 cm, never in a fixed pattern |
| Bounce | High and even, like a clock | Low, changes rhythm and sometimes stops |
| When tired (stamina under 50) | Hands sink up to 12 cm, chest heaves | Hands sink up to 3 cm, bounces less |

Energy sets how high and how often they bounce. The mistakes fade quickly as skill goes up, so a middle boxer looks solid, not half-clumsy.

## The five guards

| Guard | Front hand | Back hand | Body |
|---|---|---|---|
| Basic | Cheek height, a little forward | By the chin | Upright |
| High | At the temple | At the temple | Elbows in |
| Peek-a-boo | Under the eye, close to the face | Same | Square, low, leaning in |
| Philly shell | Low, across the waist | By the chin | Side-on, front shoulder up |
| Long | Half stretched towards you | By the chin | Leaning back a little |

The guard is where the hands rest. To block, every boxer still lifts both gloves to the face, so what counts as a block does not change.

## Footwork

| Movement | Who | What you see |
|---|---|---|
| Step in, out and sideways | Everyone | Beginner: long uneven steps, feet sometimes cross. Pro: short steps, feet never cross. |
| Circle | Everyone | Beginner changes direction at random. Pro moves away from your stronger (right) hand more often. |
| Quick step in and out | Skill 0.6 and up | A fast step to the edge of your reach and back, without always punching |
| Pivot | Skill 0.6 and up | Turns on the front foot to a new angle |
| Angle step | Skill 0.6 and up | Steps off to the side after a combo |
| Cut off the ring | Skill 0.6 and up, gap below 0 (now The Hammer) | Steps across your path instead of following you |
| Escape the ropes | Everyone | Beginner backs straight into them, then slides out late. Pro turns out early. |
| Stumble | Skill under 0.3 | After a sudden change of direction: a half-second wobble when they cannot punch or defend |

Quick steps go up to 1.5 times the boxer's walking speed. Everything else keeps the current speed. Ring limits and the smallest gap between boxers stay as they are.

## Training and the menu

- Training shows the boxer's stance, guard and idle. Their feet stay in place, as now.
- Every punch starts from the boxer's own guard, but lands at the same place and time as now.
- Menu pictures show each boxer in their own guard.

## What the ten reference videos showed

Matched by eye from still frames, not motion capture. Film sample: `Designs/shadow-sparring-sample.mp4` (throwaway code).

**Stance and steps (two footwork lessons, one punching lesson)**
- Feet on either side of a line, never on it. Front foot nearly straight, back foot turned out about 40 degrees with the heel up.
- The foot nearest to where you go moves first, the other follows the same distance. Feet never cross or meet.
- Pivot: the front foot stays and turns, the back foot swings round.
- Common beginner mistakes: standing square, feet too close, dropping the hands while moving.

**Pressure style (Mike Tyson videos) - used for The Hammer**
- Far away he stands fairly upright with small steps. He gets lower and wider only as he comes close.
- Gloves together at the chin, elbows in, head always moving from side to side.
- Main attack: a deep dip of about 0.3 to 0.4 seconds, then a hook about 0.2 seconds later as the legs push up. The next punch starts before the first has fully returned.

**Counter style (Floyd Mayweather videos) - used for Pro**
- Long, narrow, side-on stance, upright, more weight on the back leg. Front hand low across the waist, back glove by the chin, chin behind the front shoulder.
- The jab comes up from the waist with a small step.
- Defence: leans back from the waist, or turns the front shoulder in, and answers at once with the cross. Then he leaves at an angle.

**Punches**

| | Time to land | What the body does |
|---|---|---|
| Jab | 0.16 s | Front foot steps with the hand, fist turns over, other glove stays on the chin |
| Cross | 0.20 s | Back heel turns out first, then hips, then shoulder |
| Hooks | 0.25 to 0.27 s | Short load the other way, elbow up at glove height, foot on that side turns |
| Body hook | 0.27 s | Knees bend, body leans to that side |
| Uppercut | 0.30 s | Drops, then the legs push up |
| Beginner | About 1.5 times slower | Pulls the hand back first, feet do not turn, hand comes home low, other hand drops |

The times are the ones used in the sample, set from the frames and tuned by eye.

## Bodies that bend well

The first samples showed arms inside the body, ribs pulled out by hooks, and gloves beside the arm. Improved bodies for all six boxers are in `Designs/improved-bodies/` (not in the game yet). Film: `Designs/body-fix-before-after.mp4`.

- **Bodies:** more triangles where the body bends (28,500 to 46,800 in total), new skin weights, and 6 helper joints (34 in total). The model's own hands are cut off inside the glove.
- **Glove:** the cuff now sits on the middle of the forearm.
- **Arms:** `BoxerBody` moves the elbow and glove out of the body, and an elbow never folds tighter than 48 degrees. In the sample routines, frames with an arm inside the body fell from 86% to 0% for Pro and from 10% to 0% for The Hammer.
- **Landing check:** these arm rules can move a glove, so the 1 mm lesson check below must also pass with them on.
- **Headset:** 4 joints for each point of the skin is proposed in place of 2. Speed on Quest 3 is not measured yet.

## Approaches

1. **One set of movement code, with style settings on each boxer (proposed).** Blends smoothly, follows your real head, and works with any new body. It needs careful tuning by eye.
2. **Recorded human motion for each style.** The most natural idle, but hands and feet must still be corrected to reach you, and each style needs its own recordings.
3. **Separate movement code for each boxer.** Full freedom, but six copies to maintain, and new boxers would get nothing.

## How it fits the code

- A new plain C# class in `Scripts/Core` turns skill, energy and guard into pose values. It can be tested without Unity.
- `BoxerCard` gets the three settings. `OpponentView` uses the pose values in place of its fixed numbers, including its one fixed foot position.
- `OpponentBrain` decides the new footwork, with randomness passed in as now. `SparGame` carries it out.
- `BoxerBody` gets a shoulder lift. The rest of its arm and leg maths stays.

## How we will know it works

- Automatic tests: higher skill gives a steadier guard; settings outside 0 to 1 are limited; only skilled boxers pivot or quick-step; only beginners stumble; nobody punches out of reach or leaves the ring.
- All existing tests still pass.
- Lesson check: glove positions at the moment of landing are recorded before the change and match within 1 mm after it, for all five punches.
- Pictures of all six boxers side by side, from the front and the side. You should be able to name each style without reading the label.
- You try it on the headset. Smoothness and feel can only be judged there.

## Not in this stage

New punches, feints, new blocks and dodges, hit reactions, falls, pushing and clinching. Left-handed boxers. The bodies `boxer_3d`, `floid_3d` and `mo_ali_3d`, which are not connected to a boxer yet.

## Our calls, for you to check

- **Coach is not the beginner.** A coach should have good form, so he is calm and slow instead. Amateur is the clear beginner.
- **A stumble is a real opening**, so beginners become slightly easier to beat.
- **Pro head movement makes clean hits a little harder**, mostly with real fists in VR.
- The numbers here are starting points, to be tuned by eye.
