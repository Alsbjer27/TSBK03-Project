using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ArmySelectionManager : MonoBehaviour
{
    [Serializable]
    public class Column
    {
        public string label;          // e.g. "Gear"
        public Transform container;   // the Gear / Army behaviour / Army characteristic object
        [HideInInspector] public Button selected;
    }

    [SerializeField] private Column[] columns;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(0.6f, 1f, 0.6f);

    private void Start()
    {
        foreach (Column column in columns)
        {
            foreach (Button button in column.container.GetComponentsInChildren<Button>())
            {
                Column c = column;      // capture for the lambda
                Button b = button;
                SetColor(b, normalColor);
                b.onClick.AddListener(() => Select(c, b));
            }
        }
    }

    private void Select(Column column, Button button)
    {
        if (column.selected != null)
            SetColor(column.selected, normalColor);

        column.selected = button;
        SetColor(button, selectedColor);

        LogSelection();
    }

    private void LogSelection()
    {
        List<string> names = new List<string>();
        foreach (Column column in columns)
            if (column.selected != null)
                names.Add(column.selected.name);

        if (names.Count == columns.Length)
            Debug.Log($"You have selected {string.Join(", ", names.GetRange(0, names.Count - 1))} and {names[names.Count - 1]}");
        else
            Debug.Log($"Selected so far: {string.Join(", ", names)}");
    }

    private void SetColor(Button button, Color color)
    {
        if (button.targetGraphic != null)
            button.targetGraphic.color = color;
    }
}