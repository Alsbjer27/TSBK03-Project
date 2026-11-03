using System;
using Unity.VisualScripting;
using UnityEngine;

public class HexUtils : MonoBehaviour
{
    static readonly Vector3Int[] EvenRowNeighbours =
    {
        new(1,0,0), new(-1,0,0), new(0,1,0), new(-1,1,0), new(1,-1, 0), new(0,-1,0)
    };

    static readonly Vector3Int[] OddRowNeighbours =
    {
        new(1,0,0), new(-1,0,0), new(1,1,1), new(0,1,0), new(1,-1,0), new(-1,-1,0)
    };

    public static Vector3Int[] GetNeighbourOffsets(Vector3Int cell) => (cell.y & 1) == 0 ? EvenRowNeighbours : OddRowNeighbours;
    public static Vector3Int[] GetNeighbours(Vector3Int cell)
    {
        var offsets = GetNeighbourOffsets(cell);
        var result = new Vector3Int[6];

        for(int i = 0; i < 6; i++)
        {
            result[i] = cell + offsets[i];
        }

        return result;
    } 

    public static bool AreNeighbours(Vector3Int a, Vector3Int b)
    {
        foreach(var offset in GetNeighbourOffsets(a))
        {
            if(a + offset == b)
            {
                return true;
            }
        }
    
        return false;
    }

    public static Vector3Int OffsetToCube(Vector3Int cell)
    {
        int q = cell.x -(cell.y - (cell.y & 1))/ 2;
        int r = cell.y;

        return new Vector3Int(q, r, -q-r);
    }

    public static int Distance(Vector3Int a, Vector3Int b)
    {
        Vector3Int ca = OffsetToCube(a);
        Vector3Int cb = OffsetToCube(b);

        return (Math.Abs(ca.x - cb.x) + Mathf.Abs(ca.y - cb.y) + Mathf.Abs(ca.z - cb.z)) / 2;
    }
}
