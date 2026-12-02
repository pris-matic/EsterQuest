using System;
using System.Reflection;
using Ink.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class FellowLabmateInkTests
{
    private const string StoryPath =
        "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json";

    [TearDown]
    public void RemoveSingletons()
    {
        foreach (InkDialogueController controller in
            Resources.FindObjectsOfTypeAll<InkDialogueController>())
        {
            UnityEngine.Object.DestroyImmediate(controller.gameObject);
        }

        foreach (LabmateMistakeTracker tracker in
            Resources.FindObjectsOfTypeAll<LabmateMistakeTracker>())
        {
            UnityEngine.Object.DestroyImmediate(tracker.gameObject);
        }

        foreach (LevelProgressionManager progression in
            Resources.FindObjectsOfTypeAll<LevelProgressionManager>())
        {
            UnityEngine.Object.DestroyImmediate(progression.gameObject);
        }
    }

    [Test]
    public void ControllerPushesOnlyTheCurrentLevelsMostRecentMistake()
    {
        TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(StoryPath);
        Assert.That(json, Is.Not.Null);

        var trackerObject = new GameObject("Mistake tracker");
        LabmateMistakeTracker tracker =
            trackerObject.AddComponent<LabmateMistakeTracker>();
        InvokePrivate(tracker, "Awake");
        tracker.RecordMistake("room2_level1", "room2_l1_acid:ethanol");
        tracker.RecordMistake("room2_level1", "room2_l1_acid:propanone");
        tracker.RecordMistake("room2_level2", "room2_l2_alcohol:phenol");

        var controllerObject = new GameObject("Ink dialogue");
        InkDialogueController controller =
            controllerObject.AddComponent<InkDialogueController>();
        SetPrivateField(controller, "inkJsonAsset", json);
        InvokePrivate(controller, "Awake");
        Assert.That(
            (bool)InvokePrivate(controller, "InitializeStory"),
            Is.True);

        Story story = (Story)GetPrivateField(controller, "story");
        SetProgressionContextForTest("room2", "room2_level1");
        InvokePrivate(controller, "PushGameContextToInk", null, "fellow_labmate");

        Assert.That((int)story.variablesState["mistake_count"], Is.EqualTo(1),
            "A new mistake key starts at its first hint tier.");
        Assert.That(
            (string)story.variablesState["last_mistake"],
            Is.EqualTo("room2_l1_acid:propanone"));
    }

    [Test]
    public void SmallTalkOffersTwoChoicesAndEndsCleanly()
    {
        Story story = StartLabmateStory("room1_level1", 0, string.Empty);
        string opening = ContinueUntilChoices(story);

        Assert.That(opening, Does.Contain("samples"));
        Assert.That(story.currentChoices.Count, Is.EqualTo(2));
        Assert.That(story.currentChoices[0].text,
            Does.Contain("What did you notice?"));
        Assert.That(story.currentChoices[1].text,
            Does.Contain("Let's keep looking."));

        story.ChooseChoiceIndex(1);
        string ending = ContinueToEnd(story);
        Assert.That(ending, Does.Contain("keep an eye on the samples"));
        Assert.That(story.canContinue, Is.False);
        Assert.That(story.currentChoices, Is.Empty);
    }

    [TestCase(
        "room2_level1",
        "room2_l1_acid:ethanol",
        "same carbon")]
    [TestCase(
        "room2_level2",
        "room2_l2_alcohol:phenol",
        "on the ring")]
    [TestCase(
        "room2_level3",
        "salicylic:arene:cyclohexane",
        "ring by itself")]
    [TestCase(
        "room2_level3",
        "salicylic:hydroxyl:ethyl_acetate",
        "attached directly")]
    [TestCase(
        "room2_level3",
        "salicylic:carboxylic_acid:propanone",
        "same carbon")]
    public void UsesTheMostRecentSpecificMistakeForTheHint(
        string levelId,
        string mistakeKey,
        string expectedText)
    {
        Story story = StartLabmateStory(levelId, 1, mistakeKey);
        ContinueUntilChoices(story);
        story.ChooseChoiceIndex(0);

        string hint = ContinueUntilChoices(story);

        Assert.That(hint, Does.Contain(expectedText).IgnoreCase);
        Assert.That(story.currentChoices, Is.Empty,
            "The response should finish without offering the same hint again.");
    }

    [Test]
    public void LabmateReactsToNewMistakesAndDoesNotReplayTheSameGreeting()
    {
        const string level = "room4_level2";
        Story story = StartLabmateStory(level, 1, level + ":wrong_acetyl_donor");
        string donor = ContinueUntilChoices(story);
        Assert.That(donor, Does.Contain("donor").IgnoreCase);
        story.ChooseChoiceIndex(1);
        ContinueToEnd(story);

        story.ChoosePathString("fellow_labmate");
        Assert.That(ContinueUntilChoices(story), Is.Not.EqualTo(donor));
        story.ChooseChoiceIndex(1);
        ContinueToEnd(story);

        story.variablesState["last_mistake"] = level + ":missing_catalyst";
        story.ChoosePathString("fellow_labmate");
        Assert.That(ContinueUntilChoices(story), Does.Contain("dropper").IgnoreCase);
    }

    [Test]
    public void FunctionalGroupMentorIntroducesThreeTablesWithoutAnswers()
    {
        TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(StoryPath);
        Assert.That(json, Is.Not.Null);

        var story = new Story(json.text);
        story.ChoosePathString("mentor_functional_group_final");
        string opening = ContinueUntilChoices(story);

        Assert.That(opening, Does.Contain("three features").IgnoreCase);
        Assert.That(opening, Does.Contain("salicylic acid").IgnoreCase);
        Assert.That(story.currentChoices.Count, Is.EqualTo(3));

        story.ChooseChoiceIndex(1);
        string submissionHelp = ContinueUntilChoices(story);
        Assert.That(
            submissionHelp,
            Does.Contain("press E at its matching table").IgnoreCase);
        Assert.That(
            submissionHelp,
            Does.Contain("all three tables before using the Salicylic Acid Analyzer").IgnoreCase);
        Assert.That(
            submissionHelp,
            Does.Not.Contain("methylbenzene").IgnoreCase);
        Assert.That(
            submissionHelp,
            Does.Not.Contain("isopropanol").IgnoreCase);
        Assert.That(
            submissionHelp,
            Does.Not.Contain("ethanoic acid").IgnoreCase);
    }

    [Test]
    public void UnknownMistakeUsesFallbackThenEnds()
    {
        Story story = StartLabmateStory(
            "room2_level2",
            3,
            "future_station:unexpected_sample");
        ContinueUntilChoices(story);
        story.ChooseChoiceIndex(0);

        string fallback = ContinueUntilChoices(story);
        Assert.That(fallback, Does.Contain("current analyzer"));

        Assert.That(story.canContinue, Is.False);
        Assert.That(story.currentChoices, Is.Empty);
    }

    private static Story StartLabmateStory(
        string levelId,
        int mistakeCount,
        string mistakeKey)
    {
        TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(StoryPath);
        Assert.That(json, Is.Not.Null);

        var story = new Story(json.text);
        Assert.That(
            story.KnotContainerWithName("fellow_labmate"),
            Is.Not.Null,
            "The compiled story must contain the fellow_labmate knot.");
        story.variablesState["current_level"] = levelId;
        story.variablesState["objective_complete"] = false;
        story.variablesState["mistake_count"] = mistakeCount;
        story.variablesState["last_mistake"] = mistakeKey;
        story.ChoosePathString("fellow_labmate");
        return story;
    }

    private static string ContinueUntilChoices(Story story)
    {
        string text = string.Empty;
        while (story.canContinue)
        {
            text += story.Continue();
        }

        return text;
    }

    private static string ContinueToEnd(Story story)
    {
        return ContinueUntilChoices(story);
    }

    private static void SetProgressionContextForTest(
        string roomId,
        string levelId)
    {
        foreach (LevelProgressionManager existing in
            Resources.FindObjectsOfTypeAll<LevelProgressionManager>())
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        var progressionObject = new GameObject("Progression");
        LevelProgressionManager progression =
            progressionObject.AddComponent<LevelProgressionManager>();
        InvokePrivate(progression, "Awake");
        progression.SetCurrentLocation(roomId, levelId);
    }

    private static object InvokePrivate(object target, string methodName,
        params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, $"Missing method {methodName}.");
        return method.Invoke(target, arguments);
    }

    private static void SetPrivateField(
        object target,
        string fieldName,
        object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing field {fieldName}.");
        field.SetValue(target, value);
    }

    private static object GetPrivateField(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing field {fieldName}.");
        return field.GetValue(target);
    }
}
