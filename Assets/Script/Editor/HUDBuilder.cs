/*
First Date: 18/10/2026
Date: 1/12/2026
Author: Tony
Use by: Nothing to set up. It's an Editor tool (it's in an "Editor" folder, so it is not part of the game).
Unity Editor: Menu Tools > UI > Add Hurt Screen To HUD (1/12/2026): only puts the HurtScreen into the existing
              HUDCanvas.prefab (every scene's HUD follows), nothing else changes.
              Open the scene you want it in, then menu Tools > UI > Build HUD.
              It makes Assets/Prefabs/UI/HUD/HUDCanvas.prefab and puts it in the open scene, everything connected.
              If the prefab or a HUDCanvas in the scene already exists, it asks before replacing it
              (use it to bring the HUD back if it was deleted or broken). Undo (Ctrl + Z) works in the scene.
              To change sizes, positions or colors for every future build, edit the numbers in Fields below.
              Needs TMP Essentials (it tells you if they are missing). Hand-made steps: Docs/HUD Setup.md
Purpose: Builds the whole HUD in one click, the same as the one first made by hand, plus the top-right counters:
         HUDCanvas > HurtScreen (1/12/2026, first = behind everything: the red edges that flash when the player is
                     hurt and pulse while health is low; HurtScreen + IconArt's HurtVignette.png)
                   > Crosshair (middle)
                   > ChestPrompt (under the crosshair: "E  Open chest  (coin) 2" while looking at a perk chest)
                   > HealthBar, HungerBar, StaminaBar (top left; each Background + Fill + Frame, with StatBar)
                   > TopRight > DayText (DayCounter), TimeText (TimeCounter), CoinCounter (Pill > Icon + Text)
                   > Perks (PerkBar) > Perk1, Perk2, Perk3 (top middle; each Title + Stats)
                   > PerkIcons > PerkIcon1 (the perks as icons, shown instead while GameRules > Perk Icons is on;
                                saved switched off, PerkBar switches it on)
         The coin and the round boxes are pictures drawn by IconArt (Assets/UI/Common).
Requirement: HUDBuilder.cs x-> UIBuildHelper.cs, HurtScreen.cs, StatBar.cs, Crosshair.cs, DayCounter.cs, TimeCounter.cs, CoinCounter.cs, ChestPrompt.cs, PerkBar.cs, PlayerPerks.cs, IconArt.cs, MenuOrder.cs
*/

using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static UIBuildHelper;   // NewUI, AddText, NewCanvas... can be called directly

public static class HUDBuilder
{
    // One stat bar in the top left.
    struct Bar
    {
        public string name;
        public StatBar.Stat stat;
        public float y;        // from the top of the screen, in pixels (1920 x 1080)
        public Color color;    // the Fill color

        public Bar(string name, StatBar.Stat stat, float y, Color color)
        {
            this.name = name;
            this.stat = stat;
            this.y = y;
            this.color = color;
        }
    }

    // ===== Fields =====
    const string ToolName = "Build HUD";
    // Where the prefab goes. If you move it, the tool still finds it by name (FindPrefabPath).
    static string CanvasPath => FindPrefabPath("Assets/Prefabs/UI/HUD/HUDCanvas.prefab");
    const string CanvasName = "HUDCanvas";
    const string HurtScreenName = "HurtScreen";
    const int SortingOrder = 0;   // the bottom layer: menus (10+) and the death page draw over it

    // The art (same as the hand-made HUD). Missing files only leave that picture empty.
    const string BarSprite = "Assets/UI/Bar/fill_bar.png";
    const string CrosshairSprite = "Assets/UI/Cursor/CursorPlus.png";

    // The bars, top to bottom (same places and colors as the hand-made HUD).
    static readonly Bar[] Bars =
    {
        new Bar("HealthBar",  StatBar.Stat.Health,  -37f,  new Color(0f, 1f, 0f)),
        new Bar("HungerBar",  StatBar.Stat.Hunger,  -90f,  new Color(1f, 0.735f, 0f)),
        new Bar("StaminaBar", StatBar.Stat.Stamina, -144f, new Color(1f, 1f, 0f)),
    };
    const float BarX = 182f;                                     // middle of the bar, from the left edge
    static readonly Vector2 BarSize = new Vector2(288f, 69f);
    static readonly Color BarBackground = new Color(1f, 0f, 0f); // red behind the fill = what's been lost
    const int BarPixelWidth = 96;                                // StatBar: the fill moves one pixel at a time

