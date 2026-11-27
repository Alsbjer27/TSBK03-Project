using System.Data.Common;
using UnityEngine;
using System.Collections.Generic;
using Unity.VisualScripting;

public class MoveToGoalHex : GoapAction
{
    public override string Name => "MoveToGoalHex";
    readonly HexGrid board;
    Vector3Int target;
    float cost;

    public MoveToGoalHex(HexGrid board)
    {
        this.board = board;
        PreFalse = Fact.OnGoalHex;
        AddFacts = Fact.OnGoalHex;
    }

    public override bool IsValid(Unit u)
    {
        bool spreadOut = u.Owner.Cohesion < 0.8f;
        cost = float.PositiveInfinity;

        foreach(var g in board.GoalCells)
        {
            if (board.IsOccupied(g))
            {
                continue;
            }

            if(spreadOut && u.Owner.IsClaimedByOther(g, u))
            {
                continue;
            }

            if(u.Mover.TryGetPathCost(g, out var c) && c < cost)
            {
                cost = c;
                target = g;
            }
        }

        return !float.IsInfinity(cost);
    }

    public override float Cost(Unit u) => cost;
    public override void Execute(Unit u)
    {
        u.Owner.Claim(target, u);
        u.Mover.SetGoal(target);
    }
}

public class HoldGoalHex : GoapAction
{
    public override string Name => "HoldGoalHex";

    public HoldGoalHex()
    {
        PreTrue = Fact.OnGoalHex;
        AddFacts = Fact.Holding;
    }

    public override void Execute(Unit u)
    {
        u.Owner.Claim(u.Mover.CurrentCell, u);
        u.Mover.ClearPath();
    }
}

public class AttackEnemy : GoapAction
{
    public override string Name => "AttackEnemy";
    Vector3Int target;
    float cost;

    public AttackEnemy()
    {
        PreFalse = Fact.EnemyAdjacent;
        AddFacts = Fact.EnemyAdjacent;
    }

    public override bool IsValid(Unit u)
    {
        Unit nearest = null;
        int best = int.MaxValue;

        foreach(var army in Object.FindObjectsByType<Army>(FindObjectsSortMode.None))
        {
            if(army == u.Owner)
            {
                continue;
            }

            foreach(var e in army.Units)
            {
                if(e == null || e.IsDead)
                {
                    continue;
                }

                int d = HexUtils.Distance(u.Mover.CurrentCell, e.Mover.CurrentCell);

                if(d < best)
                {
                    best = d;
                    nearest = e;
                }
            }
        }
        if(nearest == null)
        {
            return false;
        }

        var around = new List<Vector3Int>(HexUtils.GetNeighbours(nearest.Mover.CurrentCell));
        around.Sort((a,b) => HexUtils.Distance(u.Mover.CurrentCell, a).CompareTo(HexUtils.Distance(u.Mover.CurrentCell, b)));

        foreach(var n in around)
        {
            if(u.Mover.TryGetPathCost(n, out cost))
            {
                target = n;
                return true;
            }
        }
        return false;
    }

    public override float Cost(Unit u) => cost;
    public override void Execute(Unit u) => u.Mover.SetGoal(target);
}
