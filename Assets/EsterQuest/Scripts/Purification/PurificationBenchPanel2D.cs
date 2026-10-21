using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum PurificationPanelView { Build, Result, RecoveryCard, Terms }

public sealed class PurificationBenchPanel2D : MonoBehaviour
{
    [SerializeField] private PurificationBenchController2D owner;
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerInteractor2D interactor;
    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform build, result, terms, recovery, lines;
    [SerializeField] private TextMeshProUGUI footer, resultTitle, resultCause, wash1, wash2, method;
    [SerializeField] private Image wash1Focus, wash2Focus, sendFocus, termsFocus, methodFocus;
    [SerializeField] private TextMeshProUGUI[] cards;
    [SerializeField] private PurificationChainStage builtStage;
    [SerializeField] private bool inspectAtWorldStation;
    private readonly List<PurificationPortId> sockets = new List<PurificationPortId>();
    private readonly Dictionary<PurificationPortId, Image> images = new Dictionary<PurificationPortId, Image>();
    private readonly Dictionary<PurificationPortId, Vector2> positions = new Dictionary<PurificationPortId, Vector2>();
    private int focus, openedFrame = -1;
    private bool oldPlayerEnabled, oldInteractorEnabled, ownsInput;
    private PurificationPortId? selected;
    private PurificationPanelView view;
    private string message;
    private static readonly Color Dark = new Color32(19, 32, 48, 250);
    private static readonly Color Card = new Color32(41, 61, 77, 255);
    private static readonly Color Fixed = new Color32(73, 89, 102, 255);
    private static readonly Color Editable = new Color32(54, 112, 132, 255);
    private static readonly Color FocusColor = new Color32(244, 199, 65, 255);
    private static readonly Color ControlColor = new Color32(68, 91, 106, 255);
    private static Material lightTextMaterial;

    public bool IsOpen { get; private set; }
    public PurificationPanelView View => view;
    public int VisibleEndpointCount { get { RestoreSavedSockets(); return images.Count; } }
    public int FocusableSocketCount { get { RestoreSavedSockets(); return sockets.Count; } }
    public PurificationPortId? SelectedOutput => selected;
    public PurificationPortId? FocusedPort => focus < sockets.Count ? sockets[focus] : (PurificationPortId?)null;
    public string FooterText => footer != null ? footer.text : message ?? "";
    public bool OtherMethodsVisible => owner != null && owner.OtherMethodsAvailable &&
        owner.Route.Stage == PurificationChainStage.Extraction;

    public void RequireWorldInspection(bool required) { inspectAtWorldStation = required; }
    public bool IsResultOnly => inspectAtWorldStation;

    private void Awake() { if (owner != null) EnsureUi(); }

    public void Configure(PurificationBenchController2D bench, PlayerController movement,
        PlayerInteractor2D worldInteractor)
    {
        owner = bench ?? throw new ArgumentNullException(nameof(bench));
        player = movement;
        interactor = worldInteractor;
        EnsureUi();
        GetComponent<PurificationSamplePresenter2D>()?.Configure(this);
        Refresh();
    }

    public void Open()
    {
        if (IsOpen || owner == null || DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen) return;
        if (inspectAtWorldStation && owner.LastResult == null) return;
        EnsureUi();
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (interactor == null && player != null) interactor = player.GetComponent<PlayerInteractor2D>();
        oldPlayerEnabled = player != null && player.enabled;
        oldInteractorEnabled = interactor != null && interactor.enabled;
        if (player != null) player.enabled = false;
        if (interactor != null) interactor.enabled = false;
        ownsInput = IsOpen = true;
        openedFrame = Time.frameCount;
        focus = 0;
        selected = null;
        message = null;
        canvas.gameObject.SetActive(true);
        view = owner.RunState == PurificationBenchRunState.RecoveryCard ? PurificationPanelView.RecoveryCard :
            owner.LastResult != null || inspectAtWorldStation ? PurificationPanelView.Result : PurificationPanelView.Build;
        ApplyView();
        Refresh();
        if (view == PurificationPanelView.Result) RenderResult(owner.LastResult);
    }

    public void Close()
    {
        if (!IsOpen || owner != null && (owner.RunState == PurificationBenchRunState.StepPlayback ||
            owner.RunState == PurificationBenchRunState.RecoveryCard)) return;
        selected = null;
        IsOpen = false;
        if (canvas != null) canvas.gameObject.SetActive(false);
        RestoreInput();
    }

