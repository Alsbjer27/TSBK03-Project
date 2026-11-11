using UnityEngine;

public interface IUnitBrain
{
    void Think(int turn);
}

[RequireComponent(typeof(HexMover))]
public class Unit : MonoBehaviour
{
    [SerializeField] int army;
    public int Army => army;
    public HexMover Mover { get; private set; }

    IUnitBrain brain;

    void Awake()
    {
        Mover = GetComponent<HexMover>();
        brain = GetComponent<IUnitBrain>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        TurnManager.Instance.Register(this);
    }

    void OnDestroy()
    {
        if(TurnManager.Instance != null)
        {
            TurnManager.Instance.Unregister(this);
        }
    }

    public void Think(int turn) => brain?.Think(turn);
    public void Act(int turn) => Mover.TakeTurn();
}
