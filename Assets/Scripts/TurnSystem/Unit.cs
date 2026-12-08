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
    public Army Owner { get; private set; }

    //to get the health bar to work, we need to add a reference to the health bar script
    public int MaxHp => maxHp;

    IUnitBrain brain;

    void Awake()
    {
        Mover = GetComponent<HexMover>();
        brain = GetComponent<IUnitBrain>();

        //making the health bar work by adding the health bar script to the unit if it doesn't already have one
        Hp = maxHp;
        if (!TryGetComponent<HealthBar>(out _)) gameObject.AddComponent<HealthBar>();
    }

    public void Init(Army owner)
    {
        Owner = owner;
        army = owner.Id;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        TurnManager.Instance.Register(this);
        board = FindAnyObjectByType<HexGrid>();
        Air = MaxAir;
    }

    // new code to used in the fighting mechanism
    [Header("Combat")]
    [SerializeField] int maxHp = 10;
    public int Hp { get; private set; }
    public bool IsDead => Hp <= 0;

    public int Air { get; private set; }
    public int MaxAir => Mover.Attributes != null ? Mover.Attributes.maxAir : 0;
    public bool NeedsWater => Mover.Attributes != null && Mover.Attributes.needsWater;
    HexGrid board;

    public void TakeDamage(int amount)
    {
        if (IsDead) return;

        Hp -= amount;
        if (Hp > 0) return;

        // Free the hex and update the lists now, since Destroy() only takes effect at the end of the frame
        Mover.ReleaseCell();
        if (TurnManager.Instance != null) TurnManager.Instance.Unregister(this);
        if (Owner != null) Owner.Remove(this);   // fires Army.Defeated when the last unit dies
        Destroy(gameObject);
    }
    void OnDestroy()
    {
        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.Unregister(this);
        }

        if (Owner != null)
        {
            Owner.Remove(this);
        }
    }

    public void Think(int turn) => brain?.Think(turn);
        public void Act(int turn)
    {
        Mover.TakeTurn();
        TickAir();
    }

    void TickAir()
    {
        if (!NeedsWater || IsDead || board == null) return;

        if (board.GetTerrain(Mover.CurrentCell) == TerrainType.Water)
        {
            Air = MaxAir;
            return;
        }

        if (Air > 0)
        {
            Air--;
            return;
        }

        TakeDamage(Mover.Attributes.suffocationDamage);
    }
}