    public bool Select(PurificationPortId port)
    {
        if (!IsOpen || view != PurificationPanelView.Build || owner.RunState != PurificationBenchRunState.Editing ||
            !sockets.Contains(port)) return false;
        focus = sockets.IndexOf(port);
        if (IsOutput(port))
        {
            selected = port;
            message = "Selected " + Name(port) + ". Choose a collection input.";
            for (int i = 0; i < sockets.Count; i++)
                if (IsCompatible(port, sockets[i])) { focus = i; break; }
            Refresh();
            return true;
        }
        if (!selected.HasValue) return false;
        if (!owner.TryConnect(selected.Value, port, out var issue)) { message = issue; Refresh(); return false; }
        selected = null;
        message = "Connected. Choose another outlet or Send sample.";
        FocusNextMissing();
        Refresh();
        return true;
    }

    public void CancelSelection()
    {
        if (view == PurificationPanelView.Terms)
        { view = inspectAtWorldStation ? PurificationPanelView.Result : PurificationPanelView.Build; ApplyView(); return; }
        if (selected.HasValue) { selected = null; message = null; Refresh(); return; }
        Close();
    }

    public bool PressSend()
    {
        if (!IsOpen || view != PurificationPanelView.Build || selected.HasValue || owner == null) return false;
        if (owner.TrySend()) { view = PurificationPanelView.Result; ApplyView(); return true; }
        var state = owner.LastRouteValidation;
        if (state.Issue == PurificationRouteIssue.MissingLink)
        {
            int index = sockets.IndexOf(state.MissingOutput);
            if (index >= 0) focus = index;
            message = "Connect " + Name(state.MissingOutput) + " before sending.";
        }
        else if (state.Issue == PurificationRouteIssue.UnsetWash)
        {
            focus = sockets.Count + (state.MissingOutput == PurificationPortId.Extraction2In ? 1 : 0);
            message = "Choose a wash for " +
                (state.MissingOutput == PurificationPortId.Extraction2In ? "pass 2" : "pass 1") + ".";
        }
        else message = owner.CanRun ? "Complete the route first." : owner.GetObjectiveOnEntry();
        Refresh();
        return false;
    }

    public bool AdvanceStep()
    {
        if (!IsOpen || owner.RunState != PurificationBenchRunState.StepPlayback) return false;
        bool advanced = owner.AdvanceRunStep();
        if (advanced && owner.RunState == PurificationBenchRunState.AwaitingInspection)
            RenderResult(owner.LastResult);
        return advanced;
    }

    public void InspectResult()
    {
        if (!IsOpen || owner.RunState != PurificationBenchRunState.AwaitingInspection) return;
        owner.MarkResultInspected();
        if (owner.RunState == PurificationBenchRunState.RecoveryCard)
        { view = PurificationPanelView.RecoveryCard; ApplyView(); }
        else SetFooter(owner.LastResult.Success
            ? "Inspected. Esc closes; collect the retained crystals at the bench."
            : "Inspected. Esc closes; change one world switch and SEND again.");
    }

    public void MoveFocus(int direction)
    {
        if (!IsOpen || view != PurificationPanelView.Build) return;
        int total = sockets.Count + (owner.Route.Stage == PurificationChainStage.Extraction ? 2 : 0) +
            2 + (OtherMethodsVisible ? 1 : 0);
        focus = (focus + (direction >= 0 ? 1 : -1) + total) % total;
        message = null;
        Refresh();
    }

    public void ToggleTerms()
    {
        if (!IsOpen || owner.RunState != PurificationBenchRunState.Editing) return;
        view = view == PurificationPanelView.Terms ? PurificationPanelView.Build : PurificationPanelView.Terms;
        ApplyView();
        SetFooter(view == PurificationPanelView.Terms
            ? "Aqueous = water layer. Organic = solvent layer. Esc returns to the route."
            : "Arrows/WASD focus · E select/connect · Esc back");
    }

    public void RenderStep(PurificationStep step)
    {
        if (step == null) return;
        view = PurificationPanelView.Result;
        ApplyView();
        resultTitle.text = step.Caption;
        ShowCards(step.StreamsAfterStep);
        resultCause.text = "Follow each labeled stream to its outlet.";
        SetFooter("E continue to the next step");
    }

