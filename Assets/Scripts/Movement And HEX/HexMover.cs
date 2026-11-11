using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 
public class HexMover : MonoBehaviour
{
    [SerializeField] HexGrid board;
    [SerializeField] UnitAttributes attributes;
    [SerializeField] float heightOffset = 0.5f;
 
    public Vector3Int CurrentCell { get; private set; }
    public bool IsMoving { get; private set; }
    public UnitAttributes Attributes => attributes;
 
    /// <summary>Remaining planned cells, for showing the plan in UI/gizmos.</summary>
    public IReadOnlyList<Vector3Int> CurrentPath => path;
    public Vector3Int? NextCell => path.Count > 0 ? path[0] : null;
 
    public event Action<Vector3Int> ArrivedAtCell;
    public event Action<bool> PathFinished; // true = reached goal, false = blocked
 
    readonly List<Vector3Int> path = new();
    Coroutine routine;
 
    void Start()
    {
        if (board == null) board = FindAnyObjectByType<HexGrid>();
        CurrentCell = board.WorldToCell(transform.position);
        board.TryOccupy(CurrentCell, gameObject);
        transform.position = CellWorld(CurrentCell);
    }
 
    void OnDestroy()
    {
        if (board != null) board.Release(CurrentCell, gameObject);
    }
 
    /// <summary>This unit's cost of entering a cell. Other units count as blocked.</summary>
    public float StepCost(Vector3Int cell)
    {
        if (board.IsOccupied(cell) && cell != CurrentCell) return float.PositiveInfinity;
        return attributes.MoveCost(board.GetTerrain(cell));
    }
 
    /// <summary>Lets GOAP ask "what would it cost to get there?" without moving.</summary>
    public bool TryGetPathCost(Vector3Int goal, out float cost)
    {
        bool ok = HexPathfinding.TryFindPath(board, CurrentCell, goal, StepCost, out var r);
        cost = ok ? r.Cost : float.PositiveInfinity;
        return ok;
    }
 
    public bool MoveTo(Vector3Int goal)
    {
        if (IsMoving) return false;
        if (!HexPathfinding.TryFindPath(board, CurrentCell, goal, StepCost, out var r)) return false;
 
        Stop();
        path.AddRange(r.Path);
        routine = StartCoroutine(Follow());
        return true;
    }
 
    public void Stop()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        path.Clear();
        IsMoving = false;
    }
 
    IEnumerator Follow()
    {
        while (path.Count > 0)
        {
            var next = path[0];
            if (!board.TryOccupy(next, gameObject))
            {
                path.Clear();
                PathFinished?.Invoke(false);
                yield break;
            }
 
            yield return Step(next);
 
            board.Release(CurrentCell, gameObject);
            CurrentCell = next;
            path.RemoveAt(0);
            ArrivedAtCell?.Invoke(CurrentCell);
        }
        routine = null;
        PathFinished?.Invoke(true);
    }
 
    IEnumerator Step(Vector3Int next)
    {
        IsMoving = true;
        Vector3 from = transform.position, to = CellWorld(next);
 
        Vector3 flat = to - from; flat.y = 0f;
        if (flat.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(flat, Vector3.up);
 
        // Expensive terrain = slower step, so the cost is visible on screen too.
        float duration = attributes.MoveCost(board.GetTerrain(next)) / Mathf.Max(attributes.moveSpeed, 0.01f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.position = to;
        IsMoving = false;
    }
 
    Vector3 CellWorld(Vector3Int cell) => board.CellToSurface(cell) + Vector3.up * heightOffset;
 
    void OnDrawGizmos()
    {
        if (board == null || path.Count == 0) return;
        Gizmos.color = Color.yellow;
        Vector3 prev = transform.position;
        foreach (var c in path) { var p = CellWorld(c); Gizmos.DrawLine(prev, p); prev = p; }
    }
}
 