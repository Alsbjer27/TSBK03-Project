using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Unit))]

public class GoapBrain : MonoBehaviour, IUnitBrain
{
    [SerializeField] HexGrid board;

    Unit unit;
    readonly List<GoapAction> captureActions = new();
    readonly List<GoapAction> killActions = new();

    GoapGoal capture, kill;

    public GoapGoal CurrentGoal { get; private set; }
    public List<GoapAction> CurrentPlan { get; private set; }

    void Awake()
    {
        unit = GetComponent<Unit>();

        if(board == null)
        {
            board = FindAnyObjectByType<HexGrid>();
            captureActions.Add(new MoveToGoalHex(board));
            captureActions.Add(new HoldGoalHex());
            killActions.Add(new AttackEnemy());

            capture = new GoapGoal { Name = "CaptureGoal", WantTrue = Fact.Holding };
            kill = new GoapGoal { Name = "KillEnemy", WantTrue = Fact.EnemyAdjacent};
        }
    }

    Fact ReadFacts()
    {
        Fact f = Fact.None;

        if (board.IsGoal(unit.Mover.CurrentCell))
        {
            f |= Fact.OnGoalHex;
        }

        if (EnemyNextToMe())
        {
            f |= Fact.EnemyAdjacent;
        }
        return f;
    }

    bool EnemyNextToMe()
    {
        foreach(var army in FindObjectsByType<Army>(FindObjectsSortMode.None))
        {
            if(army == unit.Owner)
            {
                continue;
            }

            foreach(var e in army.Units)
            {
                if(e != null && !e.IsDead && HexUtils.Distance(unit.Mover.CurrentCell, e.Mover.CurrentCell) == 1)
                {
                    return true;
                }
            }
        }
        return false;
    }

    public void Think(int turn)
    {
        var facts = ReadFacts();

        CurrentGoal = capture;
        CurrentPlan = GoapPlanner.Plan(unit, facts, capture, captureActions);

        if(CurrentPlan == null)
        {
            CurrentGoal = kill;
            CurrentPlan = GoapPlanner.Plan(unit, facts, kill, killActions);
        }

        if(CurrentPlan != null && CurrentPlan.Count > 0)
        {
            CurrentPlan[0].Execute(unit);
        }
    }
}
