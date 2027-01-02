# Rules for a boxer's 3D body (Quest 3)

Use this list when you make or buy a new body. To put it in the game, see [how-to-add-a-boxer.md](how-to-add-a-boxer.md).

## The limits

| Part | Use | Most |
|---|---|---|
| Triangles | 30,000 to 40,000 | 60,000 (the game warns above this) |
| Meshes and materials | 1 mesh, 1 material | |
| Colour, normal and roughness pictures | 2048 x 2048 | 2048 x 2048 |
| Skeleton joints | 22 to 30 | about 60 |
| Joints pulling one point of the skin | up to 4 | 4 |

These are this project's own targets, set well inside what Quest 3 can draw. Meta suggests 1.3 to 1.8 million triangles for the whole screen.

The game uses up to 4 joints for each point of the skin, also on the headset.

## The file

- One **GLB** file, with the pictures inside it as PNG or JPG.
- It must have colour pictures. Normal and roughness pictures are optional but look better.

## The body

- A whole person from head to feet, facing forward.
- A-pose: straight arms out to the sides, clear of the body, feet apart.
- Height 1.5 to 2.2 m is kept. Anything else is changed to 1.85 m.
- Bare fists are enough. The game puts its own gloves on.
- Nothing loose that would need to swing, such as a robe or long hair.

## The skeleton

The model must be rigged for a person, with these joints (Mixamo and Meshy names also work):

- Hips, Neck, Head
- At least 3 back joints between the hips and the neck
- Left and right: Shoulder, UpperArm, LowerArm, Hand
- Left and right: UpperLeg, LowerLeg, Foot, Toes

Fingers and face joints are not needed.

The arms bend better with these extra joints, for Left and Right: ShoulderHalf, ElbowHalf and ForearmTwist. They are optional. `Tools/repair_body.py` shows how our own bodies got them, in Blender.

## Settings for a 3D generator

- Target polygon count: 30,000 to 40,000 (triangles)
- Texture: on. PBR: on
- Pose: A-pose
- Rigging: on, humanoid skeleton
- Height: 1.8 m
- Download as GLB

## Check before you keep a new boxer

1. **Slip Trainer > Add a Boxer...** accepts the file.
2. Spar with the boxer on the headset. Look at the shoulders and elbows during hooks and uppercuts, and check that movement stays smooth.
