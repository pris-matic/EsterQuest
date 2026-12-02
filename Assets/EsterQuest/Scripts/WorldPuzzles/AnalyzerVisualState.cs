using UnityEngine;

public class AnalyzerVisualState : MonoBehaviour
{
    [Header("Visual References")]
    [Tooltip("The main SpriteRenderer for the analyzer visual.")]
    [SerializeField] private SpriteRenderer analyzerRenderer;

    [SerializeField] private Sprite inactiveSprite;
    [SerializeField] private Sprite activeSprite;

    [Tooltip("Optional extra indicator object, such as a green light.")]
    [SerializeField] private GameObject activeIndicator;

    [Header("Colors")]
    [SerializeField]
    private Color inactiveColor =
        new Color(0.35f, 0.45f, 0.60f, 1f);

    [SerializeField]
    private Color activeColor =
        new Color(0.35f, 1f, 0.45f, 1f);

    private void Awake()
    {
        SetInactiveVisual();
    }

    public void ActivateSolvedVisual(string unusedMessage)
    {
        SetActiveVisual();
    }

    public void SetActiveVisual() => SetVisual(active: true);

    public void SetInactiveVisual() => SetVisual(active: false);

    private void SetVisual(bool active)
    {
        if (analyzerRenderer != null)
        {
            if (inactiveSprite != null && activeSprite != null)
            {
                analyzerRenderer.sprite = active ? activeSprite : inactiveSprite;
                analyzerRenderer.color = Color.white;
            }
            else
            {
                analyzerRenderer.color = active ? activeColor : inactiveColor;
            }
        }

        if (activeIndicator != null)
        {
            activeIndicator.SetActive(active);
        }
    }
}
