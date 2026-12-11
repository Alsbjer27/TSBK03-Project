using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance { get; private set; }

    [SerializeField] bool autoPlay = true;
    [SerializeField] float secondsPerTurn = 0.4f;
    [SerializeField] int orderSeed = 0;
    [SerializeField] bool waitForStart = true;

    public int Turn { get; private set; }
    public bool AutoPlay => autoPlay;
    public bool Planned => planned;          // true while showing the preview
    public event Action<int> TurnStarted;
    public event Action<int> TurnEnded;
    public bool Started { get; private set; }
    public bool InSetup => waitForStart && !Started;

    readonly List<Unit> units = new();
    List<Unit> order = new();                // units that planned this turn
    System.Random rng;
    float turnNextTime;
    bool stepRequested;
    bool planned;

    void Awake()
    {
        Instance = this;
        rng = new System.Random(orderSeed);
    }

    public void Register(Unit u)
    {
        if (!units.Contains(u))
        {
            units.Add(u);
        }
    }

    public void Unregister(Unit u)
    {
        units.Remove(u);
    }

    void Update()
    {
        if (waitForStart && !Started)
        {
            return;
        }

        var kb = Keyboard.current;

        if (kb != null)
        {
            if (kb.pKey.wasPressedThisFrame)
            {
                autoPlay = !autoPlay;
            }

            if (kb.spaceKey.wasPressedThisFrame)
            {
                stepRequested = true;
            }
        }

        if (AnyAnimating())
        {
            return;
        }

        // Plan half: runs by itself as soon as movement has finished.
        if (!planned)
        {
            PlanTurn();
            turnNextTime = Time.time + secondsPerTurn;
            return;
        }

        // Act half: Space in step mode, timer in auto mode.
        bool go = autoPlay ? Time.time >= turnNextTime : stepRequested;
        if (!go)
        {
            return;
        }

        stepRequested = false;
        ActTurn();
    }

    public void StartBattle()
    {
        Started = true;
        turnNextTime = Time.time + secondsPerTurn;
    }

    void PlanTurn()
    {
        Turn++;
        TurnStarted?.Invoke(Turn);

        order = new List<Unit>(units);
        Shuffle(order);

        ResolveCombat(order);
        order.RemoveAll(u => u == null || u.IsDead);

        foreach (var u in order)
        {
            u.Think(Turn);
        }

        planned = true;
        stepRequested = false;   // a Space pressed during animation must not skip the preview
    }

    void ActTurn()
    {
        foreach (var u in order)
        {
            if (u != null && !u.IsDead)
            {
                u.Act(Turn);
            }
        }

        planned = false;
        TurnEnded?.Invoke(Turn);
    }

    void ResolveCombat(List<Unit> order)
    {
        foreach (var attacker in order)
        {
            if (attacker.IsDead) continue;   // dead units don't strike

            foreach (var target in order)
            {
                if (target.IsDead || target.Army == attacker.Army) continue;

                if (HexUtils.Distance(attacker.Mover.CurrentCell, target.Mover.CurrentCell) == 1)
                {
                    target.TakeDamage(1);
                }
            }
        }
    }

    bool AnyAnimating()
    {
        foreach (var u in units)
        {
            if (u.Mover.IsAnimating)
            {
                return true;
            }
        }
        return false;
    }

    void Shuffle(List<Unit> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    void OnGUI()
    {
        if (InSetup)
        {
            return;
        }
        
        string phase = planned ? "planned" : "moving";
        GUI.Label(new Rect(10, 10, 500, 22), $"Turn {Turn} ({phase}) | {(autoPlay ? "Auto" : "Step")} (P) | Space = execute");
    }
}