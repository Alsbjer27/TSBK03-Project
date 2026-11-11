using System;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class TurnManager : MonoBehaviour
{
   public static TurnManager Instance { get; private set; }

   [SerializeField] bool autoPlay =  true;
   [SerializeField] float secondsPerTurn = 0.4f;
   [SerializeField] int orderSeed = 0;

   public int Turn { get; private set; }
   public bool AutoPlay => autoPlay;
   public event Action<int> TurnStarted;
   public event Action<int> TurnEnded;

   readonly List<Unit> units = new();
   System.Random rng;
   float turnNextTime;
   bool stepRequested;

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

    // Update is called once per frame
    void Update()
    {
        var kb = Keyboard.current;
        
        if(kb != null)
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

        bool go = autoPlay ? Time.time >= turnNextTime : stepRequested;
        if (!go)
        {
            return;
        }

        stepRequested = false;
        turnNextTime = Time.time + secondsPerTurn;
        RunTurn();
    }

    public void RunTurn()
    {
        Turn++;
        TurnStarted?.Invoke(Turn);

        var order = new List<Unit>(units);
        Shuffle(order);

        foreach(var u in order)
        {
            u.Think(Turn);
        }

        foreach(var u in order)
        {
            u.Act(Turn);
        }

        TurnEnded?.Invoke(Turn);
    }

    bool AnyAnimating()
    {
        foreach(var u in units)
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
        for(int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i+1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    void OnGUI()
    {
        GUI.Label(new Rect(10,10,400,22), $"Turn {Turn} | {(autoPlay ? "Auto" : "Step")} (P) | Space = next turn");
    }
}
