using System.Linq;
using UnityEngine;

[RequireComponent(typeof(HexMover))]
public class AI_MOVEMENT : MonoBehaviour
{
    [SerializeField] HexGrid board;
    [SerializeField] float thinkDelay = 0.5f;

    HexMover mover;
    float nextThinkTime;

    void Start()
    {
        mover = GetComponent<HexMover>();
        if (board == null) board = FindAnyObjectByType<HexGrid>();
    }

    void Update()
    {
        if (mover.IsMoving || mover.CurrentPath.Count > 0 || Time.time < nextThinkTime) return;
        nextThinkTime = Time.time + thinkDelay;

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

            if (mover.MoveTo(g))
            {
                return;
            }
        }
    }
}