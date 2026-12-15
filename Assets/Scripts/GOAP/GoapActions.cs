using UnityEngine;
using System.Collections.Generic;

public class MoveToGoalHex : GoapAction
{
    public override string Name => "MoveToGoalHex";
    readonly HexGrid board;
    Vector3Int target;
    public override Vector3Int? Target => target;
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
            if (board.IsOccupied(g) || u.Owner.IsReservedForOther(g, u))
            {
                continue;
            }

            if(spreadOut && u.Owner.IsClaimedByCloserAlly(g, u))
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
        if (!u.Owner.IsReservedFor(target, u)) u.Owner.Unreserve(u);   // heading to a different goal than the one it left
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
        u.Owner.Unreserve(u);
        u.Owner.Claim(u.Mover.CurrentCell, u);
        u.Mover.ClearPath();
    }
}

public class AttackEnemy : GoapAction
{
    public override string Name => "AttackEnemy";
    Vector3Int target;
    public override Vector3Int? Target => target;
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

public static class ArmyQuery
{
    public static IEnumerable<Unit> Enemies(Unit u)
    {
        foreach(var army in Object.FindObjectsByType<Army>(FindObjectsSortMode.None))
        {
            if(army == u.Owner)
            {
                continue;
            }

            foreach(var e in army.Units)
            {
                if(e != null && !e.IsDead)
                {
                    yield return e;
                }
            }
        }
    }

    public static IEnumerable<Unit> Allies(Unit u)
    {
        foreach(var a in u.Owner.Units)
        {
            if(a != null && !a.IsDead && a != u)
            {
                yield return a;
            }
        }
    }

    public static int CountWithin(IEnumerable<Unit> list, Vector3Int c, int radius)
    {
        int n = 0;
        
        foreach(var x in list)
        {
            if(HexUtils.Distance(c, x.Mover.CurrentCell) <= radius)
            {
                n++;
            }    
        }
        return n;
    }

    public static Vector3Int Centre(Unit u)
    {
        var squad = u.Owner.SquadOf(u);
        return squad != null ? squad.Centre() : u.Mover.CurrentCell;
    }

    public static int NearRadius(Unit u) => Mathf.RoundToInt(Mathf.Lerp(6f, 2f, u.Owner.Cohesion));
}


public class Retreat : GoapAction
{
    public override string Name => "Retreat";
    readonly HexGrid board;
    Vector3Int target;
    public override Vector3Int? Target => target;
    float cost;

    public Retreat(HexGrid board)
    {
        this.board = board;
        AddFacts = Fact.NearArmy;
        RemoveFacts = Fact.Threatened | Fact.EnemyAdjacent;
    }

    public override bool IsValid(Unit u)
    {
        var me = u.Mover.CurrentCell;
        var enemies = new List<Vector3Int>();

        foreach(var e in ArmyQuery.Enemies(u))
        {
            enemies.Add(e.Mover.CurrentCell);
        }

        var allies = new List<Vector3Int>();

        foreach(var a in ArmyQuery.Allies(u))
        {
            allies.Add(a.Mover.CurrentCell);
        }

        if(enemies.Count == 0)
        {
            return false;
        }

        var candidates = new List<(Vector3Int cell, float score)>();

        foreach(var c in board.Cells)
        {
            if(HexUtils.Distance(me, c) > 3 || board.IsOccupied(c))
            {
                continue;
            }

            if (float.IsInfinity(u.Mover.StepCost(c)))
            {
                continue;
            }

            int toEnemy = int.MaxValue;

            foreach(var e in enemies)
            {
                toEnemy = Mathf.Min(toEnemy, HexUtils.Distance(c, e));
            }

            int toAlly = 0;

            if(allies.Count > 0)
            {
                toAlly = int.MaxValue;

                foreach(var a in allies)
                {
                    toAlly = Mathf.Min(toAlly, HexUtils.Distance(c, a));
                }
            }

            candidates.Add((c, Mathf.Min(toEnemy, 5) - 0.3f * toAlly));
        }

        candidates.Sort((a,b) => b.score.CompareTo(a.score));

        for(int i = 0; i < candidates.Count && i < 5; i++)
        {
            if(u.Mover.TryGetPathCost(candidates[i].cell, out cost))
            {
                target = candidates[i].cell;
                return true;
            }
        }
        return false;
    }

    public override float Cost(Unit u) => cost;

    public override void Execute(Unit u)
    {
        u.Owner.Unclaim(u);
        u.Mover.SetGoal(target);
    }
}

public class Regroup : GoapAction
{
    public override string Name => "Regroup";
    readonly HexGrid board;
    Vector3Int target;
    public override Vector3Int? Target => target;
    float cost;

    public Regroup(HexGrid board)
    {
        this.board = board;
        PreFalse = Fact.NearArmy;
        AddFacts = Fact.NearArmy;
    }

    public override bool IsValid(Unit u)
    {
        var me = u.Mover.CurrentCell;
        var centre = ArmyQuery.Centre(u);
        int radius = ArmyQuery.NearRadius(u);

        var candidates = new List<Vector3Int>();

        foreach(var c in board.Cells)
        {
            if(HexUtils.Distance(c, centre) > radius || board.IsOccupied(c))
            {
                continue;
            }

            if (float.IsInfinity(u.Mover.StepCost(c)))
            {
                continue;
            }

            candidates.Add(c);
        }

        candidates.Sort((a, b) => HexUtils.Distance(me, a).CompareTo(HexUtils.Distance(me, b)));

        for(int i = 0; i < candidates.Count && i < 5; i++)
        {
            if(u.Mover.TryGetPathCost(candidates[i], out cost))
            {
                target = candidates[i];
                return true;
            }
        }

        return false;
    }

    public override float Cost(Unit u) => cost;

    public override void Execute(Unit u)
    {
        u.Owner.Unclaim(u);
        u.Mover.SetGoal(target);
    }

}

public class GoToWater : GoapAction
{
    public override string Name => "GoToWater";
    readonly HexGrid board;
    Vector3Int target;
    public override Vector3Int? Target => target;
    float cost;

    public GoToWater(HexGrid board)
    {
        this.board = board;
        PreFalse = Fact.InWater;
        AddFacts = Fact.InWater;
        RemoveFacts = Fact.OnGoalHex | Fact.Holding;
    }

    public override bool IsValid(Unit u)
    {
        var me = u.Mover.CurrentCell;
        var candidates = new List<Vector3Int>();

        foreach(var c in board.Cells)
        {
            if(board.CanBreathe(c) && !board.IsOccupied(c))
            {
                candidates.Add(c);
            }
        }

        candidates.Sort((a, b) => HexUtils.Distance(me, a).CompareTo(HexUtils.Distance(me,b)));

        for(int i = 0; i < candidates.Count && i < 5; i++)
        {
            if(u.Mover.TryGetPathCost(candidates[i], out cost))
            {
                target = candidates[i];
                return true;
            }
        }
        return false;
    }

    public override float Cost(Unit u) => cost;

    public override void Execute(Unit u)
    {
        if (board.IsGoal(u.Mover.CurrentCell))
        {
            u.Owner.Reserve(u.Mover.CurrentCell, u);   // keep the goal for me while I refill
        }
        u.Owner.Unclaim(u);
        u.Mover.SetGoal(target);
    }
}