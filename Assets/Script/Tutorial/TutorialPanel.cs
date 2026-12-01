/*
First Date: 1/12/2026
Date: 1/12/2026
Author: Tony
Use by: TutorialCanvas (Assets/Prefabs/UI/Tutorial/TutorialCanvas.prefab, made by Tools > UI > Build Tutorial UI; the
        tutorial scene has one, next to TutorialGoals) and HowToPlayCanvas (Assets/Prefabs/UI/HowToPlay/
        HowToPlayCanvas.prefab, made by Tools > UI > Build How To Play; GameScene and ProceduralGenerateScene have one).
Unity Editor: Nothing to connect: it finds its parts by NAME: "Panel" (switched off) > Backdrop, Window > PageTitle,
              PageCount, Intro, Body, Dots > DotTemplate, PrevButton, NextButton, DoneButton, Templates (switched off) >
              Row (Keys + Text), KeyCap (Label), Word, Picture, MouseLeft, MouseRight, MouseMiddle, MouseWheel; and
              "Confirm" (switched off) > Box > ConfirmText, YesButton, NoButton.
              HowToPlayCanvas also has Window > ShowAtStart (a Toggle: "Show at the start of every game").
              Page Set = which pages: Tutorial, or How To Play (the old world's or the new world's, found by itself).
              Ask Before Closing = DONE asks "Are you sure...?" first (the tutorial; off for How to play).
              Items / Pictures = the pictures the pages can show (the builder fills them). Show On Start = the pages
              open by themselves when the scene starts (How to play: once per START GAME, and only while the player
              leaves "Show at the start of every game" ticked).
              Testing: Play TutorialScene: the pages open after the fade-in. < and > (or the left / right arrow keys)
              turn the pages; DONE asks first (YES = start practising, NO = back to the pages; Esc or the pause key = NO).
              Then press P (the pause key) and click TUTORIAL PANEL: the pages open again. Change a key in the pause
              menu's KEY BINDINGS: the pages show the new key.
              How to play: Play GameScene (or start a game from the title screen): the pages open after the fade-in,
              DONE closes them. P > HOW TO PLAY shows them again.
Purpose: The tutorial's pages: what the player can do and with which keys (drawn as key caps and mouse pictures from the
         player's own key settings, so a changed key shows as changed), next to pictures of the items: moving, hands and
         items, crafting and building, how to get better gear in each biome (wooden, stone, copper and iron in the
         grassland; iron and gold in the desert; gold and diamond in the snow), day and night (no monsters by day, the
         monsters get stronger every night, not by biome), and this tutorial itself. While it is open the game stops,
         the mouse is free and the player's keys do nothing. DONE asks "Are you sure...?" with a green YES and a red NO,
         and says the pause menu can show the pages again.
         How to play (1/12/2026, in the old and new world): the same window with other pages: the goal (survive the
         days set on the NEW GAME page), this world (the old world's hand-made map inside its barrier, or the new world's
         endless land: its biomes and caves, a new world after dying), what is NOT like the tutorial (deer run away, used
         up things don't grow back, monsters come at night, no goals or marker), the keys, better gear and the nights'
         monsters. It opens once each time a game starts from START GAME (GameSetup.StartCount; not again after Play
         Again or the new world's restart after dying), unless the player unticked "Show at the start of every game"
         (saved on the computer). DONE just closes it.
         The words of the pages are in Pages() (the tutorial) and HowToPlayPages() below. In a page's words, {Jump} is the player's key for that job (a
         KeyAction name; {Pause} = the pause menu key), {Regrow} the seconds a used-up thing takes to grow back, {Days}
         the days to win (VictoryScreen), {DesertFrom} / {SnowFrom} where the new world's desert / snow can start. In a
         row's pictures: {Jump} = a key cap (a mouse picture for mouse buttons), #MouseLeft / #MouseRight /
         #MouseMiddle / #MouseWheel = a mouse picture, @Wood = an item's picture, %Coin = a picture from Pictures,
         =Esc = a key cap with those letters, ~or = a small word.
Requirement: TutorialPanel.cs x-> KeyBindings.cs, KeyBindingMenu.cs, MenuState.cs, ItemData.cs, UIAnimatedImage.cs, UITween.cs
             TutorialPanel.cs o-> ScreenFader.cs, TutorialMap.cs, GameSetup.cs, VictoryScreen.cs, WorldGenerator.cs
             TutorialPanel.cs <-x TutorialSceneBuilder.cs, TutorialUIBuilder.cs
             TutorialPanel.cs <-o PauseMenu.cs
*/
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]   // one set of tutorial pages
public class TutorialPanel : MonoBehaviour
{
    // ===== Fields =====
    // A picture the pages can show by name (%Coin in a row = the picture named Coin).
    [System.Serializable]
    public class Picture
    {
        public string name;
        public Sprite sprite;
    }

