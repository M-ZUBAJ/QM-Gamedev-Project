/*
First Date: 1/12/2026
Date: 1/12/2026
Author: Tony
Use by: Nothing to set up. It's an Editor tool (it's in an "Editor" folder, so it is not part of the game).
Unity Editor: Menu Tools > World > Build Tutorial Scene (it asks first). Run it again whenever ProceduralGenerateScene
              changes (it's made from it), or to change the practice map: edit the Things table below, or the
              TutorialMap on the scene's World Generator object (but changes made by hand in TutorialScene are lost when
              this runs again). Needs ProceduralGenerateScene (Tools > World > Build New World Scene).
              Guide: Docs/Tutorial Setup.md
Purpose: Makes the title screen's TUTORIAL: Assets/Scenes/TutorialScene.unity, a copy of the new world
         (ProceduralGenerateScene) turned into a small practice map that is the same every time:
           - ProceduralGenerateScene first gets berry bushes in the snow (Snow Berry Bushes, NewWorldBuilder), so the
             new world and the tutorial both have them;
           - the World Generator: a fixed Seed (the same land every time), no new world on death (the player comes back
             at the start), never lets go of far things (they stay as the player left them), plus a TutorialMap: the
             biomes straight ahead (grassland, desert from 250 m, snow from 500 m), only 3 x 5 chunks, a cave in each
             biome near the path and the practice things in the Things table below (trees, rocks, berry bushes, deer
             that stand still, chests), and everything used up grows back after 30 s;
           - a World Barrier around the practice area (500 x 1140 m), well inside the land, so its end stays hidden;
           - no deer spawners (the practice deer are placed), always midday (GameRules: Do Daylight Cycle off, the
             sun at 12:00), no monsters at night either (the EnemySpawner's Spawn At Night off), Keep Inventory on, no
             test kits (the player crafts everything), the camera facing +z (toward the desert);
           - the tutorial's UI (Tools > UI > Build Tutorial UI: its pages, goals and questions; the new world's How to
             play pages, if the copy has them, are removed), the pause menu again
             (Tools > UI > Build Pause Menu: its TUTORIAL PANEL / SKIP TUTORIAL buttons), and the title screen's
             TUTORIAL button (TitleSceneBuilder.AddTutorialButton);
           - its own sky light (like Tools > World > Set Up Sky Lighting), and a place in Build Settings.
Requirement: TutorialSceneBuilder.cs x-> NewWorldBuilder.cs, TutorialUIBuilder.cs, PauseMenuBuilder.cs, TitleSceneBuilder.cs, SkyLightingSetup.cs, TutorialMap.cs, TutorialPanel.cs, WorldGenerator.cs, WorldBarrier.cs, AnimalSpawner.cs, GameRules.cs, DaylightCycle.cs, EnemySpawner.cs, CameraController.cs, UIBuildHelper.cs, MenuOrder.cs
*/

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UIBuildHelper;    // MakeEventSystemIfMissing

public static class TutorialSceneBuilder
{
    // ===== Fields =====
    const string ToolName = "Build Tutorial Scene";
    const string SourcePath = "Assets/Scenes/" + NewWorldBuilder.NewSceneName + ".unity";
    public const string SceneName = "TutorialScene";
    const string ScenePath = "Assets/Scenes/" + SceneName + ".unity";
    const int Seed = 20261201;   // the same land every time (any number but 0)

    // The World Barrier: x -250 .. 250, z -250 .. 890. The land (3 x 5 chunks of 256 m) reaches x 384 and z -384 .. 1024,
    // so there's about 130 m of land behind the barrier: more than the 100 m view distance, the edge stays hidden.
    static readonly Vector3 BarrierAt = new Vector3(0f, 0f, 320f);
    static readonly Vector2 BarrierSize = new Vector2(500f, 1140f);
    const float BarrierHeight = 200f;

