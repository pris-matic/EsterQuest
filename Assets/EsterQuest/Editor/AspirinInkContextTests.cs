using System.IO;
using System.Reflection;
using Ink.Runtime;
using NUnit.Framework;
using UnityEngine;

public sealed class AspirinInkContextTests
{
    private GameObject root;
    private LevelProgressionManager progress;
    private LabmateMistakeTracker mistakes;
    private InkDialogueController dialogue;
    private Story story;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room 6 hint context fixture");
        progress = root.AddComponent<LevelProgressionManager>();
        Invoke(progress, "Awake");
        progress.SetCurrentLocation("room6", "room6_level1");
        mistakes = root.AddComponent<LabmateMistakeTracker>();
        Invoke(mistakes, "Awake");
        dialogue = root.AddComponent<InkDialogueController>();
        story = new Story(File.ReadAllText(
            "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json"));
        SetField(dialogue, "story", story);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) UnityEngine.Object.DestroyImmediate(root);
    }

    [Test]
    public void NewCategoryStartsWithFirstHintEvenAfterAnotherCategoryFailed()
    {
        mistakes.RecordMistake("room6_level1", "room6:starter");
        mistakes.RecordMistake("room6_level1", "room6:partner");
        Invoke(dialogue, "PushGameContextToInk", null, "fellow_labmate");
        Assert.That(story.variablesState["last_mistake"],
            Is.EqualTo("room6:partner"));
        Assert.That(story.variablesState["mistake_count"], Is.EqualTo(1));

        mistakes.RecordMistake("room6_level1", "room6:partner");
        Invoke(dialogue, "PushGameContextToInk", null, "fellow_labmate");
        Assert.That(story.variablesState["mistake_count"], Is.EqualTo(2));
    }

    [TestCase("room1", "room1_level1", "alcohol_analyzer:alkane", "alcohol_analyzer:other")]
    [TestCase("room2", "room2_level1", "room2_l1_acid:ethanol", "room2_l1_acid:propanone")]
    [TestCase("room3", "room3_level1", "room3_level1:wrong_role", "room3_level1:nonreacting_pair")]
    [TestCase("room5", "room5_level2", "room5:EsterWrongLayer", "room5:EsterWet")]
    public void DifferentMistakeStartsAtFirstHintTierInEveryRoom(
        string roomId, string levelId, string firstKey, string secondKey)
    {
        progress.SetCurrentLocation(roomId, levelId);
        mistakes.RecordMistake(levelId, firstKey);
        mistakes.RecordMistake(levelId, secondKey);

        Invoke(dialogue, "PushGameContextToInk", null, "fellow_labmate");
        Assert.That(story.variablesState["last_mistake"], Is.EqualTo(secondKey));
        Assert.That(story.variablesState["mistake_count"], Is.EqualTo(1));

        mistakes.RecordMistake(levelId, secondKey);
        Invoke(dialogue, "PushGameContextToInk", null, "fellow_labmate");
        Assert.That(story.variablesState["mistake_count"], Is.EqualTo(2));
    }

    [Test]
    public void Room6DialogueReceivesTheActiveTaskStation()
    {
        GameObject trialObject = new GameObject("Trial");
        trialObject.transform.SetParent(root.transform);
        trialObject.AddComponent<AspirinTrialController2D>();

        Invoke(dialogue, "PushGameContextToInk", null, "mentor_room6_reminder");

        Assert.That(story.variablesState.GlobalVariableExistsWithName(
            "room6_active_station"), Is.True);
        Assert.That(story.variablesState["room6_active_station"], Is.EqualTo(1));

        progress.SetCurrentLocation("room5", "room5_level2");
        Invoke(dialogue, "PushGameContextToInk", null, "fellow_labmate");
        Assert.That(story.variablesState["room6_active_station"], Is.EqualTo(0));
    }

    [TestCase(3, "room6:prolonged_warm", "past READY")]
    [TestCase(4, "room6:filter_setup", "first filter")]
    [TestCase(5, "room6:polish_final_wash", "final rinse before we dried them")]
    public void LabmateRespondsToVisibleCurrentStation(
        int station, string key, string evidence)
    {
        story.variablesState["current_level"] = "room6_level1";
        story.variablesState["room6_active_station"] = station;
        story.variablesState["last_mistake"] = key;
        story.variablesState["mistake_count"] = 1;
        story.ChoosePathString("fellow_labmate");
        while (story.canContinue) story.Continue();
        Assert.That(story.currentChoices[0].text,
            Does.Contain("What did you notice?"));
        story.ChooseChoiceIndex(0);
        string hint = string.Empty;
        while (story.canContinue) hint += story.Continue();
        Assert.That(hint, Does.Contain(evidence));
    }

    [Test]
    public void WrongStarterDoesNotMakeLabmateGiveFinalVerdictAtIsolation()
    {
        story.variablesState["current_level"] = "room6_level1";
        story.variablesState["room6_active_station"] = 4;
        story.variablesState["last_mistake"] = "room6:starter_benzoic";
        story.variablesState["mistake_count"] = 1;
        story.ChoosePathString("fellow_labmate");
        while (story.canContinue) story.Continue();
        story.ChooseChoiceIndex(0);
        string hint = string.Empty;
        while (story.canContinue) hint += story.Continue();
        Assert.That(hint.ToLowerInvariant(), Does.Not.Contain("benzoic"));
        Assert.That(hint.ToLowerInvariant(), Does.Not.Contain("aspirin"));
        Assert.That(hint.ToLowerInvariant(), Does.Not.Contain("impure"));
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
