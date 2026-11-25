using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class FollowCamera : MonoBehaviour
{
    [SerializeField] float distance = 12f;
    [SerializeField] float minDistance = 3f;
    [SerializeField] float maxDistance = 40f;
    [SerializeField] float rotateSpeed = 0.25f;   // degrees per pixel of mouse movement
    [SerializeField] float followSmooth = 6f;     // higher = snappier glide to the unit
    [SerializeField] float lookHeight = 0.5f;     // look a bit above the unit's feet
    [SerializeField] float minPitch = 10f;
    [SerializeField] float maxPitch = 85f;

    Transform target;
    Vector3 focus;
    float yaw;
    float pitch;

    bool following;      // true while we want a unit (false after Esc)
    Army followedArmy;   // army of the unit we follow, to pick a teammate when it dies

    public Transform Target => target;

    void Start()
    {
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    // Called from the unit list and Tab
    public void Focus(Transform t)
    {
        if (target == null)
        {
            // start the glide from what the camera is looking at right now
            focus = transform.position + transform.forward * distance;
        }
        target = t;
        following = true;
        followedArmy = t.TryGetComponent<Unit>(out var u) ? u.Owner : null;
    }

    public void Clear()
    {
        target = null;
        following = false;
    }

    void LateUpdate()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.tabKey.wasPressedThisFrame) FocusNext();
            if (kb.escapeKey.wasPressedThisFrame) Clear();
        }

        // the unit we followed was destroyed: pick a new one
        if (target == null && following) FocusReplacement();

        if (target == null) return;   // no unit picked: leave the camera alone

        var mouse = Mouse.current;
        if (mouse != null)
        {
            // hold right mouse button and drag to orbit
            if (mouse.rightButton.isPressed)
            {
                Vector2 d = mouse.delta.ReadValue();
                yaw += d.x * rotateSpeed;
                pitch = Mathf.Clamp(pitch - d.y * rotateSpeed, minPitch, maxPitch);
            }

            // scroll wheel to zoom
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll > 0f) distance *= 0.9f;
            if (scroll < 0f) distance *= 1.1f;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }

        Vector3 wanted = target.position + Vector3.up * lookHeight;
        focus = Vector3.Lerp(focus, wanted, 1f - Mathf.Exp(-followSmooth * Time.deltaTime));

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = rot;
        transform.position = focus - rot * Vector3.forward * distance;
    }

    // Teammate first, otherwise anyone still alive, otherwise stop following
    void FocusReplacement()
    {
        var all = AllUnits();
        if (all.Count == 0)
        {
            following = false;
            return;
        }

        Unit pick = all.Find(u => u.Owner == followedArmy);
        if (pick == null) pick = all[0];
        Focus(pick.transform);
    }

    // Tab: jump to the next unit (army 0 first, then army 1)
    public void FocusNext()
    {
        var all = AllUnits();
        if (all.Count == 0) return;

        int i = target == null ? -1 : all.FindIndex(u => u.transform == target);
        Focus(all[(i + 1) % all.Count].transform);
    }

    public static List<Unit> AllUnits()
    {
        var armies = new List<Army>(FindObjectsByType<Army>());
        armies.Sort((a, b) => a.Id.CompareTo(b.Id));

        var result = new List<Unit>();
        foreach (var a in armies)
            foreach (var u in a.Units)
                if (u != null && !u.IsDead) result.Add(u);
        return result;
    }
}