using UnityEngine;

public sealed class Room4CrudeSample2D : InteractableObject
{
    [SerializeField] private SpriteRenderer vialVisual;
    [SerializeField] private Collider2D vialCollider;
    public bool IsAvailable => LevelProgressionManager.Instance != null &&
        LevelProgressionManager.Instance.State.room4CrudeState == Room4CrudeState.ReadyForPickup;
    public void Configure(SpriteRenderer visual, Collider2D collider)
    {
        vialVisual = visual; vialCollider = collider;
        promptText = "Press E to collect crude aspirin sample";
        Refresh();
    }
    private void OnEnable()
    {
        if (LevelProgressionManager.Instance != null)
            LevelProgressionManager.Instance.OnProgressionUpdated += Refresh;
        Refresh();
    }
    private void Start() { Refresh(); }
    private void LateUpdate() { Refresh(); }
    private void OnDisable()
    {
        if (LevelProgressionManager.Instance != null)
            LevelProgressionManager.Instance.OnProgressionUpdated -= Refresh;
    }
    public void Refresh()
    {
        bool visible = IsAvailable;
        foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>(true))
            renderer.enabled = visible;
        if (vialCollider != null) vialCollider.enabled = visible;
    }
    public override void Interact(InteractionUI interactionUI)
    {
        if (!IsAvailable) return;
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        progress.SetRoom4CrudeState(Room4CrudeState.Carried);
        JournalManager.Instance?.AddDiscovery("progress_room4_sample_collected");
        JournalManager.Instance?.SetObjective("Take the collected crude sample to the Purification Lab.");
        progress.CompleteLevel("room4_level2");
        ReactionSetupReagent.Show(interactionUI, "Crude aspirin sample collected. Carry it to the Purification Lab.");
        Refresh();
    }
}
