/*
First Date: 1/12/2026
Date: 1/12/2026
Author: Tony
Use by: The tutorial scene's "World Generator" object, next to WorldGenerator (Tools > World > Build Tutorial Scene puts it
        there with every cave and thing filled in).
Unity Editor: Desert From / Snow From = where each biome starts straight ahead (meters along +z from the start), Blend =
              how wide the change from one biome to the next is, Wiggle = how much the edge bends left and right (so it
              isn't a ruler-straight line). Chunks = which chunks exist (a chunk is 256 m; chunk 0, 0 has the start in
              its middle): nothing is made outside, so keep the World Barrier inside them with room to spare. Start Spot
              = where the player starts. Regrow Seconds = how long a used-up practice thing takes to grow back.
              Caves = one cave per biome at a fixed spot (Turn = which way its entrance faces: 0 = +z, 90 = +x, -90 = -x).
              Things = the fixed practice things near the path (deer, berry bushes, rocks, trees, chests).
              Select the object to see them in the Scene view: green = things, rings = caves, lines = the biome edges,
              grey = the chunks.
              Testing: Play TutorialScene. The player starts in the grassland facing +z: walk straight ahead for the
              desert (from about 250 m) and the snow (from about 500 m). Chop a tree, wait 30 s a few steps away: it
              grows back.
Purpose: The tutorial's practice map, read by WorldGenerator instead of its random world: the biomes in strips straight
         ahead (grassland, then desert, then snow; no rocky hills), only the listed chunks, its own caves (the middle
         size of each biome: the grassland's rock cave has copper and iron, the desert's has gold and iron, the snow's has
         diamonds and gold) and fixed things near the start and along the way, plus how fast used-up things grow back
         (everything the player chops, mines, picks, hunts or buys comes back where it was, so the practice never runs
         out). The rest of the land is filled by the scene's normal scatter rules, like the new world.
         The practice deer stand still (WildAnimal.Stand Still) while this map exists, so they are easy to hunt.
Requirement: TutorialMap.cs x-> WildAnimal.cs
             TutorialMap.cs <-x TutorialSceneBuilder.cs
             TutorialMap.cs <-o TutorialGoals.cs, TutorialNavigator.cs, TutorialPanel.cs, WorldGenerator.cs
*/
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]   // one tutorial map per world
public class TutorialMap : MonoBehaviour
{
    // ===== Fields =====
    // One fixed cave: which biome's cave and where. WorldGenerator puts that biome's middle-sized cave there and fills it
    // with that biome's ores.
    [System.Serializable]
    public class Cave
    {
        [Tooltip("Only a name for the list.")]
        public string name;
        [Tooltip("Its middle (x, z in meters). At least 27 m inside its chunk, so its flattened floor stays inside it.")]
        public Vector2 spot;
        [Tooltip("Whose cave: Grassland = the rock cave (copper, iron), Desert = the sandstone cave (gold, iron), " +
                 "Snow = the snow cave (diamonds, gold). Hills isn't used.")]
        public WorldGenerator.Biome biome;
        [Tooltip("Which way its entrance faces (degrees around up): 0 = +z, 90 = +x, -90 = -x, 180 = -z.")]
        public float turn;

        public Cave(string name, Vector2 spot, WorldGenerator.Biome biome, float turn)
        {
            this.name = name;
            this.spot = spot;
            this.biome = biome;
            this.turn = turn;
        }
    }

    // One fixed practice thing: a prefab put on the ground at a spot.
    [System.Serializable]
    public class Thing
    {
        [Tooltip("Only a name for the list.")]
        public string name;
        [Tooltip("What to put there (a tree, a rock, a berry bush, a deer, a chest...).")]
        public GameObject prefab;
        [Tooltip("Where (x, z in meters). It stands on the ground there.")]
        public Vector2 spot;
        [Tooltip("Which way it faces (degrees around up).")]
        public float turn;
        [Tooltip("Meters above the ground (0 for almost everything: the prefabs stand on their own feet).")]
        public float lift;
    }

