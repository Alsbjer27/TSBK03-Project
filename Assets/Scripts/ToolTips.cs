using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ToolTips : MonoBehaviour
{
    static ToolTips instance;

    RectTransform rect;
    TextMeshProUGUI label;

    public static void Show(string text, Canvas canvas)
    {
        if(instance == null)
        {
            instance = Create(canvas.rootCanvas);
        }

        instance.label.text = text;
        instance.transform.SetAsLastSibling();
        instance.gameObject.SetActive(true);
        instance.Follow();
    }

    void Update() => Follow();

    public void Follow()
    {
        if(Mouse.current == null)
        {
            return;
        }

        Vector2 mouse = Mouse.current.position.ReadValue();

        rect.pivot = new Vector2(mouse.x > Screen.width * 0.6f ? 1f : 0f, 1f);
        rect.position = mouse + new Vector2(rect.pivot.x == 0f ? 20f : -20f, -20f);
    }

    public static void Hide()
    {
        if(instance != null)
        {
            instance.gameObject.SetActive(false);
        }
    }

    static ToolTips Create(Canvas canvas)
    {
        var go = new GameObject("Tooltip", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);

        var bg = (Image)go.AddComponent(typeof(Image));
        bg.color = new Color32(0x26, 0x2A, 0x33, 0xF5);
        bg.raycastTarget = false;

        var layout = go.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 14, 14);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = go.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var label = textGo.AddComponent<TextMeshProUGUI>();
        label.fontSize = 26;
        label.color = new Color32(0xED, 0xEF, 0xF2, 0xFF);
        label.raycastTarget = false;
        textGo.AddComponent<LayoutElement>().preferredWidth = 480;  

        var t = go.AddComponent<ToolTips>();
        t.rect = (RectTransform)go.transform;
        t.label = label;
        go.SetActive(false);
        return t;
    }
}
