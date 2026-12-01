/*
First Date: 1/12/2026
Date: 1/12/2026
Author: Tony
Use by: TutorialCanvas (Assets/Prefabs/UI/Tutorial/TutorialCanvas.prefab, next to TutorialPanel and TutorialGoals;
        Tools > UI > Build Tutorial UI adds it).
Unity Editor: Nothing to connect: it finds "Nav" (Pin, Arrow, LabelBox > Label, Distance) by name, the goals from
              TutorialGoals and the caves from the scene's TutorialMap.
              Edge Margin / Top Margin = how far from the screen's edges the marker stays while the place is off the
              screen. Cave Entrance / Cave Reach = where it points at a cave: its door from outside, the ore once you're
              in. Search Every = how often it looks for the nearest place again.
              Testing: Play TutorialScene and close the pages: the gold pin floats over the nearest tree (Chop a tree is
              the first goal with a place) with its distance. Turn around: it slides to the screen's edge with an arrow
              pointing the way. To try the far caves: TutorialCanvas > TutorialGoals ⋮ > Test: Skip To The Desert Goal.
Purpose: The tutorial's gold marker: where to go for the next goal, so nobody has to guess where "ahead" is.
         It takes the goals not done yet in order (TutorialGoals.WantedNow: an item, food or a chest) and points at
         the first one that has a place:
           - Wood, Stone, Meat: the nearest tree, rock or deer; berries and "eat" (with no food in the bag): the nearest
             berry bush that has berries; a chest: the nearest chest not opened yet;
           - Copper, Iron, Gold, Diamond: the nearest cave that has that ore (grassland: copper, iron; desert: gold,
             iron; snow: diamonds, gold), first the front of its entrance, then, once you're inside, the ore itself;
           - something to craft (a pickaxe, armor): what its recipe still needs, and where that is (an Iron Pickaxe
             without 6 Iron = the grassland cave). With everything there it's made in the Crafting tab, so the marker
             goes on to the next goal's place.
         On the screen the pin sits over the place with its name and distance ("Desert cave: Gold  240 m"). Off the
         screen or behind you it stays at the screen's edge with an arrow toward it. Hidden while a menu is open.
Requirement: TutorialNavigator.cs x-> TutorialGoals.cs, PlayerInventory.cs, ItemData.cs, ResourceNode.cs, MenuState.cs, Canvas (Unity)
             TutorialNavigator.cs o-> TutorialMap.cs, WorldGenerator.cs, BerryBush.cs, PerkChest.cs, PlayerController.cs
             TutorialNavigator.cs <-x TutorialUIBuilder.cs
*/
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]   // one marker
public class TutorialNavigator : MonoBehaviour
{
    // ===== Fields =====
    // Where the marker points: a place on the ground, or a thing it follows while it exists.
    struct Target
    {
        public bool found;
        public bool thing;          // true = follows "follow"; false = a fixed place ("point")
        public Vector3 point;
        public Transform follow;
        public string label;        // what the marker says, e.g. "Desert cave: Gold"
    }

    [Header("Marker")]
    [Tooltip("Pixels between the marker and the screen's left, right and bottom edges while the place is off the " +
             "screen (at 1920 x 1080).")]
    [SerializeField] float edgeMargin = 70f;
    [Tooltip("Pixels between the marker and the screen's top edge (its words sit above the pin, so it needs more room).")]
    [SerializeField] float topMargin = 150f;
    [Tooltip("Pixels from the pin's middle to the arrow (shown while the place is off the screen).")]
    [SerializeField] float arrowDistance = 46f;
    [Tooltip("Meters above the place (or the bottom of the thing) the pin points at.")]
    [SerializeField] float markerHeight = 2f;
    [Tooltip("Pulses a second (0 = still).")]
    [SerializeField] float pulseSpeed = 1.2f;
    [Tooltip("How much bigger the pin gets on a pulse (0.12 = 12 %).")]
    [Range(0f, 0.5f)]
    [SerializeField] float pulseSize = 0.12f;
    [Tooltip("Closer than this (meters), the marker says \"here\" instead of the distance.")]
    [SerializeField] float hereDistance = 4f;

    [Header("Places")]
    [Tooltip("Meters from a cave's middle to the front of its entrance: the marker points there from outside the cave.")]
    [SerializeField] float caveEntrance = 11f;
    [Tooltip("Closer than this to a cave's middle (meters), the marker points at the ore inside it.")]
    [SerializeField] float caveReach = 16f;
    [Tooltip("Seconds between looking for the nearest place again (finding things costs a little).")]
    [Range(0.1f, 2f)]
    [SerializeField] float searchEvery = 0.4f;

