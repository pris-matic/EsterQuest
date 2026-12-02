using System.IO;
using Ink.Runtime;
using NUnit.Framework;

public sealed class DialogueCohesionNarrativeTests
{
    private const string StoryPath =
        "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json";

    [TestCase("mentor_intro")]
    [TestCase("senior_chemist_a_room2_arrival")]
    [TestCase("senior_chemist_b_room3_arrival")]
    [TestCase("senior_chemist_c_room4_arrival")]
    [TestCase("senior_chemist_d_room5_arrival")]
    [TestCase("mentor_purification_final")]
    [TestCase("mentor_room6_intro")]
    public void ActiveIntroductionsOpenBriefly(string knot)
    {
        Story story = NewStory();
        Assert.That(story.KnotContainerWithName(knot), Is.Not.Null);
        story.ChoosePathString(knot);
        string introduction = Continue(story);
        Assert.That(introduction.Split(new[] { ' ', '\n', '\r' },
            System.StringSplitOptions.RemoveEmptyEntries).Length,
            Is.LessThan(100), knot + " should orient the player, not recite the room.");
    }

    [Test]
    public void HubTeachesInteractionAndJournalKeys()
    {
        string intro = Opening("mentor_intro");
        Assert.That(intro, Does.Contain("E"));
        Assert.That(intro, Does.Contain("J"));
        Assert.That(intro.ToLowerInvariant(), Does.Contain("sample"));
        Assert.That(intro.ToLowerInvariant(), Does.Contain("tables"));
    }

    [Test]
    public void RoomFourIntroductionsExplainJarLoadingAtTheVessel()
    {
        string guided = Opening("senior_chemist_c_room4_arrival").ToLowerInvariant();
        string aspirin = Opening("mentor_reaction_setup_final").ToLowerInvariant();
        Assert.That(guided, Does.Contain("alcohol"));
        Assert.That(guided, Does.Contain("vessel"));
        Assert.That(aspirin, Does.Contain("starter"));
        Assert.That(aspirin, Does.Contain("donor"));
        Assert.That(aspirin, Does.Contain("vessel"));
        Assert.That(guided, Does.Not.Contain("port"));
        Assert.That(aspirin, Does.Not.Contain("port"));
    }

    [TestCase("room2_level1", "room2_l1_acid:ethanol")]
    [TestCase("room5_level1", "room5:NoCrystalsAtFilter")]
    [TestCase("room5_level2", "room5:EsterResidualAcid")]
    public void RepeatedSameMistakeGivesMoreThanARewording(
        string level, string key)
    {
        string first = LabmateHint(level, key, 1, 0);
        string repeat = LabmateHint(level, key, 2, 0);
        Assert.That(repeat, Is.Not.EqualTo(first));
        Assert.That(repeat.Length, Is.GreaterThan(first.Length - 20));
    }

    [Test]
    public void MentorReminderFollowsTheActiveBench()
    {
        Story first = NewStory();
        first.variablesState["room6_active_station"] = 1;
        first.ChoosePathString("mentor_room6_reminder");
        string rackReminder = Continue(first).ToLowerInvariant();

        Story fifth = NewStory();
        fifth.variablesState["room6_active_station"] = 5;
        fifth.ChoosePathString("mentor_room6_reminder");
        string workupReminder = Continue(fifth).ToLowerInvariant();

        Assert.That(rackReminder, Does.Contain("rack"));
        Assert.That(workupReminder, Does.Contain("workup bench"));
        Assert.That(workupReminder, Does.Not.Contain("dispatch"));
    }

    [Test]
    public void ChemistDExplainsWashPurposeWithoutNamingTheLeverSetting()
    {
        Story story = NewStory();
        story.ChoosePathString("senior_chemist_d_room5_level2");
        Continue(story);
        Assert.That(story.currentChoices[0].text.ToLowerInvariant(),
            Does.Contain("wash"));
        story.ChooseChoiceIndex(0);
        string explanation = Continue(story).ToLowerInvariant();
        Assert.That(explanation, Does.Contain("acidic impurity"));
        Assert.That(explanation, Does.Contain("aqueous"));
        Assert.That(explanation, Does.Not.Contain("bicarbonate"));
    }

