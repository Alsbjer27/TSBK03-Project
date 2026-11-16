using UnityEngine;

[RequireComponent(typeof(Unit))]
public class HealthBar : MonoBehaviour
{
    [SerializeField] float width = 0.8f;
    [SerializeField] float height = 0.12f;
    [SerializeField] float padding = 0.015f;
    [SerializeField] float heightAboveHead = 0.3f;

    Unit unit;
    Transform root;
    Transform fill;
    SpriteRenderer fillRenderer;
    float headOffset;
    Camera cam;

    static Sprite whiteSprite;

    // 1x1 white sprite with a left-middle pivot, so scaling X makes the bar shrink from the right
    static Sprite GetSprite()
    {
        if (whiteSprite == null)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
        }
        return whiteSprite;
    }

    void Start()
    {
        unit = GetComponent<Unit>();
        cam = Camera.main;

        // Find the top of the unit's model (measured before the bar exists)
        var renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            headOffset = b.max.y - transform.position.y;
        }
        headOffset += heightAboveHead;

        // The bar is NOT a child of the unit, so it doesn't inherit the unit's rotation/scale
        // and isn't affected by Army.Tint()
        root = new GameObject($"{name}_HealthBar").transform;

        var bg = MakeSprite("Background", Color.black, 0);
        bg.localPosition = new Vector3(-width / 2f, 0f, 0f);
        bg.localScale = new Vector3(width, height, 1f);

        var fillGO = MakeSprite("Fill", Color.green, 1);
        fill = fillGO;
        fillRenderer = fill.GetComponent<SpriteRenderer>();
        fill.localPosition = new Vector3(-width / 2f + padding, 0f, 0f);
    }

    Transform MakeSprite(string spriteName, Color color, int order)
    {
        var go = new GameObject(spriteName);
        go.transform.SetParent(root, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSprite();
        sr.color = color;
        sr.sortingOrder = order;
        return go.transform;
    }

    void LateUpdate()
    {
        if (root == null || unit == null) return;

        if (cam == null) cam = Camera.main;

        root.position = transform.position + Vector3.up * headOffset;
        if (cam != null) root.rotation = cam.transform.rotation;   // always face the camera

        float frac = Mathf.Clamp01(unit.Hp / (float)unit.MaxHp);
        fill.localScale = new Vector3(Mathf.Max(0f, (width - padding * 2f) * frac), height - padding * 2f, 1f);
        fillRenderer.color = Color.Lerp(Color.red, Color.green, frac);
    }

    void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }
}