    // The practice things near the path (name for the list, prefab file name, x, z, turn). The player starts at 0, 0
    // facing +z: trees on the left, rocks on the right, berry bushes between, two deer and two chests further on, the
    // grassland's cave at 45, 95 (TutorialMap's caves); in the desert (z 250 - 500) chests of every kind and its cave at
    // -45, 330; in the snow (z 500 on) spruces and pines (an Iron Axe chops them), berry bushes, chests and its cave at
    // 45, 600. Things closer than 8 m to the start would sit in its cleared circle.
    static readonly (string name, string prefab, float x, float z, float turn)[] Things =
    {
        ("Tree", "TreeNode", -9f, 14f, 30f),
        ("Oak", "TreeNode Oak", -15f, 20f, 110f),
        ("Birch", "TreeNode Birch", -10f, 27f, 200f),
        ("Tree", "TreeNode", -17f, 33f, 290f),
        ("Rock", "StoneNode", 10f, 10f, 0f),
        ("Rock", "StoneNode", 15f, 17f, 70f),
        ("Rock", "StoneNode", 9f, 24f, 140f),
        ("Berry bush", "BerryNode", -4f, 22f, 0f),
        ("Berry bush", "BerryNode", 4f, 30f, 90f),
        ("Deer", "DeerNode", -6f, 46f, 120f),
        ("Deer", "DeerNode", 8f, 50f, 240f),
        ("Chest", "Chest", -5f, 64f, 180f),
        ("Rare chest", "Rare Chest", 5f, 64f, 180f),

        ("Desert chest", "Chest", 4f, 290f, 180f),
        ("Desert rare chest", "Rare Chest", -10f, 375f, 180f),
        ("Desert epic chest", "Epic Chest", 10f, 420f, 180f),
        ("Desert legendary chest", "Legendary Chest", 0f, 465f, 180f),

        ("Snow pine", "TreeNode Snow Pine", -10f, 540f, 0f),
        ("Snow spruce", "TreeNode Snow Spruce", 12f, 548f, 90f),
        ("Tall snow pine", "TreeNode Tall Snow Pine", -15f, 562f, 180f),
        ("Snow berry bush", "BerryNode", 6f, 530f, 45f),
        ("Snow berry bush", "BerryNode", -6f, 575f, 135f),
        ("Snow rare chest", "Rare Chest", -8f, 640f, 180f),
        ("Snow epic chest", "Epic Chest", 8f, 660f, 180f),
    };

