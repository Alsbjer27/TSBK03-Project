using System;
using System.Collections.Generic;
using TMPro;
using Unity.Mathematics;
using Unity.VisualScripting.FullSerializer;
using UnityEditor.EditorTools;
using UnityEngine;

[RequireComponent(typeof(Grid))]
public class HexGrid : MonoBehaviour
{
    [Serializable]
    public struct TerrainVisual
    {
        public TerrainType terrain;
        public Material material;
        [Tooltip("Column height at the biome border.")]
        public float baseHeight;
        [Tooltip("Extra height per ring deeper into the biome.")]
        public float heightPerRing;
        [Tooltip("Stop growing after this many rings (0 = no cap).")]
        public int maxRings;
        [Tooltip("Optional material for deep hexes, e.g. snow on mountain peaks.")]
        public Material capMaterial;
        public int capFromRing;
    }

    [SerializeField, Range(0f, 0.3f)] float colorJitter = 0.06f;
    readonly Dictionary<Vector3Int, int> depth = new();
    readonly Dictionary<Vector3Int, float> surfaceY = new();

    [Serializable]
    public struct BiomeSources
    {
        public TerrainType terrain;
        [Min(0)] public int sources;
    }

    [Header("Generation")]
    [SerializeField] int seed = 12345;
    [SerializeField] int width = 20;
    [SerializeField] int height = 20;

    [Header("Biome influence")]
    [SerializeField] BiomeSources[] biomes =
    {
        new() { terrain = TerrainType.Grass,    sources = 6 },
        new() { terrain = TerrainType.Forest,   sources = 5 },
        new() { terrain = TerrainType.Swamp,    sources = 3 },
        new() { terrain = TerrainType.Ice,      sources = 2 },
        new() { terrain = TerrainType.Mountain, sources = 3 },
        new() { terrain = TerrainType.Lava,     sources = 1 },
        new() { terrain = TerrainType.Water,    sources = 2 },
    };
    [Tooltip("Low-pass strength: each pass spreads influence ~1 hex further.")]
    [SerializeField, Range(0, 20)] int blurPasses = 6;
    [Tooltip("Random influence added to every hex before blurring (ragged borders).")]
    [SerializeField, Range(0f, 1f)] float noise = 0.3f;

    [Header("Visuals")]
    [SerializeField] GameObject hexPrefab;
    [SerializeField] Vector3 platformRotationOffset;
    [SerializeField] TerrainVisual[] visuals;
    [SerializeField, Range(0.5f, 1f)] float platformScale = 0.95f; 

    [Header("Decorations")]
    [SerializeField] GameObject grassTuftPrefab;
    [SerializeField, Range(0, 15)] int tuftPerHex = 5;

    [Header("Debug")]
    [Tooltip("Biome index to draw as a heat map when selected. -1 = off.")]
    [SerializeField] int debugBiomeIndex = -1;

    [Header("Goals")]
    [Tooltip("Seeded random goals. Off = one goal in the map centre")]
    [SerializeField] bool randomTarget = true;
    [SerializeField, Range(1, 5)] int goalCount = 3;
    [Tooltip("Minimum hex distance between two goals")]
    [SerializeField] int minGoalSpacing = 6;
    [Tooltip("Rings of neutral hexes around each goal (0 = only the goal hex)")]
    [SerializeField, Range(0,6)] int neutralRings = 2;
    [SerializeField] Material targetMaterial;
    [Tooltip("Optional. If empty, spawn pillar as signal")]
    [SerializeField] GameObject targetMarkerPrefab;

    readonly List<Vector3Int> goalCells = new();
    public IReadOnlyList<Vector3Int> GoalCells => goalCells;
    public bool IsGoal(Vector3Int c) => goalCells.Contains(c);
    public Vector3Int TargetCell => goalCells.Count > 0 ? goalCells[0] : Vector3Int.zero;
    public int NeutralRings => neutralRings;

    Grid grid;
    readonly Dictionary<Vector3Int, TerrainType> terrain = new();
    readonly Dictionary<Vector3Int, float[]> influence = new();
    readonly Dictionary<Vector3Int, GameObject> occupants = new();
    readonly List<GameObject> spawned = new();

    public Grid Grid => grid;
    public int Seed => seed;
    public IReadOnlyCollection<Vector3Int> Cells => terrain.Keys;

    void Awake()
    {
        grid = GetComponent<Grid>();
        grid.cellLayout = GridLayout.CellLayout.Hexagon;
        grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
        Generate(seed);
    }

