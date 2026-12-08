using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class Squad 
{
    public readonly List<Unit> Members = new();
    public Vector3Int? AnchorGoal;

    public Vector3Int Centre()
    {
        Vector2 sum = Vector2.zero;
        int n = 0;

        foreach(var m in Members)
        {
            if(m == null || m.IsDead)
            {
                continue;
            } 

            sum += new Vector2(m.Mover.CurrentCell.x, m.Mover.CurrentCell.y);
            n++;
        }

        if(n == 0)
        {
            return Vector3Int.zero;
        }

        var avg = new Vector3Int(Mathf.RoundToInt(sum.x / n), Mathf.RoundToInt(sum.y / n), 0);
        Vector3Int best = avg;
        int bestD = int.MaxValue;

        foreach(var m in Members)
        {
            if(m == null || m.IsDead)
            {
                continue;
            }

            int d = HexUtils.Distance(m.Mover.CurrentCell, avg);

            if(d < bestD)
            {
                bestD = d;
                best = m.Mover.CurrentCell;
            }
        }
        return best;
    }
}
