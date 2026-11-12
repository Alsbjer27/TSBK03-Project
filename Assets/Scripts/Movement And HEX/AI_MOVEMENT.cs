using System.Linq;
using UnityEngine;

[RequireComponent(typeof(HexMover))]
public class AI_MOVEMENT : MonoBehaviour, IUnitBrain
{
    [SerializeField] HexGrid board;
    HexMover mover;
    float nextThinkTime;

    void Awake()
    {
        mover = GetComponent<HexMover>();
        if(board == null)
        {
            board = FindAnyObjectByType<HexGrid>();
        }
    }

    public void Think(int turn)
    {
        if (mover.HasPath)
        {
            return;
        }

        var target = board.TargetCell;
        int myDist = HexUtils.Distance(mover.CurrentCell, target);

        if(myDist == 0)
        {
            return;
        }

        var goals = board.Cells.Where(c => c == target || !board.IsOccupied(c)).OrderBy(c => HexUtils.Distance(c, target)).Take(8);

        foreach(var g in goals)
        {
            if(HexUtils.Distance(g, target) >= myDist)
            {
                break;
            }

            if (mover.SetGoal(g))
            {
                return;
            }
        }
    }
}