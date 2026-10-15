using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PurificationBenchPresentationTests
{
    GameObject root;
    GameObject playerObject;
    LevelProgressionManager progress;
    PurificationBenchController2D bench;
    PurificationBenchPanel2D panel;
    PurificationSamplePresenter2D presenter;
    PlayerController player;
    PlayerInteractor2D interactor;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room5PresentationTest");
        progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(progress, null);
        bench = root.AddComponent<PurificationBenchController2D>();
        presenter = root.AddComponent<PurificationSamplePresenter2D>();
        panel = root.AddComponent<PurificationBenchPanel2D>();
        playerObject = new GameObject("Room5PresentationPlayer");
        player = playerObject.AddComponent<PlayerController>();
        interactor = playerObject.AddComponent<PlayerInteractor2D>();
        bench.Configure(PurificationChainStage.Extraction, "room5_level2", presenter);
        progress.SetCurrentLocation("room5", "room5_level2");
        panel.Configure(bench, player, interactor);
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(playerObject);
        UnityEngine.Object.DestroyImmediate(root);
    }

    void ConnectExtraction()
    {
        bench.SetWash(1, PurificationWash.Bicarbonate);
        bench.SetWash(2, PurificationWash.Hydroxide);
        Assert.That(bench.TryConnect(PurificationPortId.Extraction1AqueousOut, PurificationPortId.BenzoateJarIn, out _), Is.True);
        Assert.That(bench.TryConnect(PurificationPortId.Extraction2AqueousOut, PurificationPortId.PhenoxideJarIn, out _), Is.True);
        Assert.That(bench.TryConnect(PurificationPortId.Extraction2OrganicOut, PurificationPortId.MethylbenzeneJarIn, out _), Is.True);
    }

    [Test]
    public void BenchCloseUpTypeExists()
    {
        Type panel = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            panel = assembly.GetType("PurificationBenchPanel2D");
            if (panel != null) break;
        }
        Assert.That(panel, Is.Not.Null, "The on-demand Room 5 bench close-up is missing.");
    }

    [Test]
    public void OpeningAndClosingOwnsPlayerInputAndRestoresPriorState()
    {
        Assert.That(panel.IsOpen, Is.False);
        player.enabled = true;
        interactor.enabled = false;
        panel.Open();
        Assert.That(panel.IsOpen, Is.True);
        Assert.That(player.enabled, Is.False);
        Assert.That(interactor.enabled, Is.False);
        panel.Close();
        Assert.That(player.enabled, Is.True);
        Assert.That(interactor.enabled, Is.False);
    }

    [Test]
    public void ExtractionShowsTenEndpointsButFocusSkipsTheFourFixedOnes()
    {
        panel.Open();
        Assert.That(panel.VisibleEndpointCount, Is.EqualTo(10));
        Assert.That(panel.FocusableSocketCount, Is.EqualTo(6));
        for (int i = 0; i < 9; i++)
        {
            Assert.That(panel.FocusedPort, Is.Not.EqualTo(PurificationPortId.SourceOut));
            Assert.That(panel.FocusedPort, Is.Not.EqualTo(PurificationPortId.Extraction1In));
            Assert.That(panel.FocusedPort, Is.Not.EqualTo(PurificationPortId.Extraction1OrganicOut));
            Assert.That(panel.FocusedPort, Is.Not.EqualTo(PurificationPortId.Extraction2In));
            panel.MoveFocus(1);
        }
    }

    [Test]
    public void TwoDeliberateSelectionsConnectOneLinkAndCanReplaceIt()
    {
        panel.Open();
        Assert.That(panel.Select(PurificationPortId.Extraction1AqueousOut), Is.True);
        Assert.That(panel.SelectedOutput, Is.EqualTo(PurificationPortId.Extraction1AqueousOut));
        Assert.That(panel.Select(PurificationPortId.BenzoateJarIn), Is.True);
        Assert.That(panel.SelectedOutput, Is.Null);
        Assert.That(bench.Route.Links, Has.Some.Matches<PurificationLink>(
            x => x.Output == PurificationPortId.Extraction1AqueousOut && x.Input == PurificationPortId.BenzoateJarIn));
        panel.Select(PurificationPortId.Extraction1AqueousOut);
        panel.Select(PurificationPortId.PhenoxideJarIn);
        Assert.That(bench.Route.Links, Has.Some.Matches<PurificationLink>(
            x => x.Output == PurificationPortId.Extraction1AqueousOut && x.Input == PurificationPortId.PhenoxideJarIn));
        Assert.That(bench.Route.Links, Has.None.Matches<PurificationLink>(
            x => x.Output == PurificationPortId.Extraction1AqueousOut && x.Input == PurificationPortId.BenzoateJarIn));
    }

    [Test]
    public void IncompleteSendNamesAndFocusesTheMissingLink()
    {
        panel.Open();
        Assert.That(panel.PressSend(), Is.False);
        Assert.That(panel.FocusedPort, Is.EqualTo(PurificationPortId.Extraction1AqueousOut));
        Assert.That(panel.FooterText.ToLowerInvariant(), Does.Contain("first").Or.Contain("pass 1"));
        Assert.That(bench.FailedAttempts, Is.Zero);
    }

    [Test]
    public void RunPlaybackBlocksLinkEditsAndSeparatesBuildFromResult()
    {
        ConnectExtraction();
        panel.Open();
        Assert.That(panel.PressSend(), Is.True);
        Assert.That(panel.Select(PurificationPortId.Extraction1AqueousOut), Is.False);
        panel.Close();
        Assert.That(panel.IsOpen, Is.True, "Escape must not discard a step in progress.");
        Assert.That(panel.AdvanceStep(), Is.True);
        Assert.That(panel.AdvanceStep(), Is.True);
        Assert.That(panel.View, Is.EqualTo(PurificationPanelView.Result));
        Assert.That(panel.GetComponentInChildren<CanvasScaler>(true).referenceResolution,
            Is.EqualTo(new Vector2(640, 360)));
    }

    [Test]
    public void TermsAndAlternativeMethodsStayOffTheInitialBuildView()
    {
        panel.Open();
        Assert.That(panel.OtherMethodsVisible, Is.False);
        panel.ToggleTerms();
        Assert.That(panel.View, Is.EqualTo(PurificationPanelView.Terms));
        Assert.That(panel.FooterText.ToLowerInvariant(), Does.Contain("aqueous"));
        panel.ToggleTerms();
        Assert.That(panel.View, Is.EqualTo(PurificationPanelView.Build));
    }

    [Test]
    public void VisibleTextUsesReadableReferenceSizes()
    {
        panel.Open();
        var labels = panel.GetComponentsInChildren<TextMeshProUGUI>(true);
        Assert.That(labels.Length, Is.GreaterThan(10));
        foreach (var label in labels)
            Assert.That(label.fontSize, Is.GreaterThanOrEqualTo(16), label.gameObject.name);
    }

    [Test]
    public void PresenterInvokesEachStepCallbackOnceAndNamesItsStreams()
    {
        ConnectExtraction();
        panel.Open();
        var result = PurificationChainEvaluator.Evaluate(bench.Route);
        int callbacks = 0;
        presenter.ShowStep(result.Steps[0], () => callbacks++);
        Assert.That(callbacks, Is.EqualTo(1));
        Assert.That(presenter.VisibleStreamLabels, Is.GreaterThanOrEqualTo(2));
        Assert.That(panel.transform.Find("BenchCanvas/ResultView/ResultTitle")
            .GetComponent<TextMeshProUGUI>().text, Does.Contain("Pass 1"));
        Assert.That(panel.FooterText, Is.EqualTo("E continue to the next step"));
    }

    [Test]
    public void OneStepAspirinRouteFocusesSendInsteadOfUnusedStations()
    {
        bench.Configure(PurificationChainStage.AspirinIsolation, "room5_level1", presenter);
        progress.SetCurrentLocation("room5", "room5_level1");
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        panel.Configure(bench, player, interactor);
        panel.Open();
        Assert.That(panel.VisibleEndpointCount, Is.EqualTo(8));
        Assert.That(panel.Select(PurificationPortId.SourceOut), Is.True);
        Assert.That(panel.Select(PurificationPortId.DirectReceiverIn), Is.True);
        Assert.That(panel.FocusedPort, Is.Null, "The unused cooling and filter outlets are not part of this route.");
        Assert.That(panel.PressSend(), Is.True);
    }

    [Test]
    public void ChoosingRetainedSolidHighlightsOnlyTheProductVessel()
    {
        bench.Configure(PurificationChainStage.AspirinIsolation, "room5_level1", presenter);
        progress.SetCurrentLocation("room5", "room5_level1");
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        panel.Configure(bench, player, interactor);
        panel.Open();
        panel.Select(PurificationPortId.FilterSolidOut);
        Assert.That(panel.FocusedPort, Is.EqualTo(PurificationPortId.AspirinProductIn));
        var coolInput = panel.transform.Find("BenchCanvas/BuildView/CoolIn")?.GetComponent<Image>();
        var productInput = panel.transform.Find("BenchCanvas/BuildView/AspirinProductIn")?.GetComponent<Image>();
        Assert.That(productInput, Is.Not.Null);
        Assert.That(coolInput, Is.Not.Null);
        Assert.That(productInput.color, Is.Not.EqualTo(coolInput.color));
    }

    [Test]
    public void FocusRemainsVisibleWhenItReturnsToTheSelectedOutlet()
    {
        panel.Open();
        Assert.That(panel.Select(PurificationPortId.Extraction1AqueousOut), Is.True);
        Assert.That(panel.FocusedPort, Is.EqualTo(PurificationPortId.BenzoateJarIn));
        panel.MoveFocus(-1);
        Assert.That(panel.FocusedPort, Is.EqualTo(PurificationPortId.Extraction1AqueousOut));
        var socket = panel.transform.Find("BenchCanvas/BuildView/Extraction1AqueousOut")
            ?.GetComponent<Image>();
        Assert.That(socket, Is.Not.Null);
        Assert.That((Color32)socket.color, Is.EqualTo(new Color32(45, 102, 219, 255)),
            "The selected outlet should keep its selected fill.");
        var focusOutline = socket.GetComponent<Outline>();
        Assert.That(focusOutline, Is.Not.Null);
        Assert.That(focusOutline.enabled, Is.True,
            "Keyboard focus needs a visible outline even when the socket is selected.");
        Assert.That(panel.FooterText.ToLowerInvariant(), Does.Contain("select"));
        Assert.That(panel.FooterText.ToLowerInvariant(), Does.Not.Contain("connect"));
        panel.MoveFocus(1);
        Assert.That(focusOutline.enabled, Is.False);
    }

    [Test]
    public void ClosingAfterRecoveryAcknowledgementSuppressesItsEPressForWorldInteraction()
    {
        ConnectExtraction();
        panel.Open();
        Assert.That(panel.PressSend(), Is.True);
        while (bench.RunState == PurificationBenchRunState.StepPlayback)
            Assert.That(panel.AdvanceStep(), Is.True);
        panel.InspectResult();
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.RecoveryCard));
        bench.AcknowledgeRecoveryCard();
        panel.Close();
        Assert.That(panel.IsOpen, Is.False);
        Assert.That(interactor.enabled, Is.True);
        var field = typeof(PlayerInteractor2D).GetField("suppressInteractionFrame",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null);
        Assert.That(field.GetValue(interactor), Is.EqualTo(Time.frameCount));
    }

    [Test]
    public void WashAndSendControlsHaveVisibleKeyboardFocus()
    {
        panel.Open();
        for (int i = 0; i < 6; i++) panel.MoveFocus(1);
        Assert.That(panel.FocusedPort, Is.Null);
        var washFocus = panel.transform.Find("BenchCanvas/BuildView/Wash1Focus")?.GetComponent<Image>();
        Assert.That(washFocus, Is.Not.Null, "The first wash selector needs a visible focus block.");
        Assert.That((Color32)washFocus.color, Is.EqualTo(new Color32(244, 199, 65, 255)));
        panel.MoveFocus(1); panel.MoveFocus(1);
        var sendFocus = panel.transform.Find("BenchCanvas/BuildView/SendSample")?.GetComponent<Image>();
        Assert.That((Color32)sendFocus.color, Is.EqualTo(new Color32(244, 199, 65, 255)));
    }

    [Test]
    public void WorldBenchOpensOnlyInItsActiveBay()
    {
        var world = new GameObject("WorldBench");
        try
        {
            var interaction = world.AddComponent<PurificationBenchInteractable2D>();
            interaction.Configure(bench, panel);
            progress.SetCurrentLocation("room5", "room5_level1");
            interaction.Interact(null);
            Assert.That(panel.IsOpen, Is.False);
            progress.SetCurrentLocation("room5", "room5_level2");
            interaction.Interact(null);
            Assert.That(panel.IsOpen, Is.True);
        }
        finally { UnityEngine.Object.DestroyImmediate(world); }
    }

    [Test]
    public void WorldProductCollectionNeedsAnInspectedAspirinResult()
    {
        bench.Configure(PurificationChainStage.AspirinIsolation, "room5_level1", presenter);
        progress.SetCurrentLocation("room5", "room5_level1");
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        var world = new GameObject("ProductVessel");
        try
        {
            var collector = world.AddComponent<PurificationProductCollector2D>();
            collector.Configure(bench);
            Assert.That(bench.TryConnect(PurificationPortId.SourceOut, PurificationPortId.CoolIn, out _), Is.True);
            Assert.That(bench.TryConnect(PurificationPortId.CoolOut, PurificationPortId.FilterIn, out _), Is.True);
            Assert.That(bench.TryConnect(PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn, out _), Is.True);
            Assert.That(bench.TrySend(), Is.True);
            while (bench.RunState == PurificationBenchRunState.StepPlayback)
                Assert.That(bench.AdvanceRunStep(), Is.True);
            collector.Interact(null);
            Assert.That(bench.IsCompleted, Is.False);
            bench.MarkResultInspected();
            collector.Interact(null);
            Assert.That(bench.IsCompleted, Is.True);
        }
        finally { UnityEngine.Object.DestroyImmediate(world); }
    }
}
