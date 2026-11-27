using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class ArmySummaryPopup : MonoBehaviour
{
    [SerializeField] private TMP_Text player1Text;
    [SerializeField] private TMP_Text player2Text;
    [SerializeField] private Button closeButton;

    // Hook up whatever should happen next (hide the selection screen, start the game...)
    public UnityEvent onClosed;

    private void Awake()
    {
        closeButton.onClick.AddListener(Close);
    }

    public void Show(string player1Message, string player2Message)
    {
        player1Text.text = player1Message;
        player2Text.text = player2Message;
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        onClosed?.Invoke();
    }
}