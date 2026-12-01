# How To Play Setup (the pages that open when a game starts)

**What the player sees:**
- When a game starts (START GAME on the title screen, old world or new world), **How to play** opens after the fade-in:
  the same pages window as the tutorial's (`Docs/Tutorial Setup.md`), with key caps and mouse pictures drawn from the
  player's own keys, and item pictures. The game is stopped while it's open.
- Six pages:
  1. **HOW TO PLAY**: gather, craft, build, survive the nights, win after the days set on the NEW GAME page ("Survive 5
     days and nights to win": the number is the game's real goal).
  2. **THE OLD WORLD** or **THE NEW WORLD** (it finds out which by itself):
     - old world: the same hand-made land every game inside a glowing barrier, trees / rocks / bushes / chests / deer
       spread out anew each game, copper and iron rocks around the map, no gold or diamonds, dying = back at the start;
     - new world: an endless world made as you walk, grassland at the start, the desert from about 400 m and the snow
       from about 700 m (the World Generator's own numbers), what each biome's caves hold, dying = a brand-new world.
  3. **NOT LIKE THE TUTORIAL**: **deer run away** when you come close or hit them (in the tutorial they stood still),
     what you use up doesn't grow back (berry bushes regrow their berries), monsters come every night, no goals and no
     gold marker.
  4. **KEYS**: walk, sprint, jump, hit, open / pick, eat, the hotbar, the camera view and the pause menu.
  5. **BETTER GEAR**: the pickaxe chain (gold and diamonds only in the new world), armor, chests and coins.
  6. **THE NIGHTS**: which monster comes from which night, the turtle's shell, bear traps, hunger, and how to see
     these pages again.
- **<** / **>** (or the arrow keys) turn the pages; **DONE** closes them (no question).
- **Show at the start of every game** (tick box, bottom left; on): untick it and How to play stops opening by itself.
  It's saved on the computer.
- It opens **once per START GAME**: not again after Play Again, nor when the new world starts over after dying.
- **Pause menu (P) > HOW TO PLAY** opens the pages any time.

## Quick way: one click

1. Menu **Tools > UI > Build How To Play**, then **Build**. It saves your open scenes first.
2. That's it: it makes `Assets/Prefabs/UI/HowToPlay/HowToPlayCanvas.prefab` and puts it in every game scene in
   File > Build Settings except the tutorial (GameScene and ProceduralGenerateScene), and saves them.
3. The pause menu's HOW TO PLAY button needs the pause menu from 1/12/2026 (it's the same button the tutorial calls
   TUTORIAL PANEL): if it's missing, run **Tools > UI > Build Pause Menu** once.

Run it again any time: the prefab is made again, the scenes keep their one copy. Rebuilding the new world (**Tools >
World > Build New World Scene**) copies GameScene's How to play too. **Tools > World > Build Tutorial Scene** removes
it from the tutorial's copy (the tutorial has its own pages).

## What it makes

```
HowToPlayCanvas        <- Canvas (Sort Order 35), Canvas Scaler (1920 x 1080), Graphic Raycaster, TutorialPanel
                          (Page Set: How To Play, Ask Before Closing: off)
  Panel                <- switched off until it opens: Backdrop, Window > PageTitle, PageCount, TitleLine, Intro, Body,
                          Templates, Dots, PrevButton, NextButton, DoneButton,
                          ShowAtStart > Toggle (Checkmark) + Label "Show at the start of every game"
```

It's the tutorial's own script (`TutorialPanel`) with another page set, so the two look and work the same.

## How it works

| Part | What it does |
|---|---|
| **TutorialPanel** (Page Set How To Play) | Builds the How to play pages in `HowToPlayPages()`: the new world's page when the scene has a World Generator, else the old world's. In the words, `{Days}` = VictoryScreen's Days To Win (after the NEW GAME page's choice), `{DesertFrom}` / `{SnowFrom}` = the World Generator's Desert From / Snow From, `{Jump}` and the like = the player's keys. Opens after the fade-in when **Show On Start** is on, the tick box is on (PlayerPrefs `HowToPlay_ShowAtStart`) and it hasn't opened yet for this START GAME (`GameSetup.StartCount`). DONE closes it (Ask Before Closing off). |
| **GameSetup** | `StartCount` = how many times START GAME was pressed this session (0 when you press Play in a game scene). |
| **PauseMenu** | Its pages button shows whenever the scene has pages (`TutorialPanel.Exists`) and reads `TutorialPanel.ButtonLabel`: HOW TO PLAY here, TUTORIAL PANEL in the tutorial. SKIP TUTORIAL stays hidden outside the tutorial. |

## Changing the pages

The words are in `HowToPlayPages()` in `Assets/Script/Tutorial/TutorialPanel.cs`, written like the tutorial's (see
"Changing the pages" in `Docs/Tutorial Setup.md`: `{Key}` words, `@Item`, `%Picture`, `#MouseLeft` pictures). Up to 6
rows a page.

## By hand (instead of the tool)

1. Run **Tools > UI > Build Tutorial UI** once (the tutorial's canvas), then drag
   `Assets/Prefabs/UI/Tutorial/TutorialCanvas.prefab` into an empty scene, **unpack** it, delete **Goals**, **Nav**,
   **Confirm**, **Complete**, and the TutorialGoals and TutorialNavigator components.
2. On its TutorialPanel: **Page Set** How To Play, untick **Ask Before Closing**. Rename it `HowToPlayCanvas`.
3. Optional: in Panel > Window, a `ShowAtStart` object with a **Toggle** inside (UI > Toggle).
4. Save it as a prefab in `Assets/Prefabs/UI/HowToPlay`, then drag it into GameScene and ProceduralGenerateScene, save.

## Testing

1. Open MainTitleScene, Play, PLAY > START GAME (old world): after "DAY 1" the How to play pages open; the second page
   says THE OLD WORLD, the first one the NEW GAME page's days to win. Page 3 says deer run away.
2. DONE: the game starts. Walk up to a deer: it runs.
3. P > **HOW TO PLAY**: the pages again (no SKIP TUTORIAL button).
4. Die and respawn, or win and PLAY AGAIN: the pages don't open again. MAIN MENU > START GAME: they do.
5. New world: the second page says THE NEW WORLD (desert about 400 m, snow about 700 m). Die: a new world starts and
   the pages don't open again.
6. Untick **Show at the start of every game**, DONE, MAIN MENU > START GAME: no pages (P > HOW TO PLAY still works).
   Tick it again from there.
7. Change Jump to J (P > KEY BINDINGS), then P > HOW TO PLAY: the KEYS page says J.

## Problems

| Problem | Why / fix |
|---|---|
| No pages when the game starts | The scene has no HowToPlayCanvas: run **Tools > UI > Build How To Play**. Or "Show at the start of every game" was unticked: open them with P > HOW TO PLAY and tick it. |
| No HOW TO PLAY in the pause menu | The pause menu is older than 1/12/2026: **Tools > UI > Build Pause Menu**. |
| The pages open after every death in the new world | They shouldn't: they open once per START GAME. Pressing Play straight in a game scene counts as one start per Play. |
| The tutorial shows How to play instead of its own pages | Its scene was built from a new world that has How to play: run **Tools > World > Build Tutorial Scene** again (it removes them). |
| A key shows as "-" | That job has no key: set one on the KEY BINDINGS page. |
