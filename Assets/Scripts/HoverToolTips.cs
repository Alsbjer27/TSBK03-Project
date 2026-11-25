using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoverToolTips : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    string text;
    float delay;
    Coroutine waiting;

    public void Init(string description, float seconds)
    {
        text = description;
        delay = seconds;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        waiting = StartCoroutine(ShowAfterDelay());
    }

    public void OnPointerExit(PointerEventData e)
    {
        if(waiting != null)
        {
            StopCoroutine(waiting);
        }

        waiting = null;
        ToolTips.Hide();
    }

    void OnDisable() => ToolTips.Hide();

    IEnumerator ShowAfterDelay()
    {
        yield return new WaitForSecondsRealtime(delay);
        ToolTips.Show(text, GetComponentInParent<Canvas>());
        waiting = null;
    }
}