    // One page: its title, a line under it and its rows.
    class Page
    {
        public string title;
        public string intro;
        public List<Row> rows = new List<Row>();

        public Page(string title, string intro)
        {
            this.title = title;
            this.intro = intro;
        }

        public Page Add(string pictures, string text)
        {
            rows.Add(new Row { pictures = pictures, text = text });
            return this;
        }
    }

    // One row: pictures on the left (keys, mouse buttons, items), words on the right.
    class Row
    {
        public string pictures;
        public string text;
    }

    // Which pages this panel shows.
    public enum PageSet { Tutorial, HowToPlay }

    [Header("Pages")]
    [Tooltip("Tutorial = the tutorial's pages (TutorialScene). How To Play = the game's pages (the old world's or the " +
             "new world's, found by itself).")]
    [SerializeField] PageSet pageSet = PageSet.Tutorial;
    [Tooltip("DONE asks \"Are you sure...?\" first (the tutorial). Off = DONE just closes the pages (How to play).")]
    [SerializeField] bool askBeforeClosing = true;

    [Header("Opening")]
    [Tooltip("Opens the pages by themselves when the scene starts (after the screen has faded in). How to play: once " +
             "per START GAME, and only while \"Show at the start of every game\" is ticked.")]
    [SerializeField] bool showOnStart = true;
    [Tooltip("Seconds to wait after the fade-in before the pages open.")]
    [Range(0f, 3f)]
    [SerializeField] float openDelay = 0.4f;

    [Header("Pictures")]
    [Tooltip("Items the pages show (@Id in a row: @Wood = the Wood item's picture). The builder fills it.")]
    [SerializeField] List<ItemData> items = new List<ItemData>();
    [Tooltip("Other pictures the pages show (%Name in a row: %Coin, %Moon, %Trophy...). The builder fills it.")]
    [SerializeField] List<Picture> pictures = new List<Picture>();

    [Header("Look")]
    [Tooltip("The color of key names inside the words.")]
    [SerializeField] Color keyColor = new Color(1f, 0.82f, 0.3f);
    [Tooltip("The dot of the page you're on.")]
    [SerializeField] Color dotOnColor = new Color(1f, 0.82f, 0.3f);
    [Tooltip("The other pages' dots.")]
    [SerializeField] Color dotOffColor = new Color(1f, 1f, 1f, 0.25f);
    [Tooltip("How see-through a button is when it can't be used (< on the first page, > on the last).")]
    [Range(0f, 1f)]
    [SerializeField] float offButtonAlpha = 0.3f;

    const string PanelName = "Panel";
    const string ConfirmName = "Confirm";
    const string ShowAtStartName = "ShowAtStart";            // How to play's tick box (in the Window)
    const string ShowAtStartKey = "HowToPlay_ShowAtStart";    // PlayerPrefs: 1 = open How to play when a game starts
    const float CapHeight = 54f;      // a key cap's height (px)
    const float CapPadding = 30f;     // room left and right of a key cap's letters (px)

    static TutorialPanel instance;
    static int shownForStart = -1;   // How to play was last opened for this START GAME (GameSetup.StartCount)

    List<Page> pages;
    int page;
    bool open, confirming;
    bool timeStopped;
    float timeScaleBefore = 1f;
    string keyHex;

    GameObject panel, confirm;
    CanvasGroup panelGroup, confirmGroup;
    RectTransform window, confirmBox;
    TMP_Text pageTitle, pageCount, intro, confirmText;
    Transform body, dots, dotTemplate;
    Transform rowTemplate, capTemplate, wordTemplate, pictureTemplate;
    readonly Dictionary<string, Transform> mouseTemplates = new Dictionary<string, Transform>();
    Button prevButton, nextButton, doneButton, yesButton, noButton;
    Toggle showAtStart;

