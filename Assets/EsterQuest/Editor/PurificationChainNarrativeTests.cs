using System;
using System.IO;
using System.Reflection;
using Ink.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class PurificationChainNarrativeTests
{
    private const string DialoguePath = "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json";

    [Test]
    public void RoomFiveIntroductionsTeachTheWorldControls()
    {
        string first = Opening("senior_chemist_d_room5_arrival").ToLowerInvariant();
        string second = Opening("mentor_purification_final").ToLowerInvariant();
        Assert.That(first, Does.Contain("cool"));
        Assert.That(first, Does.Contain("filter"));
        Assert.That(second, Does.Contain("five levers"));
        Assert.That(second, Does.Contain("result jar"));
        Assert.That(second, Does.Not.Contain("walk to an outlet"));
        Assert.That(second, Does.Not.Contain("walk to an input"));
    }

    [Test]
    public void IntroductionsDescribeEachBenchWithoutGivingTheRoute()
    {
        string first = Opening("senior_chemist_d_room5_arrival").ToLowerInvariant();
        string second = Opening("mentor_purification_final").ToLowerInvariant();
        Assert.That(first, Does.Contain("aspirin"));
        Assert.That(first, Does.Contain("cool"));
        Assert.That(first, Does.Contain("filter"));
        Assert.That(first, Does.Not.Contain("benzoic acid crystals"));
        Assert.That(first, Does.Not.Contain("walk along"));
        Assert.That(second, Does.Contain("methyl benzoate"));
        Assert.That(second, Does.Contain("benzoic acid"));
        Assert.That(second, Does.Contain("water"));
        Assert.That(second, Does.Contain("removed already"));
        Assert.That(second, Does.Not.Contain("crude aspirin mixture"));
        Assert.That(second, Does.Not.Contain("bypass pre-filter"));
    }

    [Test]
    public void LabmatePausesBesidePlayerForRoomFiveFinalMentorDialogue()
    {
        var mentorObject = new GameObject("Mentor_Purification_Final");
        try
        {
            var mentor = mentorObject.AddComponent<NpcInkInteractable>();
            Assert.That(FellowLabmateFollower2D.ShouldPauseForFinalMentorDialogue(
                true, "room5", "room5_level2", mentor), Is.True);
            Assert.That(FellowLabmateFollower2D.ShouldPauseForFinalMentorDialogue(
                true, "room5", "room5_level1", mentor), Is.False);
            Assert.That(FellowLabmateFollower2D.ShouldPauseForFinalMentorDialogue(
                false, "room5", "room5_level2", mentor), Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mentorObject);
        }
    }

    [Test]
    public void WrongOutcomesHaveSpecificOptionalDialogueAndDeeperRepeatClues()
    {
        MethodInfo map = typeof(Room5ChemistDDirector2D).GetMethod(
            "DialogueKnotFor", BindingFlags.Public | BindingFlags.Static);
        Assert.That(map, Is.Not.Null);
        var cases = new[] {
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.NoCrystalsAtFilter, "crystals"),
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.FilterBeforeCooling, "after the filter"),
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.UnseparatedSlurry, "mixed"),
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.UnseparatedLiquid, "dissolved"),
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.FiltrateCollected, "filtrate"),
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.MixedProductCollected, "both"),
            (PurificationChainStage.Extraction, PurificationOutcome.EsterWrongLayer, "aqueous"),
            (PurificationChainStage.Extraction, PurificationOutcome.EsterYieldReduced, "yield"),
            (PurificationChainStage.Extraction, PurificationOutcome.EsterYieldAndWaste, "handling"),
            (PurificationChainStage.Extraction, PurificationOutcome.EsterResidualAcid, "benzoic acid"),
            (PurificationChainStage.Extraction, PurificationOutcome.EsterWet, "water"),
            (PurificationChainStage.Extraction, PurificationOutcome.EsterUnnecessaryFilter, "filter"),
            (PurificationChainStage.Extraction, PurificationOutcome.EsterUnnecessaryDistillation, "distillation"),
            (PurificationChainStage.Extraction, PurificationOutcome.EsterOverprocessed, "handling")
        };
        var normalKnots = new System.Collections.Generic.HashSet<string>();
        foreach (var item in cases)
        {
            string normal = (string)map.Invoke(null, new object[] { item.Item1, item.Item2, 1 });
            string repeat = (string)map.Invoke(null, new object[] { item.Item1, item.Item2, 2 });
            Assert.That(normalKnots.Add(normal), Is.True, "Each observed mistake needs a distinct knot.");
            Assert.That(repeat, Is.Not.EqualTo(normal));
            Assert.That(Opening(normal).ToLowerInvariant(), Does.Contain(item.Item3));
            Assert.That(Opening(repeat), Is.Not.Empty);
        }
        string successful = (string)map.Invoke(null, new object[] {
            PurificationChainStage.Extraction, PurificationOutcome.EsterPurified, 1 });
        Assert.That(Opening(successful), Does.Contain("dry methyl benzoate"));
    }

    [Test]
    public void WallCluesTeachPropertiesWithoutSpellingOutBothRoutes()
    {
        MethodInfo clue = typeof(PurificationHintBoard2D).GetMethod(
            "ConceptClueFor", BindingFlags.Public | BindingFlags.Static);
        Assert.That(clue, Is.Not.Null);
        string aspirin = (string)clue.Invoke(null,
            new object[] { PurificationChainStage.AspirinIsolation, 0 });
        string workup = (string)clue.Invoke(null,
            new object[] { PurificationChainStage.Extraction, 0 });
        string deeper = (string)clue.Invoke(null,
            new object[] { PurificationChainStage.Extraction, 2 });
        Assert.That(aspirin.ToLowerInvariant(), Does.Contain("solid"));
        Assert.That(aspirin.ToLowerInvariant(), Does.Contain("filter"));
        Assert.That(workup.ToLowerInvariant(), Does.Contain("methyl benzoate"));
        Assert.That(workup.ToLowerInvariant(), Does.Contain("water"));
        Assert.That(deeper.ToLowerInvariant(), Does.Contain("bicarbonate"));
        Assert.That(deeper.ToLowerInvariant(), Does.Contain("organic"));
        Assert.That(deeper.ToLowerInvariant(), Does.Not.Contain("bypass pre-filter"));
    }

    [Test]
    public void JournalUnlocksNewNotesAndDoesNotRetainPracticeStageEntries()
    {
        JournalEntryData data = AssetDatabase.LoadAssetAtPath<JournalEntryData>(
            "Assets/EsterQuest/Data/JournalEntryData.asset");
        Assert.That(data, Is.Not.Null);
        AssertEntry(data, "hint_room5_aspirin_chain", JournalUnlockType.ManualDiscovery,
            "hint_room5_aspirin_chain");
        AssertEntry(data, "hint_room5_extraction_chain", JournalUnlockType.ManualDiscovery,
            "hint_room5_extraction_chain");
        AssertEntry(data, "note_room5_aspirin_chain", JournalUnlockType.LevelCompleted,
            "room5_level1");
        AssertEntry(data, "progress_room5_aspirin_isolated", JournalUnlockType.LevelCompleted,
            "room5_level1");
        AssertEntry(data, "note_room5_extraction_fractions", JournalUnlockType.LevelCompleted,
            "room5_level2");
        AssertEntry(data, "progress_room5_extraction_routed", JournalUnlockType.LevelCompleted,
            "room5_level2");
        Assert.That(data.GetEntry("hint_room5_practice"), Is.Null);
        Assert.That(data.GetEntry("progress_room5_level1"), Is.Null);
        Assert.That(data.GetEntry("progress_room5_level2"), Is.Null);
        string workup = data.GetEntry("note_room5_extraction_fractions").body.ToLowerInvariant();
        Assert.That(workup, Does.Contain("benzoate"));
        Assert.That(workup, Does.Contain("methyl benzoate"));
        Assert.That(workup, Does.Contain("dry"));
        Assert.That(workup, Does.Not.Contain("phenoxide"));
    }

    private static string Opening(string knot)
    {
        var story = new Story(File.ReadAllText(DialoguePath));
        Assert.That(story.KnotContainerWithName(knot), Is.Not.Null, knot);
        story.ChoosePathString(knot);
        string result = string.Empty;
        while (story.canContinue) result += story.Continue();
        return result;
    }

    private static void AssertEntry(JournalEntryData data, string id,
        JournalUnlockType type, string unlockId)
    {
        JournalEntryDefinition entry = data.GetEntry(id);
        Assert.That(entry, Is.Not.Null, id);
        Assert.That(entry.unlockType, Is.EqualTo(type), id);
        Assert.That(entry.unlockId, Is.EqualTo(unlockId), id);
    }
}
