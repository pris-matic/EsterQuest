using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class ReactionTransformationPresenter : MonoBehaviour
{
    [System.Serializable]
    public struct JarArt
    {
        public string componentId;
        public Sprite miniature;
        public Sprite closeUp;

        public JarArt(string componentId, Sprite miniature, Sprite closeUp)
        {
            this.componentId = componentId;
            this.miniature = miniature;
            this.closeUp = closeUp;
        }
    }

    [SerializeField] private TMP_Text representationLabel;
    [SerializeField] private GameObject[] productVisuals;
    [SerializeField] private GameObject leftoverReactantCues;
    [SerializeField] private TMP_Text acidFragmentLabel;
    [SerializeField] private TMP_Text alcoholFragmentLabel;
    [SerializeField] private TMP_Text retainedGroupLabel;
    [SerializeField] private SpriteRenderer outputBench;
    [SerializeField] private JarArt[] productJarArt = System.Array.Empty<JarArt>();

    private readonly List<string> displayedProducts = new List<string>();
    private readonly List<ProducedEsterSample> byproductSamples =
        new List<ProducedEsterSample>();
    private readonly List<ProducedEsterSample> producedSamples =
        new List<ProducedEsterSample>();
    private ProducedEsterSample sample;

    public bool HasTransformed { get; private set; }
    public string LastRepresentationNote { get; private set; } =
        string.Empty;
    public IReadOnlyList<string> DisplayedProducts => displayedProducts;
    public ProducedEsterSample Sample => sample;
    public IReadOnlyList<ProducedEsterSample> ByproductSamples => byproductSamples;

    public void Configure(TMP_Text label, GameObject[] visuals,
        GameObject reversibleCue = null,
        TMP_Text acidFragmentLabel = null,
        TMP_Text alcoholFragmentLabel = null,
        TMP_Text retainedGroupLabel = null)
    {
        representationLabel = label;
        productVisuals = visuals;
        leftoverReactantCues = reversibleCue;
        this.acidFragmentLabel = acidFragmentLabel;
        this.alcoholFragmentLabel = alcoholFragmentLabel;
        this.retainedGroupLabel = retainedGroupLabel;
        ResetPresentation();
    }

    public void ConfigureJarArt(SpriteRenderer bench, JarArt[] jars)
    {
        outputBench = bench;
        productJarArt = jars;
    }

    public void Show(
        ReactionTransformationDefinition transformation,
        ReactionPushToken[] reactants,
        ReactionPuzzleController owner = null,
        ReactionPuzzleDefinition definition = null)
    {
        if (transformation == null ||
            transformation.productComponentIds == null ||
            string.IsNullOrWhiteSpace(transformation.representationNote))
        {
            Debug.LogError("Reaction transformation lacks its products or " +
                "representation note.");
            return;
        }

        ResetSample();
        LastRepresentationNote = transformation.representationNote.Contains("<->")
            ? transformation.representationNote
            : transformation.representationNote +
                "\n<-> Reversible model: some acid and alcohol may remain.";
        if (representationLabel != null)
        {
            representationLabel.text =
                "Acid + alcohol <-> ester + water";
        }
        if (acidFragmentLabel != null)
            acidFragmentLabel.text = transformation.acidDerivedFragment;
        if (alcoholFragmentLabel != null)
            alcoholFragmentLabel.text = transformation.alcoholDerivedFragment;
        if (retainedGroupLabel != null)
            retainedGroupLabel.text = transformation.retainedGroupNote;

        displayedProducts.Clear();
        displayedProducts.AddRange(transformation.productComponentIds);
        if (reactants != null)
        {
            foreach (ReactionPushToken reactant in reactants)
            {
                if (reactant != null)
                {
                    reactant.gameObject.SetActive(false);
                }
            }
        }

        if (productVisuals != null)
        {
            for (int index = 0; index < productVisuals.Length; index++)
            {
                GameObject visual = productVisuals[index];
                if (visual == null) continue;
                if (index < transformation.productComponentIds.Length)
                {
                    GameObject made = Instantiate(visual, visual.transform.parent);
                    string productId = transformation.productComponentIds[index];
                    made.name = (index == 0 ? "ProducedEster_" : "ProducedByproduct_") +
                        productId;
                    TMP_Text nameLabel = made.GetComponentInChildren<TMP_Text>(true);
                    if (nameLabel != null) nameLabel.enabled = false;
                    ProducedEsterSample output =
                        made.GetComponent<ProducedEsterSample>();
                    if (output == null)
                        output = made.AddComponent<ProducedEsterSample>();
                    output.Configure(owner, productId,
                        index == 0 ? ProducedOutputRole.Ester :
                            ProducedOutputRole.Byproduct, sample);
                    foreach (JarArt jar in productJarArt)
                    {
                        if (jar.componentId != productId) continue;
                        output.ConfigureJarArt(jar.miniature, jar.closeUp, outputBench);
                        break;
                    }
                    producedSamples.Add(output);
                    if (index == 0) sample = output;
                    else byproductSamples.Add(output);
                    made.SetActive(true);
                    visual.SetActive(false);
                }
                else visual.SetActive(false);
            }
        }

        if (leftoverReactantCues != null)
            leftoverReactantCues.SetActive(true);

        HasTransformed = true;
    }

    public void ResetPresentation(ReactionPushToken[] reactants = null)
    {
        ResetSample();
        HasTransformed = false;
        LastRepresentationNote = string.Empty;
        displayedProducts.Clear();
        if (representationLabel != null)
        {
            representationLabel.text = string.Empty;
        }
        if (acidFragmentLabel != null) acidFragmentLabel.text = string.Empty;
        if (alcoholFragmentLabel != null) alcoholFragmentLabel.text = string.Empty;
        if (retainedGroupLabel != null) retainedGroupLabel.text = string.Empty;

        if (leftoverReactantCues != null)
            leftoverReactantCues.SetActive(false);

        if (productVisuals != null)
        {
            foreach (GameObject visual in productVisuals)
            {
                if (visual != null)
                {
                    visual.SetActive(false);
                }
            }
        }

        if (reactants != null)
        {
            foreach (ReactionPushToken reactant in reactants)
            {
                if (reactant != null)
                {
                    reactant.gameObject.SetActive(true);
                }
            }
        }
    }

    private void ResetSample()
    {
        foreach (ProducedEsterSample output in producedSamples)
        {
            if (output == null) continue;
            output.Invalidate();
            GameObject previous = output.gameObject;
            previous.SetActive(false);
            if (Application.isPlaying) Destroy(previous);
            else DestroyImmediate(previous);
        }
        producedSamples.Clear();
        byproductSamples.Clear();
        sample = null;
    }
}
