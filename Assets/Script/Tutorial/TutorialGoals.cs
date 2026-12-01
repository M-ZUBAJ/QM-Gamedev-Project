/*
First Date: 1/12/2026
Date: 1/12/2026
Author: Tony
Use by: TutorialCanvas (Assets/Prefabs/UI/Tutorial/TutorialCanvas.prefab, made by Tools > UI > Build Tutorial UI; the
        tutorial scene has one, next to TutorialPanel). Its being in a scene is what makes that scene "the tutorial"
        (GameSetup leaves the scene alone, the pause menu shows its tutorial buttons).
Unity Editor: Nothing to connect: it finds by NAME "Goals" (the box at the top left, under the health / hunger / stamina
              bars) > GoalsTitle, GoalsCount, GoalsBar > Fill, GoalList > GoalTemplate (switched off: Box, Tick, Text),
              GoalsNote; and "Complete" (switched off) > Box > CompleteText, YesButton, NoButton.
              Shown At Once = how many goals the box lists (the next ones not done yet). How Much Counts = how far to
              look / walk / sprint for those goals. Title Scene = where the NEW GAME page is.
              Testing: Play TutorialScene, close the pages (DONE, YES), then look around and walk: those goals tick
              and the next ones move up. Finish every goal: "TUTORIAL COMPLETE" asks to go to the NEW GAME page (YES,
              green) or keep practising (NO, red; then the pause menu's button reads FINISH TUTORIAL). To test the end
              quickly, use the ⋮ menu: Test: Finish Every Goal. Test: Skip To The Desert Goal ticks everything before
              "mine Gold" (no items given): handy to see the gold marker (TutorialNavigator) lead to the far caves.
Purpose: The tutorial's goals at the top left: every key (look, walk, sprint, jump, the camera view, the pause menu, the
         hotbar, the inventory and its Crafting tab, the build menu), getting resources (wood, stone, berries, meat,
         copper, iron, gold, diamond, eating, a chest's perk) and crafting (planks, the pickaxes from wooden to gold, a
         piece of armor and wearing it), in the order a new player meets them. It lists the next few goals not done
         yet; a finished goal gets a tick, turns green and makes room for the next one (a goal finished out of order is
         ticked off quietly with a message). Key names come from the player's own key settings. When every goal is done,
         "TUTORIAL COMPLETE" offers the title screen's NEW GAME page (YES green, NO red) and says the pause menu can take
         the player there later (its SKIP TUTORIAL button now reads FINISH TUTORIAL).
         WantedNow tells TutorialNavigator (the gold marker) what each goal not done yet needs: an item to gather or
         craft, food or a chest (goals about keys and menus need no place).
Requirement: TutorialGoals.cs x-> PlayerInventory.cs, KeyBindings.cs, KeyBindingMenu.cs, MenuState.cs, ScreenFader.cs, TitleMenu.cs, UITween.cs
             TutorialGoals.cs o-> PlayerController.cs, PlayerJump.cs, CameraController.cs, InventoryWindow.cs, CraftingMenu.cs, BuildMenu.cs, PauseMenu.cs, ItemConsumer.cs, PlayerArmor.cs, PlayerPerks.cs, NotificationFeed.cs, TutorialMap.cs
             TutorialGoals.cs <-x TutorialNavigator.cs, TutorialUIBuilder.cs
             TutorialGoals.cs <-o GameSetup.cs, PauseMenu.cs
*/
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]   // one goals list per tutorial
public class TutorialGoals : MonoBehaviour
{
    // ===== Fields =====
    // How a goal knows it's done.
    enum Check { Look, Walk, Sprint, Jump, View, Hotbar, Inventory, CraftingTab, BuildMenu, PauseMenu, Item, Eat, CraftArmor, WearArmor, Perk }

    class Goal
    {
        public string text;   // the words; {Jump} = the player's key for that job
        public Check check;
        public string item;   // Check.Item: the Item Id to get (Wood, Copper, StonePickaxe...)
        public bool done;

