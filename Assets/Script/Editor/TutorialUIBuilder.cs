/*
First Date: 1/12/2026
Date: 1/12/2026
Author: Tony
Use by: Nothing to set up. It's an Editor tool (it's in an "Editor" folder, so it is not part of the game).
Unity Editor: Menu Tools > UI > Build Tutorial UI (it asks before replacing the prefab). It makes
              Assets/Prefabs/UI/Tutorial/TutorialCanvas.prefab; the tutorial scene's copy follows it. Tools > World >
              Build Tutorial Scene runs it too (and puts the canvas in the scene). With TutorialScene open and no
              TutorialCanvas in it, this menu also puts one in (Undo works; save the scene).
              Menu Tools > UI > Build How To Play (1/12/2026, it asks first): makes
              Assets/Prefabs/UI/HowToPlay/HowToPlayCanvas.prefab (the same pages window with the How to play pages and a
              "Show at the start of every game" tick box) and puts it in every game scene in Build Settings except the
              tutorial (GameScene, ProceduralGenerateScene), saving them.
              Needs TextMesh Pro's Essentials, the item Data files (Assets/Config/Items) and the mouse animations in
              Assets/UI/key.
              Guides: Docs/Tutorial Setup.md, Docs/How To Play Setup.md
Purpose: Builds the tutorial's UI in code (so it's the same every time):
           TutorialCanvas (Sort Order 35: over the HUD, the menus and the chest panels; under the pause menu, 40)
             + TutorialPanel (the pages), TutorialGoals (the goals) and TutorialNavigator (the gold marker), which find
               everything below by name:
             > Goals: the goals box at the top left, under the health / hunger / stamina bars (its own Canvas, Sort
               Order -1, so the inventory and other menus cover it): GoalsTitle + GoalsCount, GoalsBar > Fill, GoalList >
               GoalTemplate (Box, Tick, Text; switched off), GoalsNote;
             > Nav: the gold marker (switched off until there's a place to show): Pin (IconArt's map pin, its tip on
               the place), Arrow (shown at the screen's edge, turned toward the place), LabelBox > Label + Distance;
             > Panel (switched off): a dark Backdrop and the Window: PageTitle, PageCount, a gold line, Intro, Body (the
               rows go here), Templates (switched off: Row > Keys + Text, KeyCap > Label, Word, Picture and the four mouse
               pictures, each a UIAnimatedImage playing Assets/UI/key's animation), Dots > DotTemplate, < PrevButton
               (bottom left), > NextButton (bottom right), DONE (bottom middle);
             > Confirm (switched off): "START THE TUTORIAL?", the question, a green YES and a red NO;
             > Complete (switched off): a trophy, "TUTORIAL COMPLETE!", the question, a green YES and a red NO.
           TutorialPanel's Items (the pictures of Wood, Stone, the pickaxes, the ores...) and Pictures (tick, coin, moon,
           trophy, hunger, heart, armor, the marker's pin; drawn by IconArt) are filled in.
           HowToPlayCanvas (Sort Order 35) + TutorialPanel with Page Set How To Play and Ask Before Closing off:
             > Panel: the same window, plus Window > ShowAtStart (a Toggle and its Label, bottom left).
Requirement: TutorialUIBuilder.cs x-> TutorialPanel.cs, TutorialGoals.cs, TutorialNavigator.cs, TitleSceneBuilder.cs, IconArt.cs, UIAnimatedImage.cs, ButtonFX.cs, ItemData.cs, UIBuildHelper.cs, MenuOrder.cs
             TutorialUIBuilder.cs <-x TutorialSceneBuilder.cs
*/

using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UIBuildHelper;    // NewUI, Stretch, AddBox, AddText, NewCanvas, CheckTMP, MakeFolders, MakeEventSystemIfMissing

public static class TutorialUIBuilder
{
    // ===== Fields =====
    const string ToolName = "Build Tutorial UI";
    public const string PrefabPath = "Assets/Prefabs/UI/Tutorial/TutorialCanvas.prefab";
    const string CanvasName = "TutorialCanvas";
    const string TutorialSceneName = "TutorialScene";
    const string HowToPlayTool = "Build How To Play";
    public const string HowToPlayPath = "Assets/Prefabs/UI/HowToPlay/HowToPlayCanvas.prefab";
    const string HowToPlayName = "HowToPlayCanvas";
    const int SortOrder = 35;        // HUD 0, notifications 5, menus 10, chest panels 20 / 21, victory 30, pause 40
    const int GoalsSortOrder = -1;   // the goals box: under the HUD layer, so the inventory and the menus cover it

    // The goals box: under the HUD's bars (the stamina bar ends about 180 px from the top).
    const float GoalsX = 24f;
    const float GoalsTop = -196f;
    const float GoalsWidth = 440f;

    // The pages' window.
    static readonly Vector2 WindowSize = new Vector2(1400f, 860f);
    const float BodyTop = -190f;
    static readonly Vector2 BodySize = new Vector2(1280f, 530f);
    const float RowHeight = 76f;
    const float KeysWidth = 430f;

