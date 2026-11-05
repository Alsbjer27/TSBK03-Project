using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Grid))]
public class HexGrid : MonoBehaviour
{
    [Serializable]
    public struct TerrainVisual
    {
        public TerrainType terrain;
        public Material material;
        [Tooltip("Height of the platform, mountains stick up.")]
        public float yOffset;
    }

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

    [Header("Debug")]
    [Tooltip("Biome index to draw as a heat map when selected. -1 = off.")]
    [SerializeField] int debugBiomeIndex = -1;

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

        var rng = new System.Random(seed);

        var cells = new List<Vector3Int>(width * height);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                cells.Add(new Vector3Int(x, y, 0));

        BuildInfluence(rng, cells);

        foreach (var cell in cells)
        {
            terrain[cell] = biomes[ArgMax(influence[cell])].terrain;
            Spawn(cell);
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
        var visual = Array.Find(visuals ?? Array.Empty<TerrainVisual>(), v => v.terrain == t);

        var rot = Quaternion.Euler(platformRotationOffset) * hexPrefab.transform.rotation;
        var go = Instantiate(hexPrefab, CellToWorld(cell) + Vector3.up * visual.yOffset, rot, transform);
        go.name = $"{t} {cell.x}, {cell.y}";
        go.transform.localScale *= platformScale;

        if (visual.material != null)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = visual.material;
        }

        spawned.Add(go);
    }

    public bool IsOnBoard(Vector3Int cell) => terrain.ContainsKey(cell);
    public TerrainType GetTerrain(Vector3Int cell) => terrain[cell];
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