        public Goal(string text, Check check, string item = null)
        {
            this.text = text;
            this.check = check;
            this.item = item;
        }
    }

    // One goal shown in the box.
    class Line
    {
        public Goal goal;
        public GameObject row;
        public CanvasGroup group;
        public TMP_Text text;
        public Transform tick;
        public float doneAt = -1f;   // when it was ticked (unscaled time), -1 = not yet
        public bool faded;           // its fade-out has ended: it can be removed now
    }

    [Header("Goals box")]
    [Tooltip("How many goals the box lists at once (the next ones not done yet).")]
    [Range(1, 10)]
    [SerializeField] int shownAtOnce = 6;
    [Tooltip("Seconds a finished goal stays in the box (ticked, green) before the next one takes its place.")]
    [Range(0.2f, 5f)]
    [SerializeField] float doneSeconds = 1.2f;
    [Tooltip("The color of a finished goal's words.")]
    [SerializeField] Color doneColor = new Color(0.55f, 1f, 0.55f);
    [Tooltip("The color of key names inside the words.")]
    [SerializeField] Color keyColor = new Color(1f, 0.82f, 0.3f);
    [Tooltip("A goal finished while it wasn't in the box (out of order) says \"Goal done: ...\" in the messages.")]
    [SerializeField] bool tellHiddenGoals = true;

    [Header("How much counts")]
    [Tooltip("Degrees the camera must turn for \"Look around\".")]
    [SerializeField] float lookDegrees = 120f;
    [Tooltip("Meters to walk for \"Walk\".")]
    [SerializeField] float walkMeters = 8f;
    [Tooltip("Seconds of sprinting for \"Sprint\".")]
    [SerializeField] float sprintSeconds = 1f;

    [Header("Marker")]
    [Tooltip("The armor piece the gold marker leads to for \"Craft a piece of armor\" (its recipe's Copper: the " +
             "grassland cave). The cheapest: Copper Gloves, 3 Copper.")]
    [SerializeField] string armorToCraft = "CopperGloves";

    [Header("The end")]
    [Tooltip("The title screen's scene: YES (and the pause menu's FINISH / SKIP TUTORIAL) opens its NEW GAME page.")]
    [SerializeField] string titleScene = "MainTitleScene";
    [Tooltip("Seconds after the last goal before \"TUTORIAL COMPLETE\" opens (the last tick plays first).")]
    [Range(0f, 5f)]
    [SerializeField] float completeDelay = 1.5f;

    const float PollSeconds = 0.5f;     // how often the inventory, armor and perks are checked
    const float TeleportMeters = 3f;    // a bigger jump in one frame is a teleport (respawn), not walking
    const string DefaultTitleScene = "MainTitleScene";
    public const string FoodWanted = "Food";     // WantedNow: something to eat (the marker: a berry bush)
    public const string ChestWanted = "Chest";   // WantedNow: a chest to open

    static TutorialGoals instance;
    static bool leaving;                // on the way to the title screen: nothing more to do

    readonly List<Goal> goals = new List<Goal>();
    readonly List<Line> lines = new List<Line>();
    bool allDone, completeShown, dialogOpen, timeStopped;
    float allDoneAt, nextPoll, timeScaleBefore = 1f;
    string keyHex;

    // What the goals watch (found in Start).
    PlayerController controller;
    PlayerJump jump;
    CameraController cameraController;
    InventoryWindow inventoryWindow;
    CraftingMenu craftingMenu;
    BuildMenu buildMenu;
    ItemConsumer consumer;
    Camera cam;
    Vector3 lastLook, lastSpot;
    bool startFirstPerson;
    int startHotbar;
    float looked, walked, sprinted;

    // The box and the end dialog (found in Awake).
    Transform list, template;
    TMP_Text title, count, note, completeText;
    Image barFill;
    Sprite tickSprite;
    GameObject complete;
    CanvasGroup completeGroup;
    RectTransform completeBox;
    Button yesButton, noButton;