    [Header("Biomes (straight ahead, +z)")]
    [Tooltip("Where the desert starts: meters along +z from the start. The grassland is before it.")]
    [SerializeField] float desertFrom = 250f;
    [Tooltip("Where the snow starts: meters along +z. The desert is between Desert From and this.")]
    [SerializeField] float snowFrom = 500f;
    [Tooltip("How wide the change from one biome to the next is (meters). 0 = a sharp line. The snow is up to about " +
             "40 m higher than the desert: 60 m keeps that slope walkable.")]
    [Range(0f, 150f)]
    [SerializeField] float blend = 60f;
    [Tooltip("How far a biome edge bends forward and back along its length (meters), so it isn't a straight line.")]
    [Range(0f, 60f)]
    [SerializeField] float wiggle = 25f;

    [Header("Land")]
    [Tooltip("Which chunks exist: x, y = the first chunk's index along x and z, w, h = how many. A chunk is 256 m and " +
             "chunk 0, 0 has the start in its middle. Nothing is made outside them: keep the World Barrier inside, with " +
             "about 130 m to spare, so the end of the land stays hidden in the mist.")]
    [SerializeField] RectInt chunks = new RectInt(-1, -1, 3, 5);
    [Tooltip("Where the player starts (x, z in meters). The ground there is flattened like the new world's start.")]
    [SerializeField] Vector2 startSpot = Vector2.zero;
    [Tooltip("Seconds before a used-up practice thing (a chopped tree, a mined rock, a broken berry bush, a hunted deer, " +
             "a bought chest) grows back where it was. It waits until the player isn't standing there. 0 = never.")]
    [Range(0f, 600f)]
    [SerializeField] float regrowSeconds = 30f;

    [Header("Fixed caves and things")]
    [Tooltip("One cave per biome, at fixed spots near the path.")]
    [SerializeField] List<Cave> caves = new List<Cave>
    {
        new Cave("Grassland cave (copper, iron)", new Vector2(45f, 95f), WorldGenerator.Biome.Grassland, -90f),
        new Cave("Desert cave (gold, iron)", new Vector2(-45f, 330f), WorldGenerator.Biome.Desert, 90f),
        new Cave("Snow cave (diamonds, gold)", new Vector2(45f, 600f), WorldGenerator.Biome.Snow, -90f),
    };
    [Tooltip("The fixed practice things near the path (the builder fills them).")]
    [SerializeField] List<Thing> things = new List<Thing>();

    const float CaveRoom = 27f;    // a cave's flattened floor reaches this far from its middle (WorldGenerator)
    const float GizmoHeight = 30f; // about the land's height, for drawing in the Scene view
    const float DesertSalt = 11.3f; // which part of the noise bends the desert's edge
    const float SnowSalt = 47.9f;   // ... and the snow's (another part, so they bend differently)

    static TutorialMap current;

    // ===== Unity messages (Unity calls these) =====
    void Awake()
    {
        current = this;
        WildAnimal.StandStill = true;   // the practice deer stand still: easy to hunt
    }

    void OnDestroy()
    {
        if (current != this) return;
        current = null;
        WildAnimal.StandStill = false;   // the next scene's animals walk and run again
    }

