using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Draws, for every unit, a line over the hexes it will walk on the next Space,
// and a ring on the hex its next action is heading to. Coloured by goal. V toggles.
public class IntentLines : MonoBehaviour
{
    [SerializeField] bool show = true;
    [SerializeField] float width = 0.08f;
    [SerializeField] float ringRadius = 0.45f;
    [SerializeField] float lift = 0.08f;   // height above the hex surface
    [SerializeField] float beamHeight = 4f;

    [SerializeField] float beamWidth = 0.3f;

    HexGrid board;
    Material mat;
    readonly Dictionary<Unit, (LineRenderer path, LineRenderer ring)> lines = new();

    FollowCamera cam;

    void Awake()
    {
        board = FindAnyObjectByType<HexGrid>();
        mat = new Material(Shader.Find("Sprites/Default"));
        cam = GetComponent<FollowCamera>();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
        {
            show = !show;
        }
    }

    void LateUpdate()
    {
        // Only during the preview (after planning, before Space).
        bool visible = show && TurnManager.Instance != null && TurnManager.Instance.Planned;

        var alive = new HashSet<Unit>(FollowCamera.AllUnits());

        foreach (var u in alive)
        {
            if (!lines.TryGetValue(u, out var l))
            {
                l = (MakeLine(u.name + "_path"), MakeLine(u.name + "_ring"));
                l.ring.loop = true;
                lines[u] = l;
            }
            Draw(u, l.path, l.ring, visible);
        }

        // Remove lines of units that died.
        var gone = new List<Unit>();
        foreach (var kv in lines)
        {
            if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
        }
        foreach (var u in gone)
        {
            Destroy(lines[u].path.gameObject);
            Destroy(lines[u].ring.gameObject);
            lines.Remove(u);
        }
    }

        void Draw(Unit u, LineRenderer path, LineRenderer ring, bool visible)
    {
        var brain = u.GetComponent<GoapBrain>();
        if (!visible || brain == null || brain.CurrentGoal == null)
        {
            path.enabled = false;
            ring.enabled = false;
            return;
        }

        Color c = BrainPanelGUI.GoalColor(brain.CurrentGoal.Name);
        path.startColor = path.endColor = c;
        ring.startColor = ring.endColor = c;

        // The whole planned path (recomputed by A* every turn).
        var pts = new List<Vector3> { Surface(u.Mover.CurrentCell) };
        foreach (var cell in u.Mover.CurrentPath)
        {
            pts.Add(Surface(cell));
        }

        path.positionCount = pts.Count;
        path.SetPositions(pts.ToArray());
        path.enabled = pts.Count > 1;

        // Ring only for the unit the camera follows.
        bool followed = cam != null && cam.Target == u.transform;
        if (!followed)
        {
            ring.enabled = false;
            return;
        }

        var next = brain.CurrentPlan != null && brain.CurrentPlan.Count > 0 ? brain.CurrentPlan[0] : null;
        Vector3Int target = next?.Target ?? u.Mover.CurrentCell;
        Vector3 centre = Surface(target);

        ring.loop = false;
        ring.widthMultiplier = beamWidth;
        ring.positionCount = 2;
        ring.SetPosition(0, centre);
        ring.SetPosition(1, centre + Vector3.up * beamHeight);
        ring.startColor = c;
        ring.endColor = new Color(c.r, c.g, c.b, 0f);
        ring.enabled = true;
    }

    Vector3 Surface(Vector3Int cell) => board.CellToSurface(cell) + Vector3.up * lift;

    LineRenderer MakeLine(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);

        var lr = go.AddComponent<LineRenderer>();
        lr.material = mat;
        lr.widthMultiplier = width;
        lr.useWorldSpace = true;
        lr.numCornerVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.enabled = false;
        return lr;
    }
}