using TMPro;
using UnityEngine;

public class InteractionUI : MonoBehaviour
{
    [Header("Prompt")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;

    [Header("Legacy Message UI")]
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private TMP_Text messageText;

    private void Awake()
    {
        HidePrompt();
        HideMessage();
    }

    public void ShowPrompt(string text)
    {
        if (promptPanel == null || promptText == null)
        {
            return;
        }

        promptText.text = text;
        promptPanel.SetActive(true);
    }

    public void HidePrompt()
    {
        if (promptPanel == null)
        {
            return;
        }

        promptPanel.SetActive(false);
    }

    public void ShowMessage(string text)
    {
        if (messagePanel == null || messageText == null)
        {
            return;
        }

        messageText.text = text;
        messagePanel.SetActive(true);
    }

    public void HideMessage()
    {
        if (messagePanel == null)
        {
            return;
        }

        messagePanel.SetActive(false);
    }
}