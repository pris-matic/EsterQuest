using System;
using System.IO;
using System.Reflection;
using Ink.Runtime;
using NUnit.Framework;
using UnityEditor;

public sealed class PurificationChainNarrativeTests
{
    private const string DialoguePath = "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json";

    [Test]
    public void IntroductionsDescribeEachBenchWithoutGivingTheRoute()
    {
        string first = Opening("senior_chemist_d_room5_arrival").ToLowerInvariant();
        string second = Opening("senior_chemist_d_room5_level2").ToLowerInvariant();
        Assert.That(first, Does.Contain("aspirin"));
        Assert.That(first, Does.Contain("cool"));
        Assert.That(first, Does.Contain("filter"));
        Assert.That(first, Does.Not.Contain("benzoic acid crystals"));
        Assert.That(first, Does.Not.Contain("walk along"));
        Assert.That(second, Does.Contain("benzoic acid"));
        Assert.That(second, Does.Contain("phenol"));
        Assert.That(second, Does.Contain("methylbenzene"));
        Assert.That(second, Does.Not.Contain("crude aspirin mixture"));
        Assert.That(second, Does.Not.Contain("bicarbonate first"));
    }

    [Test]
    public void SecondIntroductionWaitsForArrivalAndFreeDialogueAndPlaysOnce()
    {
        MethodInfo gate = typeof(Room5ChemistDDirector2D).GetMethod(
            "CanStartSecondBayIntroduction", BindingFlags.Public | BindingFlags.Static);
        Assert.That(gate, Is.Not.Null);
        Assert.That(gate.Invoke(null, new object[] { true, true, false, false }), Is.EqualTo(true));
        Assert.That(gate.Invoke(null, new object[] { false, true, false, false }), Is.EqualTo(false));
        Assert.That(gate.Invoke(null, new object[] { true, false, false, false }), Is.EqualTo(false));
        Assert.That(gate.Invoke(null, new object[] { true, true, true, false }), Is.EqualTo(false));
        Assert.That(gate.Invoke(null, new object[] { true, true, false, true }), Is.EqualTo(false));
    }

    [Test]
    public void WrongOutcomesHaveSpecificOptionalDialogueAndDeeperRepeatClues()
    {
        MethodInfo map = typeof(Room5ChemistDDirector2D).GetMethod(
            "DialogueKnotFor", BindingFlags.Public | BindingFlags.Static);
        Assert.That(map, Is.Not.Null);
        var cases = new[] {
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.NoCrystalsAtFilter, "crystals"),
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.UnseparatedSlurry, "mixed"),
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.UnseparatedLiquid, "dissolved"),
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.FiltrateCollected, "filtrate"),
            (PurificationChainStage.AspirinIsolation, PurificationOutcome.MixedProductCollected, "both"),
            (PurificationChainStage.Extraction, PurificationOutcome.StrongBaseFirst, "both"),
            (PurificationChainStage.Extraction, PurificationOutcome.WeakBaseTwice, "phenol"),
            (PurificationChainStage.Extraction, PurificationOutcome.WrongFractionLabels, "jar"),
            (PurificationChainStage.Extraction, PurificationOutcome.FilterRetainsNothing, "filter"),
            (PurificationChainStage.Extraction, PurificationOutcome.DistillationLeavesMixedResidue, "distillation")
        };
        var normalKnots = new System.Collections.Generic.HashSet<string>();
        foreach (var item in cases)
        {
            string normal = (string)map.Invoke(null, new object[] { item.Item1, item.Item2, 1 });
            string repeat = (string)map.Invoke(null, new object[] { item.Item1, item.Item2, 2 });
            Assert.That(normalKnots.Add(normal), Is.True, "Each observed mistake needs a distinct knot.");
            Assert.That(repeat, Is.Not.EqualTo(normal));
            Assert.That(Opening(normal).ToLowerInvariant(), Does.Contain(item.Item3));
            Assert.That(Opening(repeat).Length, Is.GreaterThan(Opening(normal).Length));
        }
        string fallback = (string)map.Invoke(null, new object[] {
            PurificationChainStage.Extraction, PurificationOutcome.NoCrystalsAtFilter, 1 });
        Assert.That(Opening(fallback), Does.Contain("stream"));
    }

    [Test]
    public void WallCluesTeachPropertiesWithoutSpellingOutBothRoutes()
    {
        MethodInfo clue = typeof(PurificationHintBoard2D).GetMethod(
            "ConceptClueFor", BindingFlags.Public | BindingFlags.Static);
        Assert.That(clue, Is.Not.Null);
        string aspirin = (string)clue.Invoke(null,
            new object[] { PurificationChainStage.AspirinIsolation, 0 });
        string extraction = (string)clue.Invoke(null,
            new object[] { PurificationChainStage.Extraction, 0 });
        string deeper = (string)clue.Invoke(null,
            new object[] { PurificationChainStage.Extraction, 2 });
        Assert.That(aspirin.ToLowerInvariant(), Does.Contain("solid"));
        Assert.That(aspirin.ToLowerInvariant(), Does.Contain("filter"));
        Assert.That(extraction.ToLowerInvariant(), Does.Contain("aqueous"));
        Assert.That(extraction.ToLowerInvariant(), Does.Contain("organic"));
        Assert.That(deeper.ToLowerInvariant(), Does.Contain("bicarbonate"));
        Assert.That(deeper.ToLowerInvariant(), Does.Contain("hydroxide"));
        Assert.That(deeper.ToLowerInvariant(), Does.Contain("methylbenzene"));
        Assert.That(deeper.ToLowerInvariant(), Does.Not.Contain("first, then"));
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
        string ions = data.GetEntry("note_room5_extraction_fractions").body.ToLowerInvariant();
        Assert.That(ions, Does.Contain("benzoate"));
        Assert.That(ions, Does.Contain("phenoxide"));
        Assert.That(ions, Does.Contain("acidif"));
        Assert.That(ions, Does.Not.Contain("pure products"));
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
