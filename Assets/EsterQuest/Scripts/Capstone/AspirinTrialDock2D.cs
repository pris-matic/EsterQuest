using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialDock2D : MonoBehaviour
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private bool starterDock;
    [SerializeField] private AspirinTrialModel2D occupant;
    [SerializeField] private SpriteRenderer readyArt;

    public AspirinTrialModel2D Occupant => occupant;
    public bool IsStarterDock => starterDock;

    public void Configure(AspirinTrialController2D controller, bool isStarter,
        SpriteRenderer indicator)
    {
        owner = controller; starterDock = isStarter; readyArt = indicator;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public bool TryAccept(AspirinTrialModel2D model)
    {
        if (owner == null || !owner.IsActiveRoom || model == null ||
            model.IsStarter != starterDock) return false;
        if (occupant == model) return true;
        bool accepted = starterDock
            ? owner.DispatchStarter(model.Starter)
            : owner.SetPartner(model.Partner);
        if (!accepted)
        {
            model.ReturnHome();
            return false;
        }
        if (occupant != null) occupant.ReturnHome();
        occupant = model;
        model.transform.position = transform.position;
        Rigidbody2D body = model.GetComponent<Rigidbody2D>();
        if (body != null) body.position = transform.position;
        Refresh();
        return true;
    }

    public void ResetDock()
    {
        if (occupant != null) occupant.ReturnHome();
        occupant = null; Refresh();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        AspirinTrialModel2D model = other.GetComponent<AspirinTrialModel2D>();
        if (model != null && model != occupant) TryAccept(model);
    }
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<AspirinTrialModel2D>() != occupant) return;
        if (!starterDock && owner != null &&
            !owner.SetPartner(AspirinTrialPartner.None))
        {
            occupant.transform.position = transform.position;
            Rigidbody2D body = occupant.GetComponent<Rigidbody2D>();
            if (body != null) body.position = transform.position;
            return;
        }
        occupant = null;
        if (starterDock) owner?.ResetDispatch();
        Refresh();
    }
    private void Refresh()
    {
        if (readyArt != null) readyArt.color = occupant == null
            ? new Color(0.9f, 0.55f, 0.25f) : new Color(0.28f, 0.88f, 0.53f);
    }
}
