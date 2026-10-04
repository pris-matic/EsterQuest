using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ReactionInputDock2D : MonoBehaviour
{
    [SerializeField] private ReactionCombinationZone owner;
    [SerializeField] private string slotId;

    private readonly System.Collections.Generic.HashSet<ReactionPushToken> inside =
        new System.Collections.Generic.HashSet<ReactionPushToken>();

    public string SlotId => slotId;

    public void Configure(ReactionCombinationZone zone, string dockSlotId)
    {
        ClearOccupants();
        owner = zone;
        slotId = dockSlotId;
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        ReactionPushToken token = other.GetComponentInParent<ReactionPushToken>();
        if (token == null || !inside.Add(token)) return;
        owner?.SetDockOccupant(slotId, token, true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        ReactionPushToken token = other.GetComponentInParent<ReactionPushToken>();
        if (token == null || !inside.Remove(token)) return;
        owner?.SetDockOccupant(slotId, token, false);
    }

    private void OnDisable()
    {
        ClearOccupants();
    }

    private void ClearOccupants()
    {
        foreach (ReactionPushToken token in inside)
            if (token != null) owner?.SetDockOccupant(slotId, token, false);
        inside.Clear();
    }
}
