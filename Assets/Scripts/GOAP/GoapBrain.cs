using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Unit))]

public class GoapBrain : MonoBehaviour, IUnitBrain
{
    [SerializeField] HexGrid board;

    class GoalOption
    {
        public GoapGoal Goal;
        public List<GoapAction> Actions = new();
        public float Score;
    }

    Unit unit;
    GoalOption capture, kill;
    readonly List<GoalOption> options = new();

    public GoapGoal CurrentGoal { get; private set; }
    public float CurrentScore { get; private set; }
    public List<GoapAction> CurrentPlan { get; private set; }

    void Awake()
    {
        unit = GetComponent<Unit>();

        if(board == null)
        {
            board = FindAnyObjectByType<HexGrid>();
        }

        capture = new GoalOption { Goal = new GoapGoal { Name = "CaptureGoal", WantTrue = Fact.Holding } };
        capture.Actions.Add(new MoveToGoalHex(board));
        capture.Actions.Add(new HoldGoalHex());

        kill = new GoalOption { Goal = new GoapGoal { Name = "KillEnemy", WantTrue = Fact.EnemyAdjacent } };
        kill.Actions.Add(new AttackEnemy());

        options.Add(capture);
        options.Add(kill);
    }

    Fact ReadFacts()
    {
        Fact f = Fact.None;

        if (board.IsGoal(unit.Mover.CurrentCell))
        {
            f |= Fact.OnGoalHex;
        }

        if (CountEnemiesWithin(1) > 0)
        {
            f |= Fact.EnemyAdjacent;
        }
        return f;
    }

    int CountEnemiesWithin(int radius)
    {
        int n = 0;

        foreach(var army in FindObjectsByType<Army>(FindObjectsSortMode.None))
        {
            if(army == unit.Owner)
            {
                continue;
            }

            foreach(var e in army.Units)
            {
                if(e != null && !e.IsDead && HexUtils.Distance(unit.Mover.CurrentCell, e.Mover.CurrentCell) <= radius)
                {
                    n++;
                }
            }
        }
        return n;
    }

    bool AnyFreeGoal()
    {
        foreach(var g in board.GoalCells)
        {
            if (!board.IsOccupied(g))
            {
                return true;
            }
        }
        return false;
    }

    void ScoreGoals()
    {
        float threat = Mathf.Clamp01(CountEnemiesWithin(3) / 3f);

        capture.Score = 0.5f + (AnyFreeGoal() ? 0.3f : 0f);
        kill.Score    = unit.Owner.Aggression * threat;

        foreach(var o in options)
        {
            if(o.Goal == CurrentGoal)
            {
                o.Score += 0.1f;
            }
        }
    }

    public void Think(int turn)
    {
        var facts = ReadFacts();

        ScoreGoals();
        options.Sort((a, b) => b.Score.CompareTo(a.Score));

        CurrentPlan = null;

        foreach(var o in options)
        {
            var plan = GoapPlanner.Plan(unit, facts, o.Goal, o.Actions);

            if(plan == null)
            {
                continue;
            }

            CurrentGoal = o.Goal;
            CurrentScore = o.Score;
            CurrentPlan = plan;
            break;
        }
        if(CurrentPlan != null && CurrentPlan.Count > 0)
        {
            CurrentPlan[0].Execute(unit);
        }
    }
}
