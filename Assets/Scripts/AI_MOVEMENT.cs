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

        var cells = board.Cells.Where(c => c != mover.CurrentCell && !board.IsOccupied(c)).ToList();
        if (cells.Count == 0) return;

        for (int i = 0; i < 5; i++)
        {
            if (mover.MoveTo(cells[Random.Range(0, cells.Count)])) return;
        }
    }
}
