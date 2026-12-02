using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor2D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InteractionUI interactionUI;

    private readonly HashSet<InteractableObject> nearbyInteractables = new();
    private InteractableObject currentInteractable;
    private InteractableObject messageSource;
    private int suppressInteractionFrame = -1;
    private readonly HashSet<UnityEngine.Object> interactionLockOwners = new();
    private readonly List<SpriteRenderer> focusedSprites = new();
    private SpriteRenderer focusArrow;
    private Sprite focusArrowSprite;
    private Texture2D focusArrowTexture;

    public bool IsInteractionLocked
    {
        get
        {
            interactionLockOwners.RemoveWhere(owner => owner == null);
            return interactionLockOwners.Count > 0;
        }
    }

    public void SetInteractionLocked(UnityEngine.Object owner, bool locked)
    {
        if (owner == null) return;
        bool wasLocked = IsInteractionLocked;
        if (locked) interactionLockOwners.Add(owner);
        else interactionLockOwners.Remove(owner);
        if (!wasLocked && IsInteractionLocked) ClearFocusAndUi();
        else if (wasLocked && !IsInteractionLocked)
            SuppressInteractionForCurrentFrame();
    }

    public void SuppressInteractionForCurrentFrame()
    {
        suppressInteractionFrame = Time.frameCount;
    }

    private void Update()
    {
        if (IsInteractionLocked) return;
        FindNearestInteractable();

        if (Time.frameCount != suppressInteractionFrame &&
            (DialogueBoxUI.Instance == null || !DialogueBoxUI.Instance.IsOpen) &&
            Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            TryInteract();
        }
    }

    private void LateUpdate()
    {
        if (!IsInteractionLocked) UpdatePrompt();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        InteractableObject interactable = other.GetComponentInParent<InteractableObject>();

        if ((interactable is NpcInkInteractable or ProducedEsterSample) && !other.isTrigger)
        {
            return;
        }

        if (interactable != null)
        {
            nearbyInteractables.Add(interactable);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        InteractableObject interactable = other.GetComponentInParent<InteractableObject>();

        if ((interactable is NpcInkInteractable or ProducedEsterSample) && !other.isTrigger)
        {
            return;
        }

        if (interactable == null)
        {
            return;
        }

        nearbyInteractables.Remove(interactable);

        if (currentInteractable == interactable)
        {
            currentInteractable.SetInteractionFocus(false);
            currentInteractable = null;
            HideFocusCue();
        }

        if (messageSource == interactable)
        {
            interactionUI.HideMessage();
            messageSource = null;
        }
    }

    private void FindNearestInteractable()
    {
        InteractableObject previousInteractable = currentInteractable;
        InteractableObject nearestInteractable = null;
        float nearestDistance = float.MaxValue;

        nearbyInteractables.RemoveWhere(item => item == null ||
            !item.isActiveAndEnabled || !item.gameObject.activeInHierarchy);

        foreach (InteractableObject interactable in nearbyInteractables)
        {
            if (interactable is EsterCheckTable &&
                PuzzleSelectionManager.Instance?.SelectedObject is
                    ProducedEsterSample sample && sample.IsActiveSample)
            {
                nearestInteractable = interactable;
                break;
            }

            float distance = Vector2.Distance(transform.position, interactable.transform.position);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestInteractable = interactable;
            }
        }

        if (previousInteractable == nearestInteractable)
        {
            return;
        }

        if (previousInteractable != null)
        {
            previousInteractable.SetInteractionFocus(false);
        }

        currentInteractable = nearestInteractable;

        if (messageSource != null && messageSource != currentInteractable)
        {
            interactionUI.HideMessage();
            messageSource = null;
        }

        if (currentInteractable != null)
        {
            currentInteractable.SetInteractionFocus(true);
        }
    }

    private void UpdatePrompt()
    {
        if (currentInteractable != null && currentInteractable.isActiveAndEnabled &&
            interactionUI != null &&
            (DialogueBoxUI.Instance == null || !DialogueBoxUI.Instance.IsOpen) &&
            (messageSource == null || !interactionUI.IsMessageVisible))
        {
            interactionUI.ShowFocusPrompt(ShortPrompt(currentInteractable),
                transform.position + Vector3.up * 0.50f);
            ShowFocusArrow(currentInteractable);
        }
        else
        {
            HideFocusCue();
        }
    }

    private void ShowFocusArrow(InteractableObject target)
    {
        if (focusArrow == null) CreateFocusArrow();
        Vector3 anchor = target.transform.position + Vector3.up * 0.45f;
        target.GetComponentsInChildren(false, focusedSprites);
        Bounds? visible = null;
        foreach (SpriteRenderer renderer in focusedSprites)
        {
            if (!renderer.enabled || renderer.forceRenderingOff || renderer.sprite == null ||
                renderer.color.a <= 0f || renderer.GetComponentInParent<InteractableObject>() != target)
                continue;
            if (visible is Bounds combined)
            {
                combined.Encapsulate(renderer.bounds);
                visible = combined;
            }
            else visible = renderer.bounds;
        }
        if (visible is Bounds bounds)
        {
            anchor.x = bounds.center.x;
            anchor.y = bounds.max.y + 0.12f;
        }
        focusArrow.transform.position = anchor;
        focusArrow.enabled = true;
    }

    private void CreateFocusArrow()
    {
        string[] rows = { "..#####..", "..#ooo#..", "###ooo###", "#ooooooo#",
            ".#ooooo#.", "..#ooo#..", "...#o#...", "....#...." };
        int width = rows[0].Length;
        focusArrowTexture = new Texture2D(width, rows.Length, TextureFormat.RGBA32, false)
        {
            name = "Interaction arrow",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32 ink = new(25, 40, 44, 255);
        Color32 paper = new(255, 232, 164, 255);
        var pixels = new Color32[width * rows.Length];
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < width; x++)
            pixels[(rows.Length - 1 - y) * width + x] = rows[y][x] switch
            {
                '#' => ink,
                'o' => paper,
                _ => default
            };
        focusArrowTexture.SetPixels32(pixels);
        focusArrowTexture.Apply(false, true);
        var marker = new GameObject("Interaction Arrow");
        marker.transform.SetParent(transform, false);
        focusArrow = marker.AddComponent<SpriteRenderer>();
        focusArrowSprite = Sprite.Create(focusArrowTexture, new Rect(0, 0, width, rows.Length),
            new Vector2(0.5f, 0f), 32f, 0, SpriteMeshType.FullRect, Vector4.zero, false);
        focusArrow.sprite = focusArrowSprite;
        focusArrow.sortingOrder = short.MaxValue;
    }

    private void HideFocusCue()
    {
        if (interactionUI != null) interactionUI.HidePrompt();
        if (focusArrow != null) focusArrow.enabled = false;
    }

    private static string ShortPrompt(InteractableObject item) => item switch
    {
        NpcInkInteractable => "Talk",
        RoomHintBoard2D => "Read hint",
        EsterCheckTable => "Present",
        ReactionStructureWorldControl2D piece when piece.Kind == ReactionStructureControlKind.Piece =>
            "Select group",
        ReactionStructureWorldControl2D => "Place / remove",
        GenericSampleAnalyzer or CombinedSampleAnalyzer => "Analyze",
        SampleSubmissionSlot => "Submit",
        MoleculeSample => "Pick up",
        PurificationResultSample2D => "Pick up",
        Room5InspectionTable2D => "Present",
        ProducedEsterSample or ReactionReagentInspection => "Inspect",
        _ => ShortPromptText(item.PromptText)
    };

    private static string ShortPromptText(string original)
    {
        if (string.IsNullOrWhiteSpace(original)) return "Interact";
        if (original.StartsWith("Press E to ", StringComparison.OrdinalIgnoreCase))
            original = original.Substring("Press E to ".Length);
        else if (original.StartsWith("E ", StringComparison.OrdinalIgnoreCase))
            original = original.Substring(2);
        if (string.IsNullOrWhiteSpace(original) || original.Length > 24 || original.Contains('\n'))
            return "Interact";
        return char.ToUpperInvariant(original[0]) + original.Substring(1);
    }

    private void TryInteract()
    {
        // Only a visible message from the currently focused object takes a
        // dismissal press. A world switch with no message responds every time.
        if (messageSource != null && interactionUI.IsMessageVisible &&
            messageSource == currentInteractable)
        {
            interactionUI.HideMessage();
            messageSource = null;

            return;
        }

        // If there is no nearby object, do nothing.
        if (currentInteractable == null)
        {
            return;
        }

        // Otherwise, interact with the nearby object.
        HideFocusCue();
        currentInteractable.Interact(interactionUI);
        messageSource = interactionUI.IsMessageVisible ? currentInteractable : null;
    }

    private void OnDisable()
    {
        ClearFocusAndUi();
    }

    private void OnDestroy()
    {
        if (focusArrowTexture == null) return;
        if (Application.isPlaying)
        {
            Destroy(focusArrowSprite);
            Destroy(focusArrowTexture);
        }
        else
        {
            DestroyImmediate(focusArrowSprite);
            DestroyImmediate(focusArrowTexture);
        }
    }

    private void ClearFocusAndUi()
    {
        if (currentInteractable != null)
        {
            currentInteractable.SetInteractionFocus(false);
            currentInteractable = null;
        }

        messageSource = null;

        HideFocusCue();
        if (interactionUI != null) interactionUI.HideMessage();
    }
}