    // ===== Unity messages (Unity calls these) =====
    void Awake()
    {
        instance = this;
        leaving = false;
        keyHex = ColorUtility.ToHtmlStringRGB(keyColor);
        MakeGoals();

        Transform box = FindDeep(transform, "Goals");
        if (box == null) Debug.LogWarning("TutorialGoals: no \"Goals\" child. Run Tools > UI > Build Tutorial UI.", this);
        if (box != null)
        {
            title = Text(box, "GoalsTitle");
            count = Text(box, "GoalsCount");
            note = Text(box, "GoalsNote");
            list = FindDeep(box, "GoalList");
            template = FindDeep(box, "GoalTemplate");
            Transform bar = FindDeep(box, "GoalsBar");
            Transform fill = bar != null ? FindDeep(bar, "Fill") : null;
            barFill = fill != null ? fill.GetComponent<Image>() : null;
            Transform tick = template != null ? FindDeep(template, "Tick") : null;
            tickSprite = tick != null && tick.GetComponent<Image>() != null ? tick.GetComponent<Image>().sprite : null;
            if (template != null) template.gameObject.SetActive(false);
        }

        Transform end = FindDeep(transform, "Complete");
        if (end != null)
        {
            complete = end.gameObject;
            completeGroup = GetOrAdd<CanvasGroup>(complete);
            completeBox = FindDeep(end, "Box") as RectTransform;
            completeText = Text(end, "CompleteText");
            yesButton = ButtonIn(end, "YesButton");
            noButton = ButtonIn(end, "NoButton");
            if (yesButton != null) yesButton.onClick.AddListener(GoToNewGame);
            if (noButton != null) noButton.onClick.AddListener(() => CloseComplete(true));
            complete.SetActive(false);
        }
    }

    void OnEnable()
    {
        PlayerInventory.ItemAdded += OnItemAdded;
        KeyBindings.Changed += RefreshWords;
        MenuState.CloseAllRequested += CloseForOthers;
    }

    void OnDisable()
    {
        PlayerInventory.ItemAdded -= OnItemAdded;
        KeyBindings.Changed -= RefreshWords;
        MenuState.CloseAllRequested -= CloseForOthers;
    }

    void Start()
    {
        controller = FindFirstObjectByType<PlayerController>();
        jump = FindFirstObjectByType<PlayerJump>();
        cameraController = FindFirstObjectByType<CameraController>();
        inventoryWindow = FindFirstObjectByType<InventoryWindow>(FindObjectsInactive.Include);
        craftingMenu = FindFirstObjectByType<CraftingMenu>(FindObjectsInactive.Include);
        buildMenu = FindFirstObjectByType<BuildMenu>(FindObjectsInactive.Include);
        consumer = FindFirstObjectByType<ItemConsumer>();
        cam = Camera.main;

        if (jump != null) jump.Jumped += OnJumped;
        if (consumer != null) consumer.Consumed += OnAte;
        if (cam != null) lastLook = cam.transform.forward;
        if (controller != null) lastSpot = controller.transform.position;
        startFirstPerson = cameraController != null && cameraController.IsFirstPerson;
        startHotbar = PlayerInventory.Instance != null ? PlayerInventory.Instance.ActiveHotbar : PlayerInventory.NoHotbar;

        RefreshWords();
        Fill();
    }

    void Update()
    {
        if (leaving) return;
        if (dialogOpen)
        {
            if (KeyBindings.BackPressed()) CloseComplete(true);   // Esc / the pause key = NO
            return;
        }

        WatchControls();
        if (Time.unscaledTime >= nextPoll)
        {
            nextPoll = Time.unscaledTime + PollSeconds;
            WatchThings();
        }
        UpdateLines();

        if (allDone && !completeShown && Time.unscaledTime >= allDoneAt + completeDelay && !MenuState.AnyOpen)
            ShowComplete();
    }

    void OnDestroy()
    {
        if (jump != null) jump.Jumped -= OnJumped;
        if (consumer != null) consumer.Consumed -= OnAte;
        if (dialogOpen) Release();   // the scene ended while the dialog was up: time runs again
        if (instance == this) instance = null;
    }

