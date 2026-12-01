# Tutorial Setup (the title screen's TUTORIAL: a practice map with pages and goals)

**What the player sees:**
- On the title screen, **TUTORIAL** (above PLAY) loads the tutorial ("TUTORIAL - Learn to survive").
- **The pages** open first. Seven pages: WELCOME, MOVING, HANDS AND ITEMS, CRAFT AND BUILD, BETTER GEAR, DAY AND NIGHT,
  THIS TUTORIAL. Each row shows the keys (drawn as key caps, or animated mouse pictures for mouse buttons) or the items'
  pictures next to what they do. The keys are **the player's own**: change Jump to J in the pause menu and the pages
  say J. The game is stopped while the pages are open.
  - **<** (bottom left) and **>** (bottom right), or the left / right arrow keys, turn the pages; the dots show where you are.
  - **DONE** (bottom middle) asks **"Are you sure you want to close the tutorial panel and start the tutorial?"** with a
    green **YES** and a red **NO**, and says how to see the pages again: press **P** for the pause menu, then
    **TUTORIAL PANEL**. Esc or P on the question = NO.
- **The practice map** (the same every time). The player starts in the grassland, facing the desert:
  - near the start: trees on the left, rocks on the right, two berry bushes between them, two **deer that stand
    still** (easy to hunt), a common and a rare chest;
  - the **grassland's cave** (copper and iron) to the right, about 100 m ahead;
  - straight ahead from about **250 m: the desert**: a chest of every kind and a cave with **gold** and iron;
  - from about **500 m: the snow**: spruces and pines (an Iron Axe chops them), berry bushes, chests and a cave with
    **diamonds** and gold;
  - the rest is filled like the new world (forests, rocks, more chests and berry bushes), inside a glowing barrier.
  - It's **always midday**: no monsters. Keep Inventory is on.
  - **Everything you use up grows back after 30 seconds** where it was (trees, rocks, ores, berry bushes, deer,
    chests), once you aren't standing on that spot. So the practice never runs out.
- **Goals at the top left** (under the health / hunger / stamina bars): 27 goals in the order a new player meets them,
  6 at a time. A finished goal gets a tick, turns green and makes room for the next one. A goal finished out of order
  says "Goal done: ..." at the bottom left. The count and a gold bar show how far you are.
- **The gold marker** (a pin with the place's name and distance, e.g. "Desert cave: Gold  240 m") shows where to go for
  the next goal that needs a place: the nearest tree, rock, berry bush, deer or chest; for ores the right cave (first
  the front of its entrance, then the ore inside); for something to craft, where its missing material is (an Iron
  Pickaxe without 6 Iron = the grassland cave; with everything in the bag the marker moves on to the next place). Off
  the screen or behind you, it waits at the screen's edge with an arrow pointing the way. Hidden while a menu is open.
- **When every goal is done:** **"TUTORIAL COMPLETE!"** asks to go to the **NEW GAME page** (YES, green) or keep
  practising (NO, red). The pause menu's **SKIP TUTORIAL** button then reads **FINISH TUTORIAL**.
- **The pause menu (P)** in the tutorial has two more buttons: **TUTORIAL PANEL** (the pages again) and **SKIP
  TUTORIAL** / **FINISH TUTORIAL** (to the title screen, straight on the NEW GAME page).

## Quick way: one click

1. Menu **Tools > World > Build Tutorial Scene**, then **Build**. It saves your open scenes first.
   It needs the new world (`Assets/Scenes/ProceduralGenerateScene.unity`, from **Tools > World > Build New World Scene**).
2. It does everything:
   - adds **Snow Berry Bushes** to the new world's spawn rules (berry bushes in the snow) and saves ProceduralGenerateScene;
   - makes the tutorial's UI (**Tools > UI > Build Tutorial UI**), the pause menu again (**Tools > UI > Build Pause
     Menu**: its tutorial buttons) and puts **TUTORIAL** on the title screen (in `TitleCanvas.prefab`, no rebuild);
   - copies ProceduralGenerateScene to `Assets/Scenes/TutorialScene.unity` and turns it into the practice map;
   - saves its light from the sky and adds it to **File > Build Settings**.
3. Test: open **MainTitleScene**, press **Play**, click **TUTORIAL**.