    public void Generate(int newSeed)
    {
        seed = newSeed;
        foreach (var go in spawned) Destroy(go);
        spawned.Clear();
        terrain.Clear();
        occupants.Clear();
        depth.Clear();
        surfaceY.Clear();

        var rng = new System.Random(seed);

        var cells = new List<Vector3Int>(width * height);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                cells.Add(new Vector3Int(x, y, 0));

        BuildInfluence(rng, cells);

        foreach (var cell in cells)
        {
            terrain[cell] = biomes[ArgMax(influence[cell])].terrain;
        }

        PickGoals(rng);
        foreach(var cell in cells)
        {
            foreach(var g in goalCells)
            {
                if(HexUtils.Distance(cell, g) <= neutralRings)
                {
                    terrain[cell] = TerrainType.Neutral;
                    break;
                }
            }
        }

        BuildDepth(cells);

        foreach(var cell in cells)
        {
            Spawn(cell);
        }
    }

    void PickGoals(System.Random rng)
    {
        goalCells.Clear();

        if (!randomTarget)
        {
            goalCells.Add(new Vector3Int(width / 2, height / 2, 0));
            return;
        }

        int m = Mathf.Clamp(neutralRings, 0, Mathf.Min(width, height) / 2-1);

        for(int tries = 0; tries < 200 && goalCells.Count < goalCount; tries++)
        {
            var c = new Vector3Int(rng.Next(m, width - m), rng.Next(m, height - m), 0);
            bool farEnough = true;

            foreach(var g in goalCells)
            {
                if(HexUtils.Distance(c,g) < minGoalSpacing)
                {
                    farEnough = false;
                    break;
                }
            }

            if (farEnough)
            {
                goalCells.Add(c);
            }
        }
    }

    void SpawnTargetMarker()
    {
        var top = CellToSurface(TargetCell);
        GameObject m;

        if(targetMarkerPrefab != null)
        {
            m = Instantiate(targetMarkerPrefab, top, Quaternion.identity, transform);
        }
        else
        {
            m = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(m.GetComponent<Collider>());
            m.transform.SetParent(transform, false);
            m.transform.localScale = new Vector3(0.12f, 1.5f, 0.12f);
            m.transform.position = top + Vector3.up * 1.5f;

            if(targetMaterial != null)
            {
                m.GetComponent<Renderer>().sharedMaterial = targetMaterial;
            }
        }
        m.name = "Target";
        spawned.Add(m);
    }

    void BuildDepth(List<Vector3Int> cells)
    {
        var queue = new Queue<Vector3Int>();

        foreach(var c in cells)
        {
            foreach(var nb in HexUtils.GetNeighbours(c))
            {
                if(!terrain.TryGetValue(nb, out var t) || t != terrain[c])
                {
                    depth[c] = 0;
                    queue.Enqueue(c);
                    break;
                }
            }
        }    

        while(queue.Count > 0)
        {
            var c = queue.Dequeue();

            foreach(var nb in HexUtils.GetNeighbours(c))
            {
                if(!terrain.ContainsKey(nb) || depth.ContainsKey(nb))
                {
                    continue;
                }

                depth[nb] = depth[c] + 1;
                queue.Enqueue(nb);
            }
        }
    }

    void BuildInfluence(System.Random rng, List<Vector3Int> cells)
    {
        int count = biomes.Length;
        influence.Clear();

        foreach (var c in cells)
        {
            var w = new float[count];
            for (int b = 0; b < count; b++) w[b] = (float)rng.NextDouble() * noise;
            influence[c] = w;
        }

        for (int b = 0; b < count; b++)
            for (int s = 0; s < biomes[b].sources; s++)
                influence[cells[rng.Next(cells.Count)]][b] += 1f;

        var current = new Dictionary<Vector3Int, float[]>(influence);
        for (int pass = 0; pass < blurPasses; pass++)
        {
            var next = new Dictionary<Vector3Int, float[]>(current.Count);
            foreach (var c in cells)
            {
                var sum = (float[])current[c].Clone();
                int n = 1;
                foreach (var nb in HexUtils.GetNeighbours(c))
                {
                    if (!current.TryGetValue(nb, out var w)) continue;
                    for (int b = 0; b < count; b++) sum[b] += w[b];
                    n++;
                }
                for (int b = 0; b < count; b++) sum[b] /= n;
                next[c] = sum;
            }
            current = next;
        }

        influence.Clear();
        foreach (var kv in current) influence[kv.Key] = kv.Value;
    }

    static int ArgMax(float[] values)
    {
        int best = 0;
        for (int i = 1; i < values.Length; i++)
            if (values[i] > values[best]) best = i;
        return best;
    }