    // ===== My methods =====
    [MenuItem("Tools/World/Build Tutorial Scene", false, MenuOrder.BuildTutorialScene)]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(ToolName, "Stop Play first.", "OK");
            return;
        }
        if (!CheckTMP(ToolName)) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourcePath) == null)
        {
            EditorUtility.DisplayDialog(ToolName, "There's no " + SourcePath + " to make the tutorial from. Run Tools > " +
                                        "World > Build New World Scene first.", "OK");
            return;
        }
        bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
        if (!EditorUtility.DisplayDialog(ToolName,
                "This makes " + ScenePath + ", the title screen's TUTORIAL:\n\n" +
                "- a copy of the new world (ProceduralGenerateScene) with a small practice map that is the same every " +
                "time: grassland, then the desert (from 250 m) and the snow (from 500 m) straight ahead, a cave in each, " +
                "practice trees, rocks, berry bushes, deer that stand still and chests near the path, all growing back " +
                "30 s after they are used up, inside a barrier\n" +
                "- always midday, no monsters, Keep Inventory on\n" +
                "- the tutorial's pages, goals and questions (Tools > UI > Build Tutorial UI)\n" +
                "- the pause menu again (its TUTORIAL PANEL / SKIP TUTORIAL buttons) and the title screen's TUTORIAL button\n" +
                "- berry bushes in the new world's snow (ProceduralGenerateScene is saved with them)\n" +
                "- its sky light and a place in Build Settings\n\n" +
                (exists ? "It replaces the TutorialScene you have (changes made by hand there are lost).\n\n" : "") +
                "Continue?", "Build", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;   // unsaved changes: save them, or stop
        string reopen = SceneManager.GetActiveScene().path;

        // 1. Berry bushes in the new world's snow (saved there, so the copy has them too).
        Scene source = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Single);
        string berries = NewWorldBuilder.AddSnowBerries(source);
        if (source.isDirty) EditorSceneManager.SaveScene(source);

        // 2. The UI: the tutorial's canvas, the pause menu's tutorial buttons, the title screen's TUTORIAL button.
        GameObject canvas = TutorialUIBuilder.SavePrefab(out string uiReport);
        if (canvas == null)   // no UI = no tutorial: stop before the scene is made
        {
            EditorUtility.DisplayDialog(ToolName, "Stopped: the tutorial's UI couldn't be saved. " + uiReport, "OK");
            return;
        }
        PauseMenuBuilder.SavePrefab();
        string title = TitleSceneBuilder.AddTutorialButton();

        // 3. The copy, made into the practice map.
        CopyScene(exists);
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        List<string> report = new List<string>();
        report.Add(SetUpGenerator(scene));
        report.Add(AddBarrier(scene));
        report.Add(RemoveSpawners(scene));
        report.Add(SetUpRules(scene));
        report.Add(AddCanvas(scene, canvas));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        string light = SkyLightingSetup.SaveSkyLight(scene);
        AddToBuildSettings();

        if (!string.IsNullOrEmpty(reopen) && reopen != ScenePath) EditorSceneManager.OpenScene(reopen, OpenSceneMode.Single);

        string summary = ScenePath + " made from " + NewWorldBuilder.NewSceneName + ". " + string.Join(" ", report) +
                         " Snow berries: " + berries + ". UI: " + uiReport + " Pause menu: saved with its tutorial buttons. " +
                         "Title screen: " + title + ". Sky light: " + (light ?? "not saved (see the Console)") + ".";
        Debug.Log(ToolName + ": " + summary);
        EditorUtility.DisplayDialog(ToolName, "Done. " + summary + "\n\nTest: open MainTitleScene, press Play, click TUTORIAL.", "OK");
    }

    // The new world copied to the tutorial's file. An existing file is overwritten but keeps its ID (.meta), so Build
    // Settings stays linked.
    static void CopyScene(bool exists)
    {
        if (exists)
        {
            File.Copy(SourcePath, ScenePath, true);
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
        }
        else AssetDatabase.CopyAsset(SourcePath, ScenePath);
    }

    // The World Generator: the same land every time, the player comes back at the start, nothing is let go, plus the
    // TutorialMap with its things.
    static string SetUpGenerator(Scene scene)
    {
        WorldGenerator generator = Find<WorldGenerator>(scene);
        if (generator == null) return "NO World Generator in the copy: the tutorial has no land!";
        SerializedObject so = new SerializedObject(generator);   // the names in quotes must match WorldGenerator's fields
        so.FindProperty("seed").intValue = Seed;
        so.FindProperty("newWorldOnDeath").boolValue = false;
        so.FindProperty("contentDistance").floatValue = 0f;   // 0 = never let go: used-up things grow back where they were
        so.ApplyModifiedPropertiesWithoutUndo();

        TutorialMap map = generator.GetComponent<TutorialMap>();
        if (map == null) map = generator.gameObject.AddComponent<TutorialMap>();
        SerializedObject mapSo = new SerializedObject(map);   // the names in quotes must match TutorialMap's fields
        SerializedProperty list = mapSo.FindProperty("things");
        list.ClearArray();
        List<string> missing = new List<string>();
        foreach ((string name, string prefabName, float x, float z, float turn) in Things)
        {
            GameObject prefab = FindPrefab(prefabName);
            if (prefab == null)
            {
                if (!missing.Contains(prefabName)) missing.Add(prefabName);
                continue;
            }
            list.InsertArrayElementAtIndex(list.arraySize);
            SerializedProperty thing = list.GetArrayElementAtIndex(list.arraySize - 1);
            thing.FindPropertyRelative("name").stringValue = name;
            thing.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            thing.FindPropertyRelative("spot").vector2Value = new Vector2(x, z);
            thing.FindPropertyRelative("turn").floatValue = turn;
            thing.FindPropertyRelative("lift").floatValue = 0f;
        }
        mapSo.ApplyModifiedPropertiesWithoutUndo();

        // The camera faces +z (CameraController starts from its turn): the player looks toward the desert.
        CameraController view = Find<CameraController>(scene);
        if (view != null) view.transform.rotation = Quaternion.Euler(10f, 0f, 0f);

        return "World Generator: seed " + Seed + ", the start again after dying, nothing let go; TutorialMap with " +
               list.arraySize + " practice things" + (missing.Count > 0 ? " (MISSING prefabs: " + string.Join(", ", missing) + ")" : "") + ".";
    }

    // The barrier around the practice area (the copy of the new world has none).
    static string AddBarrier(Scene scene)
    {
        WorldBarrier barrier = Find<WorldBarrier>(scene);
        if (barrier == null)
        {
            GameObject go = new GameObject("World Barrier");   // made in the active scene (the tutorial, just opened)
            if (go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);
            barrier = go.AddComponent<WorldBarrier>();
        }
        barrier.transform.SetPositionAndRotation(BarrierAt, Quaternion.identity);
        barrier.transform.localScale = Vector3.one;
        SerializedObject so = new SerializedObject(barrier);   // the names in quotes must match WorldBarrier's fields
        so.FindProperty("size").vector2Value = BarrierSize;
        so.FindProperty("height").floatValue = BarrierHeight;
        so.ApplyModifiedPropertiesWithoutUndo();
        return "World Barrier " + BarrierSize.x + " x " + BarrierSize.y + " m.";
    }

    // No deer spawners (the practice deer are placed and stand still), no human spawner (if this branch has one).
    static string RemoveSpawners(Scene scene)
    {
        int removed = 0;
        foreach (AnimalSpawner spawner in FindAll<AnimalSpawner>(scene))
        {
            Object.DestroyImmediate(spawner.gameObject);
            removed++;
        }
        foreach (GameObject top in scene.GetRootGameObjects())
        {
            if (top.name != "Human Spawner") continue;
            Object.DestroyImmediate(top);
            removed++;
        }
        return "Removed " + removed + " spawner" + (removed == 1 ? "" : "s") + ".";
    }

    // Always midday, no monsters, Keep Inventory on, no test kits.
    static string SetUpRules(Scene scene)
    {
        List<string> done = new List<string>();
        GameRules rules = Find<GameRules>(scene);
        if (rules != null)
        {
            SerializedObject so = new SerializedObject(rules);   // the names in quotes must match GameRules' fields
            so.FindProperty("doDaylightCycle").boolValue = false;
            so.FindProperty("keepInventory").boolValue = true;
            so.FindProperty("toolTest").boolValue = false;
            so.FindProperty("armorTest").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            done.Add("GameRules: no day / night, Keep Inventory, no test kits");
        }
        DaylightCycle sun = Find<DaylightCycle>(scene);
        if (sun != null)
        {
            SerializedObject so = new SerializedObject(sun);   // the names in quotes must match DaylightCycle's fields
            so.FindProperty("timeOfDay").floatValue = 0.5f;   // 12:00
            so.ApplyModifiedPropertiesWithoutUndo();
            done.Add("the sun at 12:00");
        }
        foreach (EnemySpawner spawner in FindAll<EnemySpawner>(scene))
        {
            SerializedObject so = new SerializedObject(spawner);   // Marko's script, its [Tony] Spawn At Night field
            so.FindProperty("spawnAtNight").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            done.Add("no monsters");
        }
        return done.Count > 0 ? string.Join(", ", done) + "." : "No GameRules / sun / spawner found.";
    }

    // The tutorial's canvas (and an EventSystem: the copy has one).
    static string AddCanvas(Scene scene, GameObject prefab)
    {
        if (prefab == null) return "NO tutorial canvas (see the Console).";
        // An old tutorial canvas, or the new world's How to play pages (the copy brings them; the tutorial has its own).
        foreach (GameObject top in scene.GetRootGameObjects())
            if (top.GetComponentInChildren<TutorialPanel>(true) != null) Object.DestroyImmediate(top);
        PrefabUtility.InstantiatePrefab(prefab, scene);
        MakeEventSystemIfMissing(ToolName);
        return "TutorialCanvas added.";
    }

    static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == ScenePath)) return;
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // The prefab whose file is called this (in any folder under Assets/Prefabs), or null.
    static GameObject FindPrefab(string fileName)
    {
        // Every word of the name must be in the file's name ("TreeNode Snow Pine" finds "TreeNode Tall Snow Pine" too),
        // so the exact name is checked below.
        foreach (string guid in AssetDatabase.FindAssets(fileName + " t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == fileName) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return null;
    }

    // The first T in the scene (switched off ones too), or null.
    static T Find<T>(Scene scene) where T : Component
    {
        List<T> all = FindAll<T>(scene);
        return all.Count > 0 ? all[0] : null;
    }

    static List<T> FindAll<T>(Scene scene) where T : Component
    {
        List<T> found = new List<T>();
        foreach (GameObject top in scene.GetRootGameObjects()) found.AddRange(top.GetComponentsInChildren<T>(true));
        return found;
    }
}
