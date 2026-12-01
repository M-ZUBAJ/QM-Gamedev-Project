/*
First Date: 2/10/2026
Date: 1/12/2026
Author: Tony
Use by: Create an empty GameObject called "KeyBindings" in the scene and add this script.
        The keys in the Inspector are the DEFAULT keys. The player can change them in game
        with a key binding menu, and their choices are saved (PlayerPrefs) for next time.
        (If you forget to add this script, one is created by itself with the default keys.)
Unity Editor: Testing: change a key in the Inspector while playing; it works at once (only for that play session
              if you change it in Play mode, like every Inspector change).
Purpose: One place to change every key in the game.
         Other scripts ask for a key like this: Input.GetKeyDown(KeyBindings.Grab)
         Note: KeyCode only works with the old Input Manager
         (Project Settings → Player → Active Input Handling = "Input Manager (Old)" or "Both").
         The title screen's Settings > Key Bindings page (KeyBindingMenu) changes keys with SetSeveral and
         ResetToDefaults; the choices are saved, so they work in the game too.
         Fullscreen (F11) switches fullscreen on / off (FullscreenKeys; Alt + Enter always does too).
         Grab (F) picks up an item lying on the ground (ItemGrabber); Interact (E) opens a chest and picks berries from
         a bush (Marko's PerkChest and Turki's ResourceNode read it since 21/11/2026: before, each had its own E, and
         Interact sat unused on the right mouse button, so the key page couldn't show or change E).
         Since 1/12/2026 Change view is V (was F5) and the pause menu P (was Esc): in the web build F5 reloads the page
         and Esc belongs to the browser (it frees the mouse). Esc still closes menus and the pause menu (BackPressed),
         and in the web build losing the mouse still opens the pause menu (PauseMenu).
Requirement: KeyBindings.cs <-x BlueprintPlacer.cs, BowShooter.cs, BuildMenu.cs, CameraController.cs, ChestPrompt.cs, CraftingMenu.cs, FullscreenKeys.cs, HotbarSelector.cs, InventoryWindow.cs, ItemConsumer.cs, ItemGrabber.cs, KeyBindingMenu.cs, NewGameDefaultsSync.cs, ObjectLevitator.cs, PauseMenu.cs, PerkChest.cs, PlayerController.cs, PlayerGlide.cs, PlayerJump.cs, ResourceNode.cs, TitleSceneBuilder.cs, TutorialGoals.cs, TutorialPanel.cs
*/

using UnityEngine;

// Every thing the player can do with a key. A key binding menu can show one row per entry, in this order.
public enum KeyAction
{
    MoveForward, MoveForwardAlt,
    MoveBack, MoveBackAlt,
    MoveLeft, MoveLeftAlt,
    MoveRight, MoveRightAlt,
    Jump,
    Sprint,
    Grab,
    Inventory,
    Crafting,
    ToggleView,
    UnlockCursor,
    LockCursor,
    KeyMenu,
    Levitate,
    Swing,
    Consume,
    Build, Interact, PlaceBuilding, CancelBuilding, AutoPlace,
    Hotbar1, Hotbar2, Hotbar3, Hotbar4, Hotbar5, Hotbar6, Hotbar7, Hotbar8,   // keep them in order: HotbarKey() counts from Hotbar1
    Fullscreen,
}

[DisallowMultipleComponent]   // only one KeyBindings per object
public class KeyBindings : MonoBehaviour
{
    // ===== Fields =====
    [Header("Movement (default keys)")]
    [Tooltip("Roll the ball forward (the way the camera faces).")]
    [SerializeField] KeyCode moveForward = KeyCode.W;
    [Tooltip("Second key for forward.")]
    [SerializeField] KeyCode moveForwardAlt = KeyCode.UpArrow;

    [Tooltip("Roll the ball backward.")]
    [SerializeField] KeyCode moveBack = KeyCode.S;
    [Tooltip("Second key for backward.")]
    [SerializeField] KeyCode moveBackAlt = KeyCode.DownArrow;