    // Statics outlive Play sessions when domain reload is off: start clean each time.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        current = null;
        WildAnimal.StandStill = false;
    }

    void OnValidate()
    {
        if (snowFrom < desertFrom + blend) snowFrom = desertFrom + blend;   // the desert must come before the snow
        if (chunks.width < 1) chunks.width = 1;
        if (chunks.height < 1) chunks.height = 1;

        // A cave too close to its chunk's edge would flatten land in the next chunk, which may already be made.
        float size = ChunkSizeNow();
        foreach (Cave cave in caves)
        {
            if (cave == null) continue;
            float inX = Inside(cave.spot.x, size);
            float inZ = Inside(cave.spot.y, size);
            if (Mathf.Min(inX, inZ) < CaveRoom)
                Debug.LogWarning("TutorialMap: the cave \"" + cave.name + "\" is only " + Mathf.Min(inX, inZ).ToString("0") +
                                 " m inside its chunk (it needs " + CaveRoom + " m). Move it.", this);
        }
    }

    void OnDrawGizmosSelected()
    {
        float size = ChunkSizeNow();
        float left = (chunks.xMin - 0.5f) * size, right = (chunks.xMax - 0.5f) * size;
        float back = (chunks.yMin - 0.5f) * size, front = (chunks.yMax - 0.5f) * size;

        // The chunks (grey).
        Gizmos.color = new Color(0.6f, 0.6f, 0.6f, 0.8f);
        Gizmos.DrawWireCube(new Vector3((left + right) * 0.5f, GizmoHeight, (back + front) * 0.5f),
                            new Vector3(right - left, 0f, front - back));

        // The biome edges: sand color = the desert starts, white = the snow starts.
        DrawEdge(desertFrom, DesertSalt, left, right, new Color(1f, 0.8f, 0.4f));
        DrawEdge(snowFrom, SnowSalt, left, right, Color.white);

        // The start (yellow), the caves (rings) and the things (green).
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(new Vector3(startSpot.x, GizmoHeight, startSpot.y), 2f);
        foreach (Cave cave in caves)
        {
            if (cave == null) continue;
            Vector3 at = new Vector3(cave.spot.x, GizmoHeight, cave.spot.y);
            Gizmos.color = new Color(0.7f, 0.5f, 0.3f);
            Gizmos.DrawWireSphere(at, 13f);
            Gizmos.DrawLine(at, at + Quaternion.Euler(0f, cave.turn, 0f) * Vector3.forward * 18f);   // its entrance
        }
        Gizmos.color = new Color(0.3f, 1f, 0.4f);
        foreach (Thing thing in things)
            if (thing != null) Gizmos.DrawSphere(new Vector3(thing.spot.x, GizmoHeight, thing.spot.y), 1.2f);
    }

    // ===== My methods =====
    public static TutorialMap Current => current;
    public float RegrowSeconds => regrowSeconds;
    public Vector2 StartSpot => startSpot;
    public float DesertFrom => desertFrom;
    public float SnowFrom => snowFrom;
    public IReadOnlyList<Cave> Caves => caves;
    public IReadOnlyList<Thing> Things => things;

    // True when this chunk is part of the tutorial's land (WorldGenerator makes no other chunks).
    public bool HasChunk(Vector2Int coord) => chunks.Contains(coord);

    // How much of each biome a spot has (they add up to 1): grassland before Desert From, desert up to Snow From, snow
    // after it, blending over Blend meters, the edges bending a little (Wiggle).
    public void Weights(float x, float z, out float grass, out float desert, out float snow)
    {
        float toDesert = Past(desertFrom + Bend(x, DesertSalt), z);
        float toSnow = Past(snowFrom + Bend(x, SnowSalt), z) * toDesert;   // never snow before the desert
        grass = 1f - toDesert;
        desert = toDesert - toSnow;
        snow = toSnow;
    }

    // 0 before the edge, 1 after it, smooth over Blend meters.
    float Past(float edge, float z)
    {
        if (blend <= 0f) return z >= edge ? 1f : 0f;
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge - blend * 0.5f, edge + blend * 0.5f, z));
    }

    // How far the edge bends at this x (slow noise, the same every game).
    float Bend(float x, float salt) => (Mathf.PerlinNoise(x * 0.008f + salt, salt) - 0.5f) * 2f * wiggle;

    // Meters from a spot to the nearest edge of its chunk (along one axis).
    static float Inside(float value, float size)
    {
        float local = value - Mathf.Round(value / size) * size;   // -size / 2 .. size / 2 from the chunk's middle
        return size * 0.5f - Mathf.Abs(local);
    }

    float ChunkSizeNow()
    {
        WorldGenerator generator = GetComponent<WorldGenerator>();
        return generator != null && generator.ChunkSize > 0f ? generator.ChunkSize : 256f;
    }

    void DrawEdge(float z, float salt, float left, float right, Color color)
    {
        Gizmos.color = color;
        const int Steps = 40;
        Vector3 last = Vector3.zero;
        for (int i = 0; i <= Steps; i++)
        {
            float x = Mathf.Lerp(left, right, i / (float)Steps);
            Vector3 at = new Vector3(x, GizmoHeight, z + Bend(x, salt));
            if (i > 0) Gizmos.DrawLine(last, at);
            last = at;
        }
    }
}
