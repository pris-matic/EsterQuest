using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PushableObject))]
public sealed class AspirinTrialModel2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialStarter starter;
    [SerializeField] private AspirinTrialPartner partner;
    [SerializeField] private string structure;
    [SerializeField] private Vector3 home;
    [SerializeField] private SpriteRenderer focusArt;

    public AspirinTrialStarter Starter => starter;
    public AspirinTrialPartner Partner => partner;
    public bool IsStarter => starter != AspirinTrialStarter.None;
    public Vector3 Home => home;

    public void CaptureHome() => home = transform.position;

    public void Configure(AspirinTrialController2D controller, AspirinTrialStarter start,
        AspirinTrialPartner reactant, string formula, Collider2D bounds, SpriteRenderer focus)
    {
        owner = controller; starter = start; partner = reactant;
        structure = formula; home = transform.position; focusArt = focus;
        GetComponent<Rigidbody2D>().gravityScale = 0f;
        GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeRotation;
        GetComponent<PushableObject>().ConfigureBounds(bounds);
        promptText = "E: inspect " + name.Replace('_', ' ');
        SetInteractionFocus(false);
    }

    public void ReturnHome()
    {
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.zero;
        body.position = home;
        transform.position = home;
    }

    public override void SetInteractionFocus(bool focus)
    {
        if (focusArt != null) focusArt.enabled = focus;
    }

    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        if (IsStarter) owner.InspectStructure(starter);
        string observation = name.Replace('_', ' ') + "\n" + structure;
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(observation);
        else ui?.ShowMessage(observation);
    }
}
