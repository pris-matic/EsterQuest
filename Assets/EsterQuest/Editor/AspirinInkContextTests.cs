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
        Invoke(dialogue, "PushGameContextToInk", new object[] { null });
        Assert.That(story.variablesState["last_mistake"],
            Is.EqualTo("room6:partner"));
        Assert.That(story.variablesState["mistake_count"], Is.EqualTo(1));

        mistakes.RecordMistake("room6_level1", "room6:partner");
        Invoke(dialogue, "PushGameContextToInk", new object[] { null });
        Assert.That(story.variablesState["mistake_count"], Is.EqualTo(2));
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
