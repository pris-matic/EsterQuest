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
    private JournalEntryData journalData;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room 6 review fixture");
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
        MakeSuitableFirstPassJar();
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) UnityEngine.Object.DestroyImmediate(root);
        if (journalData != null) UnityEngine.Object.DestroyImmediate(journalData);
    }

    [Test]
    public void PhysicalReviewClearsEvenIfSuccessDialogueIsInterrupted()
    {
        FinishCurrentJar();
        int endings = 0;
        narrative.SuccessDialogueFinished += () => endings++;
        Assert.That(narrative.Present().Accepted, Is.True);
        CloseSuccessDialogue(false);
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.True);
        Assert.That(endings, Is.Zero);
        Assert.That(trial.State.HeldPolishedSample, Is.Null,
            "Mentor keeps an accepted jar even if the explanation is interrupted.");
    }

    [Test]
    public void MentorChecksTheHeldDrySampleDuringPresentation()
    {
        AspirinTrialState state = trial.State;
        FinishCurrentJar();
        Assert.That(state.CurrentQuality, Is.Null);

        AspirinTrialReview review = narrative.Present();

        Assert.That(review.Accepted, Is.True);
        Assert.That(state.CurrentQuality, Is.Not.Null);
        Assert.That(review.Quality, Is.SameAs(state.CurrentQuality));
        Assert.That(narrative.LastDialogueKnot, Is.EqualTo("mentor_room6_success"));
    }

    [Test]
    public void ClearedTrialCanFinishMentorExplanationAfterSceneStateResets()
    {
        FinishCurrentJar();
        Assert.That(narrative.Present().Accepted, Is.True);
        CloseSuccessDialogue(false);

        UnityEngine.Object.DestroyImmediate(narrative.gameObject);
        UnityEngine.Object.DestroyImmediate(trial.gameObject);
        trial = Child("Reentered trial").AddComponent<AspirinTrialController2D>();
        narrative = Child("Reentered narrative").AddComponent<AspirinTrialNarrative2D>();
        narrative.Configure(trial, null);
        Assert.That(trial.State.Review().Status,
            Is.EqualTo(AspirinTrialReviewStatus.MissingSample));
        Assert.That(narrative.CanReplayCompletedReview, Is.True);
        AspirinTrialReviewTable2D table = Child("Reentered Mentor table")
            .AddComponent<AspirinTrialReviewTable2D>();
        table.Configure(narrative, null);
        Assert.That(table.PromptText, Does.Contain("review completed trial"));

        int endings = 0;
        narrative.SuccessDialogueFinished += () => endings++;
        Assert.That(narrative.Present().Accepted, Is.True);
        Assert.That(narrative.LastDialogueKnot, Is.EqualTo("mentor_room6_success"));
        CloseSuccessDialogue(true);
        Assert.That(endings, Is.EqualTo(1));

        Assert.That(trial.State.TryPickStarterCandidate(
            AspirinTrialStarter.SalicylicAcid, out _), Is.True);
        Assert.That(narrative.CanReplayCompletedReview, Is.False);
        Assert.That(trial.State.TryReturnStarterCandidate(out _), Is.True);
        Assert.That(trial.State.TryDispatchStarter(
            AspirinTrialStarter.SalicylicAcid, out _), Is.True);
        Assert.That(narrative.CanReplayCompletedReview, Is.False,
            "A newly started trial should receive feedback on its current state.");
        Assert.That(table.PromptText, Does.Contain("Bring the current result to Mentor"));
        Assert.That(narrative.Present().Status,
            Is.EqualTo(AspirinTrialReviewStatus.MissingSample));
    }

    [Test]
    public void NaturalSuccessExplanationShowsEndingOnce()
    {
        FinishCurrentJar();
        int endings = 0;
        narrative.SuccessDialogueFinished += () => endings++;
        Assert.That(narrative.Present().Accepted, Is.True);
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.True);
        Assert.That(trial.State.HeldPolishedSample, Is.Null,
            "The accepted jar should no longer appear in the player's hands.");
        CloseSuccessDialogue(true);
        CloseSuccessDialogue(true);
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.True);
        Assert.That(endings, Is.EqualTo(1));
    }

    [Test]
    public void CompiledMentorSuccessExplainsTheResultWithoutAQuestion()
    {
        story.ChoosePathString("mentor_room6_success");
        while (story.canContinue) story.Continue();
        Assert.That(story.currentChoices.Count, Is.Zero);
        Assert.That(story.KnotContainerWithName("mentor_room6_claim"), Is.Null);
    }

    [Test]
    public void MentorIntroFramesTheBatchAndPersonalHandoffWithoutAnswer()
    {
        story.ChoosePathString("mentor_room6_intro");
        string introduction = string.Empty;
        while (story.canContinue) introduction += story.Continue().ToLowerInvariant();
        Assert.That(introduction, Does.Contain("aspirin research batch"));
        Assert.That(introduction, Does.Contain("start at the rack"));
        Assert.That(introduction, Does.Contain("bring the final jar to me yourself"));
        Assert.That(introduction, Does.Not.Contain("salicylic acid"));
        Assert.That(introduction, Does.Not.Contain("ethanoic anhydride"));
    }

    [Test]
    public void MentorIntroLeavesLaterControlsAtTheirStations()
    {
        story.ChoosePathString("mentor_room6_intro");
        string introduction = string.Empty;
        while (story.canContinue) introduction += story.Continue().ToLowerInvariant();
        Assert.That(introduction, Does.Contain("follow the numbered stations"));
        Assert.That(introduction, Does.Contain("each result moves on"));
        Assert.That(introduction, Does.Not.Contain("dropper"));
        Assert.That(introduction, Does.Not.Contain("first cold rinse"));
    }

    [Test]
    public void MentorReminderAddressesTheCurrentStation()
    {
        story.variablesState["room6_active_station"] = 5;
        story.ChoosePathString("mentor_room6_reminder");
        string reminder = string.Empty;
        while (story.canContinue) reminder += story.Continue().ToLowerInvariant();
        Assert.That(reminder, Does.Contain("workup bench"));
        Assert.That(reminder, Does.Contain("current jar"));
        Assert.That(reminder, Does.Not.Contain("heater"));
    }

    [Test]
    public void MentorReminderTracksVialAndJarThroughTheirHandoffs()
    {
        AspirinTrialState state = trial.State;
        state.ResetDispatch();
        PrepareReaction(state, AspirinTrialStarter.SalicylicAcid,
            AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(ReadReminder(), Does.Contain("output shelf").And.Contain("press E"));
        Assert.That(ReadLabmateOpening(), Does.Contain("filter bench is next"));

        Assert.That(state.TryReceiveReactionFromBelt(state.RunVersion, out _), Is.True);
        Assert.That(ReadReminder(), Does.Contain("filter"));
        Assert.That(ReadLabmateOpening(), Does.Contain("made it to the filter bench"));

        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        Assert.That(ReadReminder(),
            Does.Contain("collector").And.Contain("press E").And.Contain("intake"));
        Assert.That(ReadLabmateOpening(), Does.Contain("We caught some solid"));

        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(ReadReminder(), Does.Contain("intake"));
        Assert.That(state.TryFeedPolishing(out _), Is.True);
        Assert.That(ReadReminder(), Does.Contain("sample is dry"));

        string ReadReminder()
        {
            string reminder = ReadLine("mentor_room6_reminder");
            Assert.That(story.currentChoices, Is.Empty);
            return reminder;
        }

        string ReadLabmateOpening()
        {
            string opening = ReadLine("fellow_labmate");
            Assert.That(story.currentChoices.Count, Is.EqualTo(2));
            story.ChooseChoiceIndex(1);
            while (story.canContinue) story.Continue();
            return opening;
        }

        string ReadLine(string knot)
        {
            Invoke(ink, "PushGameContextToInk", null, knot);
            story.ChoosePathString(knot);
            return story.Continue();
        }
    }

    [Test]
    public void MentorReminderAcknowledgesTheHandoffAndHelpsWithANewBatch()
    {
        FinishCurrentJar();
        Assert.That(narrative.Present().Accepted, Is.True);
        Assert.That(trial.State.MentorHasCurrentSample, Is.True);
        var pushContext = typeof(InkDialogueController).GetMethod(
            "PushGameContextToInk", BindingFlags.Instance | BindingFlags.NonPublic);
        const string reminderKnot = "mentor_room6_reminder";
        object[] reminderContext = { null, reminderKnot };

        pushContext.Invoke(ink, reminderContext);
        story.ChoosePathString(reminderKnot);
        Assert.That(story.Continue(), Does.Contain("journal"));

        Assert.That(trial.State.TryPickStarterCandidate(
            AspirinTrialStarter.SalicylicAcid, out _), Is.True);
        pushContext.Invoke(ink, reminderContext);
        Assert.That(story.variablesState["room6_review_complete"], Is.True,
            "The old sample is still with Mentor while the player inspects a new starter.");

        Assert.That(trial.State.TryDispatchHeldStarter(out _), Is.True);
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.True);
        Assert.That(trial.State.MentorHasCurrentSample, Is.False);
        pushContext.Invoke(ink, reminderContext);
        story.ChoosePathString(reminderKnot);
        Assert.That(story.Continue(), Does.Contain("balance"));
    }

    [TestCase(AspirinTrialStarter.BenzoicAcid, "mentor_room6_starter_benzoic", "phenolic")]
    [TestCase(AspirinTrialStarter.MethylSalicylate, "mentor_room6_starter_methyl_salicylate", "methyl ester")]
    [TestCase(AspirinTrialStarter.Phenol, "mentor_room6_starter_phenol", "cooh")]
    public void EachNewStarterCauseHasSpecificDialogue(
        AspirinTrialStarter starter, string expectedKnot, string decisiveGroup)
    {
        AspirinTrialReview review = ReviewAfterReaction(starter);
        Assert.That(review.Status, Is.EqualTo(AspirinTrialReviewStatus.WrongReaction));
        Assert.That(KnotFor(review), Is.EqualTo(expectedKnot));
        story.ChoosePathString(expectedKnot);
        Assert.That(story.Continue().ToLowerInvariant(), Does.Contain(decisiveGroup));
    }

    [TestCase(5f, AspirinTrialReviewStatus.IncompleteWarm, "mentor_room6_short_warm")]
    [TestCase(18f, AspirinTrialReviewStatus.ProlongedWarm, "mentor_room6_prolonged_warm")]
    public void WarmBathMistakeHasSpecificMentorKnot(float seconds,
        AspirinTrialReviewStatus expectedStatus, string expectedKnot)
    {
        AspirinTrialReview review = ReviewAfterReaction(
            AspirinTrialStarter.SalicylicAcid, seconds);
        Assert.That(review.Status, Is.EqualTo(expectedStatus));
        Assert.That(KnotFor(review), Is.EqualTo(expectedKnot));
    }

    [Test]
    public void AnalogGetsShiftedReferenceFeedback()
    {
        MakeAnalogHeldSample();
        AspirinTrialState state = trial.State;
        Assert.That(state.CurrentQuality.Pattern,
            Is.EqualTo(AspirinTrialQualityPattern.NarrowShifted));

        AspirinTrialReview review = state.Review();
        Assert.That(review.Accepted, Is.False);
        Assert.That(KnotFor(review), Is.EqualTo("mentor_room6_wrong_acyl"));
        story.ChoosePathString("mentor_room6_wrong_acyl");
        string feedback = story.Continue().ToLowerInvariant();
        Assert.That(feedback, Does.Contain("shifted"));
        Assert.That(feedback, Does.Contain("reference"));
        Assert.That(feedback, Does.Contain("propanoic"));
    }

    [Test]
    public void ShiftedQualityEvidenceCannotPassAnAnalogReaction()
    {
        MakeAnalogHeldSample();
        Assert.That(trial.State.CurrentQuality.Pattern,
            Is.EqualTo(AspirinTrialQualityPattern.NarrowShifted));
        Assert.That(trial.State.Review().Status,
            Is.EqualTo(AspirinTrialReviewStatus.WrongReaction));
        Assert.That(narrative.Present().Accepted, Is.False);
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.False);
    }

    private void MakeAnalogHeldSample()
    {
        AspirinTrialState state = trial.State;
        PrepareReaction(state, AspirinTrialStarter.SalicylicAcid,
            AspirinTrialPartner.PropanoicAnhydride);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.TryRinseCrude(AspirinTrialRinse.Cold, out _), Is.True);
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.TryFeedPolishing(out _), Is.True);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _), Is.True);
        Assert.That(state.TryDry(out _), Is.True);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryInspectQuality(out _), Is.True);
    }

    [Test]
    public void LowYieldPolishStillRecordsTheObservedOutputInTheJournal()
    {
        journalData = ScriptableObject.CreateInstance<JournalEntryData>();
        journalData.entries = new[]
        {
            new JournalEntryDefinition
            {
                entryId = "disc_room6_polish",
                unlockId = "disc_room6_polish",
                unlockType = JournalUnlockType.ManualDiscovery
            }
        };
        JournalManager journal = Child("Journal").AddComponent<JournalManager>();
        SetField(journal, "journalEntryData", journalData);
        Invoke(journal, "Awake");
        trial.State.SetSolvent(AspirinTrialSolvent.ExcessWarm);
        trial.State.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(trial.Polish(), Is.True);
        Assert.That(trial.State.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.LowYield));
        Assert.That(journal.IsEntryUnlocked("disc_room6_polish"), Is.True);
    }

    [Test]
    public void SkippedPolishStepDoesNotClaimAnUnperformedRangeComparison()
    {
        AspirinTrialState state = trial.State;
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Filter, out _), Is.True);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        AspirinTrialReview review = state.Review();
        Assert.That(review.Status, Is.EqualTo(AspirinTrialReviewStatus.WrongPolish));
        Assert.That(state.CurrentQuality, Is.Null);
        Assert.That(KnotFor(review), Is.EqualTo("mentor_room6_incomplete_polish"));
        story.ChoosePathString("mentor_room6_incomplete_polish");
        string feedback = story.Continue().ToLowerInvariant();
        Assert.That(feedback, Does.Contain("workup"));
        Assert.That(feedback, Does.Not.Contain("comparison gave"));
    }

    [Test]
    public void CorrectCrudeVialGetsIsolationGuidanceInsteadOfNonTargetFeedback()
    {
        Assert.That(trial.State.TryHoldReaction(trial.State.CurrentReaction, out _), Is.True);
        AspirinTrialReview review = trial.State.Review();
        Assert.That(review.Status, Is.EqualTo(AspirinTrialReviewStatus.WrongIsolation));
        Assert.That(review.Jar, Is.Null);

        string knot = (string)typeof(AspirinTrialNarrative2D)
            .GetMethod("KnotFor", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { review });
        Assert.That(knot, Is.EqualTo("mentor_room6_crude_vial"));
        story.ChoosePathString(knot);
        Assert.That(story.Continue(), Does.Contain("crude"));
    }

    [Test]
    public void DrySampleWithoutQualityGetsCheckGuidance()
    {
        AspirinTrialState state = trial.State;
        FinishCurrentJar();
        AspirinTrialReview review = state.Review();
        Assert.That(review.Status, Is.EqualTo(AspirinTrialReviewStatus.MissingQuality));
        string knot = (string)typeof(AspirinTrialNarrative2D)
            .GetMethod("KnotFor", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { review });
        Assert.That(knot, Is.EqualTo("mentor_room6_quality_missing"));
        story.ChoosePathString(knot);
        Assert.That(story.Continue(), Does.Contain("compared"));
    }

    [Test]
    public void ReagentLimitedBatchGetsSpecificMentorFeedback()
    {
        AspirinTrialReview review = ReviewAfterReaction(
            AspirinTrialStarter.SalicylicAcid, 6f, 0.2f);
        Assert.That(review.Status, Is.EqualTo(AspirinTrialReviewStatus.ReagentLimited));
        string knot = KnotFor(review);
        Assert.That(knot, Is.EqualTo("mentor_room6_reagent_limited"));
        story.ChoosePathString(knot);
        Assert.That(story.Continue().ToLowerInvariant(), Does.Contain("anhydride"));
    }

    [Test]
    public void UndersizedFirstFilterPaperGetsSpecificMentorFeedback()
    {
        var state = new AspirinTrialState();
        PrepareReaction(state, AspirinTrialStarter.SalicylicAcid,
            AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Undersized);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        AspirinTrialReview review = state.Review();
        Assert.That(review.Status, Is.EqualTo(AspirinTrialReviewStatus.WrongIsolation));
        Assert.That(KnotFor(review), Is.EqualTo("mentor_room6_filter_gap"));
        story.ChoosePathString("mentor_room6_filter_gap");
        Assert.That(story.Continue().ToLowerInvariant(), Does.Contain("paper"));
    }

    private void CloseSuccessDialogue(bool naturally)
    {
        SetField(narrative, "activeDialogue", ink);
        SetField(narrative, "successDialoguePending", true);
        typeof(InkDialogueController).GetProperty("LastDialogueCompletedNaturally")
            .GetSetMethod(true).Invoke(ink, new object[] { naturally });
        Invoke(narrative, "OnDialogueEnded");
    }

    private static AspirinTrialReview ReviewAfterReaction(AspirinTrialStarter starter,
        float warmSeconds = 6f, float partnerVolumeMl = 2f)
    {
        var state = new AspirinTrialState();
        PrepareReaction(state, starter, AspirinTrialPartner.EthanoicAnhydride,
            partnerVolumeMl, warmSeconds);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        return state.Review();
    }

    private static string KnotFor(AspirinTrialReview review)
    {
        return (string)typeof(AspirinTrialNarrative2D)
            .GetMethod("KnotFor", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { review });
    }

    private void MakeSuitableFirstPassJar()
    {
        AspirinTrialState s = trial.State;
        PrepareReaction(s, AspirinTrialStarter.SalicylicAcid,
            AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(s.TryHoldReaction(s.CurrentReaction, out _), Is.True);
        Assert.That(s.TryFeed(out _), Is.True);
        Assert.That(s.TryAddWater(out _), Is.True);
        s.SetCooling(AspirinTrialCooling.Cool);
        s.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        s.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        s.SetVacuumConnected(true);
        s.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(s.TrySend(out _), Is.True);
        Assert.That(s.TryRinseCrude(AspirinTrialRinse.Cold, out _), Is.True);
        Assert.That(s.TryHoldResult(s.CurrentJar, out _), Is.True);
        Assert.That(s.TryFeedPolishing(out _), Is.True);
    }

    private void FinishCurrentJar()
    {
        AspirinTrialState s = trial.State;
        Assert.That(s.TryWorkup(AspirinTrialWorkupAction.DissolveModest, out _), Is.True);
        Assert.That(s.TryWorkup(AspirinTrialWorkupAction.PlaceCooling, out _), Is.True);
        s.TickWorkupCooling(3f);
        Assert.That(s.TryWorkup(AspirinTrialWorkupAction.TakeCooling, out _), Is.True);
        Assert.That(s.TryWorkup(AspirinTrialWorkupAction.Filter, out _), Is.True);
        Assert.That(s.TryHoldPolished(s.CurrentPolishedSample, out _), Is.True);
        Assert.That(s.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _), Is.True);
        Assert.That(s.TryWorkup(AspirinTrialWorkupAction.Dry, out _), Is.True);
        Assert.That(s.TryHoldPolished(s.CurrentPolishedSample, out _), Is.True);
    }

    private static void PrepareReaction(AspirinTrialState state,
        AspirinTrialStarter starter, AspirinTrialPartner partner,
        float partnerVolumeMl = 2f, float warmSeconds = 6f)
    {
        Assert.That(state.TryDispatchStarter(starter, out _), Is.True);
        Assert.That(state.TryReceiveStarterAtPreparation(out _), Is.True);
        Assert.That(state.TryTarePreparationBalance(out _), Is.True);
        Assert.That(state.TryAdjustChargeMass(1f, out _), Is.True);
        Assert.That(state.TrySealPreparedCharge(out _), Is.True);
        Assert.That(state.TryHoldPreparedCharge(out _), Is.True);
        Assert.That(state.TryLoadSynthesis(out _), Is.True);
        Assert.That(state.TrySetPartner(partner, out _), Is.True);
        Assert.That(state.TryMeasurePartnerVolume(partnerVolumeMl, out _), Is.True);
        Assert.That(state.TryPourPartner(out _), Is.True);
        Assert.That(state.TrySetCatalyst(AspirinTrialCatalyst.PhosphoricAcid, out _), Is.True);
        Assert.That(state.TryChargeCatalystDropper(out _), Is.True);
        for (int i = 0; i < 5; i++)
            Assert.That(state.TryAddCatalystDrop(out _), Is.True);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(warmSeconds);
        Assert.That(state.TryLiftVessel(out _), Is.True);
    }
    private GameObject Child(string name)
    {
        var item = new GameObject(name);
        item.transform.SetParent(root.transform);
        return item;
    }
    private static void Invoke(object target, string method, params object[] args)
    {
        target.GetType().GetMethod(method,
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
    }
    private static void SetField(object target, string field, object value)
    {
        target.GetType().GetField(field,
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