    // The items whose pictures the pages show (Item Ids = file names in Assets/Config/Items).
    static readonly string[] ItemIds =
    {
        "Wood", "Stone", "Berry", "Plank", "Meat", "Copper", "Iron", "Gold", "Diamond",
        "WoodenPickaxe", "StonePickaxe", "IronPickaxe", "GoldPickaxe", "DiamondPickaxe", "CopperChestplate",
    };

    // The mouse pictures (Assets/UI/key, the same as the build mode's hints).
    static readonly (string name, string file)[] Mice =
    {
        ("MouseLeft", "Assets/UI/key/MouseLeftClick.aseprite"),
        ("MouseRight", "Assets/UI/key/MouseRightClick.aseprite"),
        ("MouseMiddle", "Assets/UI/key/MouseMiddleClick.aseprite"),
        ("MouseWheel", "Assets/UI/key/MouseScrolling.aseprite"),
    };

    static readonly Color Gold = TitleSceneBuilder.Gold;
    static readonly Color SoftWhite = TitleSceneBuilder.SoftWhite;
    static readonly Color Dim = TitleSceneBuilder.Dim;
    static readonly Color WindowColor = new Color(0.07f, 0.08f, 0.11f, 0.97f);
    static readonly Color YesColor = new Color(0.18f, 0.62f, 0.32f);
    static readonly Color YesHover = new Color(0.32f, 0.85f, 0.45f);
    static readonly Color NoColor = new Color(0.78f, 0.22f, 0.2f);
    static readonly Color NoHover = new Color(1f, 0.4f, 0.35f);
    static readonly Color CapColor = new Color(0.9f, 0.91f, 0.95f);