    const int MostSteps = 4;   // a recipe inside a recipe... (Stone Pickaxe -> Wooden Pickaxe -> Plank -> Wood)
    const string WoodId = "Wood", SpruceId = "SpruceWood", StoneId = "Stone", BerryId = "Berry", MeatId = "Meat";

    GameObject nav;
    RectTransform navRect, pin, arrow;
    TMP_Text label, distance;
    Canvas canvas;
    RectTransform canvasRect;
    Camera cam;
    Transform player;
    Target target;
    float nextSearch;
    string shownLabel;
    int shownMeters = -1;
    ResourceNode[] nodes;                                  // every tree, rock, ore, deer and bush: found once per search
    readonly List<string> wanted = new List<string>();
    readonly Dictionary<string, ItemData> items = new Dictionary<string, ItemData>();

    // ===== Unity messages (Unity calls these) =====
    void Awake()
    {
        Transform found = FindDeep(transform, "Nav");
        if (found == null)
        {
            Debug.LogWarning("TutorialNavigator: no \"Nav\" child. Run Tools > UI > Build Tutorial UI.", this);
            return;
        }
        nav = found.gameObject;
        navRect = (RectTransform)found;
        pin = FindDeep(found, "Pin") as RectTransform;
        arrow = FindDeep(found, "Arrow") as RectTransform;
        label = Text(found, "Label");
        distance = Text(found, "Distance");
        canvas = GetComponentInParent<Canvas>();
        if (canvas != null) canvas = canvas.rootCanvas;
        canvasRect = canvas != null ? (RectTransform)canvas.transform : null;
        nav.SetActive(false);
    }

    void Start()
    {
        // Every item the scene knows (the crafting list links all the tools and armor), by Item Id, for the recipes.
        foreach (ItemData item in Resources.FindObjectsOfTypeAll<ItemData>())
            if (item != null && !items.ContainsKey(item.Id)) items[item.Id] = item;
        PlayerController controller = FindFirstObjectByType<PlayerController>();
        if (controller != null) player = controller.transform;
    }

