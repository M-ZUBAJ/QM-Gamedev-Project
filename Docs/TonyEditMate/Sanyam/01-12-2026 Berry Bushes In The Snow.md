# Tony's change to Sanyam's spawn rules, 1/12/2026: berry bushes in the snow

**Why:** Tony asked for berries on the new world's snow (the tutorial's snow has berry bushes too). Until now only the
grassland had them, so a player far out in the snow had nothing to eat but meat.

**Your script `World/ObjectScatter.cs` is NOT changed.** One rule is added to the ObjectScatter on the **Scatter** object
in `Assets/Scenes/ProceduralGenerateScene.unity` (the new world), and so also in `Assets/Scenes/TutorialScene.unity`,
which is a copy of it. GameScene (the old world) has no snow and is not changed.

| Rule | Where in the list | Setting | Value |
|---|---|---|---|
| **Snow Berry Bushes** (new) | right behind your **Berry Bushes** | everything | a copy of your Berry Bushes rule (the bush prefab, Y Offset, Min Strength, Max Slope, Min Spacing, Spacing Group, Clearance, sizes) |
| | | Count | **60** (your Berry Bushes has 150) |
| | | Terrain Layer | the **snow** texture (2 in the new world) |

- In the new world the counts are shared out per piece of land (Tony's WorldGenerator: count x snow area / Rules Area
  400,000 m²): a full 256 m snow square gets about 10 berry bushes (a grassland square about 25). Rules on the snow
  texture only grow in the snow biome, not on the rocky hills' snowy tops.
- Nobody added it by hand: Tony's **Tools > World > Build Tutorial Scene** adds it to ProceduralGenerateScene (and
  saves it) before copying that scene, and **Tools > World > Build New World Scene** adds it when it rebuilds the new
  world. Both add it only once (never a second copy) and never change your Berry Bushes rule.

**To undo:** select **Scatter** in ProceduralGenerateScene, open **Rules**, right-click **Snow Berry Bushes** > Delete
Array Element, save. (Tony's builders would add it again: remove `AddSnowBerries` from `Editor/NewWorldBuilder.cs` too.)