    // ===== Unity messages (Unity calls these) =====
    void Awake()
    {
        instance = this;
        pages = pageSet == PageSet.Tutorial ? Pages() : HowToPlayPages(WorldGenerator.Current != null);
        keyHex = ColorUtility.ToHtmlStringRGB(keyColor);

        Transform panelT = FindDeep(transform, PanelName);
        Transform confirmT = FindDeep(transform, ConfirmName);
        panel = panelT != null ? panelT.gameObject : null;
        confirm = confirmT != null ? confirmT.gameObject : null;
        if (panel == null) Debug.LogWarning("TutorialPanel: no \"" + PanelName + "\" child. Run Tools > UI > Build Tutorial UI.", this);
        if (panel != null)
        {
            panelGroup = GetOrAdd<CanvasGroup>(panel);
            window = FindDeep(panelT, "Window") as RectTransform;
            pageTitle = Text(panelT, "PageTitle");
            pageCount = Text(panelT, "PageCount");
            intro = Text(panelT, "Intro");
            body = FindDeep(panelT, "Body");
            dots = FindDeep(panelT, "Dots");
            dotTemplate = dots != null ? FindDeep(dots, "DotTemplate") : null;
            rowTemplate = FindDeep(panelT, "Row");
            capTemplate = FindDeep(panelT, "KeyCap");
            wordTemplate = FindDeep(panelT, "Word");
            pictureTemplate = FindDeep(panelT, "Picture");
            foreach (string mouse in new[] { "MouseLeft", "MouseRight", "MouseMiddle", "MouseWheel" })
            {
                Transform found = FindDeep(panelT, mouse);
                if (found != null) mouseTemplates[mouse] = found;
            }
            prevButton = ButtonIn(panelT, "PrevButton");
            nextButton = ButtonIn(panelT, "NextButton");
            doneButton = ButtonIn(panelT, "DoneButton");
            if (prevButton != null) prevButton.onClick.AddListener(() => Turn(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => Turn(1));
            if (doneButton != null) doneButton.onClick.AddListener(AskToClose);
            Transform tick = FindDeep(panelT, ShowAtStartName);
            showAtStart = tick != null ? tick.GetComponentInChildren<Toggle>(true) : null;
            if (showAtStart != null)
            {
                showAtStart.SetIsOnWithoutNotify(ShowAtStart);
                showAtStart.onValueChanged.AddListener(on =>
                {
                    PlayerPrefs.SetInt(ShowAtStartKey, on ? 1 : 0);
                    PlayerPrefs.Save();
                });
                if (pageSet != PageSet.HowToPlay) tick.gameObject.SetActive(false);   // only How to play has it
            }
            panel.SetActive(false);
        }
        if (confirm != null)
        {
            confirmGroup = GetOrAdd<CanvasGroup>(confirm);
            confirmBox = FindDeep(confirmT, "Box") as RectTransform;
            confirmText = Text(confirmT, "ConfirmText");
            yesButton = ButtonIn(confirmT, "YesButton");
            noButton = ButtonIn(confirmT, "NoButton");
            if (yesButton != null) yesButton.onClick.AddListener(() => Close(true));
            if (noButton != null) noButton.onClick.AddListener(StayOnPages);
            confirm.SetActive(false);
        }
    }

    void OnEnable()
    {
        MenuState.CloseAllRequested += CloseForOthers;   // the player died: close without asking
        KeyBindings.Changed += Redraw;                   // a key was changed: show the new one
    }

    void OnDisable()
    {
        MenuState.CloseAllRequested -= CloseForOthers;
        KeyBindings.Changed -= Redraw;
    }

    void Start()
    {
        if (!showOnStart) return;
        if (pageSet == PageSet.HowToPlay)
        {
            // Once per START GAME (not again after Play Again or the new world's restart), and only if wanted.
            if (!ShowAtStart || shownForStart == GameSetup.StartCount) return;
            shownForStart = GameSetup.StartCount;
        }
        StartCoroutine(OpenAfterFade());
    }

    void Update()
    {
        if (!open) return;
        if (confirming)
        {
            if (KeyBindings.BackPressed()) StayOnPages();   // Esc / the pause key = NO
            return;
        }
        if (KeyBindings.BackPressed()) AskToClose();          // Esc / the pause key = DONE (it still asks)
        else if (Input.GetKeyDown(KeyCode.LeftArrow)) Turn(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow)) Turn(1);
    }