    [Test]
    public void LabmateLeavesInheritedRoomSixVerdictToMentor()
    {
        string hint = LabmateHint("room6_level1",
            "room6:starter_benzoic", 1, 5).ToLowerInvariant();
        Assert.That(hint, Does.Not.Contain("benzoic"));
        Assert.That(hint, Does.Not.Contain("not aspirin"));
        Assert.That(hint, Does.Not.Contain("impure"));
    }

    [TestCase("room6:short_warm", "before READY")]
    [TestCase("room6:prolonged_warm", "past READY")]
    public void LabmateRemembersWarmStageAtTheNextStationWithoutJudgingTheJar(
        string mistake, string observation)
    {
        string hint = LabmateHint("room6_level1", mistake, 1, 4);
        Assert.That(hint, Does.Contain(observation));
        Assert.That(hint.ToLowerInvariant(), Does.Not.Contain("not aspirin"));
        Assert.That(hint.ToLowerInvariant(), Does.Not.Contain("impure"));
    }

    [TestCase("room3_level1")]
    [TestCase("room3_level2")]
    [TestCase("room3_level3")]
    public void InvalidRoomThreeAssemblyGetsBondFeedbackInsteadOfCartFeedback(
        string level)
    {
        string hint = LabmateHint(level, level + ":invalid_structure", 1, 0)
            .ToLowerInvariant();
        Assert.That(hint, Does.Contain("bond"));
        Assert.That(hint, Does.Not.Contain("inputs"));
    }

    [Test]
    public void SavedHintDrawingsMatchTheirSceneBuilders()
    {
        string room3Builder = File.ReadAllText(
            "Assets/EsterQuest/Editor/EsterificationChambersSceneSetup.cs");
        string room3Scene = File.ReadAllText(
            "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity");
        Assert.That(room3Builder, Does.Contain("disc_room3_scent_hint_level{level}"));
        foreach (int level in new[] { 1, 2, 3 })
        {
            Assert.That(room3Scene,
                Does.Contain($"journalEntryId: disc_room3_scent_hint_level{level}"));
        }

        string room4Builder = File.ReadAllText(
            "Assets/EsterQuest/Editor/ReactionSetupWingSceneSetup.cs");
        string room4Scene = File.ReadAllText(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity");
        foreach (string id in new[] { "hint_room4_level1_wall", "hint_room4_level2_wall" })
        {
            Assert.That(room4Builder, Does.Contain(id));
            Assert.That(room4Scene, Does.Contain($"journalEntryId: {id}"));
        }

        string room6Builder = File.ReadAllText(
            "Assets/EsterQuest/Scripts/Capstone/AspirinTrialRoomBuilder2D.cs");
        string room6Scene = File.ReadAllText(
            "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity");
        Assert.That(room6Builder, Does.Contain("hint_room6_general"));
        Assert.That(room6Scene, Does.Contain("hintKey: hint_room6_general"));
    }

    [TestCase("senior_chemist_b_room3_check")]
    [TestCase("senior_chemist_c_room4_wrong_donor")]
    [TestCase("senior_d_room5_aspirin_filter_first")]
    [TestCase("senior_d_room5_ester_acid")]
    [TestCase("senior_d_room5_ester_overprocessed")]
    [TestCase("mentor_room6_success")]
    public void ResultChecksDoNotAskForDialogueAnswer(string knot)
    {
        Story story = NewStory();
        Assert.That(story.KnotContainerWithName(knot), Is.Not.Null);
        story.ChoosePathString(knot);
        Assert.That(Continue(story), Is.Not.Empty);
        Assert.That(story.currentChoices, Is.Empty);
    }

    private static Story NewStory() => new Story(File.ReadAllText(StoryPath));

    private static string Opening(string knot)
    {
        Story story = NewStory();
        story.ChoosePathString(knot);
        return Continue(story);
    }

    private static string LabmateHint(string level, string key, int count,
        int station)
    {
        Story story = NewStory();
        story.variablesState["current_level"] = level;
        story.variablesState["last_mistake"] = key;
        story.variablesState["mistake_count"] = count;
        story.variablesState["room6_active_station"] = station;
        story.ChoosePathString("fellow_labmate");
        Continue(story);
        Assert.That(story.currentChoices, Is.Not.Empty);
        story.ChooseChoiceIndex(0);
        return Continue(story);
    }

    private static string Continue(Story story)
    {
        string output = string.Empty;
        while (story.canContinue) output += story.Continue();
        return output;
    }
}
