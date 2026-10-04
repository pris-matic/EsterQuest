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

    public void SuppressInteractionForCurrentFrame()
    {
        suppressInteractionFrame = Time.frameCount;
    }

    private void Update()
    {
        FindNearestInteractable();
        UpdatePrompt();

        if (Time.frameCount != suppressInteractionFrame &&
            (DialogueBoxUI.Instance == null || !DialogueBoxUI.Instance.IsOpen) &&
            Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            TryInteract();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        InteractableObject interactable = other.GetComponentInParent<InteractableObject>();

        if (interactable is NpcInkInteractable && !other.isTrigger)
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

        if (interactable is NpcInkInteractable && !other.isTrigger)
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
            interactionUI.HidePrompt();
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

        nearbyInteractables.RemoveWhere(item => item == null);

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

        if (currentInteractable != null)
        {
            currentInteractable.SetInteractionFocus(true);
        }
    }

    private void UpdatePrompt()
    {
        if (currentInteractable != null && messageSource == null)
        {
            interactionUI.ShowPrompt(currentInteractable.PromptText);
        }
        else
        {
            interactionUI.HidePrompt();
        }
    }

    private void TryInteract()
    {
        // If a message is already open, E closes it.
        if (messageSource != null)
        {
            interactionUI.HideMessage();
            messageSource = null;

            if (currentInteractable != null)
            {
                interactionUI.ShowPrompt(currentInteractable.PromptText);
            }

            return;
        }

        // If there is no nearby object, do nothing.
        if (currentInteractable == null)
        {
            return;
        }

        // Otherwise, interact with the nearby object.
        messageSource = currentInteractable;
        interactionUI.HidePrompt();
        currentInteractable.Interact(interactionUI);
    }

    private void OnDisable()
    {
        if (currentInteractable != null)
        {
            currentInteractable.SetInteractionFocus(false);
            currentInteractable = null;
        }

        messageSource = null;

        if (interactionUI != null)
        {
            interactionUI.HidePrompt();
            interactionUI.HideMessage();
        }
    }
}