    public void RenderResult(PurificationChainResult evaluated)
    {
        if (evaluated == null) return;
        view = PurificationPanelView.Result;
        ApplyView();
        resultTitle.text = evaluated.Success ? "RESULT · ROUTE WORKED" : "RESULT · CHECK THE FRACTIONS";
        if (evaluated.Steps.Count > 0 &&
            evaluated.Steps[0].Station == PurificationStation.ExtractionPass1)
            ShowFractionCards(evaluated);
        else ShowCards(evaluated.Streams);
        resultCause.text = Cause(evaluated.Outcome);
        SetFooter(owner != null && owner.RunState == PurificationBenchRunState.AwaitingInspection
            ? "E inspect this result · Esc closes"
            : "Esc closes · change a world switch to retry");
    }

    public void ResetDisplay()
    {
        selected = null; message = null;
        view = inspectAtWorldStation ? PurificationPanelView.Result : PurificationPanelView.Build;
        ApplyView(); Refresh();
    }

    public Vector2 PositionFor(PurificationPortId port) => positions.TryGetValue(port, out var p) ? p : Vector2.zero;

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame || Keyboard.current == null ||
            DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen) return;
        var k = Keyboard.current;
        if (k.escapeKey.wasPressedThisFrame) { CancelSelection(); return; }
        if (owner.RunState == PurificationBenchRunState.RecoveryCard)
        {
            if (k.eKey.wasPressedThisFrame) { owner.AcknowledgeRecoveryCard(); if (owner.IsCompleted) Close(); }
            return;
        }
        if (owner.RunState == PurificationBenchRunState.StepPlayback)
        { if (k.eKey.wasPressedThisFrame) AdvanceStep(); return; }
        if (owner.RunState == PurificationBenchRunState.AwaitingInspection)
        {
            if (k.eKey.wasPressedThisFrame) InspectResult();
            return;
        }
        if (inspectAtWorldStation && view == PurificationPanelView.Result)
        {
            if (k.eKey.wasPressedThisFrame) Close();
            return;
        }
        if (view == PurificationPanelView.Terms)
        { if (k.eKey.wasPressedThisFrame) ToggleTerms(); return; }
        if (view != PurificationPanelView.Build) return;
        if (k.rightArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ||
            k.dKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) MoveFocus(1);
        else if (k.leftArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame ||
            k.aKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) MoveFocus(-1);
        if (k.eKey.wasPressedThisFrame) ActivateFocus();
    }

    private void ActivateFocus()
    {
        if (FocusedPort.HasValue) { Select(FocusedPort.Value); return; }
        int control = focus - sockets.Count;
        if (owner.Route.Stage == PurificationChainStage.Extraction)
        {
            if (control == 0) { CycleWash(1); return; }
            if (control == 1) { CycleWash(2); return; }
            control -= 2;
        }
        if (control == 0) PressSend();
        else if (control == 1) ToggleTerms();
        else if (control == 2 && OtherMethodsVisible)
        {
            var next = owner.Route.SourceMethod == PurificationSourceMethod.Extraction
                ? PurificationSourceMethod.Filter : owner.Route.SourceMethod == PurificationSourceMethod.Filter
                    ? PurificationSourceMethod.Distillation : PurificationSourceMethod.Extraction;
            owner.SetSourceMethod(next); Refresh();
        }
    }

    private void CycleWash(int pass)
    {
        var current = pass == 1 ? owner.Route.FirstWash : owner.Route.SecondWash;
        owner.SetWash(pass, current == PurificationWash.None ? PurificationWash.Bicarbonate :
            current == PurificationWash.Bicarbonate ? PurificationWash.Hydroxide : PurificationWash.Bicarbonate);
        Refresh();
    }

    private bool IsOutput(PurificationPortId port) => owner.Route.Stage == PurificationChainStage.Extraction
        ? port == PurificationPortId.Extraction1AqueousOut || port == PurificationPortId.Extraction2AqueousOut ||
          port == PurificationPortId.Extraction2OrganicOut
        : port == PurificationPortId.SourceOut || port == PurificationPortId.CoolOut ||
          port == PurificationPortId.FilterSolidOut || port == PurificationPortId.FilterLiquidOut;

    private bool IsCompatible(PurificationPortId output, PurificationPortId input)
    {
        if (owner.Route.Stage == PurificationChainStage.Extraction)
            return IsOutput(output) && !IsOutput(input);
        switch (output)
        {
            case PurificationPortId.SourceOut:
                return input == PurificationPortId.CoolIn || input == PurificationPortId.FilterIn ||
                       input == PurificationPortId.DirectReceiverIn;
            case PurificationPortId.CoolOut:
                return input == PurificationPortId.FilterIn || input == PurificationPortId.DirectReceiverIn;
            case PurificationPortId.FilterSolidOut:
                return input == PurificationPortId.AspirinProductIn;
            case PurificationPortId.FilterLiquidOut:
                return input == PurificationPortId.CoolIn || input == PurificationPortId.DirectReceiverIn ||
                       input == PurificationPortId.AspirinProductIn;
            default: return false;
        }
    }

    private void FocusNextMissing()
    {
        var validation = PurificationRouteValidator.Validate(owner.Route);
        if (validation.IsComplete)
        {
            focus = sockets.Count + (owner.Route.Stage == PurificationChainStage.Extraction ? 2 : 0);
            return;
        }
        if (validation.Issue == PurificationRouteIssue.UnsetWash)
        {
            focus = sockets.Count + (validation.MissingOutput == PurificationPortId.Extraction2In ? 1 : 0);
            return;
        }
        int missingIndex = sockets.IndexOf(validation.MissingOutput);
        if (missingIndex >= 0) { focus = missingIndex; return; }
        foreach (var output in sockets)
        {
            if (!IsOutput(output)) continue;
            bool linked = false;
            foreach (var link in owner.Route.Links) if (link.Output == output) linked = true;
            if (!linked) { focus = sockets.IndexOf(output); return; }
        }
        focus = sockets.Count;
    }

    private void Refresh()
    {
        if (owner == null || build == null) return;
        if (wash1 != null) wash1.text = "W1: " + owner.Route.FirstWash;
        if (wash2 != null) wash2.text = "W2: " + owner.Route.SecondWash;
        if (method != null) method.text = OtherMethodsVisible ? "OTHER: " + owner.Route.SourceMethod : "";
        if (methodFocus != null) methodFocus.gameObject.SetActive(OtherMethodsVisible);
        if (wash1Focus != null) wash1Focus.color = IsOpen && focus == sockets.Count ? FocusColor : ControlColor;
        if (wash2Focus != null) wash2Focus.color = IsOpen && focus == sockets.Count + 1 ? FocusColor : ControlColor;
        int controlStart = sockets.Count + (owner.Route.Stage == PurificationChainStage.Extraction ? 2 : 0);
        if (sendFocus != null) sendFocus.color = IsOpen && focus == controlStart ? FocusColor : new Color32(68, 125, 76, 255);
        if (termsFocus != null) termsFocus.color = IsOpen && focus == controlStart + 1 ? FocusColor : ControlColor;
        if (methodFocus != null) methodFocus.color = IsOpen && focus == controlStart + 2 ? FocusColor : ControlColor;
        foreach (var pair in images)
        {
            pair.Value.color = selected == pair.Key ? new Color32(45, 102, 219, 255) :
                IsOpen && FocusedPort == pair.Key ? FocusColor :
                selected.HasValue && IsCompatible(selected.Value, pair.Key) ? new Color32(66, 150, 124, 255) :
                sockets.Contains(pair.Key) ? Editable : Fixed;
            var outline = pair.Value.GetComponent<Outline>();
            if (outline != null) outline.enabled = IsOpen && FocusedPort == pair.Key;
        }
        if (lines != null)
        {
            for (int i = lines.childCount - 1; i >= 0; i--) DestroyUi(lines.GetChild(i).gameObject);
            foreach (var link in owner.Route.Links)
                if (positions.ContainsKey(link.Output) && positions.ContainsKey(link.Input))
                    Line(positions[link.Output], positions[link.Input],
                        link.Output == PurificationPortId.SourceOut && link.Input == PurificationPortId.Extraction1In ||
                        link.Output == PurificationPortId.Extraction1OrganicOut && link.Input == PurificationPortId.Extraction2In
                            ? new Color32(172, 188, 195, 255) : new Color32(86, 198, 199, 255));
        }
        SetFooter(!string.IsNullOrEmpty(message) ? message : FocusedPort.HasValue
            ? Name(FocusedPort.Value) + (IsOutput(FocusedPort.Value) ? " · E select" :
                selected.HasValue ? " · E connect" : " · select an outlet first")
            : FocusedControlName(controlStart));
    }

    private string FocusedControlName(int controlStart)
    {
        if (owner.Route.Stage == PurificationChainStage.Extraction && focus == sockets.Count) return "Pass 1 wash · E change";
        if (owner.Route.Stage == PurificationChainStage.Extraction && focus == sockets.Count + 1) return "Pass 2 wash · E change";
        if (focus == controlStart) return "Send sample · E run your route";
        if (focus == controlStart + 1) return "Chemistry terms · E read";
        if (focus == controlStart + 2 && OtherMethodsVisible) return "Other methods · E change";
        return "Arrows/WASD focus · E choose · Esc back";
    }

    private void ApplyView()
    {
        if (build != null) build.gameObject.SetActive(view == PurificationPanelView.Build);
        if (result != null) result.gameObject.SetActive(view == PurificationPanelView.Result);
        if (terms != null) terms.gameObject.SetActive(view == PurificationPanelView.Terms);
        if (recovery != null) recovery.gameObject.SetActive(view == PurificationPanelView.RecoveryCard);
    }

    private void ShowCards(IReadOnlyList<PurificationStream> streams)
    {
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].gameObject.SetActive(i < streams.Count);
            if (i < streams.Count) cards[i].text = Name(streams[i].Outlet) + "\n" +
                streams[i].Phase.ToString().ToUpperInvariant() + " · " + Contents(streams[i].Components) +
                "\n→ " + Name(streams[i].Destination);
        }
    }

    private void ShowFractionCards(PurificationChainResult evaluated)
    {
        PurificationPortId[] jars = {
            PurificationPortId.BenzoateJarIn,
            PurificationPortId.PhenoxideJarIn,
            PurificationPortId.MethylbenzeneJarIn
        };
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].gameObject.SetActive(i < jars.Length);
            if (i >= jars.Length) continue;
            PurificationFraction fraction = PurificationFractionMap.ForDestination(evaluated, jars[i]);
            cards[i].text = "JAR " + (char)('A' + i) + "\n" +
                (fraction.IsEmpty ? "EMPTY" : Contents(fraction.Components).ToUpperInvariant()) +
                "\n" + (fraction.Streams.Count > 1 ?
                    fraction.Streams.Count + " streams combined" : "Collected fraction");
        }
    }

    private void SetFooter(string value) { message = value; if (footer != null) footer.text = value; }

    private void EnsureUi()
    {
        if (canvas != null && (owner?.Route == null || builtStage == owner.Route.Stage) &&
            (!inspectAtWorldStation || canvas.transform.Find("BuildView") == null))
        {
            RestoreSavedSockets();
            EnsureReadableText();
            return;
        }
        if (canvas != null)
        {
            DestroyUi(canvas.gameObject);
            canvas = null;
            images.Clear(); sockets.Clear(); positions.Clear();
        }
        builtStage = owner.Route.Stage;
        var obj = new GameObject("BenchCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        obj.transform.SetParent(transform, false);
        canvas = obj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var scaler = obj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640, 360);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        var root = obj.GetComponent<RectTransform>();
        Stretch(root);
        Box(root, "Backdrop", 0, 0, 640, 360, Dark);
        Label(root, "Title", "SEPARATION BENCH", 0, 157, 590, 32, 20);
        build = inspectAtWorldStation ? null : Container(root, "BuildView");
        result = Container(root, "ResultView");
        terms = Container(root, "TermsView");
        recovery = Container(root, "RecoveryView");
        Box(root, "FooterBacking", 0, -162, 640, 36, Card);
        footer = Label(root, "FocusedPortFooter", "Arrows/WASD focus · E choose · Esc back", 0, -162, 610, 32, 16);
        if (!inspectAtWorldStation) BuildBuildView();
        BuildResultView(); BuildTermsView(); BuildRecoveryView();
        view = inspectAtWorldStation ? PurificationPanelView.Result : PurificationPanelView.Build;
        ApplyView();
        EnsureReadableText();
        obj.SetActive(false);
    }

    private void EnsureReadableText()
    {
        if (canvas == null) return;
        foreach (var label in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
            StyleBenchLabel(label);
    }

    internal static void StyleBenchLabel(TextMeshProUGUI label)
    {
        if (label == null) return;
        if (lightTextMaterial == null)
        {
            var source = label.fontSharedMaterial ?? TMP_Settings.defaultFontAsset.material;
            lightTextMaterial = new Material(source) { name = "Room 5 bench text" };
            lightTextMaterial.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
        }
        label.fontSharedMaterial = lightTextMaterial;
        label.color = Color.white;
    }

    private void RestoreSavedSockets()
    {
        if (canvas == null || images.Count != 0) return;
        if (build == null) build = canvas.transform.Find("BuildView") as RectTransform;
        if (build == null) return;
        if (builtStage == PurificationChainStage.Extraction)
        {
            RestoreSocket(PurificationPortId.SourceOut, false);
            RestoreSocket(PurificationPortId.Extraction1In, false);
            RestoreSocket(PurificationPortId.Extraction1OrganicOut, false);
            RestoreSocket(PurificationPortId.Extraction2In, false);
            RestoreSocket(PurificationPortId.Extraction1AqueousOut, true);
            RestoreSocket(PurificationPortId.BenzoateJarIn, true);
            RestoreSocket(PurificationPortId.Extraction2AqueousOut, true);
            RestoreSocket(PurificationPortId.PhenoxideJarIn, true);
            RestoreSocket(PurificationPortId.Extraction2OrganicOut, true);
            RestoreSocket(PurificationPortId.MethylbenzeneJarIn, true);
        }
        else
        {
            RestoreSocket(PurificationPortId.SourceOut, true);
            RestoreSocket(PurificationPortId.CoolIn, true);
            RestoreSocket(PurificationPortId.CoolOut, true);
            RestoreSocket(PurificationPortId.FilterIn, true);
            RestoreSocket(PurificationPortId.FilterSolidOut, true);
            RestoreSocket(PurificationPortId.FilterLiquidOut, true);
            RestoreSocket(PurificationPortId.DirectReceiverIn, true);
            RestoreSocket(PurificationPortId.AspirinProductIn, true);
        }
    }

    private void RestoreSocket(PurificationPortId port, bool focusable)
    {
        var item = build.Find(port.ToString()) as RectTransform;
        if (item == null) return;
        var graphic = item.GetComponent<Image>();
        if (graphic == null) return;
        images[port] = graphic;
        if (focusable) EnsureFocusOutline(graphic);
        positions[port] = item.anchoredPosition;
        if (focusable) sockets.Add(port);
    }

    private void BuildBuildView()
    {
        lines = Container(build, "ConnectionLines");
        if (owner.Route.Stage == PurificationChainStage.Extraction)
        {
            Socket(PurificationPortId.SourceOut, "SOURCE", -260, 69, false);
            Socket(PurificationPortId.Extraction1In, "PASS 1", -155, 69, false);
            Socket(PurificationPortId.Extraction1OrganicOut, "ORGANIC", -70, 69, false);
            Socket(PurificationPortId.Extraction2In, "PASS 2", 24, 69, false);
            Socket(PurificationPortId.Extraction1AqueousOut, "WATER 1", -113, 12, true);
            Socket(PurificationPortId.BenzoateJarIn, "JAR A", 232, 94, true);
            Socket(PurificationPortId.Extraction2AqueousOut, "WATER 2", 52, 12, true);
            Socket(PurificationPortId.PhenoxideJarIn, "JAR B", 232, 22, true);
            Socket(PurificationPortId.Extraction2OrganicOut, "ORGANIC", 52, -39, true);
            Socket(PurificationPortId.MethylbenzeneJarIn, "JAR C", 232, -50, true);
            wash1Focus = Box(build, "Wash1Focus", -125, -91, 150, 30, ControlColor);
            wash2Focus = Box(build, "Wash2Focus", 42, -91, 150, 30, ControlColor);
            wash1 = Label(build, "Wash1", "W1: choose", -125, -91, 150, 30, 16);
            wash2 = Label(build, "Wash2", "W2: choose", 42, -91, 150, 30, 16);
            methodFocus = Box(build, "OtherMethodsFocus", 45, -123, 180, 26, ControlColor);
            method = Label(build, "OtherMethods", "", 45, -123, 180, 26, 16);
            Label(build, "JarHeading", "COLLECTION JARS", 232, 123, 165, 26, 16);
        }
        else
        {
            Socket(PurificationPortId.SourceOut, "SOURCE", -258, 59, true);
            Socket(PurificationPortId.CoolIn, "COOL", -124, 96, true);
            Socket(PurificationPortId.CoolOut, "COOL OUT", -124, 32, true);
            Socket(PurificationPortId.FilterIn, "FILTER", 24, 96, true);
            Socket(PurificationPortId.FilterSolidOut, "SOLID", 25, 21, true);
            Socket(PurificationPortId.FilterLiquidOut, "LIQUID", 25, -36, true);
            Socket(PurificationPortId.DirectReceiverIn, "RECEIVER", 227, -53, true);
            Socket(PurificationPortId.AspirinProductIn, "PRODUCT", 227, 77, true);
            Label(build, "AspirinCue", "One vial · connect stations and choose what to collect",
                0, -98, 550, 30, 16);
        }
        termsFocus = Box(build, "TermsFocus", -240, -123, 150, 26, ControlColor);
        Label(build, "TermsAction", "TERMS (E)", -240, -123, 150, 26, 16);
        sendFocus = Box(build, "SendSample", 250, -122, 124, 36, new Color32(68, 125, 76, 255));
        Label(build, "SendText", "SEND SAMPLE", 250, -122, 120, 32, 16);
    }

    private void BuildResultView()
    {
        resultTitle = Label(result, "ResultTitle", "Follow the stream", 0, 99, 590, 64, 18);
        cards = new TextMeshProUGUI[3];
        for (int i = 0; i < 3; i++)
        {
            float x = -202 + i * 202;
            Box(result, "FractionCard" + i, x, -10, 188, 116, Card);
            cards[i] = Label(result, "FractionCardText" + i, "", x, -10, 178, 106, 16);
        }
        resultCause = Label(result, "OutcomeCause", "", 0, -106, 590, 62, 16);
    }

    private void BuildTermsView()
    {
        Box(terms, "TermsCard", 0, 0, 570, 245, Card);
        Label(terms, "TermsTitle", "WHAT DO THESE TERMS MEAN?", 0, 94, 530, 36, 20);
        Label(terms, "TermsText",
            "Aqueous: the water layer.\nOrganic: the solvent layer.\nRetained solid: crystals held on a filter.\nFiltrate: liquid that passes through a filter.",
            0, -5, 520, 155, 18);
    }

    private void BuildRecoveryView()
    {
        Box(recovery, "RecoveryCard", 0, 0, 570, 245, Card);
        Label(recovery, "RecoveryTitle", "WHAT WOULD HAPPEN NEXT?", 0, 92, 530, 38, 20);
        Label(recovery, "RecoveryExplanation",
            "The water fractions contain benzoate and phenoxide ions. Acidifying them separately gives neutral benzoic acid and phenol. Further isolation is still needed; these jars are not pure recovered compounds.\n\nE · acknowledge",
            0, -12, 520, 175, 18);
    }

    private void Socket(PurificationPortId port, string shortName, float x, float y, bool focusable)
    {
        images[port] = Box(build, port.ToString(), x, y, 84, 32, focusable ? Editable : Fixed);
        if (focusable) EnsureFocusOutline(images[port]);
        positions[port] = new Vector2(x, y);
        if (focusable) sockets.Add(port);
        Label(build, port + "Label", shortName, x, y, 82, 30, 16);
    }

    private static void EnsureFocusOutline(Image graphic)
    {
        var outline = graphic.GetComponent<Outline>();
        if (outline == null) outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectColor = FocusColor;
        outline.effectDistance = new Vector2(3f, -3f);
        outline.useGraphicAlpha = false;
        outline.enabled = false;
    }

    private void Line(Vector2 start, Vector2 end, Color color)
    {
        Vector2 delta = end - start;
        var image = Box(lines, "RouteLine", (start.x + end.x) / 2, (start.y + end.y) / 2,
            delta.magnitude, 3, color);
        image.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    private static RectTransform Container(RectTransform parent, string name)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false); Stretch(rect); return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
    }

    private static Image Box(RectTransform parent, string name, float x, float y, float width,
        float height, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height);
        var image = obj.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI Label(RectTransform parent, string name, string text,
        float x, float y, float width, float height, float size)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height);
        var label = obj.GetComponent<TextMeshProUGUI>();
        label.text = text; label.fontSize = size; label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center; label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false; return label;
    }

    private static void DestroyUi(GameObject target)
    { if (Application.isPlaying) Destroy(target); else DestroyImmediate(target); }

    private static string Name(PurificationPortId port)
    {
        switch (port)
        {
            case PurificationPortId.Extraction1AqueousOut: return "Pass 1 water outlet";
            case PurificationPortId.Extraction2AqueousOut: return "Pass 2 water outlet";
            case PurificationPortId.Extraction2OrganicOut: return "Final organic outlet";
            case PurificationPortId.BenzoateJarIn: return "Benzoate jar A";
            case PurificationPortId.PhenoxideJarIn: return "Phenoxide jar B";
            case PurificationPortId.MethylbenzeneJarIn: return "Organic jar C";
            case PurificationPortId.FilterSolidOut: return "Retained-solid outlet";
            case PurificationPortId.FilterLiquidOut: return "Liquid-filtrate outlet";
            case PurificationPortId.AspirinProductIn: return "Product vessel";
            case PurificationPortId.DirectReceiverIn: return "Direct receiver";
            case PurificationPortId.CoolOut: return "Cooling outlet";
            case PurificationPortId.SourceOut: return "Sample source outlet";
            default: return port.ToString();
        }
    }

    private static string Contents(PurificationComponent c)
    {
        if (c == PurificationComponent.None) return "empty";
        var names = new List<string>();
        if ((c & PurificationComponent.Aspirin) != 0) names.Add("aspirin");
        if ((c & PurificationComponent.SolubleImpurity) != 0) names.Add("soluble material");
        if ((c & PurificationComponent.BenzoicAcid) != 0) names.Add("benzoic acid");
        if ((c & PurificationComponent.Phenol) != 0) names.Add("phenol");
        if ((c & PurificationComponent.Methylbenzene) != 0) names.Add("methylbenzene");
        if ((c & PurificationComponent.Benzoate) != 0) names.Add("benzoate");
        if ((c & PurificationComponent.Phenoxide) != 0) names.Add("phenoxide");
        return string.Join(" + ", names.ToArray());
    }

    private static string Cause(PurificationOutcome outcome)
    {
        switch (outcome)
        {
            case PurificationOutcome.AspirinIsolated: return "Crystals stayed on the filter. Inspect them, then collect the solid.";
            case PurificationOutcome.NoCrystalsAtFilter: return "Aspirin was still dissolved when it reached the filter.";
            case PurificationOutcome.UnseparatedSlurry: return "Crystals and liquid entered the receiver together.";
            case PurificationOutcome.UnseparatedLiquid: return "Liquid reached the receiver without isolation.";
            case PurificationOutcome.FiltrateCollected: return "Collected liquid is filtrate; crystals stayed on the filter.";
            case PurificationOutcome.FilterBeforeCooling: return "Crystals formed after the filter, so the cooled slurry was never filtered to isolate them.";
            case PurificationOutcome.MixedProductCollected: return "Both filter outlets entered the vessel, mixing crystals with filtrate again.";
            case PurificationOutcome.StrongBaseFirst: return "Strong base pulled both acidic compounds into one water fraction.";
            case PurificationOutcome.WeakBaseTwice: return "Phenol stayed with methylbenzene after a second weak wash.";
            case PurificationOutcome.WrongFractionLabels: return "A jar label does not match the actual fraction it received.";
            case PurificationOutcome.FilterRetainsNothing: return "No solid was retained; all three compounds passed through.";
            case PurificationOutcome.DistillationLeavesMixedResidue: return "Solvent left, but benzoic acid and phenol stayed together.";
            default: return "Three labeled fractions reached their jars. Inspect them to continue.";
        }
    }

    private void RestoreInput()
    {
        if (!ownsInput) return;
        if (player != null) player.enabled = oldPlayerEnabled;
        if (interactor != null)
        {
            interactor.SuppressInteractionForCurrentFrame();
            interactor.enabled = oldInteractorEnabled;
        }
        ownsInput = false;
    }
    private void OnDisable() { RestoreInput(); }
    private void OnDestroy() { RestoreInput(); }
}
