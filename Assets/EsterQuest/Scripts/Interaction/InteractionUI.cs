using TMPro;
using UnityEngine;

public class InteractionUI : MonoBehaviour
{
    [Header("Prompt")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;

    [Header("Message")]
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private TMP_Text messageText;

    private void Awake()
    {
        HidePrompt();
        HideMessage();
    }

    public void ShowPrompt(string text)
    {
        promptPanel.SetActive(true);
        promptText.text = text;
    }

    public void HidePrompt()
    {
        promptPanel.SetActive(false);
    }

    public void ShowMessage(string text)
    {
        messagePanel.SetActive(true);
        messageText.text = text;
    }

    public void HideMessage()
    {
        messagePanel.SetActive(false);
    }
}