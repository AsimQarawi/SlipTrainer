# How to add a boxer

Every boxer is one file in `Assets/Boxers`. The game lists all of them in **Training** and in **Fight**, easiest first. Their pictures in the menu are taken from the 3D body when the game starts.

## Change how a boxer fights

1. In Unity, open `Assets/Boxers` and click a boxer.
2. Change the values in the Inspector. Hold the mouse over a name to see what it does.
3. Press Play. You do not have to rebuild the scene for this. (If you change **difficulty**, **body** or **height**, choose **Slip Trainer > Rebuild Scene with All Boxers**.)

| Group | What it sets |
|---|---|
| Who they are | Name, a short label, a description, difficulty dots, 3D body, height |
| Movement | **Skill** (0 beginner, 1 pro) sets stance, balance and footwork, **energy** how much they bounce, **guard** where they hold their hands |
| Speed | How fast punches land, how fast they walk, the rest between attacks |
| Power | Health one clean punch takes, how soon they get up |
| Distance | Whether they stay outside your reach or come inside it |
| Defence | How often they stop your punch, slip or block it, and hit back |
| Combos | Punches in a row. One is picked at random. List a favourite twice to see it more |
| Counters | What they throw back after stopping your left or right hand |

The practice speed (Beginner to Champion) is chosen in the menu and works with every boxer. In practice, every punch comes at least twice, and the other half follows the boxer's combos.

## Add a new boxer with a new 3D body

1. Make the 3D body and download it as a **GLB** file. It needs:
   - a whole person, standing straight, arms out to the sides (A-pose)
   - **textures** (PNG or JPG inside the file)
   - a **skeleton** (rigging) for a person
   - about 30,000 triangles, so it runs well on the headset
2. In Unity choose **Slip Trainer > Add a Boxer...**
3. Choose the GLB, type a file name such as `Lightning`, and press **Add this boxer**.
4. The new file is selected. Set the name, speed, power, combos and counters.

If a model cannot be used, the window says why and nothing is changed. The game puts its own gloves on every body: red on the left hand, blue on the right.

## Give a boxer a different body

In the same window press **New body** next to the boxer, choose the GLB, and press the button. The style stays the same.

## Add a boxer without a new body

Select a boxer file, press Ctrl+D, rename it, and change the values. Then choose **Slip Trainer > Rebuild Scene with All Boxers**.

## Put it in the game and on the headset

Close Play mode, then choose **Slip Trainer > Build Windows Game** or **Build Headset App (Quest)**.