    void Spawn(Vector3Int cell)
    {
        if (hexPrefab == null) return;

        var t = terrain[cell];
        var v = Array.Find(visuals ?? Array.Empty<TerrainVisual>(), x => x.terrain == t);
        int d = v.maxRings > 0 ? Mathf.Min(depth[cell], v.maxRings) : depth[cell];
        float columnHeight = Mathf.Max(0.02f, v.baseHeight + d * v.heightPerRing);

        var column = new GameObject($"{t} {cell.x}, {cell.y}").transform;
        column.SetParent(transform, false);
        column.position = CellToWorld(cell);

        var hex = Instantiate(hexPrefab, column).transform;
        hex.localPosition = Vector3.zero;
        hex.localRotation = Quaternion.Euler(platformRotationOffset) * hexPrefab.transform.rotation;
        hex.localScale = hexPrefab.transform.localScale * platformScale;

        var b = WorldBounds(hex.gameObject);
        hex.position += Vector3.up * (column.position.y - b.min.y);
        column.localScale = new Vector3(1f, columnHeight / b.size.y, 1f);
        surfaceY[cell] = column.position.y + columnHeight;

        var mat = IsGoal(cell) && targetMaterial != null ? targetMaterial : v.capMaterial != null && depth[cell] >= v.capFromRing ? v.capMaterial : v.material;        
        var hrng = new System.Random(seed ^ (cell.x * 73856093) ^ (cell.y * 19349663));
        float j = 1f + ((float)hrng.NextDouble() * 2f - 1f) * colorJitter;
        var block = new MaterialPropertyBlock();

        bool hasBaseColor = mat != null && mat.HasProperty("_BaseColor");

        foreach(var r in hex.GetComponentsInChildren<Renderer>())
        {
            if(mat == null)
            {
                continue;
            }

            r.sharedMaterial = mat;

            if (!hasBaseColor)
            {
                continue;
            }

            var c = mat.GetColor("_BaseColor");
            block.SetColor("_BaseColor", new Color(c.r * j, c.g *j, c.b * j, c.a));
            r.SetPropertyBlock(block);
        }

        if(t == TerrainType.Grass && grassTuftPrefab != null)
        {
            float radius = grid.cellSize.x * 0.4f * platformScale;
            var top = CellToSurface(cell);

            for(int i = 0; i < tuftPerHex; i++)
            {
                float angle = (float)hrng.NextDouble() * Mathf.PI * 2f;
                float dist = Mathf.Sqrt((float)hrng.NextDouble()) * radius;
                var pos = top + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * dist;

                var rot = Quaternion.Euler(0f, (float)hrng.NextDouble() * 360f, 0f);
                var tuft = Instantiate(grassTuftPrefab, pos, rot, transform);

                tuft.transform.localScale *= Mathf.Lerp(0.7f, 1.3f, (float)hrng.NextDouble());
                spawned.Add(tuft);
            }

        }

        spawned.Add(column.gameObject);
    }

static Bounds WorldBounds(GameObject go)
{
    var rs = go.GetComponentsInChildren<Renderer>();
    var b = rs[0].bounds;
    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
    return b;
}

public int GetDepth(Vector3Int cell) => depth[cell];
public Vector3 CellToSurface(Vector3Int cell)
{
    var p = CellToWorld(cell);
    if (surfaceY.TryGetValue(cell, out var y)) p.y = y;
    return p;
}

    public bool IsOnBoard(Vector3Int cell) => terrain.ContainsKey(cell);
    public TerrainType GetTerrain(Vector3Int cell) => terrain[cell];
    public bool CanBreathe(Vector3Int cell) => terrain[cell] == TerrainType.Water || terrain[cell] == TerrainType.Swamp;
    public float GetInfluence(Vector3Int cell, int biomeIndex) => influence[cell][biomeIndex];

    public Vector3 CellToWorld(Vector3Int cell) => grid.GetCellCenterWorld(cell);

    public Vector3Int WorldToCell(Vector3 world)
    {
        var c = grid.WorldToCell(world);
        return new Vector3Int(c.x, c.y, 0);
    }

    public bool IsOccupied(Vector3Int cell) => occupants.ContainsKey(cell);

    public bool TryOccupy(Vector3Int cell, GameObject who)
    {
        if (occupants.TryGetValue(cell, out var current) && current != who) return false;
        occupants[cell] = who;
        return true;
    }

    public void Release(Vector3Int cell, GameObject who)
    {
        if (occupants.TryGetValue(cell, out var current) && current == who) occupants.Remove(cell);
    }

    void OnDrawGizmosSelected()
    {
        if (grid == null || debugBiomeIndex < 0 || influence.Count == 0) return;

        float max = 0f;
        foreach (var w in influence.Values) max = Mathf.Max(max, w[debugBiomeIndex]);

        foreach (var kv in influence)
        {
            float t = max > 0f ? kv.Value[debugBiomeIndex] / max : 0f;
            Gizmos.color = Color.Lerp(Color.black, Color.red, t);
            Gizmos.DrawSphere(CellToWorld(kv.Key) + Vector3.up, 0.2f);
        }
    }
}
