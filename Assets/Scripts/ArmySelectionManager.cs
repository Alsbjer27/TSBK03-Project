using System;
using System.Collections.Generic;
using TMPro;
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

    // Keep this order: 0 = Gear, 1 = Army behaviour, 2 = Army characteristic
    [SerializeField] private Column[] columns;
    [SerializeField] private Army[] armies;              // in pick order: army 1, army 2
    [SerializeField] private GameObject menuRoot;        // the Panel
    [SerializeField] private Button nextButton;          // shows "Next", then "Start" for the last army
    [SerializeField] private TMP_Text nextButtonLabel;
    [SerializeField] private TMP_Text titleText;         // "Pick for Army 1"
    [SerializeField] private ArmySummaryPopup popup;     // NEW: the summary popup

    [Header("Terrain phase")]
    [SerializeField] private HexGrid board;              // leave empty to auto-find
    [SerializeField] private GameObject terrainPanel;    // holds the Reroll + Play buttons (start disabled)
    [SerializeField] private Button rerollButton;
    [SerializeField] private Button playButton;
    [SerializeField] private TMP_Text seedText;

    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(0.6f, 1f, 0.6f);
    [SerializeField] private Color highlightColor = new Color(0.94f, 0.54f, 0.29f);   // orange border
    [SerializeField] private float borderWidth = 4f;
    [SerializeField] private float tooltipDelay = 0.6f;

    private int current;
    private readonly List<string[]> picks = new List<string[]>();   // picks[armyIndex][columnIndex]
    private readonly List<string> messages = new List<string>();    // NEW: welcome message per army

    private void Start()
    {
        foreach (Column column in columns)
        {
            foreach (Button button in column.container.GetComponentsInChildren<Button>())
            {
                if (button == nextButton) continue;
                Column c = column;      // capture for the lambda
                Button b = button;
                SetHighlight(b, false);
                b.onClick.AddListener(() => Select(c, b));

                TMP_Text[] texts = b.GetComponentsInChildren<TMP_Text>();

                if (texts.Length >= 2)
                {
                    texts[1].gameObject.SetActive(false);
                    b.gameObject.AddComponent<HoverToolTips>().Init(texts[1].text, tooltipDelay);
                }
            }
        }

        nextButton.onClick.AddListener(Next);
        popup.onClosed.AddListener(ShowTerrainPhase);   // popup closed -> terrain phase

        if (board == null) board = FindAnyObjectByType<HexGrid>();
        if (terrainPanel != null) terrainPanel.SetActive(false);
        rerollButton.onClick.AddListener(RerollTerrain);
        playButton.onClick.AddListener(StartBattle);   // battle starts on Play
        RefreshUI();
    }

    private void Select(Column column, Button button)
    {
        if (column.selected != null)
            SetHighlight(column.selected, false);

        column.selected = button;
        SetHighlight(button, true);
        RefreshUI();
    }

    private void Next()
    {
        if (!AllPicked()) return;

        string[] names = new string[columns.Length];
        for (int i = 0; i < columns.Length; i++)
            names[i] = columns[i].selected.GetComponentInChildren<TMP_Text>(true).text;

        // NEW: build the text first, so a bad card name doesn't leave things half done
        string message = ArmyTexts.Build(current + 1, names[0], names[1], names[2]);
        if (message == null) return;   // error is already logged in the Console

        picks.Add(names);
        messages.Add(message);
        Debug.Log($"Army {armies[current].Id}: {string.Join(", ", names)}");

        current++;
        if (current < armies.Length)
        {
            ClearSelection();
            RefreshUI();
            return;
        }

        popup.Show(messages[0], messages[1]);   // NEW: was StartBattle();
    }

       private void ShowTerrainPhase()
    {
        if (menuRoot != null) menuRoot.SetActive(false);   // reveal the field
        if (terrainPanel != null) terrainPanel.SetActive(true);
        UpdateSeedText();
    }

    private void RerollTerrain()
    {
        board.Generate(UnityEngine.Random.Range(0, 1000000));
        UpdateSeedText();
    }

    private void UpdateSeedText()
    {
        if (seedText != null)
            seedText.text = $"Seed: {board.Seed}";
    }

    private void StartBattle()
    {
        if (menuRoot != null) menuRoot.SetActive(false);
        if (terrainPanel != null) terrainPanel.SetActive(false);

        for (int i = 0; i < armies.Length; i++)
        {
            armies[i].Configure(picks[i][0], picks[i][1], picks[i][2]);
            armies[i].Spawn();
        }

        TurnManager.Instance.StartBattle();
    }

    private bool AllPicked()
    {
        foreach (Column column in columns)
            if (column.selected == null) return false;
        return true;
    }

    private void ClearSelection()
    {
        foreach (Column column in columns)
        {
            if (column.selected != null) SetHighlight(column.selected, false);
            column.selected = null;
        }
    }

    private void RefreshUI()
    {
        nextButton.interactable = AllPicked();
        bool last = current >= armies.Length - 1;

        if (nextButtonLabel != null)
        {
            nextButtonLabel.text = last ? "Done" : "Next";
        }

        if (titleText != null)
        {
            titleText.text = $"<size=45%><color=#A3A9B5>STEP {current + 1} OF {armies.Length}</color></size>\n" + $"Set up Army {current + 1}";
        }
    }

    // Selected card: slightly lighter background + orange border
    private void SetHighlight(Button button, bool on)
    {
        SetColor(button, on ? selectedColor : normalColor);

        Outline outline = button.GetComponent<Outline>();
        if (outline == null)
        {
            outline = button.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(borderWidth, -borderWidth);
        }
        outline.effectColor = highlightColor;
        outline.enabled = on;
    }

    private void SetColor(Button button, Color color)
    {
        if (button.targetGraphic != null)
            button.targetGraphic.color = color;
    }
}