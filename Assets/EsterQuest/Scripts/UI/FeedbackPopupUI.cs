using System.Collections;
using TMPro;
using UnityEngine;

public class FeedbackPopupUI : MonoBehaviour
{
    public static FeedbackPopupUI Instance { get; private set; }

    public enum FeedbackType
    {
        Success,
        Failure,
        Info
    }

    [SerializeField] private GameObject popupPanel;
    [SerializeField] private TMP_Text feedbackText;

    [SerializeField] private float displayDuration = 2f;

    [Header("Text Colors")]
    [SerializeField] private Color successColor = new Color(0.35f, 1f, 0.45f, 1f);
    [SerializeField] private Color failureColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private Color infoColor = new Color(0.4f, 0.75f, 1f, 1f);

    private Coroutine hideRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void ShowFeedback(string message, FeedbackType type)
    {
        if (popupPanel == null || feedbackText == null)
        {
            Debug.LogWarning("FeedbackPopupUI references are missing.");
            return;
        }

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
        }

        feedbackText.text = message;

        switch (type)
        {
            case FeedbackType.Success:
                feedbackText.color = successColor;
                break;

            case FeedbackType.Failure:
                feedbackText.color = failureColor;
                break;

            case FeedbackType.Info:
                feedbackText.color = infoColor;
                break;
        }

        popupPanel.SetActive(true);
        if (type == FeedbackType.Success)
            GameAudioController.PlayCue(GameAudioController.Cue.GentleSuccess);
        else if (type == FeedbackType.Failure)
            GameAudioController.PlayCue(GameAudioController.Cue.GentleIncorrect);
        hideRoutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);

        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }

        hideRoutine = null;
    }

    public void ShowSuccess(string message)
    {
        ShowFeedback(message, FeedbackType.Success);
    }

    public void ShowFailure(string message)
    {
        ShowFeedback(message, FeedbackType.Failure);
    }

    public void ShowInfo(string message)
    {
        ShowFeedback(message, FeedbackType.Info);
    }
}