    [Tooltip("Roll the ball left.")]
    [SerializeField] KeyCode moveLeft = KeyCode.A;
    [Tooltip("Second key for left.")]
    [SerializeField] KeyCode moveLeftAlt = KeyCode.LeftArrow;

    [Tooltip("Roll the ball right.")]
    [SerializeField] KeyCode moveRight = KeyCode.D;
    [Tooltip("Second key for right.")]
    [SerializeField] KeyCode moveRightAlt = KeyCode.RightArrow;

    [Tooltip("Jump.")]
    [SerializeField] KeyCode jump = KeyCode.Space;

    [Tooltip("Hold to sprint (run faster).")]
    [SerializeField] KeyCode sprint = KeyCode.LeftShift;

    [Header("Actions (default keys)")]
    [Tooltip("Pick up an item lying on the ground (the one under the crosshair, e.g. a dropped stack or an apple).")]
    [SerializeField] KeyCode grab = KeyCode.F;

    // (Named interactKey since 21/11/2026: the old "interact" field was the right mouse button, saved in every scene, so
    // a new name makes every scene start from E.)
    [Tooltip("Open a chest, pick berries from a bush: what the crosshair points at, close by (Marko's chests and " +
             "Turki's berry bushes read it).")]
    [SerializeField] KeyCode interactKey = KeyCode.E;

    [Tooltip("Open / close the inventory.")]
    [SerializeField] KeyCode inventory = KeyCode.Tab;

    [Tooltip("Open / close the crafting menu (CraftingMenu).")]
    [SerializeField] KeyCode crafting = KeyCode.C;

    [Tooltip("Open / close the key binding menu.")]
    [SerializeField] KeyCode keyMenu = KeyCode.K;

    [Tooltip("Hold to levitate the object under the crosshair (only with no hotbar slot selected). Mouse1 = right mouse button.")]
    [SerializeField] KeyCode levitate = KeyCode.Mouse1;

    [Tooltip("Swing the tool in the selected hotbar slot (the swing animation). Mouse0 = left mouse button.")]
    [SerializeField] KeyCode swing = KeyCode.Mouse0;

    [Tooltip("Eat / drink the food in the selected hotbar slot (like Minecraft). Mouse1 = right mouse button. " +
             "Shares the button with Levitate: levitating only works with an empty hand, eating only with food in hand.")]
    [SerializeField] KeyCode consume = KeyCode.Mouse1;

    [Header("Building (default keys)")]
    [Tooltip("Open / close the build panel.")]
    [SerializeField] KeyCode build = KeyCode.B;

    [Tooltip("Put the blueprint down while placing it. Mouse0 = left mouse button.")]
    [SerializeField] KeyCode placeBuilding = KeyCode.Mouse0;

    [Tooltip("Stop placing the blueprint. Mouse1 = right mouse button.")]
    [SerializeField] KeyCode cancelBuilding = KeyCode.Mouse1;

    [Tooltip("Switch between Snap (lock onto built floors / walls / roofs) and Surface placement while placing. Mouse2 = middle mouse button.")]
    [SerializeField] KeyCode autoPlace = KeyCode.Mouse2;

    // Both renamed on 1/12/2026 (were toggleView = F5 and unlockCursor = Esc), so every scene starts from the new keys
    // instead of the value it had saved.
    [Header("Camera (default keys)")]
    [Tooltip("Switch between first and third person. V, not F5: in the web build F5 reloads the page.")]
    [SerializeField] KeyCode changeViewKey = KeyCode.V;

    [Tooltip("Open and close the pause menu (it shows the cursor; KEY BINDINGS and CONTROLS can be changed there). P, " +
             "not Esc: in the web build Esc belongs to the browser (it frees the mouse). Esc still closes it, and any " +
             "other menu. In a scene without a pause menu: just show the cursor (stop aiming).")]
    [SerializeField] KeyCode pauseKey = KeyCode.P;

    [Tooltip("Hide the cursor again (start aiming). Mouse0 = left mouse button.")]
    [SerializeField] KeyCode lockCursor = KeyCode.Mouse0;

