using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HexMover : MonoBehaviour
{
    [SerializeField] HexGrid board;
    [SerializeField] UnitAttributes attributes;
    [SerializeField] float heightOffset = 0.5f;
    [SerializeField] float secondsPerStep = 0.2f;

    public Vector3Int CurrentCell { get; private set; }
    public bool IsAnimating => routine != null;
    public bool HasPath => path.Count > 0;
    public float MovePoints { get; private set; }
    public UnitAttributes Attributes => attributes;

    public IReadOnlyList<Vector3Int> CurrentPath => path;
    public Vector3Int? NextCell => path.Count > 0 ? path[0] : null;

    public event Action<Vector3Int> ArrivedAtCell;
    public event Action<bool> PathFinished; 
    readonly List<Vector3Int> path = new();
    readonly Queue<Vector3Int> toAnimate = new();
    Coroutine routine;

    void Start()
    {
        if(board == null)
        {
            board = FindAnyObjectByType<HexGrid>();
        }

        CurrentCell = board.WorldToCell(transform.position);
        board.TryOccupy(CurrentCell, gameObject);
        transform.position = CellWorld(CurrentCell);
    }

    void OnDestroy()
    {
        if(board != null)
        {
            board.Release(CurrentCell, gameObject);
        }
    }

    public float StepCost(Vector3Int cell)
    {
        if(board.IsOccupied(cell) && cell != CurrentCell)
        {
            return float.PositiveInfinity;
        }
        return attributes.MoveCost(board.GetTerrain(cell));
    }

    public bool TryGetPathCost(Vector3Int goal, out float cost)
    {
        bool ok = HexPathfinding.TryFindPath(board, CurrentCell, goal, StepCost, out var r);
        cost = ok ? r.Cost : float.PositiveInfinity;
        return ok;
    }
    
    public bool SetGoal(Vector3Int goal)
    {
        if (!HexPathfinding.TryFindPath(board, CurrentCell, goal, StepCost, out var r)) return false;
        path.Clear();
        path.AddRange(r.Path);
        return true;
    }

    public void ClearPath()
    {
        path.Clear();
        MovePoints = 0f;
    }

    public void TakeTurn()
    {
        if (path.Count == 0) { MovePoints = 0f; return; } 

        MovePoints += attributes.moveSpeed;

        while (path.Count > 0)
        {
            var next = path[0];
            float cost = attributes.MoveCost(board.GetTerrain(next));
            if (MovePoints < cost) break; 

            if (!board.TryOccupy(next, gameObject))
            {
                ClearPath();
                PathFinished?.Invoke(false); 
                return;
            }

            board.Release(CurrentCell, gameObject);
            CurrentCell = next;
            path.RemoveAt(0);
            MovePoints -= cost;
            toAnimate.Enqueue(next);
            ArrivedAtCell?.Invoke(CurrentCell);
        }

        if (path.Count == 0)
        {
            MovePoints = 0f;
            PathFinished?.Invoke(true);
        }

        if (toAnimate.Count > 0 && routine == null) routine = StartCoroutine(Animate());
    }

    IEnumerator Animate()
    {
        while (toAnimate.Count > 0)
        {
            var next = toAnimate.Dequeue();
            Vector3 from = transform.position, to = CellWorld(next);

            Vector3 flat = to - from; flat.y = 0f;
            if (flat.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(flat, Vector3.up);

            for (float t = 0f; t < 1f; t += Time.deltaTime / secondsPerStep)
            {
                transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            transform.position = to;
        }
        routine = null;
    }

     Vector3 CellWorld(Vector3Int cell) => board.CellToSurface(cell) + Vector3.up * heightOffset;
 
    void OnDrawGizmos()
    {
        if (board == null || path.Count == 0) return;
        Gizmos.color = Color.yellow;
        Vector3 prev = transform.position;
        foreach (var c in path) { var p = CellWorld(c); Gizmos.DrawLine(prev, p); prev = p; }
    }

    public void SetAttributes(UnitAttributes a) => attributes = a;

    // new code to used in the fighting mechanism
    public void ReleaseCell()
    {
        if (board != null) board.Release(CurrentCell, gameObject);
    }
}