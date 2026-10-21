using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class AspirinTrialWorldInteractionTests
{
    private GameObject root;
    private LevelProgressionManager progress;
    private AspirinTrialController2D trial;
    private BoxCollider2D movement;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room 6 trial fixture");
        progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
        progress.SetCurrentLocation("room6", "room6_level1");
        trial = Child("Trial").AddComponent<AspirinTrialController2D>();
        movement = Child("Movement bounds").AddComponent<BoxCollider2D>();
        movement.isTrigger = true;
        movement.size = new Vector2(30f, 20f);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
    }

    [Test]
    public void WrongStarterCanOccupyDockAndReplacementReturnsFirstModelHome()
    {
        AspirinTrialDock2D dock = Child("Starter dock")
            .AddComponent<AspirinTrialDock2D>();
        dock.Configure(trial, true, null);
        dock.transform.position = new Vector3(5f, 0f);
        AspirinTrialModel2D wrong = Model("Benzoic acid", new Vector2(-4f, 2f),
            AspirinTrialStarter.BenzoicAcid);
        AspirinTrialModel2D correct = Model("Salicylic acid", new Vector2(-3f, 2f),
            AspirinTrialStarter.SalicylicAcid);

        Assert.That(dock.TryAccept(wrong), Is.True);
        Assert.That(trial.State.Starter, Is.EqualTo(AspirinTrialStarter.BenzoicAcid));
        Assert.That(wrong.transform.position.x, Is.EqualTo(5f).Within(0.01f));
        Assert.That(dock.TryAccept(correct), Is.True);
        Assert.That(dock.Occupant, Is.SameAs(correct));
        Assert.That(trial.State.Starter, Is.EqualTo(AspirinTrialStarter.SalicylicAcid));
        Assert.That(wrong.transform.position, Is.EqualTo(wrong.Home));
    }

    [Test]
    public void SuitableJarPresentedWithoutInkClaimCannotClearLevel()
    {
        AspirinTrialState state = trial.State;
        state.SetStarter(AspirinTrialStarter.SalicylicAcid);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.SetHeaterDocked(true);
        Assert.That(state.TryRun(out _), Is.True);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        var story = Child("Narrative").AddComponent<AspirinTrialNarrative2D>();
        story.Configure(trial, null);

        Assert.That(story.Present().Status,
            Is.EqualTo(AspirinTrialReviewStatus.MissingClaim));
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.False,
            "Presenting a correct jar cannot skip Mentor's completed claim dialogue.");
    }

    [Test]
    public void ObjectiveAdvancesOnlyWhenEachStationFinishesAndReturnsOnInvalidation()
    {
        AspirinTrialState state = trial.State;
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 1:"));

        state.SetStarter(AspirinTrialStarter.SalicylicAcid);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 1:"));
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 2:"));

        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.SetHeaterDocked(true);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 2:"));
        Assert.That(state.TryRun(out _), Is.True);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 3:"));

        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 3:"));
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 4:"));

        state.SetOutlet(AspirinTrialOutlet.Filtrate);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 3:"));
        state.SetStarter(AspirinTrialStarter.None);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 1:"));
    }

    [Test]
    public void IntermediateChoicesDoNotEmitAnotherObjectiveUpdate()
    {
        JournalManager journal = Child("Journal").AddComponent<JournalManager>();
        typeof(JournalManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(journal, null);
        journal.SetObjective(trial.GetObjectiveOnEntry());
        int updates = 0;
        journal.OnObjectiveUpdated += _ => updates++;

        trial.SetStarter(AspirinTrialStarter.SalicylicAcid);
        Assert.That(updates, Is.Zero, "One dock is still part of Station 1.");
        trial.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(updates, Is.EqualTo(1), "Filling both docks starts Station 2.");
        trial.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        trial.SetHeater(true);
        Assert.That(updates, Is.EqualTo(1), "Station 2 choices should not repeat its objective.");
        Assert.That(trial.Run(), Is.True);
        Assert.That(updates, Is.EqualTo(2), "Producing a vial starts Station 3.");
    }

    private AspirinTrialModel2D Model(string name, Vector2 home,
        AspirinTrialStarter starter)
    {
        GameObject model = Child(name);
        model.transform.position = home;
        model.AddComponent<BoxCollider2D>();
        model.AddComponent<Rigidbody2D>();
        model.AddComponent<PushableObject>();
        AspirinTrialModel2D script = model.AddComponent<AspirinTrialModel2D>();
        script.Configure(trial, starter, AspirinTrialPartner.None,
            "Inspection structure", movement, null);
        return script;
    }
    private GameObject Child(string name)
    {
        var item = new GameObject(name);
        item.transform.SetParent(root.transform);
        return item;
    }
}