    [Header("Screen (default keys)")]
    [Tooltip("Switch fullscreen on / off (Alt + Enter always does too).")]
    [SerializeField] KeyCode fullscreen = KeyCode.F11;

    [Header("Hotbar (default keys)")]
    [Tooltip("Select hotbar slot 1, 2, 3 ... (one key per slot, in order).")]
    [SerializeField] KeyCode[] hotbar =
    {
        KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4,
        KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8,
    };

    static KeyBindings instance;   // the one KeyBindings in the scene

    // Which version of the saved keys the computer has. 2 (21/11/2026): Interact moved from the right mouse button
    // (where it did nothing) to E, so an Interact saved before is forgotten once (LoadKeys). 3 (1/12/2026): Change view
    // F5 -> V and Pause menu Esc -> P: a saved F5 / Esc is forgotten once (a key the player picked themselves stays).
    const string VersionName = "Key_Version";
    const int SaveVersion = 3;

    // The keys being used right now (default or chosen by the player), one per KeyAction.
    KeyCode[] keys;

    // The Inspector (default) keys as they were last time we looked, to spot one being changed while playing.
    KeyCode[] inspectorKeys;

    // Other scripts subscribe to this to be told when any key changes (e.g. to redraw a menu).
    public static event System.Action Changed;

    // Other scripts read the keys through these, e.g. KeyBindings.Grab
    public static KeyCode MoveForward    => Get(KeyAction.MoveForward);
    public static KeyCode MoveForwardAlt => Get(KeyAction.MoveForwardAlt);
    public static KeyCode MoveBack       => Get(KeyAction.MoveBack);
    public static KeyCode MoveBackAlt    => Get(KeyAction.MoveBackAlt);
    public static KeyCode MoveLeft       => Get(KeyAction.MoveLeft);
    public static KeyCode MoveLeftAlt    => Get(KeyAction.MoveLeftAlt);
    public static KeyCode MoveRight      => Get(KeyAction.MoveRight);
    public static KeyCode MoveRightAlt   => Get(KeyAction.MoveRightAlt);
    public static KeyCode Jump           => Get(KeyAction.Jump);
    public static KeyCode Sprint         => Get(KeyAction.Sprint);
    public static KeyCode Grab           => Get(KeyAction.Grab);
    public static KeyCode Inventory      => Get(KeyAction.Inventory);
    public static KeyCode Crafting       => Get(KeyAction.Crafting);
    public static KeyCode KeyMenu        => Get(KeyAction.KeyMenu);
    public static KeyCode Levitate       => Get(KeyAction.Levitate);
    public static KeyCode Swing          => Get(KeyAction.Swing);
    public static KeyCode Consume        => Get(KeyAction.Consume);
    public static KeyCode Build          => Get(KeyAction.Build);
    public static KeyCode Interact       => Get(KeyAction.Interact);
    public static KeyCode PlaceBuilding  => Get(KeyAction.PlaceBuilding);
    public static KeyCode CancelBuilding => Get(KeyAction.CancelBuilding);
    public static KeyCode AutoPlace      => Get(KeyAction.AutoPlace);
    public static KeyCode ToggleView     => Get(KeyAction.ToggleView);
    public static KeyCode UnlockCursor   => Get(KeyAction.UnlockCursor);   // the pause menu's key (P)
    public static KeyCode Pause          => Get(KeyAction.UnlockCursor);   // the same key, by its job
    public static KeyCode LockCursor     => Get(KeyAction.LockCursor);
    public static KeyCode Fullscreen     => Get(KeyAction.Fullscreen);

    // True in the frame Esc or the pause key (P) is pressed: closes a menu, the pause menu, or stops building. Esc keeps
    // working for that when the pause key is something else (in the web build the browser takes Esc only while the
    // mouse is locked, i.e. while playing, not while a menu is open).
    public static bool BackPressed()
    {
        return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(Pause);
    }

