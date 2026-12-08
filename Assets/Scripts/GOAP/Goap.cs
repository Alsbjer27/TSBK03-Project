using UnityEngine;
using System.Collections.Generic;

[System.Flags]
public enum Fact
{
    None             = 0,
    OnGoalHex        = 1 << 0, 
    GoalHexContested = 1 << 1,
    EnemyAdjacent    = 1 << 2,
    LowHealth        = 1 << 3, 
    NearArmy         = 1 << 4, 
    Holding          = 1 << 5,
    Threatened       = 1 << 6,
    InWater =        1 << 7,
}

public class GoapGoal
{
    public string Name;
    public Fact WantTrue;
    public Fact WantFalse;

    public bool IsMet(Fact s) => (s & WantTrue) == WantTrue && (s & WantFalse) == 0;
}

public abstract class GoapAction
{
    public abstract string Name { get; }

    public Fact PreTrue, PreFalse;
    public Fact AddFacts, RemoveFacts;

    public bool CanRun(Fact s) => (s & PreTrue) == PreTrue && (s & PreFalse) == 0;
    public Fact Apply(Fact s) => (s | AddFacts) & ~RemoveFacts;

    public virtual bool IsValid(Unit u) => true;
    public virtual float Cost(Unit u) => 1f;

    public virtual void Execute(Unit u) {}

    public virtual Vector3Int? Target => null;
}

public static class GoapPlanner
{
    class Node
    {
        public Fact State; 
        public float Cost;
        public int Depth;
        public Node Parent;
        public GoapAction Action;
    }

    public static List<GoapAction> Plan(Unit u, Fact start, GoapGoal goal, IReadOnlyList<GoapAction> actions, int maxDepth = 4)
    {
        var usable = new List<(GoapAction a, float cost)>();

        foreach(var a in actions)
        {
            if (a.IsValid(u))
            {
                usable.Add((a, a.Cost(u)));
            }
        }

        var best = new Dictionary<Fact, float>
        {
            [start] = 0f
        };

        var open = new List<Node> { new Node { State = start } };

        while(open.Count > 0)
        {
            int bi = 0;
            
            for(int i = 1; i < open.Count; i++)
            {
                if(open[i].Cost < open[bi].Cost)
                {
                    bi = i;
                }
            }

            var n = open[bi];
            open.RemoveAt(bi);

            if (goal.IsMet(n.State))
            {
                return Build(n);
            }

            if(n.Depth >= maxDepth)
            {
                continue;
            }

            foreach(var (a, cost) in usable)
            {
                if (!a.CanRun(n.State))
                {
                    continue;
                }

                var s = a.Apply(n.State);
                float c = n.Cost + cost;

                if(best.TryGetValue(s, out var old) && old <= c)
                {
                    continue;
                }

                best[s] = c;

                open.Add(new Node{ State = s, Cost = c, Depth = n.Depth + 1, Parent = n, Action = a});

            }
        }
        return null;
    }

    static List<GoapAction> Build(Node n)
    {
        var plan = new List<GoapAction>();
        for(; n.Action != null; n = n.Parent)
        {
            plan.Insert(0, n.Action);
        }
        return plan;
    }
}