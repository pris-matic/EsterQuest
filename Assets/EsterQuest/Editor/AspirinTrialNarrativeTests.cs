using System.IO;
using System.Reflection;
using Ink.Runtime;
using NUnit.Framework;
using UnityEngine;

public sealed class AspirinTrialNarrativeTests
{
    private GameObject root;
    private LevelProgressionManager progress;
    private AspirinTrialController2D trial;
    private AspirinTrialNarrative2D narrative;
    private InkDialogueController ink;
    private Story story;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room 6 claim fixture");
        progress = root.AddComponent<LevelProgressionManager>();
        Invoke(progress, "Awake");
        progress.SetCurrentLocation("room6", "room6_level1");
        trial = Child("Trial").AddComponent<AspirinTrialController2D>();
        narrative = Child("Narrative").AddComponent<AspirinTrialNarrative2D>();
        narrative.Configure(trial, null);
        ink = Child("Ink").AddComponent<InkDialogueController>();
        story = new Story(File.ReadAllText(
            "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json"));
        SetField(ink, "story", story);
        MakeSuitableHeldJar();
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) UnityEngine.Object.DestroyImmediate(root);
    }

    [Test]
    public void InterruptedClaimNeverClearsOrShowsEnding()
    {
        int endings = 0;
        narrative.SuccessDialogueFinished += () => endings++;
        CloseClaim("research", false);
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.False);
        Assert.That(endings, Is.Zero);
        Assert.That(trial.State.HeldResult, Is.SameAs(trial.State.CurrentJar));
    }

    [Test]
    public void UnsupportedThenSupportedNaturalClaimKeepsJarAndClearsOnce()
    {
        int endings = 0;
        narrative.SuccessDialogueFinished += () => endings++;
        CloseClaim("patient", true);
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.False);
        Assert.That(trial.State.HeldResult, Is.SameAs(trial.State.CurrentJar));
        CloseClaim("research", true);
        CloseClaim("research", true);
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.True);
        Assert.That(endings, Is.EqualTo(1));
    }

    [Test]
    public void CompiledMentorClaimOffersFourDistinctConclusions()
    {
        story.ChoosePathString("mentor_room6_claim");
        while (story.canContinue) story.Continue();
        Assert.That(story.currentChoices.Count, Is.EqualTo(4));
        Assert.That(story.currentChoices[0].text.ToLowerInvariant(),
            Does.Contain("research"));
    }

    [Test]
    public void CorrectCrudeVialGetsIsolationGuidanceInsteadOfNonTargetFeedback()
    {
        Assert.That(trial.State.TryHoldReaction(trial.State.CurrentReaction, out _), Is.True);
        AspirinTrialReview review = trial.State.Review(AspirinTrialClaim.None);
        Assert.That(review.Status, Is.EqualTo(AspirinTrialReviewStatus.WrongIsolation));
        Assert.That(review.Jar, Is.Null);

        string knot = (string)typeof(AspirinTrialNarrative2D)
            .GetMethod("KnotFor", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { review });
        Assert.That(knot, Is.EqualTo("mentor_room6_crude_vial"));
        story.ChoosePathString(knot);
        Assert.That(story.Continue(), Does.Contain("crude"));
    }

    private void CloseClaim(string answer, bool naturally)
    {
        story.variablesState["room6_claim"] = answer;
        SetField(narrative, "activeDialogue", ink);
        SetField(narrative, "claimPending", true);
        typeof(InkDialogueController).GetProperty("LastDialogueCompletedNaturally")
            .GetSetMethod(true).Invoke(ink, new object[] { naturally });
        Invoke(narrative, "OnDialogueEnded");
    }

    private void MakeSuitableHeldJar()
    {
        AspirinTrialState s = trial.State;
        s.SetStarter(AspirinTrialStarter.SalicylicAcid);
        s.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        s.SetCatalyst(AspirinTrialCatalyst.PhosphoricAcid);
        s.SetHeaterDocked(true);
        Assert.That(s.TryRun(out _), Is.True);
        Assert.That(s.TryHoldReaction(s.CurrentReaction, out _), Is.True);
        Assert.That(s.TryFeed(out _), Is.True);
        s.SetCooling(AspirinTrialCooling.Cool);
        s.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        s.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(s.TrySend(out _), Is.True);
        Assert.That(s.TryHoldResult(s.CurrentJar, out _), Is.True);
    }
    private GameObject Child(string name)
    {
        var item = new GameObject(name);
        item.transform.SetParent(root.transform);
        return item;
    }
    private static void Invoke(object target, string method)
    {
        target.GetType().GetMethod(method,
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }
    private static void SetField(object target, string field, object value)
    {
        target.GetType().GetField(field,
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