    // Statics outlive Play sessions when domain reload is off: start clean each time.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        instance = null;
        leaving = false;
    }

    [ContextMenu("Test: Finish Every Goal")]
    void TestFinishAll()
    {
        if (!Application.isPlaying) return;
        foreach (Goal goal in goals) Mark(goal);
    }

    // Ticks every goal before "mine Gold", without giving anything: the gold marker then leads to the desert cave.
    [ContextMenu("Test: Skip To The Desert Goal")]
    void TestSkipToDesert()
    {
        if (!Application.isPlaying) return;
        foreach (Goal goal in goals)
        {
            if (goal.check == Check.Item && goal.item == "Gold") break;
            Mark(goal);
        }
    }

    // ===== My methods =====
    // True in the tutorial (a scene with this script): the pause menu shows its tutorial buttons, GameSetup stays out.
    public static bool Active => instance != null && instance.isActiveAndEnabled;
    // True once every goal is done (the pause menu's SKIP TUTORIAL then reads FINISH TUTORIAL).
    public static bool Completed => instance != null && instance.allDone;
    public static int Total => instance != null ? instance.goals.Count : 0;
    public static int DoneCount => instance != null ? instance.goals.FindAll(g => g.done).Count : 0;

    // For TutorialNavigator (the gold marker): what each goal not done yet needs, in the goals' order: an Item Id (a
    // material to gather, or a tool / armor to craft: the marker follows its recipe), FoodWanted or ChestWanted. Goals
    // about keys and menus need no place and are left out.
    public static void WantedNow(List<string> into)
    {
        into.Clear();
        if (instance == null) return;
        foreach (Goal goal in instance.goals)
        {
            if (goal.done) continue;
            string want = instance.WantedFor(goal);
            if (!string.IsNullOrEmpty(want)) into.Add(want);
        }
    }

    // To the title screen's NEW GAME page (YES here, or the pause menu's SKIP / FINISH TUTORIAL).
    public static void GoToNewGame()
    {
        if (leaving) return;
        leaving = true;
        string scene = instance != null && !string.IsNullOrEmpty(instance.titleScene) ? instance.titleScene : DefaultTitleScene;
        if (instance != null && instance.dialogOpen) instance.Release();
        Time.timeScale = 1f;
        TitleMenu.OpenNewGameNext = true;   // the title screen opens straight on the NEW GAME page
        ScreenFader.LoadScene(scene, "", "");
    }

    // The goals, in the order a new player meets them. {Key} = the player's key for that job ({Pause} = the pause key).
    void MakeGoals()
    {
        goals.Clear();
        goals.Add(new Goal("Look around with the mouse", Check.Look));
        goals.Add(new Goal("Walk with {MoveForward} {MoveLeft} {MoveBack} {MoveRight}", Check.Walk));
        goals.Add(new Goal("Sprint: hold {Sprint} while walking forward", Check.Sprint));
        goals.Add(new Goal("Jump with {Jump}", Check.Jump));
        goals.Add(new Goal("Switch the camera view with {ToggleView}", Check.View));
        goals.Add(new Goal("Open the pause menu with {Pause}", Check.PauseMenu));
        goals.Add(new Goal("Chop a tree for Wood (left click)", Check.Item, "Wood"));
        goals.Add(new Goal("Pick a hotbar slot: {Hotbar1} - {Hotbar8} or the mouse wheel", Check.Hotbar));
        goals.Add(new Goal("Open the inventory with {Inventory}", Check.Inventory));
        goals.Add(new Goal("Open the inventory's Crafting tab", Check.CraftingTab));
        goals.Add(new Goal("Craft Planks from Wood", Check.Item, "Plank"));
        goals.Add(new Goal("Craft a Wooden Pickaxe", Check.Item, "WoodenPickaxe"));
        goals.Add(new Goal("Mine a rock for Stone", Check.Item, "Stone"));
        goals.Add(new Goal("Craft a Stone Pickaxe", Check.Item, "StonePickaxe"));
        goals.Add(new Goal("Pick berries from a bush with {Interact}", Check.Item, "Berry"));
        goals.Add(new Goal("Eat: put berries in the hotbar, pick them, press {Consume}", Check.Eat));
        goals.Add(new Goal("Hunt a deer for Meat", Check.Item, "Meat"));
        goals.Add(new Goal("Open the build menu with {Build}", Check.BuildMenu));
        goals.Add(new Goal("Open a chest with {Interact} and buy a perk", Check.Perk));
        goals.Add(new Goal("Mine Copper in the grassland cave (gold marker)", Check.Item, "Copper"));
        goals.Add(new Goal("Mine Iron in the grassland cave", Check.Item, "Iron"));
        goals.Add(new Goal("Craft a piece of armor", Check.CraftArmor));
        goals.Add(new Goal("Wear it: Gear tab, click its slot", Check.WearArmor));
        goals.Add(new Goal("Craft an Iron Pickaxe", Check.Item, "IronPickaxe"));
        goals.Add(new Goal("Go to the desert cave (gold marker): mine Gold", Check.Item, "Gold"));
        goals.Add(new Goal("Craft a Gold Pickaxe", Check.Item, "GoldPickaxe"));
        goals.Add(new Goal("Go to the snow cave (gold marker): mine a Diamond", Check.Item, "Diamond"));
    }

    // What a goal needs from the world (null = nothing: it's about a key or a menu).
    string WantedFor(Goal goal)
    {
        switch (goal.check)
        {
            case Check.Item: return goal.item;
            case Check.Eat: return FoodWanted;
            case Check.Perk: return ChestWanted;
            case Check.CraftArmor: return armorToCraft;
            default: return null;
        }
    }

    // The key goals, checked every frame (they're quick to check).
    void WatchControls()
    {
        bool playing = !MenuState.AnyOpen && Cursor.lockState == CursorLockMode.Locked;

        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            Vector3 look = cam.transform.forward;
            if (playing) looked += Vector3.Angle(lastLook, look);
            lastLook = look;
            if (looked >= lookDegrees) Mark(Check.Look);
        }

        if (controller != null)
        {
            Vector3 spot = controller.transform.position;
            Vector3 step = spot - lastSpot;
            step.y = 0f;
            if (step.magnitude < TeleportMeters) walked += step.magnitude;
            lastSpot = spot;
            if (walked >= walkMeters) Mark(Check.Walk);

            if (controller.IsSprinting) sprinted += Time.deltaTime;
            if (sprinted >= sprintSeconds) Mark(Check.Sprint);
        }

        if (cameraController != null && cameraController.IsFirstPerson != startFirstPerson) Mark(Check.View);
        if (PlayerInventory.Instance != null && PlayerInventory.Instance.ActiveHotbar != startHotbar) Mark(Check.Hotbar);
        if (inventoryWindow != null && inventoryWindow.IsOpen)
        {
            Mark(Check.Inventory);
            if (craftingMenu != null && craftingMenu.gameObject.activeInHierarchy) Mark(Check.CraftingTab);   // its tab's page is showing
        }
        if (buildMenu != null && buildMenu.IsOpen) Mark(Check.BuildMenu);
        if (PauseMenu.IsOpen) Mark(Check.PauseMenu);
    }

    // The things goals (items, armor, perks), checked a few times a second: the inventory may get them any way.
    void WatchThings()
    {
        PlayerInventory inventory = PlayerInventory.Instance;
        if (inventory != null)
        {
            foreach (Goal goal in goals)
                if (!goal.done && goal.check == Check.Item && inventory.Count(goal.item) > 0) Mark(goal);
            foreach (PlayerInventory.Slot slot in inventory.Slots)
                if (!slot.IsEmpty && slot.data != null && slot.data.IsArmor) Mark(Check.CraftArmor);
        }

        PlayerArmor armor = PlayerArmor.Current;
        if (armor != null && armor.ProtectionPercent > 0f)
        {
            Mark(Check.CraftArmor);   // worn, so it was made
            Mark(Check.WearArmor);
        }

        PlayerPerks perks = PlayerPerks.Current;
        if (perks != null && perks.Owned.Count > 0) Mark(Check.Perk);
    }

    void OnItemAdded(PlayerInventory.Slot slot, int amount)
    {
        if (slot == null) return;
        if (slot.data != null && slot.data.IsArmor) Mark(Check.CraftArmor);
        foreach (Goal goal in goals)
            if (!goal.done && goal.check == Check.Item && goal.item == slot.id) Mark(goal);
    }

    void OnJumped() => Mark(Check.Jump);
    void OnAte(ItemData food) => Mark(Check.Eat);

    void Mark(Check check)
    {
        foreach (Goal goal in goals)
            if (!goal.done && goal.check == check) Mark(goal);
    }

    // A goal is done: ticked in the box (or a message, when it isn't shown), and the end once every goal is done.
    void Mark(Goal goal)
    {
        if (goal.done || leaving) return;
        goal.done = true;
        if (tellHiddenGoals && LineOf(goal) == null)
            NotificationFeed.Show("Goal done: " + Plain(goal.text), tickSprite);

        if (!allDone && goals.TrueForAll(g => g.done))
        {
            allDone = true;
            allDoneAt = Time.unscaledTime;
        }
        ShowCount();
    }

    // Ticks finished lines, lets them go after Done Seconds and fills the box with the next goals.
    void UpdateLines()
    {
        float now = Time.unscaledTime;
        bool changed = false;
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            Line line = lines[i];
            if (line.goal.done && line.doneAt < 0f) Tick(line, now);
            // Removed only once its fade-out has ended (a separate timer could end a frame before the fade does, and the
            // fade would then touch a destroyed line). The time limit is for a fade that was stopped (box switched off).
            bool stuck = line.doneAt >= 0f && now - line.doneAt > doneSeconds + 3f;
            if (line.faded || stuck)
            {
                line.row.SetActive(false);   // off at once: the layout stops counting it (Destroy waits for the frame's end)
                Destroy(line.row);
                lines.RemoveAt(i);
                changed = true;
            }
        }
        if (changed || lines.Count < shownAtOnce) Fill();
    }

    // Adds the next goals not done yet (in order) until the box shows Shown At Once of them.
    void Fill()
    {
        if (list == null || template == null) return;
        foreach (Goal goal in goals)
        {
            if (lines.Count >= shownAtOnce) break;
            if (goal.done || LineOf(goal) != null) continue;
            lines.Add(MakeLine(goal));
        }
    }

    Line MakeLine(Goal goal)
    {
        GameObject row = Instantiate(template.gameObject, list);
        row.name = "Goal";
        row.SetActive(true);
        Line line = new Line
        {
            goal = goal,
            row = row,
            group = GetOrAdd<CanvasGroup>(row),
            text = Text(row.transform, "Text"),
            tick = FindDeep(row.transform, "Tick"),
        };
        if (line.text != null) line.text.text = Words(goal.text);
        if (line.tick != null) line.tick.gameObject.SetActive(false);
        line.group.alpha = 0f;
        UITween.Fade(this, line.group, 1f, 0.3f);   // the new goal fades in
        return line;
    }

    // The tick pops in, the words turn green, then the line fades away.
    void Tick(Line line, float now)
    {
        line.doneAt = now;
        if (line.text != null) line.text.color = doneColor;
        if (line.tick != null)
        {
            line.tick.gameObject.SetActive(true);
            line.tick.localScale = Vector3.one * 0.2f;
            UITween.Scale(this, line.tick, Vector3.one, 0.3f);
        }
        UITween.Fade(this, line.group, 0f, 0.3f, UITween.Ease.OutCubic, Mathf.Max(0f, doneSeconds - 0.3f), () => line.faded = true);
    }

    Line LineOf(Goal goal) => lines.Find(l => l.goal == goal);

    // The count, the bar and the note under the goals.
    void ShowCount()
    {
        int done = goals.FindAll(g => g.done).Count;
        if (count != null) count.text = done + " / " + goals.Count;
        if (barFill != null) barFill.fillAmount = goals.Count > 0 ? done / (float)goals.Count : 0f;
        if (title != null) title.text = allDone ? "ALL GOALS DONE!" : "TUTORIAL GOALS";
        if (note != null)
        {
            string regrow = TutorialMap.Current != null ? TutorialMap.Current.RegrowSeconds.ToString("0") : "30";
            note.text = allDone
                ? Words("Press {Pause}, then FINISH TUTORIAL, to start a real game.")
                : Words("Used-up things grow back after " + regrow + " s.  {Pause}: pause menu.");
        }
    }

    // A key was changed: every shown goal and the note use the new key names.
    void RefreshWords()
    {
        foreach (Line line in lines)
            if (line.text != null) line.text.text = Words(line.goal.text);
        ShowCount();
    }

    // "TUTORIAL COMPLETE": the game stops and asks (YES = the NEW GAME page, NO = keep practising).
    void ShowComplete()
    {
        completeShown = true;
        if (complete == null) return;
        dialogOpen = true;
        timeStopped = Time.timeScale > 0f;
        if (timeStopped)
        {
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
        }
        MenuState.SetOpen(this, true);
        MenuState.SetKeysCaptured(this, true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (completeText != null)
            completeText.text = Words("You know the game now! Go to the NEW GAME page and start a real game?\n\n" +
                                      "<size=80%>Not yet? Keep practising: press {Pause} any time, and the pause menu's " +
                                      "FINISH TUTORIAL button takes you there.</size>");
        complete.SetActive(true);
        complete.transform.SetAsLastSibling();
        completeGroup.alpha = 0f;
        UITween.Fade(this, completeGroup, 1f, 0.25f);
        if (completeBox != null)
        {
            completeBox.localScale = Vector3.one * 0.85f;
            UITween.Scale(this, completeBox, Vector3.one, 0.35f);
        }
    }

    // NO (or another menu closed everything): back to the game.
    void CloseComplete(bool lockCursor)
    {
        if (!dialogOpen) return;
        if (complete != null) complete.SetActive(false);
        Release();
        if (!lockCursor || MenuState.AnyOpen) return;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void CloseForOthers()
    {
        CloseComplete(false);
    }

    void Release()
    {
        dialogOpen = false;
        MenuState.SetOpen(this, false);
        MenuState.SetKeysCaptured(this, false);
        if (timeStopped) Time.timeScale = timeScaleBefore;
        timeStopped = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // The words with {Key} turned into the player's key names (gold, bold).
    string Words(string text)
    {
        return Regex.Replace(text, @"\{(\w+)\}", match =>
            "<b><color=#" + keyHex + ">" + KeyBindingMenu.KeyName(KeyFor(match.Groups[1].Value)) + "</color></b>");
    }

    // The words with plain key names (for a message).
    static string Plain(string text)
    {
        return Regex.Replace(text, @"\{(\w+)\}", match => KeyBindingMenu.KeyName(KeyFor(match.Groups[1].Value)));
    }

    // The player's key for a job ("Jump", "Pause" = the pause menu key).
    static KeyCode KeyFor(string job)
    {
        if (job == "Pause") return KeyBindings.Pause;
        return System.Enum.TryParse(job, out KeyAction action) ? KeyBindings.Get(action) : KeyCode.None;
    }

    // Not "GetComponent() ?? AddComponent()": in the Editor a missing component comes back as a fake null that ?? doesn't see.
    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T found = go.GetComponent<T>();
        return found != null ? found : go.AddComponent<T>();
    }

    static TMP_Text Text(Transform parent, string childName)
    {
        Transform found = FindDeep(parent, childName);
        return found != null ? found.GetComponent<TMP_Text>() : null;
    }

    static Button ButtonIn(Transform parent, string childName)
    {
        Transform found = FindDeep(parent, childName);
        return found != null ? found.GetComponent<Button>() : null;
    }

    // A child (or grandchild...) with this name, or null. Switched-off children count too.
    static Transform FindDeep(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
            Transform found = FindDeep(child, childName);
            if (found != null) return found;
        }
        return null;
    }
}