    void OnDestroy()
    {
        if (open) Release();   // the scene ended while open: time runs again
        if (instance == this) instance = null;
    }

    // Statics outlive Play sessions when domain reload is off: start clean each time.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        instance = null;
        shownForStart = -1;
    }

    // ===== My methods =====
    public static bool IsOpen => instance != null && instance.open;

    // True when the scene has pages to show (the pause menu then shows its button for them).
    public static bool Exists => instance != null && instance.isActiveAndEnabled;

    // The pause menu's words for its button: TUTORIAL PANEL in the tutorial, HOW TO PLAY in the game.
    public static string ButtonLabel => instance != null && instance.pageSet == PageSet.HowToPlay ? "HOW TO PLAY" : "TUTORIAL PANEL";

    // How to play opens when a game starts (the tick box "Show at the start of every game", saved on the computer).
    public static bool ShowAtStart => PlayerPrefs.GetInt(ShowAtStartKey, 1) == 1;

    // The pause menu's TUTORIAL PANEL: the pages open again, on the first page.
    public static void ShowAgain()
    {
        if (instance != null) instance.Open(0);
    }

    // The words of every page. {Key} = the player's key for that job; see the header for the picture codes.
    static List<Page> Pages()
    {
        return new List<Page>
        {
            new Page("WELCOME", "A small practice world: learn the game here, then start a real one.")
                .Add("@Wood @Stone @Berry", "<b>GATHER:</b> chop trees, mine rocks, pick berries and hunt deer.")
                .Add("@WoodenPickaxe @CopperChestplate", "<b>CRAFT:</b> make tools, armor and food from what you gather.")
                .Add("{Build}", "<b>BUILD:</b> walls, floors, roofs and bear traps keep you safe.")
                .Add("%Moon %Trophy", "<b>SURVIVE:</b> monsters come every night. Live through the days set on the NEW GAME page to win.")
                .Add("=< =>", "Turn the pages with the arrows at the bottom (or the arrow keys)."),

            new Page("MOVING", "Your keys are shown as you set them. Change them in the pause menu: KEY BINDINGS.")
                .Add("{MoveForward} {MoveLeft} {MoveBack} {MoveRight}", "Walk. The arrow keys work too.")
                .Add("=Mouse", "Look around.")
                .Add("{Sprint}", "Hold it while walking forward to sprint (it uses stamina).")
                .Add("{Jump}", "Jump (it uses a little stamina).")
                .Add("{ToggleView}", "Switch between first person and third person.")
                .Add("{Pause} ~or =Esc", "Pause menu: settings, keys and these tutorial pages."),

            new Page("HANDS AND ITEMS", "What is in your hand decides what a click does.")
                .Add("#MouseLeft", "Hit: chop trees, mine rocks, hunt and fight. Empty hands punch.")
                .Add("{Interact}", "Open a chest. Pick berries from a bush.")
                .Add("{Consume}", "Eat the food in your hand. With an empty hand it lifts small things.")
                .Add("{Grab}", "Pick up an item lying on the ground.")
                .Add("{Hotbar1} ~- {Hotbar8} #MouseWheel", "Choose what is in your hand from the hotbar at the bottom of the screen.")
                .Add("{Inventory}", "Inventory: your bag, the Crafting tab and the Gear tab. Click a stack to pick it up, click a slot to put it down."),

            new Page("CRAFT AND BUILD", "Open the inventory ({Inventory}) and click the Crafting tab to craft.")
                .Add("%Tick", "Each row shows what it needs (green = you have it). Click CRAFT.")
                .Add("@WoodenPickaxe ~> @StonePickaxe", "A better tool is made from the one before it.")
                .Add("%Armor", "Gear tab: click a slot to put on armor from your bag. Armor takes a share off every hit.")
                .Add("{Build}", "Build menu: pick a building, then place it where its outline is green.")
                .Add("{PlaceBuilding} {CancelBuilding}", "{PlaceBuilding}: build (it keeps building). {CancelBuilding}: back to the list. {Build} or Esc: stop.")
                .Add("#MouseWheel {AutoPlace}", "Wheel: turn it. {AutoPlace}: snap to other pieces, or place it freely."),

            new Page("BETTER GEAR", "Each pickaxe mines the next ore. Walk straight ahead: grassland, then desert, then snow.")
                .Add("@Wood @Stone ~> @WoodenPickaxe @StonePickaxe", "<b>GRASSLAND:</b> wood and stone make Wooden, then Stone tools.")
                .Add("@Copper @Iron", "<b>GRASSLAND CAVES:</b> a Stone Pickaxe mines Copper (armor) and Iron (better tools and armor).")
                .Add("@Iron @Gold", "<b>DESERT CAVES:</b> an Iron Pickaxe mines Gold (and more Iron).")
                .Add("@Gold @Diamond", "<b>SNOW CAVES:</b> a Gold Pickaxe mines Diamonds: the best tools and armor. Snow trees need an Iron Axe.")
                .Add("%Coin", "Chests sell perks for coins, and monsters drop coins. Keep finding resources for better gear."),

            new Page("DAY AND NIGHT", "Gather and craft by day. Survive the night.")
                .Add("", "No monsters during the day: that is the time to gather, craft and build.")
                .Add("%Moon", "Monsters come every night, and every night they are stronger. It is the night that counts, not the biome.")
                .Add("%Hunger", "Keep eating: when hunger runs out, you lose health.")
                .Add("%Heart", "In the new world, dying starts a brand-new world. Get armor before the nights get hard.")
                .Add("%Trophy", "Survive day after day until you win."),

            new Page("THIS TUTORIAL", "Practise everything here: nothing is lost.")
                .Add("%Tick", "Goals at the top left: finish them all to know the game well.")
                .Add("%Pin", "The gold marker shows where to go for your next goal, and how far it is.")
                .Add("@Wood @Berry", "Trees, rocks, berry bushes, deer and chests you use up grow back after {Regrow} seconds.")
                .Add("{Pause}", "Pause menu: TUTORIAL PANEL shows these pages again. SKIP TUTORIAL goes to the NEW GAME page.")
                .Add("", "It is always day here: no monsters. Walk straight ahead to reach the desert and the snow.")
                .Add("=DONE", "Press DONE when you are ready to practise."),
        };
    }

    // The How to play pages (the old world, or the new world with its biomes). Up to 6 rows a page.
    static List<Page> HowToPlayPages(bool newWorld)
    {
        List<Page> list = new List<Page>
        {
            new Page("HOW TO PLAY", "Survive {Days} days and nights to win.")
                .Add("@Wood @Stone @Berry", "<b>GATHER:</b> chop trees, mine rocks, pick berries and hunt deer.")
                .Add("@WoodenPickaxe @CopperChestplate", "<b>CRAFT:</b> tools, armor and food in the inventory's Crafting tab ({Inventory}).")
                .Add("{Build}", "<b>BUILD:</b> walls, floors and bear traps keep the monsters out.")
                .Add("%Moon", "<b>SURVIVE:</b> monsters come every night, and every night they are stronger.")
                .Add("%Trophy", "<b>WIN:</b> live through {Days} days and nights.")
                .Add("=< =>", "Turn the pages with the arrows at the bottom (or the arrow keys)."),
        };

        if (newWorld)
            list.Add(new Page("THE NEW WORLD", "An endless world, made as you walk. A new one every game.")
                .Add("", "You start in the grassland. The desert can start about {DesertFrom} m out, the snow about {SnowFrom} m.")
                .Add("@Copper @Iron", "<b>GRASSLAND CAVES:</b> copper and iron (a Stone Pickaxe mines them).")
                .Add("@Gold @Iron", "<b>DESERT CAVES:</b> gold and iron (an Iron Pickaxe mines gold).")
                .Add("@Diamond @Gold", "<b>SNOW CAVES:</b> diamonds and gold (a Gold Pickaxe mines diamonds). The best chests are out there too.")
                .Add("%Heart", "If you die, a brand-new world starts, back on Day 1."));
        else
            list.Add(new Page("THE OLD WORLD", "A hand-made map, the same land every game.")
                .Add("", "A glowing barrier around the map: you can't pass it.")
                .Add("@Wood @Stone", "Trees, rocks, berry bushes, chests and deer are spread out anew every game.")
                .Add("@Copper @Iron", "Copper and iron rocks lie around the map (a Stone Pickaxe mines them).")
                .Add("", "No gold or diamonds here: those are only in the new world.")
                .Add("%Heart", "If you die, you come back at the start (your items: the NEW GAME page's When I die)."));

        list.Add(new Page("NOT LIKE THE TUTORIAL", "A few things work differently here.")
            .Add("@Meat", "<b>Deer run away</b> when you come close or hit them (in the tutorial they stood still). They are a little slower than you: sneak up, or chase them.")
            .Add("@Wood", "What you use up is gone: trees and rocks don't grow back. Berry bushes grow their berries back.")
            .Add("%Moon", "Nights are real: monsters come every night, none during the day.")
            .Add("", "No goals and no gold marker: you decide what to do next."));

        list.Add(new Page("KEYS", "Your keys, as you set them (change them in the pause menu: KEY BINDINGS).")
            .Add("{MoveForward} {MoveLeft} {MoveBack} {MoveRight}", "Walk. {Sprint}: sprint (stamina). {Jump}: jump.")
            .Add("#MouseLeft", "Hit: chop, mine, hunt and fight. Empty hands punch.")
            .Add("{Interact}", "Open a chest. Pick berries from a bush.")
            .Add("{Consume}", "Eat the food in your hand.")
            .Add("{Hotbar1} ~- {Hotbar8} #MouseWheel", "Choose what is in your hand from the hotbar.")
            .Add("{ToggleView} {Pause}", "{ToggleView}: first / third person. {Pause}: the pause menu (settings, keys, these pages)."));

        Page gear = new Page("BETTER GEAR", "Each pickaxe mines the next ore.")
            .Add("@Wood @Stone ~> @WoodenPickaxe @StonePickaxe", "Wood and stone make Wooden, then Stone tools.")
            .Add("@Copper @Iron", "A Stone Pickaxe mines Copper (armor) and Iron (better tools and armor).");
        if (newWorld)
            gear.Add("@Gold @Diamond", "Iron Pickaxe: Gold. Gold Pickaxe: Diamonds, the best tools and armor. Snow trees need an Iron Axe.");
        gear.Add("%Armor", "Wear armor (inventory, Gear tab): it takes a share off every hit.")
            .Add("%Coin", "Chests sell perks for coins. Monsters drop coins.");
        list.Add(gear);

        list.Add(new Page("THE NIGHTS", "Get ready before dark.")
            .Add("%Moon", "Night 1: slimes. Night 2: turtles too. Night 3: chest monsters. Night 4: flying beholders.")
            .Add("", "Turtles hide in their shell: hitting it hurts you. Wait until they come out, or use arrows or the fireball.")
            .Add("{Build}", "Bear traps (build menu, Traps tab) catch a monster and hold it still.")
            .Add("%Hunger", "Keep eating: when hunger runs out, you lose health.")
            .Add("{Pause}", "To see these pages again: press {Pause}, then HOW TO PLAY."));
        return list;
    }

    // Waits for the screen to fade in (the tutorial's "TUTORIAL" card), then opens the first page.
    IEnumerator OpenAfterFade()
    {
        yield return null;   // let every Start run first
        while (ScreenFader.IsBusy) yield return null;
        float until = Time.unscaledTime + openDelay;
        while (Time.unscaledTime < until) yield return null;
        if (!MenuState.AnyOpen) Open(0);
    }

    // Opens the pages: the game stops, the mouse is free, the player's keys do nothing.
    void Open(int first)
    {
        if (panel == null) return;
        if (!open)
        {
            open = true;
            timeStopped = Time.timeScale > 0f;
            if (timeStopped)
            {
                timeScaleBefore = Time.timeScale;
                Time.timeScale = 0f;
            }
            MenuState.SetOpen(this, true);
            MenuState.SetKeysCaptured(this, true);
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        confirming = false;
        if (confirm != null) confirm.SetActive(false);
        panel.SetActive(true);
        ShowPage(first);

        // A quick fade and grow in (menu time: it plays while the game is stopped).
        if (panelGroup != null)
        {
            panelGroup.alpha = 0f;
            UITween.Fade(this, panelGroup, 1f, 0.25f);
        }
        if (window != null)
        {
            window.localScale = Vector3.one * 0.93f;
            UITween.Scale(this, window, Vector3.one, 0.35f);
        }
    }

    // DONE: asks first ("Are you sure...?"), with the pause menu's way back.
    void AskToClose()
    {
        if (!open || confirm == null || !askBeforeClosing)
        {
            Close(true);
            return;
        }
        confirming = true;
        if (confirmText != null)
            confirmText.text = Fill("Are you sure you want to close the tutorial panel and start the tutorial?\n\n" +
                                    "<size=80%>To see it again: press {Pause} for the pause menu, then click TUTORIAL PANEL.</size>");
        confirm.SetActive(true);
        confirm.transform.SetAsLastSibling();
        if (confirmGroup != null)
        {
            confirmGroup.alpha = 0f;
            UITween.Fade(this, confirmGroup, 1f, 0.2f);
        }
        if (confirmBox != null)
        {
            confirmBox.localScale = Vector3.one * 0.85f;
            UITween.Scale(this, confirmBox, Vector3.one, 0.3f);
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // NO: back to the pages.
    void StayOnPages()
    {
        confirming = false;
        if (confirm != null) confirm.SetActive(false);
    }

    // YES (or another menu closed everything): the pages close and the game goes on.
    void Close(bool lockCursor)
    {
        if (!open) return;
        confirming = false;
        if (confirm != null) confirm.SetActive(false);
        if (panel != null) panel.SetActive(false);
        Release();
        if (!lockCursor || MenuState.AnyOpen) return;
        Cursor.lockState = CursorLockMode.Locked;   // back to playing: the mouse turns the camera
        Cursor.visible = false;
    }

    void CloseForOthers()
    {
        Close(false);
    }

    // Lets go of the game: time runs again, the player's keys work again.
    void Release()
    {
        open = false;
        MenuState.SetOpen(this, false);
        MenuState.SetKeysCaptured(this, false);
        if (timeStopped) Time.timeScale = timeScaleBefore;
        timeStopped = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);   // Space can't press a button later
    }

    void Turn(int step)
    {
        if (!open || confirming) return;
        int next = Mathf.Clamp(page + step, 0, pages.Count - 1);
        if (next != page) ShowPage(next);
    }

    // A key was changed (pause menu, KEY BINDINGS): the page shows the new key at once.
    void Redraw()
    {
        if (open) ShowPage(page);
    }

    // Fills the window with one page: title, line, rows, page dots and buttons.
    void ShowPage(int index)
    {
        page = Mathf.Clamp(index, 0, pages.Count - 1);
        Page p = pages[page];
        if (pageTitle != null) pageTitle.text = p.title;
        if (pageCount != null) pageCount.text = (page + 1) + " / " + pages.Count;
        if (intro != null)
        {
            intro.text = Fill(p.intro);
            intro.gameObject.SetActive(!string.IsNullOrEmpty(p.intro));
        }

        if (body != null && rowTemplate != null)
        {
            Clear(body);
            foreach (Row row in p.rows)
            {
                Transform made = Clone(rowTemplate, body);
                Transform keys = FindDeep(made, "Keys");
                if (keys != null && !string.IsNullOrEmpty(row.pictures))
                    foreach (string token in row.pictures.Split(' '))
                        if (token.Length > 0) AddPicture(keys, token);
                TMP_Text words = Text(made, "Text");
                if (words != null) words.text = Fill(row.text);
            }
        }

        ShowDots();
        SetUsable(prevButton, page > 0);
        SetUsable(nextButton, page < pages.Count - 1);
    }

    // One picture of a row (see the header for the codes).
    void AddPicture(Transform keys, string token)
    {
        if (token.StartsWith("{") && token.EndsWith("}")) AddKey(keys, KeyFor(token.Substring(1, token.Length - 2)));
        else if (token[0] == '#') AddMouse(keys, token.Substring(1));
        else if (token[0] == '@') AddItem(keys, token.Substring(1));
        else if (token[0] == '%') AddSprite(keys, token.Substring(1));
        else if (token[0] == '=') AddCap(keys, token.Substring(1));
        else if (token[0] == '~') AddWord(keys, token.Substring(1).Replace('_', ' '));
        else AddWord(keys, token);
    }

    // A key: a mouse picture for the mouse buttons, else a key cap with its name.
    void AddKey(Transform keys, KeyCode key)
    {
        switch (key)
        {
            case KeyCode.Mouse0: AddMouse(keys, "MouseLeft"); return;
            case KeyCode.Mouse1: AddMouse(keys, "MouseRight"); return;
            case KeyCode.Mouse2: AddMouse(keys, "MouseMiddle"); return;
        }
        AddCap(keys, KeyBindingMenu.KeyName(key));
    }

    void AddMouse(Transform keys, string which)
    {
        if (mouseTemplates.TryGetValue(which, out Transform template)) Clone(template, keys);
        else AddCap(keys, which.Replace("Mouse", ""));   // no picture: its name on a key cap
    }

    // A key cap as wide as its letters.
    void AddCap(Transform keys, string letters)
    {
        if (capTemplate == null) return;
        Transform cap = Clone(capTemplate, keys);
        TMP_Text label = Text(cap, "Label");
        float width = CapHeight;
        if (label != null)
        {
            label.text = letters;
            width = Mathf.Max(CapHeight, label.GetPreferredValues(letters).x + CapPadding);
        }
        LayoutElement size = GetOrAdd<LayoutElement>(cap.gameObject);
        size.preferredWidth = width;
        size.preferredHeight = CapHeight;
    }

    void AddWord(Transform keys, string word)
    {
        if (wordTemplate == null) return;
        Transform made = Clone(wordTemplate, keys);
        TMP_Text text = made.GetComponent<TMP_Text>();
        if (text != null) text.text = word;
    }

    void AddItem(Transform keys, string id)
    {
        ItemData item = items.Find(i => i != null && i.Id == id);
        if (item == null || pictureTemplate == null)
        {
            AddWord(keys, id);
            return;
        }
        Transform made = Clone(pictureTemplate, keys);
        Image image = made.GetComponent<Image>();
        UIAnimatedImage.ShowIcon(image, item.GetIcon(), item.Icon);   // animated icons play
    }

    void AddSprite(Transform keys, string pictureName)
    {
        Picture found = pictures.Find(p => p != null && p.name == pictureName);
        if (found == null || found.sprite == null || pictureTemplate == null) return;
        Transform made = Clone(pictureTemplate, keys);
        made.GetComponent<Image>().sprite = found.sprite;
    }

    // The player's key for a job ("Jump", "Pause" = the pause menu key).
    static KeyCode KeyFor(string job)
    {
        if (job == "Pause") return KeyBindings.Pause;
        return System.Enum.TryParse(job, out KeyAction action) ? KeyBindings.Get(action) : KeyCode.None;
    }

    // The words with {Key} turned into the player's key names (gold, bold) and {Regrow} into seconds.
    string Fill(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return Regex.Replace(text, @"\{(\w+)\}", match =>
        {
            string word = match.Groups[1].Value;
            if (word == "Regrow")
                return TutorialMap.Current != null ? TutorialMap.Current.RegrowSeconds.ToString("0") : "30";
            if (word == "Days")
            {
                VictoryScreen goal = FindFirstObjectByType<VictoryScreen>(FindObjectsInactive.Include);
                return goal != null ? goal.DaysToWin.ToString() : "5";
            }
            if (word == "DesertFrom")
                return WorldGenerator.Current != null ? WorldGenerator.Current.DesertFrom.ToString("0") : "400";
            if (word == "SnowFrom")
                return WorldGenerator.Current != null ? WorldGenerator.Current.SnowFrom.ToString("0") : "700";
            return "<b><color=#" + keyHex + ">" + KeyBindingMenu.KeyName(KeyFor(word)) + "</color></b>";
        });
    }

    void ShowDots()
    {
        if (dots == null || dotTemplate == null) return;
        Clear(dots, dotTemplate);
        for (int i = 0; i < pages.Count; i++)
        {
            Transform dot = Clone(dotTemplate, dots);
            Image image = dot.GetComponent<Image>();
            if (image != null) image.color = i == page ? dotOnColor : dotOffColor;
            dot.localScale = Vector3.one * (i == page ? 1.3f : 1f);
        }
    }

    // < on the first page and > on the last can't be clicked: faded.
    void SetUsable(Button button, bool usable)
    {
        if (button == null) return;
        button.interactable = usable;
        CanvasGroup group = GetOrAdd<CanvasGroup>(button.gameObject);
        group.alpha = usable ? 1f : offButtonAlpha;
    }

    // Removes the rows (or dots) shown before. Switched off first: Destroy waits for the end of the frame, and the
    // layout would still count them until then.
    static void Clear(Transform parent, Transform keep = null)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child == keep) continue;
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    static Transform Clone(Transform template, Transform parent)
    {
        Transform copy = Instantiate(template, parent);
        copy.name = template.name.Replace("Template", "");
        copy.gameObject.SetActive(true);
        return copy;
    }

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
