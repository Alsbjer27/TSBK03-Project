using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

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
    GoalOption capture, kill, survive, defend, regroup, refill;
    readonly List<GoalOption> options = new();

    public GoapGoal CurrentGoal { get; private set; }
    public float CurrentScore { get; private set; }
    public List<GoapAction> CurrentPlan { get; private set; }

    public Fact CurrentFacts { get; private set; }
    public readonly List<(string Name, float Score)> Scores = new();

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

        survive = new GoalOption { Goal = new GoapGoal { Name = "Survive", WantFalse = Fact.Threatened } };
        survive.Actions.Add(new Retreat(board));

        defend = new GoalOption { Goal = new GoapGoal { Name = "DefendGoalHex", WantTrue = Fact.Holding } };
        defend.Actions.Add(new HoldGoalHex());

        regroup = new GoalOption { Goal = new GoapGoal { Name = "Regroup", WantTrue = Fact.NearArmy } };
        regroup.Actions.Add(new Regroup(board));

        refill = new GoalOption { Goal = new GoapGoal { Name = "RefillAir", WantTrue = Fact.InWater } };
        refill.Actions.Add(new GoToWater(board));

        options.Add(capture);
        options.Add(kill);
        options.Add(survive);
        options.Add(defend);
        options.Add(regroup);
        options.Add(refill);
    }

    Fact ReadFacts()
    {
        var me = unit.Mover.CurrentCell;
        Fact f = Fact.None;

        if (board.IsGoal(me)) f |= Fact.OnGoalHex;
        if (ArmyQuery.CountWithin(ArmyQuery.Enemies(unit), me, 1) > 0) f |= Fact.EnemyAdjacent;
        if (ArmyQuery.CountWithin(ArmyQuery.Enemies(unit), me, 3) > 0) f |= Fact.Threatened;
        if (HexUtils.Distance(me, ArmyQuery.Centre(unit)) <= ArmyQuery.NearRadius(unit)) f |= Fact.NearArmy;
        if (board.CanBreathe(me)) f |= Fact.InWater;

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
            if (!board.IsOccupied(g) && !unit.Owner.IsReservedForOther(g, unit))
            {
                return true;
            }
        }
        return false;
    }

        bool AnyFreeGoalForMe()
    {
        bool spreadOut = unit.Owner.Cohesion < 0.8f;

        foreach (var g in board.GoalCells)
        {
            if (board.IsOccupied(g)) continue;
            if (unit.Owner.IsReservedForOther(g, unit)) continue;
            if (spreadOut && unit.Owner.IsClaimedByCloserAlly(g, unit)) continue;
            return true;
        }
        return false;
    }

    void ScoreGoals()
    {
        var me = unit.Mover.CurrentCell;
        float aggresion = unit.Owner.Aggression;
        float hp = unit.Hp / (float)unit.MaxHp;
        int enemiesNear = ArmyQuery.CountWithin(ArmyQuery.Enemies(unit), me, 3);
        int alliesNear = ArmyQuery.CountWithin(ArmyQuery.Allies(unit), me, 3);
        float threat = Mathf.Clamp01(enemiesNear / 3f);
        float outnumbered = Mathf.Clamp01((enemiesNear - (alliesNear + 1)) / 2f);

        bool onGoal = board.IsGoal(me);
        capture.Score = onGoal ? 0.5f * (1 - threat) : 0.5f + (AnyFreeGoal() ? 0.3f : 0f);
        defend.Score = onGoal ? threat * (0.3f + aggresion) : 0f;

        var squad = unit.Owner.SquadOf(unit);
        if(squad != null && squad.AnchorGoal.HasValue && !onGoal)
        {
            capture.Score = 0f;
        }

        int toCentre = HexUtils.Distance(me, ArmyQuery.Centre(unit));
        regroup.Score = toCentre <= ArmyQuery.NearRadius(unit) ? 0f : unit.Owner.Cohesion * Mathf.Clamp01(toCentre / 6f);

        float fightUrge = AnyFreeGoalForMe() ? threat : Mathf.Max(threat, 0.5f);
        kill.Score = aggresion * fightUrge;
        survive.Score = ((1 - hp) * threat * 2f + outnumbered) * (1 - aggresion);

        if(unit.NeedsWater && unit.MaxAir > 0)
        {
            float need = 1f - unit.Air / (float)unit.MaxAir;
            refill.Score = need * need * 1.5f;
        }
        else
        {
            refill.Score = 0f;
        }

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

        CurrentFacts = facts;
        Scores.Clear();
        Scores.Add(("Capture", capture.Score));
        Scores.Add(("Kill", kill.Score));
        Scores.Add(("Survive", survive.Score));
        Scores.Add(("Defend", defend.Score));
        Scores.Add(("Regroup", regroup.Score));
        Scores.Add(("Refill", refill.Score));

        options.Sort((a, b) => b.Score.CompareTo(a.Score));

        CurrentPlan = null;
        CurrentGoal = null;

        foreach(var o in options)
        {
            if(o.Score <= 0f)
            {
                continue;
            }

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

        if(CurrentGoal != refill.Goal && CurrentGoal != capture.Goal)
        {
            unit.Owner.Unreserve(unit);   // not coming back to the goal it left
        }

        if(CurrentPlan != null && CurrentPlan.Count > 0)
        {
            CurrentPlan[0].Execute(unit);
        }
        else
        {
            unit.Mover.ClearPath();
        }
    }
}
