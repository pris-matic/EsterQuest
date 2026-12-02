using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class AspirinCaseEndScreen2D : MonoBehaviour
{
    [SerializeField] private AspirinCaseNarrative2D narrative;
    [SerializeField] private AspirinTrialNarrative2D trialNarrative;
    [SerializeField] private GameObject panel;

    private AspirinCaseNarrative2D subscribedNarrative;
    private AspirinTrialNarrative2D subscribedTrial;
    private PlayerController player;
    private PlayerInteractor2D interactor;
    private bool shown;
    private int openedFrame = -1;

    public bool IsVisible { get; private set; }

    public void Configure(AspirinCaseNarrative2D caseNarrative, GameObject endingPanel)
    {
        Hide();
        DetachNarrative();
        narrative = caseNarrative;
        panel = endingPanel;
        if (panel != null) panel.SetActive(false);
        AttachNarrative();
    }

    public void Configure(AspirinTrialNarrative2D connectedTrial, GameObject endingPanel)
    {
        Hide();
        DetachNarrative();
        narrative = null;
        trialNarrative = connectedTrial;
        panel = endingPanel;
        if (panel != null) panel.SetActive(false);
        AttachNarrative();
    }

    // Normally the persistent Bootstrap player is found when the ending opens.
    // Explicit references also let fixtures prove that both locks are released.
    public void ConfigurePlayer(PlayerController controller, PlayerInteractor2D playerInteractor)
    {
        if (IsVisible) Hide();
        player = controller;
        interactor = playerInteractor;
    }

    private void OnEnable() { AttachNarrative(); }

    private void OnDisable()
    {
        Hide();
        DetachNarrative();
    }

    private void OnDestroy()
    {
        Hide();
        DetachNarrative();
    }

    private void AttachNarrative()
    {
        if (isActiveAndEnabled && trialNarrative != null && subscribedTrial != trialNarrative)
        {
            subscribedTrial = trialNarrative;
            subscribedTrial.SuccessDialogueFinished += ShowOnce;
        }
        if (!isActiveAndEnabled || narrative == null || subscribedNarrative == narrative)
            return;
        DetachNarrative();
        subscribedNarrative = narrative;
        subscribedNarrative.SuccessDialogueFinished += ShowOnce;
    }

    private void DetachNarrative()
    {
        if (subscribedTrial != null)
            subscribedTrial.SuccessDialogueFinished -= ShowOnce;
        subscribedTrial = null;
        if (subscribedNarrative == null) return;
        subscribedNarrative.SuccessDialogueFinished -= ShowOnce;
        subscribedNarrative = null;
    }

    public void ShowOnce()
    {
        if (shown || panel == null || !isActiveAndEnabled ||
            SceneManager.GetActiveScene().handle != gameObject.scene.handle)
            return;

        ResolvePlayer();
        shown = true;
        IsVisible = true;
        openedFrame = Time.frameCount;
        panel.SetActive(true);
        player?.SetMovementLocked(this, true);
        interactor?.SetInteractionLocked(this, true);
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
        IsVisible = false;
        player?.SetMovementLocked(this, false);
        interactor?.SetInteractionLocked(this, false);
        interactor?.SuppressInteractionForCurrentFrame();
    }

    private void Update()
    {
        if (!IsVisible || openedFrame == Time.frameCount) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            Hide();
    }

    private void ResolvePlayer()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
        if (interactor == null && player != null)
            interactor = player.GetComponentInChildren<PlayerInteractor2D>(true);
    }
}