A tutorial built before the gold marker (1/12/2026) gets it from **Tools > UI > Build Tutorial UI** (Replace): the
scene's TutorialCanvas follows the prefab, nothing else needs building.

The old and new world have their own pages, **How to play** (`Docs/How To Play Setup.md`): the same window and script
with other words (deer run away there, unlike here). The tool removes them from the tutorial's copy.

Run it again whenever ProceduralGenerateScene changes (the tutorial is a copy of it). Changes made by hand in
TutorialScene are lost then: change the tool's **Things** table (`Editor/TutorialSceneBuilder.cs`) instead.

## What it makes

| File | What it is |
|---|---|
| `Assets/Scenes/TutorialScene.unity` | the tutorial (a copy of the new world with the changes below), last in Build Settings |
| `Assets/Prefabs/UI/Tutorial/TutorialCanvas.prefab` | the pages, the goals box and the two questions |
| `Assets/Scenes/TutorialScene/LightingData.asset` | its light from the sky (so shadows aren't black) |

What's different from the new world in TutorialScene:

| Object | Setting | Tutorial | New world |
|---|---|---|---|
| World Generator > WorldGenerator | **Seed** | 20261201 (the same land every time) | 0 (random) |
| | **New World On Death** | off (you come back at the start) | on |
| | **Content Distance** | 0 (nothing is let go: used-up things grow back where they were) | 500 |
| World Generator > **TutorialMap** (new) | everything | the practice map (below) | - |
| World Barrier (new) | Position, **Size**, **Height** | (0, 0, 320), 500 x 1140 m, 200 | none (endless) |
| AnimalSpawner objects | | removed (the practice deer are placed) | spawn deer herds |
| GameRules | **Do Daylight Cycle**, **Keep Inventory**, **Tool Test**, **Armor Test** | off, on, off, off | from GameScene |
| Directional Light > DaylightCycle | **Time Of Day** | 0.5 (12:00) | from GameScene |
| EnemySpawner (Marko's) | **Spawn At Night** | off | on |
| Main Camera | Rotation | (10, 0, 0): facing the desert | from GameScene |
| TutorialCanvas (new) | | the pages, goals and questions | - |

```
TutorialCanvas           <- Canvas (Sort Order 35), Canvas Scaler (1920 x 1080), Graphic Raycaster, TutorialPanel, TutorialGoals
  Goals                  <- the goals box, top left (its own Canvas, Sort Order -1: menus cover it)
    Header > GoalsTitle, GoalsCount     "TUTORIAL GOALS", "3 / 27"
    GoalsBar > Fill      <- the gold progress bar
    GoalList > GoalTemplate (switched off: Box, Tick, Text)
    GoalsNote            <- "Used-up things grow back after 30 s. P: pause menu."
  Nav                    <- the gold marker (switched off until there's a place): Pin (its tip on the place), Arrow
                            (at the screen's edge, turned toward the place), LabelBox > Label + Distance
  Panel                  <- the pages (switched off): Backdrop, Window > PageTitle, PageCount, TitleLine, Intro, Body,
                            Templates (switched off: Row > Keys + Text, KeyCap > Label, Word, Picture, MouseLeft,
                            MouseRight, MouseMiddle, MouseWheel), Dots > DotTemplate, PrevButton, NextButton, DoneButton
  Confirm                <- "START THE TUTORIAL?" (switched off): Backdrop, Box > ConfirmTitle, ConfirmText, YesButton, NoButton
  Complete               <- "TUTORIAL COMPLETE!" (switched off): Backdrop, Box > Trophy, CompleteTitle, CompleteText, YesButton, NoButton
```

## The goals

| # | Goal | Done when |
|---|---|---|
| 1 | Look around with the mouse | the camera turned 120 degrees (while playing) |
| 2 | Walk | 8 m walked |
| 3 | Sprint | 1 s of sprinting |
| 4 | Jump | a jump (PlayerJump.Jumped) |
| 5 | Switch the camera view (V) | first / third person changed |
| 6 | Open the pause menu (P) | the pause menu opened |
| 7 | Chop a tree for Wood | Wood in the inventory |
| 8 | Pick a hotbar slot | the selected hotbar slot changed (1 - 8 or the wheel) |
| 9 | Open the inventory (Tab) | the inventory opened |
| 10 | Open the inventory's Crafting tab | its Crafting page showed |
| 11 | Craft Planks | Plank in the inventory |
| 12 | Craft a Wooden Pickaxe | WoodenPickaxe |
| 13 | Mine a rock for Stone | Stone |
| 14 | Craft a Stone Pickaxe | StonePickaxe |
| 15 | Pick berries (E) | Berry |
| 16 | Eat (berries in the hotbar, right click) | something eaten (ItemConsumer.Consumed) |
| 17 | Hunt a deer for Meat | Meat |
| 18 | Open the build menu (B) | the build menu opened |
| 19 | Open a chest and buy a perk | a perk owned (PlayerPerks) |
| 20 | Mine Copper in the grassland cave | Copper |
| 21 | Mine Iron in the grassland cave | Iron |
| 22 | Craft a piece of armor | an armor piece in the inventory (or worn) |
| 23 | Wear it (Gear tab) | any armor worn |
| 24 | Craft an Iron Pickaxe | IronPickaxe |
| 25 | Mine Gold in the desert cave | Gold |
| 26 | Craft a Gold Pickaxe | GoldPickaxe |
| 27 | Mine a Diamond in the snow cave | Diamond |

The key names in the goals come from the player's keys too. To change the goals, edit `MakeGoals()` in
`Assets/Script/Tutorial/TutorialGoals.cs` (the goal's words, how it's checked and, for items, the Item Id).

## How it works

| Part | Where | What it does |
|---|---|---|
| **TutorialMap** | World Generator object | Read by the WorldGenerator instead of its random world: the biomes in strips straight ahead (grassland, desert from **Desert From** 250 m, snow from **Snow From** 500 m, blending over **Blend** 60 m, edges bending by **Wiggle** 25 m; no rocky hills), only the **Chunks** (3 x 5 chunks of 256 m), the **Caves** (one per biome: the middle-sized cave, filled with that biome's ores) and the **Things**, the start at **Start Spot**, and **Regrow Seconds** (30). While it exists, `WildAnimal.StandStill` is on: every animal stays where it was put. |
| **WorldGenerator** | World Generator object | With a TutorialMap: no chunks outside its Chunks, its caves and things instead of random caves (the scattered things keep away from them), and **regrowing**: every 0.2 s it remakes each remembered thing that has been gone for Regrow Seconds, once the player is more than 4 m away (game time: it waits while the game is stopped). |
| **TutorialPanel** | TutorialCanvas | The pages. Opens by itself after the fade-in (**Show On Start**); the game stops, the mouse is free, the player's keys do nothing. The words are in `Pages()`; the pictures are found in **Items** (by Item Id) and **Pictures** (by name). |
| **TutorialNavigator** | TutorialCanvas | The gold marker. Every 0.4 s it asks TutorialGoals what the goals not done yet need (`WantedNow`, in order: an Item Id, food or a chest; key and menu goals need no place) and points at the first one with a place: trees / rocks / deer = the nearest ResourceNode dropping that item, berries and food = the nearest BerryBush with berries, a chest = the nearest unopened PerkChest, Copper / Iron / Gold / Diamond = the nearest of TutorialMap's caves that has it (grassland: copper, iron; desert: gold, iron; snow: diamonds, gold), something to craft = the first thing its recipe still needs (followed up to 4 steps: Stone Pickaxe -> Wooden Pickaxe -> Plank -> Wood). Each frame it puts Nav over that point on the screen (2 m above it), or at the screen's edge with the Arrow when it's off the screen or behind the camera. |
| **TutorialGoals** | TutorialCanvas | The goals box, the "Goal done" messages and "TUTORIAL COMPLETE!". Being in a scene is what makes it the tutorial (`TutorialGoals.Active`): GameSetup puts no New Game choices into it, and the pause menu shows its tutorial buttons. |
| **PauseMenu** | PauseCanvas | In the tutorial: TUTORIAL PANEL (`TutorialPanel.ShowAgain()`) and SKIP / FINISH TUTORIAL (`TutorialGoals.GoToNewGame()`). |
| **TitleMenu** | TitleCanvas | TUTORIAL loads **Tutorial Scene** ("TutorialScene"). Coming back from the tutorial, it opens straight on the New Game page (`TitleMenu.OpenNewGameNext`). |

## Settings

| Where | Setting | What it does |
|---|---|---|
| World Generator > TutorialMap | **Desert From**, **Snow From** | where the desert / snow start, meters straight ahead (250 / 500) |
| | **Blend**, **Wiggle** | how wide the change between biomes is (60 m: the snow is up to 40 m higher than the desert), how much the edge bends (25 m) |
| | **Chunks** | which chunks exist (x -1, y -1, w 3, h 5 = 768 x 1408 m). Keep the World Barrier about 130 m inside them, so the end of the land stays hidden in the mist |
| | **Start Spot** | where the player starts (0, 0) |
| | **Regrow Seconds** | how long a used-up thing takes to grow back (30; 0 = never) |
| | **Caves** | Spot (at least 27 m inside its chunk: the Scene view and the Console say if not), Biome (Grassland / Desert / Snow), Turn (which way the entrance faces: 0 = +z, 90 = +x, -90 = -x) |
| | **Things** | Prefab, Spot (x, z), Turn, Lift. Select the object to see them as green dots in the Scene view |
| TutorialCanvas > TutorialPanel | **Show On Start**, **Open Delay** | open the pages by themselves, how long after the fade-in |
| | **Key Color**, **Dot On / Off Color**, **Off Button Alpha** | the look |
| TutorialCanvas > TutorialGoals | **Shown At Once** | how many goals the box lists (6) |
| | **Done Seconds**, **Done Color** | how long a ticked goal stays, its color |
| | **Tell Hidden Goals** | "Goal done: ..." for goals finished out of order |
| | **Look Degrees**, **Walk Meters**, **Sprint Seconds** | how much counts for those goals (120, 8, 1) |
| | **Title Scene**, **Complete Delay** | where the NEW GAME page is (MainTitleScene), the wait before "TUTORIAL COMPLETE!" (1.5 s) |
| | **Armor To Craft** | the armor piece the marker leads to for "Craft a piece of armor" (CopperGloves: 3 Copper, the cheapest) |
| TutorialCanvas > TutorialNavigator | **Edge Margin**, **Top Margin** | how far from the screen's edges the marker stays while the place is off the screen (70 px; 150 at the top, for its words) |
| | **Arrow Distance**, **Marker Height**, **Pulse Speed**, **Pulse Size**, **Here Distance** | the arrow's distance from the pin, how high above the place the pin points (2 m), its pulse, when it says "here" (4 m) |
| | **Cave Entrance**, **Cave Reach** | from outside a cave it points at the front of its entrance (11 m from its middle); closer than 16 m to the middle, at the ore inside |
| | **Search Every** | how often it looks for the nearest place again (0.4 s) |

## Changing the pages

The words are in `Pages()` in `Assets/Script/Tutorial/TutorialPanel.cs`, one `.Add(pictures, words)` per row:
- in the **words**, `{Jump}` becomes the player's key for that job (any KeyAction name; `{Pause}` = the pause key),
  in gold; `{Regrow}` becomes the regrow seconds;
- in the **pictures**, separated by spaces: `{Jump}` = a key cap (a mouse picture if it's a mouse button),
  `#MouseLeft` / `#MouseRight` / `#MouseMiddle` / `#MouseWheel` = a mouse picture, `@Wood` = an item's picture (it
  must be in TutorialPanel's **Items**: add its Item Id to `ItemIds` in `Editor/TutorialUIBuilder.cs`), `%Coin` = a
  picture from **Pictures** (Tick, Coin, Moon, Trophy, Hunger, Heart, Armor), `=Esc` = a key cap with those letters,
  `~or` = a small word.
A page has room for 6 rows.

## By hand (instead of the tool)

1. Run **Tools > UI > Build Tutorial UI** (the canvas prefab) and **Tools > UI > Build Pause Menu** (its tutorial
   buttons).
2. In the Project window select `Assets/Scenes/ProceduralGenerateScene`, **Ctrl + D**, rename the copy `TutorialScene`,
   open it.
3. **World Generator** object: WorldGenerator **Seed** 20261201, untick **New World On Death**, **Content Distance** 0.
   **Add Component > TutorialMap** (its caves are filled in); add **Things** (a prefab and a spot each, e.g. TreeNode at
   (-9, 14), StoneNode at (10, 10), BerryNode at (-4, 22), DeerNode at (-6, 46), Chest at (-5, 64)).
4. Delete every **AnimalSpawner - ...** object.
5. **GameRules**: untick **Do Daylight Cycle**, tick **Keep Inventory**, untick **Tool Test** and **Armor Test**.
   Directional Light > DaylightCycle **Time Of Day** 0.5. EnemySpawner: untick **Spawn At Night**. Main Camera
   Rotation (10, 0, 0).
6. **GameObject > Create Empty**, name it `World Barrier`, Position (0, 0, 320), **Add Component > WorldBarrier**,
   Size (500, 1140), Height 200.
7. Drag `Assets/Prefabs/UI/Tutorial/TutorialCanvas.prefab` into the Hierarchy. Save.
8. **Tools > World > Set Up Sky Lighting** (its light from the sky).
9. **File > Build Settings > Add Open Scenes**.
10. The title screen's button: **Tools > UI > Build Main Title Scene** (it has TUTORIAL now).

## Testing

1. Open **MainTitleScene**, Play, click **TUTORIAL**: the "TUTORIAL" card, then the pages.
2. Turn the pages with **>** and the arrow keys; **<** is faded on the first page, **>** on the last. The keys show as
   key caps (W A S D, Left Shift, Space, V, P...), the mouse buttons as moving mouse pictures, the items as pictures.
3. **DONE**: the question, YES green, NO red. NO (or Esc): back to the pages. YES: the game starts, the goals show
   at the top left.
4. Look around and walk: the first goals tick, turn green and make room for the next.
5. Chop a tree, step away, wait 30 s: it grows back. Hit a deer: it doesn't run.
6. Press **P**: the pause menu shows **TUTORIAL PANEL** and **SKIP TUTORIAL**. TUTORIAL PANEL: the pages again.
7. In the pause menu, KEY BINDINGS: change Jump to J. Open the pages again: the MOVING page and the Jump goal say J.
8. Quick end: select TutorialCanvas while playing, TutorialGoals' **⋮ > Test: Finish Every Goal**: "TUTORIAL
   COMPLETE!" opens. NO: back to the game; P: the button reads **FINISH TUTORIAL**. Click it: the title screen opens on
   the NEW GAME page.
9. Walk straight ahead: the desert from about 250 m, the snow from about 500 m, then the barrier.
10. The gold marker: after the pages, it floats over the nearest tree with its distance. Turn around: it moves to the
    screen's edge with an arrow. Open the inventory: it hides.
11. The far caves: TutorialGoals' **⋮ > Test: Skip To The Desert Goal** (ticks every goal before "mine Gold", gives
    nothing): the marker says "Desert cave: Gold" and leads to the front of the desert cave's entrance; step inside
    and it moves onto a gold rock. (You need an Iron Pickaxe to mine it.)

## Problems

| Problem | Why / fix |
|---|---|
| TUTORIAL does nothing (the Console says it isn't in Build Settings) | Run **Tools > World > Build Tutorial Scene** (it adds the scene to Build Settings). |
| No TUTORIAL button on the title screen | The title screen was made before 1/12/2026 and the tool hasn't run: run **Tools > World > Build Tutorial Scene** (or **Tools > UI > Build Main Title Scene**). |
| No pages, no goals | The scene has no TutorialCanvas: run the tool again, or drag `TutorialCanvas.prefab` in. |
| A key shows as "-" | That job has no key: set one on the KEY BINDINGS page. |
| An item shows as a word instead of a picture | Its Item Data wasn't found when the UI was built: check the Console after **Tools > UI > Build Tutorial UI** ("missing: item ..."). |
| The map isn't the same every time | WorldGenerator's **Seed** is 0: set it (the tool uses 20261201). |
| Things don't grow back | TutorialMap's **Regrow Seconds** is 0, or you're standing on the spot (it waits until you're 4 m away), or the game is paused. |
| The deer run away | The scene has no TutorialMap (it switches Stand Still on): run the tool again. |
| The edge of the land shows past the barrier | The barrier is too close to the end of the chunks: keep about 130 m of land behind it (TutorialMap's **Chunks**). |
| Monsters at night | DoDaylightCycle was switched on: GameRules > untick **Do Daylight Cycle** (the tutorial stays at midday). |
| No gold marker | The tutorial's UI was built before 1/12/2026: **Tools > UI > Build Tutorial UI** (Replace). It's also hidden while a menu is open, and when the next goals need no place (keys, menus, crafting with everything in the bag). |
| The marker points at a cave I already emptied | Its rocks grow back after 30 s: it says "... grows back soon" and points at the cave's middle until they're back. |
