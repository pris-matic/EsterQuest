using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class PurificationBenchPresentationTests
{
    private GameObject root;
    private LevelProgressionManager progress;
    private PurificationBenchController2D bench;
    private PurificationResultSample2D jar;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room5ResultHandoffFixture");
        progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
        var selection = root.AddComponent<PuzzleSelectionManager>();
        typeof(PuzzleSelectionManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(selection, null);
        var bay = new GameObject("Room5_Level2");
        bay.transform.SetParent(root.transform);
        var presenter = bay.AddComponent<PurificationBenchFakePresenter>();
        bench = bay.AddComponent<PurificationBenchController2D>();
        bench.Configure(PurificationChainStage.Extraction, "room5_level2", presenter);
        progress.SetCurrentLocation("room5", "room5_level2");
        var shelf = new GameObject("WorkupResultShelf");
        shelf.transform.SetParent(bay.transform);
        shelf.AddComponent<BoxCollider2D>().isTrigger = true;
        jar = shelf.AddComponent<PurificationResultSample2D>();
        jar.Configure(bench, null, null);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(root);
    }

    private void CorrectWorkup()
    {
        bench.WorkupChoices.SetPreFilter(WorkupUseChoice.Bypass);
        bench.WorkupChoices.SetWash(WorkupWashChoice.Bicarbonate);
        bench.WorkupChoices.SetOutlet(WorkupOutletChoice.Organic);
        bench.WorkupChoices.SetDrying(WorkupUseChoice.Use);
        bench.WorkupChoices.SetDistillation(WorkupUseChoice.Bypass);
    }

    private void Run()
    {
        CorrectWorkup();
        Assert.That(bench.TrySend(), Is.True);
        while (bench.RunState == PurificationBenchRunState.StepPlayback)
            Assert.That(bench.AdvanceRunStep(), Is.True);
    }

    [Test]
    public void PhysicalJarCanBeSelectedOnlyAfterPlayback()
    {
        jar.Interact(null);
        Assert.That(PuzzleSelectionManager.Instance.SelectedObject, Is.Null);
        Run();
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.AwaitingInspection));
        jar.Interact(null);
        Assert.That(PuzzleSelectionManager.Instance.SelectedObject, Is.SameAs(jar));
        Assert.That(jar.SelectedSample, Is.SameAs(bench.CurrentSample));
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.AwaitingPresentation));
        Assert.That(bench.IsCompleted, Is.False);
    }

    [Test]
    public void ResetInvalidatesSelectedJarAndClearsWorldSelection()
    {
        Run();
        jar.Interact(null);
        PurificationResultSample selected = jar.SelectedSample;
        bench.ResetTrial();
        typeof(PurificationResultSample2D).GetMethod("Refresh",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(jar, null);
        Assert.That(selected.IsCurrent, Is.False);
        Assert.That(jar.SelectedSample, Is.Null);
        Assert.That(PuzzleSelectionManager.Instance.SelectedObject, Is.Null);
        Assert.That(bench.BeginPresentation(selected.RunVersion), Is.False);
    }

    [Test]
    public void CorrectJarCannotClearTheBayBeforeChemistFinishes()
    {
        Run();
        jar.Interact(null);
        Assert.That(bench.BeginPresentation(jar.SelectedSample.RunVersion), Is.True);
        Assert.That(progress.IsLevelCleared("room5_level2"), Is.False);
        Assert.That(bench.FinishPresentation(jar.SelectedSample.RunVersion), Is.True);
        Assert.That(progress.IsLevelCleared("room5_level2"), Is.True);
    }

    [Test]
    public void AnotherBaysTableRejectsThisResultJar()
    {
        Run();
        jar.Interact(null);
        var other = new GameObject("OtherBay");
        other.transform.SetParent(root.transform);
        var otherPresenter = other.AddComponent<PurificationBenchFakePresenter>();
        var otherBench = other.AddComponent<PurificationBenchController2D>();
        otherBench.Configure(PurificationChainStage.AspirinIsolation,
            "room5_level1", otherPresenter);
        var tableObject = new GameObject("OtherTable");
        tableObject.transform.SetParent(other.transform);
        tableObject.AddComponent<BoxCollider2D>();
        var table = tableObject.AddComponent<Room5InspectionTable2D>();
        table.Configure(otherBench, null);
        table.Interact(null);
        Assert.That(PuzzleSelectionManager.Instance.SelectedObject, Is.SameAs(jar));
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.AwaitingPresentation));
    }
}