    // The top-right box with the day, time and coins.
    static readonly Vector2 TopRightMargin = new Vector2(30f, 25f);   // from the right and top edges
    const float TopRightWidth = 460f;
    const float DayFontSize = 36f;
    const float TimeFontSize = 26f;
    const float CoinFontSize = 36f;
    const float CoinIconSize = 40f;
    const float CoinPillHeight = 54f;
    static readonly Color DayColor = Color.white;
    static readonly Color TimeColor = new Color(0.85f, 0.85f, 0.85f);
    static readonly Color PillColor = new Color(0f, 0f, 0f, 0.45f);   // the see-through dark round box behind the coins / prompt

    // The chest prompt under the crosshair.
    const float PromptY = -92f;                                        // below the middle of the screen (the crosshair)
    const float PromptHeight = 52f;
    static readonly Color KeyCapColor = new Color(0.92f, 0.93f, 0.96f);
    static readonly Color KeyTextColor = new Color(0.1f, 0.1f, 0.12f);
    static readonly Color PriceColor = new Color(1f, 0.85f, 0.2f);    // gold, like the coins

    // The perk row along the top, between the bars and the day / time box (where Tony drew it).
    const int PerkSlots = 3;                                           // Perk1, Perk2, Perk3
    static readonly Vector2 PerksSize = new Vector2(1110f, 165f);      // the whole row
    static readonly Vector2 PerksPosition = new Vector2(40f, -8f);     // from the top middle of the screen
    const float PerkSpacing = 8f;
    static readonly Color PerkBoxColor = new Color(0f, 0f, 0f, 0.35f); // see-through dark box
    const float PerkTitleSize = 30f;
    const float PerkStatsSize = 22f;
    const float PerkIconSize = 68f;                                    // one icon tile (stays above the inventory window)
    const float PerkIconSpacing = 10f;

    // ===== Menu (Unity calls this) =====

    [MenuItem("Tools/UI/Build HUD", false, MenuOrder.BuildHUD)]
    static void Build()
    {
        if (!CheckTMP(ToolName)) return;

        if (AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPath) != null &&
            !EditorUtility.DisplayDialog(ToolName, "HUDCanvas.prefab already exists. Build a new one and replace it?",
                                         "Replace", "Cancel"))
        {
            return;
        }

        // A HUDCanvas already in the scene: offer to swap it for the built one.
        GameObject old = FindInScene(CanvasName);
        bool replaceOld = old != null && EditorUtility.DisplayDialog(ToolName,
            "The scene already has a " + CanvasName + ". Replace it with the built one?\n" +
            "(Ctrl + Z brings the old one back.)", "Replace it", "Keep both");

        MakeFolders(FolderOf(CanvasPath));
        GameObject canvas = MakeCanvas();
        GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(canvas, CanvasPath, InteractionMode.UserAction);
        Undo.RegisterCreatedObjectUndo(canvas, ToolName);

        if (replaceOld)
        {
            canvas.transform.SetSiblingIndex(old.transform.GetSiblingIndex());   // same place in the Hierarchy
            Undo.DestroyObjectImmediate(old);
        }

        AddToPlayer<PlayerPerks>();   // the perk row reads it; perk chests fill it
        IconArt.GivePerkIcons(Object.FindFirstObjectByType<PlayerPerks>());   // each perk's picture (perk icons, Info tab)

