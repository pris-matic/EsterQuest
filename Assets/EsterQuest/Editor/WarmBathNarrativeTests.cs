using System.IO;
using Ink.Runtime;
using NUnit.Framework;

public sealed class WarmBathNarrativeTests
{
    private const string InkPath =
        "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json";

    [TestCase("senior_chemist_c_room4_short_warm", "starting material")]
    [TestCase("senior_chemist_c_room4_prolonged_ester", "ethyl benzoate")]
    [TestCase("senior_chemist_c_room4_prolonged_aspirin", "aspirin")]
    [TestCase("mentor_room6_short_warm", "some starter could remain")]
    [TestCase("mentor_room6_prolonged_warm", "controlled")]
    public void ChemistExplainsTheObservedHeatResultWithoutAQuiz(
        string knot, string evidence)
    {
        Story story = new Story(File.ReadAllText(InkPath));
        Assert.That(story.KnotContainerWithName(knot), Is.Not.Null,
            "The compiled Ink must contain the result dialogue used by the world sample.");
        story.ChoosePathString(knot);
        string dialogue = string.Empty;
        while (story.canContinue) dialogue += story.Continue();
        Assert.That(dialogue.ToLowerInvariant(), Does.Contain(evidence));
        Assert.That(dialogue.ToLowerInvariant(), Does.Not.Contain("destroyed"));
        Assert.That(story.currentChoices.Count, Is.Zero,
            "The sample result, rather than a dialogue answer, determines the outcome.");
    }

    [Test]
    public void ChemistRejectsProlongedEsterTrialAndAsksForARepeat()
    {
        Story story = new Story(File.ReadAllText(InkPath));
        story.ChoosePathString("senior_chemist_c_room4_prolonged_ester");
        string dialogue = string.Empty;
        while (story.canContinue) dialogue += story.Continue();
        Assert.That(dialogue.ToLowerInvariant(), Does.Contain("cannot accept"));
        Assert.That(dialogue.ToLowerInvariant(), Does.Contain("repeat"));
    }

    [Test]
    public void Room4ArrivalIsBriefAndOptionalTopicExplainsTheDropper()
    {
        Story story = new Story(File.ReadAllText(InkPath));
        story.ChoosePathString("senior_chemist_c_room4_arrival");
        string dialogue = string.Empty;
        while (story.canContinue) dialogue += story.Continue();
        dialogue = dialogue.ToLowerInvariant();
        Assert.That(dialogue, Does.Contain("alcohol"));
        Assert.That(dialogue, Does.Not.Contain("charge the separate dropper"));
        Assert.That(story.currentChoices[2].text.ToLowerInvariant(),
            Does.Contain("catalyst"));
        story.ChooseChoiceIndex(2);
        string catalyst = string.Empty;
        while (story.canContinue) catalyst += story.Continue();
        Assert.That(catalyst.ToLowerInvariant(), Does.Contain("charge the dropper"));
        Assert.That(catalyst.ToLowerInvariant(), Does.Contain("add its drops"));
    }

    [TestCase("room4_level1", "room4_level1:short_warm", "before the bath said ready")]
    [TestCase("room4_level1", "room4_level1:prolonged_warm", "passed ready")]
    [TestCase("room4_level2", "room4_level2:short_warm", "before ready")]
    [TestCase("room4_level2", "room4_level2:prolonged_warm", "past ready")]
    [TestCase("room6_level1", "room6:short_warm", "before the bath said ready")]
    [TestCase("room6_level1", "room6:prolonged_warm", "past ready")]
    public void LabmateHintNamesTheHeatMistake(
        string level, string key, string evidence)
    {
        Story story = new Story(File.ReadAllText(InkPath));
        story.variablesState["current_level"] = level;
        story.variablesState["last_mistake"] = key;
        story.variablesState["mistake_count"] = 1;
        if (level == "room6_level1")
            story.variablesState["room6_active_station"] = 3;
        story.ChoosePathString("fellow_labmate");
        while (story.canContinue) story.Continue();
        story.ChooseChoiceIndex(0);
        string hint = string.Empty;
        while (story.canContinue) hint += story.Continue();
        Assert.That(hint.ToLowerInvariant(), Does.Contain(evidence));
    }

    [Test]
    public void JournalRecordsProcessDecisionAndBothMistakeClasses()
    {
        string asset = File.ReadAllText(
            "Assets/EsterQuest/Data/JournalEntryData.asset");
        Assert.That(asset, Does.Contain("entryId: note_room4_warm_control"));
        Assert.That(asset, Does.Contain("entryId: hint_room4_short_warm"));
        Assert.That(asset, Does.Contain("entryId: hint_room4_prolonged_warm"));
        Assert.That(asset, Does.Contain("entryId: hint_room6_short_warm"));
        Assert.That(asset, Does.Contain("entryId: hint_room6_prolonged_warm"));
        Assert.That(asset, Does.Contain("charge the dropper"));
    }
}