    // ===== My methods =====
    [MenuItem("Tools/UI/Build Tutorial UI", false, MenuOrder.BuildTutorialUI)]
    static void BuildFromMenu()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(ToolName, "Stop Play mode first.", "OK");
            return;
        }
        if (!CheckTMP(ToolName)) return;
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        if (!EditorUtility.DisplayDialog(ToolName,
                (exists ? "Replace " : "Make ") + PrefabPath + "?\n\n" +
                "The tutorial's pages (keys, pictures, what the player can do), its goals at the top left and its two " +
                "questions (start the tutorial / tutorial complete). The tutorial scene's copy follows the prefab.",
                exists ? "Replace" : "Make", "Cancel"))
            return;

        GameObject prefab = SavePrefab(out string report);
        string placed = prefab != null ? PutInOpenScene(prefab) : null;
        Debug.Log(ToolName + ": " + report + (placed != null ? " " + placed : ""));
        EditorUtility.DisplayDialog(ToolName, report + (placed != null ? "\n\n" + placed : ""), "OK");
    }

    [MenuItem("Tools/UI/Build How To Play", false, MenuOrder.BuildHowToPlay)]
    static void BuildHowToPlayFromMenu()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(HowToPlayTool, "Stop Play mode first.", "OK");
            return;
        }
        if (!CheckTMP(HowToPlayTool)) return;
        List<string> scenes = GameScenes();
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(HowToPlayPath) != null;
        if (!EditorUtility.DisplayDialog(HowToPlayTool,
                "This makes the How to play pages: they open when a game starts (once per START GAME, while the player " +
                "leaves \"Show at the start of every game\" ticked) and from the pause menu's HOW TO PLAY.\n\n" +
                (exists ? "It replaces " + HowToPlayPath + ".\n" : "Saved as " + HowToPlayPath + ".\n") +
                "It's put in (and saves): " + (scenes.Count > 0 ? string.Join(", ", scenes.ConvertAll(System.IO.Path.GetFileNameWithoutExtension)) : "no game scene in Build Settings") +
                ".\n\nContinue?", "Build", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;   // unsaved changes: save them, or stop

        SceneSetup[] before = EditorSceneManager.GetSceneManagerSetup();
        GameObject prefab = SaveHowToPlayPrefab(out string report);
        List<string> done = new List<string>();
        if (prefab != null) foreach (string path in scenes) done.Add(PutHowToPlayIn(path, prefab));
        if (before.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(before);

        string summary = report + " " + (done.Count > 0 ? string.Join(" ", done) : "No game scene in Build Settings: drag HowToPlayCanvas into your scene.");
        Debug.Log(HowToPlayTool + ": " + summary);
        EditorUtility.DisplayDialog(HowToPlayTool, summary + "\n\nTest: Play GameScene: the pages open after the fade-in; P > HOW TO PLAY opens them again.", "OK");
    }

    // The How to play canvas: the pages window with the How to play pages and the start tick box, saved as its prefab
    // (overwriting the old one in place, so the scenes' copies stay linked). Returns the prefab, or null.
    public static GameObject SaveHowToPlayPrefab(out string report)
    {
        MakeFolders(FolderOf(HowToPlayPath));   // the folder only
        GameObject root = NewCanvas(HowToPlayName, SortOrder);
        List<string> missing = new List<string>();
        try
        {
            MakePanel(root.transform, missing, true);
            TutorialPanel panel = root.AddComponent<TutorialPanel>();
            SerializedObject so = new SerializedObject(panel);   // the names in quotes must match TutorialPanel's fields
            so.FindProperty("pageSet").enumValueIndex = (int)TutorialPanel.PageSet.HowToPlay;
            so.FindProperty("askBeforeClosing").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            FillPictures(panel, missing);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HowToPlayPath);
            report = "saved " + HowToPlayPath + (missing.Count > 0 ? " (missing: " + string.Join(", ", missing) + ")" : "") + ".";
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // The game scenes in Build Settings (they have the player) that aren't the tutorial (it has its own pages).
    static List<string> GameScenes()
    {
        List<string> found = new List<string>();
        string player = ScriptGuid("PlayerController");
        string tutorial = ScriptGuid("TutorialGoals");
        if (string.IsNullOrEmpty(player)) return found;
        foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
        {
            if (!entry.enabled || string.IsNullOrEmpty(entry.path) || !System.IO.File.Exists(entry.path)) continue;
            string text = System.IO.File.ReadAllText(entry.path);
            if (!text.Contains(player)) continue;
            if (System.IO.Path.GetFileNameWithoutExtension(entry.path) == TutorialSceneName) continue;
            if (!string.IsNullOrEmpty(tutorial) && text.Contains(tutorial)) continue;
            found.Add(entry.path);
        }
        return found;
    }

    // The ID of a script file (for finding scenes that use it), or null.
    static string ScriptGuid(string scriptName)
    {
        foreach (string guid in AssetDatabase.FindAssets(scriptName + " t:MonoScript"))
            if (System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)) == scriptName) return guid;
        return null;
    }

    // Opens a game scene, puts one HowToPlayCanvas in (unless it has pages already) and saves it. Returns a sentence.
    static string PutHowToPlayIn(string path, GameObject prefab)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        foreach (GameObject top in scene.GetRootGameObjects())
            if (top.GetComponentInChildren<TutorialPanel>(true) != null) return scene.name + " already has its pages (it follows the prefab).";
        PrefabUtility.InstantiatePrefab(prefab, scene);
        MakeEventSystemIfMissing(HowToPlayTool);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Added to " + scene.name + ".";
    }

    // Builds the canvas and saves it as the prefab (overwriting the old one in place, so its links stay).
    // Returns the prefab; report = what was done (and what's missing).
    public static GameObject SavePrefab(out string report)
    {
        // A first version (1/12/2026) passed the prefab's whole path here, which made an empty FOLDER called
        // "TutorialCanvas.prefab", and the prefab can't be saved where a folder is. Such an empty folder is removed.
        if (AssetDatabase.IsValidFolder(PrefabPath))
        {
            bool empty = AssetDatabase.GetSubFolders(PrefabPath).Length == 0 &&
                         AssetDatabase.FindAssets("", new[] { PrefabPath }).Length == 0;
            if (!empty)
            {
                report = "NOT saved: there's a folder with files in it at " + PrefabPath + ". Move its files out and " +
                         "delete it, then run this again.";
                Debug.LogError(ToolName + ": " + report);
                return null;
            }
            AssetDatabase.DeleteAsset(PrefabPath);
        }
        MakeFolders(FolderOf(PrefabPath));   // the folder only (Assets/Prefabs/UI/Tutorial), not the prefab's file name
        GameObject root = NewCanvas(CanvasName, SortOrder);
        List<string> missing = new List<string>();
        try
        {
            MakeGoals(root.transform);
            MakeNav(root.transform);   // under the pages and questions: they cover it
            MakePanel(root.transform, missing);
            MakeDialog(root.transform, "Confirm", "ConfirmText", "START THE TUTORIAL?", false);
            MakeDialog(root.transform, "Complete", "CompleteText", "TUTORIAL COMPLETE!", true);

            TutorialPanel panel = root.AddComponent<TutorialPanel>();
            root.AddComponent<TutorialGoals>();
            root.AddComponent<TutorialNavigator>();
            FillPictures(panel, missing);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            report = "saved " + PrefabPath + (missing.Count > 0 ? " (missing: " + string.Join(", ", missing) + ")" : "") + ".";
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // With TutorialScene open and no tutorial canvas in it, puts one in (Undo works). Returns a sentence, or null.
    static string PutInOpenScene(GameObject prefab)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject top in scene.GetRootGameObjects())
            if (top.GetComponentInChildren<TutorialGoals>(true) != null) return "The open scene's TutorialCanvas follows the prefab.";
        if (scene.name != TutorialSceneName) return "Tools > World > Build Tutorial Scene puts it in the tutorial scene.";

        GameObject made = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        Undo.RegisterCreatedObjectUndo(made, ToolName);
        MakeEventSystemIfMissing(ToolName);
        EditorSceneManager.MarkSceneDirty(scene);
        return "Put a TutorialCanvas in " + scene.name + " (save the scene).";
    }

    // ----- The goals box (top left) -----

    static void MakeGoals(Transform root)
    {
        GameObject box = NewUI("Goals", root);
        RectTransform rt = (RectTransform)box.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);   // top left, grows downward
        rt.anchoredPosition = new Vector2(GoalsX, GoalsTop);
        rt.sizeDelta = new Vector2(GoalsWidth, 0f);

        Canvas own = box.AddComponent<Canvas>();   // its own layer: menus draw over it
        own.overrideSorting = true;
        own.sortingOrder = GoalsSortOrder;
        Image back = TitleSceneBuilder.AddImage(box, IconArt.RoundedBox(), new Color(0f, 0f, 0f, 0.58f));
        back.type = Image.Type.Sliced;
        VerticalLayoutGroup column = box.AddComponent<VerticalLayoutGroup>();
        column.padding = new RectOffset(16, 16, 12, 14);
        column.spacing = 6f;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        ContentSizeFitter fit = box.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // TUTORIAL GOALS ........ 3 / 27
        GameObject header = NewUI("Header", box.transform);
        Height(header, 32f);
        TextMeshProUGUI title = TitleSceneBuilder.MakeText(header.transform, "GoalsTitle", "TUTORIAL GOALS", 24f, Gold, TextAlignmentOptions.MidlineLeft);
        Stretch(title.gameObject, 0f, 0f, 0f, 0f);
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 3f;
        TextMeshProUGUI count = TitleSceneBuilder.MakeText(header.transform, "GoalsCount", "0 / 0", 22f, Color.white, TextAlignmentOptions.MidlineRight);
        Stretch(count.gameObject, 0f, 0f, 0f, 0f);

        // The progress bar.
        GameObject bar = NewUI("GoalsBar", box.transform);
        Height(bar, 8f);
        Image barBack = TitleSceneBuilder.AddImage(bar, IconArt.RoundedBox(), new Color(1f, 1f, 1f, 0.15f));
        barBack.type = Image.Type.Sliced;
        GameObject fill = NewUI("Fill", bar.transform);
        Stretch(fill, 0f, 0f, 0f, 0f);
        Image fillImage = TitleSceneBuilder.AddImage(fill, IconArt.RoundedBox(), Gold);
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 0f;

        // The list and its line template: a box, a tick (shown when done) and the words.
        GameObject list = NewUI("GoalList", box.transform);
        VerticalLayoutGroup lines = list.AddComponent<VerticalLayoutGroup>();
        lines.spacing = 4f;
        lines.childControlWidth = true;
        lines.childControlHeight = true;
        lines.childForceExpandWidth = true;
        lines.childForceExpandHeight = false;

        GameObject template = NewUI("GoalTemplate", list.transform);
        Height(template, 34f);
        GameObject tickBox = NewUI("Box", template.transform);
        TitleSceneBuilder.Place(tickBox, new Vector2(0f, 0.5f), new Vector2(13f, 0f), new Vector2(24f, 24f));
        Image boxImage = TitleSceneBuilder.AddImage(tickBox, IconArt.RoundedBox(), new Color(1f, 1f, 1f, 0.2f));
        boxImage.type = Image.Type.Sliced;
        GameObject tick = NewUI("Tick", template.transform);
        TitleSceneBuilder.Place(tick, new Vector2(0f, 0.5f), new Vector2(13f, 0f), new Vector2(30f, 30f));
        TitleSceneBuilder.AddImage(tick, IconArt.Tick(), Color.white);
        tick.SetActive(false);
        TextMeshProUGUI words = TitleSceneBuilder.MakeText(template.transform, "Text", "A goal", 20f, Color.white, TextAlignmentOptions.MidlineLeft);
        Stretch(words.gameObject, 36f, 0f, 0f, 0f);
        words.enableWordWrapping = true;
        words.enableAutoSizing = true;
        words.fontSizeMin = 13f;
        words.fontSizeMax = 20f;
        template.SetActive(false);

        TextMeshProUGUI note = TitleSceneBuilder.MakeText(box.transform, "GoalsNote", "Used-up things grow back after 30 s.", 16f,
                                                          new Color(1f, 1f, 1f, 0.72f), TextAlignmentOptions.TopLeft);
        note.enableWordWrapping = true;
        note.fontStyle = FontStyles.Italic;
    }

    // ----- The gold marker -----

    // Nav sits at the place on the screen (TutorialNavigator moves it): the pin's tip on the place, the name and distance
    // above the pin, and an arrow (only at the screen's edge) toward the place.
    static void MakeNav(Transform root)
    {
        GameObject nav = NewUI("Nav", root);
        TitleSceneBuilder.Place(nav, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        CanvasGroup group = nav.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;   // never in the way of a click
        group.interactable = false;

        GameObject pin = NewUI("Pin", nav.transform);
        RectTransform pinRt = (RectTransform)pin.transform;
        pinRt.anchorMin = pinRt.anchorMax = new Vector2(0.5f, 0.5f);
        pinRt.pivot = new Vector2(0.5f, 0.06f);   // the pin's tip
        pinRt.anchoredPosition = Vector2.zero;
        pinRt.sizeDelta = new Vector2(56f, 56f);
        TitleSceneBuilder.AddImage(pin, IconArt.NavPin(), Color.white).preserveAspect = true;

        GameObject arrow = NewUI("Arrow", nav.transform);
        TitleSceneBuilder.Place(arrow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
        TitleSceneBuilder.AddImage(arrow, IconArt.NavArrow(), Color.white).preserveAspect = true;
        arrow.SetActive(false);

        GameObject box = NewUI("LabelBox", nav.transform);
        RectTransform boxRt = (RectTransform)box.transform;
        boxRt.anchorMin = boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.pivot = new Vector2(0.5f, 0f);   // grows upward from just above the pin
        boxRt.anchoredPosition = new Vector2(0f, 58f);
        Image back = TitleSceneBuilder.AddImage(box, IconArt.RoundedBox(), new Color(0f, 0f, 0f, 0.62f));
        back.type = Image.Type.Sliced;
        VerticalLayoutGroup lines = box.AddComponent<VerticalLayoutGroup>();
        lines.padding = new RectOffset(14, 14, 4, 6);
        lines.spacing = 0f;
        lines.childAlignment = TextAnchor.UpperCenter;
        lines.childControlWidth = true;
        lines.childControlHeight = true;
        lines.childForceExpandWidth = false;
        lines.childForceExpandHeight = false;
        ContentSizeFitter fit = box.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        TextMeshProUGUI name = TitleSceneBuilder.MakeText(box.transform, "Label", "Desert cave: Gold", 20f, Gold, TextAlignmentOptions.Center);
        name.fontStyle = FontStyles.Bold;
        TitleSceneBuilder.MakeText(box.transform, "Distance", "240 m", 18f, Color.white, TextAlignmentOptions.Center);

        nav.SetActive(false);
    }

    // ----- The pages -----

    static void MakePanel(Transform root, List<string> missing, bool startToggle = false)
    {
        GameObject panel = NewUI("Panel", root);
        Stretch(panel, 0f, 0f, 0f, 0f);
        panel.AddComponent<CanvasGroup>();
        GameObject backdrop = NewUI("Backdrop", panel.transform);
        Stretch(backdrop, 0f, 0f, 0f, 0f);
        Image dark = TitleSceneBuilder.AddImage(backdrop, null, new Color(0f, 0f, 0f, 0.78f));
        dark.raycastTarget = true;   // the game behind can't be clicked

        GameObject window = NewUI("Window", panel.transform);
        TitleSceneBuilder.Place(window, new Vector2(0.5f, 0.5f), Vector2.zero, WindowSize);
        Image windowImage = TitleSceneBuilder.AddImage(window, IconArt.RoundedBox(), WindowColor);
        windowImage.type = Image.Type.Sliced;
        windowImage.raycastTarget = true;
        Outline frame = window.AddComponent<Outline>();
        frame.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.45f);
        frame.effectDistance = new Vector2(2f, -2f);

        TextMeshProUGUI title = TitleSceneBuilder.MakeText(window.transform, "PageTitle", "WELCOME", 56f, Gold, TextAlignmentOptions.Center);
        TitleSceneBuilder.Place(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(1000f, 76f));
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 6f;
        TextMeshProUGUI count = TitleSceneBuilder.MakeText(window.transform, "PageCount", "1 / 7", 24f, Dim, TextAlignmentOptions.MidlineRight);
        TitleSceneBuilder.Place(count.gameObject, new Vector2(1f, 1f), new Vector2(-100f, -52f), new Vector2(160f, 40f));
        GameObject line = NewUI("TitleLine", window.transform);
        TitleSceneBuilder.Place(line, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(620f, 3f));
        TitleSceneBuilder.AddImage(line, null, new Color(Gold.r, Gold.g, Gold.b, 0.6f));
        TextMeshProUGUI intro = TitleSceneBuilder.MakeText(window.transform, "Intro", "", 26f, SoftWhite, TextAlignmentOptions.Center);
        TitleSceneBuilder.Place(intro.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1260f, 54f));
        intro.fontStyle = FontStyles.Italic;
        intro.enableWordWrapping = true;
        intro.enableAutoSizing = true;
        intro.fontSizeMin = 18f;
        intro.fontSizeMax = 26f;

        // The rows go into Body, one under the other.
        GameObject body = NewUI("Body", window.transform);
        RectTransform bodyRt = (RectTransform)body.transform;
        bodyRt.anchorMin = bodyRt.anchorMax = bodyRt.pivot = new Vector2(0.5f, 1f);
        bodyRt.anchoredPosition = new Vector2(0f, BodyTop);
        bodyRt.sizeDelta = BodySize;
        VerticalLayoutGroup rows = body.AddComponent<VerticalLayoutGroup>();
        rows.spacing = 8f;
        rows.childAlignment = TextAnchor.UpperCenter;
        rows.childControlWidth = true;
        rows.childControlHeight = true;
        rows.childForceExpandWidth = true;
        rows.childForceExpandHeight = false;

        MakeTemplates(window.transform, missing);

        // The page dots, above the buttons.
        GameObject dots = NewUI("Dots", window.transform);
        TitleSceneBuilder.Place(dots, new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(400f, 20f));
        HorizontalLayoutGroup dotRow = dots.AddComponent<HorizontalLayoutGroup>();
        dotRow.spacing = 12f;
        dotRow.childAlignment = TextAnchor.MiddleCenter;
        dotRow.childControlWidth = false;
        dotRow.childControlHeight = false;
        dotRow.childForceExpandWidth = false;
        dotRow.childForceExpandHeight = false;
        GameObject dot = NewUI("DotTemplate", dots.transform);
        ((RectTransform)dot.transform).sizeDelta = new Vector2(14f, 14f);
        Image dotImage = TitleSceneBuilder.AddImage(dot, IconArt.RoundedBox(), Color.white);
        dotImage.type = Image.Type.Simple;
        dot.SetActive(false);

        // < (bottom left), DONE (bottom middle), > (bottom right).
        Button prev = TitleSceneBuilder.MakeButton(window.transform, "PrevButton", "<", new Vector2(130f, 74f), 44f, 8, false, false);
        TitleSceneBuilder.Place(prev.gameObject, new Vector2(0f, 0f), new Vector2(110f, 66f), new Vector2(130f, 74f));
        Button next = TitleSceneBuilder.MakeButton(window.transform, "NextButton", ">", new Vector2(130f, 74f), 44f, 8, false, false);
        TitleSceneBuilder.Place(next.gameObject, new Vector2(1f, 0f), new Vector2(-110f, 66f), new Vector2(130f, 74f));
        Button done = TitleSceneBuilder.MakeButton(window.transform, "DoneButton", "DONE", new Vector2(300f, 74f), 32f, 14, false, false);
        TitleSceneBuilder.Place(done.gameObject, new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(300f, 74f));
        if (startToggle) MakeStartToggle(window.transform);

        panel.SetActive(false);
    }

    // How to play's tick box, bottom left above <: "Show at the start of every game" (TutorialPanel saves it).
    static void MakeStartToggle(Transform window)
    {
        GameObject row = NewUI("ShowAtStart", window);
        TitleSceneBuilder.Place(row, new Vector2(0f, 0f), new Vector2(250f, 130f), new Vector2(400f, 40f));

        GameObject box = NewUI("Toggle", row.transform);
        TitleSceneBuilder.Place(box, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(32f, 32f));
        Image boxImage = AddBox(box);
        boxImage.color = TitleSceneBuilder.KeyColor;
        GameObject check = NewUI("Checkmark", box.transform);
        Stretch(check, 2f, 2f, 2f, 2f);
        Image tick = TitleSceneBuilder.AddImage(check, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"), Gold);
        Toggle toggle = box.AddComponent<Toggle>();
        toggle.targetGraphic = boxImage;
        toggle.graphic = tick;
        toggle.isOn = true;

        TextMeshProUGUI words = TitleSceneBuilder.MakeText(row.transform, "Label", "Show at the start of every game", 20f, SoftWhite, TextAlignmentOptions.MidlineLeft);
        Stretch(words.gameObject, 46f, 0f, 0f, 0f);
    }

    // The pieces TutorialPanel copies to build each row (switched off).
    static void MakeTemplates(Transform window, List<string> missing)
    {
        GameObject templates = NewUI("Templates", window);
        TitleSceneBuilder.Place(templates, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));

        // Row: the pictures on the left (right-aligned next to the words), the words on the right.
        GameObject row = NewUI("Row", templates.transform);
        ((RectTransform)row.transform).sizeDelta = new Vector2(BodySize.x, RowHeight);
        LayoutElement rowSize = row.AddComponent<LayoutElement>();
        rowSize.preferredHeight = RowHeight;
        rowSize.minHeight = RowHeight;
        Image stripe = TitleSceneBuilder.AddImage(row, IconArt.RoundedBox(), new Color(1f, 1f, 1f, 0.04f));
        stripe.type = Image.Type.Sliced;
        HorizontalLayoutGroup across = row.AddComponent<HorizontalLayoutGroup>();
        across.padding = new RectOffset(12, 20, 6, 6);
        across.spacing = 26f;
        across.childAlignment = TextAnchor.MiddleLeft;
        across.childControlWidth = true;
        across.childControlHeight = true;
        across.childForceExpandWidth = false;
        across.childForceExpandHeight = true;

        GameObject keys = NewUI("Keys", row.transform);
        LayoutElement keysSize = keys.AddComponent<LayoutElement>();
        keysSize.minWidth = KeysWidth;
        keysSize.preferredWidth = KeysWidth;
        keysSize.flexibleWidth = 0f;
        HorizontalLayoutGroup keyRow = keys.AddComponent<HorizontalLayoutGroup>();
        keyRow.spacing = 10f;
        keyRow.childAlignment = TextAnchor.MiddleRight;
        keyRow.childControlWidth = true;
        keyRow.childControlHeight = true;
        keyRow.childForceExpandWidth = false;
        keyRow.childForceExpandHeight = false;

        TextMeshProUGUI words = TitleSceneBuilder.MakeText(row.transform, "Text", "What it does", 26f, Color.white, TextAlignmentOptions.MidlineLeft);
        words.enableWordWrapping = true;
        words.enableAutoSizing = true;
        words.fontSizeMin = 17f;
        words.fontSizeMax = 26f;
        LayoutElement wordsSize = words.gameObject.AddComponent<LayoutElement>();
        wordsSize.flexibleWidth = 1f;
        wordsSize.minWidth = 200f;

        // KeyCap: a light key with the key's name (TutorialPanel makes it as wide as the name).
        GameObject cap = NewUI("KeyCap", templates.transform);
        Fixed(cap, 54f, 54f);
        Image capImage = TitleSceneBuilder.AddImage(cap, IconArt.RoundedBox(), CapColor);
        capImage.type = Image.Type.Sliced;
        Shadow capShadow = cap.AddComponent<Shadow>();   // a darker edge under the key
        capShadow.effectColor = new Color(0.35f, 0.37f, 0.45f, 1f);
        capShadow.effectDistance = new Vector2(0f, -4f);
        TextMeshProUGUI label = TitleSceneBuilder.MakeText(cap.transform, "Label", "W", 24f, TitleSceneBuilder.DarkText, TextAlignmentOptions.Center);
        Stretch(label.gameObject, 0f, 0f, 0f, 0f);
        label.fontStyle = FontStyles.Bold;

        // Word: a small word between pictures ("or", "-", ">").
        TextMeshProUGUI word = TitleSceneBuilder.MakeText(templates.transform, "Word", "or", 24f, Dim, TextAlignmentOptions.Center);
        Fixed(word.gameObject, 40f, 54f);

        // Picture: an item's or IconArt's picture.
        GameObject picture = NewUI("Picture", templates.transform);
        Fixed(picture, 60f, 60f);
        Image pictureImage = TitleSceneBuilder.AddImage(picture, null, Color.white);
        pictureImage.preserveAspect = true;

        // The mouse pictures, animated (UIAnimatedImage plays the .aseprite frames read here).
        foreach ((string name, string file) in Mice)
        {
            GameObject mouse = NewUI(name, templates.transform);
            Fixed(mouse, 64f, 64f);
            Image image = TitleSceneBuilder.AddImage(mouse, null, Color.white);
            image.preserveAspect = true;
            UIAnimatedImage anim = mouse.AddComponent<UIAnimatedImage>();
            Object aseprite = AssetDatabase.LoadMainAssetAtPath(file);
            if (aseprite == null) missing.Add(file);
            SerializedObject so = new SerializedObject(anim);   // the names in quotes must match UIAnimatedImage's fields
            so.FindProperty("animated").boolValue = aseprite != null;
            so.FindProperty("aseprite").objectReferenceValue = aseprite;
            so.ApplyModifiedPropertiesWithoutUndo();
            anim.EditorRefresh();   // read the frames now, so builds have them
        }

        templates.SetActive(false);
    }

    // ----- The two questions -----

    // A dark screen with a box in the middle: a title, the words, a green YES and a red NO (the words are written by
    // TutorialPanel / TutorialGoals when it opens). withTrophy = a trophy above the title (the tutorial is done).
    static void MakeDialog(Transform root, string objectName, string textName, string heading, bool withTrophy)
    {
        GameObject dialog = NewUI(objectName, root);
        Stretch(dialog, 0f, 0f, 0f, 0f);
        dialog.AddComponent<CanvasGroup>();
        GameObject backdrop = NewUI("Backdrop", dialog.transform);
        Stretch(backdrop, 0f, 0f, 0f, 0f);
        Image dark = TitleSceneBuilder.AddImage(backdrop, null, new Color(0f, 0f, 0f, 0.6f));
        dark.raycastTarget = true;

        Vector2 size = new Vector2(1000f, withTrophy ? 580f : 480f);
        GameObject box = NewUI("Box", dialog.transform);
        TitleSceneBuilder.Place(box, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        Image boxImage = TitleSceneBuilder.AddImage(box, IconArt.RoundedBox(), WindowColor);
        boxImage.type = Image.Type.Sliced;
        boxImage.raycastTarget = true;
        Outline frame = box.AddComponent<Outline>();
        frame.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.55f);
        frame.effectDistance = new Vector2(2f, -2f);

        float top = -60f;
        if (withTrophy)
        {
            GameObject trophy = NewUI("Trophy", box.transform);
            TitleSceneBuilder.Place(trophy, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(120f, 120f));
            TitleSceneBuilder.AddImage(trophy, IconArt.Trophy(), Color.white).preserveAspect = true;
            top = -172f;
        }
        TextMeshProUGUI title = TitleSceneBuilder.MakeText(box.transform, objectName + "Title", heading, 42f, Gold, TextAlignmentOptions.Center);
        TitleSceneBuilder.Place(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(900f, 64f));
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 4f;

        TextMeshProUGUI words = TitleSceneBuilder.MakeText(box.transform, textName, "", 28f, Color.white, TextAlignmentOptions.Center);
        RectTransform wordsRt = (RectTransform)words.transform;
        wordsRt.anchorMin = new Vector2(0.5f, 0f);
        wordsRt.anchorMax = new Vector2(0.5f, 1f);
        wordsRt.sizeDelta = new Vector2(880f, 0f);
        wordsRt.offsetMin = new Vector2(wordsRt.offsetMin.x, 130f);      // above the buttons
        wordsRt.offsetMax = new Vector2(wordsRt.offsetMax.x, top - 40f); // under the title
        words.enableWordWrapping = true;
        words.enableAutoSizing = true;
        words.fontSizeMin = 18f;
        words.fontSizeMax = 28f;

        MakeChoice(box.transform, "YesButton", "YES", new Vector2(-170f, 72f), YesColor, YesHover);
        MakeChoice(box.transform, "NoButton", "NO", new Vector2(170f, 72f), NoColor, NoHover);
        dialog.SetActive(false);
    }

    // YES (green) or NO (red): the title screen's button, in that color, lighter under the mouse.
    static void MakeChoice(Transform box, string objectName, string label, Vector2 at, Color color, Color hover)
    {
        Vector2 size = new Vector2(280f, 84f);
        Button button = TitleSceneBuilder.MakeButton(box, objectName, label, size, 34f, 16, false, false);
        TitleSceneBuilder.Place(button.gameObject, new Vector2(0.5f, 0f), at, size);
        button.GetComponent<Image>().color = color;
        SerializedObject fx = new SerializedObject(button.GetComponent<ButtonFX>());   // the names in quotes must match ButtonFX's fields
        fx.FindProperty("hoverColor").colorValue = hover;
        fx.FindProperty("hoverTextColor").colorValue = Color.white;
        fx.ApplyModifiedPropertiesWithoutUndo();
    }

    // ----- Pictures -----

    // TutorialPanel's Items (found by Item Id) and Pictures (IconArt's drawings).
    static void FillPictures(TutorialPanel panel, List<string> missing)
    {
        SerializedObject so = new SerializedObject(panel);   // the names in quotes must match TutorialPanel's fields
        SerializedProperty items = so.FindProperty("items");
        items.ClearArray();
        foreach (string id in ItemIds)
        {
            ItemData item = FindItem(id);
            if (item == null)
            {
                missing.Add("item " + id);
                continue;
            }
            items.InsertArrayElementAtIndex(items.arraySize);
            items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = item;
        }

        (string name, Sprite sprite)[] drawings =
        {
            ("Tick", IconArt.Tick()),
            ("Coin", IconArt.Coin()),
            ("Moon", IconArt.PerkNightPower()),
            ("Trophy", IconArt.Trophy()),
            ("Hunger", IconArt.StatHunger()),
            ("Heart", IconArt.PerkHealth()),
            ("Armor", IconArt.StatArmor()),
            ("Pin", IconArt.NavPin()),
        };
        SerializedProperty pictures = so.FindProperty("pictures");
        pictures.ClearArray();
        foreach ((string name, Sprite sprite) in drawings)
        {
            pictures.InsertArrayElementAtIndex(pictures.arraySize);
            SerializedProperty picture = pictures.GetArrayElementAtIndex(pictures.arraySize - 1);
            picture.FindPropertyRelative("name").stringValue = name;
            picture.FindPropertyRelative("sprite").objectReferenceValue = sprite;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // The Item Data whose file name is this Item Id (in any folder), or null.
    static ItemData FindItem(string id)
    {
        foreach (string guid in AssetDatabase.FindAssets(id + " t:ItemData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == id) return AssetDatabase.LoadAssetAtPath<ItemData>(path);
        }
        return null;
    }

    // ----- Small helpers -----

    // A fixed height inside a layout group.
    static void Height(GameObject go, float height)
    {
        LayoutElement size = go.AddComponent<LayoutElement>();
        size.preferredHeight = height;
        size.minHeight = height;
    }

    // A fixed size inside a layout group.
    static void Fixed(GameObject go, float width, float height)
    {
        ((RectTransform)go.transform).sizeDelta = new Vector2(width, height);
        LayoutElement size = go.GetComponent<LayoutElement>();
        if (size == null) size = go.AddComponent<LayoutElement>();
        size.preferredWidth = width;
        size.preferredHeight = height;
    }
}
