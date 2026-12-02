using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialStarterRackItem2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialStarter starter;
    [SerializeField] private string structure;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private SpriteRenderer focusArt;
    [SerializeField] private TMP_Text label;
    [SerializeField] private bool useJarArtwork;
    private bool focused;

    public AspirinTrialStarter Starter => starter;
    public override string PromptText => owner != null &&
        owner.State.HeldStarterCandidate == starter
            ? "E: return " + DisplayName(starter)
            : "E: pick up " + DisplayName(starter);

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialStarter sample, string groupDescription,
        SpriteRenderer visual, TMP_Text worldLabel,
        SpriteRenderer highlight = null)
    {
        owner = controller; starter = sample; structure = groupDescription;
        art = visual; label = worldLabel; focusArt = highlight;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        bool held = owner.State.HeldStarterCandidate == starter;
        bool okay = held ? owner.ReturnStarterCandidate() :
            owner.PickStarterCandidate(starter);
        if (okay && !held)
            owner.Notice(DisplayName(starter) + ": " + structure +
                " Carry it to the dispatch pad to begin a new batch.");
        else if (!okay) ui?.ShowMessage(owner.LastNotice);
        Refresh();
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        Refresh();
    }

    private void Update() { if (owner != null) Refresh(); }

    public void UseJarArtwork()
    {
        useJarArtwork = true;
        Refresh();
    }

    public void Refresh()
    {
        bool held = owner != null && owner.State.HeldStarterCandidate == starter;
        if (art != null)
        {
            art.enabled = !held;
            art.color = useJarArtwork ? Color.white : focused ? new Color(1f, 0.91f, 0.36f) :
                new Color(0.4f, 0.7f, 0.85f);
        }
        if (focusArt != null) focusArt.enabled = focused;
        if (label != null)
        {
            string text = DisplayName(starter).ToUpperInvariant() +
                (held ? "\nE RETURN" : "\nE PICK UP");
            if (label.text != text) label.text = text;
        }
    }

    private static string DisplayName(AspirinTrialStarter sample)
    {
        switch (sample)
        {
            case AspirinTrialStarter.SalicylicAcid: return "salicylic acid";
            case AspirinTrialStarter.BenzoicAcid: return "benzoic acid";
            case AspirinTrialStarter.MethylSalicylate: return "methyl salicylate";
            case AspirinTrialStarter.Phenol: return "phenol";
            default: return "sample";
        }
    }
}