        Selection.activeGameObject = canvas;
        EditorGUIUtility.PingObject(prefab);   // flashes it in the Project window
        Debug.Log("HUD built: " + CanvasPath + " (in the scene too). Save the scene (Ctrl + S).");
    }

    // Puts the red hurt flash into the existing HUDCanvas.prefab (replacing an older one), without building the rest of
    // the HUD again: every scene's HUDCanvas follows the prefab.
    [MenuItem("Tools/UI/Add Hurt Screen To HUD", false, MenuOrder.AddHurtScreen)]
    static void AddHurtScreen()
    {
        string path = CanvasPath;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            EditorUtility.DisplayDialog("Add Hurt Screen To HUD", "There's no " + path + " yet: run Tools > UI > Build HUD " +
                                        "(it has the hurt screen).", "OK");
            return;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform old = root.transform.Find(HurtScreenName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            MakeHurtScreen(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("Add Hurt Screen To HUD: HurtScreen put into " + path + ". Test: Play, select the Player, PlayerHealth ⋮ > " +
                  "Test: Take Damage.");
        EditorUtility.DisplayDialog("Add Hurt Screen To HUD", "Done: the HUD's edges now flash red when the player is hurt, " +
                                    "and pulse while health is low.\n\nTest: Play, select the Player, PlayerHealth ⋮ > Test: " +
                                    "Take Damage.", "OK");
    }

    // ===== My methods =====

    // The red edges (HurtScreen): a full-screen picture, the first child so the bars and the hotbar draw over it.
    static void MakeHurtScreen(Transform canvas)
    {
        GameObject go = NewUI(HurtScreenName, canvas);
        Stretch(go, 0f, 0f, 0f, 0f);
        go.transform.SetAsFirstSibling();
        Image image = go.AddComponent<Image>();
        image.sprite = IconArt.HurtVignette();
        image.color = new Color(0.85f, 0.04f, 0.04f, 0f);
        image.raycastTarget = false;
        image.enabled = false;   // HurtScreen shows it when the player is hurt
        go.AddComponent<HurtScreen>();
    }

    static GameObject MakeCanvas()
    {
        GameObject canvas = NewCanvas(CanvasName, SortingOrder);
        canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 0f;   // same as the hand-made HUD: follow the width

        MakeHurtScreen(canvas.transform);   // first: everything else draws over it
        MakeCrosshair(canvas.transform);
        MakeChestPrompt(canvas.transform);
        foreach (Bar bar in Bars) MakeBar(bar, canvas.transform);
        MakeTopRight(canvas.transform);
        PerkBar perkBar = MakePerks(canvas.transform);
        RectTransform perkIcons = MakePerkIcons(canvas.transform);
        SerializedObject so = new SerializedObject(perkBar);   // the names in quotes must match PerkBar's fields
        so.FindProperty("iconRow").objectReferenceValue = perkIcons;
        so.ApplyModifiedPropertiesWithoutUndo();
        return canvas;
    }

    // The aiming mark in the middle of the screen, with its colors (red = nothing, green = an item to grab).
    static void MakeCrosshair(Transform parent)
    {
        GameObject go = NewUI("Crosshair", parent);
        ((RectTransform)go.transform).sizeDelta = new Vector2(32f, 32f);   // anchored to the middle (the default)

        Image image = go.AddComponent<Image>();
        image.sprite = LoadSprite(CrosshairSprite);
        image.raycastTarget = false;   // never blocks clicks

        Crosshair crosshair = go.AddComponent<Crosshair>();
        // The names in quotes must match the field names in Crosshair.
        SerializedObject so = new SerializedObject(crosshair);
        so.FindProperty("normalColor").colorValue = new Color(1f, 0f, 0f);
        so.FindProperty("targetColor").colorValue = new Color(0.137f, 1f, 0.016f);
        so.FindProperty("autoColor").colorValue = new Color(0f, 1f, 0f);
        so.FindProperty("autoRange").floatValue = 3f;
        so.FindProperty("maxDist").floatValue = 30f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // One bar: red Background, colored Fill on top (StatBar fills it), and an empty Frame slot for border art.
    static void MakeBar(Bar bar, Transform parent)
    {
        GameObject go = NewUI(bar.name, parent);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);   // top left corner
        rt.sizeDelta = BarSize;
        rt.anchoredPosition = new Vector2(BarX, bar.y);

        Sprite sprite = LoadSprite(BarSprite);

        Image background = AddImage(NewUI("Background", go.transform), sprite, BarBackground);
        Stretch(background.gameObject, 0f, 0f, 0f, 0f);

        Image fill = AddImage(NewUI("Fill", go.transform), sprite, bar.color);
        Stretch(fill.gameObject, 0f, 0f, 0f, 0f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;

        // Frame: switched off until it has a picture (drag a border sprite in, then tick the Image on).
        Image frame = AddImage(NewUI("Frame", go.transform), null, Color.white);
        Stretch(frame.gameObject, 0f, 0f, 0f, 0f);
        frame.enabled = false;

        StatBar statBar = go.AddComponent<StatBar>();
        // The names in quotes must match the field names in StatBar.
        SerializedObject so = new SerializedObject(statBar);
        so.FindProperty("stat").enumValueIndex = (int)bar.stat;
        so.FindProperty("fill").objectReferenceValue = fill;
        so.FindProperty("pixelWidth").intValue = BarPixelWidth;
        so.FindProperty("color").colorValue = bar.color;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // The box in the top right: day, time, coins, stacked and lined up on the right.
    // Perks > Perk1, Perk2, Perk3, side by side along the top. Each: a box with Title (perk name) and Stats.
    static PerkBar MakePerks(Transform parent)
    {
        GameObject row = NewUI("Perks", parent);
        RectTransform rt = (RectTransform)row.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);   // top middle of the screen
        rt.sizeDelta = PerksSize;
        rt.anchoredPosition = PerksPosition;

        HorizontalLayoutGroup line = row.AddComponent<HorizontalLayoutGroup>();
        line.spacing = PerkSpacing;
        line.childControlWidth = line.childControlHeight = true;           // the slots share the row equally
        line.childForceExpandWidth = line.childForceExpandHeight = true;

        for (int i = 1; i <= PerkSlots; i++) MakePerkSlot(row.transform, "Perk" + i);

        return row.AddComponent<PerkBar>();   // fills the slots from the player's PlayerPerks
    }

    // PerkIcons > PerkIcon1: the perks as icon tiles, centered along the top, shown instead of the boxes while
    // GameRules > Perk Icons is on. PerkBar copies PerkIcon1 for every perk. Saved switched off (PerkBar shows it).
    static RectTransform MakePerkIcons(Transform parent)
    {
        GameObject row = NewUI("PerkIcons", parent);
        RectTransform rt = (RectTransform)row.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);   // top middle of the screen
        rt.sizeDelta = new Vector2(PerksSize.x, PerkIconSize);
        rt.anchoredPosition = new Vector2(0f, PerksPosition.y);

        HorizontalLayoutGroup line = row.AddComponent<HorizontalLayoutGroup>();
        line.spacing = PerkIconSpacing;
        line.childAlignment = TextAnchor.UpperCenter;
        line.childControlWidth = line.childControlHeight = true;
        line.childForceExpandWidth = line.childForceExpandHeight = false;   // each tile keeps its square size

        GameObject tile = NewUI("PerkIcon1", row.transform);
        LayoutElement size = tile.AddComponent<LayoutElement>();
        size.preferredWidth = size.preferredHeight = PerkIconSize;
        Image box = AddImage(tile, IconArt.RoundedBox(), PerkBoxColor);
        box.type = Image.Type.Sliced;

        Image icon = AddImage(NewUI("Icon", tile.transform), IconArt.PerkHealth(), Color.white);   // PerkBar sets the real one
        Stretch(icon.gameObject, 8f, 8f, 8f, 8f);
        icon.preserveAspect = true;

        GameObject count = NewUI("Count", tile.transform);
        RectTransform c = (RectTransform)count.transform;
        c.anchorMin = c.anchorMax = c.pivot = new Vector2(1f, 0f);   // bottom right corner
        c.anchoredPosition = new Vector2(-4f, 2f);
        c.sizeDelta = new Vector2(48f, 26f);
        TextMeshProUGUI countText = AddText(count, "x2", 21f, TextAlignmentOptions.BottomRight);
        countText.fontStyle = FontStyles.Bold;
        countText.color = PriceColor;

        GameObject label = NewUI("Label", tile.transform);
        Stretch(label, 4f, 4f, 4f, 4f);
        TextMeshProUGUI labelText = AddText(label, "Perk", 15f, TextAlignmentOptions.Center);
        labelText.color = Color.white;
        labelText.enableAutoSizing = true;   // a long name shrinks to fit the tile
        labelText.fontSizeMin = 8f;
        labelText.fontSizeMax = 15f;
        label.SetActive(false);              // only for a perk without a picture

        row.SetActive(false);                // PerkBar switches it on while playing, when GameRules > Perk Icons is on
        return rt;
    }

    static void MakePerkSlot(Transform parent, string name)
    {
        GameObject slot = NewUI(name, parent);
        Image box = AddBox(slot);
        box.color = PerkBoxColor;
        box.raycastTarget = false;   // the HUD never blocks clicks

        GameObject title = NewUI("Title", slot.transform);
        TopBand(title, 8f, PerkTitleSize + 10f, 14f);
        TextMeshProUGUI titleText = AddText(title, "Empty", PerkTitleSize, TextAlignmentOptions.Left);
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = Color.white;
        titleText.enableWordWrapping = false;
        titleText.overflowMode = TextOverflowModes.Ellipsis;   // a long name ends in "..." instead of spilling out

        GameObject stats = NewUI("Stats", slot.transform);
        Stretch(stats, 14f, PerkTitleSize + 22f, 14f, 8f);     // under the title
        TextMeshProUGUI statsText = AddText(stats, "Open a perk chest (E)", PerkStatsSize, TextAlignmentOptions.TopLeft);
        statsText.color = new Color(0.85f, 0.85f, 0.85f);
    }

    static void MakeTopRight(Transform parent)
    {
        GameObject box = NewUI("TopRight", parent);
        RectTransform rt = (RectTransform)box.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);   // top right corner, grows downward
        rt.anchoredPosition = new Vector2(-TopRightMargin.x, -TopRightMargin.y);
        rt.sizeDelta = new Vector2(TopRightWidth, 0f);

        VerticalLayoutGroup column = box.AddComponent<VerticalLayoutGroup>();
        column.childAlignment = TextAnchor.UpperRight;
        column.spacing = 4f;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;    // every row as wide as the box, text lined up on the right
        column.childForceExpandHeight = false;
        box.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TextMeshProUGUI day = AddRowText(box.transform, "DayText", "DAY 1 - Morning", DayFontSize, DayColor);
        day.fontStyle = FontStyles.Bold;
        day.gameObject.AddComponent<DayCounter>();

        TextMeshProUGUI time = AddRowText(box.transform, "TimeText", "07:12 - Night in 4:30", TimeFontSize, TimeColor);
        time.gameObject.AddComponent<TimeCounter>();

        MakeCoinCounter(box.transform);
    }

    // CoinCounter > Pill (a see-through dark round box as wide as what's in it) > Icon (the coin) + Text, on the right.
    static void MakeCoinCounter(Transform parent)
    {
        GameObject row = NewUI("CoinCounter", parent);
        row.AddComponent<LayoutElement>().preferredHeight = CoinPillHeight + 6f;

        GameObject pill = NewUI("Pill", row.transform);
        RectTransform p = (RectTransform)pill.transform;
        p.anchorMin = p.anchorMax = p.pivot = new Vector2(1f, 0.5f);   // on the right edge, growing to the left
        p.anchoredPosition = Vector2.zero;
        p.sizeDelta = new Vector2(150f, CoinPillHeight);
        AddPill(pill, new RectOffset(12, 18, 4, 4), 10f);

        Image icon = AddImage(NewUI("Icon", pill.transform), IconArt.Coin(), Color.white);
        icon.preserveAspect = true;
        LayoutElement iconSize = icon.gameObject.AddComponent<LayoutElement>();
        iconSize.preferredWidth = iconSize.preferredHeight = CoinIconSize;

        GameObject textGo = NewUI("Text", pill.transform);
        TextMeshProUGUI text = AddText(textGo, "0", CoinFontSize, TextAlignmentOptions.Left);
        text.fontStyle = FontStyles.Bold;
        text.enableWordWrapping = false;

        CoinCounter counter = row.AddComponent<CoinCounter>();
        // The names in quotes must match the field names in CoinCounter.
        SerializedObject so = new SerializedObject(counter);
        so.FindProperty("look").enumValueIndex = (int)CoinLook.StaticIcon;   // the coin picture: shows in Edit mode too
        so.FindProperty("staticIcon").objectReferenceValue = icon.sprite;
        so.FindProperty("icon").objectReferenceValue = icon;
        so.FindProperty("text").objectReferenceValue = text;
        so.FindProperty("popTarget").objectReferenceValue = p;              // the pill pops when the coins change
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ChestPrompt (under the crosshair) > Pill > Key (a light key cap) > KeyText "E", Label, CoinIcon, Price.
    static void MakeChestPrompt(Transform parent)
    {
        GameObject prompt = NewUI("ChestPrompt", parent);
        RectTransform r = (RectTransform)prompt.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(0f, PromptY);
        r.sizeDelta = new Vector2(400f, PromptHeight);
        CanvasGroup group = prompt.AddComponent<CanvasGroup>();
        group.alpha = 0f;                // ChestPrompt fades it in while a chest is looked at
        group.blocksRaycasts = false;
        group.interactable = false;

        GameObject pill = NewUI("Pill", prompt.transform);
        RectTransform p = (RectTransform)pill.transform;
        p.anchorMin = p.anchorMax = p.pivot = new Vector2(0.5f, 0.5f);   // in the middle, growing both ways
        p.sizeDelta = new Vector2(300f, PromptHeight);
        AddPill(pill, new RectOffset(8, 18, 6, 6), 12f);

        GameObject key = NewUI("Key", pill.transform);
        LayoutElement keySize = key.AddComponent<LayoutElement>();
        keySize.preferredWidth = keySize.preferredHeight = PromptHeight - 12f;
        Image cap = AddImage(key, IconArt.RoundedBox(), KeyCapColor);
        cap.type = Image.Type.Sliced;
        GameObject keyTextGo = NewUI("KeyText", key.transform);
        Stretch(keyTextGo, 0f, 0f, 0f, 0f);
        TextMeshProUGUI keyText = AddText(keyTextGo, "E", 26f, TextAlignmentOptions.Center);
        keyText.color = KeyTextColor;
        keyText.fontStyle = FontStyles.Bold;

        TextMeshProUGUI label = AddText(NewUI("Label", pill.transform), "Open chest", 28f, TextAlignmentOptions.Left);
        label.color = Color.white;
        label.enableWordWrapping = false;

        Image coin = AddImage(NewUI("CoinIcon", pill.transform), IconArt.Coin(), Color.white);
        coin.preserveAspect = true;
        LayoutElement coinSize = coin.gameObject.AddComponent<LayoutElement>();
        coinSize.preferredWidth = coinSize.preferredHeight = 32f;

        TextMeshProUGUI price = AddText(NewUI("Price", pill.transform), "2", 28f, TextAlignmentOptions.Left);
        price.color = PriceColor;
        price.fontStyle = FontStyles.Bold;
        price.enableWordWrapping = false;

        ChestPrompt script = prompt.AddComponent<ChestPrompt>();
        // The names in quotes must match the field names in ChestPrompt.
        SerializedObject so = new SerializedObject(script);
        so.FindProperty("keyText").objectReferenceValue = keyText;
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("price").objectReferenceValue = price;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // A see-through dark box with round corners that grows to fit the row inside it (coin + number, key + words...).
    static void AddPill(GameObject go, RectOffset padding, float spacing)
    {
        Image back = AddImage(go, IconArt.RoundedBox(), PillColor);
        back.type = Image.Type.Sliced;   // the corners stay round at any size

        HorizontalLayoutGroup line = go.AddComponent<HorizontalLayoutGroup>();
        line.padding = padding;
        line.spacing = spacing;
        line.childAlignment = TextAnchor.MiddleCenter;
        line.childControlWidth = line.childControlHeight = true;
        line.childForceExpandWidth = line.childForceExpandHeight = false;
        go.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    // A one-line text row, lined up on the right.
    static TextMeshProUGUI AddRowText(Transform parent, string name, string sample, float size, Color color)
    {
        GameObject go = NewUI(name, parent);
        TextMeshProUGUI text = AddText(go, sample, size, TextAlignmentOptions.Right);
        text.color = color;
        text.enableWordWrapping = false;
        go.AddComponent<LayoutElement>().preferredHeight = size + 8f;
        return text;
    }

    static Image AddImage(GameObject go, Sprite sprite, Color color)
    {
        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;   // the HUD never blocks clicks
        return image;
    }

    static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogWarning(ToolName + ": " + path + " not found, that picture stays empty.");
        return sprite;
    }

    // A root object with this name in the open scene (even if switched off), or null.
    static GameObject FindInScene(string objectName)
    {
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.name == objectName && c.transform.parent == null) return c.gameObject;
        }
        return null;
    }
}
