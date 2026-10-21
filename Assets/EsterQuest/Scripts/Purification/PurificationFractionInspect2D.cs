using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationFractionInspect2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationPortId destination;
    [SerializeField] private string vesselName;

    public void Configure(PurificationBenchController2D owner, PurificationPortId input,
        string displayName)
    {
        bench = owner;
        destination = input;
        vesselName = displayName;
        promptText = "E: inspect " + vesselName;
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay) return;
        if (bench.LastResult == null)
        {
            ReactionSetupReagent.Show(interactionUI,
                vesselName + " is empty. Run a complete conveyor route first.");
            return;
        }
        PurificationFraction fraction = PurificationFractionMap.ForDestination(
            bench.LastResult, destination);
        ReactionSetupReagent.Show(interactionUI, vesselName + ": " +
            (fraction.IsEmpty ? "no tracked compound reached it." :
                string.Join(" and ", Names(fraction.Components).ToArray()) +
                (fraction.Streams.Count > 1 ? " arrived in combined streams." : " arrived here.")));
    }

    private static List<string> Names(PurificationComponent components)
    {
        var names = new List<string>();
        if ((components & PurificationComponent.Aspirin) != 0) names.Add("aspirin");
        if ((components & PurificationComponent.SolubleImpurity) != 0) names.Add("soluble material");
        if ((components & PurificationComponent.Benzoate) != 0) names.Add("benzoate");
        if ((components & PurificationComponent.Phenoxide) != 0) names.Add("phenoxide");
        if ((components & PurificationComponent.Methylbenzene) != 0) names.Add("methylbenzene");
        if ((components & PurificationComponent.BenzoicAcid) != 0) names.Add("benzoic acid");
        if ((components & PurificationComponent.Phenol) != 0) names.Add("phenol");
        return names;
    }
}
