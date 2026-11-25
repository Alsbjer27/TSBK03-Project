using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(FollowCamera))]

public class UnitListGUI : MonoBehaviour
{
    [SerializeField] bool show = true;
    [SerializeField] float width = 200f;

    FollowCamera cam;
    Vector2 scroll;

    void Awake() => cam = GetComponent<FollowCamera>();

    void Update()
    {
        if(Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame)
        {
            show = !show;
        }
    }

    void OnGUI()
        {
            if (!show)
            {
                return;
            }

            var units = FollowCamera.AllUnits();

            if(units.Count == 0)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(Screen.width - width - 10, 10, width, Screen.height * 0.6f), GUI.skin.box);
            GUILayout.Label("Units  (Tab = next, Esc = free, L = hide)");
            scroll = GUILayout.BeginScrollView(scroll);

        Army lastArmy = null;
        foreach (var u in units)
        {
            if (u.Owner != lastArmy)
            {
                lastArmy = u.Owner;
                GUI.color = lastArmy.Color;
                GUILayout.Label($"Army {lastArmy.Id}  ({lastArmy.AliveCount} alive)");
            }

            bool followed = cam.Target == u.transform;
            GUI.color = followed ? Color.yellow : Color.white;

            string label = $"{(followed ? "> " : "")}{u.name}   HP {u.Hp}/{u.MaxHp}";
            if (GUILayout.Button(label))
            {
                cam.Focus(u.transform);
            }
        }

        GUI.color = Color.white;
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