    // The key for hotbar slot i (0 = first slot). Wrong numbers give KeyCode.None.
    public static KeyCode HotbarKey(int i)
    {
        if (i < 0 || i >= HotbarKeyCount) return KeyCode.None;
        return Get(KeyAction.Hotbar1 + i);
    }

    public const int HotbarKeyCount = KeyAction.Hotbar8 - KeyAction.Hotbar1 + 1;   // 8

    // Finds the KeyBindings in the scene. If there isn't one, makes one with the default keys.
    static KeyBindings Current
    {
        get
        {
            // The scene's KeyBindings may not have run its Awake yet (a script asked while the scene is still loading).
            // Look for it first: making a new one then would win, and the scene's one (with your keys) would be removed.
            if (instance == null) instance = FindFirstObjectByType<KeyBindings>();
            if (instance == null) instance = new GameObject("KeyBindings").AddComponent<KeyBindings>();
            if (instance.keys == null) instance.LoadKeys();   // found before its Awake: load the keys now
            return instance;
        }
    }

    // ===== Unity messages (Unity calls these) =====

    void Awake()
    {
        // A second KeyBindings would be confusing (which keys win?), so remove it.
        if (instance != null && instance != this)
        {
            Debug.LogWarning("There is more than one KeyBindings in the scene. Removing the extra one.");
            Destroy(this);
            return;
        }
        instance = this;

        LoadKeys();
    }

    void OnDestroy()
    {
        if (instance != this) return;

        instance = null;   // static values outlive the scene, so clear them
        Changed = null;
    }

    // Unity calls this when a key is changed in the Inspector. While playing, the game uses a COPY of the keys
    // (made in Awake), so copy the changed one over too: it then works straight away, no restart needed.
    void OnValidate()
    {
        if (!Application.isPlaying || instance != this || keys == null || inspectorKeys == null) return;

        bool anyChanged = false;
        for (int i = 0; i < keys.Length; i++)
        {
            KeyCode now = DefaultKey((KeyAction)i);
            if (now == inspectorKeys[i]) continue;   // this one wasn't touched

            inspectorKeys[i] = now;
            keys[i] = now;                           // use it right away (not saved: it's the default key)
            anyChanged = true;
        }

        if (anyChanged) Changed?.Invoke();           // e.g. a key menu redraws
    }

    // ===== My methods =====

    // The key used right now for this action.
    public static KeyCode Get(KeyAction action)
    {
        return Current.keys[(int)action];
    }

