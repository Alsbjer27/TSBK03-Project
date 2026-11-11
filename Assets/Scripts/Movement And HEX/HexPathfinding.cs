using System;
using System.Collections.Generic;
using UnityEngine;
 
public static class HexPathfinding
{
    public struct Result
    {
        public List<Vector3Int> Path;  // excludes start, includes goal
        public float Cost;
    }
 
    /// <param name="stepCost">Cost of ENTERING a cell. Must be >= 1, PositiveInfinity = blocked.</param>
    public static bool TryFindPath(HexGrid board, Vector3Int start, Vector3Int goal,
                                   Func<Vector3Int, float> stepCost, out Result result)
    {
        result = default;
        if (!board.IsOnBoard(goal) || float.IsInfinity(stepCost(goal))) return false;
        if (start == goal) { result.Path = new List<Vector3Int>(); return true; }
 
        var open = new List<Vector3Int> { start };
        var cameFrom = new Dictionary<Vector3Int, Vector3Int>();
        var g = new Dictionary<Vector3Int, float> { [start] = 0f };
        var f = new Dictionary<Vector3Int, float> { [start] = HexUtils.Distance(start, goal) };
        var closed = new HashSet<Vector3Int>();
 
        while (open.Count > 0)
        {
            int best = 0;
            for (int i = 1; i < open.Count; i++)
                if (f[open[i]] < f[open[best]]) best = i;
 
            var current = open[best];
            if (current == goal)
            {
                result.Path = Reconstruct(cameFrom, current);
                result.Cost = g[current];
                return true;
            }
 
            open.RemoveAt(best);
            closed.Add(current);
 
            foreach (var next in HexUtils.GetNeighbours(current))
            {
                if (closed.Contains(next) || !board.IsOnBoard(next)) continue;
 
                float step = stepCost(next);
                if (float.IsInfinity(step)) continue;
 
                float tentative = g[current] + step;
                if (g.TryGetValue(next, out float known) && tentative >= known) continue;
 
                cameFrom[next] = current;
                g[next] = tentative;
                // Every step costs at least 1, so hex distance never overestimates.
                f[next] = tentative + HexUtils.Distance(next, goal);
                if (!open.Contains(next)) open.Add(next);
            }
        }
        return false;
    }
 
    static List<Vector3Int> Reconstruct(Dictionary<Vector3Int, Vector3Int> cameFrom, Vector3Int current)
    {
        var path = new List<Vector3Int> { current };
        while (cameFrom.TryGetValue(current, out var prev)) { current = prev; path.Add(current); }
        path.RemoveAt(path.Count - 1);
        path.Reverse();
        return path;
    }
}
 