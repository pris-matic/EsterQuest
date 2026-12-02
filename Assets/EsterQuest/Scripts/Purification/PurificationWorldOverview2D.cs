using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationWorldOverview2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;

    public void Configure(PurificationBenchController2D owner)
    {
        bench = owner;
        promptText = "E: look at the whole process";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay) return;
        if (Room5ProcessCamera2D.FindOrCreate()?.BeginOverview(bench.transform) == true)
            PurificationActionButton2D.Play(gameObject);
    }
}
