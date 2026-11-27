using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class Army : MonoBehaviour
{
    [SerializeField] HexGrid board;
    [SerializeField] int armyId = 0;
    [SerializeField] Color armyColor = Color.red;

    [Header("Units")]
    [Tooltip("Prefab with Unit, HexMover and a brain")]
    [SerializeField] Unit unitPrefab;
    [SerializeField] UnitAttributes attributes;
    [SerializeField, Range(1, 20)] int minUnits = 3;
    [SerializeField, Range(1, 20)] int maxUnits = 6;

    [Tooltip("Seed for unit count")]
    [SerializeField] int spawnSeed = 0;

    [Header("Spawn area")]
    [Tooltip("Where on the map the army spawns, 0..1, (0,0) = one corner, (1,1) = opposite corner")]
    [SerializeField] Vector2 spawnCorner = Vector2.zero;

    [Tooltip("Off when the selection menu spawns the army. On for test scenes without the menu")]
    [SerializeField] bool spawnOnStart = false;

    readonly List<Unit> units = new();

    public int Id => armyId;
    public Color Color => armyColor;
    public UnitAttributes Attributes => attributes;
    public IReadOnlyList<Unit> Units => units;
    public int AliveCount => units.Count;
    public event Action<Army> Defeated;

    public float Cohesion { get; private set; }
    public float Aggression { get; private set; }

    readonly Dictionary<Vector3Int, Unit> goalClaims = new();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if(board == null)
        {
            board = FindAnyObjectByType<HexGrid>();
        }

        if (spawnOnStart)
        {
            Spawn();
        }
    }

    public void Spawn()
    {
        Debug.Log($"Army {armyId}: spawning, board={board}, prefab={unitPrefab}, attributes={attributes}");
        var rng = new System.Random(board.Seed * 31 + spawnSeed * 7 + armyId);
        int count = rng.Next(minUnits, Mathf.Max(minUnits, maxUnits) + 1);

        var anchor = FindAnchor();
        var cells = FindSpawnCells(anchor, count);

        if(cells.Count < count)
        {
            Debug.LogWarning($"Army {armyId}: only room for {cells.Count} of {count} units near {anchor}.");
        }

        for(int i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            var u = Instantiate(unitPrefab, board.CellToWorld(cell), Quaternion.identity, transform);
            u.name = $"Army{armyId}_Unit{i}";

            board.TryOccupy(cell, u.gameObject);
            u.Init(this);
            u.Mover.SetAttributes(attributes);
            Tint(u.gameObject);
            units.Add(u);
        }
    }

    public void Remove(Unit u)
    {
        Unclaim(u);

        if(units.Remove(u) && units.Count == 0)
        {
            Defeated?.Invoke(this);
        }
    }

    Vector3Int FindAnchor()
    {
        int maxX = 0, maxY = 0;

        foreach(var c in board.Cells)
        {
            maxX = Mathf.Max(maxX, c.x);
            maxY = Mathf.Max(maxY, c.y);
        }

        var wanted = new Vector3Int(Mathf.RoundToInt(spawnCorner.x * maxX), Mathf.RoundToInt(spawnCorner.y * maxY), 0);
        Vector3Int best = wanted;
        int bestDist = int.MaxValue;

        foreach(var c in board.Cells)
        {
            if (!CanStand(c))
            {
                continue;
            }

            int d = HexUtils.Distance(c, wanted);

            if(d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }
        return best;
    }

    List<Vector3Int> FindSpawnCells(Vector3Int anchor, int count)
    {
        var result = new List<Vector3Int>(count);
        var seen = new HashSet<Vector3Int>
        {
            anchor
        };
        
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(anchor);

        while(queue.Count > 0 && result.Count < count)
        {
            var c = queue.Dequeue();

            if (CanStand(c))
            {
                result.Add(c);
            }

            foreach(var n in HexUtils.GetNeighbours(c))
            {
                if(board.IsOnBoard(n) && seen.Add(n))
                {
                    queue.Enqueue(n);
                }
            }
        }
        return result;
    }

    bool CanStand(Vector3Int c) => board.IsOnBoard(c) && !board.IsOccupied(c) && c != board.TargetCell && !float.IsInfinity(attributes.MoveCost(board.GetTerrain(c)));

    void Tint(GameObject go)
    {
        foreach(var r in go.GetComponentsInChildren<Renderer>())
        {
            r.material.color = armyColor;
        }
    }

    void OnValidate()
    {
        if(maxUnits < minUnits)
        {
            maxUnits = minUnits;
        }
    }

    public void Configure(string gear, string behavior, string characteristic)
    {
        attributes = Instantiate(attributes);

        switch (Key(gear))
        {
            case "spikyboots":   attributes.agility = 0.9f; attributes.grassCost = 1.5f; break;
            case "gills":        attributes.swimming = 0.9f; break;
            case "dragonscales": attributes.heatResitance = 0.9f; attributes.weight = 0.9f; break;
            default: Debug.LogWarning($"Army {armyId}: unknown gear '{gear}'"); break;
        }

        Cohesion = Key(behavior) switch
        {
            "floc" => 0.9f,
            "splitupifneeded" => 0.5f,
            "everyboidforthemselves" => 0.1f,
            _ => 0.5f
        };

        Aggression = Key(characteristic) switch
        {
            "aggressive" => 0.9f,
            "sweetnsour" => 0.5f,
            "passive" => 0.1f,
            _ => 0.5f
        };

        Debug.Log($"Army {armyId}: gear={gear}, cohesion={Cohesion}, aggression={Aggression}");
    }
    static string Key(string s) => s.Replace(" ", "").ToLowerInvariant();

    public bool IsClaimedByOther(Vector3Int goal, Unit u) => goalClaims.TryGetValue(goal, out var owner) && owner != null && owner != u;

    public void Claim(Vector3Int goal, Unit u)
    {
        Unclaim(u);
        goalClaims[goal] = u;
    }

    public void Unclaim(Unit u)
    {
        foreach(var kv in goalClaims)
        {
            if(kv.Value == u)
            {
                goalClaims.Remove(kv.Key);
                return;
            }
        }
    }
}
