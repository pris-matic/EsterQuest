using UnityEngine;

public sealed class RoomHintBoard2D : InteractableObject
{
    private const float BoardWidth = 2.4f;
    [SerializeField] private string hintKey;

    public string HintKey => string.IsNullOrEmpty(hintKey) ? journalEntryId : hintKey;
    public override string PromptText => "Press E to view hint drawing";

    public static void ApplySharedArt(SpriteRenderer face, Transform legacyTitle = null)
    {
        RoomHintCatalog catalog = RoomHintCatalog.Load();
        if (face == null || catalog == null || catalog.WallBoard == null) return;

        Transform mount = face.transform;
        Transform parent = mount.parent;
        Sprite sprite = catalog.WallBoard;
        float scale = BoardWidth / sprite.bounds.size.x;
        float parentWidth = parent != null ? parent.TransformVector(mount.localRotation * Vector3.right).magnitude : 1f;
        float parentHeight = parent != null ? parent.TransformVector(mount.localRotation * Vector3.up).magnitude : 1f;
        mount.localScale = new Vector3(scale / parentWidth, scale / parentHeight, 1f);
        face.sprite = sprite;
        face.color = Color.white;
        face.drawMode = SpriteDrawMode.Simple;
        face.flipX = false;
        face.enabled = true;
        if (legacyTitle != null) legacyTitle.gameObject.SetActive(false);
    }

    public void Configure(string key, bool recordDiscovery = false)
    {
        hintKey = recordDiscovery ? null : key;
        journalEntryId = recordDiscovery ? key : null;
        promptText = PromptText;
        interactionMessage = string.Empty;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (RoomHintImageUI.TryShow(HintKey))
            UnlockJournalDiscovery();
        else
            Debug.LogError($"Room hint image is missing: {HintKey}", this);
    }

#if UNITY_EDITOR
    public static void ConfigureDiscoveryBoard(GameObject target, string key)
    {
        RoomHintBoard2D board = target.GetComponent<RoomHintBoard2D>();
        if (board == null)
        {
            InteractableObject previous = target.GetComponent<InteractableObject>();
            board = target.AddComponent<RoomHintBoard2D>();
            if (previous != null && previous.GetType() == typeof(InteractableObject))
                DestroyImmediate(previous);
        }
        board.Configure(key, recordDiscovery: true);
    }
#endif
}
