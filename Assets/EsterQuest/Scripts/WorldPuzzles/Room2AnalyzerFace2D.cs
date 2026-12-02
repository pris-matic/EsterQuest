using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>One swappable readout inside a persistent Room 2 analyzer frame.</summary>
public sealed class Room2AnalyzerFace2D : MonoBehaviour
{
    private static readonly Color32 SubmittedFill = new Color32(57, 62, 71, 255);
    private static readonly Color32 AcceptedFill = new Color32(38, 66, 44, 255);
    private static readonly Color32 RejectedFill = new Color32(100, 4, 30, 255);
    private static Sprite fillPixel;

    [Serializable]
    public sealed class CardEntry
    {
        public string sampleId;
        public Sprite graySprite;
        public Sprite greenSprite;
        public Sprite redSprite;
    }

    [SerializeField] private SpriteRenderer frameRenderer;
    [SerializeField] private SpriteRenderer contentRenderer;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Sprite frameSprite;
    [SerializeField] private Sprite nameSprite;
    [SerializeField] private Sprite neutralSprite;
    [SerializeField] private CardEntry[] cards = Array.Empty<CardEntry>();
    [SerializeField] private float wrongResultSeconds = 5f;

    private Coroutine resetRoutine;
    private uint revision;
    private SpriteRenderer screenFill;

    private void Awake()
    {
        if (frameRenderer != null && contentRenderer != null &&
            frameSprite != null && nameSprite != null)
            ShowName();
    }

    private void OnDisable() => CancelReset();
    private void OnDestroy() => CancelReset();

    public void ShowName()
    {
        CancelReset();
        SetContent(nameSprite, Color.white, string.Empty);
    }

    public void ShowSubmitted(string sampleId, string sampleDisplayName)
    {
        CancelReset();
        Sprite gray = Find(sampleId)?.graySprite;
        SetContent(gray != null ? gray : neutralSprite,
            gray != null ? Color.white : new Color(0.88f, 0.89f, 0.88f, 1f),
            gray != null ? string.Empty : sampleDisplayName, SubmittedFill);
    }

    public void ShowAccepted(string sampleId)
    {
        CancelReset();
        Sprite green = Find(sampleId)?.greenSprite;
        SetContent(green != null ? green : neutralSprite,
            green != null ? Color.white : new Color(0.31f, 0.76f, 0.38f, 1f),
            green != null ? string.Empty : "MATCH", AcceptedFill);
    }

    public void ShowRejected(string sampleId, string sampleDisplayName)
    {
        CancelReset();
        CardEntry card = Find(sampleId);
        Sprite red = card?.redSprite;
        Sprite gray = card?.graySprite;
        if (red != null)
            SetContent(red, Color.white, string.Empty, RejectedFill);
        else if (gray != null)
            SetContent(gray, new Color(1f, 0.30f, 0.30f, 1f), string.Empty, RejectedFill);
        else
            SetContent(neutralSprite, new Color(0.8f, 0.23f, 0.23f, 1f),
                string.IsNullOrWhiteSpace(sampleDisplayName)
                    ? "RECHECK" : sampleDisplayName, RejectedFill);
    }

    public void PresentAnalysis(string sampleId, string sampleDisplayName,
        bool accepted)
    {
        if (accepted)
            ShowAccepted(sampleId);
        else
        {
            ShowRejected(sampleId, sampleDisplayName);
            RestoreNameAfter(wrongResultSeconds);
        }
    }

    public void RestoreNameAfter(float seconds)
    {
        if (!Application.isPlaying || !isActiveAndEnabled)
            return;
        CancelReset();
        uint scheduledRevision = revision;
        resetRoutine = StartCoroutine(RestoreAfter(seconds, scheduledRevision));
    }

    private IEnumerator RestoreAfter(float seconds, uint scheduledRevision)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (scheduledRevision == revision)
            ShowName();
    }

    private CardEntry Find(string sampleId)
    {
        if (cards == null) return null;
        foreach (CardEntry card in cards)
            if (card != null && card.sampleId == sampleId)
                return card;
        return null;
    }

    private void CancelReset()
    {
        revision++;
        if (resetRoutine == null) return;
        StopCoroutine(resetRoutine);
        resetRoutine = null;
    }

    private void SetContent(Sprite sprite, Color tint, string message, Color? fill = null)
    {
        if (frameRenderer != null && frameSprite != null)
        {
            frameRenderer.sprite = frameSprite;
            frameRenderer.color = Color.white;
        }

        if (contentRenderer != null)
        {
            if (fill.HasValue) SetScreenFill(fill.Value);
            else if (screenFill != null) screenFill.enabled = false;

            contentRenderer.sprite = sprite;
            contentRenderer.color = tint;
            Vector3 position = contentRenderer.transform.localPosition;
            position.y = fill.HasValue && frameSprite != null ? 2f / frameSprite.pixelsPerUnit : 0f;
            contentRenderer.transform.localPosition = position;
            if (sprite != null)
            {
                float fit = fill.HasValue
                    ? Mathf.Min(64f / sprite.rect.width, 48f / sprite.rect.height)
                    : Mathf.Min(66f / sprite.rect.width, 50f / sprite.rect.height);
                contentRenderer.transform.localScale =
                    new Vector3(fit, fit, 1f);
            }
        }

        if (statusText != null)
            statusText.text = message ?? string.Empty;
    }

    private void SetScreenFill(Color color)
    {
        if (frameSprite == null) return;
        if (screenFill == null)
        {
            if (fillPixel == null)
                fillPixel = Sprite.Create(Texture2D.whiteTexture,
                    new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            var panel = new GameObject("Screen fill");
            panel.transform.SetParent(contentRenderer.transform.parent, false);
            panel.transform.localPosition = new Vector3(0f, 2f / frameSprite.pixelsPerUnit,
                contentRenderer.transform.localPosition.z + 0.01f);
            panel.transform.localScale = new Vector3(64f / frameSprite.pixelsPerUnit,
                48f / frameSprite.pixelsPerUnit, 1f);
            screenFill = panel.AddComponent<SpriteRenderer>();
            screenFill.sprite = fillPixel;
            screenFill.sharedMaterial = contentRenderer.sharedMaterial;
            screenFill.sortingLayerID = contentRenderer.sortingLayerID;
            screenFill.sortingOrder = contentRenderer.sortingOrder - 1;
        }
        screenFill.color = color;
        screenFill.enabled = true;
    }
}
