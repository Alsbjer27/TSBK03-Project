using System.Collections.Generic;
using System.Reflection.Metadata.Ecma335;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MatchController : MonoBehaviour
{
    [SerializeField] HexGrid board;
    [SerializeField] int pointsToWin = 30;

    readonly Dictionary<Army, int> points = new();
    Army[] armies;
    string winnerText;

    void Start()
    {
        armies = FindObjectsByType<Army>(FindObjectsSortMode.None);
        
        foreach(var a in armies)
        {
            points[a] = 0;
            a.Defeated += OnArmyDefeated;
        }
        TurnManager.Instance.TurnEnded += OnTurnEnded;
    }

    void OnDestroy()
    {
        if(TurnManager.Instance != null)
        {
            TurnManager.Instance.TurnEnded -= OnTurnEnded;
        }
    }

    void OnTurnEnded(int turn)
    {
        foreach(var goal in board.GoalCells)
        {
            var holder = HolderOf(goal);

            if(holder != null)
            {
                points[holder]++;
            }
        }

        foreach(var a in armies)
        {
            if(points[a] >= pointsToWin)
            {
                EndMatch($"Army {a.Id} wins on points!");
                return;
            }
        }
    }

    Army HolderOf(Vector3Int goal)
    {
        foreach(var a in armies)
        {
            foreach(var u in a.Units)
            {
                if(u != null && !u.IsDead && u.Mover.CurrentCell == goal)
                {
                    return a;
                }
            }
        }
        
        return null;
    }

    public int PointsOf(Army a) => points.TryGetValue(a, out var p) ? p : 0;

    void OnArmyDefeated(Army loser)
    {
        foreach(var a in armies)
        {
            if(a != loser)
            {
                EndMatch($"Army {a.Id} wind, enemy wiped you!");
            }
        }
    }

    void EndMatch(string text)
    {
        if(winnerText != null)
        {
            return;
        }

        winnerText = text;
        TurnManager.Instance.enabled = false;
        Debug.Log(text);
    }

    void RestartBattle()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnGUI()
    {
        float y = 30;

        if(armies == null || TurnManager.Instance.InSetup)
        {
            return;
        }

        foreach(var a in armies)
        {
            GUI.Label(new Rect(10, y, 400, 22), $"Army {a.Id}: {points[a]} / {pointsToWin}");
            y += 18;
        }

        if(winnerText != null)
        {
            GUI.Label(new Rect(10, y + 6, 400, 22), winnerText);
        }

        if(GUI.Button(new Rect(10, y + 30, 120, 26), "New Battle"))
        {
            RestartBattle();
        }
    }
}