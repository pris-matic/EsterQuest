using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PurificationSamplePresenter2D : MonoBehaviour, IPurificationSamplePresenter
{
    public int VisibleStreamLabels { get; private set; }
    [SerializeField] private PurificationBenchPanel2D panel;
    private readonly List<GameObject> movingSymbols = new List<GameObject>();
    private Action pendingShown;
    private Coroutine motion;

    public void Configure(PurificationBenchPanel2D closeUp) { panel = closeUp; }

    public void ShowStep(PurificationStep step, Action onShown)
    {
        if (step == null) throw new ArgumentNullException(nameof(step));
        if (motion != null) StopCoroutine(motion);
        ClearSymbols();
        pendingShown = onShown;
        VisibleStreamLabels = step.StreamsAfterStep.Count;
        panel?.RenderStep(step);
        if (!Application.isPlaying || panel == null || !panel.IsOpen)
        {
            FinishStep();
            return;
        }
        motion = StartCoroutine(AnimateStreams(step));
        GameAudioController.PlayCue(GameAudioController.Cue.PurificationStreams);
    }

    public void RenderCompleted(PurificationChainResult result)
    {
        ClearSymbols();
        VisibleStreamLabels = result?.Streams.Count ?? 0;
        panel?.RenderResult(result);
    }

    public void ResetView()
    {
        if (motion != null) StopCoroutine(motion);
        motion = null;
        pendingShown = null;
        VisibleStreamLabels = 0;
        ClearSymbols();
        panel?.ResetDisplay();
    }

    private IEnumerator AnimateStreams(PurificationStep step)
    {
        var canvas = panel.GetComponentInChildren<Canvas>(true);
        if (canvas == null) { FinishStep(); yield break; }
        var transforms = new List<RectTransform>();
        int count = Mathf.Min(3, step.StreamsAfterStep.Count);
        for (int i = 0; i < count; i++)
        {
            var stream = step.StreamsAfterStep[i];
            var obj = new GameObject("MovingStream_" + stream.Outlet,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(canvas.transform, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(110, 28);
            rect.anchoredPosition = new Vector2(0, 68);
            obj.GetComponent<Image>().color = stream.Phase == PurificationPhase.Aqueous
                ? new Color32(66, 148, 184, 245) : stream.Phase == PurificationPhase.Organic
                    ? new Color32(169, 122, 67, 245) : new Color32(185, 177, 112, 245);
            var labelObject = new GameObject("StreamName", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(obj.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = stream.Outlet.ToString();
            label.fontSize = 16;
            label.alignment = TextAlignmentOptions.Center;
            PurificationBenchPanel2D.StyleBenchLabel(label);
            movingSymbols.Add(obj);
            transforms.Add(rect);
        }
        float elapsed = 0f;
        const float duration = 0.48f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            for (int i = 0; i < transforms.Count; i++)
                transforms[i].anchoredPosition = Vector2.Lerp(new Vector2(0, 68),
                    new Vector2(-202 + i * 202, -10), t);
            yield return null;
        }
        ClearSymbols();
        FinishStep();
    }

    private void FinishStep()
    {
        motion = null;
        var callback = pendingShown;
        pendingShown = null;
        callback?.Invoke();
    }

    private void ClearSymbols()
    {
        foreach (var obj in movingSymbols)
        {
            if (obj == null) continue;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
        movingSymbols.Clear();
    }

    private void OnDisable()
    {
        if (motion != null) StopCoroutine(motion);
        ClearSymbols();
        FinishStep();
    }
}
