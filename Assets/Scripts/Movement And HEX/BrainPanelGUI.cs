using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(FollowCamera))]
public class BrainPanelGUI : MonoBehaviour
{
    [SerializeField] float width = 300f;

    const float Line = 20f;
    FollowCamera cam;

    void Awake() => cam = GetComponent<FollowCamera>();

    static string Short(string goalName) => goalName switch
    {
        "CaptureGoal" => "Capture",
        "KillEnemy" => "Kill",
        "DefendGoalHex" => "Defend",
        "RefillAir" => "Refill",
        _ => goalName
    };

    public static Color GoalColor(string goalName) => Short(goalName) switch
    {
        "Capture" => Color.yellow,
        "Kill" => Color.red,
        "Survive" => new Color(0.4f, 0.6f, 1f),
        "Defend" => Color.green,
        "Regroup" => Color.white,
        "Refill" => Color.cyan,
        _ => Color.gray
    };

    void OnGUI()
    {
        if(cam.Target == null)
        {
            return;
        }

        if(!cam.Target.TryGetComponent<Unit>(out var unit))
        {
            return;
        }

        if(!cam.Target.TryGetComponent<GoapBrain>(out var brain))
        {
            return;
        }

        float height = Line * (4 + brain.Scores.Count + (unit.NeedsWater ? 1 : 0)) + 16;
        var area = new Rect(10, Screen.height - height - 10, width, height);
        GUI.Box(area, GUIContent.none);

        float x = area.x + 8;
        float y = area.y + 8;
        float w = width - 16;

        GUI.color = unit.Owner != null ? unit.Owner.Color : Color.white;
        GUI.Label(new Rect(x,y,w, Line), $"{unit.name}   HP {unit.Hp}/{unit.MaxHp}  {SquadText(unit)}");
        y += Line;

        if (unit.NeedsWater)
        {
            GUI.color = unit.Air <= 1 ? Color.red : Color.cyan;
            GUI.Label(new Rect(x,y,w, Line), $"Air {unit.Air}/{unit.MaxAir}");
            y += Line;
        }

        if(brain.CurrentGoal == null)
        {
            GUI.color = Color.white;
            GUI.Label(new Rect(x,y,w, Line), "No plan yet");
            return;
        }

        string goal = brain.CurrentGoal.Name;
        GUI.color = GoalColor(goal);
        GUI.Label(new Rect(x, y, w, Line), $"Goal:  {goal}   {brain.CurrentScore:0.00}");
        y += Line;

        GUI.color = Color.white;
        GUI.Label(new Rect(x, y, w, Line), "Plan:  " + PlanText(brain.CurrentPlan));
        y += Line;

        GUI.Label(new Rect(x, y, w, Line), "Facts: " + FactsText(brain.CurrentFacts));
        y += Line;

        float max = 1f;

        foreach(var s in brain.Scores)
        {
            max = Mathf.Max(max, s.Score);
        }

        float barX = x + 65;
        float barW = w - 65 - 40;

        foreach (var s in brain.Scores)
        {
            bool winner = s.Name == Short(goal);

            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, 65, Line), s.Name);

            GUI.color = new Color(1f, 1f, 1f, 0.15f);
            GUI.DrawTexture(new Rect(barX, y + 4, barW, Line - 8), Texture2D.whiteTexture);

            GUI.color = winner ? GoalColor(s.Name) : new Color(0.6f, 0.6f, 0.6f);
            float fill = Mathf.Clamp01(s.Score / max);
            GUI.DrawTexture(new Rect(barX, y + 4, barW * fill, Line - 8), Texture2D.whiteTexture);

            GUI.color = Color.white;
            GUI.Label(new Rect(barX + barW + 5, y, 40, Line), s.Score.ToString("0.00"));
            y += Line;
        }

        GUI.color = Color.white;
    }

    static string SquadText(Unit u)
    {
        var squad = u.Owner != null ? u.Owner.SquadOf(u) : null;
        if (squad == null) return "";
        return $"Squad of {squad.Members.Count}{(squad.AnchorGoal.HasValue ? " (anchored)" : "")}";
    }

    static string PlanText(List<GoapAction> plan)
    {
        if (plan == null || plan.Count == 0) return "(nothing to do, goal met)";

        var parts = new List<string>();
        for (int i = 0; i < plan.Count; i++)
        {
            parts.Add(i == 0 ? $"[{plan[i].Name}]" : plan[i].Name);
        }
        return string.Join(" -> ", parts);
    }

    static string FactsText(Fact facts)
    {
        var parts = new List<string>();
        foreach (Fact f in Enum.GetValues(typeof(Fact)))
        {
            if (f != Fact.None && (facts & f) != 0) parts.Add(f.ToString());
        }
        return parts.Count > 0 ? string.Join(", ", parts) : "none";
    }
}