    void Update()
    {
        if (nav == null || canvasRect == null) return;
        if (cam == null) cam = Camera.main;

        if (Time.unscaledTime >= nextSearch)
        {
            nextSearch = Time.unscaledTime + searchEvery;
            target = Find();
        }
        if (target.found && target.thing && target.follow == null)   // used up (chopped, mined, hunted...): look again now
        {
            target.found = false;
            nextSearch = 0f;
        }

        bool show = target.found && cam != null && !MenuState.AnyOpen;
        if (nav.activeSelf != show) nav.SetActive(show);
        if (!show) return;

        Vector3 at = target.thing ? target.follow.position : target.point;
        PlaceOnScreen(at + Vector3.up * markerHeight);
        Write(at);
        if (pin != null)
            pin.localScale = Vector3.one * (1f + pulseSize * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f)));
    }

    // ===== My methods =====
    // The place of the first goal not done yet that has one (see the header).
    Target Find()
    {
        nodes = null;
        Vector3 from = player != null ? player.position : cam != null ? cam.transform.position : Vector3.zero;
        TutorialGoals.WantedNow(wanted);
        foreach (string want in wanted)
        {
            Target found = Resolve(want, from, 0);
            if (found.found) return found;
        }
        return default;
    }

    // Where to go for one wanted thing: food, a chest, something to craft (what its recipe still needs), or a material.
    Target Resolve(string want, Vector3 from, int step)
    {
        if (string.IsNullOrEmpty(want) || step > MostSteps) return default;
        PlayerInventory inventory = PlayerInventory.Instance;
        if (want == TutorialGoals.FoodWanted) return HasFood(inventory) ? default : Bush(from);
        if (want == TutorialGoals.ChestWanted) return Chest(from);

        if (items.TryGetValue(want, out ItemData item) && item.IsCraftable)
        {
            foreach (Ingredient ingredient in item.Recipe)
            {
                if (ingredient == null || ingredient.item == null) continue;
                int have = inventory != null ? inventory.Count(ingredient.item.Id) : 0;
                if (have >= ingredient.amount) continue;
                return Resolve(ingredient.item.Id, from, step + 1);   // the first thing it still needs, and where that is
            }
            return default;   // everything is there: it's made in the Crafting tab, nowhere to walk
        }
        return Gather(want, from);
    }

    // Where a material comes from: berries from a bush, ores from a cave, the rest from the nearest tree / rock / deer.
    Target Gather(string id, Vector3 from)
    {
        if (id == BerryId) return Bush(from);
        if (NearestCaveWith(id, from, out TutorialMap.Cave cave, out float caveDistance)) return Ore(id, from, cave, caveDistance);
        ResourceNode node = NearestNode(id, from, Vector3.zero, 0f);
        return node != null ? AtThing(node.transform, PlaceName(id)) : default;
    }

    // An ore: the front of the cave's entrance from outside, the nearest rock of it once inside (or the cave's middle
    // while it grows back).
    Target Ore(string id, Vector3 from, TutorialMap.Cave cave, float caveDistance)
    {
        string ore = ItemName(id);
        if (caveDistance <= caveReach)
        {
            Vector3 middle = new Vector3(cave.spot.x, from.y, cave.spot.y);
            ResourceNode node = NearestNode(id, from, middle, caveReach + 4f);
            if (node != null) return AtThing(node.transform, ore);
            return AtPlace(Ground(cave.spot), CaveName(cave.biome) + ": " + ore + " grows back soon");
        }
        Vector3 facing = Quaternion.Euler(0f, cave.turn, 0f) * Vector3.forward;   // the way its entrance faces
        Vector2 door = cave.spot + new Vector2(facing.x, facing.z) * caveEntrance;
        return AtPlace(Ground(door), CaveName(cave.biome) + ": " + ore);
    }

    // The nearest of the tutorial's caves that has this ore (none for anything else).
    bool NearestCaveWith(string id, Vector3 from, out TutorialMap.Cave best, out float bestDistance)
    {
        best = null;
        bestDistance = float.MaxValue;
        TutorialMap map = TutorialMap.Current;
        if (map == null) return false;
        foreach (TutorialMap.Cave cave in map.Caves)
        {
            if (cave == null || System.Array.IndexOf(OresOf(cave.biome), id) < 0) continue;
            float d = Mathf.Sqrt(FlatSqr(new Vector3(cave.spot.x, 0f, cave.spot.y), from));
            if (d >= bestDistance) continue;
            bestDistance = d;
            best = cave;
        }
        return best != null;
    }

    // What each biome's cave has (WorldGenerator.FillOres; the rest of its rocks are stone).
    static string[] OresOf(WorldGenerator.Biome biome)
    {
        switch (biome)
        {
            case WorldGenerator.Biome.Grassland: return new[] { "Copper", "Iron" };
            case WorldGenerator.Biome.Desert: return new[] { "Gold", "Iron" };
            case WorldGenerator.Biome.Snow: return new[] { "Diamond", "Gold" };
            default: return new string[0];
        }
    }

    static string CaveName(WorldGenerator.Biome biome)
    {
        switch (biome)
        {
            case WorldGenerator.Biome.Grassland: return "Grassland cave";
            case WorldGenerator.Biome.Desert: return "Desert cave";
            case WorldGenerator.Biome.Snow: return "Snow cave";
            default: return "Cave";
        }
    }

    // The nearest tree / rock / ore / deer that drops this item and isn't used up. radius > 0 = only that close to "around".
    ResourceNode NearestNode(string id, Vector3 from, Vector3 around, float radius)
    {
        if (nodes == null) nodes = FindObjectsByType<ResourceNode>(FindObjectsSortMode.None);
        ResourceNode best = null;
        float bestSqr = float.MaxValue;
        foreach (ResourceNode node in nodes)
        {
            if (node == null || node.currentHealth <= 0f || node.DropItem == null || node.DropItem.Id != id) continue;
            Vector3 at = node.transform.position;
            if (radius > 0f && FlatSqr(at, around) > radius * radius) continue;
            float d = FlatSqr(at, from);
            if (d >= bestSqr) continue;
            bestSqr = d;
            best = node;
        }
        return best;
    }

    // The nearest berry bush with berries on it (else the nearest bush: its berries grow back).
    Target Bush(Vector3 from)
    {
        BerryBush ripe = null, any = null;
        float ripeSqr = float.MaxValue, anySqr = float.MaxValue;
        foreach (BerryBush bush in FindObjectsByType<BerryBush>(FindObjectsSortMode.None))
        {
            float d = FlatSqr(bush.transform.position, from);
            if (d < anySqr)
            {
                anySqr = d;
                any = bush;
            }
            if (d < ripeSqr && bush.Berries > 0)
            {
                ripeSqr = d;
                ripe = bush;
            }
        }
        if (ripe != null) return AtThing(ripe.transform, "Berry bush");
        return any != null ? AtThing(any.transform, "Berry bush (growing)") : default;
    }

    // The nearest chest not opened yet.
    Target Chest(Vector3 from)
    {
        PerkChest best = null;
        float bestSqr = float.MaxValue;
        foreach (PerkChest chest in FindObjectsByType<PerkChest>(FindObjectsSortMode.None))
        {
            if (chest.IsOpened) continue;
            float d = FlatSqr(chest.transform.position, from);
            if (d >= bestSqr) continue;
            bestSqr = d;
            best = chest;
        }
        return best != null ? AtThing(best.transform, "Chest") : default;
    }

    static bool HasFood(PlayerInventory inventory)
    {
        if (inventory == null) return false;
        foreach (PlayerInventory.Slot slot in inventory.Slots)
            if (!slot.IsEmpty && slot.data != null && slot.data.IsConsumable) return true;
        return false;
    }

    // The ground under a spot (the land's chunk, once it's made; until then the player's height).
    Vector3 Ground(Vector2 spot)
    {
        Vector3 at = new Vector3(spot.x, 0f, spot.y);
        WorldGenerator world = WorldGenerator.Current;
        Terrain land = world != null ? world.TerrainAt(at) : null;
        if (land != null && land.terrainData != null) at.y = land.SampleHeight(at) + land.transform.position.y;
        else at.y = player != null ? player.position.y : 0f;
        return at;
    }

    // Puts the marker over this point on the screen, or at the screen's edge (with the arrow) when it's off the screen
    // or behind the camera.
    void PlaceOnScreen(Vector3 world)
    {
        Vector3 screen = cam.WorldToScreenPoint(world);
        float width = Screen.width, height = Screen.height;
        Vector2 middle = new Vector2(width * 0.5f, height * 0.5f);
        Vector2 offset = new Vector2(screen.x, screen.y) - middle;
        bool behind = screen.z < 0f;
        if (behind) offset = -offset;   // a point behind the camera comes out mirrored

        float scale = canvas.scaleFactor;
        float left = edgeMargin * scale, right = width - edgeMargin * scale;
        float bottom = edgeMargin * scale, top = height - topMargin * scale;
        Vector2 spot = middle + offset;
        bool onScreen = !behind && spot.x >= left && spot.x <= right && spot.y >= bottom && spot.y <= top;
        if (!onScreen)
        {
            if (behind) offset.y = -Mathf.Abs(offset.y) - 1f;   // behind you: along the bottom and the sides
            if (offset.sqrMagnitude < 0.01f) offset = Vector2.down;
            float sx = offset.x > 0f ? (right - middle.x) / offset.x : offset.x < 0f ? (left - middle.x) / offset.x : float.MaxValue;
            float sy = offset.y > 0f ? (top - middle.y) / offset.y : offset.y < 0f ? (bottom - middle.y) / offset.y : float.MaxValue;
            spot = middle + offset * Mathf.Min(sx, sy);   // where the line from the middle meets the edge
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, spot, null, out Vector2 local);
        navRect.anchoredPosition = local;
        if (arrow == null) return;
        if (arrow.gameObject.activeSelf != !onScreen) arrow.gameObject.SetActive(!onScreen);
        if (onScreen) return;
        Vector2 way = offset.normalized;
        Vector2 pinMiddle = pin != null ? new Vector2(0f, pin.sizeDelta.y * 0.5f) : Vector2.zero;
        arrow.anchoredPosition = pinMiddle + way * arrowDistance;
        arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f);   // the picture points up
    }

    // The place's name and how far it is (only rewritten when they change).
    void Write(Vector3 at)
    {
        Vector3 from = player != null ? player.position : cam.transform.position;
        float meters = Vector3.Distance(from, at);
        int whole = meters <= hereDistance ? 0 : Mathf.RoundToInt(meters);
        if (label != null && shownLabel != target.label)
        {
            label.text = target.label;
            shownLabel = target.label;
        }
        if (distance != null && whole != shownMeters)
        {
            distance.text = whole == 0 ? "here" : whole + " m";
            shownMeters = whole;
        }
    }

    static Target AtThing(Transform thing, string words) => new Target { found = true, thing = true, follow = thing, label = words };
    static Target AtPlace(Vector3 point, string words) => new Target { found = true, point = point, label = words };

    // What the marker calls a thing that drops this item.
    string PlaceName(string id)
    {
        switch (id)
        {
            case WoodId: return "Tree";
            case SpruceId: return "Snow tree (Iron Axe)";
            case StoneId: return "Rock";
            case MeatId: return "Deer";
            default: return ItemName(id);
        }
    }

    string ItemName(string id) => items.TryGetValue(id, out ItemData item) ? item.DisplayName : id;

    static float FlatSqr(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    static TMP_Text Text(Transform parent, string childName)
    {
        Transform found = FindDeep(parent, childName);
        return found != null ? found.GetComponent<TMP_Text>() : null;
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
