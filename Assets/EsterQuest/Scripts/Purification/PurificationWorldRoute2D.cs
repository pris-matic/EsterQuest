using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Draws the physical Room 5 conveyor. The bench route remains the chemistry
// authority; selected fixed tracks brighten and the others remain visible.
public sealed class PurificationWorldRoute2D : MonoBehaviour
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private Sprite linkSprite;
    [SerializeField] private Material linkMaterial;
    [SerializeField] private TextMeshPro statusLabel;
    [SerializeField] private List<PurificationWorldPort2D> ports = new List<PurificationWorldPort2D>();
    [SerializeField] private List<PurificationConveyorSegment2D> segments =
        new List<PurificationConveyorSegment2D>();
    [SerializeField] private List<PurificationWorldSelector2D> selectors =
        new List<PurificationWorldSelector2D>();
    [SerializeField] private List<PurificationPortId> receiverIds = new List<PurificationPortId>();
    [SerializeField] private List<TextMeshPro> receiverTexts = new List<TextMeshPro>();
    private PurificationPortId? selectedOutput;
    private PurificationChainResult displayedResult;
    private PurificationBenchRunState displayedState;
    private Transform linkRoot;
    private readonly HashSet<PurificationPortId> resolvedSwitches = new();

    public PurificationPortId? SelectedOutput => selectedOutput;
    public string StatusText => statusLabel != null ? statusLabel.text : string.Empty;
    public Sprite LinkSprite => linkSprite;
    public Material LinkMaterial => linkMaterial;
    public bool IsFixedExtractionFeed(PurificationPortId port) =>
        port == PurificationPortId.SourceOut &&
        bench?.Route?.Stage == PurificationChainStage.Extraction;

    public void Configure(PurificationBenchController2D owner, Sprite sprite,
        Material material, TextMeshPro status)
    {
        bench = owner;
        linkSprite = sprite;
        linkMaterial = material;
        statusLabel = status;
        ports.Clear();
        segments.Clear();
        selectors.Clear();
        receiverIds.Clear();
        receiverTexts.Clear();
        selectedOutput = null;
        displayedResult = null;
        SetStatus(InitialStatus());
    }

    public void Register(PurificationWorldPort2D port)
    {
        if (port != null && !ports.Contains(port)) ports.Add(port);
    }

    public void RegisterSegment(PurificationConveyorSegment2D segment)
    {
        if (segment != null && !segments.Contains(segment)) segments.Add(segment);
        RefreshVisuals();
    }

    public void RegisterSelector(PurificationWorldSelector2D selector)
    {
        if (selector != null && !selectors.Contains(selector)) selectors.Add(selector);
    }

    public void RegisterReceiver(PurificationPortId destination, TextMeshPro label)
    {
        if (label == null) return;
        int index = receiverIds.IndexOf(destination);
        if (index >= 0) receiverTexts[index] = label;
        else { receiverIds.Add(destination); receiverTexts.Add(label); }
    }

    public PurificationConveyorSegment2D FindSegment(PurificationPortId output, PurificationPortId input)
    {
        foreach (PurificationConveyorSegment2D segment in segments)
            if (segment != null && segment.Output == output && segment.Input == input)
                return segment;
        return null;
    }

    public PurificationConveyorSegment2D FindBrightInbound(PurificationPortId input)
    {
        foreach (PurificationConveyorSegment2D segment in segments)
            if (segment != null && segment.Input == input && segment.IsBright) return segment;
        return null;
    }

    public void RefreshRoute(PurificationChainRoute route)
    {
        if (route == null) return;
        if (route.Stage == PurificationChainStage.Extraction)
        {
            RefreshWorkup();
            return;
        }
        foreach (PurificationConveyorSegment2D segment in segments)
        {
            if (segment == null) continue;
            bool selected = false;
            foreach (PurificationLink link in route.Links)
                if (link.Output == segment.Output && link.Input == segment.Input)
                { selected = true; break; }
            segment.SetBright(selected);
            segment.SetPreviewPending(false);
        }
        foreach (PurificationWorldSelector2D selector in selectors)
            if (selector != null) selector.SetHighlighted(false);
        RefreshSwitchSignals();
    }

    private void RefreshWorkup()
    {
        PurificationEsterWorkupChoices c = bench?.WorkupChoices;
        if (c == null) return;
        bool outletPending = c.PreFilter != WorkupUseChoice.Unset &&
                             c.Wash != WorkupWashChoice.Unset &&
                             c.Outlet == WorkupOutletChoice.Unset;
        foreach (PurificationConveyorSegment2D segment in segments)
        {
            if (segment == null) continue;
            bool selected = segment.Output == PurificationPortId.SourceOut &&
                            segment.Input == PurificationPortId.WorkupPreFilterIn ||
                segment.Output == PurificationPortId.WorkupPreFilterOut &&
                            c.PreFilter == WorkupUseChoice.Use ||
                segment.Output == PurificationPortId.WorkupPreFilterBypassOut &&
                            c.PreFilter == WorkupUseChoice.Bypass ||
                segment.Output == PurificationPortId.WorkupOrganicOut &&
                            (c.Outlet == WorkupOutletChoice.Organic && segment.Input == PurificationPortId.WorkupDryerIn ||
                             c.Outlet == WorkupOutletChoice.Aqueous && segment.Input == PurificationPortId.WorkupWasteIn) ||
                segment.Output == PurificationPortId.WorkupAqueousOut &&
                            (c.Outlet == WorkupOutletChoice.Aqueous && segment.Input == PurificationPortId.WorkupDryerIn ||
                             c.Outlet == WorkupOutletChoice.Organic && segment.Input == PurificationPortId.WorkupWasteIn) ||
                segment.Output == PurificationPortId.WorkupDryerOut &&
                            c.Drying == WorkupUseChoice.Use ||
                segment.Output == PurificationPortId.WorkupDryerBypassOut &&
                            c.Drying == WorkupUseChoice.Bypass ||
                segment.Output == PurificationPortId.WorkupDistillOut &&
                            c.Distillation == WorkupUseChoice.Use ||
                segment.Output == PurificationPortId.WorkupDistillBypassOut &&
                            c.Distillation == WorkupUseChoice.Bypass;
            segment.SetBright(selected);
            // The wash yields two fractions. Mark the possible routes while
            // the player decides which one goes to the drying cartridge.
            segment.SetPreviewPending(outletPending &&
                (segment.Output == PurificationPortId.WorkupOrganicOut ||
                 segment.Output == PurificationPortId.WorkupAqueousOut) &&
                (segment.Input == PurificationPortId.WorkupDryerIn ||
                 segment.Input == PurificationPortId.WorkupWasteIn));
        }
        RefreshSwitchSignals();
    }

    private void RefreshSwitchSignals()
    {
        resolvedSwitches.Clear();
        foreach (var segment in segments)
            if (segment != null && segment.IsBright)
                resolvedSwitches.Add(SwitchFor(segment.Output));
        foreach (var segment in segments)
            if (segment != null)
                segment.SetSwitchSignal(resolvedSwitches.Contains(SwitchFor(segment.Output)) &&
                    !(segment.Output == PurificationPortId.SourceOut &&
                      segment.Input == PurificationPortId.WorkupPreFilterIn));
    }

    private static PurificationPortId SwitchFor(PurificationPortId output) => output switch
    {
        PurificationPortId.FilterLiquidOut => PurificationPortId.FilterSolidOut,
        PurificationPortId.WorkupPreFilterBypassOut => PurificationPortId.WorkupPreFilterOut,
        PurificationPortId.WorkupAqueousOut => PurificationPortId.WorkupOrganicOut,
        PurificationPortId.WorkupDryerBypassOut => PurificationPortId.WorkupDryerOut,
        PurificationPortId.WorkupDistillBypassOut => PurificationPortId.WorkupDistillOut,
        _ => output
    };

    public void HighlightMissing(PurificationConveyorControlId id)
    {
        foreach (PurificationWorldSelector2D selector in selectors)
            if (selector != null) selector.SetHighlighted(selector.ControlId == id);
    }

    public void ShowResult(PurificationChainResult result)
    {
        displayedResult = result;
        displayedState = bench != null ? bench.RunState : PurificationBenchRunState.AwaitingInspection;
        RefreshOutcome();
    }

    public bool Choose(PurificationPortId port, bool isOutput, out string feedback)
    {
        if (bench == null || !bench.IsActiveBay || bench.RunState != PurificationBenchRunState.Editing ||
            bench.IsCompleted)
        {
            feedback = "This station is not ready for editing.";
            return false;
        }
        if (IsFixedExtractionFeed(port))
        {
            feedback = "The mixed sample already feeds wash 1. Choose a WATER or ORGANIC outlet to route its fraction.";
            selectedOutput = null;
            SetStatus("Sample feeds WASH 1. Route the outlets.");
            RefreshVisuals();
            return true;
        }
        if (isOutput)
        {
            selectedOutput = port;
            feedback = "Selected " + Name(port) + ". Walk to an INPUT and press E.";
            SetStatus(feedback);
            RefreshVisuals();
            return true;
        }
        if (!selectedOutput.HasValue)
        {
            feedback = "Choose an OUTLET first, then walk to this INPUT.";
            SetStatus(feedback);
            return false;
        }
        if (!bench.TryConnect(selectedOutput.Value, port, out string issue))
        {
            feedback = issue;
            SetStatus(feedback);
            return false;
        }
        feedback = Name(selectedOutput.Value) + " connected to " + Name(port) + ".";
        selectedOutput = null;
        SetStatus(feedback + " Choose another OUT or use SEND.");
        RefreshVisuals();
        return true;
    }

    public void ClearSelection()
    {
        selectedOutput = null;
        SetStatus(segments.Count > 0 ? string.Empty : InitialStatus());
        RefreshVisuals();
    }

    private string InitialStatus() => bench?.Route?.Stage == PurificationChainStage.Extraction
        ? "E: SET FIVE LEVERS  →  SEND  →  TAKE JAR TO D"
        : "E: OUT  →  E: IN  →  SEND";

    public void RefreshRoute() { RefreshVisuals(); }

    public string DescribeMissing(PurificationRouteValidation validation)
    {
        string feedback = validation.Issue == PurificationRouteIssue.UnsetWash
            ? "Choose a wash at pass " +
              (validation.MissingOutput == PurificationPortId.Extraction2In ? "2" : "1") + "."
            : validation.Issue == PurificationRouteIssue.MissingLink
                ? "Connect " + Name(validation.MissingOutput) + " to an input first."
                : "Check the route connections before sending.";
        SetStatus(feedback);
        return feedback;
    }

    public void SetStatus(string value)
    {
        if (statusLabel != null) statusLabel.text = value;
    }

    private void Start() { RefreshVisuals(); }

    private void LateUpdate()
    {
        if (bench == null) return;
        if (displayedResult == bench.LastResult && displayedState == bench.RunState) return;
        displayedResult = bench.LastResult;
        displayedState = bench.RunState;
        RefreshOutcome();
        RefreshVisuals();
    }

    private void RefreshVisuals()
    {
        if (bench?.Route == null) return;
        if (segments.Count > 0)
        {
            RefreshRoute(bench.Route);
            return;
        }
        foreach (var port in ports)
            if (port != null) port.SetRouteState(selectedOutput == port.PortId,
                HasLink(port.PortId));
        if (linkSprite == null) return;
        if (linkRoot == null)
        {
            Transform existing = transform.Find("RouteLinks");
            linkRoot = existing != null ? existing : new GameObject("RouteLinks").transform;
            linkRoot.SetParent(transform, false);
        }
        for (int i = linkRoot.childCount - 1; i >= 0; i--)
        {
            GameObject child = linkRoot.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
        }
        foreach (PurificationLink link in bench.Route.Links)
        {
            var start = Find(link.Output);
            var end = Find(link.Input);
            if (start == null || end == null) continue;
            Vector2 delta = end.transform.position - start.transform.position;
            var line = new GameObject(link.Output + "_to_" + link.Input);
            line.transform.SetParent(linkRoot, false);
            line.transform.position = (start.transform.position + end.transform.position) * 0.5f;
            line.transform.rotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            line.transform.localScale = new Vector3(delta.magnitude / linkSprite.bounds.size.x,
                0.12f / linkSprite.bounds.size.y, 1f);
            SpriteRenderer renderer = line.AddComponent<SpriteRenderer>();
            renderer.sprite = linkSprite;
            renderer.sharedMaterial = linkMaterial;
            renderer.color = new Color(0.08f, 0.59f, 0.72f);
            renderer.sortingOrder = 4;
        }
    }

    private void RefreshOutcome()
    {
        foreach (var port in ports) if (port != null) port.SetContents(string.Empty);
        foreach (TextMeshPro label in receiverTexts) if (label != null) label.text = string.Empty;
        if (displayedResult == null ||
            displayedState != PurificationBenchRunState.Editing &&
            displayedState != PurificationBenchRunState.Completed) return;
        foreach (PurificationStream stream in displayedResult.Streams)
        {
            PurificationWorldPort2D receiver = Find(stream.Destination);
            if (receiver != null) receiver.SetContents(Contents(stream));
        }
        for (int i = 0; i < receiverIds.Count && i < receiverTexts.Count; i++)
            if (receiverTexts[i] != null)
                receiverTexts[i].text = ContentsFor(displayedResult, receiverIds[i]);
    }

    private static string ContentsFor(PurificationChainResult result, PurificationPortId destination)
    {
        PurificationComponent combined = PurificationComponent.None;
        foreach (PurificationStream stream in result.Streams)
            if (stream.Destination == destination) combined |= stream.Components;
        if (combined == PurificationComponent.None) return "EMPTY";
        var names = new List<string>();
        if ((combined & PurificationComponent.Aspirin) != 0) names.Add("ASPIRIN");
        if ((combined & PurificationComponent.SolubleImpurity) != 0) names.Add("SOLUBLE MATERIAL");
        if ((combined & PurificationComponent.Benzoate) != 0) names.Add("BENZOATE");
        if ((combined & PurificationComponent.Phenoxide) != 0) names.Add("PHENOXIDE");
        if ((combined & PurificationComponent.Phenol) != 0) names.Add("PHENOL");
        if ((combined & PurificationComponent.BenzoicAcid) != 0) names.Add("BENZOIC ACID");
        if ((combined & PurificationComponent.Methylbenzene) != 0) names.Add("METHYLBENZENE");
        return string.Join(" + ", names.ToArray());
    }

    private bool HasLink(PurificationPortId port)
    {
        foreach (PurificationLink link in bench.Route.Links)
            if (link.Output == port || link.Input == port) return true;
        return false;
    }

    private PurificationWorldPort2D Find(PurificationPortId id)
    {
        foreach (var port in ports) if (port != null && port.PortId == id) return port;
        return null;
    }

    private static string Contents(PurificationStream stream)
    {
        var components = stream.Components;
        if (components == PurificationComponent.None) return "EMPTY";
        if ((components & PurificationComponent.Benzoate) != 0) return "BENZOATE + WATER";
        if ((components & PurificationComponent.Phenoxide) != 0) return "PHENOXIDE + WATER";
        if ((components & PurificationComponent.Methylbenzene) != 0 &&
            (components & (PurificationComponent.Phenol | PurificationComponent.BenzoicAcid)) == 0)
            return "ORGANIC SOLVENT";
        if (stream.Phase == PurificationPhase.RetainedSolid &&
            (components & PurificationComponent.Aspirin) != 0) return "ASPIRIN CRYSTALS";
        if (stream.Phase == PurificationPhase.Filtrate) return "LIQUID FILTRATE";
        return "MIXED SAMPLE";
    }

    private static string Name(PurificationPortId port)
    {
        switch (port)
        {
            case PurificationPortId.SourceOut: return "sample OUT";
            case PurificationPortId.CoolOut: return "cooling OUT";
            case PurificationPortId.FilterSolidOut: return "filter SOLID OUT";
            case PurificationPortId.FilterLiquidOut: return "filter LIQUID OUT";
            case PurificationPortId.Extraction1AqueousOut: return "pass 1 WATER OUT";
            case PurificationPortId.Extraction2AqueousOut: return "pass 2 WATER OUT";
            case PurificationPortId.Extraction2OrganicOut: return "pass 2 ORGANIC OUT";
            default: return port.ToString();
        }
    }
}