    // Gives an action a new key and saves it.
    // If another action already uses that key, the two swap keys, so no key does two things.
    public static void Set(KeyAction action, KeyCode newKey)
    {
        KeyCode[] keys = Current.keys;
        KeyCode oldKey = keys[(int)action];

        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i] == newKey) keys[i] = oldKey;   // the other action gets our old key
        }
        keys[(int)action] = newKey;

        SaveKeys();
        Changed?.Invoke();   // tell every listening script (if there are any)
    }

    // Gives every action in the list the same key and saves it, WITHOUT swapping anything (unlike Set).
    // For actions that share a key on purpose (e.g. right click = eat, levitate and interact), and for a key menu
    // that decides itself what happens to a key that's already used.
    public static void SetSeveral(System.Collections.Generic.IEnumerable<KeyAction> actions, KeyCode newKey)
    {
        KeyCode[] keys = Current.keys;
        foreach (KeyAction action in actions) keys[(int)action] = newKey;

        SaveKeys();
        Changed?.Invoke();
    }

    // Puts every key back to the default (the keys set in the Inspector) and forgets the saved ones.
    public static void ResetToDefaults()
    {
        KeyBindings kb = Current;

        for (int i = 0; i < kb.keys.Length; i++)
        {
            kb.keys[i] = kb.DefaultKey((KeyAction)i);
            PlayerPrefs.DeleteKey(SaveName((KeyAction)i));
        }
        PlayerPrefs.Save();

        Changed?.Invoke();
    }

    // Uses the saved key for each action, or the default key if nothing was saved yet.
    void LoadKeys()
    {
        int version = PlayerPrefs.GetInt(VersionName, 1);
        if (version < SaveVersion)
        {
            if (version < 2) PlayerPrefs.DeleteKey(SaveName(KeyAction.Interact));   // the old right-click Interact: E (the default) instead
            ForgetIfStill(KeyAction.ToggleView, KeyCode.F5);        // the old Change view: V (the default) instead
            ForgetIfStill(KeyAction.UnlockCursor, KeyCode.Escape);  // the old Pause menu: P (the default) instead
            PlayerPrefs.SetInt(VersionName, SaveVersion);
            PlayerPrefs.Save();
        }

        int count = System.Enum.GetValues(typeof(KeyAction)).Length;
        keys = new KeyCode[count];
        inspectorKeys = new KeyCode[count];

        for (int i = 0; i < count; i++)
        {
            KeyAction action = (KeyAction)i;
            inspectorKeys[i] = DefaultKey(action);
            keys[i] = (KeyCode)PlayerPrefs.GetInt(SaveName(action), (int)inspectorKeys[i]);
        }
    }

    // Forgets a saved key that is still the old default (so the new default is used); a key the player picked stays.
    static void ForgetIfStill(KeyAction action, KeyCode oldDefault)
    {
        string saved = SaveName(action);
        if (PlayerPrefs.HasKey(saved) && PlayerPrefs.GetInt(saved) == (int)oldDefault) PlayerPrefs.DeleteKey(saved);
    }

    // Writes every key to PlayerPrefs (stored on the computer, kept after the game closes).
    static void SaveKeys()
    {
        KeyCode[] keys = Current.keys;

        for (int i = 0; i < keys.Length; i++)
        {
            PlayerPrefs.SetInt(SaveName((KeyAction)i), (int)keys[i]);
        }
        PlayerPrefs.Save();
    }

    // The name each key is saved under, e.g. "Key_Grab".
    static string SaveName(KeyAction action)
    {
        return "Key_" + action;
    }

    // The default key for an action = the one set in the Inspector.
    KeyCode DefaultKey(KeyAction action)
    {
        switch (action)
        {
            case KeyAction.MoveForward:    return moveForward;
            case KeyAction.MoveForwardAlt: return moveForwardAlt;
            case KeyAction.MoveBack:       return moveBack;
            case KeyAction.MoveBackAlt:    return moveBackAlt;
            case KeyAction.MoveLeft:       return moveLeft;
            case KeyAction.MoveLeftAlt:    return moveLeftAlt;
            case KeyAction.MoveRight:      return moveRight;
            case KeyAction.MoveRightAlt:   return moveRightAlt;
            case KeyAction.Jump:           return jump;
            case KeyAction.Sprint:         return sprint;
            case KeyAction.Grab:           return grab;
            case KeyAction.Inventory:      return inventory;
            case KeyAction.Crafting:       return crafting;
            case KeyAction.KeyMenu:        return keyMenu;
            case KeyAction.Levitate:       return levitate;
            case KeyAction.Swing:          return swing;
            case KeyAction.Consume:        return consume;
            case KeyAction.Build:          return build;
            case KeyAction.Interact:       return interactKey;
            case KeyAction.PlaceBuilding:  return placeBuilding;
            case KeyAction.CancelBuilding: return cancelBuilding;
            case KeyAction.AutoPlace:      return autoPlace;
            case KeyAction.ToggleView:     return changeViewKey;
            case KeyAction.UnlockCursor:   return pauseKey;
            case KeyAction.LockCursor:     return lockCursor;
            case KeyAction.Fullscreen:     return fullscreen;
        }

        // Hotbar1 - Hotbar8 read from the hotbar list (Hotbar1 = hotbar[0]).
        int slot = action - KeyAction.Hotbar1;
        if (slot >= 0 && slot < HotbarKeyCount && hotbar != null && slot < hotbar.Length)
        {
            return hotbar[slot];
        }

        return KeyCode.None;   // a new KeyAction with no default yet
    }
}
